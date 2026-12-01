using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Opt-in executable QA only. Invalid requests must leave canonical state intact.
public sealed partial class BistroBuilderApprovedStartupProbe
{
    private float? pressureTextScaleBefore;
    private void RestoreMenuPressurePreferences()
    {
        if(!pressureTextScaleBefore.HasValue)return;
        BistroBuilderHudAppearance.SetTextScale(pressureTextScaleBefore.Value);pressureTextScaleBefore=null;
    }
    private IEnumerator CheckMenuPressure(RectTransform header)
    {
        report.phase="All-menu invalid input and navigation pressure";
        pressureTextScaleBefore=BistroBuilderHudAppearance.TextScale;
        var clock=FindFirstObjectByType<GameClock>();bool wasPaused=clock.IsPaused;clock.SetPaused(true);
        var warehouse=FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();
        var finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        long cash=finance.CurrentBalanceCents;string inventory=InventoryFingerprint(warehouse.InventoryService);long policy=warehouse.PlanningService.PolicyRevision;
        if(!Click(header.Find("BBNav_Inventario")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        var inv=FindFirstObjectByType<BistroBuilderInventarioView>();inv.SetSection(0);yield return new WaitForSecondsRealtime(.2f);
        foreach(string label in new[]{"Stock bajo","Todos"})
        {
            var dropdown=inv.GetComponentsInChildren<TMP_Dropdown>().First(d=>d.name=="Estado de existencias");
            if(!Click(dropdown,out error)){Finish(false,"PRESSURE dropdown: "+error);yield break;}yield return new WaitForSecondsRealtime(.15f);
            var option=dropdown.GetComponentsInChildren<Toggle>().FirstOrDefault(t=>t.gameObject.activeInHierarchy&&t.GetComponentInChildren<TMP_Text>()?.text==label);
            if(!Click(option,out error)){Finish(false,"PRESSURE dropdown option "+label+": "+error);yield break;}yield return new WaitForSecondsRealtime(.2f);
            var expected=new System.Collections.Generic.List<BistroBuilderInventoryWarehouseIngredientSnapshot>();
            warehouse.CopyIngredientsTo(expected,(BistroBuilderInventoryWarehouseFilter)(label=="Todos"?0:1),BistroBuilderInventoryWarehouseSort.Name,"",out error);
            if(!ManagementCheck(inv.VisibleRowCount==Math.Min(3,expected.Count),"PRESSURE Inventario: selector nativo '"+label+"' abierto y elegido por raycast filtra datos canónicos"))yield break;
        }
        if(!ManagementPress(inv,"Editar mínimo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        foreach(string invalid in new[]{"","abc","-1","NaN","Infinity","1e309","99999999999999999999999999999"})
        {
            ManagementInput(inv,"Cantidad mínima").text=invalid;if(!ManagementPress(inv,"Guardar mínimo"))yield break;yield return new WaitForSecondsRealtime(.1f);
            if(!ManagementCheck(inv.HasModal&&warehouse.PlanningService.PolicyRevision==policy&&InventoryFingerprint(warehouse.InventoryService)==inventory,"PRESSURE Inventario: mínimo inválido '"+invalid+"' rechazado sin movimiento ni cambio de política"))yield break;
        }
        yield return Capture("presion-inventario-minimo-invalido.png");if(!ManagementPress(inv,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementPress(inv,"Corregir existencias"))yield break;yield return new WaitForSecondsRealtime(.1f);
        foreach(string invalid in new[]{"","abc","-1","0","NaN","Infinity","1e309","99999999999999999999999999999"})
        {
            ManagementInput(inv,"Cantidad de corrección").text=invalid;if(!ManagementPress(inv,"Revisar corrección"))yield break;yield return new WaitForSecondsRealtime(.1f);
            if(!ManagementCheck(inv.HasModal&&ManagementButton(inv,"Confirmar corrección")==null&&InventoryFingerprint(warehouse.InventoryService)==inventory,"PRESSURE Inventario: corrección inválida '"+invalid+"' no llega a confirmación"))yield break;
        }
        if(!ManagementPress(inv,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!Click(header.Find("BBNav_Proveedores")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        var providers=FindFirstObjectByType<BistroBuilderProveedoresView>();providers.SetSection(1);yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementPress(providers,"Editar paquetes"))yield break;yield return new WaitForSecondsRealtime(.1f);
        var orders=FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();string purchases=JsonUtility.ToJson(orders.CreateSnapshot());
        foreach(string invalid in new[]{"","abc","-1","0","1.5","NaN","2147483648"})
        {
            ManagementInput(providers,"Número de paquetes").text=invalid;if(!ManagementPress(providers,"Aplicar paquetes"))yield break;yield return new WaitForSecondsRealtime(.1f);
            if(!ManagementCheck(providers.HasModal&&JsonUtility.ToJson(orders.CreateSnapshot())==purchases,"PRESSURE Proveedores: paquetes inválidos '"+invalid+"' no crean ni alteran pedidos"))yield break;
        }
        yield return Capture("presion-proveedores-paquetes-invalidos.png");if(!ManagementPress(providers,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!Click(header.Find("BBNav_Reservas")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        var view=FindFirstObjectByType<BistroBuilderReservasView>();var facade=FindFirstObjectByType<BistroBuilderReservationPlayerFacade>();var authority=FindFirstObjectByType<BistroBuilderReservationService>();
        view.SelectDay(facade.CurrentDayIndex+1);yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementPress(view,"Nueva reserva"))yield break;yield return new WaitForSecondsRealtime(.2f);
        int records=authority.ReservationCount;
        string[][] invalidReservations={
            new[]{"   ","2","14:00","90"},new[]{"Prueba","0","14:00","90"},new[]{"Prueba","-1","14:00","90"},new[]{"Prueba","13","14:00","90"},
            new[]{"Prueba","2.5","14:00","90"},new[]{"Prueba","2147483648","14:00","90"},new[]{"Prueba","2","24:00","90"},new[]{"Prueba","2","12:60","90"},
            new[]{"Prueba","2","abc","90"},new[]{"Prueba","2","14:00","0"},new[]{"Prueba","2","14:00","-1"},new[]{"Prueba","2","14:00","abc"},new[]{"Prueba","2","14:00","2147483648"}
        };
        foreach(var invalid in invalidReservations)
        {
            ManagementInput(view,"Nombre de la reserva").text=invalid[0];ManagementInput(view,"Comensales").text=invalid[1];ManagementInput(view,"Hora de llegada").text=invalid[2];ManagementInput(view,"Duración de la reserva").text=invalid[3];
            if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.1f);
            if(!ManagementCheck(!view.HasModal&&authority.ReservationCount==records,"PRESSURE Reservas: '"+string.Join(" / ",invalid)+"' rechazada sin crear registros"))yield break;
        }
        yield return Capture("presion-reservas-formulario-invalido.png");
        ManagementInput(view,"Nombre de la reserva").text="Reserva con notas extensas";ManagementInput(view,"Comensales").text="2";ManagementInput(view,"Hora de llegada").text="14:00";ManagementInput(view,"Duración de la reserva").text="90";ManagementInput(view,"Notas de la reserva").text=new string('W',BistroBuilderReservationEngine.MaximumNotesLength);
        if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.2f);
        var review=view.GetComponentsInChildren<ScrollRect>().FirstOrDefault(s=>s.name=="Revisión de la reserva");
        if(!ManagementCheck(view.HasModal&&review!=null&&review.content.rect.height>review.viewport.rect.height&&authority.ReservationCount==records,"PRESSURE Reservas: notas de longitud máxima se revisan completas con scroll sin crear registros"))yield break;
        review.verticalNormalizedPosition=0;yield return Capture("presion-reservas-notas-maximas.png");
        if(!ManagementPress(view,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        // Native discard confirmation is exercised, rather than resetting the view.
        if(!ManagementPress(view,"Descartar formulario"))yield break;yield return new WaitForSecondsRealtime(.1f);if(!ManagementPress(view,"Confirmar"))yield break;yield return new WaitForSecondsRealtime(.2f);
        var staff=FindFirstObjectByType<BistroBuilderStaffPlayerFacade>();
        if(!ManagementCheck(!staff.TryHireCandidate("__missing_candidate__",out _,out _)&&!staff.TryDismissEmployee("__missing_employee__",out _,out _),"PRESSURE Personal: identidades retiradas no contratan ni despiden empleados"))yield break;
        var save=FindFirstObjectByType<BistroBuilderSaveGameService>();
        if(!ManagementCheck(!save.TrySaveSlot(-1,"Invalid slot",out _)&&!save.TryLoadSlot(-1,out _)&&!save.IsBusy,"PRESSURE Opciones: ranuras inválidas rechazadas sin operación de disco"))yield break;
        if(!ManagementCheck(finance.CurrentBalanceCents==cash&&InventoryFingerprint(warehouse.InventoryService)==inventory&&JsonUtility.ToJson(orders.CreateSnapshot())==purchases,"PRESSURE Formularios: todos los errores preservan Caja, inventario y pedidos"))yield break;
        string[] menus={"Personal","Carta","Inventario","Proveedores","Reservas","Economia","Marketing","Reputacion","Opciones","Actividad"};
        float originalScale=BistroBuilderHudAppearance.TextScale;
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            foreach(float scale in new[]{1f,1.25f,1.5f})
            {
                BistroBuilderHudAppearance.SetTextScale(scale);yield return new WaitForSecondsRealtime(.15f);
                foreach(string menu in menus)
                {
                    if(!Click(header.Find("BBNav_"+menu)?.GetComponent<Button>(),out error)){Finish(false,"PRESSURE "+menu+": "+error);yield break;}
                    // Pixel-size assertions concern the resting artwork. The
                    // approved 0.28 s V30 rebound deliberately scales the icon.
                    yield return new WaitForSecondsRealtime(BistroBuilderV30ButtonMotion.DurationSeconds+.05f);
                    if(!ManagementCheck(CheckHeader(header,out error)&&FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible==true,"PRESSURE Navegación "+menu+" · "+width+" · texto "+(scale*100)+" % conserva V21/E5.5: "+error))yield break;
                    if(!ManagementCheck(FindObjectsByType<BistroBuilderManagementView>(FindObjectsSortMode.None).Count(v=>v.IsOpen)<=1,"PRESSURE "+menu+": no coexisten paneles 03–05 activos"))yield break;
                    foreach(var scroll in FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
                    {
                        if(!scroll.gameObject.activeInHierarchy||scroll.content==null)continue;
                        scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=1;
                        var point=scroll.content.anchoredPosition;
                        if(float.IsNaN(point.x)||float.IsNaN(point.y)||float.IsInfinity(point.x)||float.IsInfinity(point.y)){Finish(false,"Invalid native scroll geometry: "+scroll.name);yield break;}
                    }
                }
            }
        }
        BistroBuilderHudAppearance.SetTextScale(originalScale);Screen.SetResolution(1280,720,FullScreenMode.Windowed);clock.SetPaused(wasPaused);
        report.checks.Add("PRESSURE 60 aperturas por raycast, diez menús, dos resoluciones, tres tamaños de texto y desplazamientos extremos sin geometría inválida");
    }
}
