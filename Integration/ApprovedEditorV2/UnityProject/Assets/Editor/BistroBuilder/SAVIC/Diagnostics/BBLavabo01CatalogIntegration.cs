using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace BistroBuilder.Editor.Savic
{
    // Explicit, non-destructive adoption of the authored functional prefab.
    public static class BBLavabo01CatalogIntegration
    {
        const string Dir="Assets/Art/Sanitary/Lavabo01";
        const string Id="bb_sanitary_lavabo_01";
        const string Source=Dir+"/BB_Lavabo_01.prefab";
        const string Wrapper=Dir+"/Lavabo_01_Placeable.prefab";
        const string Item=Dir+"/PlaceableItem_Lavabo_01.asset";
        const string Editable=Dir+"/EditableObject_Lavabo_01.asset";
        const string Catalog="Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset";
        static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
        static void Edit(UnityEngine.Object target,Action<SerializedObject> configure){
            var so=new SerializedObject(target);configure(so);so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);
        }
        static SerializedProperty Field(SerializedObject so,string field){
            var p=so.FindProperty(field);Check(p!=null,"Missing serialized property "+field);return p;
        }
        static T GetOrCreate<T>(string path) where T:ScriptableObject{
            var a=AssetDatabase.LoadAssetAtPath<T>(path);
            if(a==null){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);}
            return a;
        }
        [MenuItem("Tools/Bistro Builder/SAVIC/Adopt Functional Lavabo 01")]
        public static void Run(){
            var catalog=AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>(Catalog);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            Check(catalog!=null && source!=null,"Catalog or authored prefab missing");
            var authoredWater=source.GetComponent<BBLavabo01Water>();
            Check(authoredWater!=null,"Missing authored water controller");
            Check(source.GetComponentsInChildren<MeshCollider>(true).Any(c=>c.name=="L01_Cubeta_ceramica_LOD1" && !c.convex),"Hollow ceramic collider missing");
            Check(source.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Interaction_Wash_"))==2,"Hand anchors missing");
            var existing=catalog.Items.FirstOrDefault(x=>x!=null&&x.ItemId==Id);
            Check(existing==null||AssetDatabase.GetAssetPath(existing)==Item,"Stable id already belongs to another item");
            var item=GetOrCreate<RestaurantPlaceableItemDefinition>(Item);
            var edit=GetOrCreate<RestaurantEditableObjectDefinition>(Editable);
            Edit(edit,s=>{
                Field(s,"definitionId").stringValue=Id;
                Field(s,"displayName").stringValue="Lavabo suspendido blanco";
                Field(s,"description").stringValue="Lavabo funcional con grifo monomando.";
                Field(s,"canResize").boolValue=false;
            });
            Edit(item,s=>{
                Field(s,"itemId").stringValue=Id;
                Field(s,"displayName").stringValue="Lavabo suspendido blanco";
                Field(s,"description").stringValue="Mueble suspendido, cubeta ceramica y grifo funcional.";
                Field(s,"category").intValue=(int)RestaurantPlaceableItemCategory.ServiceEquipment;
                Field(s,"placementScope").intValue=(int)RestaurantPlaceableEnvironmentScope.InteriorOnly;
                Field(s,"allowedRoomUses").intValue=(int)BistroBuilderRoomUse.Bathroom;
                Field(s,"catalogSubcategory").stringValue="support";
                Field(s,"dimensionsCentimeters").vector3Value=new Vector3(80,107.35f,46);
                Field(s,"editableDefinition").objectReferenceValue=edit;
                if(existing==null)Field(s,"purchasePrice").intValue=250;
                var icon=AssetDatabase.LoadAssetAtPath<Sprite>(Dir+"/Vista_Produccion.png");
                if(icon!=null)Field(s,"catalogIcon").objectReferenceValue=icon;
            });
            var g=new GameObject("Lavabo_01_Placeable");
            try{
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(source);
                visual.transform.SetParent(g.transform,false);
                var renderers=visual.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.name.EndsWith("_LOD1")&&!r.name.EndsWith("_LOD2")).ToArray();
                Check(renderers.Length==21,"Unexpected LOD0");
                var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                Check(Mathf.Abs(bounds.size.x-.8f)<.005f && Mathf.Abs(bounds.size.z-.46f)<.005f,"Unexpected footprint "+bounds.size);
                var place=g.AddComponent<RestaurantPlaceableObject>();
                Edit(place,s=>{Field(s,"itemDefinition").objectReferenceValue=item;Field(s,"instanceId").stringValue="";});
                Edit(g.GetComponent<RestaurantEditableObject>(),s=>{Field(s,"definition").objectReferenceValue=edit;Field(s,"editingEnabled").boolValue=true;});
                Edit(g.GetComponent<RestaurantPlacementFootprint>(),s=>{
                    Field(s,"localCenter").vector3Value=new Vector3(bounds.center.x,0,bounds.center.z);
                    Field(s,"size").vector2Value=new Vector2(bounds.size.x,bounds.size.z);
                    Field(s,"blocksOtherPlacements").boolValue=true;
                    Field(s,"minimumClearance").floatValue=0;
                });
                var prefab=PrefabUtility.SaveAsPrefabAsset(g,Wrapper);
                Check(prefab!=null,"Placeable prefab save failed");
                Edit(item,s=>Field(s,"prefab").objectReferenceValue=prefab.GetComponent<RestaurantPlaceableObject>());
            }finally{UnityEngine.Object.DestroyImmediate(g);}
            bool inserted=false;
            try{
                if(existing==null){
                    Edit(catalog,s=>{var a=Field(s,"items");a.InsertArrayElementAtIndex(a.arraySize);a.GetArrayElementAtIndex(a.arraySize-1).objectReferenceValue=item;});
                    inserted=true;
                }
                AssetDatabase.SaveAssets();
                Check(catalog.TryGetItem(Id,out var found)&&found==item&&found.HasValidPrefab,"Catalog registration failed");
                var adoption=SavicEditorContext.Instance.LegacyAdoption.AdoptOne(Item);
                Check(adoption.Succeeded,"SAVIC adoption rejected: "+adoption.Message);
                Check(catalog.Items.Count(x=>x!=null&&x.ItemId==Id)==1,"Duplicate catalog item");
                File.WriteAllText("Lavabo01_CatalogIntegration.txt","PASS\nItem="+Id+"\nSAVIC="+adoption.SavicId+"\nPrefab="+Wrapper+"\n"+adoption.Message);
                Debug.Log("BB_LAVABO_CATALOG_PASS "+adoption.SavicId);
            }catch{
                if(inserted){
                    Edit(catalog,s=>{var a=Field(s,"items");for(int i=a.arraySize-1;i>=0;i--)if(a.GetArrayElementAtIndex(i).objectReferenceValue==item){a.GetArrayElementAtIndex(i).objectReferenceValue=null;a.DeleteArrayElementAtIndex(i);}});
                    AssetDatabase.SaveAssets();
                }
                throw;
            }
        }
        public static void Batch(){
            try{Run();EditorApplication.Exit(0);}
            catch(Exception e){Debug.LogError("BB_LAVABO_CATALOG_FAIL "+e);EditorApplication.Exit(1);}
        }
    }
}