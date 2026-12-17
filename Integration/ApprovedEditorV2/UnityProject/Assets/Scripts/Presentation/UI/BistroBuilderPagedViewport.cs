using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit pages for bounded UI lists/readers. Domain data and commands are untouched.</summary>
[DefaultExecutionOrder(25000),DisallowMultipleComponent]
public sealed class BistroBuilderPagedViewport:MonoBehaviour
{
    private sealed class Item {public RectTransform rect;public CanvasGroup group;public float top,bottom,alpha;public bool interactable,blocks;}
    private sealed class Page {public float top,bottom;public List<Item> items=new();public TMP_Text reader;public int textPage;}
    private struct Bookmark {public int signature,page;}
    private static readonly Dictionary<string,Bookmark> bookmarks=new();
    private readonly List<Item> items=new();private readonly List<Page> pages=new();
    private readonly Dictionary<int,int> textVersions=new();
    private ScrollRect scroll;private RectTransform content,originalViewport,clip,footer;private Button previous,next;private TMP_Text counter;
    private TMP_Text reader;private RectTransform readerRect;private Vector2 readerSize;private TextOverflowModes readerOverflow;private TextWrappingModes readerWrapping;
    private BistroBuilderEditorV2CatalogVirtualizedList virtualized;private int virtualRevision=-1;
    private Vector2 basePosition,lastSize;private bool dirty=true,building;private int page,signature;private string key;
    public int PageCount=>pages.Count;public int CurrentPage=>page;public bool HasPages=>pages.Count>1;
    public bool UsesExternalNavigation{get;private set;}
    public void UseExternalNavigation(bool value){if(UsesExternalNavigation==value)return;UsesExternalNavigation=value;dirty=true;}
    public static BistroBuilderPagedViewport Install(ScrollRect value)
    {
        if(value==null||value.content==null||value.viewport==null||value.horizontal&&!value.vertical||value.GetComponentInParent<TMP_Dropdown>()!=null||value.GetComponentInParent<TMP_InputField>()!=null)return null;
        if(value.GetComponent<BistroBuilderGalleryVivaScrollChrome>()!=null ||
           value.GetComponent<BistroBuilderManagementDropdown.PopupLayout>()!=null)return null;
        var pager=value.TryGetComponent<BistroBuilderPagedViewport>(out var existing) ? existing : value.gameObject.AddComponent<BistroBuilderPagedViewport>();
        if(value.GetComponent<BistroBuilderCustomScrollLayout>()==null)value.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        var legacy=value.GetComponent<BistroBuilderUiScrollRegion>();if(legacy!=null)legacy.enabled=false;
        value.StopMovement();value.enabled=false;
        if(value.verticalScrollbar!=null)value.verticalScrollbar.gameObject.SetActive(false);
        if(value.horizontalScrollbar!=null)value.horizontalScrollbar.gameObject.SetActive(false);
        return pager;
    }
    private void Awake(){scroll=GetComponent<ScrollRect>();if(scroll==null)return;content=scroll.content;originalViewport=scroll.viewport;if(content!=null)basePosition=content.anchoredPosition;key=Path(transform);}
    private void OnEnable(){dirty=true;TMPro_EventManager.TEXT_CHANGED_EVENT.Add(TextChanged);}
    private void OnDisable(){TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(TextChanged);}
    private void TextChanged(UnityEngine.Object value)
    {if(bindFeed!=null||building||content==null||!(value is TMP_Text t)||!t.transform.IsChildOf(content))return;int id=t.GetInstanceID(),hash=t.text.GetHashCode();if(!textVersions.TryGetValue(id,out int previous)||previous!=hash){textVersions[id]=hash;dirty=true;}}
    private static string Path(Transform value){var names=new List<string>();for(var t=value;t!=null;t=t.parent)names.Add(t.name);names.Reverse();return string.Join("/",names);}
    private void LateUpdate()
    {
        if(scroll==null||content==null||originalViewport==null)return;
        if(scroll.verticalScrollbar!=null)scroll.verticalScrollbar.gameObject.SetActive(false);
        if(scroll.horizontalScrollbar!=null)scroll.horizontalScrollbar.gameObject.SetActive(false);
        scroll.StopMovement();scroll.enabled=false;
        var size=originalViewport.rect.size;if((size-lastSize).sqrMagnitude>.1f){lastSize=size;dirty=true;}
        if(virtualized!=null&&virtualRevision!=virtualized.ResultsRevision)dirty=true;
        if(dirty&&size.y>20&&size.x>30)Rebuild();
        if(pages.Count>0)content.anchoredPosition=basePosition+Vector2.up*pages[page].top;
    }
    private void RestoreItems()
    {
        foreach(var i in items)if(i.group!=null){i.group.alpha=i.alpha;i.group.interactable=i.interactable;i.group.blocksRaycasts=i.blocks;}
        if(reader!=null){reader.rectTransform.sizeDelta=readerSize;reader.overflowMode=readerOverflow;reader.textWrappingMode=readerWrapping;reader.pageToDisplay=1;reader=null;}
        items.Clear();pages.Clear();
    }
    private void Collect(RectTransform rect,float height,int depth=0)
    {
        if(rect==null||!rect.gameObject.activeSelf||depth>8)return;
        bool interactive=rect.GetComponent<Selectable>()!=null;
        if(rect.rect.height>height+1&&!interactive&&rect.GetComponent<TMP_Text>()==null&&rect.childCount>0)
        {for(int n=0;n<rect.childCount;n++)Collect(rect.GetChild(n) as RectTransform,height,depth+1);return;}
        var text=rect.GetComponent<TMP_Text>();var graphic=rect.GetComponent<Graphic>();
        if(!interactive&&text==null&&(graphic==null||graphic.color.a<.01f)&&rect.childCount==0)return;
        // Structural paper/backgrounds are decoration, not page-sized content.
        if(!interactive&&text==null&&rect.childCount==0&&rect.rect.height>height&&rect.rect.width>=content.rect.width*.9f)return;
        var corners=new Vector3[4];rect.GetWorldCorners(corners);float top=float.PositiveInfinity,bottom=float.NegativeInfinity;
        foreach(var point in corners){float y=content.rect.yMax-content.InverseTransformPoint(point).y;top=Mathf.Min(top,y);bottom=Mathf.Max(bottom,y);}
        var group=rect.TryGetComponent<CanvasGroup>(out var existing) ? existing : rect.gameObject.AddComponent<CanvasGroup>();
        items.Add(new Item{rect=rect,group=group,top=top,bottom=bottom,alpha=group.alpha,interactable=group.interactable,blocks=group.blocksRaycasts});
    }
    public void RefreshPages(){dirty=true;}
    // A fixed-height feed owns only a single page of pooled views. Page
    // controls and clipping remain the same as for other HUD lists.
    private Action<int, int> bindFeed;
    private int feedCount, feedCapacity;
    private float feedStride;

