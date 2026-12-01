using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BistroBuilder.FurnitureFinishes;

/// <summary>Visual-only recovery of published glTF geometry missing in Player.
/// Resources are indexed by canonical item ID and original mesh identity.
/// No collider, transform, definition, registration or saved field is changed.</summary>
public static class BistroBuilderPublishedVisualBindings
{
    [Serializable] private sealed class Entry { public string itemId="",resource="",sourceGuid="",sourceFileId="";public Vector3 modelPosition=Vector3.zero,modelScale=Vector3.one;public Quaternion modelRotation=Quaternion.identity; }
    [Serializable] private sealed class Data { public Entry[] entries=Array.Empty<Entry>(); }
    private static Dictionary<string,Entry> entries;
    private static readonly Dictionary<string,Mesh> meshes=new();
    public static bool TryResolveMissing(RestaurantPlaceableItemDefinition definition,GameObject model,out MeshRenderer renderer,out Mesh mesh)
    {
        renderer=null;mesh=null;if(definition==null||model==null)return false;
        var missing=model.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponent<MeshFilter>()?.sharedMesh==null).ToArray();
        if(missing.Length!=1)return false;
        if(!TryGetPublishedMesh(definition,out mesh))return false;renderer=missing[0];return true;
    }
    public static bool TryGetPublishedMesh(RestaurantPlaceableItemDefinition definition,out Mesh mesh)
    {
        mesh=null;if(definition==null)return false;
        if(entries==null){var text=Resources.Load<TextAsset>("BistroBuilder/Rendering/PublishedVisualBindings");entries=text!=null?(JsonUtility.FromJson<Data>(text.text)?.entries??Array.Empty<Entry>()).ToDictionary(e=>e.itemId,StringComparer.Ordinal):new Dictionary<string,Entry>();}
        if(!entries.TryGetValue(definition.ItemId,out var binding))return false;
        if(!meshes.TryGetValue(binding.resource,out mesh)){mesh=Resources.Load<Mesh>(binding.resource);if(mesh!=null)meshes[binding.resource]=mesh;}
        return mesh!=null&&mesh.vertexCount>0;
    }
    public static void RestoreInstance(RestaurantPlaceableObject item)
    {
        if(item!=null)RestoreVisual(item.ItemDefinition,item.gameObject);
    }
    public static bool RestoreVisual(RestaurantPlaceableItemDefinition definition,GameObject root)
    {
        if(root==null||definition==null)return false;
        var renderers=root.GetComponentsInChildren<Renderer>(true);
        if(renderers.Any(r=>r is SkinnedMeshRenderer s&&s.sharedMesh!=null||r is MeshRenderer&&r.GetComponent<MeshFilter>()?.sharedMesh!=null))return true;
        if(!TryGetPublishedMesh(definition,out var mesh))return false;
        var profile=definition.FinishProfile;if(profile==null)return false;
        var state=FurnitureFinishConfiguration.Default(profile);if(!state.Validate(profile,out _))return false;
        var slots=profile.Zones.SelectMany(z=>z.Slots).ToArray();var paths=slots.Select(s=>s.RendererPath??"").Distinct().ToArray();if(slots.Length==0||paths.Length!=1)return false;
        var node=root.transform;bool created=false;
        foreach(string part in paths[0].Split('/').Where(p=>!string.IsNullOrEmpty(p))){var child=node.Find(part);if(child==null){child=new GameObject(part).transform;child.SetParent(node,false);created=true;}node=child;}
        if(created&&entries.TryGetValue(definition.ItemId,out var binding)){node.localPosition=binding.modelPosition;node.localRotation=binding.modelRotation;node.localScale=binding.modelScale;}
        node.gameObject.layer=root.layer;var filter=node.GetComponent<MeshFilter>()??node.gameObject.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
        var renderer=node.GetComponent<MeshRenderer>()??node.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=new Material[Mathf.Max(mesh.subMeshCount,slots.Max(s=>s.MaterialIndex)+1)];renderer.enabled=true;renderer.forceMeshLod=0;
        return state.TryApply(root,profile,out _);
    }
}
