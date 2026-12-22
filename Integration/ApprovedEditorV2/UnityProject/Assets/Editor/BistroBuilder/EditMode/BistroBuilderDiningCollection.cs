using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using BistroBuilder.FurnitureFinishes;
using BistroBuilder.FurnitureFinishes.Editor;
using Object = UnityEngine.Object;
using Zone = BistroBuilder.FurnitureFinishes.FurnitureFinishProfile.ZoneDefinition;
using Variant = BistroBuilder.FurnitureFinishes.FurnitureFinishProfile.VariantDefinition;
using Choice = BistroBuilder.FurnitureFinishes.FurnitureFinishProfile.ZoneFinishBinding;

// Reimport a prepared collection with -executeMethod BistroBuilderDiningCollection.Publish
// -bb-collection <directory>. Published prefabs and materials are self-contained.
public static class BistroBuilderDiningCollection
{
    const string Root = "Assets/Art/DiningCollection/";
    const string Catalog = "Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset";
    static readonly string[] Ids = { "original", "petrol", "terracotta", "sage" };
    static readonly string[] Labels = { "Original", "Azul petróleo", "Terracota", "Verde salvia" };
    static readonly Color32[] Tints = { new(255,255,255,255), new(39,112,127,255), new(225,113,78,255), new(147,179,128,255) };
    [Serializable] sealed class Collection { public Product[] items; }
    [Serializable] sealed class Product
    {
        public string key,title,sub,family;
        public int category,price,uses;
        public int tableSeats,sideSeats,endSeats;
        public int styleStart = -1;
        public bool round;
        public string[] zoneFamilies;
        public bool IsTable => tableSeats > 0;
        public int FirstEditableSlot => styleStart >= 0 ? styleStart : 1;
        public float elevation;
        public string[] zones;
        public string Id => (IsTable ? "bb_table_meshy_" : "bb_dining_") + key.ToLowerInvariant();
        public string Dir => (IsTable ? "Assets/Art/DiningTables/" : Root) + key + "/";
    }

    static void Check(bool value,string error)
    {
        if (!value) throw new InvalidDataException(error);
    }

    static void Set(Object target, Action<SerializedObject> apply)
    {
        var obj = new SerializedObject(target);
        apply(obj);
        obj.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    static T Asset<T>(string path, Func<T> create) where T:Object
    {
        var result = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!result)
        {
            result = create();
            AssetDatabase.CreateAsset(result,path);
        }
        EditorUtility.SetDirty(result);
        return result;
    }

    static T Data<T>(string path) where T:ScriptableObject => Asset(path, ScriptableObject.CreateInstance<T>);

