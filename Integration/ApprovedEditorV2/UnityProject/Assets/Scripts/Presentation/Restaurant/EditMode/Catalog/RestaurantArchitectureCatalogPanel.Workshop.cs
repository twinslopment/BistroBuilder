using System;
using System.Globalization;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BistroBuilderWorkshopUI;

public sealed partial class RestaurantArchitectureCatalogPanel
{
    // Finishes are paged inside their own section (one row per page) so the grid always
    // starts on the first page of the panel and grows by pages as more finishes are published.
    const int FinishesPerPage=4;
    int finishPage;
    readonly System.Collections.Generic.List<BistroBuilderSurfaceLibrary.Finish> finishButtonFinishes=new System.Collections.Generic.List<BistroBuilderSurfaceLibrary.Finish>();
    public void OpenSection(RestaurantEditCatalogSection value)
    {
        section=value;closed=false;notice=null;previewKey=null;roomKey=null;observedRevision=-2;observedSession=null;lastSelectedRoom=null;surfacePreviewAllowed=true;stageKey=null;lastSurfaceRefreshKey=null;nextCostRefresh=0;
        if(tool==null)tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        tool?.ClearWorkshopSurfacePreview();tool?.ClearSurfacePreview();
        if(left==null || !RestaurantEditCatalogSections.IsArchitecture(value))return;
        title.text=IsSurfaces?"Superficies":"Construir";
        traceBody.parent.gameObject.SetActive(!IsSurfaces);spaceBody.parent.gameObject.SetActive(!IsSurfaces);settingsBody.parent.gameObject.SetActive(!IsSurfaces);
        finishBody.parent.gameObject.SetActive(IsSurfaces);destinationBody.parent.gameObject.SetActive(IsSurfaces);detailBody.parent.gameObject.SetActive(IsSurfaces);
        RebuildTools();
        if (IsSurfaces)
        {
            destinationOpen = true;
            destinationBody.gameObject.SetActive(true);
            tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
            SelectSurfaceRole(roleIndex);
        }
        else SelectById("wall-interior");
        scroll.verticalNormalizedPosition=1;nextRefresh=0;
    }
    void RebuildTools()
    {
        foreach(Transform child in toolsRow){child.gameObject.SetActive(false);Destroy(child.gameObject);}toolButtons.Clear();
        if(!IsSurfaces)
        {
            var artwork=BistroBuilderWorkshopAArtwork.Load();
            if(artwork==null||artwork.approved==null||artwork.tiles==null||artwork.tiles.Length!=WallEntries.Length)
                throw new InvalidOperationException("No se ha publicado el arte A aprobado del taller.");
            float height=artwork.HeightForWidth(460);Height(toolsRow,height);
            for(int i=0;i<WallEntries.Length;i++)
            {
                int index=i;var button=Button("Tool_"+WallEntries[i].Id,toolsRow,WallEntries[i].Name,()=>SelectById(WallEntries[index].Id));
                var uv=artwork.tiles[i];float x=(uv.x-artwork.toolbarUv.x)/artwork.toolbarUv.width*460;
                At((RectTransform)button.transform,x,0,uv.width/artwork.toolbarUv.width*460,height);
                button.transform.Find("VectorRelief").gameObject.SetActive(false);
                button.transform.Find("Label").gameObject.SetActive(false);
                var art=Node("ApprovedArtwork",button.transform);Fill(art);var image=art.gameObject.AddComponent<BistroBuilderWorkshopATile>();image.Configure(artwork,i);button.targetGraphic=image;
                var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.selectedColor=Color.white;colors.pressedColor=new Color(.92f,.92f,.92f,1);colors.fadeDuration=.065f;button.colors=colors;
                toolButtons.Add(button);
            }
            return;
        }
        Height(toolsRow,60);
        int count=IsSurfaces?5:WallEntries.Length;float width=(460-(count-1)*5)/(float)count;
        for(int i=0;i<count;i++)
        {
            int index=i;string name=IsSurfaces?RoleLabels[i]:WallEntries[i].Name;
            var button=Button(IsSurfaces?"Role_"+Roles[i]:"Tool_"+WallEntries[i].Id,toolsRow,name,()=>{if(IsSurfaces)SelectSurfaceRole(index);else SelectById(WallEntries[index].Id);});
            At((RectTransform)button.transform,i*(width+5),0,width,59);
            var label=button.GetComponentInChildren<TMP_Text>();Fill(label.rectTransform,3,3,3,39);label.fontSize=11.5f;label.textWrappingMode=TextWrappingModes.NoWrap;label.alignment=TextAlignmentOptions.Center;
            var icon=Node("ArchitecturalIcon",button.transform);At(icon,(width-36)*.5f,2,36,36);var vector=icon.gameObject.AddComponent<BistroBuilderWorkshopIcon>();vector.raycastTarget=false;
            vector.glyph=IsSurfaces?new[]{BistroBuilderWorkshopGlyph.Floor,BistroBuilderWorkshopGlyph.Wall,BistroBuilderWorkshopGlyph.Ceiling,BistroBuilderWorkshopGlyph.Skirting,BistroBuilderWorkshopGlyph.Exterior}[i]:(BistroBuilderWorkshopGlyph)i;
            toolButtons.Add(button);
        }
    }
    public void SelectById(string id)
    {
        selected=Array.Find(WallEntries,e=>e.Id==id);if(selected==null)return;
        tool.ClearWorkshopSurfacePreview();tool.ConfigureWallFromInterface(selected.Height,selected.Thickness);
        if(selected.Length>0)tool.ConfigureModule(selected.Length,tool.ModuleAngle);
        if(selected.Mode==BistroBuilderConstructionRuntimeMode.Room)tool.SetRoomZone(tool.ZoneDefinitionId);else tool.SetMode(selected.Mode);
        notice=null;stageKey=null;nextRefresh=nextCostRefresh=0;
    }
    public void SelectSurfaceRole(int index)
    {
        roleIndex=Mathf.Clamp(index,0,catalog.ContextRoomId.IsValid ? Roles.Length-2 : Roles.Length-1);notice=null;previewKey=null;stageKey=null;roomKey=null;surfacePreviewAllowed=true;
        AcknowledgeRevision();
        RefreshFinishChoices(true);
        nextRefresh=nextCostRefresh=0;
    }
    private string finishContext;
    private void RefreshFinishChoices(bool force = false)
    {
        var zone = roleIndex != 4 && tool.SelectedKind == EntityKind.Room ? tool.WorkshopRoomZone(tool.SelectedId) : string.Empty;
        string context = Roles[roleIndex] + "|" + zone;
        if (!force && finishContext == context) return;
        finishContext = context;
        var use = BistroBuilderRoomUses.FromZone(zone);
        visibleFinishes.Clear();
        if (library != null) visibleFinishes.AddRange(library.ForRole(Roles[roleIndex]).Where(finish => finish.SupportsRoom(use)));
        if (!visibleFinishes.Contains(selectedFinish) || force) selectedFinish = visibleFinishes.FirstOrDefault();
        finishPage = 0;
        RebuildFinishes();
    }

