using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch]
    public class CaptureDyingShipPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(Unit)))
            {
                if (m.Name == "ReportKilled" || m.Name == "UnitDisabled")
                    yield return m;
            }
        }

        static void Prefix(Unit __instance)
        {
            if (__instance is Ship ship &&
                ShipInfoRegistry.KillFeedShipNames.TryGetValue(ship.NetworkpersistentID, out string killFeedName))
            {
                ShipInfoRegistry.PendingKillFeedName = killFeedName;
                ShipInfoRegistry.PendingOriginalClass = ship.definition != null ? ship.definition.unitName : null;
            }
        }
    }
}
