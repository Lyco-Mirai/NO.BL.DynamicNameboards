using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch(typeof(Ship), "OnStartClient")]
    public class ShipSpawnPatch
    {
        static void Postfix(Ship __instance)
        {
            if (__instance == null) return;
            Ship ship = __instance;

            string uniqueId = ship.NetworkUniqueName;
            string rawName = EditorShipNameStore.GetCustomName(uniqueId);

            if (string.IsNullOrEmpty(rawName) &&
                !string.IsNullOrEmpty(uniqueId) &&
                ShipInfoRegistry.CurrentMissionShipNames.TryGetValue(uniqueId, out string cachedName))
            {
                rawName = cachedName;
            }

            if (string.IsNullOrEmpty(rawName))
            {
                rawName = ShipInfoTools.GetRandomName(ship);
                if (!string.IsNullOrEmpty(uniqueId) && !string.IsNullOrEmpty(rawName))
                {
                    ShipInfoRegistry.CurrentMissionShipNames[uniqueId] = rawName;
                }
            }

            if (!string.IsNullOrEmpty(rawName))
            {
                ShipInfoRegistry.ActiveShipNames[ship] = rawName;

                string prefix = ShipInfoTools.GetFactionPrefix(ship);

                string fullDisplayName = Common.HasExistingPrefix(rawName, prefix)
                    ? rawName
                    : $"{prefix} {rawName}";

                string className = ship.definition != null ? ship.definition.unitName : "";
                string hullID = ShipInfoTools.GetShipID(ship);
                string killFeedName = !string.IsNullOrEmpty(className)
                    ? $"{fullDisplayName} [{className}, {hullID}]"
                    : fullDisplayName;

                PersistentID pid = ship.NetworkpersistentID;
                ShipInfoRegistry.KillFeedShipNames[pid] = killFeedName;
                AssignNameToPersistentUnit(pid, killFeedName);

                ship.SetUnitName();

                Plugin.Logger?.LogMessage($"Spawned ship: {fullDisplayName} ({className}) [{hullID}]");

                var nameboard = __instance.GetComponentInChildren<NameboardController>();
                if (nameboard != null)
                {
                    nameboard.ApplyName(rawName);
                }
                else
                {
                    VanillaHullTextPlacer.ApplyVanillaHullText(__instance, rawName, hullID);
                }


                if (!string.IsNullOrEmpty(className) &&
                className.IndexOf("Shard", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string factionKey = ShipInfoTools.ResolveFactionKey(ship);
                    string liveryFile = factionKey switch
                    {
                        "BDF" => "shard\\shard_bdf_co.png",
                        "PALA" => "shard\\shard_pala_co.png",
                        _ => "shard\\shard_debug_co.png"
                    };
                    Texture2D customHullTex = ShipLiveryManager.LoadLiveryTexture(liveryFile);
                    if (customHullTex != null)
                    {
                        ShipLiveryManager.ApplyHullLivery(ship, customHullTex);
                    }
                }
            }
        }

        internal static void AssignNameToPersistentUnit(PersistentID pid, string killFeedName)
        {
            try
            {
                Type registryType = AccessTools.TypeByName("UnitRegistry");
                if (registryType == null) return;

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
