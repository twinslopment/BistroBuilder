using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BistroBuilderManagementDropdown : TMP_Dropdown
{
    private static BistroBuilderManagementDropdown active;
    private static int escapeFrame = -1;
    private RectTransform popup;

    public static bool HasOpenList => active != null && active.IsActive() && active.IsExpanded;

    public static bool TryConsumeEscape()
    {
        if (escapeFrame == Time.frameCount) return true;
        if (active == null || !active.IsExpanded || !active.IsActive()) return false;
        escapeFrame = Time.frameCount;
        active.Hide();
        return true;
    }

    public override void OnCancel(BaseEventData eventData)
    {
        if (IsExpanded && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            escapeFrame = Time.frameCount;
        base.OnCancel(eventData);
    }

    public static TMP_Dropdown Attach(RectTransform trigger, TMP_Text caption, IList<string> labels,
        int selected, Action<int> change, bool enabled)
    {
        var dropdown = trigger.gameObject.AddComponent<BistroBuilderManagementDropdown>();
        dropdown.targetGraphic = trigger.GetComponent<Graphic>();
        dropdown.targetGraphic.raycastTarget = true;
        dropdown.captionText = caption;
        caption.enableAutoSizing = true;
        caption.fontSizeMax = caption.fontSize;
        caption.fontSizeMin = caption.fontSize * .8f;
        dropdown.alphaFadeSpeed = 0;
        dropdown.interactable = enabled && labels.Count > 0;
        dropdown.AddOptions(new List<string>(labels));
        dropdown.SetValueWithoutNotify(selected);
        dropdown.RefreshShownValue();
        dropdown.onValueChanged.AddListener(index => change(index));

        float width = trigger.rect.width, row = trigger.rect.height;
        var list = Place(trigger, "Plantilla", 0, -row, width, row * Mathf.Clamp(labels.Count, 1, 5));
        list.gameObject.AddComponent<PopupLayout>();
        list.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        var paper = list.gameObject.AddComponent<Image>();
        paper.color = new Color32(210, 178, 126, 255);

        bool longList = labels.Count > 5;
        float innerWidth = width - (longList ? 12 : 4);
        var viewport = Place(list, "Ventana de opciones", 0, 0, innerWidth, list.rect.height);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(2, 0);
        viewport.offsetMax = new Vector2(longList ? -10 : -2, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = list.gameObject.AddComponent<ScrollRect>();
        list.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        scroll.horizontal = false;
        scroll.vertical = longList;
        scroll.viewport = viewport;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = row;
        var content = Place(viewport, "Opciones", 0, 0, innerWidth, row);
        scroll.content = content;
        if (longList)
        {
            var rail = Place(list, "Desplazamiento", width - 8, 0, 6, list.rect.height);
            rail.gameObject.AddComponent<Image>().color = new Color32(231, 210, 178, 255);
            var grip = Place(rail, "Tirador", 1, 0, 4, row);
            grip.anchorMin = Vector2.zero;
            grip.anchorMax = Vector2.one;
            grip.offsetMin = new Vector2(1, 0);
            grip.offsetMax = new Vector2(-1, 0);
            var brass = grip.gameObject.AddComponent<Image>();
            brass.color = new Color32(157, 111, 63, 255);
            var scrollbar = rail.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = grip;
            scrollbar.targetGraphic = brass;
            scrollbar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = scrollbar;
        }

        var item = Place(content, "Item", 0, 0, innerWidth, row);
        var background = item.gameObject.AddComponent<Image>();
        background.color = new Color32(250, 241, 224, 255);
        var toggle = item.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        var indicator = Place(item, "Selección activa", 0, -2, 3, row - 4).gameObject.AddComponent<Image>();
        indicator.color = new Color32(167, 107, 47, 255);
        indicator.raycastTarget = false;
        toggle.graphic = indicator;
        var colors = toggle.colors;
        colors.highlightedColor = new Color(.95f, .88f, .73f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.88f, .78f, .60f);
        colors.fadeDuration = 0;
        toggle.colors = colors;

        var text = Place(item, "Etiqueta", caption.rectTransform.anchoredPosition.x, 0,
            innerWidth - caption.rectTransform.anchoredPosition.x - 8, row).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = caption.font;
        text.fontSize = caption.fontSize;
        text.color = new Color32(39, 31, 24, 255);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        dropdown.template = list;
        dropdown.itemText = text;
        list.gameObject.SetActive(false);
        return dropdown;
    }

    protected override GameObject CreateDropdownList(GameObject template)
    {
        if (active != null && active != this) active.Hide();
        active = this;
        var clone = base.CreateDropdownList(template);
        popup = (RectTransform)clone.transform;
        return clone;
    }

    protected override GameObject CreateBlocker(Canvas rootCanvas)
    {
        // Lift the list out of any scrolling or dimmed panel.
        var root = (RectTransform)rootCanvas.transform;
        var trigger = (RectTransform)transform;
        var corners = new Vector3[4];
        trigger.GetWorldCorners(corners);
        Vector2 top = root.InverseTransformPoint(corners[1]);
        Vector2 bottom = root.InverseTransformPoint(corners[0]);
        Vector3 scale = trigger.lossyScale;
        Vector3 rootScale = root.lossyScale;
        scale = new Vector3(scale.x / rootScale.x, scale.y / rootScale.y, 1);
        Vector2 size = popup.rect.size;
        float w = size.x * scale.x, h = size.y * scale.y;
        var bounds = root.rect;

        popup.SetParent(root, false);
        popup.anchorMin = popup.anchorMax = popup.pivot = Vector2.up;
        popup.sizeDelta = size;
        popup.localScale = scale;
        float x = Mathf.Clamp(top.x, bounds.xMin + 2, Mathf.Max(bounds.xMin + 2, bounds.xMax - w - 2));
        float y = bottom.y - 2;
        if (y - h < bounds.yMin + 2) y = top.y + h + 2;
        y = Mathf.Clamp(y, Mathf.Min(bounds.yMax - 2, bounds.yMin + h + 2), bounds.yMax - 2);
        popup.anchoredPosition = new Vector2(x - bounds.xMin, y - bounds.yMax);

        var canvas = popup.GetComponent<Canvas>();
        canvas.sortingOrder = Mathf.Min(32767, Mathf.Max(30001, rootCanvas.sortingOrder + 2));
        var scroll = popup.GetComponent<ScrollRect>();
        scroll.verticalNormalizedPosition = 1;
        if (value >= 5 && scroll.vertical)
            scroll.verticalNormalizedPosition = 1f - (value - 4f) / (options.Count - 5f);
        var blocker = base.CreateBlocker(rootCanvas);
        blocker.name = "Fuera del desplegable";
        blocker.AddComponent<BistroBuilderUiThemeScope>();
        blocker.GetComponent<Selectable>().transition = Selectable.Transition.None;
        return blocker;
    }

    protected override DropdownItem CreateItem(DropdownItem template)
    {
        var item = base.CreateItem(template);
        item.gameObject.AddComponent<OptionCancel>().Owner = this;
        return item;
    }

    protected override void DestroyDropdownList(GameObject list)
    {
        if (active == this) active = null;
        list.SetActive(false);
        popup = null;
        base.DestroyDropdownList(list);
    }

    private static RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    internal sealed class PopupLayout : MonoBehaviour { }

    private sealed class OptionCancel : MonoBehaviour, ICancelHandler
    {
        internal BistroBuilderManagementDropdown Owner;
        public void OnCancel(BaseEventData eventData) => Owner.OnCancel(eventData);
    }
}