    public void SelectFinish(string id)
    {var finish=visibleFinishes.Find(f=>f.id==id);if(finish==null)return;selectedFinish=finish;surfacePreviewAllowed=true;AcknowledgeRevision();notice=null;previewKey=null;stageKey=null;nextRefresh=nextCostRefresh=0;}
    void AcknowledgeRevision(){observedRevision=tool.DraftRevision;observedSession=string.IsNullOrEmpty(tool.WorkshopSessionId)?null:tool.WorkshopSessionId;}
    void RebuildFinishes()
    {
        foreach(Transform child in finishBody){child.gameObject.SetActive(false);Destroy(child.gameObject);}finishButtons.Clear();finishButtonFinishes.Clear();
        if(visibleFinishes.Count==0){var empty=Text("Empty",finishBody,"No hay acabados publicados para este destino.",12);Height(empty.rectTransform,45);return;}
        int pages=FinishPageCount();finishPage=Mathf.Clamp(finishPage,0,pages-1);int first=finishPage*FinishesPerPage;
        var row=Node("Samples_"+first,finishBody);Height(row,98);
        for(int col=0;col<FinishesPerPage && first+col<visibleFinishes.Count;col++)
        {
            var finish=visibleFinishes[first+col];var b=Button("Finish_"+finish.id,row,"",()=>SelectFinish(finish.id));At((RectTransform)b.transform,col*110,0,103,95);
            var sample=Node("Sample",b.transform);At(sample,4,4,95,59);var image=sample.gameObject.AddComponent<Image>();image.sprite=finish.swatch;image.raycastTarget=false;
            var name=Text("Name",b.transform,finish.label,11.5f,true);At(name.rectTransform,2,63,99,18);name.alignment=TextAlignmentOptions.Center;name.textWrappingMode=TextWrappingModes.NoWrap;
            var price=Text("Price",b.transform,UnitPrice(finish.id),10);At(price.rectTransform,2,80,99,15);price.alignment=TextAlignmentOptions.Center;
            finishButtons.Add(b);finishButtonFinishes.Add(finish);
            State(b,finish==selectedFinish);
        }
        if(pages<=1)return;
        var nav=Node("FinishPages",finishBody);Height(nav,30);
        var previousPage=Button("FinishPagePrevious",nav,"<",()=>ShowFinishPage(finishPage-1));At((RectTransform)previousPage.transform,0,2,44,26);previousPage.interactable=finishPage>0;
        var label=Text("FinishPageLabel",nav,"Acabados "+(finishPage+1)+" de "+pages,11);At(label.rectTransform,50,2,333,26);label.alignment=TextAlignmentOptions.Center;label.color=Muted;
        var nextPage=Button("FinishPageNext",nav,">",()=>ShowFinishPage(finishPage+1));At((RectTransform)nextPage.transform,389,2,44,26);nextPage.interactable=finishPage<pages-1;
    }
    int FinishPageCount()=>Mathf.Max(1,(visibleFinishes.Count+FinishesPerPage-1)/FinishesPerPage);
    void ShowFinishPage(int value)
    {
        int target=Mathf.Clamp(value,0,FinishPageCount()-1);if(target==finishPage)return;
        finishPage=target;RebuildFinishes();lastSurfaceRefreshKey=null;nextRefresh=0;
    }
    void RevealFinish(BistroBuilderSurfaceLibrary.Finish finish)
    {
        int index=finish!=null?visibleFinishes.IndexOf(finish):-1;if(index<0)return;
        int target=index/FinishesPerPage;if(target==finishPage && finishButtonFinishes.Contains(finish))return;
        finishPage=target;RebuildFinishes();
    }
    static string UnitPrice(string id)
    {
        var tariffs=Resources.Load<BistroBuilderEditFinanceTariffTable>("BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");
        if(tariffs!=null)foreach(var rate in tariffs.Rates)if(rate.definitionId==id)return BistroBuilderFinanceUiFormat.Money(rate.addedSignedCentsPerUnit)+(rate.unit==BistroBuilderEditFinanceRateUnit.Length?"/m":"/m²");
        return "Tarifa no disponible";
    }
    void RebuildRooms()
    {
        if(destinationBody==null || tool==null)return;
        foreach(Transform child in destinationBody){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        var rooms=tool.WorkshopRooms();
        if (roleIndex != 4)
        {
            var instructions = Text("RoomDestinationHint", destinationBody,
                "Elige una habitación aquí o pulsa su suelo en la escena.", 12);
            Height(instructions.rectTransform, 30);
            instructions.color = Muted;
        }
        if(roleIndex==4){var hint=Text("Perimeter",destinationBody,"Caras exteriores del perímetro del local. Se respetan sus puertas y ventanas.",12);Height(hint.rectTransform,40);}
        else
        {
            if (!catalog.ContextRoomId.IsValid)
            {
                var all=Button("PremisesDestination",destinationBody,BaseDestination()+" · "+tool.WorkshopPremisesArea().ToString("0.##")+" m²",()=>{tool.ClearArchitectureSelection();surfacePreviewAllowed=true;notice=null;previewKey=null;roomKey=null;nextRefresh=0;});Height((RectTransform)all.transform,29);State(all,tool.SelectedKind!=EntityKind.Room);
                var hint=Text("BaseHint",destinationBody,"El acabado base del local conserva los acabados propios de cada habitación.",10);Height(hint.rectTransform,30);hint.color=Muted;
            }
        }
        for(int i=0;roleIndex!=4 && i<rooms.Count;i++)
        {
            var room=rooms[i];var id=room.room.roomId;int index=i;
            if (catalog.ContextRoomId.IsValid && catalog.ContextRoomId != id) continue;
            var b=Button("Room_"+id.Value,destinationBody,RoomLabel(room,index),()=>{tool.TrySelectArchitecture(EntityKind.Room,id,out var error);surfacePreviewAllowed=true;notice=error;previewKey=null;nextRefresh=0;});Height((RectTransform)b.transform,29);State(b,tool.SelectedKind==EntityKind.Room&&tool.SelectedId==id);
        }
        string applyLabel = roleIndex != 4 && tool.SelectedKind == EntityKind.Room
            ? "Preparar acabado de esta habitación" : "Preparar acabado del local";
        prepareButton=Button("PrepareFinish",destinationBody,applyLabel,()=>{if(selectedFinish!=null){tool.ClearWorkshopSurfacePreview();tool.TryApplyWorkshopSurface(Roles[roleIndex],selectedFinish.id,out var error);notice=string.IsNullOrEmpty(error)?"Acabado preparado en el borrador.":error;previewKey=null;nextRefresh=0;}},true);Height((RectTransform)prepareButton.transform,30);prepareButton.interactable=surfaceValid&&surfacePreviewAllowed;
    }
    string RoomLabel(BistroBuilderRoomProjection room,int index)
    {
        string name = BistroBuilderRoomUses.Label(tool.WorkshopRoomZone(room.room.roomId));
        if (string.IsNullOrEmpty(name)) name = "Habitación " + (index + 1);
        return name + " · " + room.area.ToString("0.##", CultureInfo.CurrentCulture) + " m²";
    }
    string BaseDestination()=>roleIndex==0?"Suelo base del local":roleIndex==2?"Techo del local":roleIndex==4?"Fachada del local":"Perímetro del local";
    string SurfaceMeasure(float area)=>(roleIndex==3?area/(selectedFinish?.SkirtingHeight ?? BistroBuilderSurfaceFinishPatchRecord.DefaultSkirtingHeight):area).ToString("0.##",CultureInfo.CurrentCulture)+(roleIndex==3?" m":" m²");
    void ChangeMeasures()
    {
        if(refreshing || tool==null)return;
        if(!Number(heightField.text,out float h)||!Number(thicknessField.text,out float t)||!Number(lengthField.text,out float length))notice="Introduce una medida válida.";
        else if(!tool.TryConfigureWorkshopWall(h*.01f,t*.01f,length,out var error))notice=error;
        else notice=null;
        stageKey=null;nextRefresh=nextCostRefresh=0;
    }
    static bool Number(string value,out float number)=>float.TryParse(value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out number)&&!float.IsNaN(number)&&!float.IsInfinity(number);
    void Apply()
    {
        notice=null;tool.ClearWorkshopSurfacePreview();
        if(IsSurfaces && surfacePreviewAllowed && selectedFinish!=null && surfaceValid && !tool.TryApplyWorkshopSurface(Roles[roleIndex],selectedFinish.id,out notice)){nextRefresh=0;return;}
        if(!tool.TryCommitDraft(out var error))notice=error;else notice="Reforma aplicada.";
        surfacePreviewAllowed=false;observedSession=null;observedRevision=-2;previewKey=null;roomKey=null;nextRefresh=0;
    }
    void Discard()
    {tool.ClearWorkshopSurfacePreview();if(!tool.TryCancelDraft(out var error))notice=error;else notice="Cambios descartados.";surfacePreviewAllowed=false;observedSession=null;observedRevision=-2;previewKey=null;roomKey=null;nextRefresh=0;}
    void LateUpdate()
    {
        RefreshRoomPurposeDialog();
        RefreshRoomContext();
        if(left==null)return;BistroBuilderEditorV2ReferenceLayout.Panel(left,false,510);
        bool visible=catalog!=null && RestaurantEditCatalogSections.IsArchitecture(catalog.CurrentSection) && mode!=null && mode.IsEditModeActive && (shell==null || !shell.HasManagementScreenOpen) && !closed;
        if(left.gameObject.activeSelf!=visible){left.gameObject.SetActive(visible);if(!visible){tool?.ClearWorkshopSurfacePreview();tool?.ClearSurfacePreview();}}
        if(!visible || tool==null || Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.16f;
        refreshing=true;
        try {if(IsSurfaces)RefreshSurfaces();else RefreshConstruction();
            if(Time.unscaledTime>=nextCostRefresh || quotedRevision!=tool.DraftRevision){nextCostRefresh=Time.unscaledTime+.35f;quotedRevision=tool.DraftRevision;RefreshCost();}
            foreach(var group in new[]{traceBody,spaceBody,settingsBody,finishBody,destinationBody,detailBody})group.parent.Find("Toggle/Arrow").localRotation=Quaternion.Euler(0,0,group.gameObject.activeSelf?180:0);}
        finally {refreshing=false;}
    }
    void RefreshConstruction()
    {
        RefreshDoorVariants();
        var wall=tool.Mode==BistroBuilderConstructionRuntimeMode.Select?tool.WorkshopSelectedWall():null;
        float h=wall!=null?wall.height:tool.WallHeight,t=wall!=null?wall.thickness:tool.WallThickness,length=wall!=null?wall.Length:tool.ModuleLength;
        Set(heightField,h*100);Set(thicknessField,t*100);Set(lengthField,length);
        bool opening=tool.Mode==BistroBuilderConstructionRuntimeMode.Door||tool.Mode==BistroBuilderConstructionRuntimeMode.Window||tool.SelectedKind==EntityKind.Opening;
        heightField.transform.parent.gameObject.SetActive(!opening);thicknessField.transform.parent.gameObject.SetActive(!opening);lengthField.transform.parent.gameObject.SetActive(tool.Mode==BistroBuilderConstructionRuntimeMode.WallModule||wall!=null);
        traceBody.Find("OpeningActions").gameObject.SetActive(tool.SelectedKind==EntityKind.Opening);
        traceBody.Find("SelectionActions/Copy").GetComponent<Button>().interactable=tool.SelectedKind==EntityKind.Wall||tool.SelectedKind==EntityKind.Opening;
        traceBody.Find("SelectionActions/Remove").GetComponent<Button>().interactable=tool.SelectedKind==EntityKind.Wall||tool.SelectedKind==EntityKind.Opening;
        bool drawingRoom=tool.Mode==BistroBuilderConstructionRuntimeMode.Room;
        helper.text=drawingRoom?"Marca dos esquinas. Al cerrar la habitación, elige Cocina, Baño Hombres o Baño Mujeres.":opening?"Haz clic sobre una pared. Editar en escena permite seleccionar el hueco.":tool.Mode==BistroBuilderConstructionRuntimeMode.Select?"Selecciona una pared o un hueco en el restaurante.":tool.Mode==BistroBuilderConstructionRuntimeMode.WallModule?"Haz clic para colocar el módulo; puedes girarlo 90°.":"Marca el inicio y arrastra para trazar la pared.";
        Height(helper.rectTransform,opening||drawingRoom?37:28);
        gridButton.GetComponentInChildren<TMP_Text>().text=tool.WorkshopGridEnabled?"Activado":"Desactivado";State(gridButton,tool.WorkshopGridEnabled);
        for(int i=0;i<stepButtons.Count;i++)State(stepButtons[i],Mathf.Approximately(tool.WorkshopGridSize,new[]{.05f,.1f,.25f,.5f}[i]));
        rotateButton.interactable=tool.CanRotateArchitecture;
        for(int i=0;i<toolButtons.Count;i++)State(toolButtons[i],selected==WallEntries[i]&&tool.Mode==selected.Mode);
        string[] zones={"zone.dining","zone.kitchen","zone.bathroom","zone.bar","zone.terrace"};for(int i=0;i<zoneButtons.Count;i++)State(zoneButtons[i],tool.ZoneDefinitionId==zones[i]);
        string id=selected!=null?selected.Id:"wall-interior";
        string key=id+"|"+h+"|"+length;if(stageKey!=key){stageImage.sprite=BistroBuilderWorkshopStage.Get(id,"",null,h,tool.Mode==BistroBuilderConstructionRuntimeMode.WallModule||wall!=null?length:4);stageKey=key;}
        stageCaption.text=tool.Mode==BistroBuilderConstructionRuntimeMode.Select?"Edición de arquitectura":selected!=null?selected.Id=="wall-interior"?"Pared continua":selected.Name:"Construir";
        statusText.text=!string.IsNullOrWhiteSpace(notice)?notice:tool.StatusMessage;
        stateBackground.color=tool.IsPreviewBlocked?new Color32(248,222,194,255):new Color32(225,232,201,255);
        State(selectButton,tool.Mode==BistroBuilderConstructionRuntimeMode.Select);
    }
    void RefreshSurfaces()
    {
        RefreshFinishChoices();
        string refreshKey=SurfaceRefreshKey();
        if(lastSurfaceRefreshKey==refreshKey)return;
        for(int i=0;i<toolButtons.Count;i++)
        {
            State(toolButtons[i],i==roleIndex);
            toolButtons[i].interactable = i != 4 || !catalog.ContextRoomId.IsValid;
        }
        string error="No hay acabados publicados.";float area=0;long cents=0;
        BistroBuilderSurfaceFinishPatchRecord candidate=null;
        surfaceValid=selectedFinish!=null && tool.TryGetWorkshopSurface(Roles[roleIndex],selectedFinish.id,out candidate,out area,out cents,out error);
        string selectedRoomId=tool.SelectedKind==EntityKind.Room?tool.SelectedId.Value:"";
        if(selectedRoomId.Length>0 && selectedRoomId!=lastSelectedRoom){surfacePreviewAllowed=true;AcknowledgeRevision();}
        lastSelectedRoom=selectedRoomId;
        if(observedSession!=null && (observedSession!=tool.WorkshopSessionId || observedRevision!=tool.DraftRevision) && candidate!=null)
        {
            var runtime=FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
            var actual=runtime!=null && runtime.HasSession?runtime.Session.Draft.surfaces.Find(p=>p.surfacePatchId==candidate.surfacePatchId):null;
            var actualFinish=actual!=null?library.Find(actual.finishDefinitionId):null;
            selectedFinish=actualFinish!=null && visibleFinishes.Contains(actualFinish)?actualFinish:visibleFinishes.FirstOrDefault();
            RevealFinish(selectedFinish);
            surfacePreviewAllowed=false;stageKey=null;previewKey=null;
            if(selectedFinish!=null)surfaceValid=tool.TryGetWorkshopSurface(Roles[roleIndex],selectedFinish.id,out candidate,out area,out cents,out error);
        }
        for(int i=0;i<finishButtons.Count;i++)State(finishButtons[i],finishButtonFinishes[i]==selectedFinish);
        var rooms=tool.WorkshopRooms();int selectedIndex=rooms.FindIndex(r=>r.room.roomId==tool.SelectedId&&tool.SelectedKind==EntityKind.Room);
        destinationHeader.text=roleIndex==4?"Destino · Fachada del local":selectedIndex>=0?"Destino · "+RoomLabel(rooms[selectedIndex],selectedIndex):"Destino · "+BaseDestination();destinationHeader.fontSize=15;
        string currentRooms=string.Join("|",rooms.Select(r=>r.room.roomId.Value+":"+r.area+":"+tool.WorkshopRoomZone(r.room.roomId)))+"|"+tool.SelectedId.Value;
        if(roomKey!=currentRooms){roomKey=currentRooms;RebuildRooms();}
        if(prepareButton!=null)prepareButton.interactable=surfaceValid&&surfacePreviewAllowed;
        string key=tool.WorkshopSessionId+"|"+tool.DraftRevision+"|"+tool.SelectedId.Value+"|"+SelectedSurfaceRole+"|"+SelectedFinishId+"|"+surfacePreviewAllowed;
        if(previewKey!=key){if(surfaceValid && surfacePreviewAllowed)tool.TryPreviewWorkshopSurface(SelectedSurfaceRole,SelectedFinishId,out _);else tool.ClearWorkshopSurfacePreview();previewKey=key;nextCostRefresh=0;}
        if(selectedFinish!=null)
        {
            if(stageKey!=SelectedSurfaceRole+SelectedFinishId){stageImage.sprite=BistroBuilderWorkshopStage.Get("wall-interior",SelectedSurfaceRole,selectedFinish);stageKey=SelectedSurfaceRole+SelectedFinishId;}
            stageCaption.text=selectedFinish.label+"  ·  "+UnitPrice(selectedFinish.id);
            finishName.text=selectedFinish.label;finishPrice.text=surfaceValid?SurfaceMeasure(area)+" · "+BistroBuilderFinanceUiFormat.Money(cents):UnitPrice(selectedFinish.id);
            detailsText.text=selectedFinish.description+"\n"+(SelectedSurfaceRole=="ceiling"?"El techo se muestra desde abajo y deja libre la vista superior.":"El acabado respeta la geometría y los huecos existentes.");
        }
        statusText.text=!string.IsNullOrWhiteSpace(notice)?notice:surfaceValid?surfacePreviewAllowed?"Vista previa preparada · "+SurfaceMeasure(area):"Acabado del borrador · selecciona una muestra para previsualizar cambios.":error;
        stateBackground.color=surfaceValid?new Color32(225,232,201,255):new Color32(239,229,211,255);
        observedRevision=tool.DraftRevision;
        observedSession=tool.WorkshopSessionId;
        lastSurfaceRefreshKey=SurfaceRefreshKey();
    }
    string SurfaceRefreshKey()=>tool.WorkshopSessionId+"|"+tool.DraftRevision+"|"+tool.SelectedKind+"|"+tool.SelectedId.Value+"|"+SelectedSurfaceRole+"|"+SelectedFinishId+"|"+surfacePreviewAllowed+"|"+notice;
    void RefreshCost()
    {
        bool quoted=tool.TryGetWorkshopDraftCost(out long cents,out var error);
        if(IsSurfaces && surfacePreviewAllowed && surfaceValid && selectedFinish!=null)quoted=tool.TryQuoteWorkshopPreview(SelectedSurfaceRole,SelectedFinishId,out cents,out error);
        costText.text=quoted?BistroBuilderFinanceUiFormat.Money(cents):"—";
        if(!quoted)statusText.text=error;
        var renovation=FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();bool dirty=tool.HasDraftChanges||renovation!=null&&renovation.HasPendingChanges;
        apply.interactable=quoted&&(dirty||IsSurfaces&&surfacePreviewAllowed&&surfaceValid);
        discard.interactable=dirty||IsSurfaces&&surfacePreviewAllowed&&surfaceValid;
    }
    static void Set(TMP_InputField field,float value){if(!field.isFocused)field.SetTextWithoutNotify(value.ToString("0.##",CultureInfo.CurrentCulture));}
}
