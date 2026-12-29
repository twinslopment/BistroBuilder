using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Presentation over the canonical Activity feed. No prototype data or alternate gameplay state.
public sealed partial class BistroBuilderActividadView : MonoBehaviour
{
    BistroBuilderUiShell shell;
    ActivityPanelController owner;
    ActivityFeedService feed;
    ActivityTargetRouter router;
    BistroBuilderTableSelectionController selection;
    BistroBuilderTableContextActionService actions;
    OrderSystem orders;
    BistroBuilderCanonicalOrderService canonical;
    BistroBuilderDishCatalogService dishes;
    Canvas canvas;
    RectTransform surface, body, left, right, oldLeft, oldRight, modal;
    CanvasGroup bodyGroup;
    TMP_FontAsset font;
    Graphic indicator;
    Vector2 size;
    float sx, sy, unit, nextContext;
    string feedKey, contextKey, feedback = "";
    long selectedSequence;
    List<ActivityDisplayEntry> entries = new();
    ActivityTemplateFormatter formatter;
    public bool IsPanelVisible => left != null && left.gameObject.activeInHierarchy;
    public bool IsContextVisible => right != null && right.gameObject.activeInHierarchy;
    public bool IsModalOpen => modal != null;
    private int sceneInputReleaseFrame=-1;
    public bool BlocksSceneInput => modal!=null||Time.frameCount<=sceneInputReleaseFrame;
    public bool IsCriticalIndicatorVisible => indicator != null && indicator.gameObject.activeInHierarchy;
    private int criticalCount = -1;
    private void InvalidateCriticalCount() => criticalCount = -1;
    public int PendingCriticalCount
    {
        get
        {
            if (feed == null) return 0;
            if (criticalCount < 0)
                criticalCount = feed.Events.Count(e => e != null && !e.resolved &&
                    ActivityEventCatalog.TryGet(e.eventId, out var d) && d.Severity == ActivitySeverity.Critical);
            return criticalCount;
        }
    }
    public IReadOnlyList<ActivityDisplayEntry> Entries => entries;

