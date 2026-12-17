using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Approved Economy 06 presentation. All monetary facts and mutations remain in 3J/3I.
[DisallowMultipleComponent]
public sealed partial class BistroBuilderEconomiaView : MonoBehaviour
{
    private BistroBuilderFinanceDashboardService service;
    private BistroBuilderFinanceDashboardSnapshot data;
    private Action close;
    private Canvas canvas;
    private RectTransform surface,body,modal,work;
    private CanvasGroup bodyGroup;
    private TMP_FontAsset font;
    private TMP_Text modalError;
    private Texture2D decoration,titleArt;
    private float sx,sy,unit;
    private Vector2 size;
    private bool dirty,loansTab;
    private long revision=-1;
    private int loaded=80,direction,group,window,loanFilter,selectedDay,cashDay;
    private string query="",offerId="",loanId="",token="",message="";
    public bool IsOpen => surface!=null&&surface.gameObject.activeSelf;
    public BistroBuilderFinancePlayerSection Section { get; private set; }
    public BistroBuilderFinanceDashboardPeriod Period { get; private set; }
    public BistroBuilderFinanceChartMetric Metric { get; private set; }
    public string OfferId=>offerId;
    public bool HasFinancingConfirmation=>modal!=null&&!string.IsNullOrEmpty(token);
    internal static long SignedAmount(BistroBuilderFinanceMovementView movement)=>movement.kind==BistroBuilderFinanceTransactionKind.Debit?-movement.amountCents:movement.amountCents;
    private static string MovementName(BistroBuilderFinanceMovementView movement)=>string.IsNullOrWhiteSpace(movement.description)?movement.displayLabel:movement.description;
    public BistroBuilderFinanceDashboardSnapshot Snapshot=>data?.DeepClone();
    public void Configure(BistroBuilderFinanceDashboardService authority,Action requestClose)
    {
        service=authority;close=requestClose;canvas=GetComponentInParent<Canvas>().rootCanvas;
        var source=Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable");
        font=TMP_FontAsset.CreateFontAsset(source);font.name="Economía Roboto Condensed";font.boldStyle=.4f;font.boldSpacing=0;
        font.fallbackFontAssetTable=new List<TMP_FontAsset>{BistroBuilderTypography.Body};
        decoration=Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");
        titleArt=Resources.Load<Texture2D>("BistroBuilder/UI/Economia/economia-title");
        surface=new GameObject("Economía aprobada",typeof(RectTransform),typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(transform,false);Stretch(surface);surface.gameObject.SetActive(false);
        service.DashboardChanged+=Invalidate;
    }
    private void OnDestroy(){if(service!=null)service.DashboardChanged-=Invalidate;if(font!=null)Destroy(font);}
    public void Invalidate()=>dirty=true;
    public bool Open(out string error){if(!Reload(out error))return false;surface.gameObject.SetActive(true);Invalidate();return true;}
    public void Close(){DismissModal();if(surface!=null)surface.gameObject.SetActive(false);token="";}
    private bool Reload(out string error){bool ok=service.TryBuildDashboard(Period,loaded,out data,out error);if(ok)revision=service.PresentationRevision;return ok;}
    public bool Select(BistroBuilderFinancePlayerSection section,out string error){Section=section;selectedDay=0;DismissModal();Invalidate();return Reload(out error);}
    public bool SetPeriod(BistroBuilderFinanceDashboardPeriod period,out string error){Period=period;Invalidate();return Reload(out error);}
    public void SetMetric(BistroBuilderFinanceChartMetric metric){Metric=metric;Invalidate();}
    private void Go(BistroBuilderFinancePlayerSection section){Select(section,out _);}
    private void LateUpdate()
    {
        if(!IsOpen)return;
        if (BistroBuilderManagementDropdown.HasOpenList && Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){if(BistroBuilderManagementDropdown.TryConsumeEscape())return;if(modal!=null)DismissModal();else close();return;}
        var root=(RectTransform)transform;float scale=Mathf.Max(.01f,canvas.scaleFactor);
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=new Vector2(0,BistroBuilderHudAppearance.FooterHeight/scale);root.offsetMax=new Vector2(0,-BistroBuilderHudAppearance.HeaderHeight/scale);
        var next=root.rect.size;if((next-size).sqrMagnitude>.25f){size=next;dirty=true;}
        if(service.PresentationRevision!=revision){if(Reload(out var err))dirty=true;else message=err;}
        if(!dirty||size.x<1||size.y<1||modal!=null)return;
        var selectedObject=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
        var selected=selectedObject!=null?selectedObject.GetComponent<TMP_InputField>():null;
        bool searching=selected!=null&&selected.isFocused&&selected.name=="Buscar movimiento";
        int caret=searching?selected.caretPosition:0;
        sx=size.x/1280;sy=size.y/564;unit=Mathf.Min(sx,sy);dirty=false;Draw();
        if(searching){var field=body.GetComponentsInChildren<TMP_InputField>().FirstOrDefault();if(field!=null){field.ActivateInputField();field.caretPosition=caret;}}
    }
    private void Draw()
    {
        Clear(surface);body=Box(surface,"Contenido Economía",0,0,1280,564,0,new Color32(49,44,37,255),new Color32(41,39,35,255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;bodyGroup=body.gameObject.AddComponent<CanvasGroup>();Sidebar();
        string[] titles={"Resumen económico","Resultados del restaurante","Caja y movimientos","Evolución del restaurante","Financiación"};
        Label(body,"Título",titles[(int)Section],260,16,760,42,26,Ivory,bold:true);
        Label(body,"Día","Día "+(selectedDay>0?selectedDay:data.dayIndex)+" · "+(selectedDay>0?"Histórico":"En curso"),1090,17,170,40,17,Ivory,TextAlignmentOptions.MidlineRight);
        if(Section==BistroBuilderFinancePlayerSection.Overview)ChapterControls(new[]{"Visión general","Servicios"},overviewPage,i=>overviewPage=i);
        if(Section==BistroBuilderFinancePlayerSection.Results)ChapterControls(new[]{"Balance del día","Servicios"},resultsPage,i=>resultsPage=i);
        if(Section==BistroBuilderFinancePlayerSection.History)HistoryControls();
        if(Section==BistroBuilderFinancePlayerSection.Financing)FinanceControls();
        float top=Section==BistroBuilderFinancePlayerSection.Cash?71:109;
        work=Place(body,"Área de Economía · vista completa",260,top,1000,531-top);
        switch(Section){case BistroBuilderFinancePlayerSection.Overview:Overview();break;case BistroBuilderFinancePlayerSection.Results:Results();break;case BistroBuilderFinancePlayerSection.Cash:Cash();break;case BistroBuilderFinancePlayerSection.History:History();break;case BistroBuilderFinancePlayerSection.Financing:Financing();break;}
        if(!string.IsNullOrEmpty(message))Label(body,"Aviso",message,266,535,990,24,16,Ivory);
    }
    private float ContentHeight()=>Section switch{BistroBuilderFinancePlayerSection.Overview=>OverviewHeight(),BistroBuilderFinancePlayerSection.Results=>690,BistroBuilderFinancePlayerSection.Cash=>Math.Max(445,270+Filtered().Count*62+65),BistroBuilderFinancePlayerSection.History=>1000,_=>loansTab?700:660};
    private void Sidebar()
    {
        var rail=Box(body,"Lateral",0,0,240,564,0,new Color32(48,43,35,255),new Color32(57,48,36,255));
        Box(rail,"Separador",239,0,1,564,0,Edge,Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0)Art(rail,"Economía",titleArt,new Rect(0,0,1,1),21,8,218,67);
        else Label(rail,"Economía","Economía",23,10,214,64,38,Ivory,overrideFont:BistroBuilderTypography.Title);
        if(decoration!=null){Art(rail,"Planta y luz",decoration,new Rect(0,0,92f/489,101f/241),0,327,239,237).color=new Color(.94f,.93f,.92f,1);var c=new Color32(53,46,36,255);Box(rail,"Degradado",0,327,239,57,0,c,new Color(c.r/255f,c.g/255f,c.b/255f,0));}
        string[] names={"Resumen","Resultados","Caja","Históricos","Financiación"};
        for(int i=0;i<5;i++){int n=i;var b=Button(rail,"Economía "+names[i],"",10,90+i*60,228,53,()=>Go((BistroBuilderFinancePlayerSection)n),i==(int)Section?ButtonStyle.Selected:ButtonStyle.Rail);Icon(b,new[]{"econ-overview","econ-results","econ-cash","econ-chart","econ-loans"}[i],18,16,23,Ivory);Label(b,"Texto",names[i],55,0,169,53,21,Ivory,bold:true);}
    }
    private RectTransform Tray(RectTransform parent,string title,float x,float y,float w,float h)
    {
        var tray=Box(parent,title,x,y,w,h,14,Stone,Coal,Edge);Icon(tray,"rules",15,13,18,Ivory);Label(tray,"Cabecera",title,41,0,w-56,43,19,Ivory,bold:true);
        return Box(tray,"Marfil",1,43,w-2,h-45,12,Cream,Paper,Ivory);
    }
    private void Line(RectTransform p,string label,string value,float y,float width=450,bool strong=false,Color? color=null)
    {Label(p,label,label,20,y,width*.58f,36,strong?21:18,Ink);Label(p,label+" importe",value,width*.52f,y,width*.48f-20,36,strong?25:20,color??Ink,TextAlignmentOptions.MidlineRight,strong);Box(p,"Línea",20,y+38,width-40,1,0,new Color(0.6f,.47f,.28f,.14f),new Color(0.6f,.47f,.28f,.14f));}
    private void Paragraph(RectTransform p,string name,string text,float x,float y,float w,float h,float fs=17,Color? color=null){var l=Label(p,name,text,x,y,w,h,fs,color??GoldInk);l.textWrappingMode=TextWrappingModes.Normal;}
    private string Pct(long revenue,int value)=>revenue==0?"—":BistroBuilderFinanceUiFormat.Percent(value);
    private string Cost(BistroBuilderDayFinancialResult d)=>BistroBuilderFinanceUiFormat.CostQuality(d.costQuality)+(d.IsCostCoverageComplete?"":" · provisional");
    private float OverviewHeight(){int count=data.currentDay.serviceResults.Count(s=>s!=null&&s.HasActivity);return 276+(count==0?142:88+count*47)+(!data.liquidity.projectionComplete||!data.currentDay.IsCostCoverageComplete?50:0);}
    private void OverviewLegacy()
    {
        var d=data.currentDay;var l=data.liquidity;
        var left=Tray(work,"Liquidez del restaurante",0,0,490,266);
        Label(left,"Saldo global","Saldo global de caja",20,12,300,25,18,GoldInk);
        Label(left,"Caja global",Money(data.cashBalanceCents),20,39,355,55,38,Ink,overrideFont:BistroBuilderTypography.Title);
        Pill(left,l.projectionComplete?BistroBuilderFinanceUiFormat.Liquidity(l.status):"Incompleta",332,18,138,l.projectionComplete&&l.status==BistroBuilderLiquidityStatus.Healthy);
        Line(left,"Disponible tras compromisos",l.supplierCommitmentsResolved?Money(l.availableCashAfterSupplierCommitmentsCents):"Sin determinar",105,488,true);
        Label(left,"Compromisos",l.supplierCommitmentsResolved?Money(l.supplierCommittedCents)+" en pedidos":"Compromisos de proveedores sin resolver",20,151,450,25,16,GoldInk);
        Button(left,"Ver obligaciones","Ver obligaciones",311,179,159,30,ShowLiquidity,ButtonStyle.Paper,textSize:16);
        Button(left,"Consultar Caja","Consultar Caja  →",20,179,165,30,()=>Go(BistroBuilderFinancePlayerSection.Cash),ButtonStyle.Paper,textSize:16);
        var right=Tray(work,"Resultado de hoy",504,0,496,266);
        Label(right,"Ventas","Ventas cobradas",20,12,230,25,18,GoldInk);Label(right,"Ventas importe",Money(d.revenueCents),20,41,270,51,38,Ink,overrideFont:BistroBuilderTypography.Title);
        Label(right,"Operativo","Resultado operativo",286,12,194,25,17,GoldInk);Label(right,"Resultado importe",Money(d.operatingResultCents),286,41,193,48,28,d.operatingResultCents<0?new Color32(150,72,46,255):Green,bold:true);
        Label(right,"Margen","Margen bruto "+Pct(d.revenueCents,d.grossMarginBasisPoints)+" · "+Money(d.grossProfitCents),20,99,450,31,19,Ink);
        Label(right,"Coste","Producto "+Money(d.productCostCents)+"   ·   Gastos "+Money(d.totalPeriodExpensesCents),20,134,455,31,17,GoldInk);
        Label(right,"Cuentas",d.paidOrderCount+" cuentas · "+Cost(d),20,172,275,32,16,GoldInk);
        Button(right,"Desglosar resultado","Desglosar resultado →",284,179,191,30,()=>Go(BistroBuilderFinancePlayerSection.Results),ButtonStyle.Paper,textSize:16);
        ServiceRows(work,d,276,false);
        if(!l.projectionComplete||!d.IsCostCoverageComplete)Paragraph(work,"Cobertura",!l.projectionComplete?"Proyección incompleta: faltan obligaciones conocidas. Riesgo "+BistroBuilderFinanceUiFormat.Risk(data.stress.riskLevel).ToLowerInvariant():"Costes pendientes: margen y resultado provisionales.",10,OverviewHeight()-42,980,36);
    }
    private void ServiceRows(RectTransform p,BistroBuilderDayFinancialResult d,float y,bool full)
    {
        var rows=d.serviceResults.Where(s=>s!=null&&s.HasActivity).ToList();var sheet=Tray(p,full?"Aportación de los servicios":"Contribución por servicio",0,y,1000,rows.Count==0?142:88+rows.Count*47);
        if(rows.Count==0){Paragraph(sheet,"Sin servicios","Todavía no hay servicios con actividad. Las cuentas pagadas mostrarán aquí su contribución.",22,13,950,76,20);return;}
        string[] heads=full?new[]{"Servicio","Mesa","Barra","Ventas","Producto","Margen bruto","Margen","Cuentas"}:new[]{"Servicio","Ventas","Margen bruto","Margen","Cuentas"};
        float[] xs=full?new[]{15f,155,300,430,565,690,840,930}:new[]{15f,310,535,755,919};
        for(int i=0;i<heads.Length;i++)Label(sheet,"Columna",heads[i],xs[i],0,i==0?135:i==heads.Length-1?60:full&&i==6?85:130,32,15,GoldInk);
        for(int r=0;r<rows.Count;r++){var s=rows[r];float yy=34+r*47;string[] cells=full?new[]{BistroBuilderFinanceUiFormat.MealService(s.mealService),Money(s.tableRevenueCents),Money(s.barRevenueCents),Money(s.revenueCents),Money(s.productCostCents),Money(s.grossProfitCents),Pct(s.revenueCents,s.grossMarginBasisPoints),s.paidOrderCount.ToString()}:new[]{BistroBuilderFinanceUiFormat.MealService(s.mealService),Money(s.revenueCents),Money(s.grossProfitCents),Pct(s.revenueCents,s.grossMarginBasisPoints),s.paidOrderCount.ToString()};for(int i=0;i<cells.Length;i++)Label(sheet,"Servicio "+r+" "+i,cells[i],xs[i],yy,i==0?137:i==cells.Length-1?60:full&&i==6?85:130,40,full?16:18,Ink,bold:i==0);}
        Label(sheet,"Nota","Contribución antes de gastos generales. "+Cost(d),15,34+rows.Count*47,970,24,14,GoldInk);
    }
    private BistroBuilderDayFinancialResult Day(){if(selectedDay>0&&service.ResultsService.TryGetDayResult(selectedDay,out var result,out _))return result;return data.currentDay;}
    private void ResultsLegacy()
    {
        var d=Day();var left=Tray(work,"Del cobro al resultado",0,0,490,403);var right=Tray(work,"Gastos reconocidos",504,0,496,403);
        Line(left,"Ventas cobradas",Money(d.revenueCents),10,488);Line(left,"− Coste de producto",Money(d.productCostCents),64,488);
        Label(left,"Calidad",Cost(d),20,107,450,24,15,GoldInk);Line(left,"Margen bruto",Money(d.grossProfitCents),137,488);
        Line(left,"− Gastos del día",Money(d.totalPeriodExpensesCents),193,488);Line(left,d.operatingResultCents<0?"Pérdida operativa":"Resultado operativo",Money(d.operatingResultCents),248,488,true,d.operatingResultCents<0?new Color32(150,72,46,255):Green);
        Button(left,"Calidad y cobertura","Calidad y cobertura del coste",20,310,273,32,ShowCost,ButtonStyle.Paper,textSize:17);
        string[] names={"Portes de proveedor","Gastos recurrentes","Nóminas","Marketing","Baja de activos","Merma y caducidad","Intereses financieros","Otros gastos"};
        long[] vals={d.procurementShippingExpensesCents,d.recurringOperatingExpensesCents,d.payrollExpensesCents,d.marketingExpensesCents,d.assetDisposalExpensesCents,d.inventoryWriteOffExpensesCents,d.financingInterestExpensesCents,d.otherPeriodExpensesCents};
        for(int i=0;i<8;i++)Line(right,names[i],Money(vals[i]),5+i*35,494);
        Paragraph(right,"Nota","Principal, desembolsos e inversiones se consultan en Caja.",20,296,450,48,16);
        ServiceRows(work,d,417,true);
        Button(work,"Ir a Caja","Ver movimientos de Caja",10,635,250,36,()=>Go(BistroBuilderFinancePlayerSection.Cash),ButtonStyle.Paper);
        if(selectedDay>0)Button(work,"Volver a hoy","Volver a hoy",815,635,175,36,()=>{selectedDay=0;Invalidate();},ButtonStyle.Gold);
    }
    private void ShowCost(){var d=Day();var c=Dialog("Calidad del coste de producto",620,410);string text="Día "+d.dayIndex+"\nVentas: "+Money(d.revenueCents)+"\nVentas valoradas: "+Money(d.costedSalesCents)+"\nVentas pendientes de valoración: "+Money(d.costCoverageGapCents)+"\nCoste reconocido: "+Money(d.productCostCents)+"\nCoste teórico: "+Money(d.theoreticalProductCostCents)+"\n"+Cost(d)+"\nDesgloses de proveedor pendientes: "+d.supplierPaymentBreakdownMissingCount;Paragraph(c,"Cobertura",text,24,55,572,260,20,Ink);Paragraph(c,"Explicación","El coste teórico es una referencia. Las cifras pendientes o estimadas no se presentan como rentabilidad cerrada.",24,320,572,66,17);}
    private void ShowLiquidity()
    {
        if(!Reload(out var error)){message=error;return;}var l=data.liquidity;var c=Dialog("Obligaciones y liquidez",650,480);
        string text="Horizonte: día "+l.dayIndex+" a día "+(l.dayIndex+l.horizonDays)+"\nSaldo global: "+Money(l.cashBalanceCents)+"\nPedidos comprometidos: "+(l.supplierCommitmentsResolved?Money(l.supplierCommittedCents):"Sin datos")+"\nDisponible: "+(l.supplierCommitmentsResolved?Money(l.availableCashAfterSupplierCommitmentsCents):"Sin determinar")+"\nPróximos gastos: "+(l.recurringOperatingObligationsResolved?Money(l.recurringOperatingObligationsWithinHorizonCents):"Sin datos")+"\nCuotas en el horizonte: "+Money(l.debtDueWithinHorizonCents)+"\nDeuda vencida (incluida arriba): "+Money(l.overdueDebtCents)+"\nLiquidez proyectada: "+(l.projectionComplete?Money(l.projectedLiquidityAfterHorizonObligationsCents):"Sin determinar")+"\nCobertura: "+(l.projectionComplete?BistroBuilderFinanceUiFormat.Ratio(l.knownObligationCoverageBasisPoints):"Sin determinar")+"\nRiesgo: "+BistroBuilderFinanceUiFormat.Risk(data.stress.riskLevel);
        Paragraph(c,"Obligaciones",text,24,53,602,310,20,Ink);Paragraph(c,"Nota","Sin ventas futuras previstas. La Caja de E5.5 muestra el servicio; este saldo recoge toda la tesorería.",24,365,602,53,17);Button(c,"Ir a Financiación","Ir a Financiación",400,430,225,33,()=>Go(BistroBuilderFinancePlayerSection.Financing),ButtonStyle.Gold);
    }
    private List<BistroBuilderFinanceMovementView> Filtered()
    {
        if(data==null)return new();int min=window==0?1:Math.Max(1,data.dayIndex-(new[]{0,1,7,30,90})[window]+1);
        return data.recentMovements.Where(m=>m!=null&&m.dayIndex>=min&&(cashDay==0||m.dayIndex==cashDay)&&(direction==0||(direction==1?m.kind==BistroBuilderFinanceTransactionKind.Credit:m.kind==BistroBuilderFinanceTransactionKind.Debit))&&(group==0||(int)m.group==group-1)&&BistroBuilderInterfaceLanguage.Matches(query,m.displayLabel,m.description,GroupName(m.group))).ToList();
    }
    private static string GroupName(BistroBuilderFinanceMovementGroup g)=>(new[]{"Ventas","Proveedores","Gastos operativos","Nóminas","Marketing","Inversiones","Financiación","Reventa de activos","Otros"})[(int)g];
    private void Cash()
    {
        var d=data.currentDay;var l=data.liquidity;var strip=Box(work,"Saldos",0,0,1000,68,12,Cream,Paper,Ivory);
        string[] labels={"Saldo global","Comprometido","Disponible","Entradas hoy","Salidas hoy","Variación hoy"};string[] vals={Money(data.cashBalanceCents),l.supplierCommitmentsResolved?Money(l.supplierCommittedCents):"Sin datos",l.supplierCommitmentsResolved?Money(l.availableCashAfterSupplierCommitmentsCents):"Sin datos",Money(d.totalCashInCents),Money(d.totalCashOutCents),BistroBuilderFinanceUiFormat.Money(d.netCashChangeCents,true)};
        for(int i=0;i<6;i++){Label(strip,labels[i],labels[i],15+i*166,9,160,23,15,GoldInk);Label(strip,labels[i]+" importe",vals[i],15+i*166,34,160,34,22,Ink,bold:true);}
        
        var rows=Filtered();var sheet=Tray(work,"Movimientos de caja",0,80,1000,376);
        Button((RectTransform)sheet.parent,"Ver obligaciones","Obligaciones y liquidez",749,6,237,31,ShowLiquidity,ButtonStyle.Dark,textSize:17);
        Input(sheet,"Buscar movimiento",query,14,12,409,s=>{query=s;Invalidate();});
        Dropdown(sheet,"Sentido",new[]{"Entradas y salidas","Entradas","Salidas"},direction,432,12,180,i=>{direction=i;Invalidate();});
        Dropdown(sheet,"Categoría",new[]{"Todas las categorías"}.Concat(Enum.GetValues(typeof(BistroBuilderFinanceMovementGroup)).Cast<BistroBuilderFinanceMovementGroup>().Select(GroupName)).ToArray(),group,621,12,210,i=>{group=i;Invalidate();});
        Dropdown(sheet,"Periodo caja",new[]{"Cargados","Hoy","7 días","30 días","90 días"},window,840,12,144,i=>{window=i;Invalidate();});
        if(cashDay>0)Button(sheet,"Quitar día","Día "+cashDay+" · quitar filtro",14,55,260,28,()=>{cashDay=0;Invalidate();},ButtonStyle.Paper,textSize:16);
        float listTop=cashDay>0?88:58;var list=Scroll(sheet,"Lista de movimientos",3,listTop,992,283-listTop,Math.Max(283-listTop,rows.Count*62));
        if(rows.Count==0)Paragraph(list,"Sin movimientos",data.recentMovements.Count==0?"Todavía no hay movimientos de caja.":"Sin coincidencias en la ventana cargada. Prueba otros filtros.",25,15,950,58,21,Ink);
        for(int i=0;i<rows.Count;i++){var m=rows[i];float y=i*62;var r=Button(list,"Movimiento "+m.sequence,"",3,y,992,60,()=>ShowMovement(m),ButtonStyle.Paper);Label(r,"Concepto",MovementName(m),15,3,500,29,19,Ink,bold:true);Label(r,"Categoría",GroupName(m.group),15,31,500,22,15,GoldInk);Label(r,"Momento","Día "+m.dayIndex+" · "+BistroBuilderFinanceUiFormat.Clock(m.minuteOfDay),535,8,205,40,17,GoldInk);Label(r,"Importe",BistroBuilderFinanceUiFormat.Money(SignedAmount(m),true),735,8,234,40,21,m.kind==BistroBuilderFinanceTransactionKind.Debit?new Color32(150,72,46,255):Green,TextAlignmentOptions.MidlineRight);}
        float end=282;Label(sheet,"Alcance",data.recentMovements.Count+" movimientos cargados · consulta limitada a 500",16,end+10,710,30,16,GoldInk);
        if(loaded<500&&data.recentMovements.Count>=loaded)Button(sheet,"Cargar más","Cargar más",807,end+8,173,33,()=>{loaded=Math.Min(500,loaded+80);Reload(out _);Invalidate();},ButtonStyle.Gold);
    }
    private void ShowMovement(BistroBuilderFinanceMovementView m){var c=Dialog("Detalle del movimiento",610,350);Label(c,"Concepto",MovementName(m),24,57,560,44,25,Ink,bold:true);Label(c,"Importe",BistroBuilderFinanceUiFormat.Money(SignedAmount(m),true),24,103,560,48,35,m.kind==BistroBuilderFinanceTransactionKind.Debit?GoldInk:Green);Paragraph(c,"Origen","Día "+m.dayIndex+" · "+BistroBuilderFinanceUiFormat.Clock(m.minuteOfDay)+"\n"+GroupName(m.group)+"\n"+(string.IsNullOrEmpty(m.description)?"Sin descripción adicional.":m.description),24,160,562,105,19,Ink);var loan=data.loans.FirstOrDefault(x=>x.loanId==m.sourceReferenceId||(!string.IsNullOrEmpty(m.sourceReferenceId)&&m.sourceReferenceId.Contains(x.loanId)));if(loan!=null)Button(c,"Ver préstamo","Ver préstamo",350,294,232,35,()=>{loanId=loan.loanId;loansTab=true;Go(BistroBuilderFinancePlayerSection.Financing);},ButtonStyle.Gold);else Paragraph(c,"Trazabilidad","Movimiento reconocido por la autoridad de caja. Sin una referencia navegable disponible en este registro.",24,278,562,53,17);}
}
