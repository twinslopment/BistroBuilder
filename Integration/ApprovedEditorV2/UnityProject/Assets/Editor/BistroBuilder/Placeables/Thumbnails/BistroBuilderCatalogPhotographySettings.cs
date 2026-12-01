using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Author-selected photographic context per published furnishing.
/// Presentation metadata only; no placement, economy or prefab edits.</summary>
public sealed class BistroBuilderCatalogPhotographySettings:ScriptableObject
{
    private const string Path="Assets/Settings/BistroBuilderCatalogPhotography.asset";
    [Serializable] public struct Entry
    {
        public RestaurantPlaceableItemDefinition item;
        public BistroBuilderCatalogThumbnailService.PhotoContext context;
    }
    [SerializeField] private List<Entry> overrides=new List<Entry>();
    public static BistroBuilderCatalogThumbnailService.PhotoContext ContextFor(RestaurantPlaceableItemDefinition item)
    {
        var settings=AssetDatabase.LoadAssetAtPath<BistroBuilderCatalogPhotographySettings>(Path);
        if(settings!=null)foreach(var entry in settings.overrides)if(entry.item==item)return entry.context;
        // A project variant can deliberately reuse its source's approved
        // photograph. Inherit that photo's context unless explicitly overridden.
        if(settings!=null && item!=null && item.InspectorPreview!=null)
            foreach(var entry in settings.overrides)
                if(entry.item!=null && entry.item.InspectorPreview==item.InspectorPreview)return entry.context;
        return BistroBuilderCatalogThumbnailService.PhotoContext.Dining;
    }
    public static BistroBuilderCatalogThumbnailService.PhotoContext ContextForPrefab(string prefabPath)
    {
        var settings=AssetDatabase.LoadAssetAtPath<BistroBuilderCatalogPhotographySettings>(Path);
        if(settings!=null)foreach(var entry in settings.overrides)
            if(entry.item!=null && AssetDatabase.GetAssetPath(entry.item.Prefab)==prefabPath)return entry.context;
        return BistroBuilderCatalogThumbnailService.PhotoContext.Dining;
    }
    public static void SetContext(RestaurantPlaceableItemDefinition item,BistroBuilderCatalogThumbnailService.PhotoContext context)
    {
        var settings=AssetDatabase.LoadAssetAtPath<BistroBuilderCatalogPhotographySettings>(Path);
        if(settings==null){settings=CreateInstance<BistroBuilderCatalogPhotographySettings>();AssetDatabase.CreateAsset(settings,Path);}
        int index=settings.overrides.FindIndex(x=>x.item==item);
        var entry=new Entry{item=item,context=context};
        if(index<0)settings.overrides.Add(entry);else settings.overrides[index]=entry;
        EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
    }
}
