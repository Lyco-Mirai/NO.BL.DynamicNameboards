using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch(typeof(KillDisplay), "DisplayKill")]
    public class KillDisplayPatch
    {
        static void Prefix(PersistentUnit killedUnit, out string __state)
        {
            __state = null;
            if (killedUnit == null) return;

            if (ShipInfoRegistry.KillFeedShipNames.TryGetValue(killedUnit.id, out string customKillName))
            {
                __state = killedUnit.unitName;
                killedUnit.unitName = customKillName;
            }
        }

        static void Postfix(PersistentUnit killedUnit, string __state)
        {
            if (__state != null && killedUnit != null)
            {
                killedUnit.unitName = __state;
            }
        }
    }
}
