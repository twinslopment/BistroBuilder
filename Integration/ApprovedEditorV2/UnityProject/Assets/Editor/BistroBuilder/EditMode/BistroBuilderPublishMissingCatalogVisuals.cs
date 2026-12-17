using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using BistroBuilder.FurnitureFinishes;

/// <summary>Publish small imported meshes absent from the existing visual library.
/// Reads the importer assets directly; never changes a prefab or a collider.</summary>
public static class BistroBuilderPublishMissingCatalogVisuals
{
    [Serializable] private sealed class Part{public int[] triangles=Array.Empty<int>();}
    [Serializable] private sealed class TextureBinding{public string property="",path="";}
    [Serializable] private sealed class Surface{public Color baseColor=Color.white;public float metallic=1,roughness=1;public TextureBinding[] textures=Array.Empty<TextureBinding>();}
    [Serializable] private sealed class Geometry{public string key="";public Vector3[] vertices=Array.Empty<Vector3>(),normals=Array.Empty<Vector3>();public Vector2[] uv=Array.Empty<Vector2>();public Part[] submeshes=Array.Empty<Part>();public Surface[] materials=Array.Empty<Surface>();}
    public static void Run()
    {
        const string root="Assets/Resources/BistroBuilder/Rendering/Meshes";int created=0;
        string repository=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../.."));
        string payloads=Path.Combine(repository,"output/UIVisualMigration/2026-11-16/EditorReference/mesh-recovery/direct");
        foreach(string payload in Directory.GetFiles(payloads,"*.json"))
        {
            var geometry=JsonUtility.FromJson<Geometry>(File.ReadAllText(payload));string target=root+"/"+geometry.key+".asset";
            if(!Regex.IsMatch(geometry.key,@"^[0-9a-f]{32}_gltf\d+$")||geometry.vertices.Length==0||geometry.vertices.Length>250000)throw new InvalidOperationException("Invalid direct mesh payload");
            RestoreOriginalMaterials(geometry);
            if(File.Exists(target))continue;
            var mesh=new Mesh{name=geometry.key,indexFormat=geometry.vertices.Length>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};mesh.vertices=geometry.vertices;mesh.uv=geometry.uv;mesh.subMeshCount=geometry.submeshes.Length;
            for(int sub=0;sub<geometry.submeshes.Length;sub++)mesh.SetTriangles(geometry.submeshes[sub].triangles,sub,false);
            if(geometry.normals.Length==geometry.vertices.Length)mesh.normals=geometry.normals;else mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,target);created++;
        }
        PublishFixedCatalogMaterials();
        AssetDatabase.SaveAssets();
        var start=new System.Diagnostics.ProcessStartInfo("C:/Users/mruperez/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe","\""+Path.Combine(repository,"Tools/UIVisualMigration/PreparePublishedVisualBindings.py")+"\""){WorkingDirectory=repository,UseShellExecute=false,CreateNoWindow=true,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
        using(var process=System.Diagnostics.Process.Start(start)){string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new InvalidOperationException(error);Debug.Log(output);}
        AssetDatabase.ImportAsset("Assets/Resources/BistroBuilder/Rendering/PublishedVisualBindings.json",ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("BB_SMALL_VISUAL_PUBLICATIONS|CREATED="+created);
    }
    private static void PublishFixedCatalogMaterials()
    {
        const string catalog = "Assets/Generated/BistroBuilder/SAVIC/Published/Generic";
        foreach (var guid in AssetDatabase.FindAssets("t:RestaurantPlaceableItemDefinition", new[] { catalog }))
        {
            var item = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null || !item.HasFixedOriginalAppearance) continue;
            var profile = item.FinishProfile;
            foreach (var zone in profile.Zones)
            {
                var finish = profile.FindVariant(profile.DefaultVariantId)?.FindFinish(zone.Id);
                var texture = FurnitureFinishMaterialProperties.ReadTexture(finish?.Material);
                if (finish == null || texture == null) throw new InvalidOperationException("Original artwork missing: " + item.ItemId);
                bool mirror = item.OriginalAppearance == BistroBuilderOriginalAppearance.Mirror;
                var shader = mirror
                    ? Resources.Load<Shader>("BistroBuilder/Rendering/FixedMirrorFinish")
                    : Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("Original appearance shader missing: " + item.ItemId);
                string target = AssetDatabase.GetAssetPath(finish).Replace(".asset", "_fixed.mat");
                var material = AssetDatabase.LoadAssetAtPath<Material>(target);
                if (material == null)
                {
                    material = new Material(shader) { name = item.DisplayName + " · original" };
                    AssetDatabase.CreateAsset(material, target);
                }
                material.shader = shader;
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                if (!mirror)
                {
                    material.SetFloat("_Metallic", .08f);
                    material.SetFloat("_Smoothness", .28f);
                }
                EditorUtility.SetDirty(material);
                var serialized = new SerializedObject(finish);
                serialized.FindProperty("material").objectReferenceValue = material;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static void RestoreOriginalMaterials(Geometry geometry)
    {
        string sourceGuid=geometry.key.Substring(0,32);
        foreach(string path in Directory.GetFiles("Assets/Generated/FurnitureFinishes","*_original.asset",SearchOption.AllDirectories))
        {
            if(!File.ReadAllText(path).Contains("guid: "+sourceGuid))continue;
            var finish=AssetDatabase.LoadAssetAtPath<FurnitureFinishDefinition>(path);if(finish==null||finish.Material!=null)continue;
            if(geometry.materials.Length!=1)throw new InvalidOperationException("Ambiguous original material: "+path);
            var template=AssetDatabase.LoadAssetAtPath<Material>(path.Replace("_original.asset","_warm.mat"));if(template==null)throw new InvalidOperationException("Missing original glTF shader template: "+path);
            string target=path.Replace(".asset",".mat");var material=AssetDatabase.LoadAssetAtPath<Material>(target);
            if(material==null){material=new Material(template){name=Path.GetFileNameWithoutExtension(target)};AssetDatabase.CreateAsset(material,target);}
            var surface=geometry.materials[0];material.SetColor("baseColorFactor",surface.baseColor);material.SetFloat("metallicFactor",surface.metallic);material.SetFloat("roughnessFactor",surface.roughness);
            foreach(var binding in surface.textures)
            {
                AssetDatabase.ImportAsset(binding.path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(binding.path);bool normal=binding.property=="normalTexture";var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(importer.textureType!=type||importer.sRGBTexture!=(binding.property=="baseColorTexture")||importer.maxTextureSize!=4096){importer.textureType=type;importer.sRGBTexture=binding.property=="baseColorTexture";importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
                material.SetTexture(binding.property,AssetDatabase.LoadAssetAtPath<Texture2D>(binding.path));
            }
            EditorUtility.SetDirty(material);var serialized=new SerializedObject(finish);serialized.FindProperty("material").objectReferenceValue=material;serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(finish);
            Debug.Log("BB_ORIGINAL_GLTF_MATERIAL_RESTORED|"+path);
        }
    }
}
