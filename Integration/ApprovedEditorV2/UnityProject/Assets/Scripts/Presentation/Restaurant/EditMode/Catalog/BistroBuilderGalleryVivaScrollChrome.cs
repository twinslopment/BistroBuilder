using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gallery-owned brass scrollbar; the existing ScrollRect owns navigation.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(31050)]
public sealed class BistroBuilderGalleryVivaScrollChrome : MonoBehaviour
{
    private static Sprite trackSprite, handleSprite;
    private RectTransform root, handle, track;
    private ScrollRect scroll;
    private Scrollbar bar;
    private BistroBuilderEditorV2CatalogVirtualizedList list;
    private BistroBuilderCatalogScrollGraphic rule, topFade, bottomFade;
    private TMP_Text counter;
    private bool editorial, overflow;
    private Vector2Int lastRange;
    private int lastTotal = -1;

    private void BuildEditorial()
    {
        editorial = true;
        var hit = track.GetComponent<Image>();
        hit.sprite = null;
        hit.type = Image.Type.Simple;
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;
        rule = CreateMark(track, "BrassRail", BistroBuilderCatalogScrollGraphic.Kind.Rail);
        rule.transform.SetAsFirstSibling();
        topFade = CreateMark(root, "CatalogFadeTop", BistroBuilderCatalogScrollGraphic.Kind.Top);
        bottomFade = CreateMark(root, "CatalogFadeBottom", BistroBuilderCatalogScrollGraphic.Kind.Bottom);
        counter = BistroBuilderEditorEditorialArt.Text(root, "CatalogVisibleRange", "", 0, 0, 0, 13, 11);
        counter.font = BistroBuilderEditorEditorialArt.Strong;
        counter.alignment = TextAlignmentOptions.MidlineRight;
        counter.textWrappingMode = TextWrappingModes.NoWrap;
        counter.color = new Color32(100, 72, 43, 255);
        var area = (RectTransform)handle.parent;
        area.offsetMin = new Vector2(6, 3);
        area.offsetMax = new Vector2(-6, -3);
        bar.navigation = new Navigation { mode = Navigation.Mode.Explicit };
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scroll.scrollSensitivity = 44;
    }

    private static BistroBuilderCatalogScrollGraphic CreateMark(Transform parent, string name,
        BistroBuilderCatalogScrollGraphic.Kind kind)
    {
        var rect = BistroBuilderGalleryViva.Node(name, parent, 0, 0, 0, 0);
        var mark = rect.gameObject.AddComponent<BistroBuilderCatalogScrollGraphic>();
        mark.Mark = kind;
        mark.raycastTarget = false;
        return mark;
    }

    public void LayoutEditorial(BistroBuilderEditorV2CatalogVirtualizedList virtualized, float height)
    {
        list = virtualized;
        if (!editorial) BuildEditorial();
        bool needsRail = list != null && list.RequiredContentHeight > height + .5f;
        float width = needsRail ? 299 : 313;
        var viewport = scroll.viewport;
        bool resized = !Mathf.Approximately(viewport.rect.width, width) ||
            !Mathf.Approximately(viewport.rect.height, height);
        if (resized)
        {
            BistroBuilderGalleryViva.Place(viewport, 0, 0, width, height);
            list?.InvalidateGeometry();
        }
        BistroBuilderGalleryViva.Place(track, width + 1, 0, 22, height);
        BistroBuilderGalleryViva.Place(rule.rectTransform, 0, 8, 22, Mathf.Max(0, height - 16));
        const int fadeHeight = 12;
        BistroBuilderGalleryViva.Place(topFade.rectTransform, 0, 0, width, fadeHeight);
        BistroBuilderGalleryViva.Place(bottomFade.rectTransform, 0, height - fadeHeight, width, fadeHeight);
        BistroBuilderGalleryViva.Place(counter.rectTransform, 137, -14, 176, 12);
        overflow = needsRail;
    }

