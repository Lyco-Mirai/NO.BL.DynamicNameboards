using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace BL.DynamicNameboards
{
    [HarmonyPatch(typeof(Ship), "OnStartClient")]
    public class SpawnPatch
    {
        static void Postfix(Ship __instance)
        {
            if (__instance == null) return;

            string uniqueId = __instance.NetworkUniqueName;

            // 1. Check Mission Editor custom override first
            string rawName = EditorShipNameStore.GetCustomName(uniqueId);

            // 2. Next check if this ship already rolled a name earlier in this mission (preserves names on Restart)
            if (string.IsNullOrEmpty(rawName) &&
                !string.IsNullOrEmpty(uniqueId) &&
                ShipNameRegistry.CurrentMissionShipNames.TryGetValue(uniqueId, out string cachedName))
            {
                rawName = cachedName;
            }

            // 3. Otherwise roll a brand-new random name and cache it for this mission session
            if (string.IsNullOrEmpty(rawName))
            {
                rawName = ShipNameGenerator.GetRandomName(__instance);
                if (!string.IsNullOrEmpty(uniqueId) && !string.IsNullOrEmpty(rawName))
                {
                    ShipNameRegistry.CurrentMissionShipNames[uniqueId] = rawName;
                }
            }


            if (!string.IsNullOrEmpty(rawName))
            {
                ShipNameRegistry.ActiveShipNames[__instance] = rawName;
                string prefix = ShipNameGenerator.GetFactionPrefix(__instance);

                string fullDisplayName = Common.HasExistingPrefix(rawName, prefix)
                    ? rawName
                    : $"{prefix} {rawName}";

                string className = __instance.definition != null ? __instance.definition.unitName : "";
                string killFeedName = !string.IsNullOrEmpty(className)
                    ? $"{fullDisplayName} [{className}]"
                    : fullDisplayName;

                // Cache by PersistentID (from NetworkpersistentID)
                PersistentID pid = __instance.NetworkpersistentID;
                ShipNameRegistry.KillFeedShipNames[pid] = killFeedName;

                // Assign directly to the PersistentUnit record registered under this PersistentID
                AssignNameToPersistentUnit(pid, killFeedName);

                // Triggers UnitSetNamePatch so live targeting boxes & HUD use fullDisplayName
                __instance.SetUnitName();

                Plugin.Logger?.LogMessage($"Spawned ship: {fullDisplayName} ({className}) [PID: {pid}]");

                var nameboard = __instance.GetComponentInChildren<NameboardController>();
                if (nameboard != null)
                {
                    nameboard.ApplyName(rawName);
                }
            }
        }

        public static void AssignNameToPersistentUnit(PersistentID pid, string killFeedName)
        {
            try
            {
                // Locate UnitRegistry in Assembly-CSharp and look up the PersistentUnit by PersistentID
                Type registryType = AccessTools.TypeByName("UnitRegistry");
                if (registryType == null) return;

                // Check static dictionary field (commonly 'persistentUnitLookup' or 'units')
                foreach (FieldInfo field in AccessTools.GetDeclaredFields(registryType))
                {
                    if (field.IsStatic && typeof(IDictionary).IsAssignableFrom(field.FieldType))
                    {
                        var dict = field.GetValue(null) as IDictionary;
                        if (dict != null && dict.Contains(pid))
                        {
                            object persistentUnit = dict[pid];
                            if (persistentUnit != null)
                            {
                                // Set unitName field or property on PersistentUnit
                                FieldInfo nameField = AccessTools.Field(persistentUnit.GetType(), "unitName");
                                if (nameField != null)
                                {
                                    nameField.SetValue(persistentUnit, killFeedName);
                                    return;
                                }

                                PropertyInfo nameProp = AccessTools.Property(persistentUnit.GetType(), "unitName");
                                if (nameProp != null && nameProp.CanWrite)
                                {
                                    nameProp.SetValue(persistentUnit, killFeedName, null);
                                    return;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"Could not update PersistentUnit for {pid}: {ex.Message}");
            }
        }
    }
}
