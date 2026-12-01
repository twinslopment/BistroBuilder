using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BistroBuilderTableResizeAudit
{
    public static void Run()
    {
        var log = new StringBuilder();
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>("Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset");
        foreach (var item in catalog.Items.Where(i => i.Prefab != null && i.Prefab.GetComponent<RestaurantTable>() != null))
        {
            var root = item.Prefab.transform;
            log.AppendLine("TABLE=" + item.ItemId + "|" + item.DisplayName + "|" + AssetDatabase.GetAssetPath(item.Prefab) + "|" + item.DimensionsCentimeters + "|ROOTSCALE=" + root.localScale);
            var conf = item.Prefab.GetComponent<RestaurantTableSeatingConfiguration>();
            log.AppendLine("CONFIG=" + AssetDatabase.GetAssetPath(conf != null ? conf.Definition : null) + "|CAP=" + item.Prefab.GetComponent<RestaurantTable>().Capacity);
            foreach (var f in item.Prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = f.sharedMesh; if (mesh == null) continue;
                var mat = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var verts = mesh.vertices.Select(v => mat.MultiplyPoint3x4(v)).ToArray();
                var bounds = new Bounds(verts[0], Vector3.zero); foreach (var p in verts) bounds.Encapsulate(p);
                log.AppendLine("MESH=" + f.name + "|" + AssetDatabase.GetAssetPath(mesh) + "|N=" + verts.Length + "|READ=" + mesh.isReadable + "|MIN=" + bounds.min.ToString("F4") + "|MAX=" + bounds.max.ToString("F4"));
                var parents = Enumerable.Range(0, verts.Length).ToArray();
                Func<int,int> find = null; find = i => parents[i] == i ? i : (parents[i] = find(parents[i]));
                Action<int,int> union = (a,b) => parents[find(a)] = find(b);
                var weld = new Dictionary<string,int>();
                for (int i=0; i<verts.Length; i++) { var v=verts[i]; string key=Mathf.RoundToInt(v.x*100000)+","+Mathf.RoundToInt(v.y*100000)+","+Mathf.RoundToInt(v.z*100000); if(weld.TryGetValue(key,out int j)) union(i,j); else weld[key]=i; }
                var tris=mesh.triangles; for(int i=0;i<tris.Length;i+=3){union(tris[i],tris[i+1]);union(tris[i],tris[i+2]);}
                foreach(var g in Enumerable.Range(0,verts.Length).GroupBy(i=>find(i)).OrderByDescending(g=>g.Count()).Take(24))
                { var b=new Bounds(verts[g.First()],Vector3.zero);foreach(int j in g)b.Encapsulate(verts[j]); log.AppendLine("PART="+g.Count()+"|MIN="+b.min.ToString("F4")+"|MAX="+b.max.ToString("F4")); }
                var bands=verts.GroupBy(v=>Mathf.Round(v.y*1000)/1000).OrderByDescending(g=>g.Count()).Take(12);
                log.AppendLine("YBANDS="+string.Join(";",bands.Select(g=>g.Key.ToString("F3")+":"+g.Count())));
            }
        }
        Directory.CreateDirectory("Logs/TableResize20261016"); File.WriteAllText("Logs/TableResize20261016/audit.txt",log.ToString()); Debug.Log(log.ToString());
    }
}
