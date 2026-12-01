using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Published visual meshes. LOD0, materials and vertex positions match their source.</summary>
public sealed class BistroBuilderFurnitureRenderLibrary : ScriptableObject
{
    [Serializable] public sealed class Entry { public Mesh source; public string visualResource; [NonSerialized] public Mesh loaded; }
    public List<Entry> entries=new List<Entry>();
    Dictionary<Mesh,Entry> lookup;
    public Mesh Find(Mesh source)
    {
        if(source==null)return null;
        if(lookup==null){lookup=new Dictionary<Mesh,Entry>();foreach(var entry in entries)if(entry.source!=null&&!string.IsNullOrEmpty(entry.visualResource))lookup[entry.source]=entry;}
        if(!lookup.TryGetValue(source,out var match))return null;
        if(match.loaded==null)match.loaded=Resources.Load<Mesh>(match.visualResource);
        return match.loaded;
    }
}
