using System;
using TMPro;
using UnityEngine;

namespace BL.AdvancedNavalRework
{
    public class NameboardController : MonoBehaviour
    {

        [Tooltip("Assign world-space TextMeshPro components placed along the hull...")]
        public Unit unit;

        [Tooltip("Assign world-space TextMeshPro components placed along the hull...")]
        public TextMeshPro[] hullTextMeshes;        
        
        [Tooltip("If true, prepends the faction prefix (e.g., 'BDF ' or 'PNS ') to the hull lettering.")]
        public bool includeFactionPrefix = false;

        [Tooltip("Default text if the unit has no custom name assigned in the Mission Editor.")]
        public string defaultHullText = "";
        public string ResolveFactionString()
        {
            Unit unit = GetComponentInParent<Unit>();

            if (unit == null || unit.NetworkHQ == null || unit.NetworkHQ.faction == null)
            {
                return "Neutral";
            }

            return unit.NetworkHQ.faction.factionName;
        }
        public Common.Faction ResolveFaction()
        {
            string factionString = ResolveFactionString();
            if (string.IsNullOrEmpty(factionString))
                return Common.Faction.Neutral;
            if (factionString.IndexOf("Boscali", StringComparison.OrdinalIgnoreCase) >= 0 || factionString.IndexOf("BDF", StringComparison.OrdinalIgnoreCase) >= 0)
                return Common.Faction.BDF;
            if (factionString.IndexOf("Primeva", StringComparison.OrdinalIgnoreCase) >= 0 || factionString.IndexOf("PALA", StringComparison.OrdinalIgnoreCase) >= 0)
                return Common.Faction.PALA;
            return Common.Faction.Neutral;
        }
        public void ApplyName(string customName)
        {
            string baseName = string.IsNullOrEmpty(customName) ? defaultHullText : customName;
            string finalHullText = baseName;
            Common.Faction faction = ResolveFaction();
            string factionPrefix = Common.GetFactionPrefix(faction);

            if (includeFactionPrefix && !string.IsNullOrEmpty(factionPrefix) && !string.IsNullOrEmpty(baseName))
            {
                finalHullText = $"{factionPrefix} {baseName}";
            }

            if (hullTextMeshes == null) return;
            foreach (var tmp in hullTextMeshes)
            {
                if (tmp != null)
                {
                    tmp.text = finalHullText;
                }
            }
        }
    }
}
