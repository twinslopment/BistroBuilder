using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckActividad(RectTransform header)
    {
        var shell=FindFirstObjectByType<BistroBuilderUiShell>();var view=shell.GetComponent<BistroBuilderActividadView>();
        var feed=FindFirstObjectByType<ActivityFeedService>();var panel=FindFirstObjectByType<ActivityPanelController>();
        var bridge=FindFirstObjectByType<BistroBuilderActivityRuntimeBridge>();var clock=FindFirstObjectByType<GameClock>();
        var selection=FindFirstObjectByType<BistroBuilderTableSelectionController>();
        var tables=FindObjectsByType<RestaurantTable>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(t=>t.TableId>0).OrderBy(t=>t.TableId).ToArray();
        if(view==null||feed==null||panel==null||tables.Length<2){Finish(false,"Actividad no tiene vista, autoridad o destinos reales");yield break;}
        var original=feed.CaptureSnapshot(128);bool bridgeBefore=bridge!=null&&bridge.enabled,pausedBefore=clock.IsPaused;clock.SetPaused(true);if(bridge!=null)bridge.enabled=false;
        Button Find(string name)=>view.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name);
        bool Press(string name){if(Click(Find(name),out var e))return true;Finish(false,name+" · "+e);return false;}
        try
        {
            feed.ClearForNewService();yield return new WaitForSecondsRealtime(.3f);
            selection.TrySelectForTest(tables[0]);yield return new WaitForSecondsRealtime(.3f);
            float speed=clock.SpeedMultiplier;var selected=selection.SelectedTable;
            if(!Click(header.Find("BBNav_Personal")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}
            yield return new WaitForSecondsRealtime(.2f);
            if(selection.SelectedTable!=selected){Finish(false,"Gestión elimina la selección de contexto");yield break;}
            if(!Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}
            yield return new WaitForSecondsRealtime(.3f);
            if(shell.HasManagementScreenOpen||!view.IsPanelVisible||!view.IsContextVisible||selection.SelectedTable!=selected||clock.SpeedMultiplier!=speed||!clock.IsPaused){Finish(false,"Acceso directo desde gestión altera panel, contexto o reloj");yield break;}
            report.checks.Add("Actividad: un clic vuelve de Personal a escena, conserva contexto y reloj y muestra el estado vacío");
            yield return Capture("actividad-vacia-1280.png");
            for(int filter=0;filter<4;filter++){if(!Press("Filtro Actividad "+filter))yield break;yield return new WaitForSecondsRealtime(.25f);if(view.Entries.Count!=0){Finish(false,"El filtro vacío fabrica acontecimientos");yield break;}}
            if(!Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.25f);
            if(view.IsPanelVisible||!view.IsContextVisible){Finish(false,"Ocultar Actividad elimina el contexto independiente");yield break;}
            feed.PublishAt(ActivityEventId.TableWaitingExcessive,new ActivityEventPayload().Set("table",tables[0].TableId),new ActivityTargetRef(ActivityTargetType.Table,tables[0].TableId),feed.CurrentDayIndex,720);
            feed.PublishAt(ActivityEventId.TableWaitingExcessive,new ActivityEventPayload().Set("table",tables[1].TableId),new ActivityTargetRef(ActivityTargetType.Table,tables[1].TableId),feed.CurrentDayIndex,720.4);
            feed.PublishAt(ActivityEventId.OpportunityDessert,new ActivityEventPayload().Set("table",tables[0].TableId).Set("zone","Sala"),new ActivityTargetRef(ActivityTargetType.Table,tables[0].TableId),feed.CurrentDayIndex,722);
            feed.PublishAt(ActivityEventId.ReservationArrivingSoon,new ActivityEventPayload().Set("guests",4).Set("minutes",10),new ActivityTargetRef(ActivityTargetType.Reservation,"qa-without-table"),feed.CurrentDayIndex,721);
            yield return new WaitForSecondsRealtime(.3f);
            if(view.IsPanelVisible||!view.IsCriticalIndicatorVisible){Finish(false,"Crítico oculto no muestra indicador discreto o impone apertura");yield break;}
            yield return Capture("actividad-critica-oculta.png");
            int count=feed.Count;var duplicate=feed.PublishAt(ActivityEventId.TableWaitingExcessive,new ActivityEventPayload().Set("table",tables[0].TableId),new ActivityTargetRef(ActivityTargetType.Table,tables[0].TableId),feed.CurrentDayIndex,720.2);
            if(!duplicate.Deduplicated||feed.Count!=count){Finish(false,"Actividad pierde antispam canónico");yield break;}
            if(!Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
            if(!view.IsPanelVisible||view.IsCriticalIndicatorVisible){Finish(false,"Abrir Actividad no alterna correctamente el indicador");yield break;}
            for(int filter=0;filter<4;filter++)
            {
                if(!Press("Filtro Actividad "+filter))yield break;yield return new WaitForSecondsRealtime(.3f);
                if(!view.Entries.Any(e=>e.Definition.Severity==ActivitySeverity.Critical&&e.AggregatedCount==2&&e.Targets.Count==2)){Finish(false,"Un filtro pierde críticos o destinos agrupados");yield break;}
                yield return Capture("actividad-filtro-"+filter+".png");
            }
            if(!Press("Filtro Actividad 0"))yield break;yield return new WaitForSecondsRealtime(.3f);
            var group=view.Entries.First(e=>e.AggregatedCount==2);string row="Actividad evento "+group.Primary.sequence;
            if(!Press(row))yield break;yield return new WaitForSecondsRealtime(.3f);var first=selection.SelectedTable;
            if(!Press(row))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(selection.SelectedTable==first||!view.IsContextVisible){Finish(false,"Entrada agrupada no recorre destinos reales");yield break;}
            string before=JsonUtility.ToJson(feed.CaptureSnapshot(128));
            var reservation=view.Entries.First(e=>e.Definition.Category==ActivityCategory.Reservation);
            if(!Press("Actividad evento "+reservation.Primary.sequence))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!view.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Destino no disponible")||JsonUtility.ToJson(feed.CaptureSnapshot(128))!=before){Finish(false,"Destino ausente no conserva el registro ni explica la limitación");yield break;}
            yield return Capture("actividad-destino-ausente.png");
            if(!Press("Consultar comanda"))yield break;yield return new WaitForEndOfFrame();yield return Capture("actividad-comanda.png");
            if(!Press("Volver de comanda"))yield break;yield return new WaitForEndOfFrame();
            if(JsonUtility.ToJson(feed.CaptureSnapshot(128))!=before){Finish(false,"Consultar comanda modifica el feed");yield break;}
            var selectedBeforeEscape=selection.SelectedTable;
            var qaKeyboard=InputSystem.AddDevice<Keyboard>("BistroBuilderQAKeyboard");qaKeyboard.MakeCurrent();
            if(!Press("Ayuda Actividad"))yield break;yield return new WaitForEndOfFrame();
            InputSystem.QueueStateEvent(qaKeyboard,new KeyboardState(Key.Escape));yield return null;yield return new WaitForEndOfFrame();
            InputSystem.QueueStateEvent(qaKeyboard,new KeyboardState());yield return null;yield return new WaitForEndOfFrame();
            if(view.IsModalOpen||selection.SelectedTable!=selectedBeforeEscape){Finish(false,"Esc: modal="+view.IsModalOpen+" · selected="+selection.SelectedTable?.TableId+" · expected="+selectedBeforeEscape?.TableId);yield break;}
            EventSystem.current.SetSelectedGameObject(Find("Filtro Actividad 0").gameObject);
            InputSystem.QueueStateEvent(qaKeyboard,new KeyboardState(Key.Tab));yield return null;yield return new WaitForEndOfFrame();
            InputSystem.QueueStateEvent(qaKeyboard,new KeyboardState());yield return null;yield return new WaitForEndOfFrame();
            if(EventSystem.current.currentSelectedGameObject==null||EventSystem.current.currentSelectedGameObject.name!="Filtro Actividad 1"){Finish(false,"Tab no recorre los filtros de Actividad");yield break;}
            ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSecondsRealtime(.3f);
            var focusedFilter=EventSystem.current.currentSelectedGameObject;
            if(panel.ActiveFilter!=ActivityFilter.Incidents||focusedFilter==null||focusedFilter.name!="Filtro Actividad 1"){Finish(false,"Submit o refresco pierde el filtro/foco de teclado");yield break;}
            InputSystem.RemoveDevice(qaKeyboard);
            if(!Press("Filtro Actividad 0"))yield break;yield return new WaitForSecondsRealtime(.3f);
            var save=FindFirstObjectByType<BistroBuilderSaveGameService>();
            if(!save.TrySaveSlot(929,"Actividad QA",out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;
            if(save.LastResult?.Succeeded!=true){Finish(false,"No se pudo guardar Actividad");yield break;}
            feed.ClearForNewService();
            if(!save.TryLoadSlot(929,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return null;yield return new WaitForSecondsRealtime(.3f);
            if(save.LastResult?.Succeeded!=true||!feed.Events.Any(e=>e.eventId==ActivityEventId.TableWaitingExcessive.Value&&!e.resolved)){Finish(false,"Universal SaveGame no restaura críticos de Actividad");yield break;}
            var restoredTable=FindObjectsByType<RestaurantTable>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).First(t=>t.TableId>0);
            selection.TrySelectForTest(restoredTable);yield return new WaitForSecondsRealtime(.3f);
            foreach(int width in new[]{1280,1920})
            {
                Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
                if(!CheckHeader(header,out error)||FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible!=true||!view.IsPanelVisible){Finish(false,"Actividad V21/E5.5: "+error);yield break;}
                yield return Capture("actividad-contexto-"+width+".png");
            }
            feed.ClearForNewService();yield return new WaitForSecondsRealtime(.3f);
            if(view.IsCriticalIndicatorVisible||view.Entries.Count!=0){Finish(false,"Sin críticos permanece una alerta obsoleta");yield break;}
            if(!Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
            if(view.IsCriticalIndicatorVisible||view.IsPanelVisible){Finish(false,"Sin críticos sigue el indicador al ocultar el panel");yield break;}
            report.checks.Add("Actividad: cuatro filtros, crítico oculto sin modal, agrupación con dos destinos reales y antispam conservado");
            report.checks.Add("Actividad: selección de entradas, destino ausente explicado, comanda consultiva y contexto derecho independiente");
            report.checks.Add("Actividad: feed restaurado mediante Universal SaveGame; V21/E5.5 y paneles a 1280/1920 sin segunda autoridad");
            report.checks.Add("Actividad: Tab, Submit y foco sobreviven al refresco; Esc cierra ayuda sin perder contexto");
        }
        finally
        {
            feed.RestoreSnapshot(original,null,out _);if(bridge!=null)bridge.enabled=bridgeBefore;clock.SetPaused(pausedBefore);view.DismissModal();
        }
    }
}
