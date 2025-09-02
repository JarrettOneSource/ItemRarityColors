using System;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using ItemRarityColors.Helpers;

namespace ItemRarityColors.Patches
{
    internal static class RarityTintPatches
    {
        private static HarmonyLib.Harmony _harmony;
        private static bool _applied;
        private const string HarmonyId = "ItemRarityColors.RarityTint";

        public static bool IsApplied => _applied;

        public static void Apply()
        {
            if (_applied) return;
            try
            {
                _harmony ??= new HarmonyLib.Harmony(HarmonyId);
                // Patch only our specific patch classes to avoid scanning the whole assembly
                var p1 = _harmony.CreateClassProcessor(typeof(ItemCreator_UpdateItemMesh_PostfixPatch)).Patch();
                var p2 = _harmony.CreateClassProcessor(typeof(ItemUpgrade_GenerateItem_PostfixPatch)).Patch();
                _applied = true;
                Log.Debug($"ItemRarityColors: Rarity edge-tint patches applied. (ItemCreator.UpdateItemMesh: {p1?.Count ?? 0} methods, ItemUpgrade.GenerateItem: {p2?.Count ?? 0} methods)");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"ItemRarityColors: Failed to apply RarityTintPatches: {ex}");
            }
        }

        public static void Remove()
        {
            if (!_applied) return;
            try
            {
                _harmony?.UnpatchAll(HarmonyId);
                _applied = false;
                Log.Debug("ItemRarityColors: Rarity edge-tint patches removed.");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"ItemRarityColors: Failed to remove RarityTintPatches: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(ItemCreator), nameof(ItemCreator.UpdateItemMesh))]
        private static class ItemCreator_UpdateItemMesh_PostfixPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ItemCreator __instance)
            {
                try
                {
                    var upgrade = __instance.GetComponentInParent<ItemUpgrade>();
                    if (upgrade == null || upgrade.rolledItem == null)
                    {
                        if (Preferences.EnableDebugLogs?.Value == true)
                        {
                            MelonLogger.Msg($"ItemRarityColors: Skip tint - upgrade or rolledItem null (creator={__instance?.name})");
                        }
                        return;
                    }

                    int tier = upgrade.rolledItem.tier;
                    if (Preferences.EnableDebugLogs?.Value == true)
                    {
                        var tex = __instance._texture;
                        var texInfo = tex != null ? $"tex={tex.width}x{tex.height}" : "tex=null";
                        MelonLogger.Msg($"ItemRarityColors: UpdateItemMesh postfix (creator={__instance.name}, tier={tier}, {texInfo})");
                    }
                    ApplyEdgeOnlyTint(__instance, tier);
                }
                catch (Exception e)
                {
                    MelonLogger.Warning($"ItemRarityColors: ItemCreator.UpdateItemMesh postfix failed: {e}");
                }
            }
        }

