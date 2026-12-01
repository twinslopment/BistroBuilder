using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>Opt-in, identical frame-interval workload for baseline and candidate players.</summary>
public sealed class BistroBuilderEditorFluidityQA : MonoBehaviour
{
    [Serializable] public sealed class Phase { public string name; public int frames, over33ms, over50ms, collections; public double medianMs,p95Ms,p99Ms,maxMs; }
    [Serializable] public sealed class Report { public string utc,device,gpu,resolution; public int meshesWithNativeLod; public float meshLodThreshold; public List<Phase> phases=new List<Phase>(); public List<string> errors=new List<string>(); }
    readonly Report report=new Report(); readonly List<double> samples=new List<double>(400);
    readonly Stopwatch clock=new Stopwatch(); string folder; Mouse mouse;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot()
    {if(Environment.GetCommandLineArgs().Contains("-bb-fluidity-qa")||Environment.GetCommandLineArgs().Contains("-bb-fluidity-profile"))new GameObject("__EditorFluidityQA").AddComponent<BistroBuilderEditorFluidityQA>();}
    void OnEnable()=>Application.logMessageReceived+=Log;
    void OnDisable()=>Application.logMessageReceived-=Log;
    void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.errors.Add(message+"\n"+trace);}
    IEnumerator Start()
    {
        Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","FluidityQA"));Directory.CreateDirectory(folder);
        report.utc=DateTime.UtcNow.ToString("O");report.device=SystemInfo.processorType;report.gpu=SystemInfo.graphicsDeviceName;report.resolution=Screen.width+"x"+Screen.height;
        for(int i=0;i<150;i++)yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var edit=FindFirstObjectByType<RestaurantEditModeService>();
        if(edit==null||!(edit.IsEditModeActive||edit.TryEnterEditMode(out _,out _))){Finish("Edit mode unavailable");yield break;}
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var workshop=catalog.GetComponent<RestaurantArchitectureCatalogPanel>();
        var interaction=FindFirstObjectByType<RestaurantEditInteractionController>();
        var furniture=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Where(x=>x.ItemDefinition!=null).OrderBy(x=>x.ItemDefinition.ItemId,StringComparer.Ordinal).ToArray();
        if(furniture.Length<2){Finish("Not enough published furniture");yield break;}
        report.meshesWithNativeLod=furniture.SelectMany(x=>x.GetComponentsInChildren<MeshFilter>()).Count(x=>x.sharedMesh!=null&&x.sharedMesh.lodCount>1);
        report.meshLodThreshold=QualitySettings.meshLodThreshold;
        if(report.meshesWithNativeLod==0)report.errors.Add("Published native furniture LODs were not applied");
        mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();
        catalog.SelectSection(RestaurantEditCatalogSection.Surfaces);
        for(int i=0;i<30;i++)yield return null;
        if(Environment.GetCommandLineArgs().Contains("-bb-fluidity-profile"))
        {
            UnityEngine.Profiling.Profiler.logFile=folder+"/selection.raw";UnityEngine.Profiling.Profiler.enableBinaryLog=true;UnityEngine.Profiling.Profiler.enabled=true;
            catalog.SelectSection(RestaurantEditCatalogSection.Build);
            for(int i=0;i<8;i++)yield return null;
            for(int target=0;target<4;target++){
                var selected=furniture[target%furniture.Length];UnityEngine.Debug.Log("BB_PROFILE_SELECTION|"+selected.ItemDefinition.DisplayName+"|VERTICES="+selected.GetComponentsInChildren<MeshFilter>().Where(x=>x.sharedMesh!=null).Sum(x=>x.sharedMesh.vertexCount));
                interaction.TrySelectPlaceable(selected);for(int i=0;i<8;i++)yield return null;
            }
            UnityEngine.Profiling.Profiler.enabled=false;UnityEngine.Profiling.Profiler.enableBinaryLog=false;Finish(null);yield break;
        }
        var cameraController=FindFirstObjectByType<BistroBuilder.CameraSystem.BistroBuilderProfessionalCameraController>();
        // Only the opt-in test fixture permits background input. Normal startup retains its focus policy.
        if(cameraController!=null)JsonUtility.FromJsonOverwrite("{\"requireApplicationFocus\":false}",cameraController.Settings);
        yield return Measure("surfaces_idle",180,null);
        var camera=cameraController!=null?cameraController.ControlledCamera:Camera.main;var cameraStart=camera!=null?camera.transform.position:Vector3.zero;bool cameraMoved=false;
        yield return Measure("surfaces_camera_zoom",240,i=>{if(camera!=null&&(camera.transform.position-cameraStart).sqrMagnitude>.001f)cameraMoved=true;InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.63f,Screen.height*.48f),scroll=new Vector2(0,i%4==0?(i<120?120:-120):0)});});
        if(!cameraMoved)report.errors.Add("Camera zoom workload did not move the actual camera during the gesture");
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.63f,Screen.height*.48f)});
        yield return Measure("surface_changes_cold",160,i=>{if(i%8==0){int index=i/8;workshop.SelectSurfaceRole(index/4);var finishes=BistroBuilderSurfaceLibrary.Load().ForRole(new[]{"floor","wall","ceiling","skirting","exterior"}[index/4]).ToArray();workshop.SelectFinish(finishes[index%4].id);}});
        catalog.SelectSection(RestaurantEditCatalogSection.Build);
        for(int i=0;i<15;i++)yield return null;
        yield return Measure("furniture_selection",240,i=>{if(i%12==0&&!interaction.TrySelectPlaceable(furniture[(i/12)%furniture.Length]))report.errors.Add("Canonical furniture selection rejected");});
        var selectionView=FindFirstObjectByType<BistroBuilderEditorV2SelectionInspector>();
        var canvas=catalog.GetComponentInParent<Canvas>();var details=canvas.transform.Find("BB_EditorV2_SelectionInspector/ReferenceDetails");
        if(selectionView==null||details==null){Finish("Selected editorial inspector unavailable");yield break;}
        yield return Measure("product_photo_zoom",180,i=>{if(i%18==0){var zoom=details.Find("PreviewZoom");if(zoom!=null&&zoom.gameObject.activeSelf)zoom.Find("CloseZoom").GetComponent<Button>().onClick.Invoke();else details.Find("Preview/Zoom").GetComponent<Button>().onClick.Invoke();}});
        interaction.ClearSelection();catalog.SelectSection(RestaurantEditCatalogSection.Surfaces);
        for(int i=0;i<12;i++)yield return null;
        yield return new WaitForEndOfFrame();var screenshot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/superficies.png",screenshot.EncodeToPNG());
        var pixels=screenshot.GetPixels32();bool visible=false;for(int i=0;i<pixels.Length;i+=7919)if(pixels[i].r+pixels[i].g+pixels[i].b>45){visible=true;break;}
        if(!visible)report.errors.Add("Visual acceptance requires a visible player; captured frame is black");UnityEngine.Object.Destroy(screenshot);
        for(int i=0;i<4;i++)yield return null;
        Finish(null);
    }
    IEnumerator Measure(string name,int count,Action<int> action)
    {
        samples.Clear();int collections=GC.CollectionCount(0);clock.Restart();
        for(int i=0;i<count;i++){action?.Invoke(i);yield return null;samples.Add(clock.Elapsed.TotalMilliseconds);clock.Restart();}
        File.WriteAllLines(folder+"/"+name+".csv",new[]{"frame,milliseconds"}.Concat(samples.Select((value,index)=>index+","+value.ToString("F4",System.Globalization.CultureInfo.InvariantCulture))));
        samples.Sort();var phase=new Phase{name=name,frames=samples.Count,medianMs=At(.5),p95Ms=At(.95),p99Ms=At(.99),maxMs=samples[samples.Count-1],over33ms=samples.Count(x=>x>33.334),over50ms=samples.Count(x=>x>50),collections=GC.CollectionCount(0)-collections};
        report.phases.Add(phase);File.WriteAllText(folder+"/report.json",JsonUtility.ToJson(report,true));UnityEngine.Debug.Log("BB_FLUIDITY|"+JsonUtility.ToJson(phase));
    }
    double At(double q)=>samples[Math.Min(samples.Count-1,(int)Math.Ceiling(q*samples.Count)-1)];
    void Finish(string error)
    {if(error!=null)report.errors.Add(error);if(mouse!=null)InputSystem.RemoveDevice(mouse);File.WriteAllText(folder+"/report.json",JsonUtility.ToJson(report,true));File.WriteAllText(folder+"/result.txt",report.errors.Count==0?"PASS":"FAIL\n"+string.Join("\n",report.errors));UnityEngine.Debug.Log("BB_FLUIDITY_DONE|ERRORS="+report.errors.Count);Application.Quit(report.errors.Count==0?0:1);}
}