    static Mesh Geometry(Product entry, string source)
    {
        using var r = new BinaryReader(File.OpenRead(source));
        int count = r.ReadInt32(), slots = r.ReadInt32();
        Check(count > 3 && count < 250000 && slots == Math.Max(1, entry.zones.Length + entry.FirstEditableSlot),"Bad mesh header " + entry.key);
        Vector3 Read3() => new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        var pos = new Vector3[count]; var normals = new Vector3[count]; var uv = new Vector2[count];
        for (int i=0;i<count;i++)
        {
            pos[i] = Read3(); normals[i] = Read3(); uv[i] = new Vector2(r.ReadSingle(),r.ReadSingle());
        }
        var mesh = Asset(entry.Dir+"Model.asset",()=>new Mesh());
        mesh.Clear();
        mesh.name = entry.key;
        mesh.indexFormat = count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.vertices=pos; mesh.normals=normals; mesh.uv=uv; mesh.subMeshCount=slots;
        for(int i=0;i<slots;i++)
        {
            int length = r.ReadInt32();
            Check(length>0 && length%3==0 && length<1000000, "Invalid surface " + entry.key);
            int[] indices = new int[length];
            for(int j=0;j<length;j++) indices[j]=r.ReadInt32();
            mesh.SetTriangles(indices,i,false);
        }
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static Texture2D Import(string path, bool photo=false)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = photo ? TextureImporterType.Sprite :
            path.EndsWith("Normal.png") ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if(photo) importer.spriteImportMode=SpriteImportMode.Single;
        importer.sRGBTexture = !path.EndsWith("MetalSmooth.png") && !path.EndsWith("Normal.png");
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = !photo;
        importer.maxTextureSize = photo ? 1024 : 2048;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material[] Materials(Product entry, string zoneFamily = null)
    {
        Texture2D Map(string name) => Import(entry.Dir+name+".png");
        var albedo=Map("Base"); var normal=Map("Normal"); var metal=Map("MetalSmooth");
        string toneMap = entry.IsTable && zoneFamily == "Metal" && entry.family == "Wood" ? "ToneMetal" : "Tone";
        var tone=entry.zones.Length>0 && (!entry.IsTable || zoneFamily != null) ? Map(toneMap) : null;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        Check(shader && albedo && normal && metal && (entry.zones.Length==0 || entry.IsTable || tone),"Missing material maps");
        var materials=new Material[tone ? Ids.Length : 1];
        for(int i=0;i<materials.Length;i++)
        {
            string matId = i == 0 || !entry.IsTable ? Ids[i] : zoneFamily + "_" + Ids[i];
            var mat=Asset(entry.Dir+matId+".mat",()=>new Material(shader));
            mat.SetTexture("_BaseMap",i==0 ? albedo : tone);
            mat.SetColor("_BaseColor",entry.IsTable ? TableTint(zoneFamily, i) : Tints[i]);
            mat.SetTexture("_BumpMap",normal);
            mat.SetFloat("_BumpScale",entry.family=="Metal" ? .38f : .65f);
            mat.SetTexture("_MetallicGlossMap",metal);
            mat.SetFloat("_Metallic",1f);
            mat.SetFloat("_Smoothness",entry.family=="Metal" ? .68f : .79f);
            mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_NORMALMAP");
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.enableInstancing=true;
            materials[i]=mat;
        }
        return materials;
    }

    static Color32 TableTint(string family, int variant)
    {
        if (variant == 0) return new Color32(255,255,255,255);
        if (family == "Metal")
        {
            if (variant == 1) return new Color32(224,217,199,255);
            if (variant == 2) return new Color32(166,114,71,255);
            return new Color32(66,72,78,255);
        }
        if (variant == 1) return new Color32(237,200,153,255);
        if (variant == 2) return new Color32(152,97,62,255);
        return new Color32(94,71,56,255);
    }

    static void SetUpTable(Product p, GameObject root, Vector3 size)
    {
        var table = root.AddComponent<RestaurantTable>();
        var footprint = root.GetComponent<RestaurantPlacementFootprint>();
        var approach = new GameObject("CustomerApproachPoint").transform;
        var service = new GameObject("WaiterServicePoint").transform;
        approach.SetParent(root.transform, false);
        service.SetParent(root.transform, false);
        float offset = Mathf.Max(.65f, size.x * .25f);
        approach.localPosition = Vector3.left * (size.x * .5f + offset);
        service.localPosition = Vector3.right * (size.x * .5f + offset);
        Set(table, s =>
        {
            s.FindProperty("capacity").intValue = p.tableSeats;
            s.FindProperty("customerApproachPoint").objectReferenceValue = approach;
            s.FindProperty("waiterServicePoint").objectReferenceValue = service;
        });
        var definition = Data<RestaurantTableSeatingConfigurationDefinition>(p.Dir + "Seating.asset");
        Set(definition, s =>
        {
            s.FindProperty("configurationId").stringValue = p.Id;
            s.FindProperty("displayName").stringValue = p.title;
            s.FindProperty("shape").intValue = (int)(p.round ? RestaurantTableSeatingShape.Round : RestaurantTableSeatingShape.Rectangular);
            s.FindProperty("maximumCustomers").intValue = p.tableSeats;
            s.FindProperty("positiveZSeats").intValue = p.sideSeats;
            s.FindProperty("negativeZSeats").intValue = p.sideSeats;
            s.FindProperty("positiveXSeats").intValue = p.endSeats;
            s.FindProperty("negativeXSeats").intValue = p.endSeats;
            s.FindProperty("sideEndInset").floatValue = p.endSeats > 0 ? .16f : .10f;
        });
        var seating = root.AddComponent<RestaurantTableSeatingConfiguration>();
        Set(seating, s =>
        {
            s.FindProperty("table").objectReferenceValue = table;
            s.FindProperty("placementFootprint").objectReferenceValue = footprint;
            s.FindProperty("definition").objectReferenceValue = definition;
            s.FindProperty("seatingCenter").objectReferenceValue = root.transform;
        });
        var seatingCapability = AssetDatabase.LoadAssetAtPath<RestaurantAreaCapabilityDefinition>(
            "Assets/Data/Restaurant/AreaCapabilities/AreaCapability_CustomerSeating.asset");
        Check(seatingCapability, "Missing seating capability");
        Set(root.GetComponent<RestaurantAreaMember>(), s =>
        {
            var capabilities = s.FindProperty("requiredCapabilities");
            capabilities.arraySize = 1;
            capabilities.GetArrayElementAtIndex(0).objectReferenceValue = seatingCapability;
        });
        Check(seating.ValidateConfiguration(out string issue), p.Id + ": " + issue);
    }

    static void PublishItem(Product p,string input)
    {
        var mesh=Geometry(p,Path.Combine(input,p.key,"model.bin"));
        var mats=Materials(p);
        var item=Data<RestaurantPlaceableItemDefinition>(p.Dir+"Item.asset");
        var edit=Data<RestaurantEditableObjectDefinition>(p.Dir+"Editable.asset");
        var profile=Data<FurnitureFinishProfile>(p.Dir+"Profile.asset");
        bool fixedLook=p.zones.Length==0;
        float elevation = item.WallMountFromCenteredRoot ? item.WallMountBottomMeters : p.elevation;
        var size=mesh.bounds.size;
        Set(edit,s=>{
            s.FindProperty("definitionId").stringValue=p.Id;
            s.FindProperty("displayName").stringValue=p.title;
            s.FindProperty("canResize").boolValue=false;
            s.FindProperty("useCustomGridSize").boolValue=true;
            s.FindProperty("customGridSize").floatValue=p.elevation<0 ? .02f : .05f;
        });
        Set(item,s=>{
            s.FindProperty("itemId").stringValue=p.Id;
            s.FindProperty("displayName").stringValue=p.title;
            s.FindProperty("description").stringValue=item.RequiresWallSupport ? "Colocación en pared." :
                p.elevation<0 ? "Sobre una mesa o barra" : p.elevation>0 ? "Montaje elevado" : p.title;
            s.FindProperty("category").intValue=p.category;
            s.FindProperty("allowedRoomUses").intValue=p.uses;
            s.FindProperty("placementScope").intValue=(p.uses & (int)BistroBuilderRoomUse.Terrace)==0 ? 1 : 0;
            s.FindProperty("catalogSubcategory").stringValue=p.sub;
            s.FindProperty("dimensionsCentimeters").vector3Value=size*100;
            s.FindProperty("editableDefinition").objectReferenceValue=edit;
            s.FindProperty("purchasePrice").intValue=p.price;
            s.FindProperty("finishProfile").objectReferenceValue=profile;
            s.FindProperty("originalAppearance").intValue=(int)(fixedLook ? BistroBuilderOriginalAppearance.Textured : BistroBuilderOriginalAppearance.Editable);
        });
        string path=p.Dir+"Furniture.prefab";
        var root=new GameObject(p.key);
        try
        {
            var visual=new GameObject("Product",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));
            visual.transform.SetParent(root.transform,false);
            visual.GetComponent<MeshFilter>().sharedMesh=mesh;
            visual.GetComponent<MeshRenderer>().sharedMaterials=Enumerable.Repeat(mats[0],mesh.subMeshCount).ToArray();
            var box=visual.GetComponent<BoxCollider>();
            box.center=mesh.bounds.center;
            box.size=Vector3.Max(size,new Vector3(.03f,.016f,.03f));
            var obj=root.AddComponent<RestaurantPlaceableObject>();
            Set(obj,s=>{ s.FindProperty("itemDefinition").objectReferenceValue=item;s.FindProperty("instanceId").stringValue=""; });
            Set(root.GetComponent<RestaurantEditableObject>(),s=>{
                s.FindProperty("definition").objectReferenceValue=edit;
                s.FindProperty("editingEnabled").boolValue=true;
            });
            root.GetComponent<RestaurantPlacementFootprint>().ConfigureRuntime(Vector3.zero,new Vector2(size.x,size.z),0,true,.002f);
            if (elevation != 0f) root.AddComponent<BistroBuilderDisplayMount>().Configure(visual.transform, elevation);
            if (p.IsTable) SetUpTable(p, root, size);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
            Check(prefab,"Missing prefab "+p.key);
            Set(item,s=>s.FindProperty("prefab").objectReferenceValue=prefab.GetComponent<RestaurantPlaceableObject>());
        }
        finally { Object.DestroyImmediate(root); }

        var family=Enum.Parse<FurnitureSurfaceFamily>(p.family);
        var zones=new List<Zone>();
        var finishes=new List<FurnitureFinishDefinition>();
        int variantsCount = fixedLook ? 1 : Ids.Length;
        var choices = Enumerable.Range(0, variantsCount).Select(_ => new List<Choice>()).ToArray();
        var tableMaterials = new Dictionary<string, Material[]>();
        string[] tableLabels = { "Original", "Claro", "Cálido", "Oscuro" };
        // Slots before FirstEditableSlot keep the original atlas material.
        for(int i=0;i<Math.Max(1,p.zones.Length);i++)
        {
            string key="surface_"+i;
            var slot=new FurnitureFinishProfile.SlotBinding("Product",fixedLook?0:i+p.FirstEditableSlot);
            var zoneFamily = !fixedLook && p.IsTable ? Enum.Parse<FurnitureSurfaceFamily>(p.zoneFamilies[i]) : family;
            var optionsMaterials = mats;
            if (p.IsTable && !fixedLook && !tableMaterials.TryGetValue(zoneFamily.ToString(), out optionsMaterials))
                tableMaterials.Add(zoneFamily.ToString(), optionsMaterials = Materials(p, zoneFamily.ToString()));
            var zone=new Zone(key,fixedLook?"Acabado de fábrica":p.zones[i],zoneFamily,true,FurnitureFinishChannel.None,new[]{slot});
            var options=new List<string>();
            for(int v=0;v<optionsMaterials.Length;v++)
            {
                string code=key+"_"+Ids[v];
                var def=Data<FurnitureFinishDefinition>(p.Dir+code+".asset");
                string[] finishLabels = !p.IsTable ? Labels : zoneFamily == FurnitureSurfaceFamily.Metal
                    ? new[] { "Original", "Marfil", "Bronce", "Grafito" }
                    : new[] { "Original", "Roble claro", "Nogal cálido", "Madera ahumada" };
                def.EditorConfigure(p.Id+"_"+code,finishLabels[v],zoneFamily,optionsMaterials[v],FurnitureFinishChannel.BaseColorMap|FurnitureFinishChannel.NormalMap,new[]{"Published","InspectorB"});
                options.Add(def.FinishId);
                finishes.Add(def);choices[v].Add(new Choice(key,def));
            }
            zone.EditorSetOptions(options.ToArray());
            zones.Add(zone);
        }
        var variants=choices.Select((list,i)=>new Variant(Ids[i],p.IsTable ? tableLabels[i] : Labels[i],list.ToArray())).ToArray();
        profile.EditorConfigure(p.Id,p.title,item.Prefab.gameObject,zones.ToArray(),variants,Ids[0]);
        profile.EditorSetPhotographyContext("Dining");
        profile.EditorSetAvailableFinishes(finishes.ToArray());
        foreach(var variant in variants)
        {
            string photo=p.Dir+"Preview_"+variant.Id+".png";
            var state=new FurnitureFinishConfiguration{variantId=variant.Id};
            var sprite=BistroBuilderInspectorFinishPhotography.Bake(item,state);
            try { File.WriteAllBytes(photo,sprite.texture.EncodeToPNG()); }
            finally { Object.DestroyImmediate(sprite.texture);Object.DestroyImmediate(sprite); }
            variant.EditorSetThumbnail(Import(photo,true));
            if(variant.Id=="original")
            {
                var image=AssetDatabase.LoadAssetAtPath<Sprite>(photo);
                Check(image,"Missing thumbnail "+p.key);
                Set(item,s=>{
                    s.FindProperty("catalogIcon").objectReferenceValue=image;
                    s.FindProperty("inspectorPreview").objectReferenceValue=image;
                });
            }
        }
        EditorUtility.SetDirty(profile);
        var published=FurnitureFinishPublisher.Publish(profile);
        var copy=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var binding=copy.AddComponent<FurnitureFinishRuntimeBinding>();
            binding.EditorConfigure(published,Ids[0],true);
            binding.EditorConfigureProfile(profile);
            PrefabUtility.SaveAsPrefabAsset(copy,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(copy); }
        Debug.Log("DINING_ITEM "+p.title+" zones="+p.zones.Length+" triangles="+mesh.triangles.Length/3);
    }

