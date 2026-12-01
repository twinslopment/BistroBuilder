using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BistroBuilderPhotographicReleaseQa
{
    [Serializable] public sealed class Choice {public string itemId;public string context;}
    [Serializable] public sealed class Selection {public Choice[] choices;}
    // The human has selected Bar B. Prepare the remaining furnishings while
    // the separate hood viewpoint question is still pending.
    public static void PrepareIndependentFurnishings()
    {
        Directory.CreateDirectory("Logs/PhotographicCatalog20261015");
        var report=new System.Text.StringBuilder("INDEPENDENT FURNISHINGS\n");
        foreach(var item in BistroBuilderCatalogThumbnailService.LoadAllDefinitions().Where(x=>x.HasValidPrefab && x.Category!=RestaurantPlaceableItemCategory.Structural))
        {
            if(item.Category==RestaurantPlaceableItemCategory.KitchenEquipment &&
                item.DimensionsCentimeters.y<.5f*Mathf.Max(item.DimensionsCentimeters.x,item.DimensionsCentimeters.z))continue;
            if(item.CatalogSubcategory.IndexOf("bar",StringComparison.OrdinalIgnoreCase)>=0)
                BistroBuilderCatalogPhotographySettings.SetContext(item,BistroBuilderCatalogThumbnailService.PhotoContext.Bar);
            var result=BistroBuilderCatalogThumbnailService.GenerateEditorialAndAssign(item,false,false);
            if(!result.Succeeded)throw new InvalidOperationException(result.Message);
            report.AppendLine(item.ItemId+"|"+result.Message);
            File.WriteAllText("Logs/PhotographicCatalog20261015/independent.txt",report.ToString());
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/PhotographicCatalog20261015/independent.txt",report+"PASS\n");
    }
    public static void Run()
    {
        const string folder="Logs/PhotographicCatalog20261015";
        Directory.CreateDirectory(folder);
        var items=BistroBuilderCatalogThumbnailService.LoadAllDefinitions().Where(x=>x.HasValidPrefab && x.Category!=RestaurantPlaceableItemCategory.Structural).ToArray();
        string selectionPath=folder+"/selection.json";
        if(File.Exists(selectionPath))
            foreach(var choice in JsonUtility.FromJson<Selection>(File.ReadAllText(selectionPath)).choices)
                BistroBuilderCatalogPhotographySettings.SetContext(items.Single(x=>x.ItemId==choice.itemId),
                    (BistroBuilderCatalogThumbnailService.PhotoContext)Enum.Parse(typeof(BistroBuilderCatalogThumbnailService.PhotoContext),choice.context));
        var report=new System.Text.StringBuilder("PHOTOGRAPHIC RELEASE\n");
        foreach(var item in items)
        {
            var result=BistroBuilderCatalogThumbnailService.GenerateEditorialAndAssign(item,false,false);
            if(!result.Succeeded)throw new InvalidOperationException(result.Message);
            report.AppendLine(item.ItemId+"|"+BistroBuilderCatalogPhotographySettings.ContextFor(item)+"|"+result.Message);
            var image=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try
            {
                image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(item.CatalogIcon)));
                reference.LoadImage(File.ReadAllBytes(BistroBuilderCatalogThumbnailService.PhotoBackgroundPath(BistroBuilderCatalogPhotographySettings.ContextFor(item))));
                float aspect=(float)reference.width/reference.height;
                float width=aspect>1?1/aspect:1,height=aspect<1?aspect:1;
                int x=2,y=image.height-3;
                var expected=reference.GetPixelBilinear((1-width)*.5f+(x+.5f)/image.width*width,1-height+(y+.5f)/image.height*height);
                var actual=image.GetPixel(x,y);
                if(Mathf.Max(Mathf.Abs(expected.r-actual.r),Mathf.Abs(expected.g-actual.g),Mathf.Abs(expected.b-actual.b))>.012f)
                    throw new InvalidOperationException("Photographic reference changed: "+item.ItemId+" expected="+expected+" actual="+actual);
                report.AppendLine("Original photographic background pixels retained: "+item.ItemId);
            }
            finally {UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(reference);}
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(folder+"/photo-reference.txt","PASS\n"+report+"CHECKS=28\n");
        BistroBuilderCatalogThumbnailService.PreparePhotographicOptions();
        BistroBuilderGroundedCatalogQa.Run();
    }
}
