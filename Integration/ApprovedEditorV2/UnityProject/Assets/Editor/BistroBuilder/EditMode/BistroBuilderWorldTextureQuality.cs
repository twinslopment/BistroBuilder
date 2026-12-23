using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Imports the actual world maps from the shared finish library, with desktop GPU compression.</summary>
internal static class BistroBuilderWorldTextureQuality
{
    private static readonly string[] MapProperties = { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" };

    internal static void Prepare()
    {
        var library = BistroBuilderSurfaceLibrary.Load();
        if (library == null) throw new InvalidOperationException("The restaurant finish library is missing.");
        var maps = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var finish in library.finishes)
        {
            if (finish?.material == null) continue;
            int aniso = finish.Supports("floor") || finish.Supports("exterior") ? 8 : 4;
            foreach (string property in MapProperties)
            {
                if (!finish.material.HasProperty(property)) continue;
                string path = AssetDatabase.GetAssetPath(finish.material.GetTexture(property));
                if (string.IsNullOrEmpty(path) || !(AssetImporter.GetAtPath(path) is TextureImporter)) continue;
                maps.TryGetValue(path, out int sharedAniso);
                maps[path] = Mathf.Max(aniso, sharedAniso);
            }
        }

        int changed = 0;
        foreach (var pair in maps)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(pair.Key);
            var desktop = importer.GetPlatformTextureSettings("Standalone");
            int maxSize = desktop.overridden ? desktop.maxTextureSize : importer.maxTextureSize;
            bool normal = importer.textureType == TextureImporterType.NormalMap;
            var format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            var mipFilter = normal ? TextureImporterMipFilter.BoxFilter : TextureImporterMipFilter.KaiserFilter;
            if (importer.mipmapEnabled && importer.mipmapFilter == mipFilter &&
                importer.filterMode == FilterMode.Trilinear && importer.anisoLevel == pair.Value &&
                desktop.overridden && desktop.format == format && !desktop.crunchedCompression &&
                desktop.compressionQuality == 100) continue;

            importer.mipmapEnabled = true;
            importer.mipmapFilter = mipFilter;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = pair.Value;
            desktop.overridden = true;
            desktop.maxTextureSize = maxSize;
            desktop.format = format;
            desktop.compressionQuality = 100;
            desktop.crunchedCompression = false;
            importer.SetPlatformTextureSettings(desktop);
            importer.SaveAndReimport();
            changed++;
        }
        Debug.Log($"BB_WORLD_TEXTURES|MAPS={maps.Count}|IMPORTS_CHANGED={changed}|DESKTOP=BC7/BC5");
    }
}
