using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;

namespace BL.DynamicNameboards
{
    [HarmonyPatch(typeof(UnitMapIcon))]
    public class LabelPatch
    {
        // Matches e.g. <size=14> or <size=14.5> in Nuclear Option's original GetInfoText output
        private static readonly Regex SizeTagRegex = new Regex(@"<size=([0-9.]+)>", RegexOptions.IgnoreCase);

        [HarmonyPatch("GetInfoText")]
        [HarmonyPostfix]
        static void GetInfoTextPostfix(UnitMapIcon __instance, ref string __result)
        {
            if (__instance == null || !(__instance.unit is Ship ship)) return;

            if (ShipNameRegistry.ActiveShipNames.TryGetValue(ship, out string rawShipName))
            {
                string mapDisplayName = FormatMapName(ship, rawShipName);
                string shipClass = ship.definition != null ? ship.definition.unitName : "";

                // Detect the main text's actual size from __result (fallback to 14 if no tag is present)
                float mainSize = ExtractMainFontSize(__result, 14f);
                float subSize = (float)Math.Round(mainSize * 0.75f, 1);

                string header = $"{shipClass}\n<color=#CCCCCC>{mapDisplayName}</color>";

                int firstNewline = __result != null ? __result.IndexOf('\n') : -1;
                if (firstNewline >= 0)
                {
                    __result = header + __result.Substring(firstNewline);
                }
                else
                {
                    __result = header;
                }
            }
        }

        [HarmonyPatch("SetIcon")]
        [HarmonyPostfix]
        static void SetIconPostfix(UnitMapIcon __instance) => ApplyDirectIconLabel(__instance);

        [HarmonyPatch("UpdateIcon")]
        [HarmonyPostfix]
        static void UpdateIconPostfix(UnitMapIcon __instance) => ApplyDirectIconLabel(__instance);

        private static void ApplyDirectIconLabel(UnitMapIcon icon)
        {
            if (icon == null || !(icon.unit is Ship ship)) return;
            if (!ShipNameRegistry.ActiveShipNames.TryGetValue(ship, out string rawShipName)) return;

            TMP_Text tmpLabel = icon.GetComponentInChildren<TMP_Text>(true);
            if (tmpLabel != null)
            {
                string mapDisplayName = FormatMapName(ship, rawShipName);
                string shipClass = ship.definition != null ? ship.definition.unitName : "";

                float mainSize = ExtractMainFontSize(tmpLabel.text, tmpLabel.fontSize);
                float subSize = (float)Math.Round(mainSize * 0.75f, 1);

                tmpLabel.textWrappingMode = TextWrappingModes.NoWrap;
                tmpLabel.overflowMode = TextOverflowModes.Overflow;
                tmpLabel.text = $"{mapDisplayName}\n<size={subSize.ToString(CultureInfo.InvariantCulture)}><color=#CCCCCC>{shipClass}</color></size>";
            }
        }

        private static float ExtractMainFontSize(string text, float fallbackSize)
        {
            if (!string.IsNullOrEmpty(text))
            {
                Match match = SizeTagRegex.Match(text);
                if (match.Success && float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedSize))
                {
                    return parsedSize;
                }
            }
            return fallbackSize;
        }

        private static string FormatMapName(Ship ship, string rawShipName)
        {
            string prefix = ShipNameGenerator.GetFactionPrefix(ship);
            bool hasPrefix =
                rawShipName.StartsWith(prefix + " ", StringComparison.OrdinalIgnoreCase) ||
                rawShipName.StartsWith("HMS ", StringComparison.OrdinalIgnoreCase) ||
                rawShipName.StartsWith("USS ", StringComparison.OrdinalIgnoreCase) ||
                rawShipName.StartsWith("BDF ", StringComparison.OrdinalIgnoreCase) ||
                rawShipName.StartsWith("PNS ", StringComparison.OrdinalIgnoreCase) ||
                rawShipName.StartsWith("MV ", StringComparison.OrdinalIgnoreCase);

            return hasPrefix ? rawShipName : $"{prefix} {rawShipName}";
        }
    }

}
