using Newtonsoft.Json;
using System.Collections.Generic;

namespace BL.AdvancedNavalRework
{
    public class NavalRootData
    {
        public List<string> DataVersion { get; set; } = new List<string>();
        public List<FactionNavalData> Factions { get; set; } = new List<FactionNavalData>();
    }



    public class FactionNavalData
    {
        public string FactionName { get; set; }
        public string FactionPrefix { get; set; }
        public List<NamedShipEntry> Ships { get; set; } = new List<NamedShipEntry>();
        public FactionCaptainsGroup Captains { get; set; } = new FactionCaptainsGroup();
        public List<ShipTypeEntry> ShipTypes { get; set; } = new List<ShipTypeEntry>();
    }

    public class NamedShipEntry
    {
        public string ShipType { get; set; }
        public string ShipClass { get; set; }
        public string ShipName { get; set; }
        public string ShipCaptain { get; set; }
        public string ShipID { get; set; }
        public List<string> Maps { get; set; } = new List<string>();
    }

    public class FactionCaptainsGroup
    {
        public List<AdmiralEntry> MapAdmirals { get; set; } = new List<AdmiralEntry>();
        public List<AdmiralEntry> FleetAdmirals { get; set; } = new List<AdmiralEntry>();
        public List<CaptainEntry> ShipCaptains { get; set; } = new List<CaptainEntry>();
    }

    public class AdmiralEntry
    {
        public string ID { get; set; }
        public string Rank { get; set; }
        public string RankShort { get; set; }
        public string NameFull { get; set; }
        public string Gender { get; set; }
        public string Specialisation { get; set; }
        public string Description { get; set; }
        public List<Dictionary<string, object>> Effects { get; set; } = new List<Dictionary<string, object>>();
    }

    public class CaptainEntry
    {
        public string ID { get; set; }
        public string Rank { get; set; }
        public string RankShort { get; set; }
        public string NameFull { get; set; }
        public string Specialisation { get; set; }
        public string Gender { get; set; }
        public string Description { get; set; }
        public Dictionary<string, int> Skill { get; set; } = new Dictionary<string, int>();
    }

    public class ShipTypeEntry
    {
        public string ShipType { get; set; }
        public List<string> ShipNames { get; set; } = new List<string>();
        public string ShipIDConvention { get; set; }
        public List<ShipTypeClassEntry> ShipClass { get; set; } = new List<ShipTypeClassEntry>();
    }

    public class ShipTypeClassEntry
    {
        public string ShipClass { get; set; }
        public List<string> ShipNames { get; set; } = new List<string>();
        public string ShipIDConvention { get; set; }
    }
}
