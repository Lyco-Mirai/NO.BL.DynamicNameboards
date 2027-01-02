using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch(typeof(MessageFeed), "Enqueue")]
    public class MessageFeedPatch
    {
        static void Prefix(ref string text)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(ShipInfoRegistry.PendingKillFeedName))
                return;

            string originalClass = ShipInfoRegistry.PendingOriginalClass;
            if (!string.IsNullOrEmpty(originalClass) &&
                text.IndexOf(originalClass, StringComparison.OrdinalIgnoreCase) >= 0 &&
                text.IndexOf(ShipInfoRegistry.PendingKillFeedName, StringComparison.OrdinalIgnoreCase) < 0)
            {
                text = text.Replace(originalClass, ShipInfoRegistry.PendingKillFeedName);
            }

            ShipInfoRegistry.PendingKillFeedName = null;
            ShipInfoRegistry.PendingOriginalClass = null;
        }
    }
}
