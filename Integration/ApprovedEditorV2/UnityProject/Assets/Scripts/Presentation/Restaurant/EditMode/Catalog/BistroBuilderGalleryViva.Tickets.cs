using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A = BistroBuilderEditorEditorialArt;

public sealed partial class BistroBuilderGalleryViva
{
    private const int BarsIndex = 3;
    private const int StorageIndex = 6;
    private const int AuxiliaryHeight = 61;
    private BistroBuilderCatalogCategoryTicket[] categoryTickets;
    private BistroBuilderCatalogCategoryTicket auxiliaryTicket;
    private RectTransform auxiliaryHeading;
    private int lastAuxiliary = BarsIndex;

    private int LayoutEditorialCategories(int selected)
    {
        if (categoryTickets == null) BuildEditorialCategories();
        bool auxiliary = selected == BarsIndex || selected == StorageIndex;
        if (auxiliary) lastAuxiliary = selected;
        auxiliaryHeading.gameObject.SetActive(auxiliary);
        auxiliaryTicket.SetSelected(auxiliary);
        for (int i = 0; i < categoryTickets.Length; i++)
        {
            var ticket = categoryTickets[i];
            bool subfilter = i == BarsIndex || i == StorageIndex;
            if (subfilter) ticket.gameObject.SetActive(auxiliary);
            ticket.SetSelected(i == selected);
        }
        return auxiliary ? AuxiliaryHeight : 0;
    }

    private void BuildEditorialCategories()
    {
        categoryTickets = new BistroBuilderCatalogCategoryTicket[CategoryNames.Length];
        auxiliaryHeading = A.Text(expanded, "AuxiliaryFurnitureHeading", "Muebles auxiliares",
            148, 177, 298, 24, 17, true).rectTransform;
        const float left = -14;
        const float top = 168;
        const float step = 49;
        int row = 0;
        for (int i = 0; i < categoryTickets.Length; i++)
        {
            var button = categoryImages[i].GetComponent<Button>();
            if (i == BarsIndex)
            {
                var primary = A.Button(expanded, "Category_Muebles auxiliares", "Muebles auxiliares",
                    left, top + row * step, 148, 43, () => SelectCategory(lastAuxiliary));
                placementButtons.Add(primary);
                auxiliaryTicket = BuildCategoryTicket(primary, "Muebles auxiliares", 5, row++, false);
            }
            if (i == BarsIndex || i == StorageIndex)
            {
                A.Place((RectTransform)button.transform, i == BarsIndex ? 148 : 310, 202, i == BarsIndex ? 156 : 137, 29);
                categoryTickets[i] = BuildCategoryTicket(button,
                    i == BarsIndex ? "Barras y mostradores" : "Almacenamiento", i, 0, true);
                continue;
            }

            A.Place((RectTransform)button.transform, left, top + row * step, 148, 43);
            int glyph = i > 5 ? i - 1 : i;
            categoryTickets[i] = BuildCategoryTicket(button, i == 2 ? "Sillas" : CategoryNames[i], glyph, row++,
                false, CategoryCodes[i] == BistroBuilderEditorV2CatalogIndex.BathroomGalleryCategory);
        }
    }

    private static BistroBuilderCatalogCategoryTicket BuildCategoryTicket(Button button, string title,
        int glyph, int row, bool subfilter, bool bathroom = false)
    {
        var rect = (RectTransform)button.transform;
        var oldFocus = button.GetComponent<BistroBuilderGalleryVivaCategoryFocus>();
        if (oldFocus != null) oldFocus.enabled = false;
        foreach (Transform child in rect) child.gameObject.SetActive(false);
        var hit = rect.GetComponent<Image>();
        if (hit != null)
        {
            hit.sprite = null;
            hit.type = Image.Type.Simple;
            hit.color = Color.clear;
            hit.enabled = true;
            hit.canvasRenderer.cullTransparentMesh = false;
            button.targetGraphic = hit;
        }
        else
        {
            var oldSurface = button.targetGraphic as BistroBuilderPersonalSurface;
            oldSurface.SetColors(Color.clear, Color.clear, 5, null, 0);
            oldSurface.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        }
        button.transition = Selectable.Transition.None;
        var ticket = button.gameObject.AddComponent<BistroBuilderCatalogCategoryTicket>();
        ticket.Configure(rect, title, glyph, row, subfilter, bathroom);
        return ticket;
    }
}

