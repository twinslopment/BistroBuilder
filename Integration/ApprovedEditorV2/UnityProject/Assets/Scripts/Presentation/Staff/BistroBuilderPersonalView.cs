using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Meal = BistroBuilderMealServiceAvailability;

[DisallowMultipleComponent]
public sealed partial class BistroBuilderPersonalView : MonoBehaviour
{
    public enum Tab { Staff, Candidates, Schedule }

    private const string ArtPath = "BistroBuilder/UI/Personal/";
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private static readonly Color Cream = new Color32(248, 239, 224, 255);
    private static readonly Color Paper = new Color32(239, 225, 203, 255);
    private static readonly Color Ink = new Color32(40, 34, 28, 255);
    private static readonly Color Ivory = new Color32(250, 239, 216, 255);
    private static readonly Color Brass = new Color32(222, 183, 117, 255);
    private static readonly Color Edge = new Color32(125, 108, 83, 255);
    private static readonly Color Stone = new Color32(99, 93, 85, 255);
    private static readonly Color Coal = new Color32(54, 49, 42, 255);
    private static readonly Color GoldTop = new Color32(255, 233, 185, 255);
    private static readonly Color GoldBottom = new Color32(229, 178, 96, 255);
    private static readonly Color Green = new Color32(85, 119, 41, 255);
    private static readonly Color GoldInk = new Color32(139, 87, 37, 255);

    private BistroBuilderStaffPlayerFacade staff;
    private BistroBuilderStaffSchedulePlayerFacade schedule;
    private BistroBuilderStaffDevelopmentService development;
    private BistroBuilderStaffPlayerUiSnapshot snapshot;
    private RectTransform surface, body, modal, rows;
    private Canvas canvas;
    private CanvasGroup bodyGroup;
    private TMP_FontAsset font;
    private Texture2D decoration, portraits, extraPortraits;
    private ScrollRect rosterScroll;
    private float sx, sy, unit;
    private Vector2 size;
    private Tab tab;
    private readonly string[] filters = { "", "" };
    private readonly string[] queries = { "", "" };
    private int candidateSort, day, observedDay;
    private Meal meal = Meal.Lunch;
    private bool observedEditable, dirty;
    private string feedback = "";
    private Action restoreFocus;

