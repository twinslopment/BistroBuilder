using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BistroBuilder.Editor.Savic
{
    /// <summary>Adopts the delivered prefabs as kitchen placeables and keeps their authored model and controls.</summary>
    public static class BistroBuilderKitchenDeliveries
    {
        private const string Root = "Assets/Art/KitchenDeliveries/";
        private const string CatalogPath = "Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset";
        private static readonly (string folder, string prefab, string id, string label, string description, int price, bool tabletop)[] Deliveries =
        {
            ("Freidora01", "BB_Freidora_01", "bb_kitchen_freidora_01", "Freidora profesional",
                "Freidora de sobremesa de acero inoxidable con cesta, termostato y válvula.", 420, true),
            ("MesaTrabajo01", "BB_MesaTrabajo_01", "bb_kitchen_mesa_trabajo_01", "Mesa de trabajo de acero",
                "Mesa de preparación de 180 × 65 cm con cuatro cajones y encimera de acero.", 450, false)
        };

        [MenuItem("Tools/Bistro Builder/SAVIC/Publish Kitchen Deliveries")]
        public static void Publish()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>(CatalogPath);
            Require(catalog, "Missing main placeable catalog.");
            foreach (var delivery in Deliveries)
            {
                string folder = Root + delivery.folder + "/";
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + delivery.prefab + ".prefab");
                Require(source, "Missing authored prefab: " + delivery.prefab);
                Require(delivery.tabletop ? source.GetComponentInChildren<BBFreidora01Controls>(true) != null :
                    source.GetComponentInChildren<BBMesaTrabajo01Drawers>(true) != null,
                    "Missing authored control component: " + delivery.prefab);
                Require(source.GetComponentsInChildren<Collider>(true).Length > 1, "Missing authored colliders: " + delivery.prefab);

                string itemPath = folder + "Item.asset";
                bool registered = catalog.TryGetItem(delivery.id, out var existing);
                Require(!registered || AssetDatabase.GetAssetPath(existing) == itemPath, "Duplicate placeable ID: " + delivery.id);
                var item = GetOrCreate<RestaurantPlaceableItemDefinition>(itemPath);
                var editable = GetOrCreate<RestaurantEditableObjectDefinition>(folder + "Editable.asset");
                Edit(editable, data =>
                {
                    data.FindProperty("definitionId").stringValue = delivery.id;
                    data.FindProperty("displayName").stringValue = delivery.label;
                    data.FindProperty("description").stringValue = delivery.description;
                    data.FindProperty("canResize").boolValue = false;
                    data.FindProperty("useCustomGridSize").boolValue = true;
                    data.FindProperty("customGridSize").floatValue = delivery.tabletop ? .02f : .05f;
                });

                string iconPath = folder + "FotoCatalogo.png";
                if (AssetImporter.GetAtPath(iconPath) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = 1024;
                    importer.SaveAndReimport();
                }
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                Require(icon, "Missing catalog photograph: " + delivery.id);

                var root = new GameObject(delivery.prefab + "_Placeable");
                try
                {
                    var product = new GameObject("Product").transform;
                    product.SetParent(root.transform, false);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
                    visual.transform.SetParent(product, false);
                    var lod = visual.GetComponentsInChildren<LODGroup>(true).FirstOrDefault(group => group.lodCount == 3);
                    Require(lod, "Missing three authored LODs: " + delivery.id);
                    var renderers = lod.GetLODs()[0].renderers.Where(renderer => renderer != null).ToArray();
                    Require(renderers.Length > 0, "LOD0 is empty: " + delivery.id);
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    Vector3 size = bounds.size;
                    Require(delivery.tabletop ? size.x > .34f && size.x < .47f && size.z > .48f && size.z < .64f
                        : Mathf.Abs(size.x - 1.8f) < .02f && Mathf.Abs(size.y - .85f) < .02f && Mathf.Abs(size.z - .65f) < .025f,
                        "Unexpected model scale: " + delivery.id + " " + size.ToString("F3"));
                    visual.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                    // Some FBX collision markers carry their scale in centimeters.
                    // Keep the authored shapes and correct the unit conversion in the placeable.
                    foreach (var box in visual.GetComponentsInChildren<BoxCollider>(true))
                    {
                        if (box.size != Vector3.one * 2f || box.transform.lossyScale.magnitude <= 2f) continue;
                        box.size *= .01f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                    }

                    Edit(item, data =>
                    {
                        data.FindProperty("itemId").stringValue = delivery.id;
                        data.FindProperty("displayName").stringValue = delivery.label;
                        data.FindProperty("description").stringValue = delivery.description;
                        data.FindProperty("category").intValue = (int)RestaurantPlaceableItemCategory.KitchenEquipment;
                        data.FindProperty("placementScope").intValue = (int)RestaurantPlaceableEnvironmentScope.InteriorOnly;
                        data.FindProperty("allowedRoomUses").intValue = (int)BistroBuilderRoomUse.Kitchen;
                        data.FindProperty("catalogSubcategory").stringValue = delivery.tabletop ? "cooking" : "preparation";
                        data.FindProperty("providesTabletopSupport").boolValue = !delivery.tabletop;
                        data.FindProperty("requiresTabletopSupport").boolValue = delivery.tabletop;
                        data.FindProperty("requiresKitchenWorkbench").boolValue = delivery.tabletop;
                        data.FindProperty("dimensionsCentimeters").vector3Value = size * 100f;
                        data.FindProperty("editableDefinition").objectReferenceValue = editable;
                        data.FindProperty("catalogIcon").objectReferenceValue = icon;
                        data.FindProperty("inspectorPreview").objectReferenceValue = icon;
                        data.FindProperty("originalAppearance").intValue = (int)BistroBuilderOriginalAppearance.Textured;
                        if (!registered) data.FindProperty("purchasePrice").intValue = delivery.price;
                    });

                    var placeable = root.AddComponent<RestaurantPlaceableObject>();
                    Edit(placeable, data => data.FindProperty("itemDefinition").objectReferenceValue = item);
                    Edit(root.GetComponent<RestaurantEditableObject>(), data =>
                    {
                        data.FindProperty("definition").objectReferenceValue = editable;
                        data.FindProperty("editingEnabled").boolValue = true;
                    });
                    root.GetComponent<RestaurantPlacementFootprint>().ConfigureRuntime(Vector3.zero, new Vector2(size.x, size.z),
                        0f, true, .002f);
                    if (delivery.tabletop) root.AddComponent<BistroBuilderDisplayMount>().Configure(product, -1f);

                    var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "Placeable.prefab");
                    Require(prefab, "Could not save placeable: " + delivery.id);
                    Edit(item, data => data.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<RestaurantPlaceableObject>());
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }

                if (!registered)
                    Edit(catalog, data =>
                    {
                        var items = data.FindProperty("items");
                        int index = items.arraySize++;
                        items.GetArrayElementAtIndex(index).objectReferenceValue = item;
                    });
                AssetDatabase.SaveAssets();
                var adoption = SavicEditorContext.Instance.LegacyAdoption.AdoptOne(itemPath);
                Require(adoption.Succeeded, "SAVIC adoption failed: " + delivery.id + " · " + adoption.Message);
                Require(catalog.Items.Count(candidate => candidate && candidate.ItemId == delivery.id) == 1 &&
                    item.Prefab && item.Prefab.ItemDefinition == item, "Invalid catalog registration: " + delivery.id);
                Debug.Log("BB_KITCHEN_DELIVERY=PASS|" + delivery.id + "|" + adoption.SavicId);
            }
            AssetDatabase.SaveAssets();
        }

        private static void Edit(Object target, Action<SerializedObject> configure)
        {
            var data = new SerializedObject(target);
            configure(data);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
