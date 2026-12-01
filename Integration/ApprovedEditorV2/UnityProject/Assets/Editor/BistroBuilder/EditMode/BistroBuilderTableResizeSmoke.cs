using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class BistroBuilderTableResizeSmoke
{
    static BistroBuilderTableResizeSmoke() { EditorApplication.playModeStateChanged += State; }
    public static void Run()
    { SessionState.SetBool("BB.TableResize.Smoke",true);EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");EditorApplication.EnterPlaymode(); }
    private static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("BB.TableResize.Smoke",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)new GameObject("__TableResizeSmoke").AddComponent<BistroBuilderTableResizeSmokeDriver>();
        if(state==PlayModeStateChange.EnteredEditMode){SessionState.SetBool("BB.TableResize.Smoke",false);EditorApplication.Exit(SessionState.GetBool("BB.TableResize.Passed",false)?0:1);}
    }
}
public sealed class BistroBuilderTableResizeSmokeDriver : MonoBehaviour
{
    private readonly List<string> checks=new List<string>();
    private void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks.Add(name);File.AppendAllText("Logs/ResizeWidthDepth20261016/smoke-progress.txt",name+"\n");}
    private IEnumerator Nothing(string name){yield break;}
    private IEnumerator Start()
    {
        Directory.CreateDirectory("Logs/ResizeWidthDepth20261016");File.WriteAllText("Logs/ResizeWidthDepth20261016/smoke-progress.txt","");
        for(int f=0;f<100;f++)yield return null;
        FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var mode=FindFirstObjectByType<RestaurantEditModeService>();mode.TryEnterEditMode(out _,out _);
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().SelectSection(RestaurantEditCatalogSection.Build);
        FindFirstObjectByType<BistroBuilderEditorV2Coordinator>().TryActivateTool(BistroBuilderEditorV2ToolFamily.Furniture,"select",out _);
        FindFirstObjectByType<RestaurantPlaceableCatalogPanel>().GetComponent<BistroBuilderGalleryViva>().SetCollapsed(true);
        var stack=new Stack<IEnumerator>();stack.Push(BistroBuilderTableResizeAcceptance.Run(Check,Nothing,"Logs/ResizeWidthDepth20261016"));Exception error=null;
        while(stack.Count>0)
        {
            bool more=false;object value=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;break;}
            if(!more){stack.Pop();continue;}if(value is IEnumerator nested){stack.Push(nested);continue;}yield return value;
        }
        File.WriteAllText("Logs/ResizeWidthDepth20261016/smoke.txt",(error==null?"PASS\n":"FAIL\n")+string.Join("\n",checks)+"\nCHECKS="+checks.Count+"\n"+error);
        SessionState.SetBool("BB.TableResize.Passed",error==null);EditorApplication.ExitPlaymode();
    }
}
