using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using BistroBuilder.Editor.Savic;
using Object=UnityEngine.Object;

public static class BistroBuilderGroundedCatalogQa
{
    public static void Run()
    {
        string report="GROUNDED CATALOG PIPELINE\n";int checks=0;
        Action<bool,string> check=(ok,name)=>{if(!ok)throw new InvalidOperationException(name);checks++;report+=name+"\n";};
        var items=BistroBuilderCatalogThumbnailService.LoadAllDefinitions()
            .Where(x=>x.HasValidPrefab && x.Category!=RestaurantPlaceableItemCategory.Structural).ToArray();
        check(items.Length==28,"All 28 published furnishings use the common presentation.");
        foreach(var item in items)
        {
            var path=AssetDatabase.GetAssetPath(item.CatalogIcon);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            check(path.StartsWith(BistroBuilderCatalogThumbnailService.EditorialFolder+"/") &&
                item.CatalogIcon==item.InspectorPreview,"One grounded photo shared by card/hero/inspector: "+item.ItemId);
            check(item.CatalogIcon.texture.width==1024 && item.CatalogIcon.texture.height==1024 &&
                importer.textureCompression==TextureImporterCompression.Uncompressed && importer.mipmapEnabled &&
                importer.userData.StartsWith(BistroBuilderCatalogThumbnailService.EditorialVersion+"|"),"1024px uncompressed mipmapped photo with provenance: "+item.ItemId);
        }
        var fixture=Object.Instantiate(items.First(x=>x.Category==RestaurantPlaceableItemCategory.Seating));
        const string folder="Assets/Generated/BistroBuilder/SAVIC/__GroundedQa";
        string id="__grounded_qa";
        Sprite manual=null;
        try
        {
            var serialized=new SerializedObject(fixture);serialized.FindProperty("itemId").stringValue=id;
            manual=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f);
            serialized.FindProperty("catalogIcon").objectReferenceValue=manual;
            serialized.FindProperty("inspectorPreview").objectReferenceValue=manual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var preserved=BistroBuilderCatalogThumbnailService.GenerateAndAssign(fixture,false,true,256,false);
            check(preserved.Succeeded && !preserved.Changed && fixture.CatalogIcon==manual && fixture.InspectorPreview==manual,
                "Default canonical generation preserves manual art.");
            serialized.Update();serialized.FindProperty("catalogIcon").objectReferenceValue=null;
            serialized.FindProperty("inspectorPreview").objectReferenceValue=null;serialized.ApplyModifiedPropertiesWithoutUndo();
            string prefabPath=AssetDatabase.GetAssetPath(fixture.Prefab);
            var sourceHash=AssetDatabase.GetAssetDependencyHash(prefabPath);
            var generated=SavicPreviewRenderer.GenerateAndAssign(fixture.Prefab.gameObject,fixture,folder);
            check(generated.Succeeded,"SAVIC delegates native photo generation to the canonical thumbnail service: "+generated.Message);
            check(generated.CatalogPreviewAssetPath==folder+"/Preview_Catalog.png" && generated.LargePreviewAssetPath==folder+"/Preview_Large.png",
                "SAVIC publication keeps both transaction-owned paths.");
            check(fixture.CatalogIcon.texture.width==1024 && fixture.InspectorPreview.texture.width==1024,
                "SAVIC publishes high-resolution photos to both views.");
            string first=Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(generated.CatalogPreviewAssetPath)));
            var reused=SavicPreviewRenderer.ReuseAndAssign(fixture,generated.LargePreviewAssetPath,generated.CatalogPreviewAssetPath);
            string second=Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(File.ReadAllBytes(reused.CatalogPreviewAssetPath)));
            check(reused.Succeeded && first==second,"Unchanged SAVIC reception reuses the same photo bytes.");
            check(reused.LargePreviewAssetPath==folder+"/Preview_Large.png" && reused.CatalogPreviewAssetPath==folder+"/Preview_Catalog.png",
                "Cached SAVIC reception preserves the two publication roles.");
            check(AssetDatabase.GetAssetDependencyHash(prefabPath)==sourceHash,"Rendering leaves source model/material dependencies intact.");
        }
        finally
        {
            Object.DestroyImmediate(fixture);if(manual!=null)Object.DestroyImmediate(manual);
            AssetDatabase.DeleteAsset(folder);
        }
        Directory.CreateDirectory("Logs/GroundedCatalog20261015");
        File.WriteAllText("Logs/GroundedCatalog20261015/pipeline.txt","PASS\n"+report+"CHECKS="+checks+"\n");
        Debug.Log(report+"CHECKS="+checks);
        BistroBuilderGalleryVivaQa.Run();
    }
}
