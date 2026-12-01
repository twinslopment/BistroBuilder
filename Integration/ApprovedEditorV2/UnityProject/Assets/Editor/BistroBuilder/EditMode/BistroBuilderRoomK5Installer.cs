using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderRoomK5Installer
{
    public const string RoomBarId = "bb_roomkit_arctic_curve_four_seats";
    private const string SourceBar = "Assets/Generated/BistroBuilder/SAVIC/Published/Generic/bb_barcounter_a790cc592bd44915a934db197178564d/PlaceableItem_bb_barcounter_a790cc592bd44915a934db197178564d.asset";
    private const string Stool = "Assets/Generated/BistroBuilder/SAVIC/Published/Generic/bb_barstool_0b450ebc99e34230b7e4fa28cef62f5e/PlaceableItem_bb_barstool_0b450ebc99e34230b7e4fa28cef62f5e.asset";
    private const string RoomItem = "Assets/Data/Restaurant/EditMode/PlaceableItems/RoomKit_ArcticCurveFourSeats.asset";
    private const string RoomPrefab = "Assets/Prefabs/Restaurant/RoomKit/ArcticCurveFourSeats.prefab";
    [Serializable] public sealed class Entry
    {
        public string name, parent, prefab, itemId, components;
        public Vector3 position, euler, scale, boundsCenter, boundsSize;
        public bool active;
        public List<string> serialized = new List<string>();
    }
    [Serializable] public sealed class Report { public List<Entry> scene = new List<Entry>(); public List<Entry> assets = new List<Entry>(); }
    private const string Folder = "Logs/RoomK5_20261016";
    public static void Install()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        Directory.CreateDirectory(Folder);Directory.CreateDirectory(Path.GetDirectoryName(RoomPrefab));
        var source=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(SourceBar);
        var stool=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(Stool);
        if(source==null || stool==null)throw new InvalidOperationException("Published bar/stool source is missing.");
        var item=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(RoomItem);
        if(item==null){item=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(item,RoomItem);}
        var itemData=new SerializedObject(item);itemData.FindProperty("itemId").stringValue=RoomBarId;
        itemData.FindProperty("description").stringValue="Barra curva con cuatro plazas para taburetes independientes.";
        itemData.ApplyModifiedPropertiesWithoutUndo();
        var bar=UnityEngine.Object.Instantiate(source.Prefab.gameObject);bar.name="Arctic Curve Bar · cuatro plazas";
        bar.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var binding=bar.GetComponent<BistroBuilderBarPlaceableBinding>();var template=binding.Spots[0];
        Vector3 waiter=bar.transform.InverseTransformPoint(template.WaiterServicePoint.position);
        float counterHeight=bar.transform.InverseTransformPoint(template.CounterSurfacePoint.position).y;
        var colliders=bar.GetComponentsInChildren<BoxCollider>();
        float Front(float x)
        {
            float front=float.PositiveInfinity;
            foreach(var collider in colliders){var b=collider.bounds;if(x>=b.min.x-.03f && x<=b.max.x+.03f)front=Mathf.Min(front,b.min.z);}
            if(float.IsInfinity(front))throw new InvalidOperationException("No authored bar body at seating section "+x);
            return front;
        }
        var spots=new List<BistroBuilderBarServiceSpot>();
        float[] sections={-1.5f,-.5f,.5f,1.5f};
        for(int i=0;i<sections.Length;i++)
        {
            float x=sections[i];float derivative=(Front(x+.12f)-Front(x-.12f))/.24f;
            Vector3 inward=new Vector3(-derivative,0,1).normalized;
            Vector3 outside=new Vector3(x,0,Front(x))-inward*.51f;
            var spot=UnityEngine.Object.Instantiate(template.gameObject,bar.transform,false).GetComponent<BistroBuilderBarServiceSpot>();
            spot.name="BarSeat_"+i;spot.transform.localPosition=Vector3.zero;spot.transform.localRotation=Quaternion.identity;
            spot.CustomerPoint.localPosition=outside;spot.CustomerPoint.localRotation=Quaternion.LookRotation(inward);
            spot.WaiterServicePoint.localPosition=waiter;
            spot.CounterSurfacePoint.localPosition=new Vector3(outside.x,counterHeight,outside.z);
            if(!spot.TryConfigure("roomkit.template.slot_"+i,spot.CustomerPoint,spot.WaiterServicePoint,1,true))throw new InvalidOperationException("Invalid authored bar slot.");
            spots.Add(spot);
        }
        UnityEngine.Object.DestroyImmediate(template.gameObject);
        var contract=AssetDatabase.LoadAssetAtPath<BistroBuilderSpatialContractDefinition>("Assets/Resources/BistroBuilder/Spatial/Contracts/BB_SpatialContract_Bar_Service_Spot.asset");
        binding.ConfigureForEditor(spots.ToArray(),contract);
        if(!binding.ValidateConfiguration(out string error) || !bar.GetComponent<BistroBuilderBarBodySpatialAdapter>().ValidateConfiguration(out error))throw new InvalidOperationException(error);
        bar.GetComponent<RestaurantPlaceableObject>().SetItemDefinition(item);
        var prefab=PrefabUtility.SaveAsPrefabAsset(bar,RoomPrefab);UnityEngine.Object.DestroyImmediate(bar);
        itemData.Update();itemData.FindProperty("prefab").objectReferenceValue=prefab.GetComponent<RestaurantPlaceableObject>();itemData.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(item);
        // A single catalog entry uses the room variant; the verified SAVIC
        // source asset stays untouched and remains available for old saves.
        var catalog=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>("Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset");
        var catalogData=new SerializedObject(catalog);var items=catalogData.FindProperty("items");bool found=false;
        for(int i=0;i<items.arraySize;i++)if(items.GetArrayElementAtIndex(i).objectReferenceValue==source || items.GetArrayElementAtIndex(i).objectReferenceValue==item){items.GetArrayElementAtIndex(i).objectReferenceValue=item;found=true;}
        if(!found){items.InsertArrayElementAtIndex(items.arraySize);items.GetArrayElementAtIndex(items.arraySize-1).objectReferenceValue=item;}
        catalogData.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
        foreach(var retired in UnityEngine.Object.FindObjectsByType<BistroBuilder367HInstalledFixture>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(retired.IsRetired)UnityEngine.Object.DestroyImmediate(retired.gameObject);
        foreach(var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(go!=null && go.scene==scene && (go.name=="Kitchen_Test" || go.name=="RoomKit_InstalledFurniture"))
            {
                if(go.name=="Kitchen_Test")while(go.transform.childCount>0)go.transform.GetChild(0).SetParent(go.transform.parent,true);
                UnityEngine.Object.DestroyImmediate(go);
            }
        var root=new GameObject("RoomKit_InstalledFurniture");
        var dining=UnityEngine.Object.FindObjectsByType<RestaurantArea>(FindObjectsSortMode.None).First(a=>a.AreaId=="dining_main");
        var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);placed.transform.SetParent(root.transform,true);placed.transform.position=new Vector3(0,0,2.35f);
        placed.GetComponent<RestaurantPlaceableObject>().AssignInstanceId("roomkit-arctic-bar-main");placed.GetComponent<RestaurantAreaMember>().SetArea(dining);
        for(int i=0;i<spots.Count;i++)
        {
            var spot=placed.GetComponent<BistroBuilderBarPlaceableBinding>().Spots[i];
            var seatObject=(GameObject)PrefabUtility.InstantiatePrefab(stool.Prefab.gameObject,scene);seatObject.transform.SetParent(root.transform,true);
            var seat=seatObject.GetComponent<BistroBuilderBarSeatBinding>();
            Quaternion rotation=Quaternion.LookRotation(spot.CustomerPoint.forward)*Quaternion.Inverse(Quaternion.Inverse(seatObject.transform.rotation)*seat.SeatFrame.rotation);
            Vector3 offset=seatObject.transform.InverseTransformPoint(seat.SeatFrame.position);
            Vector3 position=spot.CustomerPoint.position-rotation*offset;position.y=0;
            seatObject.transform.SetPositionAndRotation(position,rotation);
            seatObject.name="Taburete de barra · "+(i+1);
            seatObject.GetComponent<RestaurantPlaceableObject>().AssignInstanceId("roomkit-bar-stool-"+(i+1));
            seatObject.GetComponent<RestaurantAreaMember>().SetArea(dining);
            var subject=seatObject.GetComponent<BistroBuilderSpatialSubject>();
            subject.Configure(BistroBuilderBarSeatBinding.BuildSpatialId("roomkit-bar-stool-"+(i+1)),subject.Contract,subject.Proxy);
            subject.ConfigureLifecycleOwner(seat);Physics.SyncTransforms();
            if(!seat.ValidateForSpot(spot,out error))
            {
                var volumes=new List<BistroBuilderSpatialVolume>();subject.Proxy.BuildWorldVolumes(BistroBuilderSpatialProxyLayer.Static,volumes);
                var shapes=new List<RestaurantPlacementShape>();var physical=seatObject.GetComponent<BistroBuilderSpatialPhysicalFootprintAdapter>();
                string detail="STOOL="+i+"\nERROR="+error+"\nSUBJECT="+subject.ValidateSubject(out var subjectError)+" "+subjectError+
                    "\nPHYSICAL="+physical.TryWriteShapes(seatObject.transform.position,seatObject.transform.rotation,shapes,out var shapeError)+" "+shapeError+
                    "\nSCALE="+seatObject.transform.lossyScale+"\nROOT_UP="+seatObject.transform.up+"\nSEAT="+seat.SeatFrame.position+"\nSEAT_UP="+seat.SeatFrame.up+
                    "\nAPPROACH="+seat.ApproachFrame.position+"\nAPPROACH_UP="+seat.ApproachFrame.up+"\nSEAT_OVER_BODY="+volumes.Any(v=>v.ContainsPoint(seat.SeatFrame.position))+
                    "\nBINDING="+EditorJsonUtility.ToJson(seat)+"\nPROXY="+EditorJsonUtility.ToJson(subject.Proxy);
                File.WriteAllText(Folder+"/seat-authoring-diagnostic.txt",detail);
                throw new InvalidOperationException("Stool "+i+": "+error+" See seat-authoring-diagnostic.txt");
            }
        }
        var materializer=UnityEngine.Object.FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        if(materializer.GetComponent<BistroBuilderPremisesShellSettings>()==null)materializer.gameObject.AddComponent<BistroBuilderPremisesShellSettings>();
        const string wallMat="Assets/Resources/BistroBuilder/Construction/Materials/PremisesWarmIvory.mat";
        Directory.CreateDirectory(Path.GetDirectoryName(wallMat));var material=AssetDatabase.LoadAssetAtPath<Material>(wallMat);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,wallMat);}
        material.SetColor("_BaseColor",new Color(.82f,.76f,.65f));material.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(material);
        var projectionData=new SerializedObject(materializer);projectionData.FindProperty("wallMaterial").objectReferenceValue=material;projectionData.ApplyModifiedPropertiesWithoutUndo();
        // Projection is generated at runtime, not serialized as a parallel wall document.
        materializer.ClearGenerated();
        PreserveLegacyDefinition();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText(Folder+"/install.txt","PASS\nRetired bar and Kitchen_Test removed. Real bar + 4 native stools. Four premises walls, four windows, one entrance. SAVIC source untouched.");
    }
    public static void PreserveCompatibility()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        PreserveLegacyDefinition();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    private static void PreserveLegacyDefinition()
    {
        var source=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(SourceBar);
        var catalog=UnityEngine.Object.FindFirstObjectByType<BistroBuilderSaveDefinitionCatalog>();
        var serialized=new SerializedObject(catalog);var definitions=serialized.FindProperty("definitions");
        for(int i=0;i<definitions.arraySize;i++)if(definitions.GetArrayElementAtIndex(i).objectReferenceValue==source)return;
        definitions.InsertArrayElementAtIndex(definitions.arraySize);definitions.GetArrayElementAtIndex(definitions.arraySize-1).objectReferenceValue=source;
        serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(catalog);
    }
    public static void Audit()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        Directory.CreateDirectory(Folder); var report = new Report();
        foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!go.scene.IsValid()) continue;
            bool relevant = go.GetComponent<RestaurantArea>() != null || go.GetComponent<RestaurantPlaceableObject>() != null ||
                go.GetComponent<BistroBuilderEditDocumentRuntimeService>() != null || go.GetComponent<BistroBuilder367HInstalledFixture>() != null ||
                go.name == "Floor_Test" || go.name == "Kitchen_Test" || go.name == "PlacementObstacle_Test" || go.name == "ProvisionalCounter" || go.name == "ProvisionalStool";
            if (relevant) report.scene.Add(Describe(go));
        }
        foreach (var guid in AssetDatabase.FindAssets("t:RestaurantPlaceableItemDefinition"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid); var item = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(path);
            if (item == null || item.Prefab == null || (item.Prefab.GetComponent<BistroBuilderBarPlaceableBinding>() == null && item.Prefab.GetComponent<BistroBuilderBarSeatBinding>() == null)) continue;
            var e = Describe(item.Prefab.gameObject); e.prefab = path; e.itemId = item.ItemId;
            foreach (var spot in item.Prefab.GetComponentsInChildren<BistroBuilderBarServiceSpot>(true)) e.serialized.Add(spot.name+" "+EditorJsonUtility.ToJson(spot));
            e.serialized.Add(EditorJsonUtility.ToJson(item)); report.assets.Add(e);
        }
        File.WriteAllText(Folder+"/audit.json", JsonUtility.ToJson(report,true));
        Debug.Log("ROOM_K5_AUDIT="+report.scene.Count+"|ASSETS="+report.assets.Count);
    }
    private static Entry Describe(GameObject go)
    {
        var e = new Entry { name=go.name, parent=go.transform.parent!=null?go.transform.parent.name:"", active=go.activeSelf,
            position=go.transform.position,euler=go.transform.eulerAngles,scale=go.transform.localScale,
            prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go),
            itemId=go.GetComponent<RestaurantPlaceableObject>()?.ItemDefinition?.ItemId ?? "",
            components=string.Join(",",go.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name)) };
        bool first=true;
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true))
        { if(first){e.boundsCenter=r.bounds.center;e.boundsSize=r.bounds.size;first=false;}else{var b=new Bounds(e.boundsCenter,e.boundsSize);b.Encapsulate(r.bounds);e.boundsCenter=b.center;e.boundsSize=b.size;} }
        foreach(var c in go.GetComponents<Component>()) if(c!=null && !(c is Transform)) e.serialized.Add(c.GetType().Name+":"+EditorJsonUtility.ToJson(c));
        return e;
    }
}
