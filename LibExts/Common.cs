using System;
using System.Collections.Generic;
using System.Text;

namespace BL.DynamicNameboards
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
    }
    public static class ShipNameRegistry
    {
        // Live Ship instances -> raw name (e.g. "Claymore")
        public static readonly Dictionary<Ship, string> ActiveShipNames = new Dictionary<Ship, string>();

        // PersistentID -> full killfeed string (e.g. "BDF Claymore [Shard Class Corvette]")
        public static readonly Dictionary<PersistentID, string> KillFeedShipNames = new Dictionary<PersistentID, string>();

        // Internal Editor ID (e.g. "Annex1") -> generated raw name for the current mission
        // Preserved on Restart, cleared on New Mission
        public static readonly Dictionary<string, string> CurrentMissionShipNames = new Dictionary<string, string>();

        // Temporary state captured right before a ship dies for MessageFeed fallback
        public static string PendingKillFeedName = null;
        public static string PendingOriginalClass = null;

        // Called on RESTART: clears live object references, but keeps CurrentMissionShipNames intact
        public static void PrepareForRestart()
        {
            ActiveShipNames.Clear();
            KillFeedShipNames.Clear();
            PendingKillFeedName = null;
            PendingOriginalClass = null;
            Plugin.Logger?.LogInfo("Mission restarted: preserving existing ship names.");
        }

        // Called on NEW MISSION / SCENE UNLOAD: wipes everything so fresh names are rolled
        public static void ResetForNewMission()
        {
            ShipNameGenerator.ResetUsedNames();
            ActiveShipNames.Clear();
            KillFeedShipNames.Clear();
            CurrentMissionShipNames.Clear();
            PendingKillFeedName = null;
            PendingOriginalClass = null;
            Plugin.Logger?.LogInfo("New mission started: ship name pools and session cache reset.");
        }
    }
    public static class ShipNameGenerator
    {

        private static readonly HashSet<string> UsedNames = new HashSet<string>();

        public static readonly Dictionary<Common.Faction, Dictionary<string, List<string>>> NamePools = new Dictionary<Common.Faction, Dictionary<string, List<string>>>
        {
            [Common.Faction.BDF] = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Carrier"] = new List<string> {
                    "Invincible", "Illustrious", "Leviathan", "Sovereign",
                    "Constitution","Vanguard","Majestic", "Valiant",
                    "Endeavour","Formidable","Albion","Bulwark","Ocean","Wasp",
                    "Gallipoli","Normandy","Annex", "Boscali",
                    "Illustrious", "Invincible", "Formidable"
                },
                ["LFD"] = new List<string> {
                    "Hornet", "Osprey", "Merlin", "Peregrine",
                    "Goshawk", "Sparrowhawk", "Harrier", "Falcon",
                    "Buzzard", "Yellowjacket", "Albatross"
                },
                ["Dreadnought"] = new List<string> {
                    "Dreadnought", "Bellerophon", "Superb", "Temeraire",
                    "Vangard", "St Vincent", "Collingwood", "Neptune", 
                    "Colossus", "Hercules", "Monarch"
                },
                ["Battleship"] = new List<string> {
                    "Iowa", "Texus", 
                    "Dreadnought", "King George V", "King Charles III", "Vanguard", 
                    "Agincourt", "Nelson", "Neptune", 
                    "Eminent Domain", "Dejanus", "Monarch", "Calamity",

                    "Sol", "Titan", "Jupiter",
                },
                ["Battlecruiser"] = new List<string> {
                    "Hood", "Hood II", "Prince of Wales", "Duke of Edinburgh",
                    "Hydra",

                    "Athena"
                },
                ["Cruiser"] = new List<string> {
                    "Princeps", "New York", "New York II"
                },
                ["Destroyer"] = new List<string> {
                    "Daring", "Darling", "Dauntless", "Diamond",
                    "Dutchess", "Dragon", "Defender", "Duncan",
                    "Dianna", "Dingo", "Reliant",
                    "Sheffield", "Birmingham", "Edinburgh","Gloucester",
                    "Portsmouth", "Southampton", "Plymouth", "Waymouth",
                    "Mountbatten", "Oxford", "Caimbrage", "Bournemouth",
                    "London", "Cardiff", "Hereford", "Glouchester",
                    "Liverpool", "Derry", "Belfast", "Swindon",
                    "Buckingham", "Bletchly", "Windsor", "Norwich",
                    "Lakenheath", "Sunderland", "Lancaster","Sutherland",
                    "Norfolk","Northumberland","Abberdeen","Glasgow",

                    "Aliceliese", "Nebulis"
                },
                ["Frigate"] = new List<string>
                {
                    "Sentinel", "Vigilant", "Protector", "Guardian",
                    "Watchman", "Ardent", "Active", "Antelope",
                    "Ambuscade",  "Avenger", "Montrose", "Northumberland",
                    "Sutherland", "Norfolk", "Marlborough", "Grafton",
                    "Lancaster", "Westminster", "Kent",
                    "Portland", "Richmond", "Iron Duke",
                    "Nightingale", "Alexander", "Argus", "Arianne"
                },
                ["Corvette"] = new List<string>
                {
                    "Dagger", "Rapier", "Sabre", "Cutlass",
                    "Stiletto", "Dirk", "Kirk", "Broadsword",
                    "Claymore", "Scimitar", "Gladius", "Longsword",
                    "Halberd", "Lance", "Flax", "Roselys",
                    "Drogou", "Aconit", "Lobelia", "Arabis",
                    "Burnet", "Rosebay", "Excalibur", "Durendal"
                },
                ["PatrolBoat"] = new List<string> { "PB-101", "PB-102", "PB-103", "PB-104", "PB-105", "PB-106", "PB-107", "PB-108", "PB-109", "PB-110", "PB-111", "PB-112" },
                ["Default"] = new List<string> {
                    "Horizon", "Resolution", "Triumph", "Victory",
                    "Renown", "Repulse", "Conqueror", "Courageous",
                    "Furious", "Glorious", "Hood", "Hood II"
                }
            },

            [Common.Faction.PALA] = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Hyperion"] = new List<string>
                {
                    "Redoubt", "Bastion", "Citadel", "Supremacy", "Revolution",
                    "Liberation", "Vostok", "Triumph", "Sovereignty", "October",
                    "Primeva", "Unbroken"
                },
                ["Annex"] = new List<string>
                {
                    "Conquest", "Dominion", "Titan", "Avalanche", "Onslaught",
                    "Juggernaut", "Vanguard", "Breakthrough", "Storm", "Landfall",
                    "Hammerblow", "Iron Wave", "Akagi", "Kaga"
                },
                ["Cursor"] = new List<string>
                {
                    "Harpy", "Vulture", "Wyvern", "Condor", "Kite",
                    "Gyrfalcon", "Steppe Eagle", "Raven", "Lammergeier", "Shrike",
                    "Nighthawk", "Skua"
                },
                ["Dynamo"] = new List<string>
                {
                    "Ironclad", "Hammer", "Crucible", "Tempest",
                    "Thunderbolt", "Volcano", "Monolith", "Goliath", "Foundry",
                    "Broadsword", "Hurricane", "Dynamite", "Dynamo"
                },
                ["Argus"] = new List<string>
                {
                    "Warden", "Bulwark", "Rampart", "Palisade", "Parapet",
                    "Aegis", "Sentinel", "Barricade", "Garrison", "Outpost",
                    "Granite", "Flint"
                },
                ["Shard"] = new List<string>
                {
                    "Viper", "Fang", "Talon", "Adder", "Cobra",
                    "Scorpion", "Mantis", "Wasp", "Asp", "Jackal",
                    "Lynx", "Piranha", 
                    "Solder", "Flux", "Wick", "Wire"
                },
                ["Surf"] = new List<string>
                {
                    "PK-201", "PK-202", "PK-203", "PK-204", "PK-205",
                    "PK-206", "PK-207", "PK-208", "PK-209", "PK-210",
                    "PK-211", "PK-212"
                },
                ["Default"] = new List<string>
                {
                    "Eclipse", "Obsidian", "Cyclone", "Nemesis", "Vengeance",
                    "Resolute", "Steadfast", "Defiant", "Indomitable", "Partisan"
                }
            },

            [Common.Faction.Neutral] = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Hyperion"] = new List<string>
                {
                    "Ocean Titan", "Global Explorer", "Pacific Sovereign", "Atlas Pioneer", "Southern Leviathan",
                    "Meridian Star", "Equatorial Dawn", "Pelagic Giant", "World Odyssey", "Grand Horizon"
                },
                ["Annex"] = new List<string>
                {
                    "Pacific Carrier", "Southern Horizon", "Atlantic Bridge", "Boreal Trader", "Continental Express",
                    "Oceanic Transporter", "Maritime Sun", "Island Lifter", "Tradewind", "Coastal Star"
                },
                ["Cursor"] = new List<string>
                {
                    "Seabird", "Petrel", "Shearwater", "Gannet", "Tern",
                    "Pelican", "Cormorant", "Skimmer", "Fulmar", "Kittiwake"
                },
                ["Dynamo"] = new List<string>
                {
                    "Albatross", "Pelagic", "Challenger", "Discovery", "Explorer",
                    "Nautilus", "Calypso", "Surveyor", "Bathysphere", "Oceanographer"
                },
                ["Argus"] = new List<string>
                {
                    "Meridian", "Solent", "Lifeline", "Samaritan", "Beacon",
                    "Lighthouse", "Harbor Shield", "Rescue One", "Guardian Spirit", "Safe Haven"
                },
                ["Shard"] = new List<string>
                {
                    "Sea Sprite", "Wave Runner", "Silver Wake", "Swift Current", "Bluefin",
                    "Marlin", "Dolphin", "Kingfisher", "Sea Breeze", "Whitecap"
                },
                ["Surf"] = new List<string>
                {
                    "Harbor Pilot 01", "Harbor Pilot 02", "Harbor Pilot 03", "Harbor Pilot 04", "Harbor Pilot 05",
                    "Port Authority 1", "Port Authority 2", "Port Authority 3", "Port Authority 4", "Port Authority 5"
                },
                ["Default"] = new List<string>
                {
                    "Pacific Star", "Southern Cross", "Aurora", "Atlas", "Vega",
                    "Polaris", "Altair", "Sirius", "Orion", "Cassiopeia"
                }
            }
        };

        static ShipNameGenerator()
        {
            var hyperionNames = new List<string>(NamePools[Common.Faction.BDF]["Carrier"]); hyperionNames.AddRange(new[] { "Boscali", "Queen Elizabeth III", "Enterprise", "Ark Royal", "Ark Royal II" }); NamePools[Common.Faction.BDF]["Hyperion"] = hyperionNames;
            var annexNames = new List<string>(NamePools[Common.Faction.BDF]["Carrier"]); annexNames.AddRange(new[] { "Annex", "Aegis", "Atlas", "Apex" }); NamePools[Common.Faction.BDF]["Annex"] = annexNames;
            var cursorNames = new List<string>(NamePools[Common.Faction.BDF]["LFD"]); cursorNames.AddRange(new[] { "Cursor", "Icon", "Device", "Driver" }); NamePools[Common.Faction.BDF]["Cursor"] = cursorNames;
            var dynamoNames = new List<string>(NamePools[Common.Faction.BDF]["Destroyer"]); dynamoNames.AddRange(new[] { "Semtex", "Claymore", "Defligrate", "Detonate" }); NamePools[Common.Faction.BDF]["Dynamo"] = dynamoNames;

            NamePools[Common.Faction.BDF]["Argus"] = NamePools[Common.Faction.BDF]["Frigate"];
            NamePools[Common.Faction.BDF]["Shard"] = NamePools[Common.Faction.BDF]["Corvette"];
            NamePools[Common.Faction.BDF]["Surf"] = NamePools[Common.Faction.BDF]["PatrolBoat"];
        }
        public static void RegisterShipNames(Common.Faction faction, string classKeyword, params string[] newNames)
        {
            var factionPools = NamePools[faction];
            if (!factionPools.TryGetValue(classKeyword, out List<string> list))
            {
                list = new List<string>();
                factionPools[classKeyword] = list;
            }

            foreach (string name in newNames)
            {
                if (!string.IsNullOrWhiteSpace(name) && !list.Contains(name))
                {
                    list.Add(name);
                }
            }
        }

        public static void ReplaceShipNames(Common.Faction faction, string classKeyword, params string[] replacementNames)
        {
            NamePools[faction][classKeyword] = new List<string>(replacementNames);
        }

        public static IReadOnlyList<string> GetNamesForClass(Common.Faction faction, string classKeyword)
        {
            if (NamePools[faction].TryGetValue(classKeyword, out List<string> list))
                return list.AsReadOnly();

            return Array.Empty<string>();
        }


        public static void ResetUsedNames() => UsedNames.Clear();

        public static string GetRandomName(Ship ship)
        {
            Common.Faction faction = ResolveFaction(ship);
            string className = ship.definition != null ? ship.definition.unitName : "Unknown";

            if (IsLCAC(className))
            {
                return GenerateUniqueLCACName(faction);
            }

            List<string> pool = ResolveClassPool(faction, className);
            var available = new List<string>();
            foreach (var name in pool)
            {
                if (!UsedNames.Contains(name))
                    available.Add(name);
            }

            if (available.Count == 0)
            {
                string fallback = $"{className}-{UnityEngine.Random.Range(10, 99)}";
                UsedNames.Add(fallback);
                return fallback;
            }

            string chosen = available[UnityEngine.Random.Range(0, available.Count)];
            UsedNames.Add(chosen);
            return chosen;
        }

        public static string GetFactionPrefix(Ship ship)
        {
            switch (ResolveFaction(ship))
            {
                case Common.Faction.BDF: return "BDF";
                case Common.Faction.PALA: return "PNS";
                default: return "MV";
            }
        }

        private static bool IsLCAC(string unitName)
        {
            return unitName.IndexOf("OTB-31", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   unitName.IndexOf("LCAC", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GenerateUniqueLCACName(Common.Faction faction)
        {
            string designation = faction == Common.Faction.BDF ? "LCAC" : "OTB";

            for (int attempt = 0; attempt < 50; attempt++)
            {
                int number = UnityEngine.Random.Range(1, 100);
                string candidate = $"{designation}-{number:D2}"; // e.g., "LCAC-07" for BDF, "OTB-42" for PALA

                if (!UsedNames.Contains(candidate))
                {
                    UsedNames.Add(candidate);
                    return candidate;
                }
            }

            string overflow = $"{designation}-{UnityEngine.Random.Range(100, 999)}";
            UsedNames.Add(overflow);
            return overflow;
        }

        public static Common.Faction ResolveFaction(Ship ship)
        {
            if (ship.NetworkHQ == null || ship.NetworkHQ.faction == null)
                return Common.Faction.Neutral;

            string factionName = ship.NetworkHQ.faction.factionName;

            if (factionName.IndexOf("Boscali", StringComparison.OrdinalIgnoreCase) >= 0 ||
                factionName.IndexOf("BDF", StringComparison.OrdinalIgnoreCase) >= 0)
                return Common.Faction.BDF;

            if (factionName.IndexOf("Primeva", StringComparison.OrdinalIgnoreCase) >= 0 ||
                factionName.IndexOf("PALA", StringComparison.OrdinalIgnoreCase) >= 0)
                return Common.Faction.PALA;

            return Common.Faction.Neutral;
        }

        private static List<string> ResolveClassPool(Common.Faction faction, string unitName)
        {
            var factionPools = NamePools[faction];

            foreach (var kvp in factionPools)
            {
                if (kvp.Key != "Default" &&
                    unitName.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return kvp.Value;
                }
            }

            return factionPools["Default"];
        }
    }
}
