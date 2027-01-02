using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace BL.AdvancedNavalRework
{
    public class Common
    {
        public enum Faction { BDF, PALA, Neutral }
        public static string GetFactionPrefix(Faction faction)
        {
            if (faction == Faction.BDF) return "BDF";
            if (faction == Faction.PALA) return "PALA";
            return "MV";
        }
        public static bool HasExistingPrefix(string name, string factionPrefix)
        {
            return name.StartsWith(factionPrefix + " ", System.StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("HMS ", System.StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("USS ", System.StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("BDF ", System.StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("PNS ", System.StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("MV ", System.StringComparison.OrdinalIgnoreCase);
        }
        public static string StringToFactionKey(string factionString)
        {
            if (factionString.ToLower() == "bdf" || factionString.ToLower() == "boscali") return "Boscali";
            if (factionString.ToLower() == "pala" || factionString.ToLower() == "primeva") return "Primeva";
            return "Neutral";
        }
        public static Common.Faction StringToFaction(string factionString)
        {
            if (factionString.ToLower() == "bdf" || factionString.ToLower() == "boscali") return Common.Faction.BDF;
            if (factionString.ToLower() == "pala" || factionString.ToLower() == "primeva") return Common.Faction.PALA;
            return Common.Faction.Neutral;
        }
        public static string FactionToString(Common.Faction faction)
        {
            if (faction == Common.Faction.BDF) return "Boscali";
            if (faction == Common.Faction.PALA) return "Primeva";
            return "Neutral";
        }
    }
    public static class ShipInfoRegistry
    {
        public static readonly Dictionary<Ship, string> ActiveShipHullIDs = new Dictionary<Ship, string>();
        public static readonly Dictionary<string, string> CurrentMissionHullIDs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static readonly Dictionary<Ship, string> ActiveShipNames = new Dictionary<Ship, string>();
        public static readonly Dictionary<PersistentID, string> KillFeedShipNames = new Dictionary<PersistentID, string>();
        public static readonly Dictionary<string, string> CurrentMissionShipNames = new Dictionary<string, string>();
        public static readonly Dictionary<Ship, CaptainEntry> ActiveShipCaptains = new Dictionary<Ship, CaptainEntry>();
        public static readonly Dictionary<string, CaptainEntry> CurrentMissionCaptains = new Dictionary<string, CaptainEntry>();
        public static readonly Dictionary<string, AdmiralEntry> CurrentMissionFleetAdmirals = new Dictionary<string, AdmiralEntry>(StringComparer.OrdinalIgnoreCase);
        public static readonly Dictionary<string, AdmiralEntry> CurrentMissionMapAdmirals = new Dictionary<string, AdmiralEntry>(StringComparer.OrdinalIgnoreCase);

        public static string PendingKillFeedName = null;
        public static string PendingOriginalClass = null;

        public static void PrepareForRestart()
        {
            ActiveShipNames.Clear();
            ActiveShipCaptains.Clear();
            KillFeedShipNames.Clear();
            PendingKillFeedName = null;
            PendingOriginalClass = null;
            Plugin.Logger?.LogInfo("Mission restarted: preserving existing ship names and officers.");
        }
        public static void ResetForNewMission()
        {
            ShipInfoTools.ResetUsedNames();
            ActiveShipNames.Clear();
            ActiveShipCaptains.Clear();
            KillFeedShipNames.Clear();
            CurrentMissionShipNames.Clear();
            CurrentMissionCaptains.Clear();
            CurrentMissionFleetAdmirals.Clear();
            CurrentMissionMapAdmirals.Clear();
            PendingKillFeedName = null;
            PendingOriginalClass = null;
            Plugin.Logger?.LogInfo("New mission started: ship names, pools, and officers reset.");
        }
    }
}
