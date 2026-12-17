using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private bool PressInterface(string id)
    {
        if (Click(FindButton(id),out var error)) return true;
        Finish(false,id+" · "+error);
        return false;
    }

    private IEnumerator CheckInterfacePanels()
    {
        report.phase="testing the independent Editor panel controls";
        var editor=FindFirstObjectByType<BistroBuilderEditorEditorialView>();
        var interaction=FindFirstObjectByType<RestaurantEditInteractionController>();
        var selection=FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        var legacyContext=FindFirstObjectByType<RestaurantPlaceableContextPanel>(FindObjectsInactive.Include);
        var table=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None)
            .FirstOrDefault(obj=>obj.ItemDefinition!=null&&obj.GetComponent<RestaurantTable>()!=null);
        if(!ManagementCheck(editor!=null&&selection!=null&&table!=null&&interaction.TrySelectPlaceable(table),
            "Interface: a real table opens its inspector"))yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if(!PressInterface("EditorialStyle")||!PressInterface("EditorialSearch"))yield break;
        yield return new WaitForEndOfFrame();
        var gallery=FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(g=>g.OwnsPresentation);
        var search=gallery.GetComponentsInChildren<TMP_InputField>().Single(input=>input.name=="Search");
        var scroll=gallery.GetComponentInChildren<BistroBuilderGalleryVivaScrollChrome>().GetComponent<ScrollRect>();
        search.text="a";
        yield return new WaitForSecondsRealtime(.25f);
        scroll.verticalNormalizedPosition=.55f;
        yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(scroll.enabled&&scroll.verticalNormalizedPosition<.95f,
            "Interface: the real search results can be scrolled"))yield break;
        var selected=selection.PrimarySelection.stableId;
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            var unfolded=editor.ViewportPixels;
            float offset=scroll.content.anchoredPosition.y;
            int tab=gallery.SelectedTab;
            if(!PressInterface("EditorialToggleCatalog"))yield break;
            yield return new WaitForEndOfFrame();
            var leftFolded=editor.ViewportPixels;
            var leftGroup=search.GetComponentInParent<CanvasGroup>();
            if(!ManagementCheck(leftGroup!=null&&leftGroup.alpha==0&&!leftGroup.blocksRaycasts&&
                leftFolded.xMin<unfolded.xMin-100&&Mathf.Abs(leftFolded.xMax-unfolded.xMax)<2,
                "Interface: folding the catalog frees the left side of the viewport · "+width))yield break;
            if(!PressInterface("EditorialToggleInspector"))yield break;
            yield return new WaitForEndOfFrame();
            var both=editor.ViewportPixels;
            var style=FindButton("EditorialStyle");
            var rightGroup=style?.GetComponentInParent<CanvasGroup>();
            if(!ManagementCheck(rightGroup!=null&&rightGroup.alpha==0&&!rightGroup.blocksRaycasts&&
                both.xMax>leftFolded.xMax+100&&Mathf.Abs(both.xMin-leftFolded.xMin)<2&&editor.HasFullFrameClear&&
                legacyContext?.IsContentVisible!=true,
                "Interface: folding the inspector independently clears the right side · "+width))yield break;
            if(width==1920)yield return Capture("interfaz-edicion-plegada-1920.png");
            if(!PressInterface("EditorialToggleCatalog"))yield break;
            yield return new WaitForEndOfFrame();
            if(!ManagementCheck(Mathf.Abs(editor.ViewportPixels.xMin-unfolded.xMin)<2&&
                Mathf.Abs(editor.ViewportPixels.xMax-both.xMax)<2&&search.text=="a"&&
                leftGroup.alpha==1&&Mathf.Abs(scroll.content.anchoredPosition.y-offset)<.5f&&gallery.SelectedTab==tab,
                "Interface: reopening the catalog preserves the search, scroll position and tab · "+width))yield break;
            if(!PressInterface("EditorialToggleInspector"))yield break;
            yield return new WaitForEndOfFrame();
            if(!ManagementCheck(Mathf.Abs(editor.ViewportPixels.width-unfolded.width)<2&&rightGroup.alpha==1&&
                selection.PrimarySelection.stableId==selected&&style.transform.parent.Find("Materials").gameObject.activeInHierarchy,
                "Interface: reopened inspector preserves the selected object and Style tab · "+width))yield break;
        }
        if(!PressInterface("EditorialSearch"))yield break;
        search.text="";
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.55f);
        yield return Capture("interfaz-edicion-abierta-1280.png");
    }

    private IEnumerator CheckInterfaceReturn()
    {
        report.phase="testing the ordinary Editor exit and pending changes";
        if(!PressInterface("EditMode"))yield break;
        yield return new WaitForSecondsRealtime(.5f);
        var mode=FindFirstObjectByType<RestaurantEditModeService>();
        var session=FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        var interaction=FindFirstObjectByType<RestaurantEditInteractionController>();
        var exit=FindButton("EditorialReturnToGame");
        if(!ManagementCheck(mode.IsEditModeActive&&exit?.GetComponentInChildren<TMP_Text>()?.text=="Volver al juego",
            "Interface: ordinary Edit mode displays Volver al juego"))yield break;
        var table=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None)
            .First(obj=>obj.ItemDefinition!=null&&obj.GetComponent<RestaurantTable>()!=null);
        var before=table.transform.position;
        interaction.TrySelectPlaceable(table);
        foreach(var offset in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
            if(interaction.TrySetInspectorPosition(table.ItemDefinition,table,before+offset*.1f))break;
        yield return new WaitForEndOfFrame();
        if(!ManagementCheck(session.HasPendingChanges,"Interface: actual furniture change creates a pending renovation"))yield break;
        if(!PressInterface("EditorialReturnToGame"))yield break;
        yield return new WaitForEndOfFrame();
        if(!ManagementCheck(mode.IsEditModeActive&&session.HasPendingChanges&&FindButton("EditV2Cancel")!=null,
            "Interface: returning with changes opens the real renovation confirmation"))yield break;
        yield return Capture("interfaz-edicion-salida-pendiente.png");
        if(!PressInterface("EditV2Cancel"))yield break;
        yield return new WaitForEndOfFrame();
        if(!ManagementCheck(mode.IsEditModeActive&&session.HasPendingChanges,
            "Interface: keep editing preserves the pending change"))yield break;
        if(!session.TryDiscardChanges(out var error)){Finish(false,error);yield break;}
        yield return new WaitForEndOfFrame();
        if(!PressInterface("EditorialReturnToGame"))yield break;
        yield return new WaitForSecondsRealtime(.5f);
        ManagementCheck(!mode.IsEditModeActive,"Interface: the clean exit returns to normal play");
    }

    private IEnumerator CheckInterfaceManagement(RectTransform header)
    {
        report.phase="checking the Options navigation and the Platos photo";
        if(!PressInterface("BBNav_Opciones"))yield break;
        yield return new WaitForSecondsRealtime(.32f);
        var options=FindFirstObjectByType<BistroBuilderUiShell>().GetComponent<BistroBuilderOptionsScreen>();
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            if(!PressInterface("OptionsCategory7"))yield break;
            yield return new WaitForEndOfFrame();
            if(!ManagementCheck(options.Page==7,"Interface: Idioma remains clickable · "+width))yield break;
            if(!PressInterface("OptionsCategory8"))yield break;
            yield return new WaitForEndOfFrame();
            var legal=(RectTransform)FindButton("OptionsCategory8").transform;
            var art=legal.parent.Find("Planta y luz") as RectTransform;
            var textCorners=new Vector3[4];var artCorners=new Vector3[4];
            legal.GetWorldCorners(textCorners);
            if(art!=null)art.GetWorldCorners(artCorners);
            if(!ManagementCheck(options.Page==8&&art!=null&&textCorners[0].y>artCorners[1].y&&
                CheckHeader(header,out _)&&FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible==true,
                "Interface: decor ends below the last Options link, with normal bars visible · "+width))yield break;
            yield return Capture("interfaz-opciones-"+width+".png");
        }
        options.Close();
        yield return null;
        yield return CheckDishPhoto();
    }

    private IEnumerator CheckDishPhoto()
    {
        report.phase="checking the fitted photograph in Platos";
        if(!PressInterface("BBNav_Carta"))yield break;
        yield return new WaitForSecondsRealtime(.32f);
        if(!PressInterface("Platos"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var carta=FindFirstObjectByType<BistroBuilderCartaView>();
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.55f);
            var rows=carta.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Plato ")).ToArray();
            var row=rows.FirstOrDefault(b=>b.GetComponentsInChildren<Image>().Any(i=>i.name=="Foto"&&i.sprite!=null));
            string noPhoto=rows.FirstOrDefault(b=>!b.GetComponentsInChildren<Image>().Any(i=>i.name=="Foto"))?.name;
            if(row==null){Finish(false,"No published dish photograph in the actual list");yield break;}
            var thumbnail=row.GetComponentsInChildren<Image>().Single(i=>i.name=="Foto");
            var art=thumbnail.sprite;
            if(!PressInterface(row.name))yield break;
            yield return new WaitForEndOfFrame();
            var detail=carta.GetComponentsInChildren<RectTransform>().FirstOrDefault(r=>r.name=="Detalle del plato");
            var picture=detail?.GetComponentsInChildren<Image>().SingleOrDefault(i=>i.name=="Foto");
            var frame=picture!=null?((RectTransform)picture.transform.parent).rect:Rect.zero;
            if(!ManagementCheck(picture!=null&&picture.sprite==art&&picture.preserveAspect&&
                picture.GetComponent<AspectRatioFitter>()==null&&picture.rectTransform.pivot==Vector2.one*.5f&&
                picture.rectTransform.rect.size==frame.size&&frame.height>0&&
                Mathf.Abs(frame.width/frame.height-art.rect.width/art.rect.height)<.001f,
                "Carta: the full dish photograph fills its fitted frame · "+width))yield break;
            yield return Capture("interfaz-carta-"+width+".png");
            if(noPhoto!=null)
            {
                if(!PressInterface(noPhoto))yield break;
                yield return new WaitForEndOfFrame();
                if(!ManagementCheck(carta.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Sin foto"),
                    "Interface: a dish without a published photo is labeled clearly · "+width))yield break;
            }
        }
    }

    private IEnumerator CheckCartaAndOpening()
    {
        report.phase = "checking Carta filters, opening stock and actual service controls";
        var carta = FindFirstObjectByType<BistroBuilderCartaView>();
        var editor = FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var stock = FindFirstObjectByType<BistroBuilderInventoryService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        string error = string.Empty;
        if(!ManagementCheck(carta!=null && editor!=null && stock!=null && schedule!=null &&
            opening!=null && service!=null && saves!=null, "Carta and opening dependencies available"))yield break;

        var dishes = new System.Collections.Generic.List<BistroBuilderMenuEditorDishSnapshot>();
        var newDishes = new[]{"bacalao_al_pil_pil","gambas_al_ajillo","paella_valenciana","salmorejo_cordobes"};
        if(!editor.TryBuildSnapshot(dishes,out _,out error)){Finish(false,error);yield break;}
        if(!ManagementCheck(newDishes.All(id=>dishes.Any(d=>d.DishId==id && d.IsOrderable && d.AvailablePortions>=10)),
            "All four dishes can be ordered from the fresh opening stock"))yield break;

        Transform Detail() => carta.GetComponentsInChildren<RectTransform>().FirstOrDefault(r=>r.name=="Detalle del plato");
        string DetailText(string id) => Detail()?.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t=>t.name==id)?.text;
        void Search(string value)
        {
            var search=carta.GetComponentsInChildren<TMP_InputField>().First(f=>f.name=="Buscar plato");
            search.text=value;
            search.onEndEdit.Invoke(value);
        }

        if(!PressInterface("Categoría category_main_course"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementCheck(DetailText("Nombre")=="Bacalao al pil pil",
            "The main-course filter selects a dish inside its results"))yield break;
        if(!PressInterface("Categoría category_dessert"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementCheck(DetailText("Nombre")=="Tarta de queso",
            "The dessert filter replaces the previous main-course detail"))yield break;
        yield return Capture("carta-postres-filtro.png");
        Search("Sin coincidencias 9240");
        yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementCheck(DetailText("Nombre")==null && FindButton("Retirar de carta")==null &&
            FindButton("Añadir a carta")==null,"Empty results clear detail and dish actions"))yield break;
        Search("");
        yield return new WaitForSecondsRealtime(.25f);
        if(!PressInterface("Categoría category_starter"))yield break;
        if(!stock.TryCorrectOnHand("qa_carta_gamba_0","qa_carta","ingredient_gamba",0,"Prueba de falta de gamba",out error))
        {Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.25f);
        if(!PressInterface("Plato gambas_al_ajillo"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementCheck(DetailText("Estado")?.Contains("Sin stock · Gamba")==true,
            "A real stock shortage displays the ingredient name"))yield break;
        yield return Capture("carta-falta-stock.png");
        if(!PressInterface("Ver proveedores"))yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var suppliers = FindFirstObjectByType<BistroBuilderProveedoresView>();
        if(!ManagementCheck(suppliers!=null && suppliers.IsOpen && suppliers.Section==1 &&
            suppliers.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="Ofertas del ingrediente"),
            "The missing ingredient opens its supplier offers"))yield break;
        if(!suppliers.TryCloseForNavigation()){Finish(false,"Could not close the supplier view");yield break;}
        yield return new WaitForSecondsRealtime(.25f);

        const BistroBuilderMealServiceAvailability lunch=BistroBuilderMealServiceAvailability.Lunch;
        if(!schedule.TryBuildCoverage(1,lunch,out var coverage,out error)){Finish(false,error);yield break;}
        if(!ManagementCheck(service.IsClosed && opening.Phase==BistroBuilderNewGamePhase.Briefing && coverage.isSufficient &&
            coverage.scheduledWaiters>0 && coverage.scheduledCooks>0,
            "The initial design leaves the restaurant ready with both waiter and cook scheduled"))yield break;

        var cookIds=new System.Collections.Generic.List<string>();
        schedule.CopyScheduledForAdapter(1,lunch,BistroBuilderStaffOperationalAdapterIds.CookAgent,cookIds);
        foreach(string id in cookIds)
            if(!schedule.TrySetScheduled(id,1,lunch,false,out error)){Finish(false,error);yield break;}
        if(!saves.TrySaveSlot(907,"Prueba de recuperación",out error)){Finish(false,error);yield break;}
        while(saves.IsBusy)yield return null;
        if(saves.LastResult?.Succeeded!=true || !saves.TryLoadSlot(907,out error))
        {Finish(false,"Could not reload the waiter-only opening save. "+error);yield break;}
        while(saves.IsBusy)yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        if(saves.LastResult?.Succeeded!=true || !schedule.TryBuildCoverage(1,lunch,out coverage,out error))
        {Finish(false,"Could not recover the test schedule. "+error);yield break;}
        if(!ManagementCheck(!coverage.isSufficient && coverage.scheduledCooks==0,
            "A save with the former missing-cook fault is restored unchanged"))yield break;
        if(!PressInterface("RestaurantServiceMenu"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementCheck(FindButton("OpenRestaurantService")!=null && FindButton("OpenRestaurantServiceClosure")==null,
            "A closed restaurant offers opening instead of closure"))yield break;
        yield return Capture("abrir-servicio.png");
        if(!PressInterface("OpenRestaurantService"))yield break;
        yield return new WaitForSecondsRealtime(.45f);
        if(!schedule.TryBuildCoverage(1,lunch,out coverage,out error)){Finish(false,error);yield break;}
        string blocked=string.Join(" / ",opening.LastPreflight.checks.Where(c=>c.level==BistroBuilderOpeningCheckLevel.Blocker)
            .Select(c=>c.message));
        if(!ManagementCheck(service.AcceptsNewCustomers && opening.Phase==BistroBuilderNewGamePhase.NormalPlay &&
            coverage.isSufficient && coverage.scheduledCooks>0,"The real HUD opens service and repairs the prior rota. "+blocked))yield break;
        if(!PressInterface("RestaurantServiceMenu"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if(!PressInterface("OpenRestaurantServiceClosure"))yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var closure=FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        if(!ManagementCheck(closure!=null && closure.IsOpen && service.AcceptsNewCustomers,
            "The closure panel becomes available after opening without stopping service"))yield break;
        yield return Capture("servicio-abierto.png");
    }
}
