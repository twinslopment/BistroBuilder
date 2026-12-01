using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class BistroBuilderRoomK5Smoke
{
    static BistroBuilderRoomK5Smoke(){EditorApplication.playModeStateChanged+=State;}
    public static void Run(){SessionState.SetBool("BB.RoomK5.Smoke",true);EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");EditorApplication.EnterPlaymode();}
    private static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("BB.RoomK5.Smoke",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)new GameObject("__RoomK5Smoke").AddComponent<BistroBuilderRoomK5SmokeDriver>();
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("BB.RoomK5.Smoke",false);EditorApplication.Exit(SessionState.GetBool("BB.RoomK5.Passed",false)?0:1);}
    }
}
public sealed class BistroBuilderRoomK5SmokeDriver:MonoBehaviour
{
    private readonly List<string> checks=new List<string>();private readonly List<string> errors=new List<string>();
    private void OnEnable(){Application.logMessageReceived+=Log;}
    private void OnDisable(){Application.logMessageReceived-=Log;}
    private void Log(string message,string trace,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(message);}
    private void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks.Add(name);File.AppendAllText("Logs/RoomK5_20261016/smoke-progress.txt",name+"\n");}
    private IEnumerator Nothing(string name){yield break;}
    private IEnumerator Start()
    {
        const string folder="Logs/RoomK5_20261016";Directory.CreateDirectory(folder);File.WriteAllText(folder+"/smoke-progress.txt","");
        for(int f=0;f<130;f++)yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var mode=FindFirstObjectByType<RestaurantEditModeService>();mode.TryEnterEditMode(out _,out _);
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().SelectSection(RestaurantEditCatalogSection.Build);
        FindFirstObjectByType<BistroBuilderEditorV2Coordinator>().TryActivateTool(BistroBuilderEditorV2ToolFamily.Furniture,"select",out _);
        var stack=new Stack<IEnumerator>();stack.Push(BistroBuilderRoomK5Acceptance.Run(Check,Nothing,folder));Exception failure=null;
        while(stack.Count>0)
        {
            bool more=false;object step=null;try{more=stack.Peek().MoveNext();if(more)step=stack.Peek().Current;}catch(Exception e){failure=e;break;}
            if(!more){stack.Pop();continue;}if(step is IEnumerator child){stack.Push(child);continue;}yield return step;
        }
        if(failure==null && errors.Count>0)failure=new InvalidOperationException(string.Join("\n",errors));
        File.WriteAllText(folder+"/smoke.txt",(failure==null?"PASS\n":"FAIL\n")+string.Join("\n",checks)+"\nCHECKS="+checks.Count+"\n"+failure);
        SessionState.SetBool("BB.RoomK5.Passed",failure==null);EditorApplication.ExitPlaymode();
    }
}
