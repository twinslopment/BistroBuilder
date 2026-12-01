using System;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderEconomiaView
{
    private void HistoryControls()
    {
        string[] periods={"7 días","30 días","90 días","Todo"};
        for(int i=0;i<4;i++){int n=i;Button(body,"Periodo "+i,periods[i],260+i*90,72,84,31,()=>SetPeriod((BistroBuilderFinanceDashboardPeriod)n,out _),i==(int)Period?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);}
        string[] metrics={"Ventas","Resultado operativo","Caja neta"};
        for(int i=0;i<3;i++){int n=i;Button(body,"Métrica "+i,metrics[i],(new[]{790,922,1132})[i],72,(new[]{124,200,128})[i],31,()=>SetMetric((BistroBuilderFinanceChartMetric)n),i==(int)Metric?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);}
    }
    private void HistoryLegacy()
    {
        var p=data.periodReport;var sheet=Tray(work,"Evolución del periodo",0,0,740,349);var stats=Tray(work,"Balance del periodo",754,0,246,349);
        Label(sheet,"Métrica",new[]{"Ventas cobradas","Resultado operativo","Variación neta de caja"}[(int)Metric],18,10,520,31,21,Ink);
        Label(sheet,"Periodo","Días "+p.startDayIndex+"–"+p.endDayIndex,538,10,180,31,16,GoldInk,TextAlignmentOptions.MidlineRight);
        var days=p.dailyResults.Where(d=>d!=null).ToList();
        if(!days.Any(d=>d.HasFinancialActivity))Paragraph(sheet,"Sin histórico","El histórico empieza aquí. Las primeras operaciones darán forma a este gráfico.",55,110,625,90,23,GoldInk);
        else
        {
            int count=Math.Min(180,days.Count);var totals=new decimal[count];int[] starts=new int[count],ends=new int[count];
            for(int i=0;i<count;i++){starts[i]=i*days.Count/count;ends[i]=(i+1)*days.Count/count;totals[i]=days.Skip(starts[i]).Take(ends[i]-starts[i]).Sum(d=>(decimal)(Metric==BistroBuilderFinanceChartMetric.Revenue?d.revenueCents:Metric==BistroBuilderFinanceChartMetric.OperatingResult?d.operatingResultCents:d.netCashChangeCents));}
            decimal min=Math.Min(0,totals.Min()),max=Math.Max(0,totals.Max()),range=Math.Max(1,max-min);
            float Y(decimal value)=>65+(float)((max-value)/range)*175;
            float zero=Y(0);Box(sheet,"Cero",67,zero,650,1,0,Edge,Edge);
            Label(sheet,"Máximo",Money((long)max),4,50,62,26,12,GoldInk,TextAlignmentOptions.MidlineRight);if(min<0)Label(sheet,"Mínimo",Money((long)min),4,228,62,26,12,GoldInk,TextAlignmentOptions.MidlineRight);
            for(int i=0;i<count;i++)
            {
                var first=days[starts[i]].dayIndex;var last=days[ends[i]-1].dayIndex;
                float w=650f/count,bar=Mathf.Min(48,w*.68f),valueY=Y(totals[i]);
                var b=Button(sheet,"Jornada "+first,"",67+w*(i+.5f)-bar/2,Math.Min(zero,valueY),bar,Mathf.Max(2,Mathf.Abs(zero-valueY)),()=>ShowInterval(first,last),totals[i]<0?ButtonStyle.Danger:ButtonStyle.Gold);
            }
            Label(sheet,"Primer día","Día "+days.First().dayIndex,67,248,280,28,15,GoldInk);Label(sheet,"Último día","Día "+days.Last().dayIndex,430,248,280,28,15,GoldInk,TextAlignmentOptions.MidlineRight);
            Label(sheet,"Agregación",days.Count>180?count+" intervalos · valores acumulados":days.Count+" días · selecciona una barra para ver el detalle",18,276,695,24,16,GoldInk);
        }
        string[] names={"Ventas","Producto","Margen bruto","Gastos","Resultado operativo","Caja neta","Ticket medio"};long[] values={p.revenueCents,p.productCostCents,p.grossProfitCents,p.totalPeriodExpensesCents,p.operatingResultCents,p.netCashChangeCents,p.averageTicketCents};
        for(int i=0;i<7;i++){Label(stats,"Concepto",names[i],13,i*42+4,219,19,14,GoldInk);Label(stats,"Importe",i==6&&p.paidOrderCount==0?"—":Money(values[i]),13,i*42+20,219,24,20,values[i]<0?GoldInk:Ink,TextAlignmentOptions.MidlineRight,true);}
        Label(work,"Días",p.dayCount+" días de juego   ·   "+p.activeDayCount+" con servicio   ·   "+p.profitableDayCount+" rentables   ·   "+p.lossDayCount+" con pérdidas",4,359,990,34,18,Ivory);
        var comp=Tray(work,"Frente al periodo anterior",0,405,1000,220);var c=data.periodComparison;
        if(c==null)Paragraph(comp,"Sin comparación",Period==BistroBuilderFinanceDashboardPeriod.AllTime?"Toda la partida no se compara con un periodo anterior.":"No existe un periodo anterior completo de igual duración.",25,30,950,90,24,GoldInk);
        else
        {
            string[] cn={"Ventas","Margen bruto","Resultado operativo","Caja neta","Ticket medio","Margen operativo"};
            string[] cv={BistroBuilderFinanceUiFormat.Money(c.revenueDeltaCents,true),BistroBuilderFinanceUiFormat.Money(c.grossProfitDeltaCents,true),BistroBuilderFinanceUiFormat.Money(c.operatingResultDeltaCents,true),BistroBuilderFinanceUiFormat.Money(c.netCashChangeDeltaCents,true),c.previousPeriod.paidOrderCount>0?BistroBuilderFinanceUiFormat.Money(c.averageTicketDeltaCents,true):"Sin base",c.previousPeriod.revenueCents>0?BistroBuilderFinanceUiFormat.Percent(c.operatingMarginDeltaBasisPoints).Replace(" %"," pp"):"Sin base"};
            for(int i=0;i<6;i++){float x=23+(i%3)*326,y=14+(i/3)*74;Label(comp,"Comparativa",cn[i],x,y,300,25,17,GoldInk);Label(comp,"Diferencia",cv[i],x,y+26,300,36,25,Ink,bold:true);}
        }
        var serviceDay=new BistroBuilderDayFinancialResult{dayIndex=data.dayIndex,costQuality=p.costQuality,costCoverageGapCents=p.costCoverageGapCents};
        foreach(var s in p.servicePerformance.Where(s=>s!=null&&s.activeDayCount>0))serviceDay.serviceResults.Add(new BistroBuilderServiceFinancialResult{mealService=s.mealService,revenueCents=s.revenueCents,tableRevenueCents=s.tableRevenueCents,barRevenueCents=s.barRevenueCents,productCostCents=s.productCostCents,grossProfitCents=s.grossProfitCents,grossMarginBasisPoints=s.grossMarginBasisPoints,paidOrderCount=s.paidOrderCount});
        ServiceRows(work,serviceDay,641,true);
        string quality=BistroBuilderFinanceUiFormat.CostQuality(p.costQuality)+(p.IsCostCoverageComplete?"":" · cobertura incompleta · márgenes provisionales");
        Paragraph(work,"Calidad del periodo",quality+"\nMargen bruto "+Pct(p.revenueCents,p.grossMarginBasisPoints)+" · Margen operativo "+Pct(p.revenueCents,p.operatingMarginBasisPoints)+" · "+p.paidOrderCount+" cuentas",15,894,970,58,18,Ivory);
        if(p.activeDayCount>0)Paragraph(work,"Destacados","Más ventas: día "+p.bestRevenueDayIndex+" · Mejor resultado: día "+p.bestOperatingResultDayIndex+" · Peor resultado: día "+p.worstOperatingResultDayIndex+"\nServicio líder en ventas: "+BistroBuilderFinanceUiFormat.MealService(p.topRevenueMealService)+" · Mayor contribución: "+BistroBuilderFinanceUiFormat.MealService(p.topGrossProfitMealService),15,954,970,50,16,Ivory);
    }
    private void ShowInterval(int first,int last)
    {
        if(!service.HistoryService.TryGetPeriodReport(first,last,out var p,out var error)){message=error;return;}
        int chosen=first;var c=Dialog(first==last?"Detalle del día "+first:"Días "+first+"–"+last+" · acumulado",580,420);
        Paragraph(c,"Jornada","Ventas: "+Money(p.revenueCents)+"\nCoste de producto: "+Money(p.productCostCents)+"\nMargen bruto: "+Money(p.grossProfitCents)+"\nGastos: "+Money(p.totalPeriodExpensesCents)+"\nResultado operativo: "+Money(p.operatingResultCents)+"\nVariación de caja: "+Money(p.netCashChangeCents),24,59,530,209,21,Ink);
        if(first!=last)Dropdown(c,"Jornada del intervalo",Enumerable.Range(first,last-first+1).Select(d=>"Día "+d).ToArray(),0,25,290,530,i=>chosen=first+i);
        Button(c,"Detalle Resultados","Ver Resultados",25,363,250,35,()=>{Go(BistroBuilderFinancePlayerSection.Results);selectedDay=chosen;Invalidate();},ButtonStyle.Gold);
        Button(c,"Detalle Caja","Ver movimientos",300,363,250,35,()=>{loaded=500;cashDay=chosen;query="";group=direction=window=0;Go(BistroBuilderFinancePlayerSection.Cash);},ButtonStyle.Paper);
    }
    private void FinanceControls()
    {
        Button(body,"Ofertas","Ofertas",260,72,104,31,()=>{debtTab=false;loansTab=false;Invalidate();},loansTab||debtTab?ButtonStyle.Dark:ButtonStyle.Gold,textSize:17);
        Button(body,"Mis préstamos","Mis préstamos ("+data.loans.Count+")",373,72,200,31,()=>{debtTab=false;loansTab=true;Invalidate();},loansTab&&!debtTab?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);
        Button(body,"Deuda y capacidad","Deuda y capacidad",582,72,182,31,()=>{debtTab=true;Invalidate();},debtTab?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);
        Label(body,"Salud","Riesgo "+BistroBuilderFinanceUiFormat.Risk(data.stress.riskLevel).ToLowerInvariant()+" · Liquidez "+(data.liquidity.projectionComplete?BistroBuilderFinanceUiFormat.Liquidity(data.liquidity.status).ToLowerInvariant():"incompleta"),780,72,480,31,17,Ivory,TextAlignmentOptions.MidlineRight);
    }
    private void FinancingLegacy()
    {
        if(loansTab){DrawLoans();return;}
        var selected=data.financingOffers.FirstOrDefault(o=>o.offerId==offerId)??data.financingOffers.FirstOrDefault();if(selected!=null)offerId=selected.offerId;
        var offers=Tray(work,"Ofertas de financiación",0,0,396,422);
        var list=Scroll(offers,"Lista de ofertas",3,3,388,369,Math.Max(369,data.financingOffers.Count*109));
        for(int i=0;i<data.financingOffers.Count;i++){var o=data.financingOffers[i];var b=Button(list,"Oferta "+o.offerId,"",3,i*109+3,388,106,()=>{offerId=o.offerId;Invalidate();},o.offerId==offerId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);Label(b,"Nombre",o.displayName,16,8,355,29,20,Ink,bold:true);Label(b,"Principal",Money(o.principalCents),16,38,350,32,27,Ink,bold:true);Label(b,"Plazo",o.termDays+" días · "+o.installmentCount+" cuotas",16,75,220,23,16,GoldInk);Pill(b,o.eligible?"Disponible":"Bloqueada",259,75,116,o.eligible);}
        if(selected!=null)
        {
            var right=Tray(work,"Condiciones de la oferta",410,0,590,454);
            Label(right,"Oferta",selected.displayName,22,17,545,40,28,Ink,overrideFont:BistroBuilderTypography.Title);
            Label(right,"Recibirás","Dinero que recibirás",22,70,545,24,18,GoldInk);Label(right,"Principal",Money(selected.principalCents),22,98,545,52,41,Ink,overrideFont:BistroBuilderTypography.Title);
            Line(right,"Interés total",Money(selected.totalInterestCents),165,588);Label(right,"Tasa",BistroBuilderFinanceUiFormat.Percent(selected.totalInterestBasisPoints)+" en todo el plazo · "+selected.termDays+" días · "+selected.installmentCount+" cuotas",22,206,545,29,17,GoldInk);
            Line(right,"Total a devolver",Money(selected.totalPayableCents),237,588,true);
            if(!selected.eligible)Paragraph(right,"Bloqueo",selected.ineligibilityReason,22,286,545,42,17,GoldInk);
            Button(right,"Revisar solicitud","Revisar solicitud →",22,selected.eligible?315:340,260,37,()=>{ReviewOffer(out _);},ButtonStyle.Gold,selected.eligible);
        }
        Debt(470);
    }
    private void Debt(float y)
    {
        var l=data.liquidity;var c=Tray(work,"Deuda y capacidad",0,y,1000,171);
        string[] names={"Principal pendiente","Intereses pendientes","Deuda vencida","Préstamos activos"};string[] values={Money(l.outstandingPrincipalCents),Money(l.outstandingInterestCents),Money(l.overdueDebtCents),data.loans.Count(x=>x.status!=BistroBuilderLoanStatus.PaidOff)+" de "+service.FinancingService.MaxActiveLoans};
        for(int i=0;i<4;i++){Label(c,"Concepto",names[i],20+i*246,11,235,24,17,GoldInk);Label(c,"Cantidad",values[i],20+i*246,39,235,36,26,Ink,bold:true);}
        Label(c,"Vence","Vence hoy: "+Money(l.debtDueTodayCents)+" · Próximas cuotas: "+Money(l.debtDueWithinHorizonCents),20,86,690,30,17,GoldInk);
        Button(c,"Consultar liquidez","Consultar liquidez",752,86,227,31,ShowLiquidity,ButtonStyle.Paper,textSize:17);
    }
    private string LoanName(BistroBuilderLoanRecord l)=>data.financingOffers.FirstOrDefault(o=>o.offerId==l.offerId)?.displayName??"Préstamo";
    private static string LoanState(BistroBuilderLoanRecord l)=>l.status switch{BistroBuilderLoanStatus.Active=>"Activo",BistroBuilderLoanStatus.Delinquent=>"Con retrasos",BistroBuilderLoanStatus.Defaulted=>"Incumplido",_=>"Saldado"};
    private void DrawLoans()
    {
        var rows=data.loans.Where(l=>loanFilter==0||(loanFilter==1?l.status!=BistroBuilderLoanStatus.PaidOff:l.status==BistroBuilderLoanStatus.PaidOff)).ToList();
        var selected=rows.FirstOrDefault(l=>l.loanId==loanId)??rows.FirstOrDefault();if(selected!=null)loanId=selected.loanId;
        var list=Tray(work,"Todos los contratos",0,0,370,430);
        for(int i=0;i<3;i++){int n=i;Button(list,"Filtro préstamos "+i,new[]{"Todos","Activos","Saldados"}[i],9+i*119,10,112,29,()=>{loanFilter=n;Invalidate();},loanFilter==i?ButtonStyle.Gold:ButtonStyle.Paper,textSize:16);}
        var scroll=Scroll(list,"Lista de préstamos",5,52,358,310,Math.Max(310,rows.Count*102));
        if(rows.Count==0)Paragraph(scroll,"Sin préstamos","Todavía no hay contratos en esta vista.",18,26,320,95,22,GoldInk);
        for(int i=0;i<rows.Count;i++){var l=rows[i];var b=Button(scroll,"Préstamo "+l.loanId,"",0,i*102,356,98,()=>{loanId=l.loanId;Invalidate();},l.loanId==loanId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);Label(b,"Nombre",LoanName(l),12,7,331,27,20,Ink,bold:true);Label(b,"Deuda",Money(l.installments.Where(v=>v.status!=BistroBuilderLoanInstallmentStatus.Paid).Sum(v=>v.TotalCents)),12,34,220,38,27,Ink,bold:true);Label(b,"Estado",LoanState(l)+" · Apertura: día "+l.openedDayIndex,12,70,331,23,16,GoldInk);}
        var right=Tray(work,"Calendario de cuotas",384,0,616,430);
        if(selected==null)Paragraph(right,"Sin calendario","Los contratos aparecerán aquí con su calendario completo.",25,39,560,95,23,GoldInk);
        else
        {
            Label(right,"Nombre",LoanName(selected)+" · "+LoanState(selected),20,12,575,34,23,Ink,bold:true);
            Label(right,"Condiciones","Principal "+Money(selected.principalCents)+" · Interés "+Money(selected.totalInterestCents)+" · Total "+Money(selected.totalPayableCents),20,51,575,30,16,GoldInk);
            var schedule=Scroll(right,"Cuotas",8,91,597,243,Math.Max(243,selected.installments.Count*70));
            for(int i=0;i<selected.installments.Count;i++){var v=selected.installments[i];float yy=i*70;Label(schedule,"Cuota "+v.installmentNumber,"Cuota "+v.installmentNumber+" · Día "+v.dueDayIndex+" · "+BistroBuilderFinanceUiFormat.InstallmentStatus(v.status),12,yy,575,29,19,Ink,bold:true);Label(schedule,"Importes",Money(v.principalCents)+" principal + "+Money(v.interestCents)+" interés = "+Money(v.TotalCents)+(v.status==BistroBuilderLoanInstallmentStatus.Paid?" · Pagada el día "+v.paidDayIndex:""),12,yy+31,575,28,16,GoldInk);}
            Label(right,"Automático","Cobro automático al procesar el día, según efectivo disponible.",20,343,575,29,16,GoldInk);
        }
        Debt(446);
    }
    public bool SelectEligible(out string error){if(!Reload(out error))return false;var offer=data.financingOffers.FirstOrDefault(o=>o.eligible);if(offer==null){error="No hay ofertas elegibles.";return false;}offerId=offer.offerId;Section=BistroBuilderFinancePlayerSection.Financing;debtTab=false;loansTab=false;Invalidate();return true;}
    public bool ReviewOffer(out string error)
    {
        if(!Reload(out error))return false;var o=data.financingOffers.FirstOrDefault(o=>o.offerId==offerId);if(o==null||!o.eligible){error=o?.ineligibilityReason??"Selecciona una oferta.";message=error;return false;}
        var c=Dialog("Confirmar financiación",650,465);token=BistroBuilderFinanceDashboardService.CreateAcceptanceToken();
        Paragraph(c,"Compromiso",o.displayName+"\nEntrará en Caja: "+Money(o.principalCents)+"\nInterés total: "+Money(o.totalInterestCents)+" · "+BistroBuilderFinanceUiFormat.Percent(o.totalInterestBasisPoints)+"\nTotal a devolver: "+Money(o.totalPayableCents)+"\nPlazo: "+o.termDays+" días · "+o.installmentCount+" cuotas",24,55,600,170,23,Ink);
        // The preview schedule is built by the same canonical engine, on a disposable snapshot.
        var definition=new BistroBuilderFinancingOfferDefinition{offerId=o.offerId,displayName=o.displayName,principalCents=o.principalCents,termDays=o.termDays,totalInterestBasisPoints=o.totalInterestBasisPoints,installmentCount=o.installmentCount};
        if(BistroBuilderFinancingEngine.TryCreateLoan(new BistroBuilderFinancingSnapshot(),definition,"preview-financing",data.dayIndex,out var preview,out _))
        {var list=Scroll(c,"Vista previa de cuotas",24,236,600,114,preview.installments.Count*34);for(int i=0;i<preview.installments.Count;i++){var v=preview.installments[i];Label(list,"Cuota",v.installmentNumber+" · Día "+v.dueDayIndex+" · "+Money(v.principalCents)+" + "+Money(v.interestCents)+" = "+Money(v.TotalCents),8,i*34,582,34,18,Ink);}}
        Paragraph(c,"Regla","El principal aumenta caja y deuda. Los intereses son gasto al pagarse. Las cuotas se procesan automáticamente.",24,356,600,47,17);
        Button(c,"Cancelar financiación","Cancelar",24,416,145,34,()=>{token="";DismissModal();},ButtonStyle.Paper);
        Button(c,"Confirmar financiación","Confirmar "+Money(o.principalCents),328,416,297,34,()=>{if(!Accept(out _,out var reason)){if(modalError==null)modalError=Label(c,"Error",reason,24,393,600,22,14,GoldInk);else modalError.text=reason;}},ButtonStyle.Gold);
        error="";return true;
    }
    public bool Accept(out BistroBuilderLoanRecord loan,out string error)
    {
        loan=null;if(string.IsNullOrEmpty(token)){error="Falta una confirmación vigente.";return false;}
        if(!service.TryAcceptFinancingOffer(offerId,token,out loan,out error))return false;
        token="";loanId=loan.loanId;loansTab=true;loanFilter=0;DismissModal();Reload(out _);Invalidate();message="Financiación recibida en Caja. Consulta el calendario de cuotas.";return true;
    }
}
