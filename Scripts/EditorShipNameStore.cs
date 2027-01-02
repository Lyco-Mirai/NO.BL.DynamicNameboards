using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace BL.AdvancedNavalRework
{
    public class EditorShipNameRoot
    {
        public List<EditorShipNameEntry> Ships { get; set; } = new List<EditorShipNameEntry>();
    }

    public class EditorShipNameEntry
    {
        public string ShipMissionID { get; set; }
        public string ShipName { get; set; }
    }

    public static class EditorShipNameStore
    {
        // Runtime lookup cache: ShipMissionID (e.g. "Annex1") -> ShipName (e.g. "HMS Invincible")
        public static readonly Dictionary<string, string> CustomNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static void SetCustomName(string shipMissionId, string shipName)
        {
            if (string.IsNullOrEmpty(shipMissionId)) return;

            if (string.IsNullOrWhiteSpace(shipName))
                CustomNames.Remove(shipMissionId);
            else
                CustomNames[shipMissionId] = shipName.Trim();
        }

        public static string GetCustomName(string shipMissionId)
        {
            if (!string.IsNullOrEmpty(shipMissionId) && CustomNames.TryGetValue(shipMissionId, out string name))
                return name;

            return null;
        }

        // Save in your exact { "Ships": [ { "ShipMissionID": "...", "ShipName": "..." } ] } JSON format
        public static void SaveToFile(string missionFilePath)
        {
            if (string.IsNullOrEmpty(missionFilePath)) return;

            try
            {
                string sidecarPath = missionFilePath + ".shipnames.json";

                if (CustomNames.Count == 0)
                {
                    if (File.Exists(sidecarPath))
                        File.Delete(sidecarPath);
                    return;
                }

                var root = new EditorShipNameRoot
                {
                    Ships = CustomNames
                        .Select(kvp => new EditorShipNameEntry
                        {
                            ShipMissionID = kvp.Key,
                            ShipName = kvp.Value
                        })
                        .ToList()
                };

                string json = JsonConvert.SerializeObject(root, Formatting.Indented);
                File.WriteAllText(sidecarPath, json);
                Plugin.Logger?.LogInfo($"Saved {CustomNames.Count} custom ship name(s) to {Path.GetFileName(sidecarPath)}");
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to save custom ship names JSON: {ex.Message}");
            }
        }

        // Load from your { "Ships": [ { "ShipMissionID": "...", "ShipName": "..." } ] } JSON format
        public static void LoadFromFile(string missionFilePath)
        {
            CustomNames.Clear();
            if (string.IsNullOrEmpty(missionFilePath)) return;

            try
            {
                string sidecarPath = missionFilePath + ".shipnames.json";
                if (!File.Exists(sidecarPath)) return;

                string json = File.ReadAllText(sidecarPath);
                var root = JsonConvert.DeserializeObject<EditorShipNameRoot>(json);
                if (root?.Ships != null)
                {
                    foreach (var entry in root.Ships)
                    {
                        if (!string.IsNullOrWhiteSpace(entry.ShipMissionID) &&
                            !string.IsNullOrWhiteSpace(entry.ShipName))
                        {
                            CustomNames[entry.ShipMissionID.Trim()] = entry.ShipName.Trim();
                        }
                    }
                }

                Plugin.Logger?.LogInfo($"Loaded {CustomNames.Count} custom ship name(s) from {Path.GetFileName(sidecarPath)}");
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogError($"Failed to load custom ship names JSON: {ex.Message}");
            }
        }
    }
}
