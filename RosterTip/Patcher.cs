using System;
using HarmonyLib;
using UI.EngineRoster;
using UI.Tooltips;

namespace RosterTip
{
    internal static class Patcher
    {
        private static Harmony _harmony;

        public static void Patch(string id)
        {
            _harmony = new Harmony(id);
            try
            {
                _harmony.PatchAll(typeof(Patcher).Assembly);
                ModEntry.Log?.Info("RosterTip: patched the Engine Roster rows.");
            }
            catch (Exception ex)
            {
                // A game update renamed something: leave the game untouched.
                _harmony.UnpatchAll(id);
                _harmony = null;
                ModEntry.Log?.Error("RosterTip: patching failed, mod inactive: " + ex.Message);
            }
        }

        public static void Unpatch()
        {
            _harmony?.UnpatchAll(_harmony.Id);
            _harmony = null;
        }
    }

    // Engine roster rows: add the consist hover, and drop the row's own small tooltips
    // (model name, crew, status) since the consist tip carries that and they'd stack.
    [HarmonyPatch(typeof(EngineRosterRow), nameof(EngineRosterRow.Refresh))]
    internal static class RosterRowRefreshPatch
    {
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> NameTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("nameTooltip");
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> CrewTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("crewTooltip");
        private static readonly AccessTools.FieldRef<EngineRosterRow, UITooltipProvider> InfoTooltip =
            AccessTools.FieldRefAccess<EngineRosterRow, UITooltipProvider>("infoTooltip");

        private static void Postfix(EngineRosterRow __instance)
        {
            RosterHover hover = __instance.GetComponent<RosterHover>();
            if (hover == null)
                hover = __instance.gameObject.AddComponent<RosterHover>();
            hover.Bind(__instance);
            foreach (UITooltipProvider provider in new[] { NameTooltip(__instance), CrewTooltip(__instance), InfoTooltip(__instance) })
            {
                if (provider != null)
                    provider.TooltipInfo = TooltipInfo.Empty;
            }
        }
    }
}
