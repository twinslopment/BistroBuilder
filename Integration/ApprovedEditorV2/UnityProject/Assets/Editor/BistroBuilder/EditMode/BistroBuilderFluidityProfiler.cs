using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

[InitializeOnLoad]
public static class BistroBuilderFluidityProfiler
{
    public static void ReadNative()
    {
        string folder="Builds/Windows/EditorV2_Fluidity_Diagnostic_20261017/FluidityQA";
        string selectionPath=folder+"/selection.raw";
        string path=File.Exists(selectionPath)?selectionPath:folder+"/cpu.raw";
        if(!ProfilerDriver.LoadProfile(path,false))throw new InvalidOperationException("Cannot load native CPU profile");
        var totals=new Dictionary<string,double>();int count=0;
        for(int frame=ProfilerDriver.firstFrameIndex;frame<=ProfilerDriver.lastFrameIndex;frame++)using(var data=ProfilerDriver.GetRawFrameDataView(frame,0))
        {if(!data.valid)continue;count++;for(int sample=0;sample<data.sampleCount;sample++){double ms=data.GetSampleTimeMs(sample);if(ms<.05)continue;string name=data.GetSampleName(sample);totals.TryGetValue(name,out double old);totals[name]=old+ms;}}
        Directory.CreateDirectory("Logs/EditorFluidity20261017");
        File.WriteAllLines("Logs/EditorFluidity20261017/"+(path==selectionPath?"native-selection-cpu.txt":"native-cpu.txt"),new[]{"FRAMES="+count}.Concat(totals.OrderByDescending(x=>x.Value).Take(100).Select(x=>x.Value.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" ms | "+x.Key)));
        if(count==0)throw new InvalidOperationException("Native CPU profile is empty");
    }
    static BistroBuilderFluidityProfiler(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        SessionState.SetBool("BB.FluidityProfiler.Pending",true);
        ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU,true);ProfilerDriver.profileEditor=true;ProfilerDriver.enabled=true;Profiler.enabled=true;
        EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("BB.FluidityProfiler.Pending",false))return;SessionState.SetBool("BB.FluidityProfiler.Pending",false);ProfilerDriver.profileEditor=true;ProfilerDriver.enabled=true;Profiler.enabled=true;new GameObject("__FluidityProfiler").AddComponent<BistroBuilderFluidityProfilerDriver>();}
}
public sealed class BistroBuilderFluidityProfilerDriver : MonoBehaviour
{
    readonly Dictionary<string,double> totals=new Dictionary<string,double>();
    IEnumerator Start()
    {
        for(int i=0;i<60;i++)yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var edit=FindFirstObjectByType<RestaurantEditModeService>();if(!edit.IsEditModeActive)edit.TryEnterEditMode(out _,out _);
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().SelectSection(RestaurantEditCatalogSection.Surfaces);
        for(int i=0;i<10;i++)yield return null;
        var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
        var recorders=new List<(string name,ProfilerRecorder recorder)>();
        foreach(var handle in handles){var description=ProfilerRecorderHandle.GetDescription(handle);if(description.Name.Contains("Bistro")||description.Name.Contains("GC.")||description.Name.Contains("Behaviour")||description.Name.Contains("UI.")||description.Name.Contains("Canvas"))recorders.Add((description.Name,ProfilerRecorder.StartNew(description.Category,description.Name,1)));}
        Directory.CreateDirectory("Logs/EditorFluidity20261017");File.WriteAllLines("Logs/EditorFluidity20261017/available-markers.txt",handles.Select(h=>ProfilerRecorderHandle.GetDescription(h).Name));
        int count=0;
        for(int i=0;i<20;i++)
        {
            yield return null;count++;
            foreach(var item in recorders){if(!item.recorder.Valid)continue;double ms=item.recorder.LastValue/1000000.0;totals.TryGetValue(item.name,out double old);totals[item.name]=old+ms;}
        }
        foreach(var item in recorders)item.recorder.Dispose();
        string folder="Logs/EditorFluidity20261017";Directory.CreateDirectory(folder);
        File.WriteAllLines(folder+"/cpu-profile.txt",new[]{"FRAMES="+count}.Concat(totals.OrderByDescending(x=>x.Value).Take(120).Select(x=>x.Value.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" ms | "+x.Key)));
        Profiler.enabled=false;ProfilerDriver.enabled=false;ProfilerDriver.profileEditor=false;EditorApplication.Exit(count>0?0:1);
    }
}
