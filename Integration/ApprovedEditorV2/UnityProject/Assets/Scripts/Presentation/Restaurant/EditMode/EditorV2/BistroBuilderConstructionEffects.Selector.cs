using System.Collections.Generic;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BistroBuilder.CameraSystem;
using static BistroBuilderWorkshopUI;

public sealed partial class BistroBuilderConstructionEffects
{
    RectTransform dock; TMP_Text effectTitle,effectHint;Button toggle,qualityChoice,slowChoice;readonly List<Button> choices=new List<Button>();
    RestaurantArchitectureCatalogPanel workshop;RestaurantEditModeService editing;
    BistroBuilderCameraNavigationState savedCamera;bool hasSavedCamera;
    bool selectorOpen = System.Environment.GetCommandLineArgs().Any(a => a == "-bb-construction-effects" ||
        a == "-bb-construction-effects-qa" || a == "-bb-effects-cinematic-qa" ||
        a == "-bb-effects-reference-qa" || a == "-bb-effects-k2-preview");
    bool wasInWorkshop;

    public void ToggleSelector()
    {
        selectorOpen = !selectorOpen;
        RefreshVisibility();
    }
    void BuildSelector()
    {
        workshop = FindFirstObjectByType<RestaurantArchitectureCatalogPanel>(FindObjectsInactive.Include);
        editing = FindFirstObjectByType<RestaurantEditModeService>();
        var catalog = workshop != null ? workshop.GetComponent<RestaurantPlaceableCatalogPanel>() : null;
        var canvas = catalog != null ? catalog.GetComponentInParent<Canvas>(true) : null;
        if (canvas == null) return;

        dock = Node("BB_ConstructionEffectsSelector", canvas.rootCanvas.transform);
        dock.gameObject.SetActive(false);
        dock.gameObject.AddComponent<BistroBuilderEditChromeSurface>();
        dock.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        BistroBuilderEditorEditorialView.Layer(dock, 216);
        Surface(dock);
        dock.anchorMin=dock.anchorMax=dock.pivot=new Vector2(1,1);dock.anchoredPosition=new Vector2(-18,-94);dock.sizeDelta=new Vector2(316,330);
        var title=Text("Title",dock,"EFECTOS DE CONSTRUCCIÓN",13,true);At(title.rectTransform,13,9,270,23);title.characterSpacing=1.4f;
        for(int i=0;i<Styles.Length;i++){int index=i;var b=Button("Effect_"+Styles[i].Code,dock,(i==4?"K2":Styles[i].Code)+" · "+Short(i),()=>Select(index));At((RectTransform)b.transform,12+(i%3)*99,37+(i/3)*34,94,30);choices.Add(b);}
        effectTitle=Text("Current",dock,"",16,true);At(effectTitle.rectTransform,13,109,289,24);
        effectHint=Text("Hint",dock,"",10);At(effectHint.rectTransform,13,136,289,30);effectHint.color=Muted;
        var wall=Button("ReplayWall",dock,"Probar muro",()=>Replay(false));At((RectTransform)wall.transform,12,174,94,29);
        var room=Button("ReplayRoom",dock,"Habitación",()=>Replay(true));At((RectTransform)room.transform,111,174,108,29);
        toggle=Button("EffectsEnabled",dock,"",ToggleEffects);At((RectTransform)toggle.transform,224,174,80,29);
        var restore=Button("RestoreCamera",dock,"Volver a la vista general",RestoreCamera);At((RectTransform)restore.transform,12,209,292,27);
        qualityChoice=Button("Quality",dock,"",()=>SetQuality(Quality==BistroBuilderConstructionEffectsQuality.Ultra?BistroBuilderConstructionEffectsQuality.Optimized:BistroBuilderConstructionEffectsQuality.Ultra));At((RectTransform)qualityChoice.transform,12,242,292,28);
        slowChoice=Button("SlowPlayback",dock,"",ToggleSlowPlayback);At((RectTransform)slowChoice.transform,12,276,292,27);
        var note=Text("DemoNote",dock,"Las pruebas no construyen ni gastan dinero.",9);At(note.rectTransform,13,310,289,15);note.color=Muted;
        RefreshSelector();
    }
    static string Short(int index)=>new[]{"Luz","Flotante","Pliegue","Estratos","Láminas","Molde"}[index];
    void RefreshSelector()
    {
        for (int i = 0; i < choices.Count; i++)
            SetSelectorState(choices[i], EffectsEnabled && i == SelectedIndex);
        if(effectTitle!=null)effectTitle.text=(SelectedIndex==4?"K2":Styles[SelectedIndex].Code)+" · "+Styles[SelectedIndex].Name;
        if(effectHint!=null)effectHint.text=Styles[SelectedIndex].Hint;
        if (toggle != null)
        {
            var label = SetSelectorState(toggle, EffectsEnabled);
            label.text = EffectsEnabled ? "Activado" : "Desactivado";
        }
        if (slowChoice != null)
        {
            bool slow = PlaybackRate < 1;
            var label = SetSelectorState(slowChoice, slow);
            label.text = slow ? "Velocidad · Lenta (×0,35)" : "Velocidad · Normal";
        }
        if(qualityChoice!=null)qualityChoice.GetComponentInChildren<TMP_Text>(true).text=Quality==BistroBuilderConstructionEffectsQuality.Ultra?"Calidad · Ultra":"Calidad · Optimizada";
    }