        [HarmonyPatch(typeof(ItemUpgrade), "GenerateItem")]
        private static class ItemUpgrade_GenerateItem_PostfixPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ItemUpgrade __instance)
            {
                try
                {
                    var creator = __instance != null ? __instance.GetComponentInChildren<ItemCreator>() : null;
                    if (Preferences.EnableDebugLogs?.Value == true)
                    {
                        string id = __instance?.rolledItem?.id ?? "<null>";
                        string name = __instance?.rolledItem?.name ?? "<null>";
                        MelonLogger.Msg($"ItemRarityColors: GenerateItem postfix (rolledItem.id={id}, name={name})");
                    }

                    if (creator != null && __instance.rolledItem != null)
                    {
                        ApplyEdgeOnlyTint(creator, __instance.rolledItem.tier);
                    }
                }
                catch (Exception e)
                {
                    MelonLogger.Warning($"ItemRarityColors: ItemUpgrade.GenerateItem postfix failed: {e}");
                }
            }
        }

        private static void ApplyEdgeOnlyTint(ItemCreator itemCreator, int tier)
        {
            try
            {
                MeshRenderer meshRenderer = itemCreator.overrideMeshFilter != null
                    ? itemCreator.overrideMeshFilter.GetComponent<MeshRenderer>()
                    : itemCreator.GetComponent<MeshRenderer>();
                if (meshRenderer == null)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: No MeshRenderer found; abort tint.");
                    return;
                }

                // Base face material (already assigned by ItemCreator)
                Material faceMat = meshRenderer.material;
                if (faceMat == null)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: Face material null; abort tint.");
                    return;
                }

                // Count filled pixels to determine face triangle count
                if (itemCreator._texture == null)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: _texture is null; abort tint.");
                    return;
                }
                var pixels = itemCreator._texture.GetPixels32();
                int filled = 0;
                for (int i = 0; i < pixels.Length; i++)
                    if (pixels[i].a > 0)
                        filled++;

                if (filled <= 0)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: Texture has no filled pixels; skip tint.");
                    return;
                }

                // Acquire mesh
                MeshFilter mf = itemCreator.overrideMeshFilter != null
                    ? itemCreator.overrideMeshFilter
                    : itemCreator.GetComponent<MeshFilter>();
                if (mf == null || mf.mesh == null)
                    return;

                Mesh mesh = mf.mesh;
                int prevSubMeshes = mesh.subMeshCount;
                var trisAll = mesh.triangles;
                if (trisAll == null || trisAll.Length == 0)
                    return;

                // If already split into face/edge submeshes, skip reapply to avoid duplication
                if (prevSubMeshes >= 2 && (meshRenderer.materials?.Length ?? 0) >= 2)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: Mesh already split into submeshes; skipping reapply.");
                    return;
                }

                int faceTris = filled * 4; // 2 quads per pixel, 2 triangles per quad
                int faceIdxCount = faceTris * 3;
                if (faceIdxCount > trisAll.Length)
                    faceIdxCount = trisAll.Length;

                if (faceIdxCount <= 0)
                {
                    if (Preferences.EnableDebugLogs?.Value == true)
                        MelonLogger.Msg("ItemRarityColors: Computed faceIdxCount=0; skip tint.");
                    return;
                }

                if (Preferences.EnableDebugLogs?.Value == true)
                {
                    MelonLogger.Msg($"ItemRarityColors: Mesh split prep (verts={mesh.vertexCount}, tris={trisAll.Length/3}, filled={filled}, faceIdx={faceIdxCount}, tier={tier})");
                }

                int[] faces = new int[faceIdxCount];
                Array.Copy(trisAll, 0, faces, 0, faceIdxCount);

                int edgeIdxCount = trisAll.Length - faceIdxCount;
                int[] edges = new int[Math.Max(edgeIdxCount, 0)];
                if (edgeIdxCount > 0)
                    Array.Copy(trisAll, faceIdxCount, edges, 0, edgeIdxCount);

                // Split into two submeshes: 0 = faces (original), 1 = edges (tinted)
                mesh.subMeshCount = 2;
                mesh.SetTriangles(faces, 0);
                mesh.SetTriangles(edges, 1);

                // Build tinted side edge material
                var color = RarityColors.GetColorForTier(tier);
                var edgeMat = new Material(faceMat)
                {
                    color = color
                };

                TrySetColor(edgeMat, "_BaseColor", color);
                TrySetColor(edgeMat, "_Color", color);
                TrySetColor(edgeMat, "_Tint", color);
                if (edgeMat.HasProperty("_EmissionColor"))
                {
                    var emission = new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, color.a);
                    edgeMat.EnableKeyword("_EMISSION");
                    edgeMat.SetColor("_EmissionColor", emission);
                }

                // Assign materials (faces + tinted edges)
                meshRenderer.materials = new[] { faceMat, edgeMat };

                if (Preferences.EnableDebugLogs?.Value == true)
                {
                    var mats = meshRenderer.materials;
                    string m0 = mats.Length > 0 ? mats[0]?.shader?.name ?? "<null>" : "n/a";
                    string m1 = mats.Length > 1 ? mats[1]?.shader?.name ?? "<null>" : "n/a";
                    int fTris = faces.Length / 3;
                    int eTris = edges.Length / 3;
                    MelonLogger.Msg($"ItemRarityColors: Mesh split done (submeshes=2, faceTris={fTris}, edgeTris={eTris}, m0={m0}, m1={m1})");
                }

                // Also add a front/back rim overlay (scaled copy of face tris in Y/Z, not X)
                try
                {
                    var vertsList = new System.Collections.Generic.List<Vector3>(mesh.vertices);
                    var normalsList = new System.Collections.Generic.List<Vector3>();
                    mesh.GetNormals(normalsList);
                    if (normalsList.Count != vertsList.Count)
                    {
                        mesh.RecalculateNormals();
                        normalsList.Clear();
                        mesh.GetNormals(normalsList);
                    }
                    var uvsList = new System.Collections.Generic.List<Vector2>();
                    mesh.GetUVs(0, uvsList);
                    if (uvsList.Count != vertsList.Count)
                    {
                        uvsList = new System.Collections.Generic.List<Vector2>(mesh.uv);
                    }

                    // Use the face triangles we just split out
                    var faceTrisLocal = faces;
                    if (faceTrisLocal == null || faceTrisLocal.Length == 0)
                        return;

                    // Center for scaling in Y/Z plane
                    var bounds = mesh.bounds;
                    float cy = bounds.center.y;
                    float cz = bounds.center.z;

                    const float scaleFactor = 1.03f; // ~3%
                    const float pushBack = 0.0005f;  // tiny offset to avoid z-fighting

                    var indexMap = new System.Collections.Generic.Dictionary<int, int>(1024);
                    var overlayTris = new int[faceTrisLocal.Length];

                    for (int i = 0; i < faceTrisLocal.Length; i++)
                    {
                        int srcIdx = faceTrisLocal[i];
                        if (!indexMap.TryGetValue(srcIdx, out int dstIdx))
                        {
                            var v = vertsList[srcIdx];
                            var n = (normalsList.Count > srcIdx) ? normalsList[srcIdx] : Vector3.right;
                            var uv = (uvsList.Count > srcIdx) ? uvsList[srcIdx] : Vector2.zero;

                            float dy = v.y - cy;
                            float dz = v.z - cz;
                            var v2 = new Vector3(
                                v.x - n.x * pushBack,
                                cy + dy * scaleFactor,
                                cz + dz * scaleFactor
                            );

                            dstIdx = vertsList.Count;
                            vertsList.Add(v2);
                            normalsList.Add(n);
                            uvsList.Add(uv);
                            indexMap[srcIdx] = dstIdx;
                        }
                        overlayTris[i] = dstIdx;
                    }

                    mesh.SetVertices(vertsList);
                    mesh.SetNormals(normalsList);
                    mesh.SetUVs(0, uvsList);
                    mesh.subMeshCount = 3;
                    mesh.SetTriangles(faces, 0);
                    mesh.SetTriangles(edges, 1);
                    mesh.SetTriangles(overlayTris, 2);
                    mesh.RecalculateBounds();

                    // Extend materials array with the same tinted edge material
                    var colorRim = RarityColors.GetColorForTier(tier);
                    var matsNow = meshRenderer.materials;
                    Material rimMat = (matsNow.Length >= 2) ? new Material(matsNow[1]) : new Material(faceMat);
                    rimMat.color = colorRim;
                    TrySetColor(rimMat, "_BaseColor", colorRim);
                    TrySetColor(rimMat, "_Color", colorRim);
                    TrySetColor(rimMat, "_Tint", colorRim);
                    if (rimMat.HasProperty("_EmissionColor"))
                    {
                        var emission = new Color(colorRim.r * 0.5f, colorRim.g * 0.5f, colorRim.b * 0.5f, colorRim.a);
                        rimMat.EnableKeyword("_EMISSION");
                        rimMat.SetColor("_EmissionColor", emission);
                    }

                    if (matsNow.Length < 3)
                    {
                        var newMats = new Material[3];
                        newMats[0] = matsNow.Length > 0 ? matsNow[0] : faceMat;
                        newMats[1] = matsNow.Length > 1 ? matsNow[1] : new Material(faceMat) { color = colorRim };
                        newMats[2] = rimMat;
                        meshRenderer.materials = newMats;
                    }
                    else
                    {
                        matsNow[2] = rimMat;
                        meshRenderer.materials = matsNow;
                    }

                    if (Preferences.EnableDebugLogs?.Value == true)
                    {
                        MelonLogger.Msg($"ItemRarityColors: Added Y/Z rim overlay (overlayTris={overlayTris.Length/3}).");
                    }
                }
                catch (Exception ovlEx)
                {
                    MelonLogger.Warning($"ItemRarityColors: Failed adding rim overlay: {ovlEx.Message}");
                }
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"ItemRarityColors: Failed to apply edge-only tint: {e}");
            }
        }

        private static void TrySetColor(Material m, string name, Color value)
        {
            try
            {
                if (m.HasProperty(name)) m.SetColor(name, value);
            }
            catch { /* ignore */ }
        }

        // No extra helpers needed for edge-only mode
    }
}