    private void LateUpdate()
    {
        if (!editorial || list == null || !list.IsReady) return;
        bool show = overflow && list.FilteredCount > 0;
        track.gameObject.SetActive(show);
        counter.gameObject.SetActive(show);
        float travel = Mathf.Max(0, list.RequiredContentHeight - scroll.viewport.rect.height);
        float offset = Mathf.Clamp(scroll.content.anchoredPosition.y, 0, travel);
        topFade.gameObject.SetActive(show && offset > .5f);
        bottomFade.gameObject.SetActive(show && travel - offset > .5f);
        if (!show) return;

        float handleArea = ((RectTransform)handle.parent).rect.height;
        bar.size = Mathf.Clamp(Mathf.Max(scroll.viewport.rect.height / list.ContentHeight,
            32 / Mathf.Max(32, handleArea)), 0, 1);
        rule.SetProgress(travel > 0 ? offset / travel : 0);
        var range = list.VisibleItemRange;
        int total = list.FilteredCount;
        if (range == lastRange && total == lastTotal) return;
        lastRange = range;
        lastTotal = total;
        counter.text = $"{range.x}–{range.y} de {total}";
    }
    public static void Install(ScrollRect scroll)
    {
        var chrome = scroll.gameObject.AddComponent<BistroBuilderGalleryVivaScrollChrome>();
        scroll.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        chrome.scroll = scroll;
        chrome.root = (RectTransform)scroll.transform;
        var rect = BistroBuilderGalleryViva.Node("BrassScrollbar", scroll.transform, 354, 4, 12, 199);
        var track = rect.gameObject.AddComponent<Image>();
        track.sprite = SpriteFor(false); track.type = Image.Type.Sliced;
        var area = BistroBuilderGalleryViva.Node("Sliding Area", rect, 2, 3, 8, 193);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(2,3); area.offsetMax = new Vector2(-2,-3);
        var handle = BistroBuilderGalleryViva.Node("Handle", area, 0, 0, 8, 50);
        handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one;
        handle.pivot = new Vector2(.5f,.5f); handle.offsetMin = handle.offsetMax = Vector2.zero;
        var image = handle.gameObject.AddComponent<Image>();
        image.sprite = SpriteFor(true); image.type = Image.Type.Sliced;
        var bar = rect.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle; bar.targetGraphic = image;
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = bar.colors;
        colors.normalColor = Color.white; colors.highlightedColor = new Color32(255,238,187,255);
        colors.pressedColor = new Color32(207,164,92,255); colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = .1f; bar.colors = colors;
        for (int i=0; i<3; i++)
        {
            var grip = BistroBuilderGalleryViva.Node("Grip"+i, handle, 0, 0, 4, 1);
            grip.anchorMin = grip.anchorMax = grip.pivot = new Vector2(.5f,.5f);
            grip.anchoredPosition = new Vector2(0, (i-1)*3);
            var line = grip.gameObject.AddComponent<Image>();
            line.color = new Color32(118,74,33,170); line.raycastTarget = false;
        }
        chrome.track = rect;
        chrome.handle = handle;
        chrome.bar = bar;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 0;
    }
    public static void Layout(ScrollRect scroll)
    {
        if (scroll.TryGetComponent<BistroBuilderGalleryVivaScrollChrome>(out var chrome) && chrome.editorial) return;
        float height = ((RectTransform)scroll.transform).rect.height;
        BistroBuilderGalleryViva.Place(scroll.viewport, 0, 0, 352, height);
        if (scroll.verticalScrollbar != null)
            BistroBuilderGalleryViva.Place((RectTransform)scroll.verticalScrollbar.transform, 354, 4, 12, height-8);
    }
    private static Sprite SpriteFor(bool thumb)
    {
        if (thumb && handleSprite != null) return handleSprite;
        if (!thumb && trackSprite != null) return trackSprite;
        const int w=48,h=96;
        var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) { name = thumb ? "Gallery_Brass_Thumb" : "Gallery_Recessed_Track", filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp };
        var pixels = new Color[w*h];
        for(int y=0; y<h; y++) for(int x=0; x<w; x++)
        {
            // Rounded ends, an inset channel and a horizontal metal bevel.
            float dx=Mathf.Abs(x+.5f-w*.5f)-(w*.5f-10);
            float dy=Mathf.Abs(y+.5f-h*.5f)-(h*.5f-10);
            float distance=new Vector2(Mathf.Max(dx,0),Mathf.Max(dy,0)).magnitude+Mathf.Min(Mathf.Max(dx,dy),0)-10;
            float alpha=Mathf.Clamp01(.5f-distance);
            float edge=Mathf.Clamp01((-distance-1)/3);
            Color metal;
            if(thumb)
            {
                float t=x/(float)(w-1);
                metal=Color.Lerp(new Color32(255,224,146,255),new Color32(167,111,49,255),t);
                if(t<.22f) metal=Color.Lerp(new Color32(145,89,35,255),new Color32(255,242,186,255),t/.22f);
            }
            else metal=new Color32(218,198,166,255);
            metal=Color.Lerp(new Color32(156,113,65,255),metal,edge);
            metal.a=alpha; pixels[y*w+x]=metal;
        }
        texture.SetPixels(pixels); texture.Apply(false,true);
        var sprite=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
        sprite.name = texture.name;
        if(thumb)handleSprite=sprite;else trackSprite=sprite;
        return sprite;
    }
}

public sealed class BistroBuilderCatalogScrollGraphic : MaskableGraphic
{
    public enum Kind { Rail, Top, Bottom }
    public Kind Mark { get; set; }
    private float progress;

    public void SetProgress(float value)
    {
        if (Mathf.Approximately(progress, value)) return;
        progress = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        if (rect.height <= 0 || rect.width <= 0) return;
        if (Mark == Kind.Rail)
        {
            float center = rect.center.x;
            float fill = Mathf.Lerp(rect.yMax, rect.yMin, progress);
            var brass = new Color32(164, 119, 68, 238);
            var muted = new Color32(188, 152, 103, 158);
            Quad(mesh, center - 1, center + 1, fill, rect.yMax, brass, brass);
            Quad(mesh, center - 1, center + 1, rect.yMin, fill, muted, muted);
            for (float y = rect.yMin + 8; y < rect.yMax - 3; y += 22)
                Quad(mesh, center - 4, center + 4, y, y + .65f,
                    new Color32(146, 104, 61, 58), new Color32(146, 104, 61, 58));
            return;
        }

        var clear = new Color32(241, 231, 215, 0);
        var paper = new Color32(241, 231, 215, 110);
        var middle = new Color32(241, 231, 215, 38);
        if (Mark == Kind.Top)
        {
            Quad(mesh, rect.xMin, rect.xMax, rect.yMin, rect.center.y, clear, middle);
            Quad(mesh, rect.xMin, rect.xMax, rect.center.y, rect.yMax, middle, paper);
        }
        else
        {
            Quad(mesh, rect.xMin, rect.xMax, rect.yMin, rect.center.y, paper, middle);
            Quad(mesh, rect.xMin, rect.xMax, rect.center.y, rect.yMax, middle, clear);
        }
    }

    private static void Quad(VertexHelper mesh, float xMin, float xMax, float yMin, float yMax,
        Color32 bottom, Color32 top)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(new Vector3(xMin, yMin), bottom, Vector2.zero);
        mesh.AddVert(new Vector3(xMin, yMax), top, Vector2.zero);
        mesh.AddVert(new Vector3(xMax, yMax), top, Vector2.zero);
        mesh.AddVert(new Vector3(xMax, yMin), bottom, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