    public void SetFeed(int count, float stride, Action<int, int> bind)
    {
        if (bindFeed == null || feedCount != count || feedStride != stride) dirty = true;
        feedCount = count;
        feedStride = stride;
        bindFeed = bind;
        if (!dirty) bindFeed(page * feedCapacity, feedCapacity);
    }

    private void Rebuild()
    {
        building=true;dirty=false;RestoreItems();content.anchoredPosition=basePosition;
        float pixels=PixelScale(),bar=32*UiScale()/pixels,full=originalViewport.rect.height;
        if (bindFeed != null)
        {
            bool multiple = feedCount * feedStride > full + .5f;
            float inset = multiple ? bar + 4 / pixels : 0f;
            if (multiple && (footer == null || !Mathf.Approximately(footer.sizeDelta.y, bar))) EnsureControls(bar);
            if (footer != null) footer.gameObject.SetActive(multiple);
            if (clip != null) clip.offsetMin = new Vector2(0, inset);
            feedCapacity = Mathf.Max(1, Mathf.FloorToInt((full - inset + .5f) / feedStride));
            int total = Mathf.Max(1, (feedCount + feedCapacity - 1) / feedCapacity);
            for (int i = 0; i < total; ++i) pages.Add(new Page());
            page = Mathf.Clamp(page, 0, total - 1);
            Apply();
            building = false;
            return;
        }
        if(virtualized==null)virtualized=FindObjectsByType<BistroBuilderEditorV2CatalogVirtualizedList>(FindObjectsSortMode.None).FirstOrDefault(v=>v.OwnsScroll(scroll));
        if(virtualized!=null)
        {
            // Page the canonical result set, never just its recycled pool.
            EnsureControls(bar);clip.offsetMin=UsesExternalNavigation?Vector2.zero:new Vector2(0,bar+4/pixels);
            virtualized.ConfigureReadablePages(Mathf.Max(1,Mathf.FloorToInt((clip.rect.height+virtualized.ReadableRowStride-virtualized.ReadableRowHeight)/virtualized.ReadableRowStride)));
            virtualRevision=virtualized.ResultsRevision;int total=virtualized.ReadablePageCount;
            for(int n=0;n<total;n++)pages.Add(new Page{top=0,bottom=clip.rect.height});
            signature=virtualRevision;if(bookmarks.TryGetValue(key,out var v)&&v.signature==signature)page=Mathf.Clamp(v.page,0,total-1);else page=0;
            footer.gameObject.SetActive(total>1&&!UsesExternalNavigation);if(total==1)clip.offsetMin=Vector2.zero;
            Apply();building=false;return;
        }
        float originalHeight=content.rect.height;
        for(int n=0;n<content.childCount;n++)Collect(content.GetChild(n) as RectTransform,full);
        float bottom=items.Count==0?originalHeight:Mathf.Max(originalHeight,items.Max(i=>i.bottom));
        if(bottom<=full+1)
        {
            if(footer!=null)footer.gameObject.SetActive(false);if(clip!=null)clip.offsetMin=Vector2.zero;
            pages.Add(new Page{top=0,bottom=full,items=items.ToList()});page=0;Apply();building=false;return;
        }
        EnsureControls(bar);footer.gameObject.SetActive(true);clip.offsetMin=new Vector2(0,bar+4/pixels);float height=clip.rect.height;
        // A long legal/help paragraph is a real TMP reader, not clipped scroll slices.
        var texts=items.Where(i=>i.rect.GetComponent<TMP_Text>()!=null).ToList();
        if(items.Count==1&&texts.Count==1)
        {
            var item=items[0];reader=item.rect.GetComponent<TMP_Text>();readerRect=item.rect;readerSize=readerRect.sizeDelta;readerOverflow=reader.overflowMode;readerWrapping=reader.textWrappingMode;
            readerRect.sizeDelta=new Vector2(readerSize.x,height);reader.textWrappingMode=TextWrappingModes.Normal;reader.overflowMode=TextOverflowModes.Page;reader.ForceMeshUpdate();
            int count=Mathf.Max(1,reader.textInfo.pageCount);
            for(int n=0;n<count;n++)pages.Add(new Page{top=item.top,bottom=item.top+height,items=new(){item},reader=reader,textPage=n+1});
        }
        else
        {
            var ordered=items.OrderBy(i=>i.top).ThenBy(i=>i.bottom).ToList();var bands=new List<Page>();
            foreach(var item in ordered)
            {
                var band=bands.LastOrDefault();
                if(band==null||item.top>=band.bottom-.5f){band=new Page{top=item.top,bottom=item.bottom};bands.Add(band);}
                band.items.Add(item);band.bottom=Mathf.Max(band.bottom,item.bottom);
            }
            Page current=null;
            foreach(var band in bands)
            {
                if(band.bottom-band.top>height+1)
                {
                    current=null;float step=Mathf.Max(30,height*.8f);int count=Mathf.Max(1,Mathf.CeilToInt((band.bottom-band.top-height)/step)+1);
                    for(int n=0;n<count;n++){float start=Mathf.Min(band.top+n*step,band.bottom-height);pages.Add(new Page{top=start,bottom=start+height,items=band.items.ToList()});}
                }
                else
                {
                    if(current==null||band.bottom-current.top>height+1){current=new Page{top=band.top,bottom=band.bottom};pages.Add(current);}
                    current.items.AddRange(band.items);current.bottom=band.bottom;
                }
            }
        }
        if(pages.Count==0)pages.Add(new Page{top=0,bottom=height,items=items.ToList()});
        unchecked{signature=17;foreach(var i in items){signature=signature*31+i.rect.name.GetHashCode();var t=i.rect.GetComponent<TMP_Text>();if(t!=null)signature=signature*31+t.text.GetHashCode();}}
        if(bookmarks.TryGetValue(key,out var saved)&&saved.signature==signature)page=Mathf.Clamp(saved.page,0,pages.Count-1);else page=0;
        Apply();building=false;
    }
    private void EnsureControls(float height)
    {
        if(clip==null)
        {
            clip=new GameObject("Página visible",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();clip.SetParent(originalViewport,false);clip.anchorMin=Vector2.zero;clip.anchorMax=Vector2.one;clip.offsetMin=clip.offsetMax=Vector2.zero;
            // Preserve the owner's viewport reference: responsive legacy views
            // resize that rectangle. Our nested mask owns only page clipping.
            content.SetParent(clip,false);content.anchoredPosition=basePosition;
            footer=new GameObject("Navegación por páginas",typeof(RectTransform)).GetComponent<RectTransform>();footer.SetParent(originalViewport,false);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=Vector2.zero;
            var surface=footer.gameObject.AddComponent<BistroBuilderPersonalSurface>();surface.SetColors(new Color32(248,239,224,255),new Color32(239,225,203,255),5,new Color32(192,163,120,255),1);surface.raycastTarget=true;
            previous=MakeButton("Página anterior", "‹",()=>GoToPage(page-1));next=MakeButton("Página siguiente","›",()=>GoToPage(page+1));
            counter=new GameObject("Página y total",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();counter.transform.SetParent(footer,false);counter.font=PageFont();counter.alignment=TextAlignmentOptions.Center;counter.color=new Color32(70,52,33,255);counter.raycastTarget=false;counter.richText=false;
        }
        footer.sizeDelta=new Vector2(0,height);
        Place(previous.transform as RectTransform,0,.04f,.16f,.96f);Place(next.transform as RectTransform,.84f,.04f,1,.96f);Place(counter.rectTransform,.17f,0,.83f,1);
        counter.fontSize=14*UiScale()/PixelScale();
        foreach(var t in footer.GetComponentsInChildren<TMP_Text>())if(t!=counter)t.fontSize=24*UiScale()/PixelScale();
    }
    private Button MakeButton(string name,string title,UnityEngine.Events.UnityAction action)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(footer,false);
        var surface=rect.gameObject.AddComponent<BistroBuilderPersonalSurface>();surface.SetColors(new Color32(255,233,185,255),new Color32(229,178,96,255),5,new Color32(192,163,120,255),1);surface.raycastTarget=true;
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=surface;button.onClick.AddListener(action);button.transition=Selectable.Transition.ColorTint;
        var label=new GameObject("Texto",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();label.transform.SetParent(rect,false);Place(label.rectTransform,0,0,1,1);label.font=PageFont();label.text=title;label.color=new Color32(40,34,28,255);label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;return button;
    }
    private TMP_FontAsset PageFont()=>content.GetComponentsInChildren<TMP_Text>(true).Select(t=>t.font).FirstOrDefault(f=>f!=null&&f.name.IndexOf("Roboto",StringComparison.OrdinalIgnoreCase)>=0)??BistroBuilderTypography.Body;
    private static void Place(RectTransform r,float left,float bottom,float right,float top){r.anchorMin=new(left,bottom);r.anchorMax=new(right,top);r.offsetMin=r.offsetMax=Vector2.zero;}
    private float PixelScale(){var c=GetComponentInParent<Canvas>();var camera=c!=null&&c.rootCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?c.rootCanvas.worldCamera:null;var t=(RectTransform)transform;return Mathf.Max(.01f,Vector2.Distance(RectTransformUtility.WorldToScreenPoint(camera,t.TransformPoint(Vector3.zero)),RectTransformUtility.WorldToScreenPoint(camera,t.TransformPoint(Vector3.up))));}
    private static float UiScale()=>Mathf.Clamp(Mathf.Min(Screen.width/1280f,Screen.height/720f),.8f,3);
    public void GoToPage(int value){if(dirty)Rebuild();page=Mathf.Clamp(value,0,Mathf.Max(0,pages.Count-1));Apply();}
    private void Apply()
    {
        if(pages.Count==0)return;var visible=pages[page];
        foreach(var i in items)if(i.group!=null){bool show=visible.items.Contains(i);i.group.alpha=show?i.alpha:0;i.group.interactable=show&&i.interactable;i.group.blocksRaycasts=show&&i.blocks;}
        if(visible.reader!=null)visible.reader.pageToDisplay=visible.textPage;
        if(virtualized!=null)virtualized.ShowReadablePage(page);
        bindFeed?.Invoke(page * feedCapacity, feedCapacity);
        content.anchoredPosition=basePosition+Vector2.up*visible.top;
        if(previous!=null){previous.interactable=page>0;next.interactable=page+1<pages.Count;counter.text="Página "+(page+1)+" de "+pages.Count;}
        if(bookmarks.Count>256)bookmarks.Clear();bookmarks[key]=new Bookmark{signature=signature,page=page};
    }
    public static bool Reveal(Transform target)
    {
        foreach(var pager in target.GetComponentsInParent<BistroBuilderPagedViewport>(true))
        {
            if(pager.dirty)pager.Rebuild();int found=pager.pages.FindIndex(p=>p.items.Any(i=>target==i.rect||target.IsChildOf(i.rect)));
            if(found>=0)pager.GoToPage(found);
        }
        return true;
    }
}
