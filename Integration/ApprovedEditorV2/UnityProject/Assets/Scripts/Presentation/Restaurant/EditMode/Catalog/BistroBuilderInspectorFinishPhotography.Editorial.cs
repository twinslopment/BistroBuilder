using System;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static partial class BistroBuilderInspectorFinishPhotography
{
    private static readonly Dictionary<string,(Sprite image,Rect footprint)> editorialPhotos=new();private static readonly Queue<string> editorialPhotoOrder=new();
    private static readonly HashSet<string> editorialWarnings=new();
    public static Sprite EditorialProduct(RestaurantPlaceableItemDefinition item,FurnitureFinishConfiguration state=null,bool portrait=false)
        => RenderEditorialProduct(item,state,768,portrait?1024:640).image;

    public static Sprite EditorialCatalogProduct(RestaurantPlaceableItemDefinition item, out Rect footprint)
    {
        var photo = RenderEditorialProduct(item, null, 448, 448, catalogCard:true);
        footprint = photo.footprint;
        return photo.image;
    }

    public static Sprite EditorialInspectorProduct(RestaurantPlaceableItemDefinition item,FurnitureFinishConfiguration state,out Rect footprint)
    {
        var photo=RenderEditorialProduct(item,state,768,336,true);
        footprint=photo.footprint;
        return photo.image;
    }

    private static (Sprite image,Rect footprint) RenderEditorialProduct(RestaurantPlaceableItemDefinition item,FurnitureFinishConfiguration state,int w,int h,bool inspector=false,bool catalogCard=false)
    {
        if(item==null||item.Prefab==null)return default;state??=item.FinishProfile!=null?FurnitureFinishConfiguration.Default(item.FinishProfile):null;string key=item.ItemId+":"+(state?.Key??"default")+":"+h;
        if(editorialPhotos.TryGetValue(key,out var cached)&&cached.image!=null)return cached;
        var rig=new GameObject("__EditorialProduct_VisualOnly"){hideFlags=HideFlags.HideAndDontSave};rig.transform.position=Vector3.one*2000;
        var bakedMeshes=new List<Mesh>();
        var previous=RenderTexture.active;var ambient=RenderSettings.ambientLight;var ambientMode=RenderSettings.ambientMode;var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);var masks=lights.Select(l=>l.cullingMask).ToArray();RenderTexture rt=null;
        try
        {
            BistroBuilderPublishedVisualBindings.TryResolveMissing(item,item.Prefab.gameObject,out var missingRenderer,out var publishedMesh);
            var authoredRenderers=item.Prefab.GetComponentsInChildren<Renderer>(true).Where(r=>r is MeshRenderer||r is SkinnedMeshRenderer).ToArray();var soleVisual=authoredRenderers.Length==1?authoredRenderers[0].transform:null;
            var model=CopyEditorialVisual(item.Prefab.transform,rig.transform,true,missingRenderer!=null?missingRenderer.transform:null,publishedMesh,soleVisual,bakedMeshes);
            if(model.GetComponentsInChildren<MeshRenderer>(true).Length==0)BistroBuilderPublishedVisualBindings.RestoreVisual(item,model.gameObject);
            if(state!=null&&item.FinishProfile!=null)state.TryApply(model.gameObject,item.FinishProfile,out _);
            var renderers=model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();if(renderers.Length==0){if(editorialWarnings.Add(key))Debug.LogWarning("Editorial product has no visible meshes: "+item.ItemId+" · source="+string.Join(";",authoredRenderers.Select(r=>r.name+" active="+r.gameObject.activeSelf+" enabled="+r.enabled+" mesh="+(r.GetComponent<MeshFilter>()?.sharedMesh?.name??"NULL")))+" · replacement="+(publishedMesh!=null?publishedMesh.name:"NULL")+" · copy renderers="+model.GetComponentsInChildren<MeshRenderer>(true).Length);return (item.InspectorPreview,default);}
            var bounds=BoundsOf(renderers);model.localScale*=1.3f/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);bounds=BoundsOf(renderers);
            var camera=new GameObject("ProductCamera",typeof(Camera)).GetComponent<Camera>();camera.transform.SetParent(rig.transform,false);camera.enabled=false;camera.cullingMask=1<<Layer;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.fieldOfView=30;camera.aspect=w/(float)h;camera.nearClipPlane=.02f;camera.farClipPlane=30;camera.allowHDR=false;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
            var from=new Vector3(item.Category==RestaurantPlaceableItemCategory.Seating?.85f:-.85f,.60f,1).normalized;camera.transform.rotation=Quaternion.LookRotation(-from,Vector3.up);
            var inverse=Quaternion.Inverse(camera.transform.rotation);float distance=.1f;
            for(int n=0;n<8;n++){var point=inverse*Vector3.Scale(bounds.extents,new Vector3((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1));distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(point.x)/camera.aspect,Mathf.Abs(point.y))*1.12f/Mathf.Tan(15*Mathf.Deg2Rad)-point.z);}
            camera.transform.position=bounds.center+from*distance;
            foreach(var light in lights)light.cullingMask&=~(1<<Layer);RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.60f,.56f);
            var keyLight=LightFor(rig.transform,1.3f,new Color(1,.96f,.88f),false);keyLight.transform.rotation=Quaternion.Euler(48,-35,0);
            var fill=LightFor(rig.transform,.65f,new Color(.95f,.97f,1),false);fill.transform.rotation=Quaternion.Euler(35,135,0);
            if(inspector)
            {
                keyLight.transform.rotation=Quaternion.LookRotation(camera.transform.right*.8f+Vector3.down*.9f+camera.transform.forward*.28f);
                fill.color=new Color(1,.94f,.85f);
            }
            if (catalogCard)
            {
                var keyDirection = camera.transform.right * .48f + camera.transform.forward * .32f + Vector3.down;
                keyLight.transform.rotation = Quaternion.LookRotation(keyDirection);
                fill.transform.rotation = Quaternion.LookRotation(-camera.transform.right * .55f + Vector3.down * .6f + camera.transform.forward * .35f);
                fill.intensity = .76f;
            }
            var footprint = (inspector || catalogCard) && HasFloorContact(item) ? ProjectFloor(bounds, camera) : default;
            camera.allowMSAA = true;
            camera.allowDynamicResolution = false;
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            rt.Create();
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = (catalogCard ? "Catalog studio " : "Editorial ") + item.ItemId,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                wrapMode = TextureWrapMode.Clamp
            };
            var frame = new Rect(0, 0, w, h);
            texture.ReadPixels(frame, 0, 0);
            if (catalogCard)
            {
                frame = CatalogSilhouette(texture);
                if (frame.width <= 0 || frame.height <= 0)
                {
                    Object.Destroy(texture);
                    return (item.CatalogIcon ?? item.InspectorPreview, default);
                }
                if (footprint.width > 0) footprint = FootprintInCatalogFrame(footprint, frame, w, h);
            }
            texture.Apply(true, true);
            var sprite = catalogCard ? Sprite.Create(texture, frame, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect) :
                Sprite.Create(texture, frame, Vector2.one * .5f, 100);

            var photo=(sprite,footprint);editorialPhotos[key]=photo;editorialPhotoOrder.Enqueue(key);
            while(editorialPhotoOrder.Count>64){string oldKey=editorialPhotoOrder.Dequeue();var old=editorialPhotos[oldKey].image;editorialPhotos.Remove(oldKey);if(old!=null){Object.Destroy(old.texture);Object.Destroy(old);}}
            return photo;
        }
        catch(Exception error){Debug.LogWarning("Editorial product preview: "+item.ItemId+" · "+error.Message);return (item.InspectorPreview,default);}
        finally
        {RenderTexture.active=previous;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;for(int n=0;n<lights.Length;n++)if(lights[n]!=null)lights[n].cullingMask=masks[n];if(rt!=null){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(rig);foreach(var baked in bakedMeshes)Object.DestroyImmediate(baked);}
    }
    private static Rect CatalogSilhouette(Texture2D photo)
    {
        int width = photo.width, height = photo.height;
        var pixels = photo.GetRawTextureData<Color32>();
        int minX = width, minY = height, maxX = -1, maxY = -1;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (pixels[y * width + x].a < 12) continue;
            minX = Mathf.Min(minX, x);
            minY = Mathf.Min(minY, y);
            maxX = Mathf.Max(maxX, x);
            maxY = Mathf.Max(maxY, y);
        }
        if (maxX < minX || maxY < minY) return default;

        int pad = Mathf.Max(8, Mathf.CeilToInt(Mathf.Max(maxX - minX, maxY - minY) * .035f));
        return Rect.MinMaxRect(Mathf.Max(0, minX - pad), Mathf.Max(0, minY - pad),
            Mathf.Min(width, maxX + pad + 1), Mathf.Min(height, maxY + pad + 1));
    }

    private static Rect FootprintInCatalogFrame(Rect footprint, Rect frame, int width, int height)
    {
        return Rect.MinMaxRect(
            Mathf.Clamp01((footprint.xMin * width - frame.xMin) / frame.width),
            Mathf.Clamp01((footprint.yMin * height - frame.yMin) / frame.height),
            Mathf.Clamp01((footprint.xMax * width - frame.xMin) / frame.width),
            Mathf.Clamp01((footprint.yMax * height - frame.yMin) / frame.height));
    }

    private static bool HasFloorContact(RestaurantPlaceableItemDefinition item)
    {
        return !string.Equals(item.CatalogSubcategory,"ceiling",StringComparison.OrdinalIgnoreCase)
            && !string.Equals(item.CatalogSubcategory,"wall",StringComparison.OrdinalIgnoreCase)
            && item.FinishProfile?.PhotographyContext?.StartsWith("KitchenWall",StringComparison.OrdinalIgnoreCase)!=true;
    }

    private static Rect ProjectFloor(Bounds bounds,Camera camera)
    {
        // Project the four corners of the supporting plane with the same camera as the asset.
        var lower=bounds.min;
        var upper=bounds.max;
        var min=Vector2.one;
        var max=Vector2.zero;
        for(int corner=0;corner<4;corner++)
        {
            var ground=new Vector3((corner&1)==0?lower.x:upper.x,lower.y,(corner&2)==0?lower.z:upper.z);
            Vector2 screen=camera.WorldToViewportPoint(ground);
            min=Vector2.Min(min,screen);
            max=Vector2.Max(max,screen);
        }
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    // Player can omit the nested glTF renderer from a dormant catalog prefab.
    // Build only its published visual and finish slots in the disposable photo rig.
    private static bool TryRestorePublishedPhoto(RestaurantPlaceableItemDefinition item,Transform root,FurnitureFinishConfiguration state)
    {
        var profile=item.FinishProfile;if(profile==null||state==null||!BistroBuilderPublishedVisualBindings.TryGetPublishedMesh(item,out var mesh))return false;
        var slots=profile.Zones.SelectMany(z=>z.Slots).ToArray();var paths=slots.Select(s=>s.RendererPath??"").Distinct().ToArray();if(slots.Length==0||paths.Length!=1)return false;
        var node=root;foreach(var part in paths[0].Split('/').Where(p=>!string.IsNullOrEmpty(p))){var child=node.Find(part);if(child==null){child=new GameObject(part).transform;child.SetParent(node,false);}node=child;}
        for(var ancestor=node;ancestor!=null&&ancestor!=root.parent;ancestor=ancestor.parent){ancestor.gameObject.SetActive(true);ancestor.gameObject.layer=Layer;}
        (node.GetComponent<MeshFilter>()??node.gameObject.AddComponent<MeshFilter>()).sharedMesh=mesh;
        var renderer=node.GetComponent<MeshRenderer>()??node.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterials=new Material[Mathf.Max(mesh.subMeshCount,slots.Max(s=>s.MaterialIndex)+1)];renderer.enabled=true;renderer.forceMeshLod=(short)Mathf.Min(2,mesh.lodCount-1);
        if(state.TryApply(root.gameObject,profile,out _)&&renderer.sharedMaterials.All(m=>m!=null))return true;
        Object.DestroyImmediate(renderer);Object.DestroyImmediate(node.GetComponent<MeshFilter>());return false;
    }
    // The photograph owns only copied meshes and renders LOD0 without activating
    // gameplay components. Authored child visibility and transforms are preserved.
    private static Transform CopyEditorialVisual(Transform source,Transform parent,bool root=false,Transform replacementTarget=null,Mesh replacement=null,Transform soleVisual=null,List<Mesh> bakedMeshes=null)
    {
        var copy=new GameObject(source.name).transform;copy.SetParent(parent,false);copy.gameObject.layer=Layer;
        copy.gameObject.SetActive(root||source.gameObject.activeSelf||(soleVisual!=null&&(source==soleVisual||soleVisual.IsChildOf(source))));
        copy.localPosition=source.localPosition;copy.localRotation=source.localRotation;copy.localScale=source.localScale;
        var filter=source.GetComponent<MeshFilter>();var skin=source.GetComponent<SkinnedMeshRenderer>();Renderer renderer=source.GetComponent<MeshRenderer>();if(renderer==null)renderer=skin;
        bool chosen=true;var lod=source.GetComponentInParent<LODGroup>();
        if(lod!=null&&renderer!=null){var levels=lod.GetLODs();if(levels.Length>0)chosen=levels[0].renderers.Contains(renderer);}
        if(source==soleVisual)chosen=true;
        var mesh=filter!=null?filter.sharedMesh:null;if(mesh==null&&source==replacementTarget)mesh=replacement;
        if(mesh==null&&skin!=null&&skin.sharedMesh!=null)
        {var baked=new Mesh{name="Editorial pose · "+source.name};skin.BakeMesh(baked);if(baked.vertexCount>0){mesh=baked;bakedMeshes?.Add(baked);}else{Object.DestroyImmediate(baked);mesh=skin.sharedMesh;}}
        if(chosen&&renderer!=null&&mesh!=null)
        {copy.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var visual=copy.gameObject.AddComponent<MeshRenderer>();visual.sharedMaterials=renderer.sharedMaterials;visual.enabled=true;visual.forceMeshLod=0;}
        foreach(Transform child in source)CopyEditorialVisual(child,copy,false,replacementTarget,replacement,soleVisual,bakedMeshes);return copy;
    }
}
