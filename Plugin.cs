using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BL.AdvancedNavalRework
{
    public static class MyPluginInfo
    {
        public const string PLUGIN_GUID = "BL.AdvancedNavalRework";
        public const string PLUGIN_NAME = "BL - Advanced Naval Rework";
        public const string PLUGIN_FULL_NAME = "BL - Advanced Naval Reworks";
        public const string PLUGIN_VERSION = "0.0.6";
        public const string PLUGIN_BUILD = LibraryBuildInfo.CounterStr;
        public const string PLUGIN_BUILD_VERSION = PLUGIN_VERSION + "." + PLUGIN_BUILD;

        public const string PLUGIN_DESCRIPTION = "BL - Advanced Naval Rework";
        public const string PLUGIN_GAME_VERSION = "0.35.4";
        public const string PLUGIN_AUTHOR_GROUP = "Blight Landsystems";
        public const string PLUGIN_PRIMARY_AUTHOR = "MLonsdale";
        public static readonly string[] PLUGIN_AUTHORS = new string[] { "MLonsdale" };
        public static readonly string[] PLUGIN_CONTRUBUTORS = new string[] { "MLonsdale" };
    }

    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal new static ManualLogSource? Logger;
        private Harmony? harmony;
        private void Awake()
        {
            Logger = base.Logger;
            Logger.LogInfo((object)$"[{MyPluginInfo.PLUGIN_AUTHOR_GROUP}] '{MyPluginInfo.PLUGIN_NAME}' active.");

            ShipInfoTools.LoadDatabase();

            harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            harmony.PatchAll();

            SceneManager.sceneUnloaded += _ => ShipInfoRegistry.ResetForNewMission();

            Logger.LogInfo((object)$"[{MyPluginInfo.PLUGIN_AUTHOR_GROUP}] Patches applied, awaiting Blueprinter load sequence.");

            foreach (var t in typeof(Unit).Assembly.GetTypes())
            {
                if (t.Name.IndexOf("Setting", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    t.Name.IndexOf("Option", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (typeof(UnityEngine.MonoBehaviour).IsAssignableFrom(t))
                    {
                        Logger.LogInfo($"[Settings UI Type] {t.FullName}");
                    }
                }
            }

            bool _enableAdvancedDebugging = false;
            if (_enableAdvancedDebugging) {
                foreach (var m in AccessTools.GetDeclaredMethods(typeof(Ship)))
                Logger.LogInfo($"[Ship Method] {m.Name}");

                foreach (var m in AccessTools.GetDeclaredMethods(typeof(Unit)))
                Logger.LogInfo($"[Unit Method] {m.Name}");

                foreach (var m in AccessTools.GetDeclaredMethods(typeof(UnitMapIcon)))
                Logger.LogInfo($"[Map Icon Method] {m.Name}");

                foreach (var t in typeof(Unit).Assembly.GetTypes())
                {
                    if (t.Name.IndexOf("Kill", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.Name.IndexOf("Feed", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.Name.IndexOf("CombatLog", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Logger.LogInfo($"=== [KillFeed Type] {t.FullName} ===");
                        foreach (var m in AccessTools.GetDeclaredMethods(t))
                        {
                            var parms = string.Join(", ", System.Array.ConvertAll(m.GetParameters(), p => $"{p.ParameterType.Name} {p.Name}"));
                            Logger.LogInfo($"  [Method] {m.ReturnType.Name} {m.Name}({parms})");
                        }
                    }
                }
            }
        }
    }
}