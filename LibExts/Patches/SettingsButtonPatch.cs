using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BL.AdvancedNavalRework
{
    [HarmonyPatch]
    public class SettingsButtonPatch
    {
        private const string MainMenuButtonName = "BL_AdvancedNavalReworkMenuBtn";
        private const string ModalPanelName = "BL_AdvancedNavalReworkModal";

        static IEnumerable<MethodBase> TargetMethods()
        {
            var declared = AccessTools.GetDeclaredMethods(typeof(SettingsMenu));
            var preferred = declared.FirstOrDefault(m =>
                m.Name == "OnEnable" ||
                m.Name == "Start" ||
                m.Name == "Awake" ||
                m.Name.IndexOf("Open", StringComparison.OrdinalIgnoreCase) >= 0 ||
                m.Name.IndexOf("Show", StringComparison.OrdinalIgnoreCase) >= 0);

            if (preferred != null)
                yield return preferred;
            else if (declared.Count > 0)
                yield return declared[0];
        }

        static void Postfix(SettingsMenu __instance)
        {
            if (__instance == null) return;

            if (__instance.GetComponentsInChildren<Transform>(true).Any(t => t.name == MainMenuButtonName))
                return;

            Button templateButton = __instance.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>(true) != null &&
                                     b.gameObject.activeInHierarchy);

            if (templateButton == null)
            {
                Plugin.Logger?.LogWarning("Could not find a template Button in SettingsMenu.");
                return;
            }

            Canvas parentCanvas = __instance.GetComponentInParent<Canvas>();
            Transform modalRoot = parentCanvas != null ? parentCanvas.transform : __instance.transform;
            GameObject modalPanel = CreateModMenuPanel(modalRoot, templateButton);
            modalPanel.SetActive(false);

            CreateClonedButton(templateButton, templateButton.transform.parent, MainMenuButtonName, "Dynamic Nameboards", () =>
            {
                modalPanel.transform.SetAsLastSibling();
                modalPanel.SetActive(!modalPanel.activeSelf);
            });
        }

        private static GameObject CreateModMenuPanel(Transform canvasParent, Button templateButton)
        {
            TMP_FontAsset gameFont = templateButton.GetComponentInChildren<TMP_Text>(true)?.font;

            GameObject backdrop = new GameObject(ModalPanelName, typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(canvasParent, false);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            GameObject window = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            window.transform.SetParent(backdrop.transform, false);
            RectTransform winRect = window.GetComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.sizeDelta = new Vector2(440f, 340f);
            window.GetComponent<Image>().color = new Color(0.11f, 0.13f, 0.16f, 0.98f);

            VerticalLayoutGroup layout = window.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 22, 22);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(window.transform, false);
            titleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 36f);
            TextMeshProUGUI titleText = titleObj.GetComponent<TextMeshProUGUI>();
            if (gameFont != null) titleText.font = gameFont;
            titleText.text = "BL - Dynamic Nameboards";
            titleText.fontSize = 22f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.white;

            string pluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            CreateModalButton(templateButton, window.transform, "Export Ship UV Templates", () =>
            {
                Plugin.Logger?.LogMessage("Exporting all vanilla ship hull UV templates...");
                string exportFolder = Path.Combine(pluginFolder, "Templates");
                Directory.CreateDirectory(exportFolder);

                int count = 0;
                foreach (var ship in Resources.FindObjectsOfTypeAll<Ship>())
                {
                    ShipLiveryManager.ExportVanillaHullTemplate(ship);
                    count++;
                }

                Plugin.Logger?.LogMessage($"Checked {count} ship prefab(s); opening {exportFolder}");
                OpenFolderInExplorer(exportFolder);
            });

            CreateModalButton(templateButton, window.transform, "Open Liveries Folder", () =>
            {
                string liveriesFolder = Path.Combine(pluginFolder, "Liveries");
                Directory.CreateDirectory(liveriesFolder);
                OpenFolderInExplorer(liveriesFolder);
            });

            CreateModalButton(templateButton, window.transform, "Reload CfgShips.json", () =>
            {
                ShipInfoTools.LoadDatabase();
                Plugin.Logger?.LogMessage("Reloaded CfgShips.json database!");
            });

            CreateModalButton(templateButton, window.transform, "Close", () =>
            {
                backdrop.SetActive(false);
            });


            return backdrop;
        }

        private static void CreateModalButton(Button template, Transform parent, string text, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = CreateClonedButton(template, parent, "Btn_" + text.Replace(" ", ""), text, onClick);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 42f);
        }

        private static Button CreateClonedButton(Button template, Transform parent, string objName, string buttonText, UnityEngine.Events.UnityAction onClickAction)
        {
            GameObject clonedObj = UnityEngine.Object.Instantiate(template.gameObject, parent);
            clonedObj.name = objName;

            TMP_Text label = clonedObj.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = buttonText;
            }

            Button btn = clonedObj.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(onClickAction);
            return btn;
        }

        private static void OpenFolderInExplorer(string folderPath)
        {
            try
            {
                Directory.CreateDirectory(folderPath);
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{folderPath}\"",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Plugin.Logger?.LogWarning($"explorer.exe failed ({ex.Message}), falling back to Application.OpenURL...");
                Application.OpenURL("file:///" + folderPath.Replace("\\", "/"));
            }
        }
    }
}
