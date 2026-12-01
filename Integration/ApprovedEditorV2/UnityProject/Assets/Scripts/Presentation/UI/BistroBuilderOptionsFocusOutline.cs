using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class BistroBuilderOptionsFocusOutline : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerDownHandler
{
    public static bool KeyboardNavigation;
    GameObject ring;
    public void OnSelect(BaseEventData data)
    {
        if (!KeyboardNavigation) return;
        if (ring == null)
        {
            var root = new GameObject("Foco de teclado", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = new(-2, -2); root.offsetMax = new(2, 2); ring = root.gameObject;
            void Edge(string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(root, false);
                rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.sizeDelta = size; rect.anchoredPosition = Vector2.zero;
                var line = rect.gameObject.AddComponent<Image>(); line.color = new Color32(111, 144, 172, 255); line.raycastTarget = false;
            }
            Edge("Arriba", new(0, 1), new(1, 1), new(.5f, 1), new(0, 1.5f));
            Edge("Abajo", new(0, 0), new(1, 0), new(.5f, 0), new(0, 1.5f));
            Edge("Izquierda", new(0, 0), new(0, 1), new(0, .5f), new(1.5f, 0));
            Edge("Derecha", new(1, 0), new(1, 1), new(1, .5f), new(1.5f, 0));
        }
        ring.SetActive(true);
        var scroll = GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, transform);
        float offset = bounds.min.y < scroll.viewport.rect.yMin ? scroll.viewport.rect.yMin - bounds.min.y : bounds.max.y > scroll.viewport.rect.yMax ? scroll.viewport.rect.yMax - bounds.max.y : 0;
        if (offset != 0) scroll.content.anchoredPosition += new Vector2(0, offset);
    }
    public void OnDeselect(BaseEventData data) { if (ring != null) ring.SetActive(false); }
    public void OnPointerDown(PointerEventData data) { KeyboardNavigation = false; if (ring != null) ring.SetActive(false); }
}
