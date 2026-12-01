using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Copied only into the disposable preview project. Normal launches never run this driver.
public sealed class BistroBuilderTopbarPreviewProbe : MonoBehaviour
{
    private readonly Report report = new();
    private string output;
    private float deadline;
    private bool finished;
    private BistroBuilderUiShell shell;
    private RectTransform header;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(!Array.Exists(Environment.GetCommandLineArgs(),x=>x=="--bb-topbar-qa")) return;
        new GameObject("V21 optional preview probe").AddComponent<BistroBuilderTopbarPreviewProbe>();
    }
    private void Awake()
    {
        var args=Environment.GetCommandLineArgs(); int index=Array.IndexOf(args,"--bb-qa-output");
        output=index>=0&&index+1<args.Length?args[index+1]:Path.Combine(Application.persistentDataPath,"V21Evidence");
        Directory.CreateDirectory(output); deadline=Time.realtimeSinceStartup+180;
        Application.logMessageReceived += Log; StartCoroutine(Run());
    }
    private void Update() { if(!finished&&Time.realtimeSinceStartup>deadline) Finish(false,"Timed out: "+report.phase); }
    private void Log(string message,string stack,LogType type)
    { if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) report.errors.Add(message); }
    private IEnumerator Run()
    {
        report.phase="opening a real preview game";
        var opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        string error="";
        while(opening==null||!opening.ValidateConfiguration(out error)) { yield return null; opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>(); }
        if(!opening.TryCreateNewGame("Mi restaurante",BistroBuilderStartingPremisesProfile.Balanced,out error)) { Finish(false,error);yield break; }
        var saves=FindFirstObjectByType<BistroBuilderSaveGameService>();
        while(saves!=null&&saves.IsBusy) yield return null;
        if(saves?.LastResult?.Succeeded!=true || !opening.TryAcknowledgeBriefing(out error)||!opening.TryOpenFirstService(out error)||!opening.TryTransitionToNormalPlay(out error))
        {Finish(false,"Opening: "+error);yield break;}
        yield return new WaitForSecondsRealtime(.8f);
        shell=FindFirstObjectByType<BistroBuilderUiShell>();
        var view=FindFirstObjectByType<BistroBuilderV21Topbar>();
        if(shell==null||view==null) {Finish(false,"Missing actual shell/V21");yield break;}
        header=(RectTransform)view.transform.Find(BistroBuilderUiShell.TopBarName);
        Screen.SetResolution(1600,900,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.5f);
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("initial-1280.png");
        report.phase="checking all ten actual routes";
        for(int i=0;i<BistroBuilderV21Topbar.Entries.Length;i++)
        {
            string key=BistroBuilderV21Topbar.Entries[i];
            var button=header.Find("NavigationContent/BBNav_"+key)?.GetComponent<Button>();
            if(!Click(button,out error)) {Finish(false,key+": "+error);yield break;}
            yield return new WaitForSecondsRealtime(.4f);
            if(!IsOpen(key))
            {
                report.unavailable.Add(key+": "+shell.LastNavigationError);
                yield return Capture("unavailable-"+key+".png");
                continue;
            }
            report.checks.Add("Real navigation via EventSystem raycast: "+key);
        }
        var options=FindFirstObjectByType<BistroBuilderOptionsScreen>();
        var optionsClose=GameObject.Find("BB_OptionsCanvas/OptionsPanel/OptionsClose")?.GetComponent<Button>();
        if(!Click(optionsClose,out error)) {Finish(false,"Options close: "+error);yield break;}
        yield return new WaitForEndOfFrame();
        if(options.IsOpen) {Finish(false,"Options stayed open");yield break;}
        var activity=header.Find("NavigationContent/BBNav_Actividad").GetComponent<Button>();
        if(!Click(activity,out error)) {Finish(false,error);yield break;}
        yield return new WaitForEndOfFrame();
        yield return new WaitForSecondsRealtime(.35f);
        report.phase="verifying V30 repetition, reduced motion and keyboard";
        var motion=activity.GetComponent<BistroBuilderV30ButtonMotion>();
        var icon=activity.transform.Find("NavIcon");
        Vector3 rest=icon.localPosition;
        motion.Play();
        float until=Time.realtimeSinceStartup+.26f;
        bool changed=false;
        while(Time.realtimeSinceStartup<until)
        {
            yield return null;
            if(Vector3.Distance(icon.localScale,Vector3.one)>.001f) {changed=true;break;}
        }
        if(!changed) report.errors.Add("V30 did not change the icon across sampled frames");
        motion.Play();
        if(Vector3.Distance(icon.localScale,Vector3.one)>.001f || Vector3.Distance(icon.localPosition,rest)>.01f)
            report.errors.Add("V30 repeated click did not return to its initial frame");
        yield return new WaitForSecondsRealtime(.4f);
        if(Vector3.Distance(icon.localPosition,rest)>.01f || Vector3.Distance(icon.localScale,Vector3.one)>.001f)
            report.errors.Add("V30 did not restore original icon geometry");
        bool hadPref=PlayerPrefs.HasKey("BB.Options.ReducedMotion"); int prior=PlayerPrefs.GetInt("BB.Options.ReducedMotion",0);
        PlayerPrefs.SetInt("BB.Options.ReducedMotion",1); motion.Play(); yield return null;
        bool reduced=Vector3.Distance(icon.localScale,Vector3.one)<.001f;
        if(hadPref) PlayerPrefs.SetInt("BB.Options.ReducedMotion",prior);else PlayerPrefs.DeleteKey("BB.Options.ReducedMotion");
        if(!reduced) {Finish(false,"Reduced motion was ignored");yield break;}
        activity.Select(); var move=new AxisEventData(EventSystem.current){moveDir=MoveDirection.Right};
        ExecuteEvents.Execute(activity.gameObject,move,ExecuteEvents.moveHandler);
        if(EventSystem.current.currentSelectedGameObject?.name!="BBNav_Personal") {Finish(false,"Keyboard navigation did not reach Personal");yield break;}
        EventSystem.current.SetSelectedGameObject(null);
        report.checks.Add("V30: compression, repeated restart, geometry restoration and reduced motion");
        report.checks.Add("Keyboard Move Right reaches the adjacent real button");
        report.phase="capturing real frames at both resolutions";
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(1600,900,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
            Canvas.ForceUpdateCanvases();view.RefreshNow();yield return new WaitForEndOfFrame();
            if(!CheckGeometry(out error)) {Finish(false,error);yield break;}
            yield return Capture("actividad-"+width+".png");
            var finance=header.Find("NavigationContent/BBNav_Economia").GetComponent<Button>();
            if(!Click(finance,out error)) {Finish(false,error);yield break;}
            yield return new WaitForSecondsRealtime(.45f);yield return Capture("finanzas-"+width+".png");
            if(!Click(activity,out error)) {Finish(false,error);yield break;}
            yield return new WaitForSecondsRealtime(.35f);
        }
        var carta=header.Find("NavigationContent/BBNav_Carta").GetComponent<Button>();
        if(!Click(carta,out error)) {Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.3f);
        var portfolio=FindFirstObjectByType<BistroBuilderMenuPortfolioRuntimeView>(FindObjectsInactive.Include);
        var edit=portfolio.transform.Find("MenuPortfolioModal/Panel/Body/Menus/Editarcartaactiva")?.GetComponent<Button>();
        if(edit==null)
            foreach(var button in portfolio.GetComponentsInChildren<Button>(true)) if(button.name=="Editarcartaactiva") {edit=button;break;}
        if(!Click(edit,out error)) {Finish(false,"Carta editor: "+error);yield break;}
        yield return new WaitForSecondsRealtime(.5f);yield return Capture("carta-1920.png");
        Finish(report.errors.Count==0 && report.unavailable.Count==0,
            string.Join("; ",report.errors)+string.Join("; ",report.unavailable));
    }
    private bool IsOpen(string key) => key switch {
        "Actividad"=>true,
        "Personal"=>FindFirstObjectByType<BistroBuilderStaffPlayerScreen>(FindObjectsInactive.Include)?.IsVisible==true,
        "Carta"=>FindFirstObjectByType<BistroBuilderMenuPortfolioRuntimeView>(FindObjectsInactive.Include)?.IsOpen==true,
        "Inventario"=>FindFirstObjectByType<BistroBuilderInventoryWarehouseRuntimeView>(FindObjectsInactive.Include)?.IsOpen==true,
        "Proveedores"=>FindFirstObjectByType<BistroBuilderSupplierPlayerRuntimeView>(FindObjectsInactive.Include)?.IsOpen==true,
        "Reservas"=>FindFirstObjectByType<BistroBuilderReservationPlayerScreen>(FindObjectsInactive.Include)?.IsVisible==true,
        "Economia"=>FindFirstObjectByType<BistroBuilderFinanceRuntimeView>(FindObjectsInactive.Include)?.IsOpen==true,
        "Marketing"=>FindFirstObjectByType<BistroBuilderMarketingPlayerScreen>(FindObjectsInactive.Include)?.IsVisible==true,
        "Reputacion"=>FindFirstObjectByType<BistroBuilderReputationPlayerScreen>(FindObjectsInactive.Include)?.IsVisible==true,
        "Opciones"=>FindFirstObjectByType<BistroBuilderOptionsScreen>(FindObjectsInactive.Include)?.IsOpen==true,_=>false};
    private bool CheckGeometry(out string error)
    {
        var corners=new Vector3[4]; header.GetWorldCorners(corners);
        float actualHeight=Mathf.Abs(corners[1].y-corners[0].y);
        float expected=Screen.width<=1450?98:108;
        if(Mathf.Abs(actualHeight-expected)>1.5f) {error="Header height: "+actualHeight+" expected "+expected;return false;}
        float right=-1;int count=0;
        foreach(Transform child in header.Find("NavigationContent"))
        {
            var button=child.GetComponent<Button>();if(button==null||!button.gameObject.activeInHierarchy)continue;
            ((RectTransform)child).GetWorldCorners(corners);
            if(corners[0].x<right-.5f || corners[2].x>Screen.width+.5f) {error="Overlapping/outside topbar entry: "+child.name;return false;}
            right=corners[2].x;count++;
        }
        if(count!=10) {error="Expected ten topbar buttons, got "+count;return false;}
        report.checks.Add(Screen.width+": ten non-overlapping entries, header "+actualHeight+"px");error="";return true;
    }
    private IEnumerator Capture(string file)
    {
        for(int attempt=0;attempt<8;attempt++)
        {
            yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();
            bool visible=false;
            if(texture!=null) {var pixels=texture.GetPixels32();for(int i=0;i<pixels.Length;i+=137)if(pixels[i].r>30||pixels[i].g>30||pixels[i].b>30){visible=true;break;}}
            if(visible){File.WriteAllBytes(Path.Combine(output,file),texture.EncodeToPNG());Destroy(texture);report.frames.Add(file);yield break;}
            if(texture!=null)Destroy(texture);yield return new WaitForSecondsRealtime(.25f);
        }
        if(!file.StartsWith("initial-",StringComparison.Ordinal)) Finish(false,"Empty backbuffer: "+file);
    }
    private bool Click(Button button,out string error)
    {
        error="";if(button==null||!button.IsActive()||!button.IsInteractable()){error="Button unavailable: "+button?.name;return false;}
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var canvas=button.GetComponentInParent<Canvas>();
        var position=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=position,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject){error="Raycast blocked: "+button.name+" by "+(hits.Count>0?hits[0].gameObject.name:"none");return false;}
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
        return true;
    }
    private void Finish(bool success,string error)
    {
        if(finished)return;finished=true;report.success=success;report.error=error;
        Application.logMessageReceived-=Log;
        File.WriteAllText(Path.Combine(output,"topbar-player-report.json"),JsonUtility.ToJson(report,true));
        Application.Quit(success?0:1);
    }
    [Serializable] private sealed class Report {
        public bool success;public string phase,error;public List<string> checks=new(),frames=new(),errors=new(),unavailable=new();
    }
}
