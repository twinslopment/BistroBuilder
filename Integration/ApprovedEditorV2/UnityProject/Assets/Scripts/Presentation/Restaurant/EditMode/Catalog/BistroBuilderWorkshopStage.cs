using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Small isolated architectural vignette. Captures actual finish materials,
/// without instantiating gameplay, changing the restaurant or keeping a live camera.</summary>
public static class BistroBuilderWorkshopStage
{
    static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
    static readonly Queue<string> order=new Queue<string>();
    static readonly HashSet<Sprite> generated=new HashSet<Sprite>();
    public static string PublishedKey(string tool,string role,BistroBuilderSurfaceLibrary.Finish finish)=>string.IsNullOrEmpty(role)?"tool_"+tool:"finish_"+finish.id;
    public static Sprite Bake(string tool,string role,BistroBuilderSurfaceLibrary.Finish finish,float height=2.5f,float length=4f)=>Render(tool,role,finish,height,length,2);
    public static Sprite Get(string tool,string role,BistroBuilderSurfaceLibrary.Finish finish,float height=2.5f,float length=4f)
    {
        string key=tool+"|"+role+"|"+(finish!=null?finish.id:"")+"|"+height.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"|"+length.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
        if(cache.TryGetValue(key,out var found)&&found!=null)return found;
        bool standard=!string.IsNullOrEmpty(role)||(Mathf.Approximately(height,tool=="divider"?1.2f:2.5f)&&Mathf.Approximately(length,tool=="wall-module"?1:4));
        var result=standard?Resources.Load<Sprite>("BistroBuilder/Construction/WorkshopD/Photography/"+PublishedKey(tool,role,finish)):null;
        if(result==null){result=Render(tool,role,finish,height,length);result.texture.Apply(false,true);generated.Add(result);}
        cache[key]=result;order.Enqueue(key);
        while(order.Count>32){string old=order.Dequeue();var sprite=cache[old];cache.Remove(old);if(sprite!=null&&generated.Remove(sprite)){Object.Destroy(sprite.texture);Object.Destroy(sprite);}}
        return result;
    }
    static Sprite Render(string tool,string role,BistroBuilderSurfaceLibrary.Finish finish,float height,float length,int supersample=1)
    {
        var kit=BistroBuilderConstructionAssetKit.Load();
        var root=new GameObject("__WorkshopPhotography");root.transform.position=new Vector3(0,-128,0);
        var meshes=new List<Mesh>();var temporaryMaterials=new List<Material>();
        var previousLights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);var lightStates=new bool[previousLights.Length];
        var previousAmbient=RenderSettings.ambientMode;var ambientColor=RenderSettings.ambientLight;var active=RenderTexture.active;
        RenderTexture target=null,resolved=null;
        try
        {
            for(int i=0;i<previousLights.Length;i++){lightStates[i]=previousLights[i].enabled;previousLights[i].enabled=false;}
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.46f,.44f,.37f);
            var library=BistroBuilderSurfaceLibrary.Load();
            Material fallback=library!=null&&library.Find("finish.wall.default")!=null?library.Find("finish.wall.default").material:kit!=null?kit.wallMaterial:null;
            if(fallback==null){fallback=new Material(Shader.Find("Universal Render Pipeline/Lit"));fallback.color=new Color(.8f,.75f,.63f);temporaryMaterials.Add(fallback);}
            var wallMat=finish!=null && (role=="wall"||role=="exterior")?finish.material:fallback;
            var floorMat=finish!=null && role=="floor"?finish.material:library!=null&&library.Find("finish.floor.default")!=null?library.Find("finish.floor.default").material:kit!=null&&kit.floorMaterial!=null?kit.floorMaterial:fallback;
            var trimMat=kit!=null&&kit.trimMaterial!=null?kit.trimMaterial:fallback;
            float h=tool=="divider"?1.2f:height;float w=Mathf.Max(1,length);
            // Every camera ray meets the continuous studio floor; no finite platform edge against a black clear colour.
            Box("Floor",new Vector3(w*.5f,-.06f,1.6f),new Vector3(240,.12f,240),floorMat);
            bool layeredWall=role=="wall" && finish!=null && finish.continuousWallTexture;
            if(!layeredWall && (tool=="room" || role!=""))Box("SideWall",new Vector3(-.06f,h*.5f,1.1f),new Vector3(.12f,h,2.2f),wallMat);
            var wall=new BistroBuilderWallRecord{wallId=new BistroBuilderEditId("stage"),axisStart=Vector2.zero,axisEnd=Vector2.right*w,height=h,thickness=.12f};
            var openings=new List<BistroBuilderOpeningRecord>();
            bool aperture=tool!="divider" && tool!="wall-module";
            bool door=tool=="door";
            if(aperture && w>1.4f && h>1.8f)
                openings.Add(new BistroBuilderOpeningRecord{openingId=new BistroBuilderEditId("stage-opening"),hostWallId=wall.wallId,axisPosition01=.63f,width=door?.9f:Mathf.Min(1.2f,w*.36f),height=door?Mathf.Min(2.1f,h-.2f):Mathf.Min(1.25f,h-.7f),bottomElevation=door?0:.7f,openingType=door?"door":"window"});
            var go=new GameObject("Wall");go.transform.SetParent(root.transform,false);
            Mesh wallMesh;
            if(layeredWall)
            {
                var document=new BistroBuilderEditDocument();
                document.walls.Add(wall);document.openings.AddRange(openings);
                document.walls.Add(new BistroBuilderWallRecord{wallId=new BistroBuilderEditId("side"),axisStart=new Vector2(0,2.2f),axisEnd=Vector2.zero,height=h,thickness=.12f});
                var patch=new BistroBuilderSurfaceFinishPatchRecord{surfacePatchId=new BistroBuilderEditId("stage_finish_premises"),surfaceRole="wall",finishDefinitionId=finish.id};
                patch.fallbackBoundary.AddRange(new[]{Vector2.zero,new Vector2(w,0),new Vector2(w,2.2f),new Vector2(0,2.2f)});
                wallMesh=BistroBuilderSurfaceFinishVisuals.Mesh(document,patch);wallMesh.RecalculateTangents();
            }
            else wallMesh=BistroBuilderWallGeometryBuilder.Build(wall,openings);
            meshes.Add(wallMesh);go.AddComponent<MeshFilter>().sharedMesh=wallMesh;go.AddComponent<MeshRenderer>().sharedMaterial=wallMat;
            foreach(var opening in openings)
            {
                float x=w*opening.axisPosition01,b=opening.bottomElevation,t=b+opening.height;
                Box("FrameLeft",new Vector3(x-opening.width*.5f,b+opening.height*.5f,.02f),new Vector3(.07f,opening.height+.1f,.19f),trimMat);
                Box("FrameRight",new Vector3(x+opening.width*.5f,b+opening.height*.5f,.02f),new Vector3(.07f,opening.height+.1f,.19f),trimMat);
                Box("Lintel",new Vector3(x,t,.02f),new Vector3(opening.width+.12f,.07f,.19f),trimMat);
                if(!door)
                {
                    Box("Sill",new Vector3(x,b,.05f),new Vector3(opening.width+.22f,.08f,.28f),trimMat);
                    Box("Mullion",new Vector3(x,b+opening.height*.5f,.05f),new Vector3(.035f,opening.height,.08f),trimMat);
                    Box("Transom",new Vector3(x,b+opening.height*.5f,.05f),new Vector3(opening.width,.035f,.08f),trimMat);
                }
            }
            if(role=="skirting")
            {
                var m=finish!=null?finish.material:trimMat;
                float trimHeight = finish?.SkirtingHeight ?? BistroBuilderSurfaceFinishPatchRecord.DefaultSkirtingHeight;
                float trimDepth = finish != null && finish.skirtingHeightMeters > 0 ? .012f : .045f;
                Box("SkirtingBack",new Vector3(w*.5f,trimHeight*.5f,.08f),new Vector3(w,trimHeight,trimDepth),m);
                Box("SkirtingSide",new Vector3(.025f,trimHeight*.5f,1.1f),new Vector3(trimDepth,trimHeight,2.2f),m);
            }
            if(role=="ceiling")Box("Ceiling",new Vector3(w*.5f,h+.02f,.8f),new Vector3(w,.05f,1.6f),finish!=null?finish.material:fallback);
            if(role=="")
            {
                var gold=new Material(Shader.Find("Universal Render Pipeline/Unlit"));gold.SetColor("_BaseColor",new Color(1f,.73f,.17f));temporaryMaterials.Add(gold);
                var line=new GameObject("SelectedWallOutline");line.transform.SetParent(root.transform,false);var lr=line.AddComponent<LineRenderer>();lr.useWorldSpace=false;lr.sharedMaterial=gold;lr.widthMultiplier=.018f;lr.positionCount=5;
                lr.SetPositions(new[]{new Vector3(0,.025f,.075f),new Vector3(w,.025f,.075f),new Vector3(w,h,.075f),new Vector3(0,h,.075f),new Vector3(0,.025f,.075f)});
                foreach(var p in new[]{new Vector3(0,.025f,.08f),new Vector3(w,.025f,.08f),new Vector3(w,h,.08f),new Vector3(0,h,.08f)})
                {var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);ball.transform.SetParent(root.transform,false);ball.transform.localPosition=p;ball.transform.localScale=Vector3.one*.05f;ball.GetComponent<Renderer>().sharedMaterial=gold;Object.DestroyImmediate(ball.GetComponent<Collider>());}
            }
            var light=new GameObject("Softbox");light.transform.SetParent(root.transform,false);light.transform.rotation=Quaternion.Euler(48,145,0);var source=light.AddComponent<Light>();source.type=LightType.Directional;source.intensity=1.25f;source.color=new Color(1f,.95f,.9f);source.shadows=LightShadows.Soft;source.cullingMask=1<<31;
            var cameraGo=new GameObject("Camera");cameraGo.transform.SetParent(root.transform,false);var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.84f,.81f,.74f);camera.cullingMask=1<<31;camera.orthographic=true;camera.orthographicSize=Mathf.Max(1.8f,h*.66f,w*.34f);camera.nearClipPlane=.1f;camera.farClipPlane=240;
            Vector3 focus=new Vector3(w*.5f,h*.42f,.75f);cameraGo.transform.localPosition=focus+new Vector3(w*.55f,h*.55f,6.5f);
            if(role=="ceiling")cameraGo.transform.localPosition=new Vector3(w*.9f,Mathf.Min(1.5f,h*.5f),4.8f);
            cameraGo.transform.LookAt(root.transform.position+focus);var data=cameraGo.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=false;data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;data.renderShadows=true;
            foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
            var descriptor=new RenderTextureDescriptor(2048*supersample,1024*supersample,RenderTextureFormat.ARGB32,24){msaaSamples=4};
            target=RenderTexture.GetTemporary(descriptor);target.filterMode=FilterMode.Bilinear;camera.allowMSAA=true;camera.targetTexture=target;camera.Render();
            resolved=RenderTexture.GetTemporary(2048,1024,0,RenderTextureFormat.ARGB32);Graphics.Blit(target,resolved);RenderTexture.active=resolved;
            var texture=new Texture2D(2048,1024,TextureFormat.RGB24,true){name="WorkshopStage",filterMode=FilterMode.Trilinear,anisoLevel=2};texture.ReadPixels(new Rect(0,0,2048,1024),0,0);texture.Apply(true,false);
            return Sprite.Create(texture,new Rect(0,0,2048,1024),Vector2.one*.5f,100);
        }
        finally
        {
            RenderTexture.active=active;if(resolved!=null)RenderTexture.ReleaseTemporary(resolved);if(target!=null)RenderTexture.ReleaseTemporary(target);
            root.SetActive(false);Object.DestroyImmediate(root);foreach(var m in meshes)Object.DestroyImmediate(m);foreach(var m in temporaryMaterials)Object.DestroyImmediate(m);
            for(int i=0;i<previousLights.Length;i++)if(previousLights[i]!=null)previousLights[i].enabled=lightStates[i];RenderSettings.ambientMode=previousAmbient;RenderSettings.ambientLight=ambientColor;
        }
        void Box(string name,Vector3 position,Vector3 size,Material material)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(root.transform,false);box.transform.localPosition=position;box.transform.localScale=size;var renderer=box.GetComponent<Renderer>();renderer.sharedMaterial=material;
            if(name=="Floor"){var block=new MaterialPropertyBlock();block.SetVector("_BaseMap_ST",new Vector4(size.x*material.mainTextureScale.x,size.z*material.mainTextureScale.y,material.mainTextureOffset.x,material.mainTextureOffset.y));renderer.SetPropertyBlock(block);}
            Object.DestroyImmediate(box.GetComponent<Collider>());
        }
    }
}
