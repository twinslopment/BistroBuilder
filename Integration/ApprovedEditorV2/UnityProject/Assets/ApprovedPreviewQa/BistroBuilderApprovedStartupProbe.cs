using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Linq;
using BistroBuilder.UI.Iconography;

// The actual menu must appear before this opt-in test can click anything.
// No calls create a game, dismiss the opening, or enter edit mode directly.
public sealed partial class BistroBuilderApprovedStartupProbe:MonoBehaviour
{
    readonly Report report=new();string output;bool finished;float deadline;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {
        if(!Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-approved-startup-qa"))return;
        new GameObject("Approved startup QA").AddComponent<BistroBuilderApprovedStartupProbe>();
    }
    void Awake()
    {
        // This opt-in harness owns a separate preview profile. Start its
        // visual matrix at the approved 100 percent baseline.
        BistroBuilderHudAppearance.SetTextScale(1);
        // Hidden QA players still exercise real keyboard paths; focus changes
        // on the desktop must not reset or discard the queued test events.
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--bb-qa-output");
        output=i>=0?args[i+1]:Path.Combine(Application.persistentDataPath,"StartupQA");Directory.CreateDirectory(output);
        var saves=FindFirstObjectByType<BistroBuilderSaveGameService>();
        var storage=new BistroBuilderFileSaveStorage(Path.Combine(output,"Saves",Guid.NewGuid().ToString("N")),
            new BistroBuilderJsonSaveSerializer(),2,true);
        if(saves==null){Finish(false,"Missing the QA save service");return;}
        if(!saves.TrySetStorage(storage,out var error)){Finish(false,error);return;}
        deadline=Time.realtimeSinceStartup+900;Application.logMessageReceived+=Log;StartCoroutine(Run());
    }
    void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)report.errors.Add(message);}
    void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Timeout: "+report.phase);}
    IEnumerator Run()
    {
        bool personalOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-personal-qa-only");
        bool interfaceOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-interface-qa-only");
        bool dishPhotoOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-dish-photo-qa-only");
        bool neighborhoodOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-neighborhood-qa");
        report.phase="waiting for the real default menu";
        GameObject menu=null;
        while(menu==null){menu=GameObject.Find("NewGameIvoryCanvas");yield return null;}
        // Raycast assertions drive the real controls without accepting incidental
        // input from the desktop while the review build is running.
        if (EventSystem.current != null)
            foreach (var module in EventSystem.current.GetComponents<BaseInputModule>()) module.enabled = false;
        report.menuReadyRuntimeMs=Mathf.RoundToInt(Time.realtimeSinceStartup*1000);report.menuReadyUtc=DateTime.UtcNow.ToString("O");
        for(int index=0;index<3;index++)
        {
            var choice=FindButton("Choice"+index);if(choice==null){Finish(false,"Missing actual preparation choice "+index);yield break;}
            var title=choice.transform.Find("Title")?.GetComponent<TMP_Text>();report.choices.Add(title!=null?title.text:"");
        }
        report.checks.Add("Default entry displays the approved three-choice Ivory menu before any input");
        Screen.SetResolution(1600,900,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("inicio-1280.png");if(finished)yield break;
        Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("inicio-1920.png");if(finished)yield break;
        report.phase="choosing the actual Finishing Touches profile";
        if(!Click(FindButton("Choice2"),out string error)||!Click(FindButton("CreateRestaurant"),out error)){Finish(false,error);yield break;}
        var opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        while(opening==null||opening.Phase==BistroBuilderNewGamePhase.StartMenu){yield return null;opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>();}
        while(opening.IsSaveBusy||!opening.IsInitialEditModeActive)yield return null;
        report.phase="capturing the approved restaurant and Editor V2";
        yield return new WaitForSecondsRealtime(.7f);
        report.checks.Add("Actual Choice2 and CreateRestaurant buttons accepted by EventSystem raycast");
        report.checks.Add("The normal opening flow enters its approved initial Editor V2, without review flags");
        report.premisesProfile=opening.PremisesProfile.ToString();
        report.meshRenderers=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;
        yield return Capture("restaurante-editor-1920.png");if(finished)yield break;
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("restaurante-editor-1280.png");if(finished)yield break;
        if(interfaceOnly){yield return CheckInterfacePanels();if(finished)yield break;}
        else if(neighborhoodOnly){yield return CheckEditorNeighborhood();if(finished)yield break;}
        else if(!personalOnly&&!dishPhotoOnly){yield return CheckReadableEditor();if(finished)yield break;}
        report.phase="entering the normal presentation through the approved editor controls";
        if(interfaceOnly||dishPhotoOnly||neighborhoodOnly)
        {
            var action=FindButton("EditorialReturnToGame");
            if(!ManagementCheck(action?.GetComponentInChildren<TMP_Text>()?.text=="Validar y continuar",
                "Interface: the initial Editor names the approved validation action"))yield break;
            if(!PressInterface("EditorialReturnToGame"))yield break;
        }
        else
        {
            if(!Click(FindButton("EditOptions"),out error)){Finish(false,error);yield break;}
            yield return new WaitForEndOfFrame();
            if(!Click(FindButton("InitialContinue"),out error)){Finish(false,error);yield break;}
        }
        float transitionDeadline=Time.realtimeSinceStartup+8;
        while(opening.IsInitialEditModeActive&&Time.realtimeSinceStartup<transitionDeadline)yield return null;
        if(opening.IsInitialEditModeActive)
        {yield return Capture("initial-validation-blocked.png");Finish(false,"Initial validation kept the editor open: "+opening.Briefing);yield break;}
        yield return new WaitForSecondsRealtime(1.2f);
        var shell=FindFirstObjectByType<BistroBuilderUiShell>();
        var header=shell.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r=>r.name==BistroBuilderUiShell.TopBarName);
        if(header==null||!header.gameObject.activeInHierarchy){Finish(false,"Normal V21 header is not visible");yield break;}
        // Exercise the actual decorator after normal mode is visible. A build
        // that only hides duplicate icons for its first frame must fail here.
        BBIconographyRuntime.DecorateAll();yield return new WaitForSecondsRealtime(1.2f);
        if(!CheckHeader(header,out error)){Finish(false,error);yield break;}
        header.gameObject.SetActive(false);yield return null;header.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(.35f);
        if(!CheckHeader(header,out error)){Finish(false,"Same-resolution header re-enable: "+error);yield break;}
        report.checks.Add("Normal header remains exclusively V21 after repeated legacy iconography updates");
        yield return Capture("barra-normal-1280.png");if(finished)yield break;
        if(neighborhoodOnly)
        {
            yield return CheckNeighborhood();
            if(!finished)Finish(report.errors.Count==0,string.Join("\n",report.errors));
            yield break;
        }
        if(dishPhotoOnly)
        {
            string[] args=Environment.GetCommandLineArgs();
            int completeCatalogIndex=Array.IndexOf(args,"--bb-complete-catalog-slot");
            int secondBatchIndex=Array.IndexOf(args,"--bb-second-dish-batch-slot");
            int legacyIndex=Array.IndexOf(args,"--bb-cycle-legacy-slot");
            if(Array.IndexOf(args,"--bb-supplier-coverage-qa")>=0)
                yield return CheckSupplierCoverage();
            else if(completeCatalogIndex>=0 && completeCatalogIndex+1<args.Length)
                yield return CheckCompleteCatalog(args[completeCatalogIndex+1]);
            else if(secondBatchIndex>=0 && secondBatchIndex+1<args.Length)
                yield return CheckSecondDishBatch(args[secondBatchIndex+1]);
            else if(legacyIndex>=0 && legacyIndex+1<args.Length)
                yield return CheckCycleLegacySave(args[legacyIndex+1]);
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-three-day-cycle-qa"))
                yield return CheckThreeDayCycle();
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-service-pressure-qa"))
                yield return CheckServicePressure();
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-five-dishes-qa"))
                yield return CheckFiveDishesService();
            else
            {
                yield return CheckDishPhoto();
                if(!finished)yield return CheckCartaAndOpening();
            }
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(interfaceOnly)
        {
            yield return CheckInterfaceReturn();if(finished)yield break;
            yield return CheckInterfaceManagement(header);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(personalOnly)
        {
            report.phase="validating Candidatos from the normal Personal entry";
            yield return CheckPersonal(header,candidatesOnly:true);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-editor-reference-qa-only")){Finish(report.errors.Count==0,string.Join("; ",report.errors));yield break;}
        if(!CheckFreshReservationTopology())yield break;
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-management-qa-only"))
        {
            yield return CheckManagement(header);
            if(!finished)yield return CheckMenuPressure(header);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-hud-qa"))
        {
            report.phase="validating actual animated HUD controls and canonical data";
            yield return BistroBuilderAnimatedHudQa.Run(report.checks,report.errors,output);
            if(report.errors.Count>0){Finish(false,string.Join("; ",report.errors));yield break;}
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-personal-qa"))
        {
            report.phase = "opening Personal from the normal header";
            yield return CheckPersonal(header);
            if (finished) yield break;
        }
        report.phase="checking approved Carta from the real header";
        yield return CheckCarta(header);
        if (finished) yield break;
        report.phase="checking approved Economía from the real header";
        yield return CheckEconomia(header);
        if (finished) yield break;
        report.phase="checking approved Marketing from the real header";
        yield return CheckMarketing(header);
        if (finished) yield break;
        report.phase="checking approved Reputación from the real header";
        yield return CheckReputacion(header);
        if (finished) yield break;
        report.phase="checking approved Opciones from the real header";
        yield return CheckOpciones(header);
        if (finished) yield break;
        report.phase="checking approved Actividad from the real header";
        yield return CheckActividad(header);
        if (finished) yield break;
        report.phase="checking approved Inventario, Proveedores and Reservas with canonical transactions";
        yield return CheckManagement(header);
        if (finished) yield break;
        yield return CheckMenuPressure(header);
        if (finished) yield break;
        yield return CheckReadability(header);
        if (finished) yield break;
        Finish(report.errors.Count==0,string.Join("; ",report.errors));
    }
    bool CheckHeader(RectTransform header,out string error)
    {
        error="";
        if(header.GetComponentsInChildren<BBIconButton>(true).Any(b=>b.enabled&&b.gameObject.activeInHierarchy)||
            header.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="BB_Icon21B"&&t.gameObject.activeInHierarchy))
        {error="Legacy 21B icon or presenter remains in V21 header";return false;}
        int count=0;int expected=Screen.width<=1450?37:42;float maxOffset=0,minGap=float.MaxValue;
        foreach(var button in header.GetComponentsInChildren<Button>())
        {
            if(!button.name.StartsWith("BBNav_",StringComparison.Ordinal))continue;
            count++;var icon=button.transform.Find("V21IconSlot/NavIcon")?.GetComponent<Image>();var texture=icon?.sprite?.texture;
            if(texture==null||texture.width!=expected||texture.mipmapCount!=1||texture.filterMode!=FilterMode.Point)
            {error="Icon is not the native sharp sprite: "+button.name;return false;}
            if(texture.format!=TextureFormat.RGBA32&&texture.format!=TextureFormat.ARGB32&&texture.format!=TextureFormat.BGRA32)
            {error="Icon texture is compressed: "+texture.format;return false;}
            var label=button.transform.Find("V21Label") as RectTransform;
            var ic=new Vector3[4];var lc=new Vector3[4];var bc=new Vector3[4];
            icon.rectTransform.GetWorldCorners(ic);label.GetWorldCorners(lc);((RectTransform)button.transform).GetWorldCorners(bc);
            float dx=Mathf.Abs((ic[0].x+ic[2].x-lc[0].x-lc[2].x)*.5f),gap=ic[0].y-lc[1].y;
            maxOffset=Mathf.Max(maxOffset,dx);minGap=Mathf.Min(minGap,gap);
            if(dx>1||gap<3||gap>12||ic[0].x<bc[0].x||ic[2].x>bc[2].x||ic[2].y>bc[2].y||lc[0].y<bc[0].y)
            {error=button.name+": icon/text geometry dx="+dx+", gap="+gap;return false;}
            if(Mathf.Abs(ic[2].x-ic[0].x-expected)>1||Mathf.Abs(ic[2].y-ic[0].y-expected)>1)
            {error="Icon is not rendered at its native physical size: "+button.name;return false;}
        }
        if(count!=10){error="Expected exactly ten V21 buttons, got "+count;return false;}
        report.checks.Add(Screen.width+": ten centered V21 icons, max horizontal offset "+maxOffset.ToString("0.00")+"px, min text gap "+minGap.ToString("0.00")+"px, native-size uncompressed sprites");return true;
    }
    Button FindButton(string name){var matches=FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(b=>b.name==name).ToArray();return matches.FirstOrDefault(b=>VisibleForAudit(b.transform))??matches.FirstOrDefault();}
    bool Click(Selectable button,out string error)
    {
        if(button!=null){BistroBuilderPagedViewport.Reveal(button.transform);Canvas.ForceUpdateCanvases();}
        error="";if(button==null||!button.IsActive()||!button.IsInteractable()){error="Actual button unavailable: "+button?.name;return false;}
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var canvas=button.GetComponentInParent<Canvas>();
        var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject){error="Raycast blocked: "+button.name+" · "+(hits.Count==0?"no target":hits[0].gameObject.name)+" · point="+point+" · viewport="+Screen.width+"x"+Screen.height+" · rect="+rect.rect+" · scale="+rect.lossyScale;return false;}
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);return true;
    }
    IEnumerator Capture(string name,int topRows=0)
    {
        for(int attempt=0;attempt<8;attempt++)
        {
            yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();bool visible=false;
            if(texture!=null){var pixels=texture.GetPixels32();for(int i=0;i<pixels.Length;i+=137)if(pixels[i].r>35||pixels[i].g>35||pixels[i].b>35){visible=true;break;}}
            if(visible)
            {
                // Audit the same completed frame that is saved. Before
                // LateUpdate, a freshly rebuilt page still contains its
                // outgoing controls and produces false clipping findings.
                AuditReadability(name);
                if(topRows>0)
                {
                    var strip=new Texture2D(texture.width,topRows,TextureFormat.RGB24,false);
                    strip.SetPixels(texture.GetPixels(0,texture.height-topRows,texture.width,topRows));strip.Apply();
                    File.WriteAllBytes(Path.Combine(output,name),strip.EncodeToPNG());Destroy(strip);
                }
                else File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());
                Destroy(texture);report.frames.Add(name);yield break;
            }
            if(texture!=null)Destroy(texture);yield return new WaitForSecondsRealtime(.25f);
        }
        Finish(false,"No visible frame: "+name);
    }
    void Finish(bool success,string error)
    {
        if(finished)return;WriteReadabilityAudit();finished=true;report.success=success;report.error=error;Application.logMessageReceived-=Log;
        File.WriteAllText(Path.Combine(output,"startup-report.json"),JsonUtility.ToJson(report,true));
        if(!success){StartCoroutine(CaptureFailure());return;}RestoreMenuPressurePreferences();Application.Quit(0);
    }
    IEnumerator CaptureFailure(){yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();if(texture!=null){File.WriteAllBytes(Path.Combine(output,"fallo-actual.png"),texture.EncodeToPNG());Destroy(texture);}RestoreMenuPressurePreferences();Application.Quit(1);}
    [Serializable]sealed class Report{public bool success;public string error,phase,menuReadyUtc,premisesProfile,dishId;public int menuReadyRuntimeMs,meshRenderers,catalogDishes;public List<string> choices=new(),checks=new(),frames=new(),errors=new();}
}