    public void Configure(ActivityPanelController controller, ActivityFeedService source, ActivityTargetRouter targets)
    {
        if (feed != null) feed.Changed -= InvalidateCriticalCount;
        owner = controller; feed = source; router = targets; shell = GetComponent<BistroBuilderUiShell>();
        InvalidateCriticalCount();
        if (feed != null) feed.Changed += InvalidateCriticalCount;
        selection = FindFirstObjectByType<BistroBuilderTableSelectionController>();
        actions = FindFirstObjectByType<BistroBuilderTableContextActionService>();
        orders = FindFirstObjectByType<OrderSystem>(); canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>(); dishes=FindFirstObjectByType<BistroBuilderDishCatalogService>();
        var shellRoot = (RectTransform)shell.transform.Find(BistroBuilderUiShell.RootName);
        canvas = shellRoot.GetComponentInParent<Canvas>().rootCanvas;
        oldLeft = (RectTransform)shellRoot.Find(BistroBuilderUiShell.ActivityPanelName);
        oldRight = (RectTransform)shellRoot.Find(BistroBuilderUiShell.ContextPanelName);
        foreach (var panel in new[] { oldLeft, oldRight })
        {
            if (panel == null) continue;
            var g = panel.TryGetComponent<CanvasGroup>(out var existingCanvasGroup) ? existingCanvasGroup : panel.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0; g.blocksRaycasts = g.interactable = false;
        }
        font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable"));
        font.name = "Actividad Roboto Condensed"; font.boldStyle = .4f; font.boldSpacing = 0;
        font.fallbackFontAssetTable = new() { BistroBuilderTypography.Body };
        surface = new GameObject("Actividad aprobada", typeof(RectTransform), typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(shellRoot, false); Stretch(surface);
        body = new GameObject("Paneles de juego", typeof(RectTransform)).GetComponent<RectTransform>(); body.SetParent(surface,false); Stretch(body);
        bodyGroup = body.gameObject.AddComponent<CanvasGroup>(); Layout();
    }
    void OnDestroy()
    {
        if (feed != null) feed.Changed -= InvalidateCriticalCount;
        if (font != null) Destroy(font);
    }
    void Layout()
    {
        float sc = Mathf.Max(.01f, canvas.scaleFactor); sx = sy = unit = 1 / sc;
        size = ((RectTransform)canvas.transform).rect.size;
    }
    bool Wide => Screen.width >= 1600;
    float Margin => Wide ? 22 : 16;
    float Top => BistroBuilderHudAppearance.HeaderHeight + Margin;
    float Height => Screen.height - Top - BistroBuilderHudAppearance.FooterHeight - Margin;
    float LeftWidth => Mathf.Clamp(Screen.width * .283f, 330, 435);
    float RightWidth => Mathf.Clamp(Screen.width * .26f, 300, 380);
    public void Present(List<ActivityDisplayEntry> snapshot, ActivityTemplateFormatter textFormatter)
    {
        entries.Clear();
        entries.AddRange(snapshot);
        formatter = textFormatter;
        if (surface == null) return;
        Layout();
        string key = Screen.width + ":" + Screen.height + ":" + canvas.scaleFactor + ":" +
            BistroBuilderHudAppearance.HeaderHeight + ":" + BistroBuilderHudAppearance.FooterHeight +
            ":" + owner.ActiveFilter + ":" + feedback + ":" + BistroBuilderInterfaceLanguage.Selected;
        if (left == null || key != feedKey) { feedKey = key; DrawLeft(); }
        int pinned = entries.Count(e => !e.IsResolved && e.Definition.Severity == ActivitySeverity.Critical);
        pinnedText.text = pinned == 0 ? "" : pinned + (pinned == 1 ? " aviso fijado" : " avisos fijados");
        int critical = PendingCriticalCount;
        criticalText.text = critical == 0 ? "" : critical + " críticas";
        countText.text = entries.Count + " avisos · agrupación activa";
        emptyTitle.gameObject.SetActive(entries.Count == 0);
        emptyHint.gameObject.SetActive(entries.Count == 0);
        feedPager.SetFeed(entries.Count, (Wide ? 104 : 87) * sy, BindFeedPage);
    }
    private RestaurantEditModeService editMode;
    void LateUpdate()
    {
        if (surface == null) return;
        if (editMode == null) editMode = FindFirstObjectByType<RestaurantEditModeService>();
        bool play = !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking && (editMode == null || !editMode.IsEditModeActive);
        bool showLeft = play && oldLeft != null && oldLeft.gameObject.activeInHierarchy;
        bool showRight = play && oldRight != null && oldRight.gameObject.activeInHierarchy && selection?.SelectedTable != null;
        if (left != null) left.gameObject.SetActive(showLeft);
        if (right != null) right.gameObject.SetActive(showRight);
        UpdateIndicator(play && !showLeft && PendingCriticalCount > 0);
        UpdatePantryWarning(play);
        if (!play || shell.HasManagementScreenOpen) DismissModal();
        if (modal != null && Keyboard.current?.escapeKey.wasPressedThisFrame == true) DismissModal();
        if (Time.unscaledTime < nextContext) return;
        nextContext = Time.unscaledTime + .2f; Layout();
        var table = selection?.SelectedTable;
        string key = Screen.width + ":" + Screen.height + ":" + canvas.scaleFactor + ":" + (table != null ? ContextFingerprint(table) : "none");
        if (key != contextKey) { contextKey = key; DrawContext(table); }
        if (right != null) right.gameObject.SetActive(showRight);
        CenterModal();
    }
    void UpdateIndicator(bool visible)
    {
        if (indicator == null)
        {
            var button = shell.transform.Find(BistroBuilderUiShell.RootName)?.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "BBNav_Actividad");
            if (button == null) return;
            var r = new GameObject("Crítico pendiente", typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(button.transform,false);
            r.anchorMin = r.anchorMax = new Vector2(.5f,1); r.pivot = new Vector2(.5f,1);
            r.anchoredPosition = new Vector2(19 / canvas.scaleFactor, -10 / canvas.scaleFactor); r.sizeDelta = Vector2.one * (9 / canvas.scaleFactor);
            var dot=r.gameObject.AddComponent<BistroBuilderPersonalSurface>();var amber=new Color32(239,183,89,255);dot.SetColors(amber,amber,4.5f/canvas.scaleFactor,null,0);indicator=dot;indicator.raycastTarget=false;
        }
        indicator.gameObject.SetActive(visible);
    }
    void DrawLeft()
    {
        string focus=FocusedWithin(left);
        feedRows.Clear();
        if (left != null) { left.gameObject.SetActive(false); Destroy(left.gameObject); }
        float w=LeftWidth,h=Height,header=Wide?76:63;
        left=Box(body,"Panel Actividad",Margin,Top,w,h,13,Stone,Coal,Edge); left.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;
        Box(left,"Hoja marfil",1,header,w-2,h-header-1,11,Cream,Paper,Ivory);
        Label(left,"Actividad","Actividad",16,9,w-154,header-10,Wide?34:28,Ivory,overrideFont:BistroBuilderTypography.Title);
        criticalText=Label(left,"Críticas","",w-157,15,112,28,Wide?15:13,Brass);
        Button(left,"Ocultar Actividad","×",w-39,18,25,25,()=>shell.NavigateApprovedActivity(),textSize:19);
        float fy=header+13,fx=12; string[] names={"Hoy","Incidencias","Oportunidades","Reservas"}; float[] ratios={.15f,.26f,.34f,.25f};
        for(int i=0;i<4;i++){int f=i;float bw=(w-32)*ratios[i];bool active=owner.ActiveFilter==(ActivityFilter)i;var filter=Button(left,"Filtro Actividad "+i,names[i],fx,fy,bw,29,()=>{feedback="";owner.SetFilter((ActivityFilter)f);},active?ButtonStyle.Gold:ButtonStyle.Dark,textSize:Wide?16:13);filter.GetComponent<BistroBuilderPersonalSurface>().SetColors(active?GoldTop:Stone,active?GoldBottom:Coal,14*unit,active?Brass:Edge,unit);fx+=bw+3;}
        Label(left,"Ámbito",names[(int)owner.ActiveFilter],13,fy+37,w-26,26,13,GoldInk);
        pinnedText=Label(left,"Avisos fijados","",w-148,fy+37,134,26,Wide?14:12,GoldInk,TextAlignmentOptions.MidlineRight);
        float y=fy+69,foot=feedback.Length>0?55:34,viewH=Mathf.Max(90,h-y-foot);
        feedContent=Scroll(left,"Feed de Actividad",2,y,w-4,viewH,viewH);
        feedPager = feedContent.GetComponentInParent<BistroBuilderPagedViewport>(true);
        emptyTitle=Label(feedContent,"Sin actividad","Todo tranquilo por aquí",18,38,w-48,43,23,Ink);
        emptyHint=Label(feedContent,"Ayuda vacío","Los acontecimientos aparecerán aquí.",18,85,w-48,30,15,GoldInk);
        countText=Label(left,"Conteo","",13,h-foot+4,w-128,26,Wide?14:12,GoldInk);
        Button(left,"Ayuda Actividad","Cómo funciona",w-115,h-foot+3,103,27,ShowHelp,ButtonStyle.Rail,textSize:Wide?15:13).GetComponentInChildren<TMP_Text>().color=GoldInk;
        if(feedback.Length>0)Label(left,"Destino no disponible",feedback,13,h-29,w-26,25,12,GoldInk);
        RestoreFocus(left,focus);
    }
    private sealed class FeedRow
    {
        public ActivityDisplayEntry entry;
        public RectTransform root, highlight, marker;
        public Image icon;
        public TMP_Text title, stamp, body, status;
    }
    private readonly List<FeedRow> feedRows = new();
    private BistroBuilderPagedViewport feedPager;
    private RectTransform feedContent;
    private TMP_Text criticalText, pinnedText, countText, emptyTitle, emptyHint;

    private FeedRow CreateFeedRow(int slot)
    {
        float w=LeftWidth, rowH=Wide?104:87, iconSize=Wide?59:49, tx=iconSize+22;
        var item = new FeedRow();
        // Clicks always refer to the entry currently displayed in this slot.
        var row = item.root = Button(feedContent,"Actividad evento","",0,slot*rowH,w-10,rowH,
            ()=> { if (item.entry != null) Route(item.entry); },ButtonStyle.Rail);
        item.highlight = Box(row,"Prioridad",0,0,w-10,rowH,0,new Color32(239,218,181,230),Paper);
        item.marker = Box(row,"Marca crítica",0,0,3,rowH,0,Brass,GoldInk);
        Box(row,"Línea",0,rowH-1,w-10,1,0,new Color32(190,166,127,90),new Color32(190,166,127,90));
        item.icon=Place(row,"Icono aprobado",10,(rowH-iconSize)/2,iconSize,iconSize).gameObject.AddComponent<Image>();
        item.icon.preserveAspect=true;
        item.icon.raycastTarget=false;
        item.title=Label(row,"Título","",tx,10,w-tx-66,25,Wide?20:17,Ink,bold:true);
        item.stamp=Label(row,"Hora","",w-79,11,60,23,Wide?13:11,GoldInk,TextAlignmentOptions.MidlineRight);
        item.body=Label(row,"Descripción","",tx,35,w-tx-20,24,Wide?17:14,GoldInk);
        item.status=Label(row,"Estado","",tx,rowH-26,w-tx-20,21,Wide?13:11,GoldInk);
        return item;
    }

    private void BindFeedPage(int first, int capacity)
    {
        int count = Mathf.Clamp(entries.Count - first, 0, capacity);
        while (feedRows.Count < count) feedRows.Add(CreateFeedRow(feedRows.Count));
        for (int i = 0; i < feedRows.Count; i++)
        {
            var row = feedRows[i];
            row.root.gameObject.SetActive(i < count);
            if (i >= count) { row.entry = null; continue; }
            var e = entries[first + i];
            if (row.entry?.Primary.sequence != e.Primary.sequence)
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == row.root.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
                row.root.name = "Actividad evento " + e.Primary.sequence;
            }
            row.entry = e;
            var text = formatter.Format(e);
            bool critical = !e.IsResolved && e.Definition.Severity == ActivitySeverity.Critical;
            row.highlight.gameObject.SetActive(critical || selectedSequence == e.Primary.sequence);
            row.marker.gameObject.SetActive(critical);
            row.icon.sprite = ActivityIconResolver.ResolveOrNull(e.Definition.IconFamilyKey);
            row.icon.enabled = row.icon.sprite != null;
            row.title.text = text.Title;
            row.stamp.text = Stamp(e.Primary);
            row.body.text = text.Body;
            row.status.text = e.IsResolved ? "Resuelta" : critical ? "Crítica pendiente" :
                e.Definition.Severity == ActivitySeverity.Attention ? "Atención" :
                e.Definition.Category == ActivityCategory.Opportunity ? "Oportunidad" :
                e.Definition.Category == ActivityCategory.Reservation ? "Reserva" : "Acontecimiento";
        }
    }

