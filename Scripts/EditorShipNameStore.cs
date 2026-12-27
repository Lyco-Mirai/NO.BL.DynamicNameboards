using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BL.DynamicNameboards
{
    public static class EditorShipNameStore
    {
        public static readonly Dictionary<string, string> CustomNames = new Dictionary<string, string>();

        public static void SetCustomName(string uniqueId, string customName)
        {
            if (string.IsNullOrEmpty(uniqueId)) return;

            if (string.IsNullOrWhiteSpace(customName))
                CustomNames.Remove(uniqueId);
            else
                CustomNames[uniqueId] = customName.Trim();
        }

        public static string GetCustomName(string uniqueId)
        {
            if (!string.IsNullOrEmpty(uniqueId) && CustomNames.TryGetValue(uniqueId, out string name))
                return name;
            return null;
        }

        public static void SaveToFile(string missionFilePath)
        {
            if (string.IsNullOrEmpty(missionFilePath)) return;
            string sidecarPath = missionFilePath + ".shipnames.txt";

            var lines = new List<string>();
            foreach (var kvp in CustomNames)
                lines.Add($"{kvp.Key}={kvp.Value}");

            File.WriteAllLines(sidecarPath, lines);
        }

        public static void LoadFromFile(string missionFilePath)
        {
            CustomNames.Clear();
            if (string.IsNullOrEmpty(missionFilePath)) return;

            string sidecarPath = missionFilePath + ".shipnames.txt";
            if (!File.Exists(sidecarPath)) return;

            foreach (string line in File.ReadAllLines(sidecarPath))
            {
                int sep = line.IndexOf('=');
                if (sep > 0)
                {
                    string key = line.Substring(0, sep);
                    string val = line.Substring(sep + 1);
                    CustomNames[key] = val;
                }
            }
        }
    }
}
