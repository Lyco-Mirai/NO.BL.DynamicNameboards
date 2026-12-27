using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.DynamicNameboards
{
    [HarmonyPatch(typeof(Unit), "SetUnitName")]
    public class UnitSetNamePatch
    {
        static void Postfix(Unit __instance)
        {
            if (__instance is Ship ship &&
                ShipNameRegistry.ActiveShipNames.TryGetValue(ship, out string rawName))
            {
                string prefix = ShipNameGenerator.GetFactionPrefix(ship);
                string fullDisplayName = Common.HasExistingPrefix(rawName, prefix)
                    ? rawName
                    : $"{prefix} {rawName}";

                ship.unitName = fullDisplayName;
            }
        }
    }
}