    string Stamp(ActivityEventInstance e){int m=(int)e.minuteOfDay;return(e.dayIndex==feed.CurrentDayIndex?"":"D"+e.dayIndex+" · ")+ (m/60).ToString("00")+":"+(m%60).ToString("00");}
    void Route(ActivityDisplayEntry entry)
    {
        selectedSequence=entry.Primary.sequence;
        feedback=router!=null&&router.TryRoute(entry)?"":"El destino no está disponible. Se conserva el aviso.";
        // Preserve the current page when following an event. New feedback
        // changes the layout key on the next refresh.
        if (feedPager != null) feedPager.GoToPage(feedPager.CurrentPage);
    }
    string ContextFingerprint(RestaurantTable t)
    {
        var order=GetOrder(t);
        return t.TableId+":"+t.CurrentState+":"+t.AssignedCustomerGroup?.GroupId+":"+(order?.Revision??0)+":"+WaitInfo(t)+":"+CanAct(t,"explain")+":"+CanAct(t,"apology")+":"+CanAct(t,"bill");
    }
    BistroBuilderCanonicalOrder GetOrder(RestaurantTable t)
    {
        var active=orders?.GetActiveOrderForTable(t);
        return active!=null&&active.HasCanonicalOrder&&canonical!=null&&canonical.TryGetOrderSnapshot(active.CanonicalOrderId,out var o)?o:null;
    }
    bool CanAct(RestaurantTable t,string kind)
    {
        if(actions==null||t==null)return false;
        return kind=="explain"?actions.TryGetActiveWaitSnapshot(t,out var s)&&s.CanExplainDelay:kind=="apology"?actions.TryGetApologySnapshot(t,out var a)&&a.CanApologize:actions.TryGetBillSnapshot(t,out var b)&&b.CanAccelerate;
    }
    string WaitInfo(RestaurantTable t)=>actions!=null&&actions.TryGetActiveWaitSnapshot(t,out var s)?(s.TimingState==BistroBuilderServiceTimingState.Critical?"Crítico":s.TimingState==BistroBuilderServiceTimingState.Attention?"Atención":"Dentro de lo previsto")+" · "+Mathf.FloorToInt(s.WaitSeconds/60)+" min":"Sin espera activa";
    void DrawContext(RestaurantTable t)
    {
        string focus=FocusedWithin(right);
        if(right!=null){right.gameObject.SetActive(false);Destroy(right.gameObject);}if(t==null)return;
        float w=RightWidth,header=Wide?76:63,h=Mathf.Min(Height,Wide?690:530),pad=Wide?25:18;
        right=Box(body,"Contexto de mesa aprobado",Screen.width-Margin-w,Top,w,h,13,Stone,Coal,Edge);right.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;
        Icon(right,"activity-table",16,(header-22)/2,22,Ivory);
        Label(right,"Contexto","Contexto de mesa",46,10,w-88,header-12,Wide?25:21,Ivory,bold:true);
        Button(right,"Cerrar contexto","×",w-39,18,25,25,()=>selection.ClearSelection(),textSize:19);
        Box(right,"Hoja marfil",1,header,w-2,h-header-1,11,Cream,Paper,Ivory);
        var content=Scroll(right,"Información y acciones",2,header+2,w-4,h-header-5,440);
        var symbol=Box(content,"Símbolo de mesa",pad,22,46,46,23,new Color32(245,226,184,255),new Color32(225,203,160,255),Brass);
        Icon(symbol,"activity-table",10,10,26,GoldInk);
        Label(content,"Mesa seleccionada","Mesa "+t.TableId,pad+62,15,w-pad*2-62,43,Wide?34:30,GoldInk,overrideFont:BistroBuilderTypography.Title);
        Label(content,"Comensales",(t.AssignedCustomerGroup?.GroupSize??0)+" comensales",pad+62,58,w-pad*2-62,26,14,GoldInk);
        string band=actions!=null&&actions.TryGetActiveWaitSnapshot(t,out var timing)?timing.TimingState==BistroBuilderServiceTimingState.Critical?"Crítico":timing.TimingState==BistroBuilderServiceTimingState.Attention?"Atención":"Normal":"Normal";
        Pill(content,band,pad,90,79,false);
        var order=GetOrder(t);float y=132;
        Fact(content,"Estado actual",BistroBuilderUiShell.ApprovedTableState(t.CurrentState),pad,y,w);y+=42;
        Fact(content,"Espera",WaitInfo(t),pad,y,w);y+=42;
        Fact(content,"Comanda",order?.OrderId??"Sin comanda activa",pad,y,w);y+=42;
        Fact(content,"Importe",order!=null?BistroBuilderFinanceUiFormat.Money(order.CalculateTotalPriceCents()):"—",pad,y,w);y+=53;
        Button(content,"Consultar comanda","Consultar comanda",pad,y,w-pad*2,36,()=>ShowOrder(t),ButtonStyle.Paper);y+=45;
        if(t.AssignedCustomerGroup!=null){Button(content,"Gestionar comanda","Gestionar comanda",pad,y,w-pad*2,34,()=>{DismissModal();shell.ManageApprovedTable(t);},ButtonStyle.Paper);y+=43;}
        foreach(var action in new[]{("explain","Explicar demora"),("apology","Disculpa"),("bill","Agilizar cuenta")})if(CanAct(t,action.Item1)){string kind=action.Item1;Button(content,action.Item2,action.Item2,pad,y,w-pad*2,36,()=>Confirm(t,kind),kind=="explain"?ButtonStyle.Gold:ButtonStyle.Paper);y+=45;}
        var note=Label(content,"Ayuda contexto","Las acciones disponibles dependen del estado actual de la mesa.",pad,y+6,w-pad*2,48,13,GoldInk);note.textWrappingMode=TextWrappingModes.Normal;
        content.sizeDelta=new Vector2(content.sizeDelta.x,Mathf.Max((h-header-5)*sy,(y+67)*sy));
        RestoreFocus(right,focus);
    }
    static string FocusedWithin(Transform root)
    {
        var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
        return selected!=null&&root!=null&&selected.transform.IsChildOf(root)?selected.name:null;
    }
    static void RestoreFocus(Transform root,string name)
    {
        if(name==null||EventSystem.current==null)return;
        var target=root.GetComponentsInChildren<Selectable>().FirstOrDefault(s=>s.name==name&&s.IsInteractable());
        if(target!=null)EventSystem.current.SetSelectedGameObject(target.gameObject);
    }
    void MoveFocus(int direction)
    {
        var current=EventSystem.current;if(current==null)return;
        var choices=(modal!=null?modal:body).GetComponentsInChildren<Selectable>().Where(s=>s.IsActive()&&s.IsInteractable()).ToArray();if(choices.Length==0)return;
        int index=Array.FindIndex(choices,s=>s.gameObject==current.currentSelectedGameObject);
        var next=choices[(index+direction+choices.Length)%choices.Length];BistroBuilderOptionsFocusOutline.KeyboardNavigation=true;current.SetSelectedGameObject(next.gameObject);
        Canvas.ForceUpdateCanvases();var scroll=next.GetComponentInParent<ScrollRect>();
        if(scroll==null||scroll.viewport==null||scroll.content==null)return;
        var corners=new Vector3[4];((RectTransform)next.transform).GetWorldCorners(corners);
        float low=float.MaxValue,high=float.MinValue;foreach(var corner in corners){float y=scroll.viewport.InverseTransformPoint(corner).y;low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
        float delta=low<scroll.viewport.rect.yMin+3?scroll.viewport.rect.yMin+3-low:high>scroll.viewport.rect.yMax-3?scroll.viewport.rect.yMax-3-high:0;
        scroll.content.anchoredPosition+=new Vector2(0,delta);
    }
    internal void MoveModalKeyboardFocus(bool reverse) => MoveFocus(reverse?-1:1);
    void Fact(RectTransform p,string label,string value,float pad,float y,float w)
    {
        Label(p,label,label,pad,y,w*.4f,30,14,GoldInk);Label(p,label+" valor",value,w*.43f,y,w*.57f-pad,30,15,Ink,TextAlignmentOptions.MidlineRight);
        Box(p,"Separador "+label,pad,y+34,w-pad*2,1,0,new Color32(190,166,127,90),new Color32(190,166,127,90));
    }
    void ShowHelp()
    {
        var d=Dialog("Actividad del restaurante",650,335);
        var text=Label(d,"Funcionamiento","Hoy, Incidencias, Oportunidades y Reservas filtran el mismo feed.\n\nLos críticos pendientes permanecen accesibles. Ocultar el panel o consultar una entrada no resuelve su causa.\n\nLas entradas agrupadas recorren sus destinos disponibles. El contexto derecho se conserva al ocultar Actividad.",25,64,600,210,20,Ink);text.textWrappingMode=TextWrappingModes.Normal;
        Button(d,"Volver a Actividad","Volver",466,281,157,34,DismissModal,ButtonStyle.Paper);
    }
    void ShowOrder(RestaurantTable t)
    {
        var o=GetOrder(t);var d=Dialog("Comanda · Mesa "+t.TableId,700,420);
        Label(d,"Identificación",o?.OrderId??"Sin comanda activa",25,61,650,36,23,Ink,bold:true);
        var content=Scroll(d,"Líneas canónicas",25,112,650,222,Mathf.Max(222,(o?.Lines.Count??0)*37));
        if(o!=null)for(int i=0;i<o.Lines.Count;i++)
        {
            var line=o.Lines[i];
            string name=dishes!=null&&dishes.TryGetDefinition(line.DishId,out var dish)&&dish!=null?dish.DisplayName:line.DishId;
            if(line.PortionCount>1)name+=$" · {line.PortionCount} raciones";
            Label(content,"Línea "+i,name+" · "+OrderState(line.State)+" · "+BistroBuilderFinanceUiFormat.Money(line.PriceCentsAtOrder),4,i*37,630,33,18,Ink);
        }
        Button(d,"Volver de comanda","Volver",515,365,158,34,DismissModal,ButtonStyle.Paper);
    }
    static string OrderState(BistroBuilderCanonicalOrderLineState state)
    {
        switch(state)
        {
            case BistroBuilderCanonicalOrderLineState.Served:case BistroBuilderCanonicalOrderLineState.Consumed:return "Servido";
            case BistroBuilderCanonicalOrderLineState.Preparing:return "En preparación";
            case BistroBuilderCanonicalOrderLineState.ReadyForPickup:return "Listo";
            case BistroBuilderCanonicalOrderLineState.AssignedForDelivery:case BistroBuilderCanonicalOrderLineState.InTransit:return "En reparto";
            case BistroBuilderCanonicalOrderLineState.Cancelled:return "Cancelado";
            case BistroBuilderCanonicalOrderLineState.Failed:return "Incidencia";
            default:return "Pendiente";
        }
    }
    void Confirm(RestaurantTable t,string kind)
    {
        if(!CanAct(t,kind))return;
        var group=t.AssignedCustomerGroup;actions.TryGetActiveWaitSnapshot(t,out var wait);actions.TryGetApologySnapshot(t,out var apology);bool used=false;
        var d=Dialog(kind=="explain"?"Explicar demora":kind=="apology"?"Disculpa":"Agilizar cuenta",650,300);
        var text=Label(d,"Revisión","Mesa "+t.TableId+"\n\nLa acción se validará con el estado actual de la mesa. Explicar o disculparse no elimina la causa de la incidencia.",25,64,600,145,21,Ink);text.textWrappingMode=TextWrappingModes.Normal;
        Button(d,"Cancelar intervención","Volver",302,239,135,35,DismissModal,ButtonStyle.Paper);
        Button(d,"Confirmar intervención","Aplicar",450,239,173,35,()=>
        {
            if(used)return;used=true;string error="El contexto de la mesa ha cambiado.";
            bool valid=t!=null&&selection.SelectedTable==t&&t.AssignedCustomerGroup==group&&CanAct(t,kind);
            if(valid&&kind=="explain")valid=actions.TryGetActiveWaitSnapshot(t,out var waitNow)&&waitNow.Phase==wait.Phase;
            if(valid&&kind=="apology")valid=actions.TryGetApologySnapshot(t,out var apologyNow)&&apologyNow.TimingPhase==apology.TimingPhase;
            bool ok=valid&&(kind=="explain"?actions.TryExplainDelay(t,out error):kind=="apology"?actions.TryApologize(t,out error):actions.TryAccelerateBill(t,out error));
            DismissModal();feedback=ok?"Intervención aplicada a la mesa "+t.TableId+".":error;feedKey=contextKey=null;
        },ButtonStyle.Gold);
    }
}
