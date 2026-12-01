using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Idempotent, explicitly authored content installation. It does not
/// infer construction from names and never reimports or edits source meshes.</summary>
public static class BistroBuilderTableResizeAuthoring
{
    [Serializable] private sealed class Catalog { public Profile[] profiles; }
    [Serializable] private sealed class Profile
    {
        public string itemId, name;
        public int supportLayout, capacityLimit;
        public Vector3 minimum, maximum;
        public float stretchHalfSpan, footHeight, topHeight, underside, pitch, corner;
    }
    public static void Install()
    {
        const string folder = "Assets/Data/Restaurant/TableResizing";
        var specs = JsonUtility.FromJson<Catalog>(File.ReadAllText(folder + "/table-resize-profiles.json"));
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>("Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset");
        foreach (var spec in specs.profiles)
        {
            var item = catalog.Items.Single(i => i != null && i.ItemId == spec.itemId);
            string path = AssetDatabase.GetAssetPath(item.Prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var configuration = root.GetComponent<RestaurantTableSeatingConfiguration>();
                if (configuration == null || root.GetComponent<RestaurantTable>() == null) throw new InvalidOperationException("Missing table components: " + path);
                var bounds = BistroBuilderResizeGeometry.LocalBounds(root.GetComponent<RestaurantPlaceableObject>());
                string profilePath = folder + "/TableResize_" + spec.name + ".asset";
                var profile = AssetDatabase.LoadAssetAtPath<RestaurantTableResizeDefinition>(profilePath);
                if (profile == null) { profile = ScriptableObject.CreateInstance<RestaurantTableResizeDefinition>(); AssetDatabase.CreateAsset(profile, profilePath); }
                var data = new SerializedObject(profile);
                data.FindProperty("referenceBounds").boundsValue = bounds;
                data.FindProperty("referenceScale").vector3Value = root.transform.lossyScale;
                data.FindProperty("supportLayout").enumValueIndex = spec.supportLayout;
                data.FindProperty("minimumCentimeters").vector3Value = spec.minimum;
                data.FindProperty("maximumCentimeters").vector3Value = spec.maximum;
                data.FindProperty("horizontalStretchHalfSpan").floatValue = spec.stretchHalfSpan;
                data.FindProperty("footPreservationHeight").floatValue = spec.footHeight;
                data.FindProperty("topPreservationHeight").floatValue = spec.topHeight;
                data.FindProperty("tabletopUndersideHeight").floatValue = spec.underside;
                data.FindProperty("mountingBlendHeight").floatValue = .025f;
                data.FindProperty("comfortableSpacePerCustomer").floatValue = spec.pitch;
                data.FindProperty("cornerReservation").floatValue = spec.corner;
                data.FindProperty("maximumCustomers").intValue = spec.capacityLimit;
                data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(profile);
                var tableData = new SerializedObject(configuration);
                tableData.FindProperty("resizeDefinition").objectReferenceValue = profile;
                tableData.ApplyModifiedPropertiesWithoutUndo();
                if (root.GetComponent<BistroBuilderTableParametricGeometry>() == null) root.AddComponent<BistroBuilderTableParametricGeometry>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        // Resize availability is explicit content policy as well as a guarded API.
        foreach (var item in catalog.Items.Where(i => i != null && i.EditableDefinition != null))
        {
            var editable = new SerializedObject(item.EditableDefinition);
            bool table = item.Prefab != null && item.Prefab.GetComponent<RestaurantTable>() != null;
            editable.FindProperty("canResize").boolValue = table;
            editable.ApplyModifiedPropertiesWithoutUndo();
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        File.WriteAllText("Logs/TableResize20261016/authoring.txt", "PASS\nTABLE_PROFILES=" + specs.profiles.Length + "\nNON_TABLE_RESIZE=DISABLED\n");
    }
}
