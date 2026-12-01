using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private Button ManagementButton(BistroBuilderManagementView view,string name)=>view.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==name&&b.gameObject.activeInHierarchy);
    private bool ManagementPress(BistroBuilderManagementView view,string name)
    {if(Click(ManagementButton(view,name),out var error))return true;Finish(false,name+" · "+error);return false;}
    private TMP_InputField ManagementInput(BistroBuilderManagementView view,string name)=>view.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name==name&&f.gameObject.activeInHierarchy);
    private bool ManagementCheck(bool condition,string text)
    {if(!condition){Finish(false,text);return false;}report.checks.Add(text);return true;}
    private string InventoryFingerprint(BistroBuilderInventoryService inventory)
    {if(!inventory.TryCaptureRuntimeSnapshot(out var snapshot,out var error))throw new InvalidOperationException(error);return JsonUtility.ToJson(snapshot);}
    private bool CheckFreshReservationTopology()
    {
        var general=FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var availability=FindFirstObjectByType<BistroBuilderReservationAvailabilityService>();
        var registry=FindFirstObjectByType<RestaurantTableRegistry>();
        var tables=new List<BistroBuilderReservationTableAvailability>();
        availability.CopyAvailableTables(new BistroBuilderReservationDraft{guestName="Fresh opening topology",partySize=2,dayIndex=general.DayIndex+1,arrivalMinute=840,durationMinutes=90},"",tables);
        return ManagementCheck(registry.RegisteredTableCount==10&&tables.Count==10,"Fresh normal opening exposes all ten published dining tables to Reservations before any Load or earlier menu tests");
    }
    private IEnumerator CheckManagement(RectTransform header)
    {
        var save=FindFirstObjectByType<BistroBuilderSaveGameService>();var clock=FindFirstObjectByType<GameClock>();bool paused=clock.IsPaused;clock.SetPaused(true);
        int rollback=Enumerable.Range(940,30).FirstOrDefault(s=>!save.SlotExists(s));int checkpoint=Enumerable.Range(rollback+1,970-rollback-1).FirstOrDefault(s=>!save.SlotExists(s));
        if(!ManagementCheck(rollback>0&&checkpoint>0,"03–05 QA reserves two unused Universal SaveGame slots"))yield break;
        if(!save.TrySaveSlot(rollback,"03–05 QA rollback",out var error)){Finish(false,error);yield break;}while(save.IsBusy)yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(save.LastResult?.Succeeded==true,"03–05 baseline saved through the real persistence service"))yield break;
        yield return CheckInventoryNative(header);if(finished)yield break;
        yield return CheckSuppliersNative(header);if(finished)yield break;
        yield return CheckReservationsNative(header);if(finished)yield break;
        var inv=FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();var po=FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();var reservations=FindFirstObjectByType<BistroBuilderReservationService>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        var baseInventory=InventoryFingerprint(inv.InventoryService);var baseOrders=JsonUtility.ToJson(po.CreateSnapshot());var baseReservations=JsonUtility.ToJson(reservations.CreateSnapshot());long balance=finance.CurrentBalanceCents;
        if(!save.TrySaveSlot(checkpoint,"03–05 QA checkpoint",out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(save.LastResult?.Succeeded==true,"Combined inventory, orders, reservations and Finance checkpoint saved"))yield break;
        var ingredientRows=new List<BistroBuilderInventoryWarehouseIngredientSnapshot>();inv.CopyIngredientsTo(ingredientRows,BistroBuilderInventoryWarehouseFilter.All,BistroBuilderInventoryWarehouseSort.Name,"",out error);
        inv.TryAdjustStock(ingredientRows[0].IngredientId,1000,BistroBuilderInventoryManualAdjustmentReason.InventoryCorrection,"Observable mutation after checkpoint",out _,out error);
        var active=reservations.CreateSnapshot().reservations.FirstOrDefault(r=>BistroBuilderReservasView.CanCancel(r.status));if(active!=null)reservations.TryCancel(active.reservationId,out _,out _);
        if(!ManagementCheck(InventoryFingerprint(inv.InventoryService)!=baseInventory,"Observable inventory mutation precedes the real Load"))yield break;
        if(!save.TryLoadSlot(checkpoint,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return new WaitForSecondsRealtime(.1f);yield return new WaitForSecondsRealtime(.5f);
        if(!ManagementCheck(save.LastResult?.Succeeded==true&&InventoryFingerprint(inv.InventoryService)==baseInventory&&JsonUtility.ToJson(po.CreateSnapshot())==baseOrders&&JsonUtility.ToJson(reservations.CreateSnapshot())==baseReservations&&finance.CurrentBalanceCents==balance,"Universal Load restores exact inventory, purchase orders, reservation records and cash without duplicates"))yield break;
        if(!save.TryLoadSlot(rollback,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(save.LastResult?.Succeeded==true,"03–05 integration test restores its original game via Universal Load"))yield break;
        foreach(int slot in new[]{checkpoint,rollback}){if(!save.TryDeleteSlot(slot,out error)){Finish(false,error);yield break;}while(save.IsBusy)yield return new WaitForSecondsRealtime(.1f);}
        clock.SetPaused(paused);
        report.checks.Add("03–05 temporary test slots removed; original clock pause restored");
    }
    private IEnumerator CheckInventoryNative(RectTransform header)
    {
        report.phase="Inventario native views and real adjustments";
        if(!Click(header.Find("BBNav_Inventario")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.4f);
        var view=FindFirstObjectByType<BistroBuilderInventarioView>();var warehouse=FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();
        if(!ManagementCheck(view!=null&&view.IsOpen&&warehouse!=null,"Inventario 03 opens from real V21 with its canonical warehouse"))yield break;
        string[] sections={"Existencias","Alertas de stock","Movimientos","Recepciones"};
        foreach(int width in new[]{1280,1920})
        {Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
         for(int i=0;i<sections.Length;i++){if(!ManagementPress(view,sections[i]))yield break;yield return new WaitForSecondsRealtime(.25f);if(!ManagementGeometry(view,header,"Inventario "+sections[i]))yield break;yield return Capture("inventario-"+i+"-"+width+".png");}}
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
        if(!ManagementPress(view,"Existencias"))yield break;yield return new WaitForSecondsRealtime(.25f);
        var rows=new List<BistroBuilderInventoryWarehouseIngredientSnapshot>();warehouse.CopyIngredientsTo(rows,BistroBuilderInventoryWarehouseFilter.All,BistroBuilderInventoryWarehouseSort.Name,"",out error);
        if(!ManagementCheck(rows.Count>0,"Inventory consultation displays actual registered ingredients"))yield break;
        var item=rows.First(r=>r.IngredientId==view.SelectedIngredientId);long cash=finance.CurrentBalanceCents;long inventoryRevision=item.InventoryRevision;
        if(!ManagementPress(view,"Editar mínimo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        ManagementInput(view,"Cantidad mínima").text="0";if(!ManagementPress(view,"Guardar mínimo"))yield break;yield return new WaitForSecondsRealtime(.2f);
        warehouse.TryGetIngredient(item.IngredientId,out var minimum,out _);
        if(!ManagementCheck(minimum.MinimumStockCanonicalMilliUnits==0&&minimum.InventoryRevision==inventoryRevision&&finance.CurrentBalanceCents==cash,"Minimum zero changes planning without a physical movement or cash debit"))yield break;
        if(!ManagementPress(view,"Corregir existencias"))yield break;yield return new WaitForSecondsRealtime(.1f);
        ManagementInput(view,"Cantidad de corrección").text="-1";if(!ManagementPress(view,"Revisar corrección"))yield break;yield return new WaitForSecondsRealtime(.1f);
        warehouse.TryGetIngredient(item.IngredientId,out var rejected,out _);
        if(!ManagementCheck(view.HasModal&&rejected.InventoryRevision==inventoryRevision,"Negative correction quantity rejected without inventory mutation"))yield break;
        ManagementInput(view,"Cantidad de corrección").text="1";ManagementInput(view,"Nota de corrección").text="Native integration QA";
        if(!ManagementPress(view,"Revisar corrección"))yield break;yield return new WaitForSecondsRealtime(.1f);yield return Capture("inventario-confirmar-correccion.png");
        warehouse.TryGetIngredient(item.IngredientId,out var before,out _);var confirm=ManagementButton(view,"Confirmar corrección");
        if(!ManagementPress(view,"Confirmar corrección"))yield break;confirm.onClick.Invoke();yield return new WaitForSecondsRealtime(.25f);
        warehouse.TryGetIngredient(item.IngredientId,out var after,out _);BistroBuilderInventarioView.Parse("1",item.IngredientId,false,out long delta,out _);
        if(!ManagementCheck(after.OnHandCanonicalMilliUnits-before.OnHandCanonicalMilliUnits==delta&&after.AvailableCanonicalMilliUnits==after.OnHandCanonicalMilliUnits-after.ReservedCanonicalMilliUnits&&finance.CurrentBalanceCents==cash,"Native correction commits exactly once; available equals physical minus reserved and cash is unchanged"))yield break;
        if(!ManagementPress(view,"Corregir existencias"))yield break;yield return new WaitForSecondsRealtime(.1f);ManagementInput(view,"Cantidad de corrección").text="1";
        if(!ManagementPress(view,"Revisar corrección"))yield break;yield return new WaitForSecondsRealtime(.1f);
        warehouse.TryAdjustStock(item.IngredientId,1000,BistroBuilderInventoryManualAdjustmentReason.InventoryCorrection,"Concurrent stock change",out _,out error);warehouse.TryGetIngredient(item.IngredientId,out var changed,out _);
        if(!ManagementPress(view,"Confirmar corrección"))yield break;yield return new WaitForSecondsRealtime(.1f);warehouse.TryGetIngredient(item.IngredientId,out var unchanged,out _);
        if(!ManagementCheck(view.HasModal&&changed.OnHandCanonicalMilliUnits==unchanged.OnHandCanonicalMilliUnits,"Stale inventory review is rejected and does not apply an obsolete correction"))yield break;
        if(!Click(header.Find("BBNav_Reservas")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(view.IsOpen&&view.HasModal,"Navigation cannot bypass an inventory confirmation"))yield break;
        if(!ManagementPress(view,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementPress(view,"Movimientos"))yield break;yield return new WaitForSecondsRealtime(.2f);
        var search=ManagementInput(view,"Buscar movimiento");search.text="__no_matching_movement__";search.DeactivateInputField();yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(view.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Sin movimientos"),"Inventory movement search shows an explicit empty state"))yield break;
        yield return Capture("inventario-movimientos-vacios.png");
        if(!ManagementPress(view,"Recepciones"))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(ManagementInput(view,"Buscar recepción").text=="","Inventory receipts have an independent search from movements"))yield break;
        if(!ManagementPress(view,"Movimientos"))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(ManagementInput(view,"Buscar movimiento").text=="__no_matching_movement__","Returning to movements retains its own search"))yield break;
        ManagementInput(view,"Buscar movimiento").text="";yield return new WaitForSecondsRealtime(.2f);
    }
    private bool ManagementGeometry(BistroBuilderManagementView view,RectTransform header,string label)
    {
        Canvas.ForceUpdateCanvases();if(!CheckHeader(header,out var error)){Finish(false,error);return false;}
        var hud=FindFirstObjectByType<BistroBuilderAnimatedHud>();var root=(RectTransform)view.transform;var corners=new Vector3[4];root.GetWorldCorners(corners);
        var owner=view.GetComponentInParent<Canvas>().rootCanvas;var camera=owner.renderMode==RenderMode.ScreenSpaceOverlay?null:owner.worldCamera;
        float bottom=RectTransformUtility.WorldToScreenPoint(camera,corners[0]).y,top=RectTransformUtility.WorldToScreenPoint(camera,corners[1]).y;
        if(!ManagementCheck(view.IsOpen&&hud?.IsVisible==true&&bottom>=BistroBuilderHudAppearance.FooterHeight-.5f&&top<=Screen.height-BistroBuilderHudAppearance.HeaderHeight+.5f,label+" preserves V21/E5.5 and the usable viewport at "+Screen.width+" ("+bottom.ToString("F1")+"–"+top.ToString("F1")+")"))return false;
        foreach(var scroll in view.GetComponentsInChildren<ScrollRect>())if(!ManagementCheck(scroll.viewport!=null&&scroll.viewport.GetComponent<RectMask2D>()!=null&&scroll.viewport.GetComponent<Mask>()==null,label+" uses a masked native scroll: "+scroll.name))return false;
        return true;
    }
    private IEnumerator CheckSuppliersNative(RectTransform header)
    {
        report.phase="Proveedores native catalog, quote, logistics, receiving and Finance";
        if(!Click(header.Find("BBNav_Proveedores")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.4f);
        var view=FindFirstObjectByType<BistroBuilderProveedoresView>();var orders=FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();var progression=FindFirstObjectByType<BistroBuilderSupplierProgressionService>();var commercial=FindFirstObjectByType<BistroBuilderSupplierCommercialIntelligenceService>();var finance=FindFirstObjectByType<BistroBuilderFinanceService>();var warehouse=FindFirstObjectByType<BistroBuilderInventoryWarehouseService>();
        if(!ManagementCheck(view!=null&&view.IsOpen,"Proveedores 04 opens from the real V21 header"))yield break;
        string[] sections={"Proveedores","Catálogo","Compra inteligente","Pedidos"};
        foreach(int width in new[]{1280,1920})
        {Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
        for(int i=0;i<sections.Length;i++){if(!ManagementPress(view,sections[i]))yield break;yield return new WaitForSecondsRealtime(.25f);if(i==2){if(!ManagementPress(view,"Actualizar análisis"))yield break;yield return new WaitForSecondsRealtime(.2f);}if(!ManagementGeometry(view,header,"Proveedores "+sections[i]))yield break;yield return Capture("proveedores-"+i+"-"+width+".png");}}
        if(!ManagementCheck(view.SmartReport?.plans.Count==3,"Smart purchase displays all three plans from the existing engine"))yield break;
        var database=Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        var choice=database.Suppliers.Where(s=>s!=null&&s.isActive&&progression.IsSupplierUnlocked(s.SupplierId)).SelectMany(s=>s.baseOffers.Where(o=>o!=null&&o.isActive).Select(o=>new{s,o})).First(x=>commercial.TryGetCommercialQuote(x.o.SupplierOfferId,out var q)&&q.availableForNewOrders&&q.effectivePriceCents>0);
        commercial.TryGetCommercialQuote(choice.o.SupplierOfferId,out var quote);
        warehouse.TryGetIngredient(choice.o.ingredientId,out var planningBefore,out _);
        if(!warehouse.TrySetMinimumStock(choice.o.ingredientId,planningBefore.OnHandCanonicalMilliUnits*10+1000000,out error)){Finish(false,error);yield break;}
        view.SetSection(2);view.RefreshAnalysis();yield return new WaitForSecondsRealtime(.25f);
        var viable=view.SmartReport.plans.FirstOrDefault(p=>p.ingredientsRecommended>0&&!p.containsMinimumOrderGap);
        if(!ManagementCheck(viable!=null,"Smart purchase builds a populated viable plan from a real stock minimum"))yield break;
        if(!ManagementPress(view,"Estrategia "+viable.strategy))yield break;yield return new WaitForSecondsRealtime(.2f);
        foreach(int width in new[]{1280,1920}){Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);yield return Capture("proveedores-compra-con-propuesta-"+width+".png");}
        var previousOrderIds=orders.CreateSnapshot().orders.Select(o=>o.purchaseOrderId).ToArray();long smartCash=finance.CurrentBalanceCents;
        if(!ManagementPress(view,"Revisar borradores"))yield break;yield return new WaitForSecondsRealtime(.1f);yield return Capture("proveedores-preparar-borradores.png");var prepare=ManagementButton(view,"Confirmar");
        if(!ManagementPress(view,"Confirmar"))yield break;prepare.onClick.Invoke();yield return new WaitForSecondsRealtime(.2f);
        var smartDrafts=orders.CreateSnapshot().orders.Where(o=>!previousOrderIds.Contains(o.purchaseOrderId)).ToArray();
        if(!ManagementCheck(smartDrafts.Length==viable.supplierCount&&smartDrafts.All(o=>o.IsEditable)&&finance.CurrentBalanceCents==smartCash,"Smart review creates exactly one draft per supplier, including a duplicate callback, without charging cash"))yield break;
        foreach(var draftOrder in smartDrafts)if(!orders.TryCancelOrder(draftOrder.purchaseOrderId,"QA removes its unconfirmed smart draft",out _,out error)){Finish(false,error);yield break;}
        if(!warehouse.TrySetMinimumStock(choice.o.ingredientId,planningBefore.MinimumStockCanonicalMilliUnits,out error)){Finish(false,error);yield break;}
        view.SetSection(2);view.RefreshAnalysis();yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(!view.ReportIsStale,"A refreshed smart report begins with the current canonical revisions"))yield break;
        if(!warehouse.TrySetMinimumStock(choice.o.ingredientId,planningBefore.MinimumStockCanonicalMilliUnits+1000,out error)){Finish(false,error);yield break;}
        yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(view.ReportIsStale&&ManagementButton(view,"Revisar borradores")?.IsInteractable()==false,"Changed stock policy invalidates the smart report and disables obsolete preparation"))yield break;
        if(!warehouse.TrySetMinimumStock(choice.o.ingredientId,planningBefore.MinimumStockCanonicalMilliUnits,out error)){Finish(false,error);yield break;}
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
        view.ShowIngredient(choice.o.ingredientId);yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementPress(view,"Oferta "+choice.o.SupplierOfferId))yield break;yield return new WaitForSecondsRealtime(.2f);
        long min=Math.Max(1,choice.o.minimumPackageCount),step=Math.Max(1,choice.o.orderIncrement),required=(choice.s.minimumOrderValueCents+quote.effectivePriceCents-1)/quote.effectivePriceCents;
        int count=(int)(min+Math.Max(0,(required-min+step-1)/step)*step);
        if(!ManagementPress(view,"Editar paquetes"))yield break;yield return new WaitForSecondsRealtime(.1f);ManagementInput(view,"Número de paquetes").text=count.ToString();if(!ManagementPress(view,"Aplicar paquetes"))yield break;yield return new WaitForSecondsRealtime(.2f);
        long balance=finance.CurrentBalanceCents;warehouse.TryGetIngredient(choice.o.ingredientId,out var stockBefore,out _);
        if(!ManagementPress(view,"Añadir al borrador"))yield break;yield return new WaitForSecondsRealtime(.3f);
        string orderId=view.SelectedOrderId;
        if(!ManagementCheck(orders.TryGetOrder(orderId,out var draft)&&draft.IsEditable&&draft.draftLines.Any(l=>l.supplierOfferId==choice.o.SupplierOfferId&&l.packageCount==count)&&finance.CurrentBalanceCents==balance,"Catalog creates an editable canonical draft with exact pack increments and no cash debit"))yield break;
        view.ShowOrder(orderId);yield return new WaitForSecondsRealtime(.3f);
        if(!ManagementPress(view,"Revisar pedido"))yield break;yield return new WaitForSecondsRealtime(.1f);yield return Capture("proveedores-confirmar-compra.png");
        if(!ManagementPress(view,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(finance.CurrentBalanceCents==balance,"Dismissing purchase review neither confirms nor charges cash"))yield break;
        if(!ManagementPress(view,"Revisar pedido"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!orders.TrySetDraftLine(orderId,choice.o.SupplierOfferId,count+(int)step,out _,out error)){Finish(false,error);yield break;}
        if(!ManagementPress(view,"Confirmar compra"))yield break;yield return new WaitForSecondsRealtime(.1f);orders.TryGetOrder(orderId,out var obsolete);
        if(!ManagementCheck(view.HasModal&&obsolete.IsEditable&&finance.CurrentBalanceCents==balance,"A concurrently edited purchase cannot be confirmed from an obsolete quote"))yield break;
        yield return Capture("proveedores-cotizacion-obsoleta.png");if(!ManagementPress(view,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!orders.TrySetDraftLine(orderId,choice.o.SupplierOfferId,count,out _,out error)){Finish(false,error);yield break;}
        if(!ManagementPress(view,"Revisar pedido"))yield break;yield return new WaitForSecondsRealtime(.1f);var confirm=ManagementButton(view,"Confirmar compra");
        if(!ManagementPress(view,"Confirmar compra"))yield break;confirm.onClick.Invoke();yield return new WaitForSecondsRealtime(.3f);
        orders.TryGetOrder(orderId,out var confirmed);warehouse.TryGetIngredient(choice.o.ingredientId,out var afterConfirm,out _);
        if(!ManagementCheck(confirmed.status!=BistroBuilderPurchaseOrderStatus.Draft&&confirmed.confirmedLines.Count>0&&finance.CurrentBalanceCents==balance&&afterConfirm.OnHandCanonicalMilliUnits==stockBefore.OnHandCanonicalMilliUnits,"Purchase confirmation freezes the order exactly once without premature cash or stock changes"))yield break;
        var logistics=FindFirstObjectByType<BistroBuilderSupplierLogisticsService>();var delivery=FindFirstObjectByType<BistroBuilderSupplierDeliveryPresentationService>();var bridge=FindFirstObjectByType<BistroBuilderSupplierReceivingBridge23L>();var game=FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        logistics.TryPlanConfirmedOrders(out _,out error);if(!logistics.TryGetPlanByOrder(orderId,out var plan)){Finish(false,"No canonical logistics plan: "+error);yield break;}
        var date=new DateTime(game.CalendarYear,game.CalendarMonth,game.CalendarDay);int target=plan.plannedDeliveryGameDay+2;date=date.AddDays(target-game.DayIndex);
        if(!game.TrySetCalendar(target,date.Year,date.Month,date.Day)||!FindFirstObjectByType<BistroBuilderSupplierMarketService>().TryAdvanceToGameDay(target,out error)||!logistics.TryAdvanceToGameDay(target,out error)){Finish(false,"Advance canonical delivery calendar: "+error);yield break;}
        yield return new WaitForSecondsRealtime(.2f);
        warehouse.TryGetIngredient(choice.o.ingredientId,out var beforeReceiving,out _);
        long beforeDispatch=finance.CurrentBalanceCents;BistroBuilderSupplierReceivingHandoff handoff=null;void Remember(BistroBuilderSupplierReceivingHandoff h){if(h.purchaseOrderId==orderId)handoff=h;}
        delivery.ReceivingHandoffReady+=Remember;
        if(!delivery.HasActivePresentation&&!delivery.TryStartDelivery(orderId,out _,out error)){delivery.ReceivingHandoffReady-=Remember;Finish(false,"Physical delivery start: "+error);yield break;}
        // It may already have auto-started in Update. The ledger amount is
        // checked from its canonical order source, not inferred from timing.
        yield return new WaitForSecondsRealtime(.3f);view.Close();yield return Capture("proveedores-entrega-fisica.png");
        float end=Time.realtimeSinceStartup+100;
        while(Time.realtimeSinceStartup<end&&orders.TryGetOrder(orderId,out var pending)&&pending.status!=BistroBuilderPurchaseOrderStatus.Delivered)yield return new WaitForSecondsRealtime(.1f);
        delivery.ReceivingHandoffReady-=Remember;orders.TryGetOrder(orderId,out var delivered);warehouse.TryGetIngredient(choice.o.ingredientId,out var afterDelivery,out _);
        long purchased=delivered.confirmedLines.Where(l=>l.ingredientId==choice.o.ingredientId).Sum(l=>l.totalNetQuantityMicrounits/1000L);
        if(!ManagementCheck(delivered.status==BistroBuilderPurchaseOrderStatus.Delivered&&afterDelivery.OnHandCanonicalMilliUnits-beforeReceiving.OnHandCanonicalMilliUnits==purchased,"Actual native vehicle/driver handoff completes the order and adds the exact purchased stock once"))yield break;
        var payment=finance.CreateSnapshot().transactions.Where(t=>t.sourceSystemId==BistroBuilderSupplierPurchaseFinancePolicy.SourceSystemId&&t.sourceReferenceId==orderId).ToList();
        if(!ManagementCheck(payment.Count==1&&payment[0].kind==BistroBuilderFinanceTransactionKind.Debit&&payment[0].amountCents==delivered.totalCents,"Supplier dispatch debits the canonical ledger exactly once for the frozen order total"))yield break;
        long paidBalance=finance.CurrentBalanceCents;var physical=afterDelivery.OnHandCanonicalMilliUnits;
        if(!ManagementCheck(handoff!=null&&bridge.TryAcceptHandoff(handoff,out _,out _,out error),"Canonical receiving handoff accepts an idempotent replay"))yield break;
        warehouse.TryGetIngredient(choice.o.ingredientId,out var replay,out _);
        if(!ManagementCheck(replay.OnHandCanonicalMilliUnits==physical&&finance.CurrentBalanceCents==paidBalance,"Receiving replay never duplicates stock or supplier cash debits"))yield break;
        var receipts=new List<BistroBuilderInventoryWarehouseReceiptSnapshot>();warehouse.CopyReceiptsTo(receipts,500,out error);
        if(!ManagementCheck(receipts.Any(r=>r.ReceiptId==delivered.deliveryReceiptId),"Delivered supplier order is visible in canonical Inventory Recepciones"))yield break;
        if(!Click(header.Find("BBNav_Inventario")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);var inv=FindFirstObjectByType<BistroBuilderInventarioView>();inv.SetSection(3);yield return new WaitForSecondsRealtime(.3f);yield return Capture("inventario-recepcion-real.png");
        var receiptSearch=ManagementInput(inv,"Buscar recepción");receiptSearch.text=choice.s.displayName;receiptSearch.DeactivateInputField();yield return new WaitForSecondsRealtime(.2f);bool supplierSearchWorks=inv.VisibleRowCount>0;
        receiptSearch=ManagementInput(inv,"Buscar recepción");receiptSearch.text=delivered.displayCode;receiptSearch.DeactivateInputField();yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(supplierSearchWorks&&inv.VisibleRowCount>0&&ManagementButton(inv,"Recepción "+delivered.deliveryReceiptId)!=null&&inv.GetComponentsInChildren<TMP_Text>().Any(t=>t.name=="Identidad"&&t.text.StartsWith(choice.s.displayName)&&t.text.Contains(delivered.displayCode)),"Native Inventory renders and searches the actual receipt by supplier name and canonical order reference"))yield break;
        receiptSearch=ManagementInput(inv,"Buscar recepción");receiptSearch.text="";receiptSearch.DeactivateInputField();yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementPress(inv,"Recepción "+delivered.deliveryReceiptId))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementPress(inv,"Movimientos de recepción"))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(inv.VisibleRowCount>0&&ManagementButton(inv,"Quitar filtro recepción")!=null,"Explicit receipt link filters its real stock movements"))yield break;
        if(!ManagementPress(inv,"Quitar filtro recepción"))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!Click(header.Find("BBNav_Proveedores")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        view.ShowOrder(orderId);yield return new WaitForSecondsRealtime(.2f);if(!ManagementPress(view,"Ver recepción"))yield break;yield return new WaitForSecondsRealtime(.3f);
        if(!ManagementCheck(inv.IsOpen&&inv.Section==3&&inv.SelectedReceiptId==delivered.deliveryReceiptId,"The delivered order opens its exact receipt through canonical V21 navigation"))yield break;
    }
    private IEnumerator CheckReservationsNative(RectTransform header)
    {
        report.phase="Reservas native agenda, capacity, edit, cancellation and dirty form guard";
        if(!Click(header.Find("BBNav_Reservas")?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.4f);
        var view=FindFirstObjectByType<BistroBuilderReservasView>();var facade=FindFirstObjectByType<BistroBuilderReservationPlayerFacade>();var authority=FindFirstObjectByType<BistroBuilderReservationService>();var availability=FindFirstObjectByType<BistroBuilderReservationAvailabilityService>();
        if(!ManagementCheck(view!=null&&view.IsOpen,"Reservas 05 opens from V21 with one Agenda y gestión screen"))yield break;
        int originalRecords=authority.ReservationCount;
        foreach(int width in new[]{1280,1920}){Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);if(!ManagementGeometry(view,header,"Reservas Agenda"))yield break;yield return Capture("reservas-agenda-"+width+".png");}
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
        if(!ManagementPress(view,"Día "+(facade.CurrentDayIndex+1)))yield break;yield return new WaitForSecondsRealtime(.25f);
        if(!ManagementPress(view,"Nueva reserva"))yield break;yield return new WaitForSecondsRealtime(.25f);
        ManagementInput(view,"Nombre de la reserva").text="Reserva de integración";ManagementInput(view,"Comensales").text="0";
        if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(!view.HasModal&&authority.ReservationCount==originalRecords,"Invalid reservation party size is rejected without creating a record"))yield break;
        ManagementInput(view,"Comensales").text="2";ManagementInput(view,"Hora de llegada").text="14:00";ManagementInput(view,"Duración de la reserva").text="90";ManagementInput(view,"Notas de la reserva").text="Guardado nativo y asignación automática";
        yield return Capture("reservas-formulario-1280.png");
        if(!Click(header.Find("BBNav_Inventario")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(view.IsOpen&&view.HasModal,"A dirty reservation form blocks cross-module navigation and requests explicit discard"))yield break;
        if(!ManagementPress(view,"Cancelar"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.1f);
        int concurrentBefore=authority.ReservationCount;
        var conflict=new BistroBuilderReservationDraft{guestName="Concurrent capacity probe",partySize=2,dayIndex=view.SelectedDayIndex,arrivalMinute=840,durationMinutes=90};
        if(!facade.TryCreateAndAssign(conflict,out var occupied,out error)){Finish(false,error);yield break;}
        if(!ManagementPress(view,"Confirmar reserva"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementCheck(view.HasModal&&authority.ReservationCount==concurrentBefore+1,"A table occupied after review invalidates the reservation confirmation without creating a second record"))yield break;
        yield return Capture("reservas-disponibilidad-obsoleta.png");
        if(!facade.TryCancel(occupied.reservationId,out error)){Finish(false,error);yield break;}
        if(!ManagementPress(view,"Cerrar diálogo"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.1f);yield return Capture("reservas-revisar.png");int before=authority.ReservationCount;
        var confirm=ManagementButton(view,"Confirmar reserva");if(!ManagementPress(view,"Confirmar reserva"))yield break;confirm.onClick.Invoke();yield return new WaitForSecondsRealtime(.25f);
        string id=view.SelectedReservationId;
        if(!ManagementCheck(authority.ReservationCount==before+1&&facade.TryGetReservation(id,out var created)&&created.tableId>0&&created.partySize==2,"Native reservation review creates one record with an automatically assigned real table"))yield break;
        facade.TryGetReservation(id,out var record);if(!ManagementPress(view,"Editar reserva"))yield break;yield return new WaitForSecondsRealtime(.25f);
        ManagementInput(view,"Nombre de la reserva").text="Reserva editada";ManagementInput(view,"Hora de llegada").text="15:00";
        if(!ManagementPress(view,"Comprobar disponibilidad"))yield break;yield return new WaitForSecondsRealtime(.1f);if(!ManagementPress(view,"Confirmar reserva"))yield break;yield return new WaitForSecondsRealtime(.25f);
        facade.TryGetReservation(id,out var edited);
        if(!ManagementCheck(edited.guestName=="Reserva editada"&&edited.arrivalMinute==900&&authority.ReservationCount==before+1,"Editing reuses the existing reservation identity and revalidates temporal capacity"))yield break;
        var candidates=new List<BistroBuilderReservationTableAvailability>();var draft=new BistroBuilderReservationDraft{guestName="Capacity probe",partySize=2,dayIndex=edited.dayIndex,arrivalMinute=900,durationMinutes=90};availability.CopyAvailableTables(draft,"",candidates);
        if(!ManagementCheck(candidates.All(c=>c.tableId!=edited.tableId),"Overlapping reservation excludes the assigned table through the actual availability service"))yield break;
        if(!ManagementPress(view,"Cancelar reserva"))yield break;yield return new WaitForSecondsRealtime(.1f);
        if(!ManagementPress(view,"Cancelar"))yield break;yield return new WaitForSecondsRealtime(.1f);
        facade.TryGetReservation(id,out var kept);if(!ManagementCheck(kept.status==edited.status,"Dismissing reservation cancellation preserves its state"))yield break;
        if(!ManagementPress(view,"Cancelar reserva"))yield break;yield return new WaitForSecondsRealtime(.1f);if(!ManagementPress(view,"Confirmar"))yield break;yield return new WaitForSecondsRealtime(.25f);
        facade.TryGetReservation(id,out var cancelled);availability.CopyAvailableTables(draft,"",candidates);
        if(!ManagementCheck(cancelled.status==BistroBuilderReservationStatus.Cancelled&&authority.ReservationCount==before+1&&candidates.Any(c=>c.tableId==edited.tableId),"Cancellation retains history and releases the actual table interval"))yield break;
        foreach(BistroBuilderReservationStatus s in Enum.GetValues(typeof(BistroBuilderReservationStatus)))if(!ManagementCheck(BistroBuilderReservasView.CanCancel(s)==(s==BistroBuilderReservationStatus.Booked||s==BistroBuilderReservationStatus.Due),"Reservation UI cancellation permission follows the canonical transition: "+s))yield break;
        yield return Capture("reservas-cancelada.png");
        // Keep one nonterminal record for the combined observable Save/Load test.
        draft.guestName="Checkpoint reservation";draft.arrivalMinute=1200;
        if(!facade.TryCreateAndAssign(draft,out _,out error)){Finish(false,error);yield break;}
        if(!Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        if(!ManagementCheck(!view.IsOpen,"Reservas closes cleanly to the actual restaurant and Actividad"))yield break;
    }
}
