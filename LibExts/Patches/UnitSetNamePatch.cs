using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch(typeof(Unit), "SetUnitName")]
    public class UnitSetNamePatch
    {
        static void Postfix(Unit __instance)
        {
            if (__instance is Ship ship &&
                ShipInfoRegistry.ActiveShipNames.TryGetValue(ship, out string rawName))
            {
                string shipHullID = ShipInfoTools.GetShipID(ship);
                string prefix = ShipInfoTools.GetFactionPrefix(ship);
                string fullDisplayName = Common.HasExistingPrefix(rawName, prefix)
                    ? rawName
                    : $"{prefix} {rawName} [{shipHullID}]";

                ship.unitName = fullDisplayName; // Sets the visible unit name when selecting in map or locking-on in game
            }
        }
    }
}