    public static void Publish()
    {
        var args=Environment.GetCommandLineArgs();
        string input=args[Array.IndexOf(args,"-bb-collection")+1];
        var entries=JsonUtility.FromJson<Collection>(File.ReadAllText(Path.Combine(input,"items.json"))).items;
        var catalog=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>(Catalog);
        Check(catalog && entries.Length>0 && entries.Select(p=>p.Id).Distinct().Count()==entries.Length,"Incomplete collection");
        int filter = Array.IndexOf(args,"-bb-collection-filter");
        string[] selected = filter >= 0 ? args[filter+1].Split(',') : null;
        foreach(var p in entries)
        {
            if(selected != null && !selected.Contains(p.key)) continue;
            Check(!catalog.TryGetItem(p.Id,out var prior)||AssetDatabase.GetAssetPath(prior)==p.Dir+"Item.asset","Duplicate "+p.Id);
            PublishItem(p,input);
        }
        var items=entries.Select(p=>AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(p.Dir+"Item.asset")).ToList();
        var add=items.Where(item=>!catalog.Items.Contains(item)).ToArray();
        if(add.Length>0) Set(catalog,s=>{
            var array=s.FindProperty("items");
            foreach(var item in add)
            {
                int i=array.arraySize++;
                array.GetArrayElementAtIndex(i).objectReferenceValue=item;
            }
        });
        AssetDatabase.SaveAssets();
        Check(items.All(item=>item.HasValidPrefab && item.CatalogIcon && item.Prefab.ItemDefinition==item &&
            catalog.Items.Count(other=>other && other.ItemId==item.ItemId)==1),"Catalog validation failed");
        Debug.Log("DINING_COLLECTION_PASS "+items.Count);
    }
}

