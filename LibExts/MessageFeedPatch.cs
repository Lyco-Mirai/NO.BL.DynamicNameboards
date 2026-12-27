using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.DynamicNameboards
{
    [HarmonyPatch(typeof(MessageFeed), "Enqueue")]
    public class MessageFeedPatch
    {
        static void Prefix(ref string text)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(ShipNameRegistry.PendingKillFeedName))
                return;

            string originalClass = ShipNameRegistry.PendingOriginalClass;
            if (!string.IsNullOrEmpty(originalClass) &&
                text.IndexOf(originalClass, StringComparison.OrdinalIgnoreCase) >= 0 &&
                text.IndexOf(ShipNameRegistry.PendingKillFeedName, StringComparison.OrdinalIgnoreCase) < 0)
            {
                text = text.Replace(originalClass, ShipNameRegistry.PendingKillFeedName);
            }

            ShipNameRegistry.PendingKillFeedName = null;
            ShipNameRegistry.PendingOriginalClass = null;
        }
    }
}
