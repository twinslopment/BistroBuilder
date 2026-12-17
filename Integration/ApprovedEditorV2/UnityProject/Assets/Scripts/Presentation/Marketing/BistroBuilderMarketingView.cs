using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BistroBuilder.CameraSystem;

// Approved Marketing 07. Presentation and confirmation only; 7A/3F own all mutations.
[DisallowMultipleComponent]
public sealed partial class BistroBuilderMarketingView:MonoBehaviour
{
    private BistroBuilderMarketingPlayerFacade facade;
    private BistroBuilderMarketingService marketing;
    private BistroBuilderDiscretionaryFinanceService finance;
    private BistroBuilderFinanceDashboardService dashboard;
    private BistroBuilderMarketingPlayerUiSnapshot data;
    private BistroBuilderProfessionalCameraController cameraController;
    private RestaurantEditInteractionController editController;
    private bool cameraBefore,editBefore,gated;
    private Action close;
    private Canvas canvas;
    private RectTransform surface,body,modal,list,detail,actions;
    private CanvasGroup bodyGroup;
    private TMP_FontAsset font;
    private TMP_Text modalError;
    private Texture2D decoration,titleArt;
    private float sx,sy,unit;
    private Vector2 size;
    private bool dirty,activeTab;
    private string selected="",instance="",target="",query="",message="",token="";
    private int family=-1,availability;
    private readonly List<string> comparison=new();
    private bool cashKnown;private long available;
    private static readonly string[] Families={"Publicidad y notoriedad local","Promociones y descuentos","Marketing digital","Influencers y prensa","Eventos y experiencias","Fidelización y recomendación","Promoción de cartas y platos"};
    private static readonly string[] Effects={"Demanda general","Demanda de reservas","Clientes espontáneos","Reputación","Ticket medio","Repetición de visitas","Presión operativa","Demanda del objetivo"};
    private static readonly string[] Segments={"Todos los públicos","Residentes locales","Trabajadores","Jóvenes adultos","Grupos","Parejas","Aficionados a la gastronomía","Público tradicional","Sensibles al precio","Planificadores","Clientes de alto valor"};
    private static readonly string[] Parts={"Todo el día","Desayuno","Comida","Tarde","Cena","Noche"};
    public bool IsOpen=>surface!=null&&surface.gameObject.activeSelf;
    public bool IsActiveTab=>activeTab;
    public string SelectedCampaignId=>selected;
    public string SelectedInstanceId=>instance;
    public BistroBuilderMarketingPlayerUiSnapshot Snapshot=>data;
    public void Configure(BistroBuilderMarketingPlayerFacade authority,Action requestClose)
    {
        facade=authority;close=requestClose;marketing=FindFirstObjectByType<BistroBuilderMarketingService>();finance=FindFirstObjectByType<BistroBuilderDiscretionaryFinanceService>();dashboard=FindFirstObjectByType<BistroBuilderFinanceDashboardService>();
        cameraController=FindFirstObjectByType<BistroBuilderProfessionalCameraController>();editController=FindFirstObjectByType<RestaurantEditInteractionController>();
        canvas=GetComponentInParent<Canvas>().rootCanvas;
        font=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable"));font.name="Marketing Roboto Condensed";font.boldStyle=.4f;font.boldSpacing=0;font.fallbackFontAssetTable=new(){BistroBuilderTypography.Body};
        decoration=Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");titleArt=Resources.Load<Texture2D>("BistroBuilder/UI/Marketing/marketing-title");
        surface=new GameObject("Contenido Marketing aprobado",typeof(RectTransform),typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();surface.SetParent(transform,false);Stretch(surface);surface.gameObject.SetActive(false);
        facade.ViewInvalidated+=Invalidate;if(dashboard!=null)dashboard.DashboardChanged+=Invalidate;
    }
    private void OnDestroy(){if(facade!=null)facade.ViewInvalidated-=Invalidate;if(dashboard!=null)dashboard.DashboardChanged-=Invalidate;RestoreGate();if(font!=null)Destroy(font);}
    public void Invalidate()=>dirty=true;
    public void Open(){if(IsOpen)return;surface.gameObject.SetActive(true);if(!gated){if(cameraController!=null){cameraBefore=cameraController.enabled;cameraController.enabled=false;}if(editController!=null){editBefore=editController.enabled;editController.enabled=false;}gated=true;}Reload();Invalidate();}
    public void Close(){DismissModal();if(surface!=null)surface.gameObject.SetActive(false);RestoreGate();}
    private void RestoreGate(){if(!gated)return;if(cameraController!=null)cameraController.enabled=cameraBefore;if(editController!=null)editController.enabled=editBefore;gated=false;}
    public void SetActiveTab(bool value){DismissModal();activeTab=value;Invalidate();}
    public void FilterFamily(int value){family=value;activeTab=false;Invalidate();}
    private void Reload(){if(!facade.TryBuildSnapshot(out var next,out var error)){message=error;return;}data=next;cashKnown=finance!=null&&finance.TryGetAvailableCashCents(out available,out _);}
    private void LateUpdate()
    {
        if(!IsOpen)return;
        if (BistroBuilderManagementDropdown.HasOpenList && Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){if(BistroBuilderManagementDropdown.TryConsumeEscape())return;if(modal!=null)DismissModal();else close();return;}
        var root=(RectTransform)transform;float scale=Mathf.Max(.01f,canvas.scaleFactor);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=new(0,BistroBuilderHudAppearance.FooterHeight/scale);root.offsetMax=new(0,-BistroBuilderHudAppearance.HeaderHeight/scale);
        var next=root.rect.size;if((next-size).sqrMagnitude>.25f){size=next;dirty=true;}if(!dirty||modal!=null||size.x<1||size.y<1)return;
        var obj=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;var input=obj!=null?obj.GetComponent<TMP_InputField>():null;bool searching=input!=null&&input.isFocused&&input.name=="Buscar campaña";int caret=searching?input.caretPosition:0;
        sx=size.x/1280;sy=size.y/564;unit=Mathf.Min(sx,sy);dirty=false;Reload();Draw();
        if(searching){var field=body.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name=="Buscar campaña");if(field!=null){field.ActivateInputField();field.caretPosition=caret;}}
    }
    private BistroBuilderMarketingCampaignDefinition Definition(string id){return marketing.CampaignCatalog.TryGetCampaign(id,out var d)?d:null;}
    private List<BistroBuilderMarketingPlayerTargetOption> Targets(BistroBuilderMarketingPlayerCampaignRow c)=>data.TargetsFor(c.targetKind)??new();
    private string Block(BistroBuilderMarketingPlayerCampaignRow c,string targetId)
    {
        if(c==null)return "Selecciona una campaña.";if(!string.IsNullOrEmpty(c.blockedReason))return c.blockedReason;
        if(c.targetKind!=BistroBuilderMarketingTargetKind.None&&!Targets(c).Any(t=>t.targetId==targetId))return "Selecciona un objetivo disponible.";
        if(data.activeCampaigns.Any(r=>r.campaignId==c.campaignId&&r.targetId==(c.targetKind==BistroBuilderMarketingTargetKind.None?"":targetId)))return "Esta campaña ya está activa para el mismo objetivo.";
        if(!cashKnown)return "No está disponible la autorización del gasto.";if(available<c.costCents)return "Fondos insuficientes. Disponible: "+Money(available)+".";return "";
    }
    private string RowBlock(BistroBuilderMarketingPlayerCampaignRow c){if(c.targetKind==BistroBuilderMarketingTargetKind.None)return Block(c,"");var ts=Targets(c);return ts.Any(t=>string.IsNullOrEmpty(Block(c,t.targetId)))?"":Block(c,ts.FirstOrDefault()?.targetId??"");}
    private List<BistroBuilderMarketingPlayerCampaignRow> Rows()=>data.campaigns.Where(c=>(family<0||(int)c.type==family)&&BistroBuilderInterfaceLanguage.Matches(query,c.displayName,c.description,c.effectsSummary,Families[(int)c.type])&&(availability==0||(availability==1?RowBlock(c)=="":availability==2?RowBlock(c)!="":data.activeCampaigns.Any(a=>a.campaignId==c.campaignId)))).OrderBy(c=>(int)c.type).ThenBy(c=>c.costCents).ThenBy(c=>c.displayName).ToList();
    private void Draw()
    {
        Clear(surface);body=Box(surface,"Marketing",0,0,1280,564,0,new Color32(49,44,37,255),new Color32(41,39,35,255));body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;bodyGroup=body.gameObject.AddComponent<CanvasGroup>();Sidebar();
        Label(body,"Título",activeTab?"Campañas activas":"Catálogo de campañas",260,16,620,42,26,Ivory,bold:true);
        if(data==null){Para(body,"Error",message,270,100,960,80,22,Ivory);return;}
        Label(body,"Contexto","Nivel "+data.progressionLevel+" · Disponible "+(cashKnown?Money(available):"Sin datos")+" · Día "+data.currentDayIndex,872,20,388,34,16,Ivory,TextAlignmentOptions.MidlineRight);
        if(activeTab)DrawActive();else DrawCatalog();
        if(!string.IsNullOrEmpty(message))Label(body,"Aviso",message,266,536,990,25,15,Ivory);
    }
    private void Sidebar()
    {
        var rail=Box(body,"Lateral",0,0,240,564,0,new Color32(48,43,35,255),new Color32(57,48,36,255));Box(rail,"Separador",239,0,1,564,0,Edge,Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0)Art(rail,"Marketing",titleArt,new Rect(0,0,1,1),21,8,218,67);else Label(rail,"Marketing","Marketing",23,10,214,64,36,Ivory);
        if(decoration!=null){Art(rail,"Planta y luz",decoration,new Rect(0,0,92f/489,101f/241),0,327,239,237);var c=new Color32(53,46,36,255);Box(rail,"Degradado",0,327,239,57,0,c,new Color(c.r/255f,c.g/255f,c.b/255f,0));}
        for(int i=0;i<2;i++){bool a=i==1;var b=Button(rail,a?"Campañas activas":"Catálogo de campañas","",10,91+i*84,228,70,()=>SetActiveTab(a),a==activeTab?ButtonStyle.Selected:ButtonStyle.Rail);Icon(b,a?"calendar":"marketing",20,22,27,Ivory);Para(b,"Texto",a?"Campañas\nactivas":"Catálogo de\ncampañas",65,8,156,56,22,Ivory);}
    }
    private RectTransform Tray(RectTransform p,string title,float x,float y,float w,float h,string glyph="marketing")
    {var r=Box(p,title,x,y,w,h,14,Stone,Coal,Edge);Icon(r,glyph,15,13,20,Ivory);Label(r,"Cabecera",title,44,0,w-58,43,19,Ivory,bold:true);return Box(r,"Marfil",1,43,w-2,h-45,12,Cream,Paper,Ivory);}
    private void Para(RectTransform p,string name,string text,float x,float y,float w,float h,float fs=17,Color? color=null,bool bold=false){var t=Label(p,name,text,x,y,w,h,fs,color??GoldInk,bold:bold);t.textWrappingMode=TextWrappingModes.Normal;}
    private void DrawCatalog()
    {
        var rows=Rows();if(!rows.Any(c=>c.campaignId==selected)){selected=rows.FirstOrDefault()?.campaignId??"";target="";}
        var c=rows.FirstOrDefault(r=>r.campaignId==selected);if(c!=null&&c.targetKind!=BistroBuilderMarketingTargetKind.None&&!Targets(c).Any(t=>t.targetId==target))target=Targets(c).FirstOrDefault()?.targetId??"";
        var sheet=Tray(body,"Campañas del restaurante",260,71,535,453);
        Label(sheet.parent as RectTransform,"Contador",BistroBuilderInterfaceLanguage.Format("{0} de {1}", rows.Count, data.campaigns.Count),407,3,110,29,15,Ivory,TextAlignmentOptions.MidlineRight);
        Input(sheet,"Buscar campaña",query,14,12,505,q=>{query=q;Invalidate();});
        Dropdown(sheet,"Familia de campaña",new[]{"Todas las familias"}.Concat(Families).ToArray(),family+1,14,57,341,i=>{family=i-1;Invalidate();});
        Dropdown(sheet,"Disponibilidad",new[]{"Todas","Disponibles","Bloqueadas","Ya activas"},availability,364,57,155,i=>{availability=i;Invalidate();});
        list=Scroll(sheet,"Campañas publicadas",3,103,526,261,Math.Max(261,rows.Count*113));
        if(rows.Count==0)Para(list,"Sin coincidencias","Sin coincidencias. Prueba otra búsqueda o vuelve a todas las familias.",25,30,475,100,22);
        for(int i=0;i<rows.Count;i++)DrawRow(rows[i],i*113);
        Label(sheet,"Coste único","Coste único · días de juego",16,371,282,30,15,GoldInk);
        Button(sheet,"Comparar campañas","Comparar ("+comparison.Count+")",349,369,169,31,ShowCompare,ButtonStyle.Paper,comparison.Count>=2,16);
        detail=Tray(body,"Ficha de campaña",809,71,451,453,"rules");
        if(c==null){Para(detail,"Selecciona","Elige una campaña para consultar sus condiciones.",22,30,408,100,22);return;}
        DrawDetail(c);
    }
    private void DrawRow(BistroBuilderMarketingPlayerCampaignRow c,float y)
    {
        string reason=RowBlock(c);var row=Button(list,"Campaña "+c.campaignId,"",0,y,522,110,()=>{selected=c.campaignId;target="";Invalidate();},selected==c.campaignId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
        Icon(row,"marketing",14,18,25,GoldInk);Para(row,"Nombre",c.displayName,51,7,332,45,20,Ink,true);
        Label(row,"Precio",Money(c.costCents),375,8,135,35,21,Ink,TextAlignmentOptions.MidlineRight,true);
        Label(row,"Descripción",c.description,51,53,330,24,15,GoldInk);
        Label(row,"Condiciones",c.durationDays+" días · Nivel "+c.minProgressionLevel+" · "+(c.targetKind==BistroBuilderMarketingTargetKind.None?"General":c.targetKind==BistroBuilderMarketingTargetKind.Dish?"Plato":"Carta"),51,80,325,25,15,GoldInk);
        Pill(row,reason==""?"Disponible":reason.Contains("ya está activa")?"Ya activa":!c.progressionUnlocked?"Nivel "+c.minProgressionLevel:"Bloqueada",395,48,115,reason=="");
        Button(row,"Comparar "+c.campaignId,comparison.Contains(c.campaignId)?"✓ Comparar":"+ Comparar",395,79,115,25,()=>{if(comparison.Contains(c.campaignId))comparison.Remove(c.campaignId);else if(comparison.Count<3)comparison.Add(c.campaignId);else message="Puedes comparar hasta tres campañas.";Invalidate();},ButtonStyle.Paper,textSize:13);
    }
    private float Wrap(RectTransform parent,string name,string text,float x,float y,float width,float fs,Color color)
    {var label=Label(parent,name,text,x,y,width,60,fs,color,bold:fs>=23);label.textWrappingMode=TextWrappingModes.Normal;label.alignment=TextAlignmentOptions.TopLeft;float h=Mathf.Max(fs*1.4f,label.GetPreferredValues(BistroBuilderInterfaceLanguage.Text(text),width*sx,10000).y/sy+3);label.rectTransform.sizeDelta=new Vector2(width*sx,h*sy);return y+h;}
    private float EffectRows(RectTransform p,BistroBuilderMarketingCampaignDefinition d,float y,float width)
    {
        foreach(var m in d.modifiers)
        {int v=m.kind==BistroBuilderMarketingModifierKind.Reputation?m.flatPoints:m.basisPoints;bool risk=m.kind==BistroBuilderMarketingModifierKind.OperationalPressure?v>0:v<0;Color col=risk?new Color32(151,82,48,255):Green;
            Label(p,"Efecto",Effects[(int)m.kind],18,y,width-110,27,18,Ink);Label(p,"Valor",m.kind==BistroBuilderMarketingModifierKind.Reputation?(v>0?"+":"")+v+" pts":SignedPercent(v),width-97,y,78,29,20,col,TextAlignmentOptions.MidlineRight,true);Label(p,"Alcance",Segments[(int)m.segment]+" · "+Parts[(int)m.dayPart],18,y+28,width-36,24,14,GoldInk);y+=49;}
        return y;
    }
    private void DrawDetail(BistroBuilderMarketingPlayerCampaignRow c)
    {
        string reason=Block(c,target);float actionHeight=string.IsNullOrEmpty(reason)?70:120;
        var content=Scroll(detail,"Detalle comercial",2,2,445,405-actionHeight,430+(c.targetKind==BistroBuilderMarketingTargetKind.None?0:84));
        Label(content,"Familia",Families[(int)c.type]+" · Nivel "+c.minProgressionLevel,20,8,405,24,14,GoldInk);
        float nameEnd=Wrap(content,"Nombre de campaña",c.displayName,20,37,405,25,Ink);
        float descriptionEnd=Wrap(content,"Descripción completa",c.description,20,nameEnd+6,405,16,GoldInk);
        float costY=descriptionEnd+9;
        Label(content,"Coste","Coste único",20,costY,220,23,15,GoldInk);
        Label(content,"Precio",Money(c.costCents),20,costY+24,242,46,33,Ink,overrideFont:BistroBuilderTypography.Title);
        Label(content,"Duración",c.durationDays+" días",275,costY+22,147,40,25,Ink,bold:true);
        float y=costY+79;
        if(c.targetKind!=BistroBuilderMarketingTargetKind.None){var ts=Targets(c);Label(content,"Objetivo",c.targetKind==BistroBuilderMarketingTargetKind.Dish?"Plato que quieres promocionar":"Carta que quieres promocionar",20,y,405,25,17,GoldInk);Dropdown(content,"Objetivo de campaña",ts.Count>0?ts.Select(t=>t.displayName).ToArray():new[]{"Sin objetivos disponibles"},Math.Max(0,ts.FindIndex(t=>t.targetId==target)),20,y+30,405,i=>{target=ts[i].targetId;Invalidate();},ts.Count>0);y+=82;}
        Label(content,"Modificadores","Efectos publicados",20,y,405,28,18,Ink,bold:true);y=EffectRows(content,Definition(c.campaignId),y+34,441);
        Para(content,"Nota","Modificadores por público y franja. El resultado depende de la actividad del restaurante.",20,y+5,405,55,15);
        content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max(content.sizeDelta.y,(y+67)*sy));
        actions=Box(detail,"Acción",1,405-actionHeight,447,actionHeight,0,Cream,Paper);
        float buttonY=7;if(reason!=""){Para(actions,"Requisito",reason,18,5,411,46,16);buttonY=59;}
        Button(actions,"Revisar contratación","Revisar contratación →",20,buttonY,407,36,ReviewStart,ButtonStyle.Gold,reason=="");Label(actions,"Pago","Pago inmediato y no reembolsable.",20,buttonY+38,407,21,14,GoldInk,TextAlignmentOptions.Center);
    }
    private void DrawActive()
    {
        var rows=data.activeCampaigns;var summary=Box(body,"Resumen de campañas",260,71,1000,78,12,Cream,Paper,Ivory);
        Label(summary,"Vigentes","Campañas vigentes",18,9,205,25,16,GoldInk);Label(summary,"Número",rows.Count.ToString(),18,35,205,34,25,Ink,bold:true);
        Label(summary,"Pagado","Importe pagado por las vigentes",242,9,400,25,16,GoldInk);Label(summary,"Pagado importe",Money(rows.Sum(r=>r.paidCostCents)),242,35,400,34,25,Ink,bold:true);
        Label(summary,"Cambio",rows.Count>0?"Próximo cambio: día "+rows.Min(r=>r.endDayExclusive):"Sin campañas activas",682,9,300,25,16,GoldInk);Label(summary,"No devolución","Coste ya abonado · sin devolución",682,39,300,25,16,GoldInk);
        if(rows.Count==0){var e=Tray(body,"Campañas en marcha",260,163,1000,361,"calendar");Para(e,"Sin campañas","Tu próxima campaña empieza en el catálogo",120,55,760,80,30,Ink);Para(e,"Seguimiento","Aquí aparecerán las campañas vigentes, sus objetivos, efectos y días restantes.",150,137,700,60,21);Button(e,"Explorar campañas","Explorar campañas →",345,233,310,39,()=>SetActiveTab(false),ButtonStyle.Gold);return;}
        if(!rows.Any(r=>r.instanceId==instance))instance=rows[0].instanceId;
        var left=Tray(body,"Campañas en marcha",260,163,535,361,"calendar");var scroll=Scroll(left,"Campañas vigentes",3,3,526,310,Math.Max(310,rows.Count*110));
        for(int i=0;i<rows.Count;i++){var r=rows[i];var b=Button(scroll,"Activa "+r.instanceId,"",0,i*110,522,107,()=>{instance=r.instanceId;Invalidate();},r.instanceId==instance?ButtonStyle.SelectedPaper:ButtonStyle.Paper);Para(b,"Nombre",r.displayName,16,7,340,46,21,Ink,true);Pill(b,r.daysRemaining==1?"Último día":r.daysRemaining+" días",394,10,115,true);Label(b,"Objetivo",r.targetDisplayName,16,56,490,24,16,GoldInk);Label(b,"Vigencia","Días "+r.startDayIndex+"–"+(r.endDayExclusive-1)+" · "+Money(r.paidCostCents)+" pagados",16,81,490,24,15,GoldInk);}
        var record=rows.First(r=>r.instanceId==instance);var right=Tray(body,"Seguimiento de campaña",809,163,451,361,"calendar");var d=Definition(record.campaignId);var content=Scroll(right,"Detalle de seguimiento",2,2,445,235,340+d.modifiers.Count*57);
        Label(content,"Familia",Families[(int)record.type],20,8,405,25,14,GoldInk);Para(content,"Nombre",record.displayName,20,37,405,44,25,Ink,true);Label(content,"Restante",record.daysRemaining==1?"Último día":record.daysRemaining+" días restantes",20,88,405,41,30,Ink);
        Para(content,"Periodo","Desde el día "+record.startDayIndex+" hasta el "+(record.endDayExclusive-1)+". Deja de aplicarse al comenzar el día "+record.endDayExclusive+".",20,138,405,49,17);
        Label(content,"Pago","Importe ya pagado: "+Money(record.paidCostCents),20,196,405,31,21,Ink,bold:true);Label(content,"Objetivo","Objetivo: "+record.targetDisplayName,20,232,405,30,18,GoldInk);EffectRows(content,d,276,441);
        Button(right,"Cancelar campaña","Cancelar campaña",20,248,407,36,ReviewCancel,ButtonStyle.Paper);Label(right,"No reembolso","Detiene efectos futuros · sin reembolso",20,288,407,25,14,GoldInk,TextAlignmentOptions.Center);
    }
    public void ReviewStart()
    {
        Reload();var c=data?.campaigns.FirstOrDefault(r=>r.campaignId==selected);var reason=Block(c,target);if(reason!=""){message=reason;Invalidate();return;}
        string campaign=c.campaignId,chosen=c.targetKind==BistroBuilderMarketingTargetKind.None?"":target;var d=Definition(campaign);var card=Dialog("Confirmar contratación",680,480);token=Guid.NewGuid().ToString("N");string operation=token;
        var scroll=Scroll(card,"Condiciones antes de contratar",20,52,640,346,350+d.modifiers.Count*57);
        Para(scroll,"Nombre",c.displayName,4,4,628,58,26,Ink);Label(scroll,"Cargo","Cargo inmediato: "+Money(c.costCents),4,65,628,39,27,Ink,bold:true);
        string targetName=c.targetKind==BistroBuilderMarketingTargetKind.None?"General":Targets(c).First(t=>t.targetId==chosen).displayName;
        Para(scroll,"Vigencia",c.durationDays+" días · Desde hoy, día "+data.currentDayIndex+", hasta el "+(data.currentDayIndex+c.durationDays-1)+"\nObjetivo: "+targetName,4,110,628,63,20,Ink);
        float y=EffectRows(scroll,d,183,636);Para(scroll,"Condiciones","Pago inmediato y no reembolsable, incluso si cancelas después. Los modificadores no garantizan clientes ni beneficios.",8,y+8,620,70,18);
        Button(card,"Volver contratación","Volver",20,425,150,36,DismissModal,ButtonStyle.Paper);
        Button(card,"Confirmar contratación","Confirmar "+Money(c.costCents),362,425,296,36,()=>
        {
            if(token!=operation)return;
            // Facade revalidates level, current target, duplicates and the financial debit.
            if(!facade.TryStartCampaign(campaign,chosen,out var started,out var error)){if(modalError==null)modalError=Label(card,"Error",error,20,400,638,23,15,GoldInk);else modalError.text=error;return;}
            token="";instance=started.instanceId;activeTab=true;DismissModal();message="Campaña iniciada. Cargo único de "+Money(started.paidCostCents)+".";Invalidate();
        },ButtonStyle.Gold);
    }
    public void ReviewCancel()
    {
        Reload();var r=data.activeCampaigns.FirstOrDefault(a=>a.instanceId==instance);if(r==null)return;
        var card=Dialog("Cancelar campaña",620,340);Para(card,"Campaña",r.displayName,24,55,572,61,26,Ink);Para(card,"Condiciones","Objetivo: "+r.targetDisplayName+"\nSe detienen los efectos futuros. Los "+Money(r.paidCostCents)+" pagados no se reembolsan. Los efectos ya materializados se conservan.",24,128,572,124,20);
        Button(card,"Mantener campaña","Mantener campaña",24,284,265,36,DismissModal,ButtonStyle.Gold);Button(card,"Confirmar cancelación","Confirmar cancelación",309,284,287,36,()=>{if(!facade.TryCancelCampaign(r.instanceId,out _,out var error)){message=error;DismissModal();Invalidate();return;}DismissModal();message="Campaña cancelada. Sin reembolso.";Invalidate();},ButtonStyle.Paper);
    }
    private void ShowCompare()
    {
        if(comparison.Count<2)return;var card=Dialog("Comparar campañas",970,460);var scroll=Scroll(card,"Comparación",17,52,936,385,630);
        float width=930f/comparison.Count;for(int i=0;i<comparison.Count;i++){var d=Definition(comparison[i]);var col=Box(scroll,"Campaña comparada",i*width+3,0,width-8,610,8,Cream,Paper,Brass);Para(col,"Nombre",d.displayName,15,9,width-38,89,22,Ink);Label(col,"Coste",Money(d.baseCostCents),15,102,width-38,45,29,Ink,bold:true);Para(col,"Condiciones",d.durationDays+" días · Nivel "+d.minProgressionLevel+"\n"+(d.targetKind==BistroBuilderMarketingTargetKind.None?"General":d.targetKind==BistroBuilderMarketingTargetKind.Dish?"Objetivo: plato":"Objetivo: carta"),15,155,width-38,65,18);EffectRows(col,d,232,width-10);}
    }
    private static string SignedPercent(int value)=>(value>0?"+":value<0?"−":"")+(Math.Abs(value)/100m).ToString("0.##",BistroBuilderInterfaceLanguage.Culture)+" %";
}
