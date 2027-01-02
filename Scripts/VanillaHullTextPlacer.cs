using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BL.AdvancedNavalRework
{
    public static class VanillaHullTextPlacer
    {
        private static TMP_FontAsset CachedNavalFont;
        private static TMP_FontAsset GetNavalFont()
        {
            if (CachedNavalFont != null) return CachedNavalFont;

            var loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            CachedNavalFont = loadedFonts.FirstOrDefault(f => f != null && f.name.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0)
                           ?? loadedFonts.FirstOrDefault(f => f != null);

            return CachedNavalFont;
        }
        public static void ApplyVanillaHullText(Ship ship, string rawShipName, string hullId)
        {
            if (ship == null) return;

            if (ship.GetComponentInChildren<NameboardController>(true) != null)
                return;

            if (ship.transform.Find("BL_VanillaHullTextRoot") != null)
                return;

            string unitClass = ship.definition != null ? ship.definition.unitName : "";

            if (unitClass.IndexOf("Shard", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ApplyShardHullText(ship, rawShipName, hullId);
            }
        }
        private static void ApplyShardHullText(Ship ship, string rawShipName, string hullId)
        {
            GameObject root = new GameObject("BL_VanillaHullTextRoot");
            root.transform.SetParent(ship.transform, false);

            string upperName = !string.IsNullOrWhiteSpace(rawShipName) ? rawShipName.ToUpperInvariant() : "";
            string upperId = !string.IsNullOrWhiteSpace(hullId) ? hullId.ToUpperInvariant() : "";

            Color stencilColor = new Color(0.08f, 0.09f, 0.11f, 0.96f);

            if (!string.IsNullOrEmpty(upperName))
            {
                CreateHullLabel(
                    ship: ship,
                    parent: root.transform,
                    objName: "Stern_Name",
                    text: upperName,
                    localPos: new Vector3(0f, -3.0f, -44.5f),
                    localEuler: new Vector3(15f, 0f, 0f),
                    localInwardDir: Vector3.forward,
                    fontSize: 3.8f,
                    boxSize: new Vector2(8f, 1.5f),
                    color: stencilColor,
                    ignoreTurrets: true
                );
                CreateHullLabel(
                    ship: ship,
                    parent: root.transform,
                    objName: "Bow_Port_Name",
                    text: upperName,
                    localPos: new Vector3(-2.2f, -3.95f, 25.6f),
                    localEuler: new Vector3(-12f, 76f, 0f),
                    localInwardDir: new Vector3(0.95f, 0f, -0.3f),
                    fontSize: 4.4f,
                    boxSize: new Vector2(12f, 1.8f),
                    color: stencilColor,
                    ignoreTurrets: true
                );
                CreateHullLabel(
                    ship: ship,
                    parent: root.transform,
                    objName: "Bow_Starboard_Name",
                    text: upperName,
                    localPos: new Vector3(2.2f, -3.95f, 25.6f),
                    localEuler: new Vector3(-12f, -76f, 0f),
                    localInwardDir: new Vector3(-0.95f, 0f, -0.3f),
                    fontSize: 4.4f,
                    boxSize: new Vector2(12f, 1.8f),
                    color: stencilColor,
                    ignoreTurrets: true
                );
            }
            if (!string.IsNullOrEmpty(upperId))
            {
                CreateHullLabel(
                    ship: ship,
                    parent: root.transform,
                    objName: "Superstructure_Port_ID",
                    text: upperId,
                    localPos: new Vector3(-3.8f, 2.45f, -2.3f),
                    localEuler: new Vector3(18f, 90f, 0f),
                    localInwardDir: Vector3.right,
                    fontSize: 9.4f,
                    boxSize: new Vector2(12f, 3.5f),
                    color: stencilColor,
                    ignoreTurrets: true
                );
                CreateHullLabel(
                    ship: ship,
                    parent: root.transform,
                    objName: "Superstructure_Starboard_ID",
                    text: upperId,
                    localPos: new Vector3(3.8f, 2.45f, -2.3f),
                    localEuler: new Vector3(18f, -90f, 0f),
                    localInwardDir: Vector3.left,
                    fontSize: 9.4f,
                    boxSize: new Vector2(12f, 3.5f),
                    color: stencilColor,
                    ignoreTurrets: true
                );
            }
        }
        private static TextMeshPro CreateHullLabel(
            Ship ship,
            Transform parent,
            string objName,
            string text,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localInwardDir,
            float fontSize,
            Vector2 boxSize,
            Color color,
            bool ignoreTurrets = true,
            float surfaceOffset = 0.015f)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = GetNavalFont();
            if (font != null) { tmp.font = font; }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;

            // Particle System and Water fix
            if (tmp.fontMaterial != null)
            {
                tmp.fontMaterial.renderQueue = 2050;

                if (tmp.fontMaterial.HasProperty("_ZWrite"))
                    tmp.fontMaterial.SetFloat("_ZWrite", 1f);

                if (tmp.fontMaterial.HasProperty("_ZTest"))
                    tmp.fontMaterial.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            }



            RectTransform rt = tmp.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = boxSize;
            }

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            SnapToVisualHullMesh(ship, go.transform, localInwardDir, surfaceOffset, ignoreTurrets);

            return tmp;
        }

        private static void SnapToVisualHullMesh(
            Ship ship,
            Transform labelTransform,
            Vector3 localInwardDir,
            float surfaceOffset,
            bool ignoreTurrets)
        {
            if (ship == null || labelTransform == null) return;

            var hullMeshes = new List<MeshFilter>();
            foreach (var mf in ship.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;

                string n = mf.gameObject.name;
                if (n.IndexOf("_LOD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("lights", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (ignoreTurrets &&
                    (n.IndexOf("turret", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     n.IndexOf("cannon", StringComparison.OrdinalIgnoreCase) >= 0))
                    continue;

                MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;

                bool isVisualHull = mr.sharedMaterials != null &&
                                    mr.sharedMaterials.Any(m => m != null && m.shader != null &&
                                                                m.shader.name.IndexOf("ShipHullShader", StringComparison.OrdinalIgnoreCase) >= 0);
                if (!isVisualHull) continue;

                hullMeshes.Add(mf);
            }

            Vector3 worldInward = ship.transform.TransformDirection(localInwardDir.normalized);
            Vector3 worldTarget = labelTransform.position;

            Vector3 tangentUp = Vector3.Cross(worldInward, ship.transform.right).sqrMagnitude > 0.01f
                ? Vector3.Cross(worldInward, ship.transform.right).normalized
                : Vector3.Cross(worldInward, ship.transform.forward).normalized;
            Vector3 tangentSide = Vector3.Cross(worldInward, tangentUp).normalized;

            Vector3[] sampleOffsets =
            {
                Vector3.zero,
                tangentSide * 0.30f,
                -tangentSide * 0.30f,
                tangentUp * 0.15f,
                -tangentUp * 0.15f
            };

            Vector3 hitPointSum = Vector3.zero;
            Vector3 hitNormalSum = Vector3.zero;
            int validHits = 0;

            foreach (Vector3 offset in sampleOffsets)
            {
                Vector3 worldRayOrigin = (worldTarget + offset) - (worldInward * 8f);
                float closestDist = float.MaxValue;
                Vector3 bestWorldPoint = Vector3.zero;
                Vector3 bestWorldNormal = Vector3.zero;
                bool hitAnything = false;
                foreach (var mf in hullMeshes)
                {
                    Vector3 localOrigin = mf.transform.InverseTransformPoint(worldRayOrigin);
                    Vector3 localDir = mf.transform.InverseTransformDirection(worldInward).normalized;
                    Mesh mesh = mf.sharedMesh;
                    Vector3[] verts = mesh.vertices;
                    int[] tris = mesh.triangles;
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        Vector3 v0 = verts[tris[i]];
                        Vector3 v1 = verts[tris[i + 1]];
                        Vector3 v2 = verts[tris[i + 2]];
                        if (RayIntersectsTriangle(localOrigin, localDir, v0, v1, v2, out float t, out Vector3 localNormal))
                        {
                            if (t > 0f && t < 18f)
                            {
                                Vector3 worldPt = mf.transform.TransformPoint(localOrigin + localDir * t);
                                float worldDist = Vector3.Distance(worldRayOrigin, worldPt);
                                if (worldDist < closestDist)
                                {
                                    closestDist = worldDist;
                                    bestWorldPoint = worldPt;
                                    bestWorldNormal = mf.transform.TransformDirection(localNormal).normalized;
                                    hitAnything = true;
                                }
                            }
                        }
                    }
                }
                if (hitAnything)
                {
                    if (Vector3.Dot(bestWorldNormal, worldInward) > 0f)
                        bestWorldNormal = -bestWorldNormal;
                    hitPointSum += bestWorldPoint;
                    hitNormalSum += bestWorldNormal;
                    validHits++;
                }
            }
            if (validHits > 0)
            {
                Vector3 avgPoint = hitPointSum / validHits;
                Vector3 avgNormal = hitNormalSum.normalized;
                labelTransform.position = avgPoint + (avgNormal * surfaceOffset);
                Vector3 wallUp = Vector3.ProjectOnPlane(ship.transform.up, avgNormal).normalized;
                if (wallUp.sqrMagnitude < 0.01f)
                {
                    wallUp = Vector3.ProjectOnPlane(ship.transform.forward, avgNormal).normalized;
                }
                labelTransform.rotation = Quaternion.LookRotation(-avgNormal, wallUp);
                //Plugin.Logger?.LogInfo($"[HullText] Snapped '{labelTransform.name}' flush to ShipHullShader mesh ({validHits}/5 hits) at local {labelTransform.localPosition}.");
            }
            else
            {
                Plugin.Logger?.LogWarning($"[HullText] ShipHullShader raycast missed for '{labelTransform.name}' on {ship.name}; using fallback.");
            }
        }
        private static bool RayIntersectsTriangle(
        Vector3 origin,
        Vector3 dir,
        Vector3 v0,
        Vector3 v1,
        Vector3 v2,
        out float t,
        out Vector3 normal)
        {
            t = 0f;
            normal = Vector3.zero;
            const float EPSILON = 0.000001f;
            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;
            Vector3 h = Vector3.Cross(dir, edge2);
            float a = Vector3.Dot(edge1, h);
            if (a > -EPSILON && a < EPSILON)
                return false;
            float f = 1.0f / a;
            Vector3 s = origin - v0;
            float u = f * Vector3.Dot(s, h);
            if (u < 0.0f || u > 1.0f)
                return false;
            Vector3 q = Vector3.Cross(s, edge1);
            float v = f * Vector3.Dot(dir, q);
            if (v < 0.0f || u + v > 1.0f)
                return false;
            t = f * Vector3.Dot(edge2, q);
            if (t > EPSILON)
            {
                normal = Vector3.Cross(edge1, edge2).normalized;
                return true;
            }
            return false;
        }
    }
}