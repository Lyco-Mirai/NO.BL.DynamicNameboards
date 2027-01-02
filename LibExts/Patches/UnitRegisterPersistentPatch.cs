using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace BL.AdvancedNavalRework
{

    [HarmonyPatch(typeof(Unit), "RegisterUnit")]
    public class UnitRegisterPersistentPatch
    {
        static void Postfix(Unit __instance)
        {
            if (__instance is Ship ship &&
                ShipInfoRegistry.KillFeedShipNames.TryGetValue(ship.NetworkpersistentID, out string killFeedName))
            {
                ShipSpawnPatch.AssignNameToPersistentUnit(ship.NetworkpersistentID, killFeedName);
            }
        }
    }
}
