using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

public static partial class BistroBuilderCatalogThumbnailService
{
    public const string EditorialVersion="photographic-bistro-3.2";
    public const string EditorialFolder=GeneratedIconFolder+"/EditorialR3";
    public enum PhotoContext { Dining, Bar, KitchenWall, KitchenWallAngle }
    public static string BuildEditorialInputFingerprint(string prefabPath)
    {
        var context=BistroBuilderCatalogPhotographySettings.ContextForPrefab(prefabPath);
        return EditorialVersion+"|"+context+"|"+AssetDatabase.GetAssetDependencyHash(prefabPath)+"|"+
            AssetDatabase.GetAssetDependencyHash(PhotoBackgroundPath(context));
    }
    public static string PhotoBackgroundPath(PhotoContext context)
    {
        const string folder="Assets/Resources/BistroBuilder/UI/GalleryViva/";
        return folder+(context==PhotoContext.Bar?"RestaurantBarPhotoR1.png":
            context==PhotoContext.KitchenWall?"RestaurantKitchenPhotoR1.png":
            context==PhotoContext.KitchenWallAngle?"RestaurantKitchenPhotoR2.png":"RestaurantEditorialBackdropR1.png");
    }

    // Real photographic plate, real product, and a shadow catcher measured
    // from that product's geometry. Never synthesize or replace the furniture.
    public static ThumbnailResult GenerateEditorialAndAssign(RestaurantPlaceableItemDefinition item,
        bool replaceExistingArt=false,bool saveAssets=true,string explicitAssetPath=null,
        PhotoContext? contextOverride=null,bool forceRegenerate=false)
    {
        if(item==null || !item.HasValidPrefab || item.Category==RestaurantPlaceableItemCategory.Structural)
            return new ThumbnailResult(false,false,"","No furnishing prefab to photograph.");
        if(!replaceExistingArt && IsManualPhoto(item.CatalogIcon))
            return new ThumbnailResult(true,false,AssetDatabase.GetAssetPath(item.CatalogIcon),"Manual art preserved.");
        var context=contextOverride??BistroBuilderCatalogPhotographySettings.ContextFor(item);
        string path=explicitAssetPath??EditorialFolder+"/"+item.ItemId+".png";
        string backgroundPath=PhotoBackgroundPath(context);
        string fingerprint=EditorialVersion+"|"+context+"|"+
            AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(item.Prefab))+"|"+
            AssetDatabase.GetAssetDependencyHash(backgroundPath);
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!replaceExistingArt && !forceRegenerate && importer!=null && importer.userData==fingerprint)
        {
            var cached=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(cached!=null){BindEditorialPhoto(item,cached,false);if(saveAssets)AssetDatabase.SaveAssets();
                return new ThumbnailResult(true,false,path,"Reused current photographic preview.");}
        }
        byte[] previousPng=File.Exists(path)?File.ReadAllBytes(path):null;
        var previousIcon=item.CatalogIcon;var previousPreview=item.InspectorPreview;
        var scene=EditorSceneManager.NewPreviewScene();var disposable=new List<Object>();
        var previousActive=RenderTexture.active;
        var ambientMode=RenderSettings.ambientMode;var ambientLight=RenderSettings.ambientLight;
        try
        {
            var model=PrefabUtility.InstantiatePrefab(item.Prefab.gameObject,scene) as GameObject;
            if(model==null)throw new InvalidOperationException("Cannot instantiate published prefab.");
            foreach(var b in model.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null)b.enabled=false;
            ResetRootTransformForPreview(model.transform);
            if(!TryCalculateRendererBounds(model,out var bounds))throw new InvalidOperationException("Empty model.");
            model.transform.localScale*=1.25f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            TryCalculateRendererBounds(model,out bounds);
            model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            TryCalculateRendererBounds(model,out bounds);
            var renderers=model.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
            var states=renderers.Select(r=>r.shadowCastingMode).ToArray();
            var materials=renderers.Select(r=>r.sharedMaterials).ToArray();
            var cameraObject=new GameObject("Photographic preview camera",typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.GetComponent<Camera>();camera.scene=scene;camera.cameraType=CameraType.Game;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;
            camera.fieldOfView=30;camera.aspect=1;camera.nearClipPlane=.02f;camera.farClipPlane=50;
            camera.allowHDR=false;camera.allowMSAA=true;camera.useOcclusionCulling=false;
            var cameraData=cameraObject.AddComponent<UniversalAdditionalCameraData>();cameraData.renderPostProcessing=false;
            bool wall=context==PhotoContext.KitchenWall || context==PhotoContext.KitchenWallAngle;
            bool bar=(item.CatalogSubcategory??"").IndexOf("bar",StringComparison.OrdinalIgnoreCase)>=0;
            // Large counters need an eye-level view proportional to their real
            // 4m+ footprint, rather than the elevated small-chair camera.
            float physicalWidth=Mathf.Max(item.DimensionsCentimeters.x,item.DimensionsCentimeters.z)/100;
            float approximateDistance=physicalWidth*.65f/Mathf.Tan(15*Mathf.Deg2Rad);
            float barElevation=Mathf.Clamp((1.75f-item.DimensionsCentimeters.y/200)/Mathf.Max(.5f,approximateDistance)*1.31f,.06f,.4f);
            var from=(wall?(context==PhotoContext.KitchenWall?new Vector3(0,-.13f,1):new Vector3(-.65f,-.15f,1)):
                bar?new Vector3(-.85f,barElevation,-1):
                item.Category==RestaurantPlaceableItemCategory.Seating?new Vector3(.85f,.55f,1):new Vector3(-.85f,.55f,1)).normalized;
            camera.transform.rotation=Quaternion.LookRotation(-from,Vector3.up);
            float tangent=Mathf.Tan(15*Mathf.Deg2Rad),distance=.1f;
            var inverse=Quaternion.Inverse(camera.transform.rotation);
            for(int c=0;c<8;c++)
            {
                var delta=Vector3.Scale(bounds.extents,new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1));
                var p=inverse*delta;
                distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))*(bar?1.02f:1.22f)/tangent-p.z);
            }
            camera.transform.position=bounds.center+from*distance;
            if(bar)
            {
                // Optical framing moves a large counter into the foreground;
                // the same projection is used by its shadow and contact rays.
                var projection=camera.projectionMatrix;projection.m12+=.16f;camera.projectionMatrix=projection;
            }
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.58f,.60f,.64f);
            var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
            var key=PhotoLight(scene,"Large left window",1.35f,new Color(1,.96f,.88f),true);
            key.transform.rotation=Quaternion.LookRotation(wall?Vector3.right*.35f-Vector3.forward+Vector3.down*.45f:
                bar?camera.transform.right*.35f+forward*.9f+Vector3.down*.6f:
                camera.transform.right*.7f+forward*.25f+Vector3.down*.9f);
            var fill=PhotoLight(scene,"Soft room fill",.65f,new Color(.90f,.94f,1),false);
            fill.transform.rotation=Quaternion.LookRotation(-camera.transform.right*.3f+Vector3.down*.6f-forward*.4f);
            var floor=GameObject.CreatePrimitive(wall?PrimitiveType.Cube:PrimitiveType.Plane);
            floor.name="Geometry-based shadow catcher";SceneManager.MoveGameObjectToScene(floor,scene);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            var floorRenderer=floor.GetComponent<Renderer>();
            floorRenderer.sharedMaterial=PhotoMaterial(new Color(.35f,.35f,.35f),false,disposable);
            floorRenderer.shadowCastingMode=ShadowCastingMode.Off;
            floorRenderer.receiveShadows=true;
            if(wall)
            {
                // Hood back and photographic backsplash share the product's
                // mounting axis even when the camera views them obliquely.
                floor.transform.SetPositionAndRotation(bounds.center-Vector3.forward*(bounds.extents.z+.012f),Quaternion.identity);
                floor.transform.localScale=new Vector3(20,20,.01f);
            }
            else {floor.transform.position=new Vector3(0,-.001f,0);floor.transform.localScale=Vector3.one*4;}
            const int size=1024;
            var rt=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
            disposable.Add(rt);rt.Create();camera.targetTexture=rt;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,false);disposable.Add(texture);
            Func<Color[]> capture=()=>{camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,size,size),0,0);texture.Apply(false,false);return texture.GetPixels();};
            // Reference receiver, then the same receiver with this mesh casting.
            foreach(var r in renderers)r.enabled=false;
            var receiver=capture();
            foreach(var r in renderers){r.enabled=true;r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;}
            var cast=capture();
            // Beauty and coverage passes have no receiver or scenery. An explicit
            // mask preserves white appliances; no colour-key removal is involved.
            floor.SetActive(false);
            for(int i=0;i<renderers.Length;i++)renderers[i].shadowCastingMode=states[i];
            var beauty=capture();
            var white=PhotoMaterial(Color.white,true,disposable);
            foreach(var r in renderers)r.sharedMaterials=Enumerable.Repeat(white,r.sharedMaterials.Length).ToArray();
            var coverage=capture();
            for(int i=0;i<renderers.Length;i++)renderers[i].sharedMaterials=materials[i];
            var normal=wall?Vector3.forward:Vector3.up;
            var plane=new Plane(normal,floor.transform.position);
            var planeU=Vector3.right;
            var planeV=wall?Vector3.up:Vector3.forward;
            var contact=PhotoContactOcclusion(model,bounds,plane,planeU,planeV,disposable,out var contactCenter,out var contactSize);
            // Reuse canonical foreground metrics on the real mesh pass, never
            // mistake the photograph for product coverage or remove white paint.
            var isolated=new Color[size*size];
            for(int i=0;i<isolated.Length;i++)
            {
                float alpha=Mathf.Clamp01(coverage[i].linear.r);
                isolated[i]=alpha>.001f?(beauty[i].linear/alpha).gamma:Color.clear;
                isolated[i].a=alpha;
            }
            texture.SetPixels(isolated);texture.Apply(false,false);
            var quality=BistroBuilderCatalogThumbnailQualityService.AnalyzePngBytes(texture.EncodeToPNG(),item.ItemId);
            var background=new Texture2D(2,2,TextureFormat.RGB24,false,false);disposable.Add(background);
            if(!background.LoadImage(File.ReadAllBytes(backgroundPath)))throw new InvalidOperationException("Missing photographic plate.");
            float photoAspect=(float)background.width/background.height;
            float uvWidth=photoAspect>1?1/photoAspect:1;
            float uvHeight=photoAspect<1?photoAspect:1;
            var output=new Color[size*size];int shadows=0,foreground=0;float contrast=0;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int i=x+y*size;float u=(x+.5f)/size,v=(y+.5f)/size;
                var plate=background.GetPixelBilinear((1-uvWidth)*.5f+u*uvWidth,1-uvHeight+v*uvHeight).linear;
                float a=Mathf.Clamp01(coverage[i].linear.r);
                float baseline=receiver[i].linear.grayscale;
                float shadow=baseline>.01f?Mathf.Clamp01(cast[i].linear.grayscale/baseline):1;
                if(!wall && v>.48f)shadow=1;
                if(plane.Raycast(camera.ViewportPointToRay(new Vector3(u,v,0)),out float hitDistance))
                {
                    var hit=camera.ViewportPointToRay(new Vector3(u,v,0)).GetPoint(hitDistance)-contactCenter;
                    float cu=Vector3.Dot(hit,planeU)/contactSize.x+.5f,cv=Vector3.Dot(hit,planeV)/contactSize.y+.5f;
                    if(cu>=0 && cu<=1 && cv>=0 && cv<=1)shadow*=contact.GetPixelBilinear(cu,cv).r;
                }
                if(shadow<.97f && a<.05f)shadows++;
                if(a>.5f){foreground++;contrast+=Mathf.Abs(isolated[i].linear.grayscale-plate.grayscale);}
                var product=beauty[i].linear;
                var result=plate*Mathf.Lerp(1,shadow,.85f)*(1-a)+product;
                result.a=1;output[i]=result.gamma;output[i].a=1;
            }
            if(foreground<1000)throw new InvalidOperationException("Product coverage is empty.");
            texture.SetPixels(output);texture.Apply(false,false);
            EnsureUnityAssetFolderExists(Path.GetDirectoryName(path).Replace('\\','/'));
            File.WriteAllBytes(path,texture.EncodeToPNG());camera.targetTexture=null;
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            if(!ConfigureTextureAsCatalogSprite(path,size,true,out var error))throw new InvalidOperationException(error);
            importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.userData=fingerprint;importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            AssetDatabase.SetLabels(sprite,new[]{"SAVIC.Managed","SAVIC.Preview","Catalog.Editorial"});
            BindEditorialPhoto(item,sprite,replaceExistingArt);if(saveAssets)AssetDatabase.SaveAssets();
            return new ThumbnailResult(true,true,path,"Photographic plate="+context+"|ForegroundPixels="+foreground+"|ActualShadowPixels="+shadows+
                "|MeanLuminanceSeparation="+(contrast/foreground).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"|"+quality.BuildCompactSummary());
        }
        catch(Exception e)
        {
            if(previousPng!=null){File.WriteAllBytes(path,previousPng);AssetDatabase.ImportAsset(path);}
            else if(File.Exists(path))AssetDatabase.DeleteAsset(path);
            var restore=new SerializedObject(item);restore.FindProperty("catalogIcon").objectReferenceValue=previousIcon;
            restore.FindProperty("inspectorPreview").objectReferenceValue=previousPreview;restore.ApplyModifiedPropertiesWithoutUndo();
            return new ThumbnailResult(false,false,path,e.ToString());
        }
        finally
        {
            RenderTexture.active=previousActive;RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambientLight;
            EditorSceneManager.ClosePreviewScene(scene);
            foreach(var o in disposable)if(o!=null){if(o is RenderTexture target)target.Release();Object.DestroyImmediate(o);}
        }
    }
    private static bool IsManualPhoto(Sprite sprite)=>sprite!=null && !IsGeneratedIcon(sprite) && !AssetDatabase.GetLabels(sprite).Contains("SAVIC.Preview");
    private static void BindEditorialPhoto(RestaurantPlaceableItemDefinition item,Sprite sprite,bool replace)
    {
        var serialized=new SerializedObject(item);serialized.FindProperty("catalogIcon").objectReferenceValue=sprite;
        if(replace || !IsManualPhoto(item.InspectorPreview))serialized.FindProperty("inspectorPreview").objectReferenceValue=sprite;
        if(serialized.ApplyModifiedPropertiesWithoutUndo())EditorUtility.SetDirty(item);
    }
    private static Material PhotoMaterial(Color color,bool unlit,List<Object> disposable)
    {
        var material=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));
        disposable.Add(material);material.SetColor("_BaseColor",color);if(!unlit)material.SetFloat("_Smoothness",0);
        return material;
    }
    // Small hemisphere ray integral from the receiving surface to the actual
    // mesh. Height falloff gives strong foot/base contact and a soft edge;
    // neither a generic ellipse nor an opaque rectangle is added to the photo.
    private static Texture2D PhotoContactOcclusion(GameObject model,Bounds bounds,Plane plane,Vector3 u,Vector3 v,
        List<Object> disposable,out Vector3 center,out Vector2 size)
    {
        center=plane.ClosestPointOnPlane(bounds.center);
        Func<Vector3,float> extent=axis=>Vector3.Dot(new Vector3(Mathf.Abs(axis.x),Mathf.Abs(axis.y),Mathf.Abs(axis.z)),bounds.extents);
        size=new Vector2(extent(u)*2+.18f,extent(v)*2+.18f);
        var colliders=new List<MeshCollider>();
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
        {
            var renderer=filter.GetComponent<Renderer>();if(filter.sharedMesh==null || renderer==null || !renderer.enabled)continue;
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
    private static Light PhotoLight(Scene scene,string name,float intensity,Color color,bool cast)
    {
        var obj=new GameObject(name,typeof(Light));SceneManager.MoveGameObjectToScene(obj,scene);
        var light=obj.GetComponent<Light>();light.type=LightType.Directional;light.intensity=intensity;light.color=color;
        light.shadows=cast?LightShadows.Soft:LightShadows.None;light.shadowStrength=.95f;light.shadowBias=.005f;light.shadowNormalBias=.01f;
        return light;
    }
    public static void PrepareEditorialReview()=>PreparePhotographic(false);
    public static void PrepareEditorialProof()=>PreparePhotographic(true);
    public static void PreparePhotographicReviewWithOptions(){PreparePhotographic(false);PreparePhotographicOptions();}
    private static void PreparePhotographic(bool proof)
    {
        Directory.CreateDirectory("Logs/PhotographicCatalog20261015");
        var report=new System.Text.StringBuilder("ORIGINAL PHOTOGRAPHIC RESTAURANT + REAL MESH/SHADOW\n");
        var items=LoadAllDefinitions().Where(x=>x.HasValidPrefab && x.Category!=RestaurantPlaceableItemCategory.Structural);
        if(proof)items=items.GroupBy(x=>x.Category).SelectMany(g=>g.Key==RestaurantPlaceableItemCategory.KitchenEquipment?g:g.Take(1));
        foreach(var item in items)
        {
            var result=GenerateEditorialAndAssign(item,true,false);report.AppendLine(item.ItemId+"|"+result.AssetPath+"|"+result.Message);
            File.WriteAllText("Logs/PhotographicCatalog20261015/generation.txt",report.ToString());
            if(!result.Succeeded)throw new InvalidOperationException(result.Message);
        }
        AssetDatabase.SaveAssets();report.AppendLine("PASS");File.WriteAllText("Logs/PhotographicCatalog20261015/generation.txt",report.ToString());
    }
    public static void PreparePhotographicOptions()
    {
        Directory.CreateDirectory("Logs/PhotographicCatalog20261015");
        var report=new System.Text.StringBuilder("CONTEXT OPTIONS — PREVIEW ONLY\n");
        foreach(var item in LoadAllDefinitions().Where(x=>x.HasValidPrefab &&
            ((x.Category==RestaurantPlaceableItemCategory.KitchenEquipment &&
              x.DimensionsCentimeters.y < .5f*Mathf.Max(x.DimensionsCentimeters.x,x.DimensionsCentimeters.z)) ||
             (x.CatalogSubcategory??"").IndexOf("bar",StringComparison.OrdinalIgnoreCase)>=0)))
        {
          var contexts=item.Category==RestaurantPlaceableItemCategory.KitchenEquipment
            ?new[]{PhotoContext.KitchenWall,PhotoContext.KitchenWallAngle}:new[]{PhotoContext.Dining,PhotoContext.Bar};
          foreach(var context in contexts)
          {
            var clone=Object.Instantiate(item);
            try
            {
                string path=EditorialFolder+"/Options/"+item.ItemId+"_"+context+".png";
                var result=GenerateEditorialAndAssign(clone,true,false,path,context);
                if(!result.Succeeded)throw new InvalidOperationException(result.Message);
                report.AppendLine(item.ItemId+"|"+context+"|"+path+"|"+result.Message);
            }
            finally{Object.DestroyImmediate(clone);}
          }
        }
        File.WriteAllText("Logs/PhotographicCatalog20261015/options.txt",report+"PASS\n");
    }
}
