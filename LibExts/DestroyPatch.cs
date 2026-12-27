using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.DynamicNameboards
{
    [HarmonyPatch(typeof(Ship), "OnDestroy")]
    public class DestroyPatch
    {
        static void Postfix(Ship __instance)
        {
            if (__instance != null)
            {
                ShipNameRegistry.ActiveShipNames.Remove(__instance);
            }
        }
    }
}
