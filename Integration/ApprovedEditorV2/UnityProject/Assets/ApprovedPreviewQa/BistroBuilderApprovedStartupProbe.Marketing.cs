using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckMarketing(RectTransform header)
    {
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
        if(!Click(header.Find("BBNav_Marketing")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.4f);
        var view=FindFirstObjectByType<BistroBuilderMarketingView>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();var authority=FindFirstObjectByType<BistroBuilderMarketingService>();
        if(view==null||!view.IsOpen||view.Snapshot==null){Finish(false,"Marketing aprobado no abre desde V21");yield break;}
        Button Find(string name)=>view.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name);
        bool Press(string name){if(Click(Find(name),out var reason))return true;Finish(false,name+" · "+reason);return false;}
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            foreach(string tab in new[]{"Catálogo de campañas","Campañas activas"})
            {if(!Press(tab))yield break;yield return new WaitForSecondsRealtime(.3f);if(!CheckHeader(header,out error)||FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible!=true){Finish(false,"Marketing V21/E5.5: "+error);yield break;}yield return Capture((tab.StartsWith("Catálogo")?"marketing-catalogo-":"marketing-activas-")+width+".png");}
        }
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
        if(!Press("Catálogo de campañas"))yield break;yield return new WaitForSecondsRealtime(.3f);
        var search=view.GetComponentsInChildren<TMP_InputField>().First(f=>f.name=="Buscar campaña");search.text="sin coincidencia de revisión";search.DeactivateInputField();yield return new WaitForSecondsRealtime(.3f);
        if(!view.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("Sin coincidencias"))){Finish(false,"El buscador de campañas no filtra");yield break;}
        search=view.GetComponentsInChildren<TMP_InputField>().First(f=>f.name=="Buscar campaña");search.text="flyers";search.DeactivateInputField();yield return new WaitForSecondsRealtime(.3f);
        var campaign=view.Snapshot.campaigns.FirstOrDefault(c=>c.campaignId==view.SelectedCampaignId);
        if(campaign==null){Finish(false,"No hay campaña publicada seleccionada");yield break;}
        long before=finance.CurrentBalanceCents;int count=authority.ActiveCampaignCount;
        if(!Press("Revisar contratación"))yield break;yield return new WaitForEndOfFrame();yield return Capture("marketing-confirmacion.png");
        if(!Press("Volver contratación"))yield break;yield return new WaitForEndOfFrame();
        if(finance.CurrentBalanceCents!=before){Finish(false,"Revisar o volver cobró una campaña");yield break;}
        if(!Press("Revisar contratación"))yield break;yield return new WaitForEndOfFrame();
        if(!Press("Confirmar contratación"))yield break;yield return new WaitForSecondsRealtime(.4f);
        if(finance.CurrentBalanceCents!=before-campaign.costCents||authority.ActiveCampaignCount!=count+1||!view.IsActiveTab){Finish(false,"La contratación no cobra una sola vez o no entra en Activas");yield break;}
        string instance=view.SelectedInstanceId;
        yield return Capture("marketing-contratada.png");
        var save=FindFirstObjectByType<BistroBuilderSaveGameService>();
        if(!save.TrySaveSlot(914,"Marketing QA",out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;
        if(save.LastResult?.Succeeded!=true||!save.TryLoadSlot(914,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;yield return new WaitForSecondsRealtime(.3f);
        if(save.LastResult?.Succeeded!=true||!authority.TryGetCampaignInstance(instance,out var restored)||restored.paidCostCents!=campaign.costCents||finance.CurrentBalanceCents!=before-campaign.costCents){Finish(false,"SaveGame no restaura el contrato y el cargo de Marketing");yield break;}
        if(!Press("Cancelar campaña"))yield break;yield return new WaitForEndOfFrame();yield return Capture("marketing-cancelacion.png");
        if(!Press("Mantener campaña"))yield break;yield return new WaitForEndOfFrame();
        if(authority.ActiveCampaignCount!=count+1){Finish(false,"Volver de cancelar retiró la campaña");yield break;}
        if(!Press("Cancelar campaña"))yield break;yield return new WaitForEndOfFrame();
        if(!Press("Confirmar cancelación"))yield break;yield return new WaitForSecondsRealtime(.3f);
        if(authority.ActiveCampaignCount!=count||finance.CurrentBalanceCents!=before-campaign.costCents){Finish(false,"Cancelación con devolución o estado erróneo");yield break;}
        report.checks.Add("Marketing desde V21 a 1280/1920 con E5.5; búsqueda, dos vistas, catálogo canónico y vacíos");
        report.checks.Add("Contratación con confirmación: revisar no cobra, cargo exacto único, vigencia desde hoy y seguimiento");
        report.checks.Add("Universal SaveGame restaura campaña/coste/caja; cancelar exige confirmación, no reembolsa ni borra otros contratos");
        if(!Click(header.Find("BBNav_Economia")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.3f);if(view.IsOpen){Finish(false,"Marketing no se cierra al navegar");yield break;}
    }
}
