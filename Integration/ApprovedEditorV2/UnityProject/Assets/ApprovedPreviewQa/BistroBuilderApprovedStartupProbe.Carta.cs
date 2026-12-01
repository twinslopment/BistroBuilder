using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckCarta(RectTransform header)
    {
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.7f);
        if(!Click(header.Find("BBNav_Carta")?.GetComponent<Button>(),out var error))
        {Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.4f);
        var view=FindFirstObjectByType<BistroBuilderCartaView>();
        var portfolio=FindFirstObjectByType<BistroBuilderMenuPortfolioService>();
        var editor=FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var service=FindFirstObjectByType<RestaurantServiceStateService>();
        if(view==null||!view.IsOpen||view.IsDishTab||portfolio==null||editor==null||service==null)
        {Finish(false,"Approved Carta did not open from V21");yield break;}
        Button Find(string name)=>view.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name);
        bool Press(string name)
        {
            if(Click(Find(name),out var reason))return true;
            Finish(false,name+" · "+reason);return false;
        }
        TMP_InputField Input(string name)=>view.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name==name);
        portfolio.TryGetActivePortfolioSnapshot(out var before,out error);
        string activeId=before.ActiveMenuId;
        if(!Press("Nueva carta"))yield break;
        yield return new WaitForEndOfFrame();
        Input("Nombre de carta").text="Carta de revisión";
        if(!Press("Guardar carta"))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        string secondary=view.SelectedMenuId;
        if(secondary==activeId||!Press("Nueva regla"))yield break;
        yield return new WaitForEndOfFrame();
        Input("Nombre de regla").text="Horario de revisión";
        Input("Prioridad de regla").text="20";
        Input("Hora desde").text="12:00";Input("Hora hasta").text="16:00";
        var type=view.GetComponentsInChildren<TMP_Dropdown>().FirstOrDefault(d=>d.name=="Tipo de regla");
        if(!Click(type,out error)){Finish(false,"Rule selector: "+error);yield break;}
        yield return new WaitForEndOfFrame();
        var option=FindObjectsByType<Toggle>(FindObjectsSortMode.None).FirstOrDefault(t=>t.name.StartsWith("Item 4:"));
        if(!Click(option,out error)){Finish(false,"Rule option: "+error);yield break;}
        yield return new WaitForSecondsRealtime(.2f);
        if(type.value!=4){Finish(false,"The rule selector did not select Composite");yield break;}
        if(!Press("Guardar regla"))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if(!Press("Comprobar programación"))yield break;
        yield return new WaitForEndOfFrame();
        Input("Fecha de previsión").text="14/11/2026";
        Input("Hora de previsión").text="13:30";
        if(!Press("Comprobar"))yield break;
        yield return Capture("carta-prevision-1280.png");
        if(portfolio.ActiveMenuId!=activeId)
        {Finish(false,"Forecast changed the operational menu");yield break;}
        if(!Press("Cerrar previsión")||!Press("Ver platos"))yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var data=new System.Collections.Generic.List<BistroBuilderMenuEditorDishSnapshot>();
        if(!editor.TryBuildSnapshot(data,out _,out error))
        {Finish(false,error);yield break;}
        var target=data.FirstOrDefault(d=>d.Included&&d.HasValidRecipe&&BistroBuilderDishImageCatalog.LoadDefault().GetImageOrNull(d.DishId)!=null)
            ??data.FirstOrDefault(d=>d.Included&&d.HasValidRecipe);
        if(target==null){Finish(false,"No valid dish in the canonical catalog");yield break;}
        before.TryGetMenu(activeId,out var originalMenu);
        int operationalPrice=originalMenu.Items.First(i=>i.DishId==target.DishId).CurrentPriceCents;
        Input("Buscar plato").text=target.DishId;
        Input("Buscar plato").onEndEdit.Invoke(target.DishId);
        yield return new WaitForSecondsRealtime(.2f);
        if(!Press("Plato "+target.DishId))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        Input("Precio del plato").text=((target.CurrentPriceCents+100)/100m).ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
        Input("Precio del plato").onEndEdit.Invoke("");
        yield return new WaitForSecondsRealtime(.2f);
        if(!view.HasPendingChanges||!Press("Guardar cambios"))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if(!portfolio.TryGetActivePortfolioSnapshot(out var changed,out error)||
            changed.ActiveMenuId!=activeId||!changed.TryGetMenu(secondary,out var updated)||
            updated.Items.First(i=>i.DishId==target.DishId).CurrentPriceCents!=target.CurrentPriceCents+100||
            !changed.TryGetMenu(activeId,out var operational)||operational.Items.First(i=>i.DishId==target.DishId).CurrentPriceCents!=operationalPrice)
        {Finish(false,"Saving the selected menu did not preserve operational identity: "+error);yield break;}
        Input("Precio del plato").text=((target.CurrentPriceCents+200)/100m).ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
        Input("Precio del plato").onEndEdit.Invoke("");
        yield return new WaitForSecondsRealtime(.2f);
        if(!Click(header.Find("BBNav_Personal")?.GetComponent<Button>(),out error))
        {Finish(false,error);yield break;}
        yield return new WaitForEndOfFrame();
        if(!view.IsOpen||Find("Cancelar")==null){Finish(false,"V21 navigation lost the draft without confirmation");yield break;}
        if(!Press("Cancelar"))yield break;
        yield return new WaitForEndOfFrame();
        Input("Precio del plato").text="inválido";
        Input("Precio del plato").onEndEdit.Invoke("");
        yield return new WaitForSecondsRealtime(.2f);
        if(Find("Guardar cambios")?.IsInteractable()!=false)
        {Finish(false,"An invalid price could be saved");yield break;}
        if(!Press("Descartar"))yield break;
        yield return new WaitForEndOfFrame();
        if(!Press("Confirmar"))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if(!Press("Receta y escandallo"))yield break;
        yield return Capture("carta-receta-1280.png");
        if(!Press("Oferta"))yield break;
        yield return new WaitForSecondsRealtime(.15f);
        if(!service.TryRestoreState(RestaurantServiceState.Preparing,false))
        {Finish(false,"Unable to check service protection");yield break;}
        yield return new WaitForSecondsRealtime(.2f);
        if(Input("Precio del plato")?.IsInteractable()!=false||
            editor.TrySetPriceCents(target.DishId,target.CurrentPriceCents+200).Succeeded||
            portfolio.TrySetManualOverride(secondary,out _))
        {Finish(false,"Carta mutations remained possible during service");yield break;}
        yield return Capture("carta-servicio-activo-1280.png");
        service.TryRestoreState(RestaurantServiceState.Closed,false);
        yield return new WaitForSecondsRealtime(.2f);
        Input("Buscar plato").text="";Input("Buscar plato").onEndEdit.Invoke("");
        yield return new WaitForSecondsRealtime(.15f);
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.7f);
            foreach(string tab in new[]{"Cartas y reglas","Platos"})
            {
                if(!Press(tab))yield break;
                yield return new WaitForSecondsRealtime(.2f);
                if(!CheckHeader(header,out error)||FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible!=true)
                {Finish(false,"V21/E5.5 during Carta: "+error);yield break;}
                yield return Capture((tab=="Platos"?"carta-platos-":"carta-reglas-")+width+".png");
            }
        }
        if(!Press("Cartas y reglas"))yield break;
        yield return new WaitForSecondsRealtime(.2f);
        var save=FindFirstObjectByType<BistroBuilderSaveGameService>();
        if(!save.TrySaveSlot(910,"Carta QA",out error)){Finish(false,error);yield break;}
        while(save.IsBusy)yield return null;
        portfolio.TryRenameMenu(secondary,"Cambio sin guardar en el slot",out _);
        portfolio.TryGetActivePortfolioSnapshot(out var current,out _);
        var testRule=current.Rules.FirstOrDefault(r=>r.DisplayName=="Horario de revisión");
        if(testRule!=null)portfolio.TryDeleteRule(testRule.RuleId,out _);
        if(save.LastResult?.Succeeded!=true||!save.TryLoadSlot(910,out error)){Finish(false,error);yield break;}
        while(save.IsBusy)yield return null;
        if(save.LastResult?.Succeeded!=true||!portfolio.TryGetActivePortfolioSnapshot(out var restored,out error)||
            !restored.TryGetMenu(secondary,out var saved)||saved.DisplayName!="Carta de revisión"||
            saved.Items.First(i=>i.DishId==target.DishId).CurrentPriceCents!=target.CurrentPriceCents+100||
            !restored.Rules.Any(r=>r.DisplayName=="Horario de revisión"))
        {Finish(false,"Universal save did not restore Carta: "+error);yield break;}
        report.checks.Add("Approved Carta and Platos from V21; named-menu draft saves independently; canonical recipe and photo; forecast without activation");
        report.checks.Add("Carta service lock in UI and authorities; V21/E5.5 at both resolutions; portfolio, price and rule restored by Universal SaveGame");
    }
}
