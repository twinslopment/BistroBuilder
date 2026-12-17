using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Publish the real architectural vignettes once; the player only loads images.</summary>
public static class BistroBuilderWorkshopPhotographyAuthoring
{
    public static void BakeAll() => Bake(false);
    public static void BakeMissing() => Bake(true);
    public static void BakeMissingOrRefresh(params string[] finishIds) => Bake(true, finishIds);

    static void Bake(bool missingOnly, string[] refreshFinishIds = null)
    {
        const string folder="Assets/Resources/BistroBuilder/Construction/WorkshopD/Photography";
        Directory.CreateDirectory(folder);int count=0;
        foreach(var tool in RestaurantArchitectureCatalogPanel.WallEntries)
            Publish(tool.Id,"",null,tool.Height,tool.Length>0?tool.Length:4);
        var library=BistroBuilderSurfaceLibrary.Load();if(library==null)throw new InvalidOperationException("Workshop library unavailable");
        foreach(string role in new[]{"floor","wall","ceiling","skirting","exterior"})
            foreach(var finish in library.ForRole(role))Publish("wall-interior",role,finish,2.5f,4);
        AssetDatabase.SaveAssets();Debug.Log("BB_WORKSHOP_PHOTOGRAPHY=PASS|COUNT="+count+"|SIZE=2048x1024");
        void Publish(string tool,string role,BistroBuilderSurfaceLibrary.Finish finish,float height,float length)
        {
            string path=folder+"/"+BistroBuilderWorkshopStage.PublishedKey(tool,role,finish)+".png";
            bool refresh = finish != null && refreshFinishIds != null && Array.IndexOf(refreshFinishIds, finish.id) >= 0;
            if (missingOnly && !refresh && File.Exists(path)) return;
            var sprite=BistroBuilderWorkshopStage.Bake(tool,role,finish,height,length);
            try{File.WriteAllBytes(path,sprite.texture.EncodeToPNG());}
            finally{UnityEngine.Object.DestroyImmediate(sprite.texture);UnityEngine.Object.DestroyImmediate(sprite);}
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.mipmapFilter=TextureImporterMipFilter.KaiserFilter;importer.isReadable=false;importer.sRGBTexture=true;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.compressionQuality=100;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=2;importer.wrapMode=TextureWrapMode.Clamp;
            var windows=importer.GetPlatformTextureSettings("Standalone");windows.overridden=true;windows.format=TextureImporterFormat.BC7;windows.maxTextureSize=2048;windows.compressionQuality=100;importer.SetPlatformTextureSettings(windows);
            importer.SaveAndReimport();count++;
        }
    }
}
