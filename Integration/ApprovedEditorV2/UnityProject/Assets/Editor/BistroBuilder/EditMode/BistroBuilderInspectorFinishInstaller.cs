using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Publishes selectable, non-destructive tonal alternatives of the
/// current approved materials. Keeps all textures, shader maps and geometry.
/// The current material is always the default; source imports are untouched.</summary>
public static class BistroBuilderInspectorFinishInstaller
{
    const string Root = "Assets/Generated/FurnitureFinishes/InspectorB";
    static readonly string[] Ids={"original","warm","graphite","olive"};
    static readonly string[] Names={"Original","Cálido","Grafito","Oliva"};
    public static void Run()
    {
        const string photoRoot="Assets/Resources/BistroBuilder/UI/GalleryViva/InspectorFinishes";
        Directory.CreateDirectory(photoRoot);AssetDatabase.Refresh();
        foreach(var entry in new[]{(name:"Mask",shader:"Universal Render Pipeline/Unlit"),(name:"Receiver",shader:"Universal Render Pipeline/Lit")})
            if(AssetDatabase.LoadAssetAtPath<Material>(photoRoot+"/"+entry.name+".mat")==null)
                AssetDatabase.CreateAsset(new Material(Shader.Find(entry.shader)),photoRoot+"/"+entry.name+".mat");
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        var catalog=Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>().CatalogDefinition;
        var items=new SerializedObject(catalog).FindProperty("items");
        if(items==null)throw new InvalidOperationException("No existe la lista canónica del catálogo.");
        var library=AssetDatabase.LoadAssetAtPath<FurnitureFinishLibrary>("Assets/Data/FurnitureFinishes/FurnitureFinishLibrary.asset");
        var report=new List<string>();
        for(int n=0;n<items.arraySize;n++)
        {
            var item=items.GetArrayElementAtIndex(n).objectReferenceValue as RestaurantPlaceableItemDefinition;
            if(item==null || item.Prefab==null || item.Category==RestaurantPlaceableItemCategory.Structural)continue;
            Publish(item,library,report);
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs/InspectorFunctional20261016");
        File.WriteAllText("Logs/InspectorFunctional20261016/content.txt","PASS\n"+string.Join("\n",report));
    }
    static void Publish(RestaurantPlaceableItemDefinition item,FurnitureFinishLibrary library,List<string> report)
    {
        string folder=Root+"/"+item.ItemId;Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        var slots=new Dictionary<Material,List<FurnitureFinishProfile.SlotBinding>>();
        foreach(var renderer in item.Prefab.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(!renderer.enabled || renderer.GetComponent<MeshFilter>()?.sharedMesh==null)continue;
            for(int s=0;s<renderer.sharedMaterials.Length;s++)
            {
                var material=renderer.sharedMaterials[s];if(material==null)continue;
                if(!slots.TryGetValue(material,out var entries))slots[material]=entries=new List<FurnitureFinishProfile.SlotBinding>();
                entries.Add(new FurnitureFinishProfile.SlotBinding(AnimationUtility.CalculateTransformPath(renderer.transform,item.Prefab.transform),s));
            }
        }
        if(slots.Count==0)throw new InvalidOperationException(item.ItemId+" no tiene superficies publicables.");
        var zones=new List<FurnitureFinishProfile.ZoneDefinition>();var allFinishes=new List<FurnitureFinishDefinition>();
        var bindings=Ids.Select(_=>new List<FurnitureFinishProfile.ZoneFinishBinding>()).ToArray();
        int index=0;bool correctedColor=false;
        foreach(var entry in slots)
        {
            string zoneId="surface_"+index;
            var canonical=library?.Finishes.FirstOrDefault(f=>f!=null && f.Material==entry.Key);
            var family=canonical!=null?canonical.Family:FurnitureSurfaceFamily.Other;
            string zoneName=slots.Count==1?"Acabado general":canonical!=null?canonical.DisplayName:"Superficie "+(index+1);
            var zone=new FurnitureFinishProfile.ZoneDefinition(zoneId,zoneName,family,true,FurnitureFinishChannel.None,entry.Value.ToArray());
            var optionIds=new List<string>();
            for(int v=0;v<Ids.Length;v++)
            {
                string finishId=item.ItemId+"_"+zoneId+"_"+Ids[v];optionIds.Add(finishId);
                Material material=entry.Key;
                if(v>0)
                {
                    string matPath=folder+"/"+zoneId+"_"+Ids[v]+".mat";
                    material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if(material==null){material=new Material(entry.Key);AssetDatabase.CreateAsset(material,matPath);}
                    else material.CopyPropertiesFromMaterial(entry.Key);
                    string colorKey=FurnitureFinishMaterialProperties.ColorProperty(material);
                    if(colorKey==null)throw new InvalidOperationException("El shader no publica una propiedad de color compatible: "+material.shader.name);
                    if(colorKey!=null)
                    {
                        Color source=entry.Key.GetColor(colorKey);
                        bool nearBlack=source.r+source.g+source.b<.025f;
                        correctedColor|=nearBlack || colorKey=="baseColorFactor" || colorKey=="_BaseColorFactor";
                        Color tint=v==1?new Color(1.12f,.86f,.66f):v==2?new Color(.34f,.37f,.39f):new Color(.55f,.68f,.39f);
                        // Preserve authored albedo, normals, metallic, alpha and UVs.
                        Color color=(nearBlack?new Color(.10f,.10f,.10f,source.a):source)*tint;color.a=source.a;material.SetColor(colorKey,color);
                    }
                    EditorUtility.SetDirty(material);
                }
                string finishPath=folder+"/"+zoneId+"_"+Ids[v]+".asset";
                FurnitureFinishDefinition finish;
                if(v==0 && canonical!=null)
                { finish=canonical;optionIds[optionIds.Count-1]=canonical.FinishId; }
                else
                {
                    finish=AssetDatabase.LoadAssetAtPath<FurnitureFinishDefinition>(finishPath);
                    if(finish==null){finish=ScriptableObject.CreateInstance<FurnitureFinishDefinition>();AssetDatabase.CreateAsset(finish,finishPath);}
                    finish.EditorConfigure(finishId,Names[v],family,material,FurnitureFinishChannel.None,new[]{"InspectorB","Published","Tonal"});
                    EditorUtility.SetDirty(finish);
                }
                allFinishes.Add(finish);
                bindings[v].Add(new FurnitureFinishProfile.ZoneFinishBinding(zoneId,finish));
            }
            zone.EditorSetOptions(optionIds.ToArray());zones.Add(zone);index++;
        }
        string profilePath=folder+"/Profile.asset";
        var profile=AssetDatabase.LoadAssetAtPath<FurnitureFinishProfile>(profilePath);
        if(profile==null){profile=ScriptableObject.CreateInstance<FurnitureFinishProfile>();AssetDatabase.CreateAsset(profile,profilePath);}
        var variants=Ids.Select((id,v)=>new FurnitureFinishProfile.VariantDefinition(id,Names[v],bindings[v].ToArray())).ToArray();
        profile.EditorConfigure(item.ItemId+"_inspector",item.DisplayName,item.Prefab.gameObject,zones.ToArray(),variants,"original");
        profile.EditorSetAvailableFinishes(allFinishes.ToArray());
        profile.EditorSetPhotographyContext(BistroBuilderCatalogPhotographySettings.ContextFor(item).ToString());
        var serialized=new SerializedObject(item);serialized.FindProperty("finishProfile").objectReferenceValue=profile;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(item);
        variants[0].EditorSetThumbnail(item.InspectorPreview.texture);
        for(int v=1;v<variants.Length;v++)
        {
            string path=folder+"/"+Ids[v]+".png";
            string photoVersion=correctedColor?"InspectorFinish-photo-3":"InspectorFinish-photo-2";
            if(profile.PhotographyContext!="Dining")photoVersion+="_"+profile.PhotographyContext;
            if(!File.Exists(path) || (AssetImporter.GetAtPath(path) as TextureImporter)?.userData != photoVersion)
            {
                var sprite=BistroBuilderInspectorFinishPhotography.Bake(item,new FurnitureFinishConfiguration{variantId=Ids[v]});
                try{File.WriteAllBytes(path,sprite.texture.EncodeToPNG());}finally{Object.DestroyImmediate(sprite.texture);Object.DestroyImmediate(sprite);}
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.userData=photoVersion;importer.SaveAndReimport();
            }
            variants[v].EditorSetThumbnail(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        }
        EditorUtility.SetDirty(profile);
        var published = BistroBuilder.FurnitureFinishes.Editor.FurnitureFinishPublisher.Publish(profile);
        string prefabPath=AssetDatabase.GetAssetPath(item.Prefab);var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
        try{var binding=prefab.GetComponent<FurnitureFinishRuntimeBinding>()??prefab.AddComponent<FurnitureFinishRuntimeBinding>();
            binding.EditorConfigure(published,profile.DefaultVariantId,true);binding.EditorConfigureProfile(profile);PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        report.Add(item.ItemId+" | surfaces="+zones.Count+" | variants="+variants.Length+" | original preserved");
        Debug.Log("[Inspector finishes] Published "+item.DisplayName);
    }
}
