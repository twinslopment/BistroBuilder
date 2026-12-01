using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BistroBuilderFurnitureRenderAuthoring
{
    public static void Publish()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        var catalog=UnityEngine.Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        if(catalog==null)throw new InvalidOperationException("Canonical catalog unavailable");catalog.RebuildCatalog();
        const string root="Assets/Resources/BistroBuilder/Rendering";
        if(!AssetDatabase.IsValidFolder(root))AssetDatabase.CreateFolder("Assets/Resources/BistroBuilder","Rendering");
        if(!AssetDatabase.IsValidFolder(root+"/Meshes"))AssetDatabase.CreateFolder(root,"Meshes");
        const string path=root+"/FurnitureRenderLibrary.asset";
        var library=AssetDatabase.LoadAssetAtPath<BistroBuilderFurnitureRenderLibrary>(path);
        if(library==null){library=ScriptableObject.CreateInstance<BistroBuilderFurnitureRenderLibrary>();AssetDatabase.CreateAsset(library,path);}
        var sources=new HashSet<Mesh>();
        foreach(var item in catalog.AvailableItems)if(item!=null&&item.Prefab!=null)
            foreach(var filter in item.Prefab.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh!=null&&filter.sharedMesh.vertexCount>=12000)sources.Add(filter.sharedMesh);
        var entries=new List<BistroBuilderFurnitureRenderLibrary.Entry>();var report=new List<string>();
        foreach(var source in sources)
        {
            if(Enumerable.Range(0,source.subMeshCount).Any(i=>source.GetTopology(i)!=MeshTopology.Triangles))continue;
            if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long localId))continue;
            string target=root+"/Meshes/"+guid+"_"+localId+".asset";
            var visual=UnityEngine.Object.Instantiate(source);visual.name="RenderLOD_"+source.name;
            MeshLodUtility.GenerateMeshLods(visual,8);
            if(visual.vertexCount!=source.vertexCount||visual.bounds!=source.bounds||visual.subMeshCount!=source.subMeshCount)throw new InvalidOperationException("LOD changed source geometry: "+source.name);
            if(!source.vertices.SequenceEqual(visual.vertices)||!source.normals.SequenceEqual(visual.normals)||!source.uv.SequenceEqual(visual.uv))throw new InvalidOperationException("LOD modified original vertex attributes: "+source.name);
            for(int sub=0;sub<source.subMeshCount;sub++)if(!SameTriangles(source.GetIndices(sub,0),visual.GetIndices(sub,0)))throw new InvalidOperationException("LOD0 changed oriented source triangles: "+source.name+" old="+source.GetIndexCount(sub,0)+" new="+visual.GetIndexCount(sub,0));
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(target);
            if(stored==null){AssetDatabase.CreateAsset(visual,target);stored=visual;}else{EditorUtility.CopySerialized(visual,stored);UnityEngine.Object.DestroyImmediate(visual);EditorUtility.SetDirty(stored);}
            entries.Add(new BistroBuilderFurnitureRenderLibrary.Entry{source=source,visualResource=target.Substring("Assets/Resources/".Length).Replace(".asset","")});
            report.Add(source.name+"|VERTICES="+source.vertexCount+"|LODS="+stored.lodCount+"|LOD0="+stored.GetIndexCount(0,0)+"|LAST="+stored.GetIndexCount(0,stored.lodCount-1));
        }
        library.entries=entries;EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs/EditorFluidity20261017");File.WriteAllLines("Logs/EditorFluidity20261017/furniture-lod.txt",new[]{"PUBLISHED="+entries.Count}.Concat(report));
        if(entries.Count==0)throw new InvalidOperationException("No published furniture mesh LODs");
        Debug.Log("BB_FURNITURE_LOD=PASS|MESHES="+entries.Count);
    }
    public static void ValidatePublished()
    {
        var library=Resources.Load<BistroBuilderFurnitureRenderLibrary>("BistroBuilder/Rendering/FurnitureRenderLibrary");
        if(library==null||library.entries.Count==0)throw new InvalidOperationException("Missing published render LOD library");
        var report=new List<string>{"PUBLISHED="+library.entries.Count};
        foreach(var entry in library.entries)
        {
            var source=entry.source;
            if(source!=null&&string.IsNullOrEmpty(entry.visualResource)&&AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long localId))entry.visualResource="BistroBuilder/Rendering/Meshes/"+guid+"_"+localId;
            var visual=string.IsNullOrEmpty(entry.visualResource)?null:Resources.Load<Mesh>(entry.visualResource);
            if(source==null||visual==null||visual.lodCount<2||source.vertexCount!=visual.vertexCount||source.bounds!=visual.bounds||source.subMeshCount!=visual.subMeshCount)throw new InvalidOperationException("Invalid published render LOD entry");
            if(!source.vertices.SequenceEqual(visual.vertices)||!source.normals.SequenceEqual(visual.normals)||!source.uv.SequenceEqual(visual.uv))throw new InvalidOperationException("Published LOD vertex attributes changed");
            ulong first=0,last=0;
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                if(!SameTriangles(source.GetIndices(sub,0),visual.GetIndices(sub,0)))throw new InvalidOperationException("Published LOD0 changed oriented triangles");
                first+=visual.GetIndexCount(sub,0);last+=visual.GetIndexCount(sub,visual.lodCount-1);
            }
            report.Add(AssetDatabase.GetAssetPath(source)+"|VERTICES="+source.vertexCount+"|LODS="+visual.lodCount+"|LOD0_INDICES="+first+"|LAST_INDICES="+last);
        }
        EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs/EditorFluidity20261017");File.WriteAllLines("Logs/EditorFluidity20261017/furniture-lod.txt",report);
        Debug.Log("BB_FURNITURE_LOD_VALIDATION=PASS|MESHES="+library.entries.Count);
    }
    static bool SameTriangles(int[] a,int[] b)
    {
        if(a.Length!=b.Length)return false;
        var counts=new Dictionary<(int,int,int),int>();
        (int,int,int) Key(int x,int y,int z)=>x<=y&&x<=z?(x,y,z):y<=z?(y,z,x):(z,x,y);
        for(int i=0;i<a.Length;i+=3){var key=Key(a[i],a[i+1],a[i+2]);counts.TryGetValue(key,out int count);counts[key]=count+1;}
        for(int i=0;i<b.Length;i+=3){var key=Key(b[i],b[i+1],b[i+2]);if(!counts.TryGetValue(key,out int count)||count==0)return false;counts[key]=count-1;}
        return counts.Values.All(x=>x==0);
    }
}
