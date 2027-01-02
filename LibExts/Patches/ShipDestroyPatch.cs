using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch(typeof(Ship), "OnDestroy")]
    public class ShipDestroyPatch
    {
        static void Postfix(Ship __instance)
        {
            if (__instance != null)
            {
                ShipInfoRegistry.ActiveShipNames.Remove(__instance);
            }
        }
    }
}
