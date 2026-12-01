using System;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>On-demand product photograph of real published meshes/materials.
/// Only visual copies are created: no furniture lifecycle, seating or physics.
/// Bounded cache; no material mutation, image tinting or recolouring of a photo.</summary>
public static partial class BistroBuilderInspectorFinishPhotography
{
    const int Size = 1024, Layer = 31;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static readonly Queue<string> order = new Queue<string>();
    static readonly HashSet<Texture2D> owned = new HashSet<Texture2D>();
    public static Sprite Bake(RestaurantPlaceableItemDefinition item, FurnitureFinishConfiguration state) => Render(item,state);
    public static int CachedPhotographs => cache.Count;
    public static Sprite Get(RestaurantPlaceableItemDefinition item, FurnitureFinishConfiguration state)
    {
        string key = item.ItemId + ":" + state.Key;
        if (cache.TryGetValue(key, out var existing) && existing != null) return existing;
        var matching = item.FinishProfile.Variants.FirstOrDefault(v => item.FinishProfile.Zones.All(z =>
            state.Resolve(item.FinishProfile,z.Id) == v.FindFinish(z.Id)));
        var thumbnail = matching?.Thumbnail;
        var sprite = thumbnail != null ? Sprite.Create(thumbnail,new Rect(0,0,thumbnail.width,thumbnail.height),Vector2.one*.5f,100) : Render(item, state);
        if (thumbnail == null) owned.Add(sprite.texture);
        cache[key] = sprite; order.Enqueue(key);
        while (order.Count > 8)
        {
            string oldest = order.Dequeue(); var old = cache[oldest]; cache.Remove(oldest);
            if (old != null) { if(owned.Remove(old.texture))Object.Destroy(old.texture); Object.Destroy(old); }
        }
        return sprite;
    }
    static Sprite Render(RestaurantPlaceableItemDefinition item, FurnitureFinishConfiguration state)
    {
        var group = new GameObject("__InspectorPhotoVisualOnly") { hideFlags = HideFlags.HideAndDontSave };
        var temporary = new List<Object>(); var previous = RenderTexture.active;
        var ambientMode = RenderSettings.ambientMode; var ambient = RenderSettings.ambientLight;
        var sourceLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        var masks = sourceLights.Select(l=>l.cullingMask).ToArray();
        try
        {
            group.transform.position = Vector3.one * 2000;
            var model = CopyVisual(item.Prefab.transform, group.transform);
            model.name = "Product";
            if (!state.TryApply(model.gameObject,item.FinishProfile,out string error)) throw new InvalidOperationException(error);
            var renderers = model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            Bounds bounds = BoundsOf(renderers);
            model.localScale *= 1.25f / Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            bounds = BoundsOf(renderers);
            model.position -= new Vector3(bounds.center.x-group.transform.position.x,bounds.min.y-group.transform.position.y,bounds.center.z-group.transform.position.z);
            bounds = BoundsOf(renderers);
            bool bar=item.FinishProfile.PhotographyContext=="Bar";
            bool wall=item.FinishProfile.PhotographyContext.StartsWith("KitchenWall");
            string photo = bar ? "RestaurantBarPhotoR1" : wall ?
                item.FinishProfile.PhotographyContext=="KitchenWallAngle" ? "RestaurantKitchenPhotoR2" : "RestaurantKitchenPhotoR1" : "RestaurantEditorialBackdropR1";
            var cameraObject = new GameObject("Camera",typeof(Camera)); cameraObject.transform.SetParent(group.transform,false);
            var camera = cameraObject.GetComponent<Camera>(); camera.enabled=false;
            camera.cullingMask=1<<Layer; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.clear;
            camera.fieldOfView=30; camera.aspect=1; camera.nearClipPlane=.02f; camera.farClipPlane=50;
            camera.allowHDR=false; camera.allowMSAA=true; camera.useOcclusionCulling=false;
            cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
            float physical=Mathf.Max(item.WidthCentimeters,item.DepthCentimeters)/100;
            float approximate=physical*.65f/Mathf.Tan(15*Mathf.Deg2Rad);
            float elevation=Mathf.Clamp((1.75f-item.HeightCentimeters/200)/Mathf.Max(.5f,approximate)*1.31f,.06f,.4f);
            Vector3 from=(wall?(item.FinishProfile.PhotographyContext=="KitchenWallAngle"?new Vector3(-.65f,-.15f,1):new Vector3(0,-.13f,1)):
                bar?new Vector3(-.85f,elevation,-1):item.Category==RestaurantPlaceableItemCategory.Seating?new Vector3(.85f,.55f,1):new Vector3(-.85f,.55f,1)).normalized;
            camera.transform.rotation=Quaternion.LookRotation(-from,Vector3.up);
            var inverse=Quaternion.Inverse(camera.transform.rotation); float distance=.1f;
            for(int c=0;c<8;c++)
            {
                var p=inverse*Vector3.Scale(bounds.extents,new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1));
                distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))*(bar?1.02f:1.22f)/Mathf.Tan(15*Mathf.Deg2Rad)-p.z);
            }
            camera.transform.position=bounds.center+from*distance;
            if(bar){var projection=camera.projectionMatrix;projection.m12+=.16f;camera.projectionMatrix=projection;}
            foreach(var light in sourceLights)light.cullingMask&=~(1<<Layer);
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.60f,.64f);
            Vector3 forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
            Light key=LightFor(group.transform,1.35f,new Color(1,.96f,.88f),true);
            key.transform.rotation=Quaternion.LookRotation(wall?Vector3.right*.35f-Vector3.forward+Vector3.down*.45f:
                bar?camera.transform.right*.35f+forward*.9f+Vector3.down*.6f:camera.transform.right*.7f+forward*.25f+Vector3.down*.9f);
            Light fill=LightFor(group.transform,.65f,new Color(.90f,.94f,1),false);
            fill.transform.rotation=Quaternion.LookRotation(-camera.transform.right*.3f+Vector3.down*.6f-forward*.4f);
            var floor=GameObject.CreatePrimitive(wall?PrimitiveType.Cube:PrimitiveType.Plane);floor.layer=Layer;floor.transform.SetParent(group.transform,false);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            var receiverRenderer=floor.GetComponent<Renderer>();receiverRenderer.sharedMaterial=MaterialFor(new Color(.35f,.35f,.35f),false,temporary);
            receiverRenderer.shadowCastingMode=ShadowCastingMode.Off;
            floor.transform.position=wall?bounds.center-Vector3.forward*(bounds.extents.z+.012f):new Vector3(bounds.center.x,bounds.min.y-.002f,bounds.center.z);
            floor.transform.localScale=wall?new Vector3(20,20,.01f):Vector3.one*4;
            var rt=new RenderTexture(Size,Size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};temporary.Add(rt);rt.Create();camera.targetTexture=rt;
            var pixels=new Texture2D(Size,Size,TextureFormat.RGBA32,false,false);temporary.Add(pixels);
            Func<Color[]> capture=()=>{camera.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,Size,Size),0,0);pixels.Apply(false,false);return pixels.GetPixels();};
            var shadows=renderers.Select(r=>r.shadowCastingMode).ToArray(); var materials=renderers.Select(r=>r.sharedMaterials).ToArray();
            foreach(var r in renderers)r.enabled=false;var receiver=capture();
            foreach(var r in renderers){r.enabled=true;r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;}var cast=capture();
            floor.SetActive(false);for(int i=0;i<renderers.Length;i++)renderers[i].shadowCastingMode=shadows[i];var beauty=capture();
            var white=MaterialFor(Color.white,true,temporary);
            foreach(var r in renderers)r.sharedMaterials=Enumerable.Repeat(white,r.sharedMaterials.Length).ToArray();var coverage=capture();
            var normal=wall?Vector3.forward:Vector3.up;
            var plane=new Plane(normal,floor.transform.position);
            var planeU=Vector3.right;var planeV=wall?Vector3.up:Vector3.forward;
            var contact=ContactOcclusion(model.gameObject,bounds,plane,planeU,planeV,temporary,out var contactCenter,out var contactSize);
            var background=Resources.Load<Texture2D>("BistroBuilder/UI/GalleryViva/"+photo);
            if(background==null)throw new InvalidOperationException("Falta el ambiente fotográfico publicado.");
            // GPU readback works even when the published background is not CPU readable.
            float aspect=(float)background.width/background.height;
            float uvWidth=aspect>1?1/aspect:1,uvHeight=aspect<1?aspect:1;
            Graphics.Blit(background,rt,new Vector2(uvWidth,uvHeight),new Vector2((1-uvWidth)*.5f,1-uvHeight));RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,Size,Size),0,0);pixels.Apply(false,false);
            var plate=pixels.GetPixels();var output=new Color[plate.Length];
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++)
            {
                int i=x+y*Size;float alpha=Mathf.Clamp01(coverage[i].linear.r);
                float baseline=receiver[i].linear.grayscale;
                float shadow=baseline>.01f?Mathf.Clamp01(cast[i].linear.grayscale/baseline):1;
                if(!wall && (y+.5f)/Size>.48f)shadow=1;
                var ray=camera.ViewportPointToRay(new Vector3((x+.5f)/Size,(y+.5f)/Size,0));
                if(plane.Raycast(ray,out float hitDistance))
                {var hit=ray.GetPoint(hitDistance)-contactCenter;float cu=Vector3.Dot(hit,planeU)/contactSize.x+.5f,cv=Vector3.Dot(hit,planeV)/contactSize.y+.5f;
                    if(cu>=0 && cu<=1 && cv>=0 && cv<=1)shadow*=contact.GetPixelBilinear(cu,cv).r;}
                output[i]=(plate[i].linear*Mathf.Lerp(1,shadow,.85f)*(1-alpha)+beauty[i].linear).gamma;output[i].a=1;
            }
            var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,false,false){name=item.ItemId+" · finish photo",hideFlags=HideFlags.DontSave};
            texture.SetPixels(output);texture.Apply(false,false);
            return Sprite.Create(texture,new Rect(0,0,Size,Size),Vector2.one*.5f,100);
        }
        finally
        {
            RenderTexture.active=previous;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;
            for(int i=0;i<sourceLights.Length;i++)if(sourceLights[i]!=null)sourceLights[i].cullingMask=masks[i];
            group.SetActive(false);Object.DestroyImmediate(group);
            foreach(var disposable in temporary){if(disposable is RenderTexture rt)rt.Release();Object.DestroyImmediate(disposable);}
        }
    }
    static Transform CopyVisual(Transform source,Transform parent)
    {
        var copy=new GameObject(source.name).transform;copy.SetParent(parent,false);copy.gameObject.layer=Layer;
        copy.localPosition=source.localPosition;copy.localRotation=source.localRotation;copy.localScale=source.localScale;
        var filter=source.GetComponent<MeshFilter>();var renderer=source.GetComponent<MeshRenderer>();
        if(filter!=null && renderer!=null && filter.sharedMesh!=null){copy.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            var r=copy.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;r.enabled=renderer.enabled;}
        foreach(Transform child in source)CopyVisual(child,copy);
        return copy;
    }
    static Bounds BoundsOf(MeshRenderer[] renderers){var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;}
    private static Texture2D ContactOcclusion(GameObject model,Bounds bounds,Plane plane,Vector3 u,Vector3 v,
        List<Object> disposable,out Vector3 center,out Vector2 size)
    {
        center=plane.ClosestPointOnPlane(bounds.center);
        Func<Vector3,float> extent=axis=>Vector3.Dot(new Vector3(Mathf.Abs(axis.x),Mathf.Abs(axis.y),Mathf.Abs(axis.z)),bounds.extents);
        size=new Vector2(extent(u)*2+.18f,extent(v)*2+.18f);
        var colliders=new List<MeshCollider>();
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            var renderer=filter.GetComponent<Renderer>();if(filter.sharedMesh==null || renderer==null || !renderer.enabled)continue;
            // Imported GPU-only meshes cannot be cooked as runtime colliders.
            // They still cast their actual GPU shadow on the receiver pass.
            if(Application.isPlaying && !filter.sharedMesh.isReadable)continue;
            var proxy=new GameObject("Preview contact geometry");proxy.transform.SetParent(filter.transform,false);
            var collider=proxy.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;colliders.Add(collider);
        }
        Physics.SyncTransforms();
        const int resolution=128;var pixels=new Color[resolution*resolution];
        var directions=new Vector3[9];directions[0]=plane.normal;
        for(int i=1;i<9;i++){float angle=(i-1)*Mathf.PI/4;directions[i]=(plane.normal+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*.65f).normalized;}
        bool previousBackfaces=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
        try
        {
            for(int y=0;y<resolution;y++)for(int x=0;x<resolution;x++)
            {
                var at=center+u*(((x+.5f)/resolution-.5f)*size.x)+v*(((y+.5f)/resolution-.5f)*size.y)-plane.normal*.004f;
                float occlusion=0;
                foreach(var direction in directions)
                {
                    float nearest=.16f;bool found=false;
                    foreach(var collider in colliders)if(collider.Raycast(new Ray(at,direction),out var hit,.16f))
                    {nearest=Mathf.Min(nearest,hit.distance);found=true;}
                    if(found)occlusion+=Mathf.Exp(-Mathf.Max(0,nearest-.004f)/.035f);
                }
                float shade=1-Mathf.Clamp(occlusion/directions.Length*.85f,0,.78f);
                pixels[x+y*resolution]=new Color(shade,shade,shade,1);
            }
        }
        finally {Physics.queriesHitBackfaces=previousBackfaces;}
        var texture=new Texture2D(resolution,resolution,TextureFormat.RGB24,false,true){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        disposable.Add(texture);texture.SetPixels(pixels);texture.Apply(false,false);return texture;
    }
    static Light LightFor(Transform parent,float intensity,Color color,bool shadows)
    {var l=new GameObject("Product light",typeof(Light)).GetComponent<Light>();l.transform.SetParent(parent,false);l.type=LightType.Directional;
        l.intensity=intensity;l.color=color;l.cullingMask=1<<Layer;l.shadows=shadows?LightShadows.Soft:LightShadows.None;
        l.shadowStrength=.95f;l.shadowBias=.005f;l.shadowNormalBias=.01f;return l;}
    static Material MaterialFor(Color color,bool unlit,List<Object> disposable)
    {var template=Resources.Load<Material>("BistroBuilder/UI/GalleryViva/InspectorFinishes/"+(unlit?"Mask":"Receiver"));
        var m=template!=null?new Material(template):new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor",color);disposable.Add(m);return m;}
}