[DefaultExecutionOrder(31100)]
public sealed class BistroBuilderCatalogCategoryTicket : MonoBehaviour
{
    private static readonly Color32 Ink = new(62, 45, 28, 255);
    private static readonly Color32 Brown = new(115, 77, 42, 255);
    private RectTransform face, binding;
    private BistroBuilderPersonalSurface skin;
    private BistroBuilderEditorialControlFeedback feedback;
    private TMP_Text title;
    private Image spine;
    private bool selected, initialized, compact;
    private float indent, width, height, hover, changeTime;

    public void Configure(RectTransform rect, string label, int glyph, int row, bool subfilter, bool bathroom)
    {
        compact = subfilter;
        indent = row % 2 == 0 ? 5 : 10;
        width = rect.rect.width;
        height = rect.rect.height;
        face = A.Node(rect, "TicketFace", 0, 0, width, height);
        skin = A.Skin(face, false, false, compact ? 5 : 10, true);
        skin.raycastTarget = false;
        skin.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
        if (!compact)
        {
            binding = A.Node(face, "Spine", 0, 1, 2, height - 2);
            spine = binding.gameObject.AddComponent<Image>();
            spine.raycastTarget = false;
            Graphic icon;
            var art = A.Node(face, "ReferenceSilhouette", 7, 9, 24, 24);
            if (bathroom)
            {
                var symbol = art.gameObject.AddComponent<BistroBuilderGalleryVivaSymbol>();
                symbol.Kind = BistroBuilderGalleryVivaSymbol.Shape.Bathroom;
                icon = symbol;
            }
            else
            {
                var reference = art.gameObject.AddComponent<BistroBuilderEditorialReferenceIcon>();
                reference.Configure(glyph);
                icon = reference;
            }
            icon.color = Brown;
            icon.raycastTarget = false;
            A.Line(face, 34, 11, 1, 21);
        }
        title = A.Text(face, "TicketCaption", label, 0, 0, width, height, compact ? 11 : 13);
        title.font = A.Strong;
        title.alignment = compact ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        title.textWrappingMode = !compact && label == "Muebles auxiliares"
            ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;
        title.enableAutoSizing = !compact;
        title.fontSizeMin = 10.5f;
        title.fontSizeMax = 13;
        feedback = GetComponent<BistroBuilderEditorialControlFeedback>() ??
            gameObject.AddComponent<BistroBuilderEditorialControlFeedback>();
        feedback.Configure(null);
    }

    public void SetSelected(bool value)
    {
        if (initialized && value == selected) return;
        changeTime = initialized && value ? .31f : 0;
        initialized = true;
        selected = value;
        float margin = compact || selected ? 0 : indent;
        face.sizeDelta = new Vector2(width - margin, height);
        A.Place(title.rectTransform, compact ? 3 : 43, 0,
            face.rect.width - (compact ? 6 : 47), height);
        if (binding != null)
        {
            binding.sizeDelta = new Vector2(value ? 4 : 2, height - 2);
            spine.color = value ? Brown : new Color32(184, 159, 126, 255);
        }
        ApplyFace(0, 0);
    }

    private void LateUpdate()
    {
        if (face == null) return;
        bool reduced = BistroBuilderOptionsScreen.ReducedMotion;
        float target = feedback.Interactive && feedback.Hovered ? 1f : 0f;
        hover = reduced ? target : Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime * 8f);
        changeTime = reduced ? 0 : Mathf.Max(0, changeTime - Time.unscaledDeltaTime);
        ApplyFace(reduced ? 0 : hover, changeTime / .31f);
    }

    private void ApplyFace(float lift, float remaining)
    {
        float ease = remaining * Mathf.Cos((1 - remaining) * Mathf.PI * 1.7f);
        float selectionOffset = selected && !compact ? -5 : 0;
        float margin = compact || selected ? 0 : indent;
        face.anchoredPosition = new Vector2(margin + selectionOffset - 3.4f * lift + 9 * ease,
            2.6f * lift - 2 * remaining);
        face.localRotation = Quaternion.Euler(0, 0, .7f * lift);
        face.localScale = Vector3.one * (1 - .025f * ease);
        Color top = selected ? new Color32(249, 233, 202, 255) : new Color32(250, 241, 224, 255);
        Color baseTone = selected ? new Color32(210, 170, 123, 255) : new Color32(238, 223, 199, 255);
        Color rim = selected ? new Color32(171, 126, 79, 255) : new Color32(197, 173, 141, 255);
        if (compact && selected)
        {
            top = new Color32(97, 70, 46, 255);
            baseTone = new Color32(68, 46, 30, 255);
        }
        skin.SetColors(Color.Lerp(top, Color.white, .12f * hover), baseTone, compact ? 5 : 10,
            Color.Lerp(rim, Brown, .32f * hover), .75f);
        title.color = compact && selected ? A.Paper : Ink;
    }
}