    public void Configure(BistroBuilderStaffPlayerFacade facade)
    {
        staff = facade;
        canvas = GetComponentInParent<Canvas>(true)?.rootCanvas;
        schedule = FindFirstObjectByType<BistroBuilderStaffSchedulePlayerFacade>(FindObjectsInactive.Include);
        development = FindFirstObjectByType<BistroBuilderStaffDevelopmentService>();
        if (schedule != null) schedule.ViewInvalidated += Invalidate;
        var source = Resources.Load<Font>(ArtPath + "RobotoCondensed-Variable");
        if (source != null) font = TMP_FontAsset.CreateFontAsset(source);
        if (font != null)
        {
            font.name = "Personal Roboto Condensed";
            font.boldSpacing = 0;
            font.boldStyle = .4f;
            if (BistroBuilderTypography.Body != null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { BistroBuilderTypography.Body };
        }
        decoration = Resources.Load<Texture2D>(ArtPath + "decoracion-referencia-hd");
        portraits = Resources.Load<Texture2D>(ArtPath + "retratos-personal-ilustrados");
        extraPortraits = Resources.Load<Texture2D>(ArtPath + "retratos-personal-ampliacion");
        var portraitNames = Resources.Load<TextAsset>(ArtPath + "retratos-personal-nombres-femeninos");
        if (portraitNames != null)
            foreach (var line in portraitNames.text.Split('\n'))
                femininePortraitNames.Add(line.Trim());
        var recruitment = FindFirstObjectByType<BistroBuilderStaffRecruitmentService>();
        if (recruitment?.RecruitmentProfile != null)
            authoredGivenNames.UnionWith(recruitment.RecruitmentProfile.FirstNames);
        surface = new GameObject("Personal V1", typeof(RectTransform), typeof(BistroBuilderUiThemeScope))
            .GetComponent<RectTransform>();
        surface.SetParent(transform, false);
        Stretch(surface);
    }

    private void OnDestroy()
    {
        if (schedule != null) schedule.ViewInvalidated -= Invalidate;
        if (font != null) Destroy(font);
    }

    public void Open(Tab target)
    {
        tab = target;
        feedback = "";
        if (target == Tab.Schedule)
        {
            day = schedule != null ? schedule.CurrentDayIndex : 1;
            meal = Meal.Lunch;
        }
        Invalidate();
    }

    public void Invalidate() => dirty = true;

    private void LateUpdate()
    {
        if (surface == null || canvas == null) return;
        var root = (RectTransform)transform;
        float scale = Mathf.Max(.01f, canvas.scaleFactor);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = new Vector2(0, BistroBuilderHudAppearance.FooterHeight / scale);
        root.offsetMax = new Vector2(0, -BistroBuilderHudAppearance.HeaderHeight / scale);
        var newSize = root.rect.size;
        int today = schedule != null ? schedule.CurrentDayIndex : 1;
        bool editable = schedule != null && schedule.IsEditable;
        if (!dirty && (newSize - size).sqrMagnitude < .25f && today == observedDay && editable == observedEditable)
            return;
        if (newSize.x < 1 || newSize.y < 1) return;
        size = newSize;
        observedDay = today;
        observedEditable = editable;
        sx = size.x / 1280;
        sy = size.y / 564;
        unit = Mathf.Min(sx, sy);
        dirty = false;
        Draw();
    }

    private void Draw()
    {
        Clear(surface);
        modal = null;
        restoreFocus = null;
        body = Box(surface, "Contenido Personal", 0, 0, 1280, 564, 0,
            new Color32(49, 44, 37, 255), new Color32(39, 37, 33, 255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget = true;
        bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
        DrawSidebar();

        if (staff == null)
        {
            Label(body, "Error", "Personal no está disponible.", 270, 16, 960, 45, 24, Ivory);
            return;
        }
        if (!staff.TryBuildSnapshot(out snapshot, out var error))
        {
            Label(body, "Error", error, 270, 16, 960, 64, 20, Ivory);
            return;
        }
        ReconcileCandidatePortraits();
        if (tab == Tab.Schedule) DrawSchedule();
        else DrawRoster();
        if (!string.IsNullOrEmpty(feedback))
        {
            var notice = Box(body, "Feedback", 260, 534, 1000, 24, 5, Coal, Coal, Edge);
            Label(notice, "Mensaje", feedback, 9, 0, 981, 24, 15, Ivory);
        }
    }

    private void DrawSidebar()
    {
        Color railTop = new Color32(48, 43, 35, 255);
        Color railBottom = new Color32(57, 48, 36, 255);
        var rail = Box(body, "Lateral", 0, 0, 240, 564, 0,
            railTop, railBottom);
        Box(rail, "Separador", 239, 0, 1, 564, 0, Edge, new Color(Edge.r, Edge.g, Edge.b, .35f));
        if (decoration != null)
        {
            if (BistroBuilderInterfaceLanguage.Selected == 0)
                Art(rail, "Rótulo Personal", decoration, new Rect(0, 1 - 36f / 241, 92f / 489, 36f / 241),
                    0, 0, 239, 84);
            Art(rail, "Planta y luz", decoration, new Rect(0, 0, 92f / 489, 101f / 241),
                0, 327, 239, 237).color = new Color(.94f, .93f, .92f, 1);
            Color blend = Color.Lerp(railTop, railBottom, 327f / 564);
            Box(rail, "Degradado de la decoración", 0, 327, 239, 57, 0, blend,
                new Color(blend.r, blend.g, blend.b, 0));
        }
        if (decoration == null || BistroBuilderInterfaceLanguage.Selected != 0)
            Label(rail, "Rótulo Personal", "Personal", 22, 13, 210, 54, 34, Ivory,
                overrideFont: BistroBuilderTypography.Title);
        SidebarButton(rail, "Plantilla", "people", Tab.Staff, 108);
        SidebarButton(rail, "Candidatos", "candidate", Tab.Candidates, 175);
        SidebarButton(rail, "Horarios", "calendar", Tab.Schedule, 242);
    }

    private void SidebarButton(RectTransform rail, string name, string glyph, Tab destination, float y)
    {
        var button = Button(rail, name, "", 12, y, 216, 56, () => Open(destination),
            tab == destination ? ButtonStyle.Selected : ButtonStyle.Rail);
        Icon(button, glyph, 23, 14, 28, Ivory);
        Label(button, "Texto", name, 70, 0, 137, 56, 23, Ivory);
    }

    private enum ButtonStyle { Dark, Gold, Selected, Rail, Paper, Danger }

    private RectTransform Button(RectTransform parent, string name, string text, float x, float y,
        float w, float h, Action click, ButtonStyle style = ButtonStyle.Dark, bool enabled = true, float textSize = 18)
    {
        Color top = Stone, bottom = Coal, rim = Edge, ink = Ivory;
        float radius = 9;
        switch (style)
        {
            case ButtonStyle.Gold: top = GoldTop; bottom = GoldBottom; rim = GoldTop; ink = Ink; break;
            case ButtonStyle.Selected: top = new Color32(124, 92, 48, 255); bottom = new Color32(88, 62, 32, 255); rim = Brass; break;
            case ButtonStyle.Rail: top = new Color32(62, 54, 43, 255); bottom = new Color32(49, 43, 35, 255); rim = new Color32(74, 62, 46, 255); break;
            case ButtonStyle.Paper: top = Cream; bottom = Paper; ink = Ink; rim = new Color32(192, 163, 120, 255); radius = 6; break;
            case ButtonStyle.Danger: top = new Color32(251, 228, 216, 255); bottom = new Color32(231, 199, 181, 255); ink = new Color32(110, 49, 34, 255); radius = 6; break;
        }
        var rect = Box(parent, name, x, y, w, h, radius, top, bottom, rim);
        var graphic = rect.GetComponent<BistroBuilderPersonalSurface>();
        graphic.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        button.interactable = enabled;
        var colors = button.colors;
        colors.highlightedColor = new Color(1, .95f, .83f);
        colors.selectedColor = new Color(1, .93f, .77f);
        colors.pressedColor = new Color(.83f, .75f, .63f);
        colors.disabledColor = new Color(.65f, .64f, .60f, .65f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        button.onClick.AddListener(() => click());
        if (text.Length != 0) Label(rect, "Texto", text, 5, 0, w - 10, h, textSize, ink,
            TextAlignmentOptions.Center, style == ButtonStyle.Gold);
        return rect;
    }

    private RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h,
        float radius, Color top, Color bottom, Color? border = null)
    {
        var rect = Place(parent, name, x, y, w, h);
        var graphic = rect.gameObject.AddComponent<BistroBuilderPersonalSurface>();
        graphic.raycastTarget = false;
        graphic.SetColors(top, bottom, radius * unit, border, Mathf.Max(.8f, unit));
        return rect;
    }

    private TMP_Text Label(RectTransform parent, string name, string text, float x, float y,
        float w, float h, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
        bool bold = false, TMP_FontAsset overrideFont = null)
    {
        var label = Place(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = overrideFont != null ? overrideFont : font != null ? font : BistroBuilderTypography.Body;
        label.fontSize = fontSize * unit;
        label.color = color;
        label.alignment = alignment;
        label.richText = false;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.text = text;
        return label;
    }

    private RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x * sx, -y * sy);
        rect.sizeDelta = new Vector2(w * sx, h * sy);
        return rect;
    }

    private RawImage Art(RectTransform parent, string name, Texture texture, Rect uv, float x, float y, float w, float h)
    {
        var art = Place(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.uvRect = uv;
        art.raycastTarget = false;
        return art;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private static bool IsCook(string role) => string.Equals(role, "cook", StringComparison.Ordinal);
    private static string Role(string role, string display) =>
        IsCook(role) ? "Cocinero/a" : role == "waiter" ? "Camarero/a" : display;
    private static string Money(long cents) => (cents / 100m).ToString("0.##", BistroBuilderInterfaceLanguage.Culture) + " €";
    private static int Ability(BistroBuilderEmployeeSkillSet s) =>
        (s.speed + s.attentiveness + s.organization + s.hospitality) / 4;
    private static string Profile(BistroBuilderStaffCandidateProfile profile) => profile switch
    {
        BistroBuilderStaffCandidateProfile.Fast => "Rápido",
        BistroBuilderStaffCandidateProfile.Attentive => "Atento",
        BistroBuilderStaffCandidateProfile.Organized => "Organizado",
        BistroBuilderStaffCandidateProfile.Hospitable => "Hospitalario",
        _ => "Equilibrado"
    };
}
