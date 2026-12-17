using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BistroBuilder.CameraSystem;
using BistroBuilder.ConstructionAuthoring;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

/// <summary>Opt-in real construction, deterministic native frame capture, then separately timed playback.</summary>
public sealed class BistroBuilderConstructionEffectsCinematicQA : MonoBehaviour
{
    string folder;bool finished;Mouse mouse;readonly List<string> checks=new List<string>(),errors=new List<string>();
    BistroBuilderConstructionEffects effects;BistroBuilderConstructionAuthoringRuntimeTool tool;
    BistroBuilderEditorV2GlobalHistory history;BistroBuilderEditRuntimeCoordinator runtime;
    BistroBuilderFinanceService finance;long balance;int ledger,wallCount;Light sun;Quaternion sunRotation;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    struct Sample
    {
        public string profile;public int frame,visuals,glows;public float ms,effectCpu;public double cpu,gpu;
        public long draws,gc,effectGc,memory,mono;
        public string Csv(string label)=>string.Join(",",label,profile,frame,ms.ToString("F4",Inv),cpu>0?cpu.ToString("F4",Inv):"NA",gpu>0?gpu.ToString("F4",Inv):"NA",effectCpu.ToString("F4",Inv),draws<0?"NA":draws.ToString(),gc<0?"NA":gc.ToString(),effectGc,memory,mono,visuals,glows);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {
        if(!Environment.GetCommandLineArgs().Contains("-bb-effects-cinematic-qa"))return;
        Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        new GameObject("__ConstructionCinematicQA").AddComponent<BistroBuilderConstructionEffectsCinematicQA>();
    }
    void OnEnable()=>Application.logMessageReceived+=Log;
    void OnDisable()=>Application.logMessageReceived-=Log;
    void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
    void Check(bool condition,string message){if(!condition)throw new InvalidOperationException(message);checks.Add(message);File.AppendAllText(folder+"/progress.txt",message+"\n");}
    IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
    IEnumerator Start()
    {
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..",Environment.GetCommandLineArgs().Contains("-bb-effects-perf-only")?"CinematicPerformance":"CinematicReview"));
        string code=Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("-bb-effects-case="))?.Substring("-bb-effects-case=".Length)??"ALL";
        folder=Path.Combine(root,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"_"+code);Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(root,"LATEST_"+code+".txt"),folder);File.WriteAllText(folder+"/progress.txt","");File.WriteAllText(folder+"/result.txt","RUNNING");
        var stack=new Stack<IEnumerator>();stack.Push(Run());Exception failure=null;
        while(stack.Count>0)
        {
            bool more=false;object current=null;try{more=stack.Peek().MoveNext();if(more)current=stack.Peek().Current;}catch(Exception e){failure=e;}
            if(failure!=null)break;if(!more){stack.Pop();continue;}if(current is IEnumerator nested){stack.Push(nested);continue;}yield return current;
        }
        if(errors.Count>0&&failure==null)failure=new Exception(string.Join("\n",errors));
        effects?.StopAll();if(mouse!=null)InputSystem.RemoveDevice(mouse);if(sun!=null)sun.transform.rotation=sunRotation;
        finished=true;File.WriteAllText(folder+"/result.txt",(failure==null?"PASS":"FAIL")+"\nCHECKS="+checks.Count+"\n"+string.Join("\n",checks)+(failure==null?"":"\n"+failure));Application.Quit(failure==null?0:1);
    }
    void OnApplicationQuit(){if(!finished&&folder!=null)File.WriteAllText(folder+"/result.txt","INTERRUPTED\n"+string.Join("\n",checks));}
    IEnumerator Run()
    {
        yield return Frames(195);QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var editing=FindFirstObjectByType<RestaurantEditModeService>();Check(editing.IsEditModeActive||editing.TryEnterEditMode(out _,out _),"Canonical edit mode enabled");
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var panel=catalog.GetComponent<RestaurantArchitectureCatalogPanel>();
        tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        history=FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();runtime=FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Frames(8);panel.SelectById("wall-interior");yield return Frames(8);
        effects = tool.ConstructionEffects;
        Check(effects.Ready&&effects.Configuration!=null,"Reusable engine and editable configuration initialized");
        balance=finance.CurrentBalanceCents;ledger=finance.TransactionCount;wallCount=runtime.Session.Draft.walls.Count;
        // A shared, explicitly recorded review light makes all twelve sequences comparable to the lit references.
        // This is runtime-only; it is restored and never saved into the scene or used for performance claims about default lighting.
        sun=RenderSettings.sun;if(sun==null)sun=FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
        if(sun!=null){sunRotation=sun.transform.rotation;sun.transform.rotation=Quaternion.Euler(45,158,0);}
        var furniture=FindFirstObjectByType<RestaurantPlaceableRegistry>().RegisteredPlaceables.Where(p=>p!=null).SelectMany(p=>p.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
        Vector2 start=default;bool found=false;
        for(int z=-6;z<=4&&!found;z++)for(int x=-6;x<=4&&!found;x++)
        {
            // Folded room panels need a clear apron outside the final footprint, too.
            var box=new Bounds(new Vector3(x+2.1f,1.25f,z+1.7f),new Vector3(7.6f,3,6.8f));if(furniture.Any(r=>r.bounds.Intersects(box)))continue;
            if(!tool.TryPreviewRoomAtPlanPoints(new Vector2(x,z),new Vector2(x+4.2f,z+3.4f),"zone.dining",out _))continue;
            start=new Vector2(x,z);tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);found=true;
        }
        if(!found)
        {
            for(int z=-7;z<=5&&!found;z++)for(int x=-7;x<=5&&!found;x++)
            {
                var box=new Bounds(new Vector3(x+2.1f,1.25f,z+1.7f),new Vector3(4.5f,2.5f,3.7f));if(furniture.Any(r=>r.bounds.Intersects(box)))continue;
                if(!tool.TryPreviewRoomAtPlanPoints(new Vector2(x,z),new Vector2(x+4.2f,z+3.4f),"zone.dining",out _))continue;
                start=new Vector2(x,z);tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);found=true;
            }
        }
        Check(found,"Clear canonical comparison footprint found");
        File.WriteAllText(folder+"/conditions.txt","RESOLUTION="+Screen.width+"x"+Screen.height+"\nGPU="+SystemInfo.graphicsDeviceName+"\nCPU="+SystemInfo.processorType+"\nMEMORY_MB="+SystemInfo.systemMemorySize+"\nREVISION="+BistroBuilderConstructionEffects.VisualRevision+"\nSTART="+start+"\nREVIEW_SUN_EULER=45,158,0\nCAPTURE=deterministic native Unity frames; encode at 30 FPS, slow at 15 FPS; NOT a performance measurement\nTECHNICAL_PASS_DOES_NOT_MEAN_ARTISTIC_APPROVAL");
        mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();var controller=tool.InteractionCamera.GetComponent<BistroBuilderProfessionalCameraController>();var original=controller.CurrentState;
        bool cameraInput=controller.InputEnabled;controller.SetInputEnabled(false);
        yield return Invariants();
        bool onlyPerformance=Environment.GetCommandLineArgs().Contains("-bb-effects-perf-only");
        for(int style=0;style<6;style++)foreach(bool room in new[]{false,true})
        {
            string only=Environment.GetCommandLineArgs().FirstOrDefault(a=>a.StartsWith("-bb-effects-case="));if(only!=null&&only!="-bb-effects-case="+BistroBuilderConstructionEffects.Styles[style].Code)continue;
            effects.Select(style);effects.SetQuality(BistroBuilderConstructionEffectsQuality.Ultra);
            Vector3 centre=new Vector3(start.x+(room?2.1f:2.3f),.95f,start.y+(room?1.7f:0));var rotation=Quaternion.Euler(0,158,0);
            controller.SetTargetState(new BistroBuilderCameraNavigationState(centre-rotation*Vector3.right*1.15f,158,40,room?12:10.8f),true);yield return Frames(5);
            panel.SelectById(room?"room":"wall-interior");yield return Frames(3);
            string label=BistroBuilderConstructionEffects.Styles[style].Code+"_"+(room?"habitacion":"muro");string frameFolder=folder+"/frames/"+label;if(!onlyPerformance)Directory.CreateDirectory(frameFolder);
            int index=0,undo=history.UndoCount;
            Vector2 from=room?start:start+new Vector2(4.6f,0),to=room?start+new Vector2(4.2f,3.4f):start;
            Vector2 a=tool.InteractionCamera.WorldToScreenPoint(new Vector3(from.x,0,from.y)),b=tool.InteractionCamera.WorldToScreenPoint(new Vector3(to.x,0,to.y));
            Queue(a,false);yield return Frames(2);Queue(a,true);yield return Frames(2);
            for(int j=1;j<=18;j++){Queue(Vector2.Lerp(a,b,j/18f),true);yield return null;}
            Check(tool.HasActiveGesture&&effects.ActiveVisualCount>0,"Live canonical preview: "+label);
            for(int j=0;j<(style==4?3:12);j++){Queue(b,true);if(!onlyPerformance)yield return CaptureFrame(frameFolder,index++);else yield return null;}
            if(!onlyPerformance)yield return Still(label+"_1_trazar",false);
            Queue(b,false);yield return Frames(2);
            Check(history.UndoCount==undo+1&&effects.IsPlaying&&!effects.IsDemo&&effects.HiddenRendererCount>0,"Real construction commits before presentation: "+label);
            Check(runtime.Session.Draft.walls.Count==wallCount+(room?4:1),"Canonical geometry has exact wall count: "+label);
            var canonicalPoses=effects.DemoPoses.ToArray();
            File.WriteAllText(folder+"/geometry_"+label+".json",JsonUtility.ToJson(runtime.Session.Draft,true));
            if(!onlyPerformance)
            {
                float normalSeconds=effects.NormalDuration;
                File.WriteAllText(folder+"/"+label+"_timing.txt","NORMAL_DURATION_SECONDS="+normalSeconds.ToString("F4",Inv)+"\nCONFIRM_SECONDS="+effects.Configuration.laminarConfirmSeconds.ToString("F3",Inv)+"\nSEAL_SECONDS="+effects.Configuration.laminarSealSeconds.ToString("F3",Inv)+"\nCAPTURE_PREVIEW_FRAMES="+(style==4?3:12)+"\nCAPTURE_FINAL_FRAMES="+(style==4?6:15));
                int frames=Mathf.CeilToInt(effects.Duration*30);int inspect=style==4?Mathf.RoundToInt(frames*(room?.55f:.48f)):frames/2;
                for(int j=0;j<frames;j++)
                {
                    effects.InspectPhase(j/(float)(frames-1),false);yield return CaptureFrame(frameFolder,index++);
                    if(j==inspect)yield return Still(label+"_2_transformar",true);
                }
                effects.EndConfirmation();yield return Frames(3);
                Check(!effects.IsPlaying&&effects.HiddenRendererCount==0&&effects.ActiveVisualCount==0,"Canonical final renderer restored, all helpers removed: "+label);
                yield return Still(label+"_3_final_real",false);
                for(int j=0;j<(style==4?6:15);j++)yield return CaptureFrame(frameFolder,index++);
                File.WriteAllText(frameFolder+"/sequence.txt","FPS=30\nFRAMES="+index+"\nDURATION="+(index/30f).ToString("F3",Inv)+"\nSOURCE=Native Unity framebuffers from real canonical construction. Final frames use the canonical renderer, not the effect mesh.");
            }
            else effects.EndConfirmation();
            // Native projections may put the MeshRenderer on a child below their DraftWall3D host.
            var targets=tool.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&HasDraftHost(r.transform,tool.transform)).ToArray();
            Check(targets.Length>0,"Canonical projection renderers available for matching baseline: "+label);
            // The committed draft remains fixed while the same canonical poses are used for controlled visual-cost comparisons.
            yield return Measure(label,targets,canonicalPoses);
            Check(finance.CurrentBalanceCents==balance&&finance.TransactionCount==ledger,"Presentation creates no extra Finance transaction: "+label);
            Check(history.TryUndo(out _),"Undo exact canonical construction: "+label);yield return Frames(5);
            Check(runtime.Session.Draft.walls.Count==wallCount,"Undo leaves the original document unchanged: "+label);
        }
        controller.SetTargetState(original,true);controller.SetInputEnabled(cameraInput);Check(errors.Count==0,"No shader errors, exceptions or assertions");
    }
    IEnumerator Measure(string label,Renderer[] targets,WallPose[] canonicalPoses)
    {
        // Isolated timing has no screenshots, encoding, file I/O or allocations from string formatting inside the sampled render.
        var samples=new Sample[360];int sample=0;var timings=new FrameTiming[1];
        using(var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1))
        using(var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1))
        {
            foreach(string profile in new[]{"Baseline","Optimized","Ultra"})
            {
                effects.StopAll();if(profile!="Baseline")
                {
                    effects.SetQuality(profile=="Ultra"?BistroBuilderConstructionEffectsQuality.Ultra:BistroBuilderConstructionEffectsQuality.Optimized);
                    // Use the exact confirmed poses, including actual snapping, not the fixed-size selector demo.
                    effects.Confirm(canonicalPoses,tool.WallHeight,tool.WallThickness,targets);effects.InspectPhase(.45f,false);
                }
                yield return Frames(15);FrameTimingManager.CaptureFrameTimings();
                for(int i=0;i<120;i++)
                {
                    if(profile!="Baseline")effects.InspectPhase((i%60)/59f,false);
                    FrameTimingManager.CaptureFrameTimings();yield return null;
                    uint count=FrameTimingManager.GetLatestTimings(1,timings);var t=timings[0];
                    samples[sample++]=new Sample{profile=profile,frame=i,ms=Time.unscaledDeltaTime*1000,cpu=count>0?t.cpuFrameTime:0,gpu=count>0?t.gpuFrameTime:0,effectCpu=profile=="Baseline"?0:effects.LastRenderCpuMs,draws=draws.Valid?draws.LastValue:-1,gc=gc.Valid?gc.LastValue:-1,effectGc=profile=="Baseline"?0:effects.LastRenderAllocatedBytes,memory=Profiler.GetTotalAllocatedMemoryLong(),mono=Profiler.GetMonoUsedSizeLong(),visuals=effects.ActiveVisualCount,glows=effects.GlowQuadCount};
                }
                effects.StopAll();for(int i=0;i<targets.Length;i++)if(targets[i]!=null)targets[i].enabled=true;
            }
        }
        File.WriteAllLines(folder+"/timing_"+label+".csv",new[]{"case,profile,frame,frame_ms,cpu_frame_ms,gpu_ms,effect_cpu_ms,draw_calls,gc_frame_bytes,effect_gc_bytes,total_used_bytes,mono_used_bytes,visuals,glow_quads"}.Concat(samples.Select(s=>s.Csv(label))));
        Check(effects.ActiveVisualCount==0&&effects.HiddenRendererCount==0,"Profiles and measurement clean up: "+label);
    }
    IEnumerator Invariants()
    {
        var obstacles=new List<Bounds>();
        Check(BistroBuilderConstructionEffects.LimitHinge(Vector3.zero,Vector3.right,4.6f,2.5f,.12f,obstacles)==86,"E permits the full physical hinge in clear space");
        foreach(float angle in new[]{0,37,90})
        {
            Vector3 axis=Quaternion.Euler(0,angle,0)*Vector3.right,outward=Vector3.Cross(Vector3.up,axis);var box=new Bounds(axis*2.3f+outward*1.4f+Vector3.up*1.25f,new Vector3(.4f,2.5f,.4f));obstacles.Clear();obstacles.Add(box);
            float limit=BistroBuilderConstructionEffects.LimitHinge(Vector3.zero,axis,4.6f,2.5f,.12f,obstacles),near=Vector3.Dot(box.center,outward)-Vector3.Dot(box.extents,new Vector3(Mathf.Abs(outward.x),0,Mathf.Abs(outward.z)));
            Check(limit>0&&limit<86&&Mathf.Sin(limit*Mathf.Deg2Rad)*2.5f+.06f+.034f<=near,"E hinge stays before nearby geometry for axis "+angle);
        }
        obstacles.Clear();obstacles.Add(new Bounds(new Vector3(2.3f,1.25f,.05f),new Vector3(2,2.5f,.4f)));
        Check(BistroBuilderConstructionEffects.LimitHinge(Vector3.zero,Vector3.right,4.6f,2.5f,.12f,obstacles)==0,"E does not force a panel through a touching obstacle");
        // Short K2 timeline uses actual size, keeps a 120 ms seal, and leaves other effects unchanged.
        var config=effects.Configuration;
        Check(Mathf.Abs(config.Duration("K",true,15.2f)-.75f)<.0001f,"K2 standard room: 750 ms");
        Check(Mathf.Abs(config.Duration("K",true,4)-.65f)<.0001f&&Mathf.Abs(config.Duration("K",true,100)-.9f)<.0001f,"K2 room duration is clamped from 650 to 900 ms");
        Check(Mathf.Abs(config.laminarConfirmSeconds-.05f)<.0001f&&Mathf.Abs(config.laminarSealSeconds-.12f)<.0001f,"K2 50 ms response and fixed 120 ms seal");
        Check(Mathf.Abs(config.Motion("K",.25f)-.25f)<.0001f,"K2 configurable motion defaults to continuous near-constant travel");
        foreach(float duration in new[]{.34f,.40f,.65f,.75f,.90f})
        {
            Check(BistroBuilderConstructionEffects.LaminarAdvance(.05f,duration,.05f,.12f,.18f)==0&&
                Mathf.Abs(BistroBuilderConstructionEffects.LaminarAdvance(duration-.12f,duration,.05f,.12f,.18f)-1)<.0001f,
                "K2 assembly fits exactly between response and seal: "+duration);
            float previous=-1;
            for(int sample=0;sample<=200;sample++)
            {
                float current=BistroBuilderConstructionEffects.LaminarAdvance(duration*sample/200,duration,.05f,.12f,.18f);
                if(!float.IsFinite(current)||current<previous-.00001f||current<0||current>1)throw new Exception("Short K2 timing is not monotone and bounded");
                previous=current;
            }
        }
        Check(true,"K2 1005 short timeline samples remain finite, bounded and monotone");
        // K2 path mathematics: finite monotone travel, no height/footprint authority, and the same miter from both sides.
        foreach(float perimeter in new[]{.025f,1.2f,4.6f,15.2f})for(int row=0;row<24;row++)
        {
            float previous=-1;
            for(int sample=0;sample<=120;sample++)
            {
                float tip=BistroBuilderConstructionEffects.LaminarTip((row+.5f)/24,perimeter*sample/120,perimeter,.12f,.4f);
                if(float.IsNaN(tip)||float.IsInfinity(tip)||tip<previous-.00001f||tip<0||tip>perimeter)throw new Exception("K2 tip must be finite, bounded and monotone");
                previous=tip;
            }
        }
        Check(true,"K2: 11616 tip samples are finite, monotone and bounded, including a 2.5 cm wall");
        foreach(float yaw in new[]{0,37,90,180,270})
        {
            var rotation=Quaternion.Euler(0,yaw,0);Vector3 a=rotation*Vector3.forward,b=rotation*Vector3.right;
            var join=BistroBuilderConstructionEffects.LaminarMiter(a,b);
            Check(Mathf.Abs(Vector3.Dot(join,a)-1)<.0001f&&Mathf.Abs(Vector3.Dot(join,b)-1)<.0001f,
                "K2: continuous corner miter at "+yaw+" degrees");
        }
        int pooled=effects.GetComponentsInChildren<MeshRenderer>(true).Length;effects.Configure(tool);
        Check(effects.GetComponentsInChildren<MeshRenderer>(true).Length==pooled,"Configuration is idempotent; no duplicate pools or material roots");
        var fixture=new GameObject("__PresentationInvariantFixture");var renderer=fixture.AddComponent<MeshRenderer>();
        var source=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.42f,.31f,.20f)};renderer.sharedMaterial=source;
        var checker=new Texture2D(4,4,TextureFormat.RGBA32,true){name="__InvariantCanonicalTexture"};var pixels=new Color[16];for(int i=0;i<16;i++)pixels[i]=((i+i/4)%2==0)?Color.white:new Color(.5f,.4f,.3f);checker.SetPixels(pixels);checker.Apply();
        source.SetTexture("_BaseMap",checker);source.SetTextureScale("_BaseMap",new Vector2(2,3));source.SetFloat("_Smoothness",.32f);source.SetFloat("_Metallic",.15f);
        var disabledFixture=new GameObject("__DisabledPresentationInvariantFixture");var disabled=disabledFixture.AddComponent<MeshRenderer>();disabled.sharedMaterial=source;disabled.enabled=false;
        var poses=new List<WallPose>(1);
        foreach(var profile in new[]{BistroBuilderConstructionEffectsQuality.Optimized,BistroBuilderConstructionEffectsQuality.Ultra})for(int style=0;style<6;style++)for(int size=0;size<4;size++)
        {
            effects.Select(style);effects.SetQuality(profile);float length=size==0?.2f:size==1?1.2f:size==2?4.6f:8.0f,h=2.2f+size*.43f,d=.10f+size*.08f,angle=size==0?0:size==1?90:size==2?37:180;
            Vector2 start=new Vector2(1000,1000),axis=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));poses.Clear();poses.Add(new WallPose(default,start,start+axis*length));
            fixture.transform.SetPositionAndRotation(new Vector3(start.x+axis.x*length/2,h/2,start.y+axis.y*length/2),Quaternion.FromToRotation(Vector3.right,new Vector3(axis.x,0,axis.y)));fixture.transform.localScale=new Vector3(length,h,d);
            Vector3 position=fixture.transform.position,scale=fixture.transform.localScale;Quaternion orientation=fixture.transform.rotation;
            effects.Confirm(poses,h,d,new[]{renderer,disabled});effects.InspectPhase(.53f,false);yield return Frames(2);
            var batches=effects.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.sharedMaterial!=null&&r.sharedMaterial.name=="BB_ConstructionSolidBatch").ToArray();
            Check(batches.Length==2&&batches.All(r=>r.sharedMaterial.GetTexture("_BaseMap")==checker&&r.sharedMaterial.GetTextureScale("_BaseMap")==new Vector2(2,3)&&Mathf.Abs(r.sharedMaterial.GetFloat("_Smoothness")-.32f)<.001f&&Mathf.Abs(r.sharedMaterial.GetFloat("_Metallic")-.15f)<.001f),"Temporary surface inherits canonical texture, tiling, metallic and roughness: "+profile+"/"+style+"/"+size);
            Check(!renderer.enabled&&!disabled.enabled&&effects.ActiveVisualCount>0,"Presenter retains target visibility while animating: "+profile+"/"+style+"/"+size);
            if(style==4)
            {
                var batch=batches.First(r=>r.enabled);var mesh=batch.GetComponent<MeshFilter>().sharedMesh;
                var vertices=mesh.vertices;var normals=mesh.normals;var triangles=mesh.triangles;
                Check(vertices.Length>1000&&vertices.Length==normals.Length&&triangles.Length>0,"K2: actual curved lamellar solid mesh exists: "+profile+"/"+size);
                var inverse=Quaternion.Inverse(fixture.transform.rotation);var origin=new Vector3(start.x,.008f,start.y);
                for(int v=0;v<vertices.Length;v++)
                {
                    Vector3 local=inverse*(vertices[v]-origin);
                    if(!float.IsFinite(local.x)||!float.IsFinite(local.y)||!float.IsFinite(local.z)||local.x<-.001f||local.x>length+.001f||local.y<-.001f||local.y>h+.001f||Mathf.Abs(local.z)>d*.5f+.081f||Mathf.Abs(normals[v].magnitude-1)>.001f)
                        throw new Exception("K2 mesh escaped its bounded presentation envelope or has invalid normals");
                }
                for(int v=0;v<triangles.Length;v++)if(triangles[v]<0||triangles[v]>=vertices.Length)throw new Exception("K2 invalid triangle index");
                Check(true,"K2: finite in-bounds mesh, unit normals and valid indices: "+profile+"/"+size);
                yield return Frames(3);
                Check(effects.LastRenderAllocatedBytes==0,"K2: zero allocations inside prewarmed presentation render: "+profile+"/"+size);
                float duration=effects.NormalDuration;
                effects.Preview(poses,h+.35f,d+.02f);effects.ClearGhost();yield return Frames(2);
                float maxHeight=float.NegativeInfinity;foreach(var vertex in batch.GetComponent<MeshFilter>().sharedMesh.vertices)maxHeight=Mathf.Max(maxHeight,vertex.y);
                Check(Mathf.Abs(effects.NormalDuration-duration)<.0001f&&maxHeight<=h+.008f+.001f,
                    "K2 new preview dimensions cannot deform the active confirmed mesh: "+profile+"/"+size);
            }
            effects.InspectPhase(.98f,false);yield return Frames(2);
            Check(renderer.enabled&&!disabled.enabled&&renderer.sharedMaterial==source&&fixture.transform.position==position&&fixture.transform.rotation==orientation&&fixture.transform.localScale==scale,"Exact target state, material and transform at handoff: "+profile+"/"+style+"/"+size);
            effects.StopAll();Check(effects.HiddenRendererCount==0&&effects.ActiveVisualCount==0&&renderer.enabled&&!disabled.enabled,"Interrupted sequence cleans up: "+profile+"/"+style+"/"+size);
        }
        Check(effects.GetComponentsInChildren<MeshRenderer>(true).Length==pooled,"Forty-eight profile/size/orientation replays do not grow renderer pools");
        Check(effects.transform.Find("ConstructionGhost").GetComponentsInChildren<Collider>(true).Length==0&&effects.transform.Find("ConstructionConfirm").GetComponentsInChildren<Collider>(true).Length==0,"Visual resources introduce no colliders or navigation authority");
        bool rejected=false;try{effects.Preview(poses,float.NaN,.12f);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"Invalid dimensions rejected before writing mesh buffers");
        for(int i=0;i<80;i++){effects.Confirm(poses,2.5f,.12f,new[]{renderer,disabled});effects.StopAll();}
        Check(renderer.enabled&&!disabled.enabled&&effects.HiddenRendererCount==0,"Eighty immediate interruptions preserve original enabled and disabled targets");
        Destroy(fixture);Destroy(disabledFixture);Destroy(source);Destroy(checker);
    }
    void Queue(Vector2 p,bool down)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=(ushort)(down?1:0)});
    static bool HasDraftHost(Transform node,Transform limit){while(node!=null&&node!=limit){if(node.name.StartsWith("DraftWall3D_"))return true;node=node.parent;}return false;}
    IEnumerator CaptureFrame(string path,int index)
    {yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path+"/"+index.ToString("D4")+".jpg",image.EncodeToJPG(94));Destroy(image);}
    IEnumerator Still(string label,bool fourK)
    {
        yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+label+".png",image.EncodeToPNG());Destroy(image);
        if(fourK){yield return new WaitForEndOfFrame();var inspection=ScreenCapture.CaptureScreenshotAsTexture(2);File.WriteAllBytes(folder+"/"+label+"_4K.png",inspection.EncodeToPNG());Destroy(inspection);}
    }
}
