using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>Opt-in visible Windows acceptance: real scene gestures and canonical history.</summary>
public sealed class BistroBuilderConstructionEffectsQA : MonoBehaviour
{
    readonly List<string> checks=new List<string>(),errors=new List<string>();
    readonly List<float> frameTimes=new List<float>();string folder;Mouse mouse;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {if(Environment.GetCommandLineArgs().Contains("-bb-construction-effects-qa")){Application.runInBackground=true;Application.targetFrameRate=60;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;new GameObject("__ConstructionEffectsQA").AddComponent<BistroBuilderConstructionEffectsQA>();}}
    void OnEnable()=>Application.logMessageReceived+=Log;
    void OnDisable()=>Application.logMessageReceived-=Log;
    void Log(string m,string t,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(m+"\n"+t);}
    void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks.Add(name);File.AppendAllText(folder+"/progress.txt",name+"\n");}
    IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
    IEnumerator Start()
    {
        folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","ConstructionEffectsQA"));Directory.CreateDirectory(folder);File.WriteAllText(folder+"/progress.txt","");File.WriteAllText(folder+"/result.txt","RUNNING");
        var stack=new Stack<IEnumerator>();stack.Push(Run());Exception failure=null;
        while(stack.Count>0){bool more=false;object item=null;try{more=stack.Peek().MoveNext();if(more)item=stack.Peek().Current;}catch(Exception e){failure=e;}if(failure!=null)break;if(!more){stack.Pop();continue;}if(item is IEnumerator child){stack.Push(child);continue;}yield return item;}
        if(mouse!=null)InputSystem.RemoveDevice(mouse);
        var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();tool?.ConstructionEffects?.StopAll();
        if(errors.Count>0&&failure==null)failure=new Exception(string.Join("\n",errors));
        File.WriteAllText(folder+"/result.txt",(failure==null?"PASS":"FAIL")+"\nCHECKS="+checks.Count+"\n"+string.Join("\n",checks)+(failure==null?"":"\n"+failure));
        Application.Quit(failure==null?0:1);
    }
    IEnumerator Run()
    {
        yield return Frames(190);FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include)?.Hide();
        var editing=FindFirstObjectByType<RestaurantEditModeService>();Check(editing.IsEditModeActive||editing.TryEnterEditMode(out _,out _),"Canonical edit mode active");
        var catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();var panel=catalog.GetComponent<RestaurantArchitectureCatalogPanel>();var tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime=FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();var history=FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Frames(8);panel.SelectById("room");yield return Frames(8);
        var effects = tool.ConstructionEffects;
        Check(effects!=null&&effects.Ready,"Shared presentation shader and native selector initialized");
        var selector=GameObject.Find("BB_ConstructionEffectsSelector").transform;
        var registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();var renderers=registry.RegisteredPlaceables.Where(p=>p!=null).SelectMany(p=>p.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.enabled).ToArray();
        var corners=new Vector3[4];panel.PanelRoot.GetWorldCorners(corners);float edge=corners[2].x;
        Vector2 start=default,end=default;bool found=false;
        for(int x=-8;x<=5&&!found;x++)for(int z=-8;z<=5&&!found;z++)
        {
            var bounds=new Bounds(new Vector3(x+1.5f,1.25f,z+1.5f),new Vector3(3.3f,2.5f,3.3f));if(renderers.Any(r=>r.bounds.Intersects(bounds)))continue;
            var a=tool.InteractionCamera.WorldToScreenPoint(new Vector3(x,0,z));var b=tool.InteractionCamera.WorldToScreenPoint(new Vector3(x+3,0,z+3));
            if(a.z<=0||b.z<=0||a.x<edge+30||b.x<edge+30||a.x>Screen.width-400||b.x>Screen.width-400||a.y<160||b.y<160||a.y>Screen.height-170||b.y>Screen.height-170)continue;
            if(!tool.TryPreviewRoomAtPlanPoints(new Vector2(x,z),new Vector2(x+3,z+3),"zone.dining",out _))continue;
            tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);start=new Vector2(x,z);end=start+Vector2.one*3;found=true;
        }
        Check(found,"Clear visible plan area supports actual room and wall gestures");
        mouse=InputSystem.AddDevice<Mouse>();mouse.MakeCurrent();long balance=finance.CurrentBalanceCents;int ledger=finance.TransactionCount;
        int originalWalls=runtime.Session.Draft.walls.Count;
        foreach(var style in BistroBuilderConstructionEffects.Styles)
        {
            Click(selector.Find("Effect_"+style.Code).GetComponent<Button>());yield return Frames(3);
            Check(BistroBuilderConstructionEffects.Styles[effects.SelectedIndex].Code==style.Code,"Native pointer selects "+style.Code+" · "+style.Name);
            foreach(bool room in new[]{false,true})
            {
                panel.SelectById(room?"room":"wall-interior");yield return Frames(4);int undo=history.UndoCount;
                Vector2 a=tool.InteractionCamera.WorldToScreenPoint(new Vector3(start.x,0,start.y));Vector2 target=room?end:new Vector2(end.x,start.y);Vector2 b=tool.InteractionCamera.WorldToScreenPoint(new Vector3(target.x,0,target.y));
                Queue(a,false);yield return Frames(2);Queue(a,true);yield return Frames(2);
                for(int j=1;j<=14;j++){Queue(Vector2.Lerp(a,b,j/14f),true);yield return null;}
                Check(tool.HasActiveGesture&&effects.ActiveVisualCount>0,"Live "+style.Code+" ghost follows "+(room?"room":"wall")+" drag");
                Queue(b,false);yield return Frames(2);
                Check(history.UndoCount==undo+1&&runtime.Session.Draft.walls.Count>originalWalls,"Canonical construction commits immediately: "+style.Code+" "+room);
                Check(effects.IsPlaying&&!effects.IsDemo&&effects.HiddenRendererCount>0,"Confirmed "+style.Code+" animates only corresponding projection renderers");                if(style.Code=="C"&&room)
                {
                    Check(history.TryUndo(out _),"Global undo is accepted during an active floating assembly");yield return Frames(4);
                    Check(!effects.IsPlaying&&effects.HiddenRendererCount==0,"History interruption restores all hidden renderer states");
                    Check(history.TryRedo(out _),"Global redo restores the interrupted room without replaying presentation");yield return Frames(4);
                }
                if(style.Code=="K"&&room)
                {
                    int committedWalls=runtime.Session.Draft.walls.Count;
                    Vector2 insideA=Vector2.Lerp(start,end,.35f),insideB=Vector2.Lerp(start,end,.65f);
                    Vector2 nextA=tool.InteractionCamera.WorldToScreenPoint(new Vector3(insideA.x,0,insideA.y));
                    Vector2 nextB=tool.InteractionCamera.WorldToScreenPoint(new Vector3(insideB.x,0,insideB.y));
                    Queue(nextA,false);yield return Frames(1);Queue(nextA,true);yield return Frames(1);Queue(nextB,true);yield return Frames(1);
                    Check(tool.HasActiveGesture&&effects.IsPlaying,"K2 accepts the next live gesture while the committed room is still animating");
                    Check(runtime.Session.Draft.walls.Count==committedWalls&&history.UndoCount==undo+1,"K2 pending next gesture cannot duplicate the committed room");
                    tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);Queue(nextB,false);yield return Frames(2);
                    Check(!tool.HasActiveGesture&&runtime.Session.Draft.walls.Count==committedWalls,"Cancelling the next gesture preserves the previously committed room");
                }
                float finish=Time.unscaledTime+effects.Configuration.Duration(style.Code,room)+ .12f;
                while(Time.unscaledTime<finish){frameTimes.Add(Time.unscaledDeltaTime*1000);yield return null;}
                Check(!effects.IsPlaying&&effects.HiddenRendererCount==0,"Completed "+style.Code+" restores authoritative renderers");
                Check(finance.CurrentBalanceCents==balance&&finance.TransactionCount==ledger,"Draft animation adds no Finance transactions: "+style.Code+" "+room);
                Check(history.TryUndo(out _),"Global undo after "+style.Code+" "+room);yield return Frames(3);
                Check(runtime.Session.Draft.walls.Count==originalWalls,"Undo removes the exact construction gesture: "+style.Code+" "+room);
            }
            // A repeatable comparison is visually sampled on the same exact floor footprint.
            effects.ReplayAt(start,true);yield return Frames(10);yield return Capture(style.Code+"_trazo");
            yield return new WaitForSecondsRealtime(.72f);yield return Capture(style.Code+"_transformacion");
            yield return new WaitForSecondsRealtime(effects.Configuration.Duration(style.Code,true)+.8f);Check(!effects.IsPlaying,"Demo completes and cleans up: "+style.Code);
            Check(runtime.Session.Draft.walls.Count==originalWalls&&finance.CurrentBalanceCents==balance,"Demo "+style.Code+" is presentation only");
        }
        panel.SelectById("room");yield return Frames(3);
        var cancelA=(Vector2)tool.InteractionCamera.WorldToScreenPoint(new Vector3(start.x,0,start.y));var cancelB=(Vector2)tool.InteractionCamera.WorldToScreenPoint(new Vector3(end.x,0,end.y));
        Queue(cancelA,false);yield return Frames(2);Queue(cancelA,true);yield return Frames(2);Queue(cancelB,true);yield return Frames(3);
        Check(tool.HasActiveGesture&&effects.ActiveVisualCount>0,"A live construction gesture exists before cancellation");
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);Queue(cancelB,false);yield return Frames(4);
        Check(!tool.HasActiveGesture&&effects.ActiveVisualCount==0&&runtime.Session.Draft.walls.Count==originalWalls,"Cancelling a live effect leaves no geometry or visuals");
        effects.ReplayAt(start,true);yield return Frames(4);effects.Select(1);Check(!effects.IsPlaying&&effects.ActiveVisualCount==0,"Style switch cleans up an active demo");
        effects.ReplayAt(start,true);catalog.SelectSection(RestaurantEditCatalogSection.Surfaces);yield return Frames(8);Check(!effects.IsPlaying&&effects.HiddenRendererCount==0&&!selector.gameObject.activeSelf,"Surface mode removes the construction selector and active presentation");
        catalog.SelectSection(RestaurantEditCatalogSection.Walls);yield return Frames(8);Click(selector.Find("EffectsEnabled").GetComponent<Button>());Check(!effects.EffectsEnabled,"Native disable switch is functional");Click(selector.Find("EffectsEnabled").GetComponent<Button>());
        effects.ReplayAt(start,true);yield return Frames(4);effects.enabled=false;Check(!effects.IsPlaying&&effects.HiddenRendererCount==0,"Disabling presenter restores renderers and clears pooled visuals");effects.enabled=true;
        Check(effects.transform.Find("ConstructionGhost").GetComponentsInChildren<Collider>(true).Length==0&&effects.transform.Find("ConstructionConfirm").GetComponentsInChildren<Collider>(true).Length==0,"Presentation does not add primitive colliders");
        frameTimes.Sort();File.WriteAllText(folder+"/performance.txt","SAMPLES="+frameTimes.Count+"\nMEDIAN_MS="+frameTimes[frameTimes.Count/2]+"\nP95_MS="+frameTimes[(int)(frameTimes.Count*.95f)]+"\nMAX_MS="+frameTimes.Last()+"\nGPU="+SystemInfo.graphicsDeviceName);
        effects.Select(4);yield return Frames(2);
        Click(selector.Find("SlowPlayback").GetComponent<Button>());effects.ReplayAt(start,true);
        Check(Mathf.Abs(effects.PlaybackRate-.35f)<.0001f&&Mathf.Abs(effects.Duration*effects.PlaybackRate-effects.NormalDuration)<.0001f,
            "K2 actual UI slow control scales the short visual duration only");
        effects.StopAll();Click(selector.Find("SlowPlayback").GetComponent<Button>());
        Check(Mathf.Abs(effects.PlaybackRate-1)<.0001f,"K2 actual UI restores normal speed");
        Check(errors.Count==0,"No runtime Errors, Exceptions or Asserts");
    }
    void Queue(Vector2 position,bool down)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=position,buttons=(ushort)(down?1:0)});
    void Click(Button button)
    {
        var canvas=button.GetComponentInParent<Canvas>();var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;var r=(RectTransform)button.transform;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"Visible selector receives actual UI pointer: "+button.name);
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+name+".png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);}
}
