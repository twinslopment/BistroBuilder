using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.CameraSystem;
using UnityEngine;

/// <summary>Captures actual native wall/room phases at a comparable close camera, never generated artwork.</summary>
public sealed class BistroBuilderConstructionEffectsReferenceQA : MonoBehaviour
{
    string folder;readonly List<string> checks=new List<string>(),errors=new List<string>();bool finished;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {
        if(!Environment.GetCommandLineArgs().Contains("-bb-effects-reference-qa"))return;
        Application.runInBackground=true;new GameObject("__ConstructionEffectsReferenceQA").AddComponent<BistroBuilderConstructionEffectsReferenceQA>();
    }
    void OnEnable()=>Application.logMessageReceived+=Log;
    void OnDisable()=>Application.logMessageReceived-=Log;
    void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+trace);}
    void Check(bool condition,string name){if(!condition)throw new InvalidOperationException(name);checks.Add(name);File.AppendAllText(folder+"/progress.txt",name+"\n");}
    IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
    IEnumerator Start()
    {
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","ReferenceQA"));Directory.CreateDirectory(folder);File.WriteAllText(folder+"/progress.txt","");File.WriteAllText(folder+"/result.txt","RUNNING");
        var stack=new Stack<IEnumerator>();stack.Push(Run());Exception failure=null;
        while(stack.Count>0)
        {
            bool more=false;object item=null;try{more=stack.Peek().MoveNext();if(more)item=stack.Peek().Current;}catch(Exception e){failure=e;}
            if(failure!=null)break;if(!more){stack.Pop();continue;}if(item is IEnumerator nested){stack.Push(nested);continue;}yield return item;
        }
        if(errors.Count>0&&failure==null)failure=new Exception(string.Join("\n",errors));
        FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>()?.ConstructionEffects?.StopAll();
        finished=true;File.WriteAllText(folder+"/result.txt",(failure==null?"PASS":"FAIL")+"\nCHECKS="+checks.Count+"\n"+string.Join("\n",checks)+(failure==null?"":"\n"+failure));Application.Quit(failure==null?0:1);
    }
    void OnApplicationQuit(){if(!finished&&folder!=null)File.WriteAllText(folder+"/result.txt","INTERRUPTED BEFORE COMPLETION\n"+string.Join("\n",checks));}
    IEnumerator Run()
    {
        yield return Frames(195);QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var editing=FindFirstObjectByType<RestaurantEditModeService>();Check(editing.IsEditModeActive||editing.TryEnterEditMode(out _,out _),"Canonical editing enabled");
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var panel=catalog.GetComponent<RestaurantArchitectureCatalogPanel>();var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Frames(5);panel.SelectById("wall-interior");yield return Frames(5);tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
        var effects = tool.ConstructionEffects;
        Check(effects.Ready&&BistroBuilderConstructionEffects.VisualRevision==10,"Reference-quality shaders and revision initialized");
        var finance=FindFirstObjectByType<BistroBuilderFinanceService>();long balance=finance.CurrentBalanceCents;int ledger=finance.TransactionCount;
        var runtime=FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        var registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();var furniture=registry.RegisteredPlaceables.Where(p=>p!=null).SelectMany(p=>p.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
        Vector2 start=new Vector2(-7,-7);bool found=false;
        for(int z=-7;z<=5&&!found;z++)for(int x=-7;x<=5&&!found;x++)
        {
            var box=new Bounds(new Vector3(x+2.1f,1.25f,z+1.7f),new Vector3(4.5f,2.5f,3.7f));if(furniture.Any(r=>r.bounds.Intersects(box)))continue;
            if(!tool.TryPreviewRoomAtPlanPoints(new Vector2(x,z),new Vector2(x+4.2f,z+3.4f),"zone.dining",out _))continue;
            tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);start=new Vector2(x,z);found=true;
        }
        Check(found,"Clear canonical floor footprint found for all close comparisons");int wallCount=runtime.Session.Draft.walls.Count;
        File.WriteAllText(folder+"/conditions.txt","RESOLUTION="+Screen.width+"x"+Screen.height+"\nGPU="+SystemInfo.graphicsDeviceName+"\nSTART="+start+"\nREVISION="+BistroBuilderConstructionEffects.VisualRevision+"\nFRAME_CAP="+Application.targetFrameRate+"\nVSYNC="+QualitySettings.vSyncCount);
        var controller=tool.InteractionCamera.GetComponent<BistroBuilderProfessionalCameraController>();var original=controller.CurrentState;
        for(int style=0;style<BistroBuilderConstructionEffects.Styles.Length;style++)
        {
            effects.Select(style);
            foreach(bool room in new[]{false,true})
            {
                float distance=room?12.0f:10.8f;var rotation=Quaternion.Euler(0,158,0);Vector3 centre=new Vector3(start.x+(room?2.1f:2.3f),.95f,start.y+(room?1.7f:0));
                controller.SetTargetState(new BistroBuilderCameraNavigationState(centre-rotation*Vector3.right*1.15f,158,40,distance),true);
                effects.ReplayAt(start,room);effects.InspectPhase(0,true);yield return Frames(8);
                string label=BistroBuilderConstructionEffects.Styles[style].Code+"_"+(room?"habitacion":"muro");
                Check(effects.ActiveVisualCount>0,"Real preview geometry or glow exists: "+label);yield return Capture(label+"_1_trazar");
                effects.InspectPhase(style==1?.52f:style==2?.55f:style==4?(room?.64f:.38f):.36f,false);yield return Frames(7);yield return Capture(label+"_2_transformar");
                effects.InspectPhase(style==0?.86f:style==1?.90f:style==2?.94f:1,false);yield return Frames(7);yield return Capture(label+"_3_confirmar");
                Check(finance.CurrentBalanceCents==balance&&finance.TransactionCount==ledger&&runtime.Session.Draft.walls.Count==wallCount,"Reference capture has no financial or document mutations: "+label);
                effects.StopAll();yield return Frames(3);
            }
        }
        // Visible animated load measured after initialization, under an explicit 60 FPS cap.
        var timings=new List<string>{"style,frame,ms,visuals,glow_quads"};
        for(int style=0;style<BistroBuilderConstructionEffects.Styles.Length;style++)
        {
            Check(true,"Measuring animated style "+BistroBuilderConstructionEffects.Styles[style].Code);effects.Select(style);effects.ReplayAt(start,true);
            for(int frame=0;frame<90;frame++){effects.InspectPhase(frame/89f,false);yield return null;timings.Add(BistroBuilderConstructionEffects.Styles[style].Code+","+frame+","+(Time.unscaledDeltaTime*1000).ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+","+effects.ActiveVisualCount+","+effects.GlowQuadCount);}
            effects.StopAll();File.WriteAllLines(folder+"/animated-performance.partial.csv",timings);
        }
        File.WriteAllLines(folder+"/animated-performance.csv",timings);controller.SetTargetState(original,true);
        Check(effects.ActiveVisualCount==0&&effects.HiddenRendererCount==0,"All visual batches clean up after the native comparison");
        Check(errors.Count==0,"No native shader errors, exceptions or asserts");
    }
    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();var full=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+name+".png",full.EncodeToPNG());
        // An unretouched crop from the same native framebuffer makes close comparison practical.
        int x=(int)(Screen.width*.315f),y=(int)(Screen.height*.13f),width=(int)(Screen.width*.51f),height=(int)(Screen.height*.73f);
        var crop=new Texture2D(width,height,TextureFormat.RGB24,false);crop.SetPixels(full.GetPixels(x,y,width,height));crop.Apply();File.WriteAllBytes(folder+"/"+name+"_detalle.png",crop.EncodeToPNG());
        UnityEngine.Object.Destroy(crop);UnityEngine.Object.Destroy(full);
    }
}
