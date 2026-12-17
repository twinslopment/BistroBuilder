using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BistroBuilderInventarioView : BistroBuilderManagementView
{
    private BistroBuilderInventoryWarehouseService warehouse;
    private BistroBuilderSupplierAuthoringDatabase supplierNames;
    private BistroBuilderIngredientAuthoringDatabase ingredientArt;
    private readonly List<BistroBuilderPurchaseOrderRecord> receiptOrders=new();
    private readonly List<BistroBuilderInventoryWarehouseIngredientSnapshot> ingredients=new();
    private readonly List<BistroBuilderInventoryAlertSnapshot> alerts=new();
    private readonly List<BistroBuilderInventoryWarehouseMovementSnapshot> movements=new();
    private readonly List<BistroBuilderInventoryWarehouseReceiptSnapshot> receipts=new();
    private string selected="",receiptId="",movementReceiptId="";
    private readonly string[] queries={"","","",""};
    private string query { get=>queries[section]; set=>queries[section]=value; }
    private int section,filter,sort,page,movementKind;
    private bool reservationNoise;
    private long sequence;
    private static readonly string[] Sections={"Existencias","Alertas de stock","Movimientos","Recepciones"};
    public int Section=>section;
    public string SelectedIngredientId=>selected;
    public string SelectedReceiptId=>receiptId;
    public int VisibleRowCount{get;private set;}
    protected override long Revision=>warehouse!=null?warehouse.ComposedRevision:0;
    public void Configure(BistroBuilderInventoryWarehouseService authority,Action onClosed){warehouse=authority;supplierNames=Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);Initialize("Inventario",onClosed);}
    public void SetSection(int value){Navigate(()=>{int next=Mathf.Clamp(value,0,3);if(next!=section)message="";section=next;page=0;});Invalidate();}
    public bool SelectIngredient(string id,out string error)
    {if(!warehouse.TryGetIngredient(id,out _,out error))return false;selected=id;section=0;page=0;Invalidate();return true;}
    public void SetFilter(int value){filter=Mathf.Clamp(value,0,3);page=0;Invalidate();}
    public void SetSort(int value){sort=Mathf.Clamp(value,0,3);page=0;Invalidate();}
    public bool ShowReceipt(string id,out string error)
    {
        section=3;query="";page=0;message="";
        if(!warehouse.CopyReceiptsTo(receipts,500,out error)){receiptId="";query=id;message=error;Invalidate();return false;}
        var receipt=receipts.FirstOrDefault(r=>r.ReceiptId==id||r.SourceId==id);
        if(receipt==null){receiptId="";query=id;message=error="La recepción no está en el historial visible de las últimas 500 entregas.";Invalidate();return false;}
        receiptId=receipt.ReceiptId;page=receipts.IndexOf(receipt)/3;Invalidate();return true;
    }
    protected override void Draw()
    {
        Sidebar(Sections,section,SetSection,new[]{"inventory","rules","history","supplier"});
        Heading(Sections[section],section==0?"Todo lo que tienes, en su medida.":section==1?"Anticípate a lo que necesita tu cocina.":section==2?"Cada entrada y cada salida, con su origen.":"Las entregas recibidas, sin perder el detalle.");
        if(!warehouse.EnsureReady(out var error)){Para(body,"Sin datos",error,280,120,920,100,24,Ivory);return;}
        if(section==0||section==1)DrawStock();else if(section==2)DrawMovements();else DrawReceipts();
    }
    private void DrawStock()
    {
        warehouse.TryGetSummary(out var summary,out _);
        var stats=Box(body,"Resumen de almacén",260,82,1000,60,10,Cream,Paper,Ivory);
        Stat(stats,"Ingredientes",summary.IngredientCount.ToString(),15);Stat(stats,"Stock bajo",summary.LowStockCount.ToString(),220);
        Stat(stats,"Críticos / agotados",(summary.CriticalCount+summary.OutOfStockCount).ToString(),430);Stat(stats,"Próxima caducidad",summary.NearExpiryCount.ToString(),665);
        Button(stats,"Comprobar apertura","Comprobar",860,15,124,31,Opening,ButtonStyle.Paper,textSize:16);
        bool localizedSearch = BistroBuilderInterfaceLanguage.Selected != 0 && !string.IsNullOrWhiteSpace(query);
        warehouse.CopyIngredientsTo(ingredients,(BistroBuilderInventoryWarehouseFilter)filter,
            (BistroBuilderInventoryWarehouseSort)sort,localizedSearch ? "" : query,out _);
        if (localizedSearch)
            ingredients.RemoveAll(i => !BistroBuilderInterfaceLanguage.Matches(query, i.DisplayName, i.IngredientId));
        warehouse.CopyAlertsTo(alerts,out _);
        var rows=section==1?ingredients.Where(i=>alerts.Any(a=>a.IngredientId==i.IngredientId)).ToList():ingredients.ToList();
        if(!rows.Any(r=>r.IngredientId==selected))selected=rows.FirstOrDefault().IngredientId??"";
        var sheet=Tray(body,section==0?"Almacén del restaurante":"Alertas activas",260,155,668,369,"inventory");
        Input(sheet,"Buscar ingrediente",query,12,10,281,s=>{query=s;page=0;Invalidate();});
        Dropdown(sheet,"Estado de existencias",new[]{"Todos","Stock bajo","Críticos / agotados","Próxima caducidad"},filter,302,10,184,SetFilter);
        Dropdown(sheet,"Orden de ingredientes",new[]{"Nombre","Disponible","Estado","Caducidad"},sort,495,10,157,SetSort);
        TableHeader(sheet,new[]{"Ingrediente","Físico","Reservado","Disponible","Estado"},new float[]{0,219,309,403,503},52,664);
        if (showIngredient)
        {
            showIngredient = false;
            page = Mathf.Max(0, rows.FindIndex(row => row.IngredientId == selected)) / 3;
        }
        page=Mathf.Clamp(page,0,Math.Max(0,(rows.Count-1)/3));var visible=rows.Skip(page*3).Take(3).ToList();VisibleRowCount=visible.Count;
        var list=Scroll(sheet,"Lista de ingredientes",2,84,661,196,Math.Max(196,visible.Count*58));
        if(rows.Count==0)Para(list,"Sin resultados",section==1?"No hay alertas activas con estos filtros.":"No hay ingredientes con estos filtros.",22,36,615,90,23,Ink);
        for(int i=0;i<visible.Count;i++)
        {
            var r=visible[i];var b=Button(list,"Ingrediente "+r.IngredientId,"",0,i*58,655,57,()=>{selected=r.IngredientId;Invalidate();},r.IngredientId==selected?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
            Label(b,"Nombre",r.DisplayName,12,3,209,27,18,Ink,bold:true);
            Label(b,"Caducidad",r.IsNearExpiry?"Próxima caducidad · día "+r.NextExpirationDayIndex:BistroBuilderCookingUnits.Symbol,12,30,206,21,13,GoldInk);
            Label(b,"Físico",Quantity(r.OnHandCanonicalMilliUnits,r.IngredientId),231,0,81,57,16,Ink);
            Label(b,"Reservado",Quantity(r.ReservedCanonicalMilliUnits,r.IngredientId),321,0,85,57,16,Ink);
            Label(b,"Disponible",Quantity(r.AvailableCanonicalMilliUnits,r.IngredientId),415,0,93,57,17,Ink,bold:true);
            Pill(b,StockState(r.StockLevelState),514,17,128,r.StockLevelState==BistroBuilderInventoryStockLevelState.Normal);
        }
        Pager(sheet,rows.Count,3,287,660);
        var detail=Tray(body,"Ficha del ingrediente",942,155,318,369,"rules");
        if(selected==""||!warehouse.TryGetIngredient(selected,out var item,out _)){Para(detail,"Elige un ingrediente","Selecciona un ingrediente para consultar su disponibilidad y previsión.",20,30,275,110,22,Ink);return;}
        var content=Scroll(detail,"Detalle del ingrediente",2,3,311,225,section==1?470:380);
        bool hasPhoto = IngredientPhoto(content, item.IngredientId, 17, 7, 62);
        Para(content,"Nombre",item.DisplayName,hasPhoto?90:18,9,hasPhoto?197:269,64,26,Ink,true);
        Para(content,"Balance","Físico: "+Quantity(item.OnHandCanonicalMilliUnits,item.IngredientId)+"\nReservado: "+Quantity(item.ReservedCanonicalMilliUnits,item.IngredientId)+"\nDisponible: "+Quantity(item.AvailableCanonicalMilliUnits,item.IngredientId),18,80,269,87,20,Ink);
        Para(content,"Mínimo","Mínimo: "+Quantity(item.MinimumStockCanonicalMilliUnits,item.IngredientId)+(item.MinimumStockCanonicalMilliUnits==0?" · desactivado":""),18,177,269,48,17);
        Para(content,"Previsión",Forecast(item),18,232,269,70,18);
        Para(content,"Última recepción",item.LastReceiptSequence>0?"Última recepción: "+Quantity(item.LastReceiptQuantityCanonicalMilliUnits,item.IngredientId)+"\n"+SourceName(item.LastReceiptSourceId):"Sin recepciones registradas.",18,312,269,67,16);
        if(section==1)Para(content,"Alertas del ingrediente",string.Join("\n",alerts.Where(a=>a.IngredientId==selected).Select(a=>a.Message)),18,388,269,100,17);
        Button(detail,"Editar mínimo","Mínimo",12,237,133,33,()=>Minimum(item),ButtonStyle.Paper,textSize:17);
        Button(detail,"Corregir existencias","Corregir",153,237,150,33,()=>Correction(item),ButtonStyle.Gold,textSize:17);
        Button(detail,"Comprar ingrediente","Ver proveedores →",12,280,291,30,()=>Suppliers(selected),ButtonStyle.Paper,textSize:16);
    }
    private void Stat(RectTransform p,string name,string value,float x){Label(p,name,name,x,4,215,22,14,GoldInk);Label(p,name+" valor",value,x,25,210,32,23,Ink,bold:true);}
    private void Pager(RectTransform p,int total,int perPage,float y,float w)
    {Label(p,"Total",total+(total==1?" registro · ":" registros · ")+(page+1)+" / "+Math.Max(1,(total+perPage-1)/perPage),14,y,w-175,30,14,GoldInk);Button(p,"Anterior página","‹",w-106,y,38,28,()=>{page--;Invalidate();},ButtonStyle.Paper,page>0);Button(p,"Siguiente página","›",w-57,y,38,28,()=>{page++;Invalidate();},ButtonStyle.Paper,(page+1)*perPage<total);}
    private void DrawMovements()
    {
        warehouse.CopyMovementsTo(movements,1000,reservationNoise,out _);
        var rows=movements.Where(r=>BistroBuilderInterfaceLanguage.Matches(query,r.IngredientDisplayName,MovementName(r.TransactionType),MovementOrigin(r),r.Reason)&&(movementReceiptId==""||r.OperationId==movementReceiptId)&&(movementKind==0||(int)r.TransactionType==movementKind-1)).ToList();
        var sheet=Tray(body,"Historial de movimientos",260,82,1000,442,"history");
        Input(sheet,"Buscar movimiento",query,14,12,435,s=>{query=s;page=0;Invalidate();});
        Dropdown(sheet,"Tipo de movimiento",new[]{"Todos"}.Concat(Enum.GetValues(typeof(BistroBuilderInventoryTransactionType)).Cast<BistroBuilderInventoryTransactionType>().Select(MovementName)).ToArray(),movementKind,460,12,210,i=>{movementKind=i;page=0;Invalidate();});
        Check(sheet,"Mostrar reservas","Reservas de cocina",reservationNoise,685,15,210,()=>{reservationNoise=!reservationNoise;page=0;Invalidate();});
        if(movementReceiptId!="")Button(sheet,"Quitar filtro recepción","Quitar recepción",873,12,111,32,()=>{movementReceiptId="";Invalidate();},ButtonStyle.Paper,textSize:14);
        TableHeader(sheet,new[]{"Movimiento / origen","Ingrediente","Cambio físico","Motivo"},new float[]{0,260,505,665},57,996);
        page=Mathf.Clamp(page,0,Math.Max(0,(rows.Count-1)/4));var visible=rows.Skip(page*4).Take(4).ToList();VisibleRowCount=visible.Count;
        var list=Scroll(sheet,"Movimientos canónicos",2,89,991,264,Math.Max(264,visible.Count*65));
        for(int i=0;i<visible.Count;i++){var r=visible[i];var b=Button(list,"Movimiento "+r.Sequence,"",0,i*65,984,64,()=>{sequence=r.Sequence;Movement(r);},ButtonStyle.Paper);
        Label(b,"Movimiento","#"+r.Sequence+" · "+MovementName(r.TransactionType),13,4,245,28,18,Ink,bold:true);Label(b,"Origen",MovementOrigin(r),13,32,245,24,14,GoldInk);Label(b,"Ingrediente",r.IngredientDisplayName,273,0,240,64,19,Ink);Label(b,"Cambio",Signed(r.OnHandDeltaCanonicalMilliUnits,r.IngredientId),518,0,155,64,18,Ink);Label(b,"Motivo",r.Reason,678,0,290,64,16,GoldInk);}
        if(rows.Count==0)Para(list,"Sin movimientos","No hay movimientos con estos filtros.",25,50,930,90,24,Ink);
        Pager(sheet,rows.Count,4,359,990);
    }
    private void Movement(BistroBuilderInventoryWarehouseMovementSnapshot movement)
    {
        var card = Dialog("Detalle del movimiento", 670, 334);
        bool hasPhoto = IngredientPhoto(card, movement.IngredientId, 24, 63, 94);
        float left = hasPhoto ? 137 : 24;
        Label(card, "Tipo", MovementName(movement.TransactionType), left, 58, 640 - left, 25, 16, GoldInk);
        Para(card, "Ingrediente", movement.IngredientDisplayName, left, 85, 640 - left, 42, 26, Ink, true);
        string delta = movement.OnHandDeltaCanonicalMilliUnits == 0 ? "" : "Existencias · " +
            Signed(movement.OnHandDeltaCanonicalMilliUnits, movement.IngredientId);
        if (movement.ReservedDeltaCanonicalMilliUnits != 0)
            delta += (delta.Length == 0 ? "" : "     ") + "Reservado · " +
                Signed(movement.ReservedDeltaCanonicalMilliUnits, movement.IngredientId);
        Label(card, "Cantidad", delta, left, 128, 640 - left, 30, 20, Ink);
        string origin = MovementOrigin(movement);
        string reason = string.IsNullOrWhiteSpace(movement.Reason) || movement.Reason == origin
            ? origin : origin + "\n" + movement.Reason;
        Para(card, "Motivo", reason, 24, 184, 622, 70, 18, GoldInk);
        Button(card, "Ver ingrediente", "Ver ingrediente", 406, 276, 240, 36, () =>
        {
            DismissModal();
            filter = 0;
            if (SelectIngredient(movement.IngredientId, out _))
            {
                query = "";
                showIngredient = true;
            }
        }, ButtonStyle.Gold);
    }

    private bool IngredientPhoto(RectTransform parent, string id, float x, float y, float side)
    {
        if (ingredientArt == null)
            ingredientArt = Resources.Load<BistroBuilderIngredientAuthoringDatabase>(
                BistroBuilderSupplierCommercialIntelligenceService.IngredientAuthoringResourcePath);
        if (ingredientArt == null || !ingredientArt.TryGetIngredient(id, out var item) || item?.displayImage == null)
            return false;
        var frame = Box(parent, "Marco del ingrediente", x, y, side, side, 5, Cream, Paper, Brass);
        var photo = Place(frame, "Foto del ingrediente", 3, 3, side - 6, side - 6).gameObject.AddComponent<Image>();
        photo.sprite = item.displayImage;
        photo.preserveAspect = true;
        photo.raycastTarget = false;
        return true;
    }

    private bool showIngredient;

    private string MovementOrigin(BistroBuilderInventoryWarehouseMovementSnapshot movement)
    {
        if (supplierNames != null && supplierNames.TryGetSupplier(movement.SourceId, out var supplier))
            return supplier.displayName;
        return movement.TransactionType switch
        {
            BistroBuilderInventoryTransactionType.InitialStock => "Existencias iniciales",
            BistroBuilderInventoryTransactionType.Purchase => "Entrega de proveedor",
            BistroBuilderInventoryTransactionType.Correction => "Ajuste de almacén",
            BistroBuilderInventoryTransactionType.Expiration => "Caducidad en almacén",
            _ => "Cocina y servicio"
        };
    }

    private void DrawReceipts()
    {
        receiptOrders.Clear();Find<BistroBuilderSupplierPurchaseOrderService>()?.CopyOrders(receiptOrders);
        warehouse.CopyReceiptsTo(receipts,500,out _);var rows=receipts.Where(r=>(SourceName(r.SourceId)+" "+ReceiptReference(r)+" "+r.ReceiptId+" "+r.SourceId+" "+string.Join(" ",r.Lines.Select(l=>l.IngredientDisplayName))).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToList();
        if(!rows.Any(r=>r.ReceiptId==receiptId))receiptId=rows.FirstOrDefault()?.ReceiptId??"";
        var sheet=Tray(body,"Entregas registradas",260,82,615,442,"supplier");Input(sheet,"Buscar recepción",query,12,12,588,s=>{query=s;page=0;Invalidate();});
        page=Mathf.Clamp(page,0,Math.Max(0,(rows.Count-1)/3));var visible=rows.Skip(page*3).Take(3).ToList();VisibleRowCount=visible.Count;
        var list=Scroll(sheet,"Recepciones canónicas",2,58,608,295,Math.Max(295,visible.Count*79));
        for(int i=0;i<visible.Count;i++){var r=visible[i];var b=Button(list,"Recepción "+r.ReceiptId,"",0,i*79,601,78,()=>{receiptId=r.ReceiptId;Invalidate();},r.ReceiptId==receiptId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
        Label(b,"Origen",SourceName(r.SourceId),15,7,565,27,20,Ink,bold:true);Label(b,"Líneas",r.Lines.Count+(r.Lines.Count==1?" ingrediente · ":" ingredientes · ")+ReceiptReference(r),15,39,565,26,16,GoldInk);}
        if(rows.Count==0)Para(list,"Sin recepciones","Las entregas aparecerán aquí al completar su recepción.",25,55,552,110,24,Ink);
        Pager(sheet,rows.Count,3,359,607);
        var detail=Tray(body,"Detalle de recepción",889,82,371,442,"rules");var selectedReceipt=rows.FirstOrDefault(r=>r.ReceiptId==receiptId);
        if(selectedReceipt==null){Para(detail,"Selecciona","Selecciona una recepción para consultar sus ingredientes.",20,40,328,100,23,Ink);return;}
        Para(detail,"Identidad",SourceName(selectedReceipt.SourceId)+"\n"+ReceiptReference(selectedReceipt),18,12,329,68,20,Ink);
        var lines=Scroll(detail,"Líneas recibidas",3,89,361,247,Math.Max(247,selectedReceipt.Lines.Count*64));
        for(int i=0;i<selectedReceipt.Lines.Count;i++){var l=selectedReceipt.Lines[i];Label(lines,"Ingrediente "+i,l.IngredientDisplayName,15,i*64,335,30,20,Ink,bold:true);Label(lines,"Cantidad "+i,Quantity(l.CanonicalMilliUnits,l.IngredientId),15,i*64+31,335,25,18,GoldInk);}
        Button(detail,"Movimientos de recepción","Ver movimientos →",15,350,336,35,()=>{movementReceiptId=receiptId;section=2;query="";page=0;Invalidate();},ButtonStyle.Gold);
    }
    private void Minimum(BistroBuilderInventoryWarehouseIngredientSnapshot item)
    {
        var card=Dialog("Mínimo de existencias",570,300);Para(card,"Ingrediente",item.DisplayName+" · "+BistroBuilderCookingUnits.Symbol+"\nUn mínimo de cero desactiva los avisos de reposición.",24,56,522,74,21,Ink);
        var input=Input(card,"Cantidad mínima",Amount(item.MinimumStockCanonicalMilliUnits,item.IngredientId),24,145,522);
        modalError=Label(card,"Validación","",24,189,522,31,16,GoldInk);
        Button(card,"Guardar mínimo","Guardar mínimo",292,242,254,36,()=>{if(!Parse(input.text,item.IngredientId,true,out var q,out var error)){ModalFailure(error);return;}if(!warehouse.TrySetMinimumStock(item.IngredientId,q,out error)){ModalFailure(error);return;}DismissModal();message="Mínimo actualizado. No se ha creado un movimiento.";Invalidate();},ButtonStyle.Gold);
    }
    private void Correction(BistroBuilderInventoryWarehouseIngredientSnapshot item)
    {
        var card=Dialog("Corregir existencias",630,440);Para(card,"Ingrediente",item.DisplayName+" · Físico: "+Quantity(item.OnHandCanonicalMilliUnits,item.IngredientId),24,55,580,50,23,Ink);
        Label(card,"Cantidad","Cantidad ("+BistroBuilderCookingUnits.Symbol+")",24,110,280,25,17,GoldInk);var amount=Input(card,"Cantidad de corrección","",24,138,280);
        int direction=0,reason=0;Dropdown(card,"Dirección",new[]{"Añadir","Retirar"},0,319,138,285,i=>direction=i);
        Dropdown(card,"Motivo de corrección",new[]{"Corrección de inventario","Rotura o pérdida","Error de recepción","Otro"},0,24,190,580,i=>reason=i);
        var note=Input(card,"Nota de corrección","",24,243,580);modalError=Label(card,"Validación","",24,291,580,43,17,GoldInk);
        Button(card,"Revisar corrección","Revisar corrección",319,379,285,36,()=>
        {
            if(!Parse(amount.text,item.IngredientId,false,out long value,out var error)){ModalFailure(error);return;}
            if(!warehouse.TryGetIngredient(item.IngredientId,out var live,out error)){ModalFailure(error);return;}
            long delta=direction==0?value:-value;long target;
            try{target=checked(live.OnHandCanonicalMilliUnits+delta);}catch(OverflowException){ModalFailure("La cantidad excede el rango permitido.");return;}
            if(target<live.ReservedCanonicalMilliUnits){ModalFailure("El físico resultante no puede ser inferior al stock reservado.");return;}
            string memo=note.text;ReviewCorrection(live,delta,(BistroBuilderInventoryManualAdjustmentReason)reason,memo);
        },ButtonStyle.Gold);
    }
    private void ReviewCorrection(BistroBuilderInventoryWarehouseIngredientSnapshot item,long delta,BistroBuilderInventoryManualAdjustmentReason reason,string note)
    {
        var card=Dialog("Confirmar corrección",630,360);int generation=confirmationGeneration;
        Para(card,"Revisión",item.DisplayName+"\nFísico actual: "+Quantity(item.OnHandCanonicalMilliUnits,item.IngredientId)+"\nCorrección: "+Signed(delta,item.IngredientId)+"\nFísico resultante: "+Quantity(item.OnHandCanonicalMilliUnits+delta,item.IngredientId)+"\nNo es una compra ni una recepción.",24,57,580,195,22,Ink);
        modalError=Label(card,"Validación","",24,257,580,37,16,GoldInk);
        Button(card,"Confirmar corrección","Confirmar corrección",319,305,285,36,()=>
        {if(generation!=confirmationGeneration)return;
         if(!warehouse.TryGetIngredient(item.IngredientId,out var now,out var error)){ModalFailure(error);return;}
         if(now.InventoryRevision!=item.InventoryRevision){ModalFailure("Las existencias han cambiado. Cierra y vuelve a revisar la corrección.");return;}
         if(!warehouse.TryAdjustStock(item.IngredientId,delta,reason,note,out _,out error)){ModalFailure(error);return;}
         DismissModal();message="Corrección registrada una sola vez.";Invalidate();},ButtonStyle.Gold);
    }
    private void Opening(){if(!warehouse.TryEvaluateOpeningReadiness(out var data,out var error)){message=error;Invalidate();return;}var card=Dialog("Preparación del almacén",730,450);Para(card,"Resumen",data.Summary+"\nComprobación informativa: no modifica la apertura del servicio.",24,55,680,81,22,Ink);var list=Scroll(card,"Avisos de apertura",24,147,680,260,Math.Max(260,data.Warnings.Count*65));for(int i=0;i<data.Warnings.Count;i++)Para(list,"Aviso "+i,data.Warnings[i].Message,8,i*65,655,60,19);}
    private string SourceName(string id)=>supplierNames!=null&&supplierNames.TryGetSupplier(id,out var supplier)?supplier.displayName:BistroBuilderSupplierPlayerUiFormat.HumanizeIdentifier(id);
    private string ReceiptReference(BistroBuilderInventoryWarehouseReceiptSnapshot receipt){var order=receiptOrders.FirstOrDefault(o=>o.deliveryReceiptId==receipt.ReceiptId);return order!=null?"Pedido "+order.displayCode:"Recepción #"+receipt.FirstSequence;}
    private void Suppliers(string ingredient){if(!TryCloseForNavigation())return;var shell=Find<BistroBuilderUiShell>();if(shell!=null&&shell.TryOpenNavigationFromInterface("Proveedores",out _))Find<BistroBuilderProveedoresView>()?.ShowIngredient(ingredient);}
    private static string Amount(long value, string id) =>
        BistroBuilderCookingUnits.FromCanonicalMilli(id, value).ToString("0.###", CultureInfo.GetCultureInfo("es-ES"));
    public static string Quantity(long value, string id) =>
        BistroBuilderCookingUnits.FormatCanonicalMilli(id, value);
    private static string Signed(long value, string id) =>
        value == 0 ? "Sin cambio físico" : (value > 0 ? "+" : "−") + Quantity(Math.Abs(value), id);
    public static bool Parse(string text, string id, bool allowZero, out long amount, out string error)
    {
        amount = 0;
        error = allowZero ? "Introduce cero o más unidades." : "Introduce una cantidad de unidades mayor que cero.";
        if (!decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal units) || (!allowZero && units == 0) ||
            !BistroBuilderCookingUnits.TryToCanonicalMilli(id, units, out amount))
            return false;
        error = "";
        return true;
    }
    private static string StockState(BistroBuilderInventoryStockLevelState s)=>s==BistroBuilderInventoryStockLevelState.Low?"Bajo":s==BistroBuilderInventoryStockLevelState.Critical?"Crítico":s==BistroBuilderInventoryStockLevelState.OutOfStock?"Agotado":"Normal";
    private static string Forecast(BistroBuilderInventoryWarehouseIngredientSnapshot i)=>i.ForecastState==BistroBuilderInventoryForecastState.Available?"Cobertura: "+i.CoverageDays.ToString("0.0",BistroBuilderInterfaceLanguage.Culture)+" días":i.ForecastState==BistroBuilderInventoryForecastState.NoConsumption?"Sin consumo registrado en "+i.ConsumptionHistoryDays+" días.":"Sin historial suficiente para prever consumo.";
    private static string MovementName(BistroBuilderInventoryTransactionType type)=>type switch {BistroBuilderInventoryTransactionType.Purchase=>"Recepción",BistroBuilderInventoryTransactionType.Consumption=>"Consumo",BistroBuilderInventoryTransactionType.Correction=>"Corrección",BistroBuilderInventoryTransactionType.InitialStock=>"Stock inicial",BistroBuilderInventoryTransactionType.Waste=>"Merma",BistroBuilderInventoryTransactionType.Expiration=>"Caducidad",BistroBuilderInventoryTransactionType.Reservation=>"Reserva",_=>"Liberación"};
}