    static TMP_Text SetSelectorState(Button button, bool selected)
    {
        State(button, selected);
        var label = button.GetComponentInChildren<TMP_Text>(true);
        label.color = selected ? BistroBuilderEditorEditorialArt.Paper : BistroBuilderEditorEditorialArt.Ink;
        label.font = selected ? BistroBuilderEditorEditorialArt.Strong : BistroBuilderEditorEditorialArt.Body;
        return label;
    }
    void RefreshVisibility()
    {
        if (dock == null && tool != null && Ready && tool.Mode != BistroBuilderConstructionRuntimeMode.Furniture)
            BuildSelector();

        bool inWorkshop = tool != null && tool.isActiveAndEnabled && editing != null &&
            editing.IsEditModeActive && workshop != null && workshop.IsVisible && !workshop.IsSurfaces;
        if (wasInWorkshop && !inWorkshop) StopAll();
        wasInWorkshop = inWorkshop;

        var panelGroup = inWorkshop ? workshop.PanelRoot.GetComponent<CanvasGroup>() : null;
        bool visible = inWorkshop && selectorOpen && (panelGroup == null || panelGroup.alpha > 0);
        if (dock != null && dock.gameObject.activeSelf != visible) dock.gameObject.SetActive(visible);
    }
    public void Replay(bool room)
    {
        tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
        var camera=tool.InteractionCamera;var ray=camera.ScreenPointToRay(new Vector3(Screen.width*.62f,Screen.height*.48f,0));
        var plane=new Plane(Vector3.up,Vector3.zero);if(!plane.Raycast(ray,out float distance))return;
        Vector3 target=ray.GetPoint(distance);Vector2 best=new Vector2(target.x-1.5f,target.z-1.25f);float score=float.PositiveInfinity;
        var registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var furniture=registry==null?System.Array.Empty<Renderer>():registry.RegisteredPlaceables.Where(p=>p!=null).SelectMany(p=>p.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
        float width=room?4.2f:4.6f,depth=room?3.4f:.3f;
        for(int x=-10;x<=10;x++)for(int z=-10;z<=10;z++)
        {
            var bounds=new Bounds(new Vector3(x+width/2,tool.WallHeight/2,z+depth/2),new Vector3(width+.2f,tool.WallHeight,depth+.2f));if(furniture.Any(r=>r.bounds.Intersects(bounds)))continue;
            var a=camera.WorldToScreenPoint(new Vector3(x,0,z));var b=camera.WorldToScreenPoint(new Vector3(x+width,0,z+depth));
            if(a.z<=0||b.z<=0||a.x<Screen.width*.34f||b.x<Screen.width*.34f||a.x>Screen.width*.82f||b.x>Screen.width*.82f||a.y<Screen.height*.20f||b.y<Screen.height*.20f||a.y>Screen.height*.73f||b.y>Screen.height*.73f)continue;
            float candidate=Vector3.SqrMagnitude(bounds.center-target);if(candidate<score){score=candidate;best=new Vector2(x,z);}
        }
        ReplayAt(best,room);if(!room&&best.y>0)confirmation[0]=new WallPose(default,best,best+new Vector2(4.6f,0));FocusDemo(best,room);
    }
    public void ReplayAt(Vector2 start,bool room)
    {
        if(!EffectsEnabled)ToggleEffects();StopAll();
        if(room)ConstructionGeometry.TryRectangle(start,start+new Vector2(4.2f,3.4f),.2f,confirmation,out _);
        else confirmation.Add(new WallPose(default,start+new Vector2(4.6f,0),start));
        confirmedPathLength=0;for(int i=0;i<confirmation.Count;i++)confirmedPathLength+=confirmation[i].Length;
        height=tool.WallHeight;thickness=tool.WallThickness;started=Time.unscaledTime;demo=true;demoDelay=SelectedIndex==4?.40f:.72f;
        if(SelectedIndex==2){CacheClearance();PrepareHinges(confirmation,height,thickness,confirmHinges);}
    }
    void FocusDemo(Vector2 start,bool room)
    {
        var controller=tool.InteractionCamera.GetComponent<BistroBuilderProfessionalCameraController>();if(controller==null)return;
        if(!hasSavedCamera){savedCamera=controller.CurrentState;hasSavedCamera=true;}
        float yaw=start.y<=0?158:-22;var rotation=Quaternion.Euler(0,yaw,0);Vector3 centre=new Vector3(start.x+(room?2.1f:2.3f),.95f,start.y+(room?1.7f:0));
        controller.SetTargetState(new BistroBuilderCameraNavigationState(centre-rotation*Vector3.right*1.15f,yaw,40,room?12.0f:10.8f),false);
    }
    void RestoreCamera()
    {
        if(!hasSavedCamera)return;var controller=tool.InteractionCamera.GetComponent<BistroBuilderProfessionalCameraController>();
        if(controller!=null)controller.SetTargetState(savedCamera,false);hasSavedCamera=false;
    }}
