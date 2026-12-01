using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Original reusable presentation art for the V4 gastronomic identity.
/// Fine-grain stone, softly shaded ivory and matte bronze are generated once;
/// no conceptual screenshot, text or fictional restaurant is used as a texture.
/// </summary>
public static class BistroBuilderUiArt
{
    private static Sprite stone, ivory, bronzeButton, darkButton, ivoryButton, hairline, background;
    private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

    public static Sprite Stone => stone != null ? stone : stone = Surface("BB V4 warm stone", 0);
    public static Sprite Ivory => ivory != null ? ivory : ivory = Surface("BB V4 ivory", 1);
    public static Sprite BronzeButton => bronzeButton != null ? bronzeButton : bronzeButton = Surface("BB V4 matte bronze", 2);
    public static Sprite DarkButton => darkButton != null ? darkButton : darkButton = Surface("BB V4 stone button", 3);
    public static Sprite IvoryButton => ivoryButton != null ? ivoryButton : ivoryButton = Surface("BB V4 ivory button", 4);
    public static Sprite Hairline => hairline != null ? hairline : hairline = LineSprite();
    public static Sprite Background => background != null ? background : background = Surface("BB V4 graphite background", 5);

    public static void ApplyPanel(Image image, bool light)
    {
        if (image == null) return;
        image.sprite = light ? Ivory : Stone;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        image.canvasRenderer.SetColor(Color.white);
        BistroBuilderUiThemeStyles.Tag(image,
            light ? BistroBuilderUiStyleRole.LightSurface : BistroBuilderUiStyleRole.Surface,
            preserveColor: true);
        Shadow shadow = image.GetComponent<Shadow>();
        if (shadow == null) shadow = image.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.025f, 0.020f, 0.014f, light ? 0.22f : 0.30f);
        shadow.effectDistance = new Vector2(0f, -3f);
        shadow.useGraphicAlpha = true;
    }

    public static void ApplyButton(Button button, bool selected)
    {
        ApplyButtonSurface(button, selected ? BronzeButton : DarkButton,
            selected ? BistroBuilderUiStyleRole.SelectedTab : BistroBuilderUiStyleRole.Tab);
    }

    public static void ApplyIvoryButton(Button button)
    {
        ApplyButtonSurface(button, IvoryButton, BistroBuilderUiStyleRole.CreamSurface);
    }

    private static void ApplyButtonSurface(Button button, Sprite sprite, BistroBuilderUiStyleRole role)
    {
        if (button == null || button.image == null) return;
        button.image.sprite = sprite;
        button.image.type = Image.Type.Sliced;
        button.image.color = Color.white;
        if (button.targetGraphic != null) button.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
        // A baked material must not be multiplied by an old factory's normalColor.
        // Keep the view's transition/navigation policy and all existing listeners.
        if (button.transition == Selectable.Transition.ColorTint)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.985f, 0.945f, 1f);
            colors.pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.70f, 0.69f, 0.66f, 0.70f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
        }
        BistroBuilderUiThemeStyles.Tag(button, role, preserveColor: true);
    }

    public static Image CreateIcon(Transform parent, string semantic, Color color, float size = 28f)
    {
        var node = new GameObject("Icon_" + semantic, typeof(RectTransform), typeof(Image));
        node.layer = parent != null ? parent.gameObject.layer : 5;
        node.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)node.transform;
        rect.sizeDelta = new Vector2(size, size);
        Image image = node.GetComponent<Image>();
        image.sprite = Icon(semantic);
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    public static Sprite Icon(string semantic)
    {
        string key = Normalize(semantic);
        if (icons.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
        Glyph glyph = BuildGlyph(key);
        const int size = 128;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 point = new Vector2((x + 0.5f) * 32f / size, 32f - (y + 0.5f) * 32f / size);
            float minimum = float.MaxValue;
            for (int s = 0; s < glyph.lines.Count; s++)
                minimum = Mathf.Min(minimum, DistanceSquared(point, glyph.lines[s].a, glyph.lines[s].b));
            float alpha = Mathf.Clamp01((1.18f - Mathf.Sqrt(minimum)) / 0.55f);
            for (int f = 0; f < glyph.fills.Count; f++)
            {
                Rect r = glyph.fills[f];
                float inset = Mathf.Min(Mathf.Min(point.x - r.xMin, r.xMax - point.x),
                    Mathf.Min(point.y - r.yMin, r.yMax - point.y));
                alpha = Mathf.Max(alpha, Mathf.Clamp01((inset + 0.22f) / 0.45f));
            }
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        sprite = MakeSprite("BB V4 icon " + key, size, pixels, Vector4.zero);
        icons[key] = sprite;
        return sprite;
    }

    private static Sprite Surface(string name, int kind)
    {
        const int size = 128;
        Color[] pixels = new Color[size * size];
        bool light = kind == 1 || kind == 4;
        bool bronze = kind == 2;
        float radius = kind == 5 ? 0f : (kind == 0 || kind == 1 ? 9f : 8f);
        BistroBuilderUiTheme theme = Resources.Load<BistroBuilderUiTheme>(BistroBuilderUiThemeStyles.GastronomicThemePath);
        Color cream = theme != null ? theme.CreamSurface : C(245, 239, 230);
        Color ivoryColor = theme != null ? theme.LightSurface : C(233, 225, 214);
        Color accent = theme != null ? theme.Primary : C(176, 142, 99);
        Color graphite = theme != null ? theme.Background : C(37, 35, 33);
        Color stoneColor = theme != null ? theme.Surface1 : C(64, 59, 54);
        Color top = light ? Color.Lerp(cream, Color.white, 0.18f) : bronze ? Color.Lerp(accent, cream, 0.40f) :
            kind == 5 ? Color.Lerp(graphite, stoneColor, 0.25f) : stoneColor;
        Color bottom = light ? ivoryColor : bronze ? accent : kind == 5 ? graphite * 0.82f : stoneColor * 0.72f;
        Color edge = Color.Lerp(accent, graphite, light ? 0.16f : 0.38f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float vertical = y / (size - 1f);
            Color color = Color.Lerp(bottom, top, vertical);
            float grain = (Hash(x, y, kind) - 0.5f) * (light ? 0.014f : 0.022f);
            float mineral = Mathf.Sin(x * 0.063f + y * 0.037f) * Mathf.Sin(x * 0.029f - y * 0.047f);
            float center = 1f - Mathf.Clamp01(Mathf.Abs(x - 64f) / 90f + Mathf.Abs(y - 74f) / 170f);
            float variation = grain + mineral * (light ? 0.006f : 0.010f) + center * (light ? 0.005f : 0.009f);
            color.r += variation;
            color.g += variation;
            color.b += variation;
            if (kind == 5)
            {
                // A graphite material only; no fictional room, furniture or AI scenario.
                pixels[y * size + x] = color;
                continue;
            }
            float distance = RoundedDistance(x + 0.5f, y + 0.5f, size, radius);
            float alpha = Mathf.Clamp01(0.5f - distance);
            float border = Mathf.Clamp01(1.6f + distance);
            color = Color.Lerp(color, edge, border * (light ? 0.62f : 0.48f));
            float innerHighlight = Mathf.Clamp01(1f - Mathf.Abs(distance + 2.0f));
            color = Color.Lerp(color, light ? Color.white : C(187, 165, 126), innerHighlight * (light ? 0.32f : 0.13f));
            color.a = alpha;
            pixels[y * size + x] = color;
        }
        return MakeSprite(name, size, pixels, kind == 5 ? Vector4.zero : Vector4.one * 13f);
    }

    private static float RoundedDistance(float x, float y, int size, float radius)
    {
        float qx = Mathf.Abs(x - size * 0.5f) - (size * 0.5f - radius);
        float qy = Mathf.Abs(y - size * 0.5f) - (size * 0.5f - radius);
        return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1319);
            n = (n ^ (n >> 13)) * 1274126177u;
            return (n & 65535) / 65535f;
        }
    }

    private static Sprite LineSprite()
    {
        return MakeSprite("BB V4 hairline", 2, new[]
        {
            new Color(0.62f, 0.51f, 0.38f, 0.34f), new Color(0.62f, 0.51f, 0.38f, 0.34f),
            new Color(0.62f, 0.51f, 0.38f, 0.34f), new Color(0.62f, 0.51f, 0.38f, 0.34f)
        }, Vector4.zero);
    }

    private static Sprite MakeSprite(string name, int size, Color[] pixels, Vector4 border)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = name;
        texture.hideFlags = HideFlags.HideAndDontSave;
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        Sprite result = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f,
            100f, 0, SpriteMeshType.FullRect, border);
        result.name = name;
        result.hideFlags = HideFlags.HideAndDontSave;
        return result;
    }

    private static Color C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    private static string Normalize(string semantic)
    {
        string value = (semantic ?? "overview").Trim().ToLowerInvariant();
        switch (value)
        {
            case "resumen": case "activity": case "actividad": return "overview";
            case "economy": case "economia": case "economía": case "finanzas": case "money": case "coins": case "caja": return "finance";
            case "results": case "resultados": case "progress": case "progreso": case "marketing": return "trend";
            case "financing": case "financiacion": case "financiación": return "document";
            case "inventory": case "inventario": case "almacen": case "almacén": return "warehouse";
            case "reservations": case "reservas": return "calendar";
            case "personal": case "user": case "plantilla": case "candidatos": return "staff";
            case "carta": case "book": case "platos": case "menus": case "menús": return "menu";
            case "provider": case "cart": case "proveedores": return "suppliers";
            case "star": case "reputacion": case "reputación": return "reputation";
            case "gear": case "ajustes": return "settings";
            case "restaurante": return "restaurant";
            case "horarios": return "history";
            case "editar": case "edicion": case "edición": return "edit";
            case "cerrar": return "close";
            case "chef-hat": return "chef";
            case "arrow": case "arrow-up": return "trend";
            default: return value;
        }
    }

    private struct Stroke
    {
        public Vector2 a, b;
        public Stroke(Vector2 first, Vector2 second) { a = first; b = second; }
    }

    private sealed class Glyph
    {
        public readonly List<Stroke> lines = new List<Stroke>(80);
        public readonly List<Rect> fills = new List<Rect>(4);
        public void L(float x1, float y1, float x2, float y2) => lines.Add(new Stroke(new Vector2(x1, y1), new Vector2(x2, y2)));
        public void P(params float[] points)
        {
            for (int i = 2; i < points.Length; i += 2) L(points[i - 2], points[i - 1], points[i], points[i + 1]);
        }
        public void R(float x, float y, float w, float h) => P(x, y, x + w, y, x + w, y + h, x, y + h, x, y);
        public void E(float cx, float cy, float rx, float ry, float start = 0f, float end = 360f)
        {
            int segments = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(end - start) / 12f));
            Vector2 previous = Vector2.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)segments) * Mathf.Deg2Rad;
                Vector2 point = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
                if (i > 0) lines.Add(new Stroke(previous, point));
                previous = point;
            }
        }
    }

    private static Glyph BuildGlyph(string key)
    {
        Glyph g = new Glyph();
        switch (key)
        {
            case "overview":
                g.L(4, 27, 28, 27); g.fills.Add(new Rect(6, 17, 4, 8)); g.fills.Add(new Rect(14, 11, 4, 14)); g.fills.Add(new Rect(22, 5, 4, 20)); break;
            case "warning":
                g.P(16, 4, 29, 27, 3, 27, 16, 4); g.L(16, 11, 16, 19); g.L(16, 23, 16, 24); break;
            case "finance": case "cash":
                g.E(16, 7, 9, 3); g.L(7, 7, 7, 24); g.L(25, 7, 25, 24);
                g.E(16, 12.5f, 9, 3, 0, 180); g.E(16, 18, 9, 3, 0, 180); g.E(16, 23.5f, 9, 3, 0, 180); break;
            case "history":
                g.E(16, 16, 11, 11); g.P(16, 9, 16, 16, 22, 19); break;
            case "restaurant":
                g.P(3, 14, 16, 4, 29, 14); g.P(6, 13, 6, 28, 26, 28, 26, 13); g.P(13, 28, 13, 19, 20, 19, 20, 28); g.R(9, 15, 3, 4); break;
            case "menu":
                g.P(16, 8, 11, 5, 4, 5, 4, 25, 11, 25, 16, 28, 21, 25, 28, 25, 28, 5, 21, 5, 16, 8, 16, 28);
                g.L(8, 11, 12, 12); g.L(8, 16, 12, 17); g.L(20, 12, 24, 11); g.L(20, 17, 24, 16); break;
            case "staff":
                g.E(16, 9, 5, 5); g.E(16, 25, 10, 9, 180, 360); g.P(6, 25, 6, 28, 26, 28, 26, 25); break;
            case "suppliers":
                g.P(3, 5, 7, 5, 10, 22, 25, 22, 28, 10, 8, 10); g.E(12, 27, 1.5f, 1.5f); g.E(24, 27, 1.5f, 1.5f); break;
            case "reputation":
                for (int i = 0; i < 10; i++)
                {
                    float a = (-90 + i * 36) * Mathf.Deg2Rad, b = (-90 + ((i + 1) % 10) * 36) * Mathf.Deg2Rad;
                    float r1 = i % 2 == 0 ? 12 : 5.5f, r2 = i % 2 == 0 ? 5.5f : 12;
                    g.L(16 + Mathf.Cos(a) * r1, 16 + Mathf.Sin(a) * r1, 16 + Mathf.Cos(b) * r2, 16 + Mathf.Sin(b) * r2);
                }
                break;
            case "settings":
                for (int i = 0; i < 32; i++)
                {
                    float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
                    float ra = i % 4 < 2 ? 12 : 9.5f, rb = (i + 1) % 4 < 2 ? 12 : 9.5f;
                    g.L(16 + Mathf.Cos(a) * ra, 16 + Mathf.Sin(a) * ra, 16 + Mathf.Cos(b) * rb, 16 + Mathf.Sin(b) * rb);
                }
                g.E(16, 16, 4, 4); break;
            case "close": g.L(8, 8, 24, 24); g.L(24, 8, 8, 24); break;
            case "chevron": case "chevron-right": g.P(12, 6, 22, 16, 12, 26); break;
            case "chevron-left": g.P(21, 6, 11, 16, 21, 26); break;
            case "chevron-down": g.P(7, 11, 16, 21, 25, 11); break;
            case "trend": g.P(4, 24, 12, 16, 18, 20, 28, 7); g.P(20, 7, 28, 7, 28, 15); break;
            case "arrow-down": g.P(4, 8, 12, 16, 18, 12, 28, 25); g.P(20, 25, 28, 25, 28, 17); break;
            case "percent": g.E(9, 9, 4, 4); g.E(23, 23, 4, 4); g.L(8, 27, 24, 5); break;
            case "calendar":
                g.R(5, 7, 22, 21); g.L(5, 13, 27, 13); g.L(11, 4, 11, 10); g.L(21, 4, 21, 10);
                g.L(10, 18, 13, 18); g.L(19, 18, 22, 18); g.L(10, 23, 13, 23); g.L(19, 23, 22, 23); break;
            case "document":
                g.P(7, 4, 21, 4, 26, 9, 26, 28, 7, 28, 7, 4); g.P(20, 4, 20, 10, 26, 10); g.L(11, 15, 22, 15); g.L(11, 20, 22, 20); g.L(11, 25, 18, 25); break;
            case "warehouse":
                g.P(3, 12, 16, 5, 29, 12, 29, 28, 3, 28, 3, 12); g.R(10, 17, 12, 11); g.L(10, 21, 22, 21); g.L(10, 25, 22, 25); break;
            case "edit":
                g.P(6, 26, 8, 19, 23, 4, 28, 9, 13, 24, 6, 26); g.L(20, 7, 25, 12); g.L(8, 19, 13, 24); break;
            case "chef":
                g.E(9, 12, 5, 5, 70, 320); g.E(16, 8, 6, 5, 180, 360); g.E(23, 12, 5, 5, 220, 470);
                g.P(8, 17, 9, 27, 23, 27, 24, 17); g.L(9, 23, 23, 23); break;
            default:
                g.R(5, 5, 22, 22); g.L(10, 16, 22, 16); g.L(16, 10, 16, 22); break;
        }
        return g;
    }

    private static float DistanceSquared(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.00001f));
        return (p - a - ab * t).sqrMagnitude;
    }
}
