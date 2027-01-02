using BepInEx;
using HarmonyLib;
using Newtonsoft.Json;
using NuclearOption.SavedMission;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using UnityEngine.SceneManagement;

namespace BL.AdvancedNavalRework
{
    public static class ShipInfoTools
    {
        public static readonly HashSet<string> UsedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> UsedHullIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> UsedCaptains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> UsedFleetAdmirals = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private const string UpperLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string LowerLetters = "abcdefghijklmnopqrstuvwxyz";
        private const string AnyAlphanumeric = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

        public static readonly Dictionary<string, FactionNavalData> FactionDatabase =
            new Dictionary<string, FactionNavalData>(StringComparer.OrdinalIgnoreCase);
        // MLonsdale Clean Re-write
        public static List<AdmiralEntry>? GetFactionMapAdmirals(Common.Faction faction)
        {
            if (FactionDatabase.Count == 0) { LoadDatabase(); }
            string factionKey = Common.FactionToString(faction);
            FactionNavalData? factionNavalData = FactionDatabase.TryGetValue(factionKey, out FactionNavalData data) ? data : null;
            return factionNavalData.Captains?.MapAdmirals;
        }
        public static List<AdmiralEntry>? GetFactionFleetAdmirals(Common.Faction faction)
        {
            if (FactionDatabase.Count == 0) { LoadDatabase(); }
            string factionKey = Common.FactionToString(faction);
            FactionNavalData? factionNavalData = FactionDatabase.TryGetValue(factionKey, out FactionNavalData data) ? data : null;
            return factionNavalData.Captains?.FleetAdmirals;
        }
        public static List<CaptainEntry>? GetFactionShipCaptains(Common.Faction faction)
        {
            if (FactionDatabase.Count == 0) { LoadDatabase(); }
            string factionKey = Common.FactionToString(faction);
            FactionNavalData? factionNavalData = FactionDatabase.TryGetValue(factionKey, out FactionNavalData data) ? data : null;
            return factionNavalData.Captains?.ShipCaptains;
        }
        public static string GetShipIDConvention(Ship ship)
        {
            if (ship == null) return "ID-###";

            FactionNavalData faction = GetFactionData(ship);
            string unitClass = ship.definition != null ? ship.definition.unitName.Trim() : string.Empty;

            if (faction?.ShipTypes == null || string.IsNullOrEmpty(unitClass))
                return "ID-###";

            var nestedClassMatch = faction.ShipTypes
                .Where(t => t.ShipClass != null)
                .SelectMany(t => t.ShipClass)
                .Where(sc => !string.IsNullOrEmpty(sc.ShipClass) &&
                             !string.IsNullOrEmpty(sc.ShipIDConvention) &&
                             unitClass.IndexOf(sc.ShipClass, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(sc => sc.ShipClass.Length)
                .FirstOrDefault();

            if (nestedClassMatch != null)
                return nestedClassMatch.ShipIDConvention;

            var directTypeMatch = faction.ShipTypes
                .Where(t => !string.IsNullOrEmpty(t.ShipType) &&
                            !string.IsNullOrEmpty(t.ShipIDConvention) &&
                            unitClass.IndexOf(t.ShipType, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(t => t.ShipType.Length)
                .FirstOrDefault();

            if (directTypeMatch != null)
                return directTypeMatch.ShipIDConvention;

            return "ID-###";
        }
        public static string GetShipID(Ship ship)
        {
            string? shipID = (!string.IsNullOrEmpty(ship.NetworkUniqueName) && ShipInfoRegistry.CurrentMissionHullIDs.TryGetValue(ship.NetworkUniqueName, out string hullId)) ? hullId : null;
            if (shipID == null) { shipID = GenerateShipID(ship); RegisterShipID(ship, shipID); }
            return shipID;
        }
        public static string GenerateShipID(Ship ship)
        {
            string convention = GetShipIDConvention(ship);
            return GenerateShipID(convention);
        }
        public static string GenerateShipID(string convention)
        {
            if (string.IsNullOrEmpty(convention)) return $"ID-{UnityEngine.Random.Range(100, 999)}";
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var sb = new StringBuilder(convention.Length);
                foreach (char c in convention)
                {
                    switch (c)
                    {
                        case '#':
                            sb.Append((char)('0' + UnityEngine.Random.Range(0, 10)));
                            break;
                        case '$':
                            sb.Append(UpperLetters[UnityEngine.Random.Range(0, UpperLetters.Length)]);
                            break;
                        case '@':
                            sb.Append(LowerLetters[UnityEngine.Random.Range(0, LowerLetters.Length)]);
                            break;
                        case '*':
                            sb.Append(AnyAlphanumeric[UnityEngine.Random.Range(0, AnyAlphanumeric.Length)]);
                            break;
                        default:
                            sb.Append(c);
                            break;
                    }
                }
                string candidate = sb.ToString();
                if (!UsedHullIDs.Contains(candidate))
                {
                    UsedHullIDs.Add(candidate);
                    return candidate;
                }
            }
            return $"{convention}-{UnityEngine.Random.Range(100, 999)}";
        }
        public static void RegisterShipID(Ship ship, string newHullId)
        {
            string cleanNewId = newHullId.Trim();
            string uniqueId = ship.NetworkUniqueName;

            var allShipIDs = ShipInfoRegistry.CurrentMissionHullIDs.Where(id => id.Key == uniqueId).ToList();
            var keysToRemove = new List<string>();
            foreach (KeyValuePair<string, string> _x in allShipIDs)
            {
                if (string.Equals(_x.Key, ship.NetworkUniqueName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(_x.Value, newHullId, StringComparison.OrdinalIgnoreCase))
                {
                    keysToRemove.Add(_x.Key);
                }
            }

            foreach (string key in keysToRemove)
            {
                ShipInfoRegistry.CurrentMissionHullIDs.Remove(key);
            }

            ShipInfoRegistry.CurrentMissionHullIDs[ship.NetworkUniqueName] = newHullId;
        }
        // AI Written
        public static void LoadDatabase()
        {
            FactionDatabase.Clear();

            Assembly pluginAssembly = Assembly.GetExecutingAssembly();
            string pluginFolder = Path.GetDirectoryName(pluginAssembly.Location);
            string targetJsonPath = Path.Combine(pluginFolder, "CfgShips.json");

            string embeddedJson = ReadEmbeddedCfgShips(pluginAssembly);

            if (!File.Exists(targetJsonPath))
            {
                if (!string.IsNullOrEmpty(embeddedJson))
                {
                    File.WriteAllText(targetJsonPath, embeddedJson);
                    Plugin.Logger?.LogInfo($"Created default CfgShips.json at: {targetJsonPath}");
                }
                else
                {
                    Plugin.Logger?.LogError($"CfgShips.json not found at {targetJsonPath} and embedded resource is missing!");
                    return;
                }
            }
            else if (!string.IsNullOrEmpty(embeddedJson))
            {
                CheckAndMergeNewerInternalData(embeddedJson, targetJsonPath);
            }

            if (File.Exists(targetJsonPath))
            {
                LoadJsonFile(targetJsonPath);
            }

            if (Directory.Exists(Paths.PluginPath))
            {
                foreach (string extraFile in Directory.GetFiles(Paths.PluginPath, "*.naval.json", SearchOption.AllDirectories))
                {
                    LoadJsonFile(extraFile);
                }
            }

            Plugin.Logger?.LogInfo($"Naval database loaded with {FactionDatabase.Count} faction(s).");
        }
        private static string ReadEmbeddedCfgShips(Assembly assembly)
        {
            try
            {
                string resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(r => r.EndsWith("CfgShips.json", StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrEmpty(resourceName))
                {
                    Plugin.Logger?.LogWarning("Embedded resource 'CfgShips.json' not found in DLL.");
                    return null;
                }

                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                using (StreamReader reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to read embedded CfgShips.json: {ex.Message}");
                return null;
            }
        }
        private static void CheckAndMergeNewerInternalData(string embeddedJson, string externalPath)
        {
            try
            {
                NavalRootData internalData = JsonConvert.DeserializeObject<NavalRootData>(embeddedJson);
                NavalRootData externalData = JsonConvert.DeserializeObject<NavalRootData>(File.ReadAllText(externalPath));

                if (internalData == null || externalData == null) return;

                System.Version internalVer = ParseDataVersion(internalData.DataVersion);
                System.Version externalVer = ParseDataVersion(externalData.DataVersion);

                if (internalVer <= externalVer)
                    return;

                Plugin.Logger?.LogInfo($"Updating CfgShips.json from DataVersion {externalVer} to {internalVer} (appending new entries only)...");

                bool changed = false;

                foreach (var intFaction in internalData.Factions)
                {
                    if (string.IsNullOrWhiteSpace(intFaction.FactionName)) continue;

                    var extFaction = externalData.Factions.FirstOrDefault(
                        f => f.FactionName.Equals(intFaction.FactionName, StringComparison.OrdinalIgnoreCase));

                    if (extFaction == null)
                    {
                        externalData.Factions.Add(intFaction);
                        changed = true;
                        continue;
                    }

                    foreach (var intShip in intFaction.Ships)
                    {
                        if (!string.IsNullOrWhiteSpace(intShip.ShipName) &&
                            !extFaction.Ships.Any(s => s.ShipName.Equals(intShip.ShipName, StringComparison.OrdinalIgnoreCase)))
                        {
                            extFaction.Ships.Add(intShip);
                            changed = true;
                        }
                    }
                    if (intFaction.Captains != null)
                    {
                        if (extFaction.Captains == null)
                            extFaction.Captains = new FactionCaptainsGroup();

                        foreach (var intMapAdm in intFaction.Captains.MapAdmirals)
                        {
                            if (!string.IsNullOrWhiteSpace(intMapAdm.NameFull) &&
                                !extFaction.Captains.MapAdmirals.Any(a => a.NameFull.Equals(intMapAdm.NameFull, StringComparison.OrdinalIgnoreCase)))
                            {
                                extFaction.Captains.MapAdmirals.Add(intMapAdm);
                                changed = true;
                            }
                        }

                        foreach (var intFleetAdm in intFaction.Captains.FleetAdmirals)
                        {
                            if (!string.IsNullOrWhiteSpace(intFleetAdm.NameFull) &&
                                !extFaction.Captains.FleetAdmirals.Any(a => a.NameFull.Equals(intFleetAdm.NameFull, StringComparison.OrdinalIgnoreCase)))
                            {
                                extFaction.Captains.FleetAdmirals.Add(intFleetAdm);
                                changed = true;
                            }
                        }

                        foreach (var intCap in intFaction.Captains.ShipCaptains)
                        {
                            if (!string.IsNullOrWhiteSpace(intCap.NameFull) &&
                                !extFaction.Captains.ShipCaptains.Any(c => c.NameFull.Equals(intCap.NameFull, StringComparison.OrdinalIgnoreCase)))
                            {
                                extFaction.Captains.ShipCaptains.Add(intCap);
                                changed = true;
                            }
                        }
                    }
                    foreach (var intType in intFaction.ShipTypes)
                    {
                        if (string.IsNullOrWhiteSpace(intType.ShipType)) continue;

                        var extType = extFaction.ShipTypes.FirstOrDefault(
                            t => t.ShipType.Equals(intType.ShipType, StringComparison.OrdinalIgnoreCase));

                        if (extType == null)
                        {
                            extFaction.ShipTypes.Add(intType);
                            changed = true;
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(extType.ShipIDConvention) && !string.IsNullOrWhiteSpace(intType.ShipIDConvention))
                        {
                            extType.ShipIDConvention = intType.ShipIDConvention;
                            changed = true;
                        }

                        foreach (string name in intType.ShipNames)
                        {
                            if (!string.IsNullOrWhiteSpace(name) &&
                                !extType.ShipNames.Any(n => n.Equals(name, StringComparison.OrdinalIgnoreCase)))
                            {
                                extType.ShipNames.Add(name);
                                changed = true;
                            }
                        }

                        if (intType.ShipClass != null)
                        {
                            if (extType.ShipClass == null)
                                extType.ShipClass = new List<ShipTypeClassEntry>();

                            foreach (var intSub in intType.ShipClass)
                            {
                                if (string.IsNullOrWhiteSpace(intSub.ShipClass)) continue;

                                var extSub = extType.ShipClass.FirstOrDefault(
                                    sc => sc.ShipClass.Equals(intSub.ShipClass, StringComparison.OrdinalIgnoreCase));

                                if (extSub == null)
                                {
                                    extType.ShipClass.Add(intSub);
                                    changed = true;
                                    continue;
                                }

                                if (string.IsNullOrWhiteSpace(extSub.ShipIDConvention) && !string.IsNullOrWhiteSpace(intSub.ShipIDConvention))
                                {
                                    extSub.ShipIDConvention = intSub.ShipIDConvention;
                                    changed = true;
                                }

                                foreach (string subName in intSub.ShipNames)
                                {
                                    if (!string.IsNullOrWhiteSpace(subName) &&
                                        !extSub.ShipNames.Any(n => n.Equals(subName, StringComparison.OrdinalIgnoreCase)))
                                    {
                                        extSub.ShipNames.Add(subName);
                                        changed = true;
                                    }
                                }
                            }
                        }
                    }
                }
                externalData.DataVersion = new List<string>(internalData.DataVersion);
                if (changed || internalVer > externalVer)
                {
                    File.WriteAllText(externalPath, JsonConvert.SerializeObject(externalData, Newtonsoft.Json.Formatting.Indented));
                    Plugin.Logger?.LogInfo($"Successfully merged new entries into {Path.GetFileName(externalPath)} (now v{internalVer}).");
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to merge DataVersion updates into CfgShips.json: {ex.Message}");
            }
        }
        private static System.Version ParseDataVersion(List<string> versionArray)
        {
            if (versionArray != null)
            {
                foreach (string raw in versionArray)
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string cleaned = raw.Trim().TrimStart('v', 'V');
                    if (!cleaned.Contains("."))
                        cleaned += ".0";
                    if (System.Version.TryParse(cleaned, out System.Version parsed))
                        return parsed;
                }
            }

            return new System.Version(0, 0, 0);
        }
        public static void ExtractEmbeddedCfgShips(Assembly assembly, string destinationPath)
        {
            try
            {
                string resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(r => r.EndsWith("CfgShips.json", StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrEmpty(resourceName))
                {
                    Plugin.Logger?.LogError("Embedded resource 'CfgShips.json' not found in DLL! Make sure Build Action is set to 'Embedded Resource'.");
                    return;
                }

                using (Stream stream = assembly.GetManifestResourceStream(resourceName))
                using (StreamReader reader = new StreamReader(stream))
                {
                    string defaultJson = reader.ReadToEnd();
                    File.WriteAllText(destinationPath, defaultJson);
                    Plugin.Logger?.LogInfo($"Created default CfgShips.json next to plugin DLL at: {destinationPath}");
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to extract default CfgShips.json: {ex.Message}");
            }
        }
        public static void LoadJsonFile(string filePath)
        {
            try
            {
                string json = File.ReadAllText(filePath);
                NavalRootData data = JsonConvert.DeserializeObject<NavalRootData>(json);
                if (data?.Factions == null) return;

                foreach (var faction in data.Factions)
                {
                    if (string.IsNullOrWhiteSpace(faction.FactionName)) continue;

                    if (!FactionDatabase.TryGetValue(faction.FactionName, out FactionNavalData existing))
                    {
                        FactionDatabase[faction.FactionName] = faction;
                    }
                    else
                    {
                        existing.Ships.AddRange(faction.Ships);

                        if (faction.Captains != null)
                        {
                            existing.Captains.MapAdmirals.AddRange(faction.Captains.MapAdmirals);
                            existing.Captains.FleetAdmirals.AddRange(faction.Captains.FleetAdmirals);
                            existing.Captains.ShipCaptains.AddRange(faction.Captains.ShipCaptains);
                        }

                        foreach (var incomingType in faction.ShipTypes)
                        {
                            var match = existing.ShipTypes.FirstOrDefault(
                                t => t.ShipType.Equals(incomingType.ShipType, StringComparison.OrdinalIgnoreCase));

                            if (match == null)
                            {
                                existing.ShipTypes.Add(incomingType);
                            }
                            else
                            {
                                foreach (string n in incomingType.ShipNames)
                                    if (!string.IsNullOrWhiteSpace(n) && !match.ShipNames.Contains(n))
                                        match.ShipNames.Add(n);

                                if (incomingType.ShipClass != null)
                                {
                                    foreach (var incomingSub in incomingType.ShipClass)
                                    {
                                        var subMatch = match.ShipClass.FirstOrDefault(
                                            sc => sc.ShipClass.Equals(incomingSub.ShipClass, StringComparison.OrdinalIgnoreCase));

                                        if (subMatch == null)
                                        {
                                            match.ShipClass.Add(incomingSub);
                                        }
                                        else
                                        {
                                            foreach (string n in incomingSub.ShipNames)
                                                if (!string.IsNullOrWhiteSpace(n) && !subMatch.ShipNames.Contains(n))
                                                    subMatch.ShipNames.Add(n);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                Plugin.Logger?.LogInfo($"Loaded naval JSON: {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to parse naval JSON '{filePath}': {ex.Message}");
            }
        }
        public static void ResetUsedNames()
        {
            UsedNames.Clear();
            UsedHullIDs.Clear();
            UsedCaptains.Clear();
            UsedFleetAdmirals.Clear();
        }
        public static FactionNavalData GetFactionData(Ship ship)
        {
            if (FactionDatabase.Count == 0)
            {
                LoadDatabase();
            }

            string key = ResolveFactionKey(ship);
            return FactionDatabase.TryGetValue(key, out FactionNavalData data) ? data : null;
        }
        public static string GetFactionPrefix(Ship ship)
        {
            var data = GetFactionData(ship);
            if (data != null && !string.IsNullOrEmpty(data.FactionPrefix))
                return data.FactionPrefix;

            string key = ResolveFactionKey(ship);
            if (key.Equals("BDF", StringComparison.OrdinalIgnoreCase)) return "BDF";
            if (key.Equals("PALA", StringComparison.OrdinalIgnoreCase)) return "PNS";
            return "MV";
        }
        public static void ResolveShipIdentity(Ship ship, out string rawName, out string hullId, out CaptainEntry captain)
        {
            rawName = null;
            hullId = null;
            captain = null;
            if (ship == null) return;

            string uniqueId = ship.NetworkUniqueName;
            FactionNavalData faction = GetFactionData(ship);
            string unitClass = ship.definition != null ? ship.definition.unitName : "Unknown";
            string currentMap = SceneManager.GetActiveScene().name;

            string editorOverride = EditorShipNameStore.GetCustomName(uniqueId);
            if (!string.IsNullOrEmpty(editorOverride))
            {
                rawName = editorOverride;
                hullId = UsedHullIDs.Contains(rawName)
                    ? rawName
                    : GetShipID(ship);

                if (ContainsShipIdToken(rawName))
                {
                    rawName = ReplaceShipIdToken(rawName, hullId);
                }

                captain = ShipCapitanPicker(ship, rawName);
                return;
            }

            if (!string.IsNullOrEmpty(uniqueId) &&
                ShipInfoRegistry.CurrentMissionShipNames.TryGetValue(uniqueId, out string cachedName))
            {
                rawName = cachedName;
                if (!ShipInfoRegistry.CurrentMissionHullIDs.TryGetValue(uniqueId, out hullId))
                {
                    hullId = UsedHullIDs.Contains(rawName)
                        ? rawName
                        : GetShipID(ship);
                    ShipInfoRegistry.CurrentMissionHullIDs[uniqueId] = hullId;
                }
                if (!ShipInfoRegistry.CurrentMissionCaptains.TryGetValue(uniqueId, out captain))
                {
                    captain = ShipCapitanPicker(ship, rawName);
                }
                return;
            }

            if (faction?.Ships != null && faction.Ships.Count > 0)
            {
                var matchingPredefined = faction.Ships
                    .Where(s => !string.IsNullOrWhiteSpace(s.ShipName) &&
                                !UsedNames.Contains(s.ShipName) &&
                                !string.IsNullOrEmpty(s.ShipClass) &&
                                unitClass.IndexOf(s.ShipClass, StringComparison.OrdinalIgnoreCase) >= 0 &&
                                (s.Maps == null || s.Maps.Count == 0 ||
                                 s.Maps.Any(m => m.Equals("ANY", StringComparison.OrdinalIgnoreCase) ||
                                                 currentMap.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0)))
                    .ToList();

                if (matchingPredefined.Count > 0)
                {
                    var pickedShip = matchingPredefined[UnityEngine.Random.Range(0, matchingPredefined.Count)];
                    rawName = pickedShip.ShipName;

                    if (!string.IsNullOrWhiteSpace(pickedShip.ShipID))
                    {
                        hullId = pickedShip.ShipID;
                        UsedHullIDs.Add(hullId);
                    }
                    else
                    {
                        hullId = UsedHullIDs.Contains(rawName)
                            ? rawName
                            : GetShipID(ship);
                    }

                    if (ContainsShipIdToken(rawName))
                    {
                        rawName = ReplaceShipIdToken(rawName, hullId);
                    }

                    UsedNames.Add(rawName);

                    var captainPool = faction.Captains?.ShipCaptains;
                    if (captainPool != null && !string.IsNullOrWhiteSpace(pickedShip.ShipCaptain))
                    {
                        captain = captainPool.FirstOrDefault(
                            c => c.NameFull.Equals(pickedShip.ShipCaptain, StringComparison.OrdinalIgnoreCase));
                    }

                    if (captain == null)
                    {
                        captain = ShipCapitanPicker(ship, null);
                    }
                    else
                    {
                        UsedCaptains.Add(captain.NameFull);
                        if (!string.IsNullOrEmpty(uniqueId))
                            ShipInfoRegistry.CurrentMissionCaptains[uniqueId] = captain;
                    }

                    if (!string.IsNullOrEmpty(uniqueId))
                    {
                        ShipInfoRegistry.CurrentMissionShipNames[uniqueId] = rawName;
                        ShipInfoRegistry.CurrentMissionHullIDs[uniqueId] = hullId;
                    }

                    return;
                }
            }

            rawName = GetRandomName(ship);
            hullId = UsedHullIDs.Contains(rawName)
                ? rawName
                : GetShipID(ship);

            if (ContainsShipIdToken(rawName))
            {
                rawName = ReplaceShipIdToken(rawName, hullId);
            }

            captain = ShipCapitanPicker(ship, null);

            if (!string.IsNullOrEmpty(uniqueId) && !string.IsNullOrEmpty(rawName))
            {
                ShipInfoRegistry.CurrentMissionShipNames[uniqueId] = rawName;
                ShipInfoRegistry.CurrentMissionHullIDs[uniqueId] = hullId;
            }
        }
        public static string GetRandomName(Ship ship)
        {
            FactionNavalData faction = GetFactionData(ship);
            string unitClass = ship.definition != null ? ship.definition.unitName : "Unknown";

            if (faction == null)
                return GetShipID(ship);

            var matchingTypes = faction.ShipTypes
                .Where(t => MatchesShipType(t.ShipType, unitClass, ship))
                .ToList();

            if (matchingTypes.Count > 0)
            {
                var nestedClassMatch = matchingTypes
                    .Where(t => t.ShipClass != null)
                    .SelectMany(t => t.ShipClass)
                    .FirstOrDefault(sc => !string.IsNullOrEmpty(sc.ShipClass) &&
                                          unitClass.IndexOf(sc.ShipClass, StringComparison.OrdinalIgnoreCase) >= 0);

                var pool = new List<string>();
                if (nestedClassMatch?.ShipNames != null)
                    pool.AddRange(nestedClassMatch.ShipNames);

                pool.AddRange(matchingTypes.SelectMany(t => t.ShipNames));

                string convention = !string.IsNullOrEmpty(nestedClassMatch?.ShipIDConvention)
                    ? nestedClassMatch.ShipIDConvention
                    : matchingTypes.FirstOrDefault(t => !string.IsNullOrEmpty(t.ShipIDConvention))?.ShipIDConvention;

                string resolved = PickFromPoolOrConvention(pool, convention, ship, unitClass);
                if (!string.IsNullOrEmpty(resolved))
                    return resolved;
            }

            return GetShipID(ship);
        }
        public static CaptainEntry PickUnusedOrRecycleCaptain(List<CaptainEntry> candidates)
        {
            var available = candidates.Where(c => !UsedCaptains.Contains(c.NameFull)).ToList();

            if (available.Count == 0)
            {
                foreach (var c in candidates)
                    UsedCaptains.Remove(c.NameFull);

                available = candidates;
            }

            return available[UnityEngine.Random.Range(0, available.Count)];
        }
        public static AdmiralEntry GetOrAssignMapAdmiral(Ship ship)
        {
            string factionKey = ResolveFactionKey(ship);
            if (ShipInfoRegistry.CurrentMissionMapAdmirals.TryGetValue(factionKey, out AdmiralEntry existing))
                return existing;
            FactionNavalData faction = GetFactionData(ship);
            var pool = faction?.Captains?.MapAdmirals;
            if (pool == null || pool.Count == 0) return null;
            AdmiralEntry chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
            ShipInfoRegistry.CurrentMissionMapAdmirals[factionKey] = chosen;
            return chosen;
        }
        public static AdmiralEntry GetOrAssignFleetAdmiral(Ship ship)
        {
            string factionKey = ResolveFactionKey(ship);
            string groupKey = $"{factionKey}Group{ship.NetworkunitGroupId}";
            if (ShipInfoRegistry.CurrentMissionFleetAdmirals.TryGetValue(groupKey, out AdmiralEntry existing))
                return existing;
            FactionNavalData faction = GetFactionData(ship);
            var pool = faction?.Captains?.FleetAdmirals;
            if (pool == null || pool.Count == 0) return null;
            var available = pool.Where(a => !UsedFleetAdmirals.Contains(a.NameFull)).ToList();
            if (available.Count == 0)
            {
                UsedFleetAdmirals.Clear();
                available = pool;
            }
            AdmiralEntry chosen = available[UnityEngine.Random.Range(0, available.Count)];
            UsedFleetAdmirals.Add(chosen.NameFull);
            ShipInfoRegistry.CurrentMissionFleetAdmirals[groupKey] = chosen;
            return chosen;
        }
        public static CaptainEntry ShipCapitanPicker(Ship ship, string assignedShipName = null)
        {
            if (ship == null) return null;

            string uniqueId = ship.NetworkUniqueName;
            if (!string.IsNullOrEmpty(uniqueId) &&
                ShipInfoRegistry.CurrentMissionCaptains.TryGetValue(uniqueId, out CaptainEntry cached))
            {
                return cached;
            }

            FactionNavalData faction = GetFactionData(ship);
            var pool = faction?.Captains?.ShipCaptains;
            if (pool == null || pool.Count == 0) return null;

            string unitClass = ship.definition != null ? ship.definition.unitName : "";
            CaptainEntry chosen = null;

            if (!string.IsNullOrEmpty(assignedShipName))
            {
                var namedShip = faction.Ships.FirstOrDefault(
                    s => s.ShipName.Equals(assignedShipName, StringComparison.OrdinalIgnoreCase) &&
                         !string.IsNullOrWhiteSpace(s.ShipCaptain));

                if (namedShip != null)
                {
                    chosen = pool.FirstOrDefault(c => c.NameFull.Equals(namedShip.ShipCaptain, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (chosen == null && !string.IsNullOrWhiteSpace(unitClass))
            {
                string primaryClassPart = ExtactShipClassName(unitClass);
                var exactClassMatches = pool
                    .Where(c => !string.IsNullOrWhiteSpace(c.Specialisation) &&
                                c.Specialisation.Equals(primaryClassPart, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (exactClassMatches.Count > 0)
                {
                    chosen = PickUnusedOrRecycleCaptain(exactClassMatches);
                }
            }

            if (chosen == null)
            {
                var broadTypeMatches = pool
                    .Where(c => MatchesBroadShipType(c.Specialisation, unitClass, ship))
                    .ToList();

                if (broadTypeMatches.Count > 0)
                {
                    chosen = PickUnusedOrRecycleCaptain(broadTypeMatches);
                }
            }

            if (chosen != null)
            {
                UsedCaptains.Add(chosen.NameFull);
                if (!string.IsNullOrEmpty(uniqueId))
                    ShipInfoRegistry.CurrentMissionCaptains[uniqueId] = chosen;
            }

            return chosen;
        }
        public static string ExtactShipClassName(string unitClass)
        {
            string trimmed = unitClass.Trim();
            int spaceIndex = trimmed.IndexOf(' ');
            return spaceIndex > 0 ? trimmed.Substring(0, spaceIndex) : trimmed;
        }
        public static bool MatchesShipType(string shipType, string unitClass, Ship ship)
        {
            if (string.IsNullOrEmpty(shipType)) return false;

            if (unitClass.IndexOf(shipType, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (shipType.Equals("PatrolBoat", StringComparison.OrdinalIgnoreCase) &&
                unitClass.IndexOf("Surf", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if ((shipType.Equals("LCAC", StringComparison.OrdinalIgnoreCase) ||
                 shipType.Equals("Hovercraft", StringComparison.OrdinalIgnoreCase)) &&
                unitClass.IndexOf("OTB-31", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (shipType.Equals("Carrier", StringComparison.OrdinalIgnoreCase) &&
                ship.GetAirbase() != null &&
                unitClass.IndexOf("Cursor", StringComparison.OrdinalIgnoreCase) < 0 &&
                unitClass.IndexOf("LFD", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return true;
            }

            return false;
        }
        public static bool MatchesBroadShipType(string spec, string unitClass, Ship ship)
        {
            if (string.IsNullOrWhiteSpace(spec)) return false;
            if (unitClass.IndexOf(spec, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (spec.Equals("LFD", StringComparison.OrdinalIgnoreCase) &&
            unitClass.IndexOf("Cursor", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (spec.Equals("Carrier", StringComparison.OrdinalIgnoreCase) &&
            (unitClass.IndexOf("Hyperion", StringComparison.OrdinalIgnoreCase) >= 0 ||
            unitClass.IndexOf("Annex", StringComparison.OrdinalIgnoreCase) >= 0 ||
            ship.GetAirbase() != null))
                return true;
            if (spec.Equals("Destroyer", StringComparison.OrdinalIgnoreCase) &&
            unitClass.IndexOf("Dynamo", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (spec.Equals("Frigate", StringComparison.OrdinalIgnoreCase) &&
            unitClass.IndexOf("Argus", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (spec.Equals("Corvette", StringComparison.OrdinalIgnoreCase) &&
            unitClass.IndexOf("Shard", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if ((spec.Equals("PatrolBoat", StringComparison.OrdinalIgnoreCase) ||
            spec.Equals("Patrol Boat", StringComparison.OrdinalIgnoreCase)) &&
            unitClass.IndexOf("Surf", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if ((spec.Equals("LCAC", StringComparison.OrdinalIgnoreCase) ||
            spec.Equals("Hovercraft", StringComparison.OrdinalIgnoreCase)) &&
            unitClass.IndexOf("OTB-31", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }
        public static string PickFromPoolOrConvention(List<string> rawPool, string convention, Ship ship, string unitClass)
        {
            var cleaned = rawPool
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var available = cleaned.Where(n => ContainsShipIdToken(n) || !UsedNames.Contains(n)).ToList();

            if (available.Count == 0 && cleaned.Count > 0)
            {
                var aliveNames = new HashSet<string>(ShipInfoRegistry.ActiveShipNames.Values, StringComparer.OrdinalIgnoreCase);
                foreach (string n in cleaned)
                {
                    UsedNames.Remove(n);
                    if (!aliveNames.Contains(n))
                        available.Add(n);
                }
            }

            if (available.Count > 0)
            {
                string chosen = available[UnityEngine.Random.Range(0, available.Count)];

                if (ContainsShipIdToken(chosen))
                {
                    string resolvedConvention = !string.IsNullOrEmpty(convention) ? convention : GetShipIDConvention(ship);
                    string generatedId = !string.IsNullOrEmpty(resolvedConvention)
                        ? GenerateShipID(resolvedConvention)
                        : GenerateShipID(ship);

                    RecordGeneratedHullID(ship, generatedId);
                    return ReplaceShipIdToken(chosen, generatedId);
                }

                UsedNames.Add(chosen);
                return chosen;
            }

            string fallbackId = !string.IsNullOrEmpty(convention)
                ? GenerateShipID(convention)
                : GenerateShipID(ship);

            RecordGeneratedHullID(ship, fallbackId);
            return fallbackId;
        }
        public static void RecordGeneratedHullID(Ship ship, string hullId)
        {
            if (ship == null || string.IsNullOrEmpty(hullId)) return;

            ShipInfoRegistry.ActiveShipHullIDs[ship] = hullId;
            if (!string.IsNullOrEmpty(ship.NetworkUniqueName))
            {
                ShipInfoRegistry.CurrentMissionHullIDs[ship.NetworkUniqueName] = hullId;
            }
        }
        public static bool ContainsShipIdToken(string value)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf("!SHIP_ID!", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        public static string ReplaceShipIdToken(string template, string hullId)
        {
            int idx = template.IndexOf("!SHIP_ID!", StringComparison.OrdinalIgnoreCase);
            while (idx >= 0)
            {
                template = template.Remove(idx, "!SHIP_ID!".Length).Insert(idx, hullId);
                idx = template.IndexOf("!SHIP_ID!", idx + hullId.Length, StringComparison.OrdinalIgnoreCase);
            }
            return template;
        }
        public static string ResolveFactionKey(Ship ship)
        {
            if (ship == null || ship.NetworkHQ == null || ship.NetworkHQ.faction == null)
                return "Neutral";
            string factionName = ship.NetworkHQ.faction.factionName;
            if (factionName.IndexOf("Boscali", StringComparison.OrdinalIgnoreCase) >= 0 ||
            factionName.IndexOf("BDF", StringComparison.OrdinalIgnoreCase) >= 0)
                return "BDF";
            if (factionName.IndexOf("Primeva", StringComparison.OrdinalIgnoreCase) >= 0 ||
            factionName.IndexOf("PALA", StringComparison.OrdinalIgnoreCase) >= 0)
                return "PALA";
            return "Neutral";
        }
    }
}