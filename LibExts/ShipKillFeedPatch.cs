using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace BL.DynamicNameboards.LibExts
{
    [HarmonyPatch]
    public class ShipKillFeedPatch
    {
        static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(Unit)))
            {
                if (method.Name == "ReportKilled")
                    yield return method;
            }
        }
        static void Prefix(Unit __instance, out string __state)
        {
            __state = null;

            if (__instance is Ship ship &&
                ship.definition != null &&
                ShipNameRegistry.ActiveShipNames.TryGetValue(ship, out string rawName))
            {
                __state = ship.definition.unitName; // Save original class name (e.g. "Shard")

                string prefix = ShipNameGenerator.GetFactionPrefix(ship);
                string fullDisplayName = Common.HasExistingPrefix(rawName, prefix)
                    ? rawName
                    : $"{prefix} {rawName}";

                ship.definition.unitName = $"{fullDisplayName} [{__state}]";
            }
        }
        static void Postfix(Unit __instance, string __state)
        {
            if (__state != null && __instance is Ship ship && ship.definition != null)
            {
                ship.definition.unitName = __state;
            }
        }
    }
}
