using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BL.AdvancedNavalRework
{
    public static class ShipLiveryManager
    {
        private static readonly Dictionary<string, Texture2D> TextureCache =
            new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static Texture2D LoadLiveryTexture(string fileNameOrPath, bool linear = false)
        {
            if (string.IsNullOrWhiteSpace(fileNameOrPath)) return null;

            string fullPath = Path.IsPathRooted(fileNameOrPath)
                ? fileNameOrPath
                : Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Liveries", fileNameOrPath);

            string cacheKey = $"{fullPath}_{linear}";
            if (TextureCache.TryGetValue(cacheKey, out Texture2D cached))
                return cached;

            if (!File.Exists(fullPath))
            {
                Plugin.Logger?.LogWarning($"Livery texture not found at: {fullPath}");
                return null;
            }

            byte[] fileData = File.ReadAllBytes(fullPath);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            if (ImageConversion.LoadImage(tex, fileData))
            {
                tex.name = Path.GetFileNameWithoutExtension(fullPath);
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 8;
                TextureCache[cacheKey] = tex;
                return tex;
            }

            return null;
        }
        public static void ApplyHullLivery(
            Ship ship,
            Texture2D baseColorTex,
            Texture2D damageColorTex = null,
            Texture2D metallicTex = null,
            Texture2D normalTex = null)
        {
            if (ship == null || baseColorTex == null) return;

            var instancedMaterials = new Dictionary<Material, Material>();

            foreach (var renderer in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<NameboardController>() != null)
                    continue;

                Material[] sharedMats = renderer.sharedMaterials;
                bool modified = false;

                for (int i = 0; i < sharedMats.Length; i++)
                {
                    Material originalMat = sharedMats[i];
                    if (originalMat == null || originalMat.shader == null) continue;

                    if (originalMat.shader.name.IndexOf("ShipHullShader", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (!instancedMaterials.TryGetValue(originalMat, out Material customMat))
                        {
                            customMat = new Material(originalMat);
                            customMat.name = $"{originalMat.name}_{baseColorTex.name}";

                            if (customMat.HasProperty("_BaseColor"))
                                customMat.SetTexture("_BaseColor", baseColorTex);

                            if (damageColorTex != null && customMat.HasProperty("_BaseColor_Damage"))
                                customMat.SetTexture("_BaseColor_Damage", damageColorTex);

                            if (metallicTex != null && customMat.HasProperty("_Metallic"))
                                customMat.SetTexture("_Metallic", metallicTex);

                            if (normalTex != null && customMat.HasProperty("_Normal"))
                                customMat.SetTexture("_Normal", normalTex);

                            instancedMaterials[originalMat] = customMat;
                        }

                        sharedMats[i] = customMat;
                        modified = true;
                    }
                }

                if (modified)
                {
                    renderer.sharedMaterials = sharedMats;
                }
            }
        }

        public static void ExportVanillaHullTemplate(Ship ship)
        {
            if (ship == null) return;

            string exportFolder = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "Templates");
            Directory.CreateDirectory(exportFolder);

            string[] textureProperties = { "_BaseColor", "_BaseColor_Damage" };
            bool exportedAny = false;

            foreach (var renderer in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (var mat in renderer.sharedMaterials)
                {
                    if (mat == null || mat.shader == null) continue;
                    if (mat.shader.name.IndexOf("ShipHullShader", StringComparison.OrdinalIgnoreCase) < 0) continue;

                    foreach (string propName in textureProperties)
                    {
                        if (!mat.HasProperty(propName)) continue;

                        Texture srcTex = mat.GetTexture(propName);
                        if (srcTex == null) continue;

                        string outFile = Path.Combine(exportFolder, $"{srcTex.name}.png");
                        if (File.Exists(outFile)) continue;

                        SaveTextureToPng(srcTex, outFile, linear: false);
                        Plugin.Logger?.LogInfo($"Exported vanilla hull UV template ({propName}) to: {outFile}");
                        exportedAny = true;
                    }

                    if (exportedAny) return;
                }
            }
        }

        private static void SaveTextureToPng(Texture srcTex, string outFile, bool linear)
        {
            RenderTextureReadWrite readWrite = linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB;
            RenderTexture rt = RenderTexture.GetTemporary(srcTex.width, srcTex.height, 0, RenderTextureFormat.ARGB32, readWrite);
            Graphics.Blit(srcTex, rt);

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D readable = new Texture2D(srcTex.width, srcTex.height, TextureFormat.RGBA32, false, linear);
            readable.ReadPixels(new Rect(0, 0, srcTex.width, srcTex.height), 0, 0);
            readable.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            File.WriteAllBytes(outFile, ImageConversion.EncodeToPNG(readable));
            UnityEngine.Object.Destroy(readable);
        }
    }
}
