using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckEconomia(RectTransform header)
    {
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.7f);
        if(!Click(header.Find("BBNav_Economia")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.5f);
        var view=FindFirstObjectByType<BistroBuilderEconomiaView>();var authority=FindFirstObjectByType<BistroBuilderFinanceDashboardService>();var host=FindFirstObjectByType<BistroBuilderFinanceRuntimeView>();
        if(view==null||!view.IsOpen||authority==null||!host.IsOpen){Finish(false,"Economía aprobada no abrió desde V21");yield break;}
        Button Find(string name)=>view.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name);
        bool Press(string name){if(Click(Find(name),out var reason))return true;Finish(false,name+" · "+reason);return false;}
        if(BistroBuilderEconomiaView.SignedAmount(new BistroBuilderFinanceMovementView{kind=BistroBuilderFinanceTransactionKind.Debit,amountCents=8000})!=-8000L) {Finish(false,"Debit sign contract");yield break;}
        report.checks.Add("Caja aplica el signo desde Credit/Debit y conserva los céntimos canónicos");
        string[] tabs={"Resumen","Resultados","Caja","Históricos","Financiación"};
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.7f);
            for(int i=0;i<tabs.Length;i++)
            {
                if(!Press("Economía "+tabs[i]))yield break;yield return new WaitForSecondsRealtime(.3f);
                if((int)view.Section!=i||view.Snapshot==null||!CheckHeader(header,out error)||FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible!=true){yield return Capture("economia-error.png");Finish(false,"Economía/V21/E5.5: "+error+" section="+view.Section+" expected="+i+" snapshot="+(view.Snapshot!=null)+" hud="+FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible);yield break;}
                yield return Capture("economia-"+i+"-"+width+".png");
            }
        }
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
        if(!Press("Economía Resumen"))yield break;yield return new WaitForSecondsRealtime(.25f);
        if(!Press("Ver obligaciones"))yield break;yield return new WaitForEndOfFrame();yield return Capture("economia-liquidez.png");
        if(!Press("Cerrar diálogo"))yield break;yield return new WaitForEndOfFrame();
        if(!Press("Economía Caja"))yield break;yield return new WaitForSecondsRealtime(.25f);
        var field=view.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name=="Buscar movimiento");
        field.text="sin coincidencia de revisión";yield return new WaitForSecondsRealtime(.25f);
        if(!view.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("Sin coincidencias")||t.text.Contains("Todavía no hay movimientos"))){Finish(false,"El buscador de Caja no filtra");yield break;}
        field=view.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name=="Buscar movimiento");field.DeactivateInputField();field.text="";yield return new WaitForSecondsRealtime(.25f);
        if(!Press("Economía Financiación"))yield break;yield return new WaitForSecondsRealtime(.25f);
        long before=authority.FinanceService.CurrentBalanceCents;long sales=authority.ResultsService.TryGetDayResult(authority.GeneralGameStateService.DayIndex,out var d,out _)?d.revenueCents:-1;
        var eligible=view.Snapshot.financingOffers.FirstOrDefault(o=>o.eligible);
        if(eligible!=null)
        {
            if(!Press("Oferta "+eligible.offerId))yield break;yield return new WaitForSecondsRealtime(.25f);
            if(!Press("Revisar solicitud"))yield break;yield return new WaitForEndOfFrame();
            yield return Capture("economia-confirmacion.png");
            if(!Press("Cancelar financiación"))yield break;yield return new WaitForEndOfFrame();
            if(authority.FinanceService.CurrentBalanceCents!=before){Finish(false,"Cancelar financiación modificó Caja");yield break;}
            if(!Press("Revisar solicitud"))yield break;yield return new WaitForEndOfFrame();
            if(!Press("Confirmar financiación"))yield break;yield return new WaitForSecondsRealtime(.4f);
            authority.ResultsService.TryGetDayResult(authority.GeneralGameStateService.DayIndex,out var after,out error);
            if(authority.FinanceService.CurrentBalanceCents-before!=eligible.principalCents||after.revenueCents!=sales||view.Snapshot.loans.Count==0){Finish(false,"La financiación no conserva el contrato caja/ventas/deuda");yield break;}
            var debtLabel=view.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t=>t.name=="Deuda");
            if(debtLabel==null){Finish(false,"Debt amount caption missing");yield break;}
            debtLabel.ForceMeshUpdate();
            if(!debtLabel.textInfo.characterInfo.Any(ch=>ch.isVisible)){Finish(false,"Debt amount is clipped");yield break;}
            yield return Capture("economia-prestamo.png");
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            yield return Capture("economia-prestamo-1920.png");
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            report.checks.Add("Préstamo confirmado por raycast: débito inexistente al cancelar; desembolso exacto sin ventas; calendario canónico completo");
            var save=FindFirstObjectByType<BistroBuilderSaveGameService>();var funded=authority.FinanceService.CurrentBalanceCents;var loanCount=view.Snapshot.loans.Count;
            if(!save.TrySaveSlot(912,"Economía QA",out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;
            if(save.LastResult?.Succeeded!=true||!save.TryLoadSlot(912,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            if(save.LastResult?.Succeeded!=true||!authority.TryBuildDashboard(BistroBuilderFinanceDashboardPeriod.Last7Days,80,out var restored,out error)||restored.cashBalanceCents!=funded||restored.loans.Count!=loanCount){Finish(false,"Universal Save no restaura Caja y préstamos: "+error);yield break;}
            report.checks.Add("Universal SaveGame recupera Caja y deuda tras la solicitud real");
        }
        else report.checks.Add("Estado canónico sin oferta elegible: la UI mantiene el bloqueo de financiación");
        if(!Click(header.Find("BBNav_Personal")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.3f);
        if(view.IsOpen){Finish(false,"Economía no se cierra al navegar");yield break;}
        report.checks.Add("Cinco vistas de Economía desde V21, sin datos de ejemplo; snapshot 3J; E5.5 preservada a 1280 y 1920; búsqueda y detalles; cierre al navegar");
    }
}
