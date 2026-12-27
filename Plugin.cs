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

namespace BL.DynamicNameboards
{
    public static class MyPluginInfo
    {
        public const string PLUGIN_GUID = "BL.DynamicNameboards";
        public const string PLUGIN_NAME = "BL - Dynamic Nameboards";
        public const string PLUGIN_FULL_NAME = "BL - Dynamic Nameboards";
        public const string PLUGIN_VERSION = "0.0.2";
        public const string PLUGIN_BUILD = LibraryBuildInfo.CounterStr;
        public const string PLUGIN_BUILD_VERSION = PLUGIN_VERSION + "." + PLUGIN_BUILD;

        public const string PLUGIN_DESCRIPTION = "BL - Dynamic Nameboards";
        public const string PLUGIN_GAME_VERSION = "0.35.3";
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

            harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            harmony.PatchAll();
            Logger.LogInfo((object)$"[{MyPluginInfo.PLUGIN_AUTHOR_GROUP}] Patches applied, awaiting Blueprinter load sequence.");

            if (false) {
                foreach (var m in AccessTools.GetDeclaredMethods(typeof(Ship)))
                Logger.LogInfo($"[Ship Method] {m.Name}");
            }
            if (false) {
                foreach (var m in AccessTools.GetDeclaredMethods(typeof(Unit)))
                Logger.LogInfo($"[Unit Method] {m.Name}");
            }
            if (false)
            {
                foreach (var m in AccessTools.GetDeclaredMethods(typeof(UnitMapIcon)))
                Logger.LogInfo($"[Map Icon Method] {m.Name}");
            }
            if (true)
            {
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