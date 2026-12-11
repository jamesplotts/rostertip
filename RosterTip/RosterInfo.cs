using System.Collections.Generic;
using Helpers;
using Model;
using Model.Definition.Data;
using Model.Ops;
using Model.Ops.Definition;
using UI.Tags;
using UnityEngine;

namespace RosterTip
{
    // What the callout says about an engine: title, body text and the Tab-tag color.
    internal static class RosterInfo
    {
        private const string Rule = "<alpha=#40>───<alpha=#ff>";

        public static string Title(Car car) => car.DisplayName.NoParse();

        public static Color TagColor(Car car) => CarTagColor.For(car, OpsController.Shared);

        // The engine's model, then the whole train under the car icons.
        public static string Text(Car car, List<Car> train)
        {
            List<string> lines = new List<string>();
            string model = car.DefinitionInfo.Metadata?.Name;
            if (!string.IsNullOrEmpty(model))
                lines.Add(model.NoParse());
            if (car.TryGetTrainName(out string trainName))
                lines.Add(trainName);
            string eta = WaypointEta.Line(car as BaseLocomotive);
            if (eta.Length > 0)
                lines.Add(eta);
            string repair = RepairStatus.Line(car);
            if (repair.Length > 0)
                lines.Add(repair);
            // Fuel and water: the engine's own (a diesel's fuel, a tank engine's water), then its tender's.
            AddLoads(lines, car);
            Car tender = Consist.Partner(car);
            if (tender != null && !tender.IsLocomotive)
                AddLoads(lines, tender);
            lines.Add(Rule);
            lines.AddRange(ConsistInfo.Summary(train));
            return string.Join("\n", lines);
        }

        // Load slots: coal, water, fuel.
        private static void AddLoads(List<string> lines, Car car)
        {
            foreach ((LoadSlot slot, int index) in car.Definition.DisplayOrderLoadSlots())
            {
                CarLoadInfo? info = car.GetLoadInfo(index);
                if (!info.HasValue)
                    continue;
                Load load = CarLoadLibrary.GetLoad(info.Value.LoadId);
                if (load == null)
                    continue;
                float capacity = slot.CalculateMaximumCapacity(load, car);
                lines.Add(TextSprites.PiePercent(info.Value.Quantity, capacity) + " " + info.Value.LoadString(load));
            }
        }
    }
}
