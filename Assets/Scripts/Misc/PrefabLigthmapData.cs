using System;
using UnityEngine;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine.Serialization;

/// <summary>
/// Shader stripping: If a build strips directional or shadowmask lightmap shader variants, lightmaps can look flat or missing in builds.
/// Check Project Settings > Graphics (or URP/HDRP lighting settings) if your build differs from Play Mode.
/// </summary>
public class PrefabLigthmapData : MonoBehaviour
{
    [SerializeField, ReadOnly] List<RendererLightmapRecord> meshData = new List<RendererLightmapRecord>();
    [SerializeField, ReadOnly] List<LightmapTextureSet> textureSets = new List<LightmapTextureSet>();

    void OnEnable()
    {
        ApplyToInstance();
    }

    void ApplyToInstance()
    {
        ensureLightmapsLoaded();

        foreach (RendererLightmapRecord record in meshData)
        {
            if (record.renderer == null) continue;
            record.renderer.lightmapIndex = record.lightmapIndex;
            record.renderer.lightmapScaleOffset = record.lightmapScaleOffset;
        }
        return;
        
        void ensureLightmapsLoaded()
        {
            if (textureSets == null || textureSets.Count == 0) return;

            List<LightmapData> currentList = new List<LightmapData>(LightmapSettings.lightmaps ?? System.Array.Empty<LightmapData>());

            for (int i = 0; i < textureSets.Count; i++)
            {
                LightmapTextureSet texSet = textureSets[i];
                if (texSet.lightmapColor == null) continue;

                int existingIndex = currentList.FindIndex(d => d.lightmapColor == texSet.lightmapColor);
                if (existingIndex >= 0)
                {
                    // Remap record index if already present at a different index
                    for (int r = 0; r < meshData.Count; r++)
                    {
                        if (meshData[r].lightmapIndex == i)
                        {
                            RendererLightmapRecord updated = meshData[r];
                            updated.lightmapIndex = existingIndex;
                            meshData[r] = updated;
                        }
                    }
                }
                else
                {
                    LightmapData newData = new LightmapData
                    {
                        lightmapColor = texSet.lightmapColor,
                        lightmapDir = texSet.lightmapDir,
                        shadowMask = texSet.shadowMask
                    };
                    int newIndex = currentList.Count;
                    currentList.Add(newData);

                    for (int r = 0; r < meshData.Count; r++)
                    {
                        if (meshData[r].lightmapIndex == i)
                        {
                            RendererLightmapRecord updated = meshData[r];
                            updated.lightmapIndex = newIndex;
                            meshData[r] = updated;
                        }
                    }
                }
            }

            LightmapSettings.lightmaps = currentList.ToArray();
        }

    }
    
    [Button]
    public void CaptureFromScene()
    {
        meshData.Clear();
        textureSets.Clear();

        LightmapData[] sceneLightmaps = LightmapSettings.lightmaps;
        for (int i = 0; i < sceneLightmaps.Length; i++)
        {
            textureSets.Add(new LightmapTextureSet
            {
                lightmapColor = sceneLightmaps[i].lightmapColor,
                lightmapDir = sceneLightmaps[i].lightmapDir,
                shadowMask = sceneLightmaps[i].shadowMask
            });
        }

        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer mr in renderers)
        {
            meshData.Add(new RendererLightmapRecord
            {
                renderer = mr,
                lightmapIndex = mr.lightmapIndex,
                lightmapScaleOffset = mr.lightmapScaleOffset
            });
        }
    }



}

[System.Serializable]
public struct RendererLightmapRecord
{
    public MeshRenderer renderer;
    public int lightmapIndex;
    public Vector4 lightmapScaleOffset;
}

[System.Serializable]
public struct LightmapTextureSet
{
    public Texture2D lightmapColor;
    public Texture2D lightmapDir;
    public Texture2D shadowMask;
}
