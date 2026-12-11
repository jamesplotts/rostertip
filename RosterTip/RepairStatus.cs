using System;
using System.Linq;
using System.Reflection;
using Game;
using HarmonyLib;
using Helpers;
using KeyValue.Runtime;
using Model;
using Model.Ops;
using Model.Ops.Definition;
using UI;
using UnityEngine;

namespace RosterTip
{
    // "Overhaul: Dillsboro Repair Track, 49%, 2 days 7 hours left" (or "Repair: ...")
    // when an engine is parked on a repair track.
    internal static class RepairStatus
    {
        // Matches IndustryContext.CarsAtPosition: cars moving faster than this aren't serviced.
        private const float StoppedSpeed = 0.05f;

        // Matches RepairTrack.RepairPartLbsPerRepairUnit * RepairEpsilon (12000 * 1e-6).
        private const float MinRepairPartsLbs = 0.012f;

        private delegate bool OverhaulWorkFn(Car car, out float share, out float remaining);

        private static readonly Func<Car, float> CalculateRepairWork =
            Bind<Func<Car, float>>("CalculateRepairWorkOverall", typeof(Car));

        private static readonly Func<Car, bool> NeedsRepairFn =
            Bind<Func<Car, bool>>("NeedsRepair", typeof(Car));

        private static readonly OverhaulWorkFn HasOverhaulWorkFn =
            Bind<OverhaulWorkFn>("HasOverhaulWorkRemaining", typeof(Car), typeof(float).MakeByRefType(), typeof(float).MakeByRefType());

        private static readonly AccessTools.FieldRef<Industry, IKeyValueObject> IndustryKeyValue = BindKeyValue();

        private static AccessTools.FieldRef<Industry, IKeyValueObject> BindKeyValue()
        {
            try
            {
                return AccessTools.Field(typeof(Industry), "_keyValueObject") != null
                    ? AccessTools.FieldRefAccess<Industry, IKeyValueObject>("_keyValueObject")
                    : null;
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Warning("RosterTip: Industry._keyValueObject binding failed: " + ex.Message);
                return null;
            }
        }

        private static T Bind<T>(string name, params Type[] parameters) where T : Delegate
        {
            try
            {
                MethodInfo method = AccessTools.Method(typeof(RepairTrack), name, parameters);
                if (method == null)
                {
                    ModEntry.Log?.Warning($"RosterTip: RepairTrack.{name} not found; repair status may be incomplete.");
                    return null;
                }
                return AccessTools.MethodDelegate<T>(method);
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Warning($"RosterTip: RepairTrack.{name} binding failed: " + ex.Message);
                return null;
            }
        }

        public static string Line(Car car)
        {
            if (car == null || car.IsInBardo || Mathf.Abs(car.velocity) > StoppedSpeed)
                return "";

            OpsController ops = OpsController.Shared;
            if (ops == null)
                return "";

            RepairTrack track = FindTrackAt(ops, car);
            if (track == null)
                return "";

            string place = (PlaceNames.Of(track) ?? track.DisplayName ?? "Repair Track").NoParse();
            bool inForOverhaul = car.TryGetOverrideDestination(OverrideDestination.Repair, ops, out (OpsCarPosition position, string tag)? dest)
                && dest.HasValue
                && dest.Value.tag == RepairTrack.TagOverhaul;
            bool hasOverhaulWork = inForOverhaul
                && HasOverhaulWorkFn != null
                && HasOverhaulWorkFn(car, out _, out _);
            bool overhauling = inForOverhaul && (hasOverhaulWork || car.OverhaulProgress > 1e-6f);
            bool needsRepair = NeedsRepairFn != null
                ? NeedsRepairFn(car)
                : car.Condition < car.RepairCap - 0.001f || car.NeedsOiling || car.HasHotbox || overhauling;

            string kind = overhauling ? "Overhaul" : "Repair";
            int percent = overhauling
                ? Mathf.Clamp((int)(car.OverhaulProgress * 100f), 0, 100)
                : Mathf.Clamp(Mathf.RoundToInt(car.Condition * 100f), 0, 100);

            if (!needsRepair)
            {
                string capNote = car.RepairCap < 1f ? " (overhaul needed)" : "";
                return $"{kind}: {place}, {percent}%{capNote}";
            }

            string tail = EstimateTail(track, car);
            return tail.Length > 0
                ? $"{kind}: {place}, {percent}%, {tail}"
                : $"{kind}: {place}, {percent}%";
        }

        private static RepairTrack FindTrackAt(OpsController ops, Car car)
        {
            foreach (RepairTrack track in ops.AllIndustryComponents.OfType<RepairTrack>())
            {
                if (!track.IsProgressionEnabled)
                    continue;
                if (track.carTypeFilter != null && !track.carTypeFilter.IsEmpty && !track.carTypeFilter.Matches(car.CarType))
                    continue;
                if (ops.CarsAtPosition((OpsCarPosition)track).Contains(car))
                    return track;
            }
            return null;
        }

        private static string EstimateTail(RepairTrack track, Car car)
        {
            ReadRateState(track, out float payRate, out bool paidCurrent);
            if (payRate <= 0f)
                return "paused";
            if (!paidCurrent)
                return "unpaid wages";

            bool outOfParts = IsOutOfParts(track);
            float work = CalculateRepairWork != null ? CalculateRepairWork(car) : 0f;
            if (work <= 0f)
                return outOfParts ? "no repair parts" : "";

            int minutes = (int)(work / payRate * 60f * 24f);
            string delta = minutes > 0
                ? GameDateTimeInterval.DeltaStringMinutes(minutes, GameDateTimeInterval.Style.Full)
                : "< 1 minute";
            return outOfParts ? $"{delta} left, no repair parts" : $"{delta} left";
        }

        private static void ReadRateState(RepairTrack track, out float payRate, out bool paidCurrent)
        {
            payRate = 1f;
            paidCurrent = true;
            Industry industry = track.Industry;
            if (industry == null || IndustryKeyValue == null)
                return;
            IKeyValueObject kv = IndustryKeyValue(industry);
            if (kv == null)
                return;
            Value value = kv[track.subIdentifier + "-rate"];
            payRate = value["payRate"].FloatValueOrDefault(1f);
            paidCurrent = value["paidCurr"].BoolValueOrDefault(true);
        }

        private static bool IsOutOfParts(RepairTrack track)
        {
            if (string.IsNullOrEmpty(track.repairPartsLoadId) || track.Industry?.Storage == null)
                return false;
            Load partsLoad = CarLoadLibrary.GetLoad(track.repairPartsLoadId);
            if (partsLoad == null)
                return false;
            string prefix = track.sharedStorage ? null : track.subIdentifier;
            return track.Industry.Storage.QuantityInStorage(partsLoad, prefix) < MinRepairPartsLbs;
        }
    }
}
