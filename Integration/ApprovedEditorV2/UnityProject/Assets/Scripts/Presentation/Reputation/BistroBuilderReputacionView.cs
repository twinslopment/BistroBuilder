using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BistroBuilder.CameraSystem;

// Approved block 08. Read-only presentation; the canonical facade owns the data.
[DisallowMultipleComponent]
public sealed partial class BistroBuilderReputacionView : MonoBehaviour
{
    BistroBuilderReputationPlayerFacade facade;
    BistroBuilderReputationPlayerUiSnapshot data;
    BistroBuilderReputationService reputation;
    BistroBuilderCustomerExperienceTrackingService tracking;
    BistroBuilderProfessionalCameraController cameraController;
    RestaurantEditInteractionController editController;
    bool cameraBefore, editBefore, gated, dirty;
    Action close;
    Canvas canvas;
    RectTransform surface, body, modal;
    CanvasGroup bodyGroup;
    TMP_FontAsset font;
    Texture2D decoration, titleArt;
    Vector2 size;
    float sx, sy, unit;
    string error = "";
    static readonly string[] AspectNames = { "Servicio", "Tiempos de espera", "Calidad de la comida", "Relación calidad/precio", "Ambiente" };
    static readonly string[] AspectHelp = {
        "La atención que perciben los comensales durante la visita.",
        "La percepción de las esperas a lo largo de la visita.",
        "La calidad de los platos que perciben los comensales.",
        "Cómo valoran los comensales lo recibido en relación con su precio.",
        "La percepción del entorno y del ambiente del restaurante." };
    static readonly string[] OriginNames = { "Descubrimiento orgánico", "Marketing", "Boca a boca", "Habituales", "Reservas" };
    public bool IsOpen => surface != null && surface.gameObject.activeSelf;
    public BistroBuilderReputationPlayerUiSnapshot Snapshot => data;
    bool Known => data != null && data.totalExperiences > 0;
    int[] Scores => new[] { data.serviceScoreBasisPoints, data.waitingScoreBasisPoints, data.foodScoreBasisPoints, data.valueScoreBasisPoints, data.ambienceScoreBasisPoints };
    int[] Origins => new[] { data.organicDiscoveries, data.marketingDiscoveries, data.wordOfMouthDiscoveries, data.returningGuestDiscoveries, data.reservationDiscoveries };

    public void Configure(BistroBuilderReputationPlayerFacade authority, Action requestClose)
    {
        facade = authority; close = requestClose;
        reputation = FindFirstObjectByType<BistroBuilderReputationService>();
        tracking = FindFirstObjectByType<BistroBuilderCustomerExperienceTrackingService>();
        cameraController = FindFirstObjectByType<BistroBuilderProfessionalCameraController>();
        editController = FindFirstObjectByType<RestaurantEditInteractionController>();
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable"));
        font.name = "Reputación Roboto Condensed"; font.boldStyle = .4f; font.boldSpacing = 0;
        font.fallbackFontAssetTable = new() { BistroBuilderTypography.Body };
        decoration = Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");
        titleArt = Resources.Load<Texture2D>("BistroBuilder/UI/Reputacion/reputacion-title");
        surface = new GameObject("Contenido Reputación aprobado", typeof(RectTransform), typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(transform, false); Stretch(surface); surface.gameObject.SetActive(false);
        facade.ViewInvalidated += Invalidate;
    }
    void OnDestroy() { if (facade != null) facade.ViewInvalidated -= Invalidate; RestoreGate(); if (font != null) Destroy(font); }
    public void Invalidate() => dirty = true;
    public void Open()
    {
        if (IsOpen) return;
        surface.gameObject.SetActive(true);
        if (!gated)
        {
            if (cameraController != null) { cameraBefore = cameraController.enabled; cameraController.enabled = false; }
            if (editController != null) { editBefore = editController.enabled; editController.enabled = false; }
            gated = true;
        }
        Invalidate();
    }
    public void Close() { DismissModal(); if (surface != null) surface.gameObject.SetActive(false); RestoreGate(); }
    void RestoreGate() { if (!gated) return; if (cameraController != null) cameraController.enabled = cameraBefore; if (editController != null) editController.enabled = editBefore; gated = false; }
    void LateUpdate()
    {
        if (!IsOpen) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { if (modal != null) DismissModal(); else close(); return; }
        var rect = (RectTransform)transform; float scale = Mathf.Max(.01f, canvas.scaleFactor);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new(0, BistroBuilderHudAppearance.FooterHeight / scale);
        rect.offsetMax = new(0, -BistroBuilderHudAppearance.HeaderHeight / scale);
        var next = rect.rect.size; bool resized = (next - size).sqrMagnitude > .25f;
        if (resized) { size = next; DismissModal(); dirty = true; }
        if (!dirty || modal != null || size.x < 1 || size.y < 1) return;
        sx = size.x / 1280; sy = size.y / 564; unit = Mathf.Min(sx, sy); dirty = false;
        data = facade.TryBuildSnapshot(out var snapshot, out error) ? snapshot : null;
        Draw();
    }
    void Draw()
    {
        Clear(surface);
        body = Box(surface, "Reputación", 0, 0, 1280, 564, 0, new Color32(49, 44, 37, 255), new Color32(41, 39, 35, 255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget = true; bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
        Sidebar();
        Label(body, "Título", "Valoración y opiniones", 260, 16, 560, 42, 26, Ivory, bold: true);
        if (data == null) { Para(body, "Error", error, 270, 100, 940, 80, 22, Ivory); return; }
        Button(body, "Efecto en el negocio", "Efecto en el negocio", 865, 24, 156, 29, ShowImpact, textSize: 15);
        Button(body, "Entender las valoraciones", "Entender las valoraciones", 1030, 24, 184, 29, ShowScope, textSize: 15);
        Label(body, "Día", "Día " + data.dayIndex, 1219, 24, 43, 29, 14, Ivory, TextAlignmentOptions.MidlineRight);
        DrawPerception(); DrawAspects(); DrawReviews();
    }
    void Sidebar()
    {
        var rail = Box(body, "Lateral", 0, 0, 240, 564, 0, new Color32(48, 43, 35, 255), new Color32(57, 48, 36, 255));
        Box(rail, "Separador", 239, 0, 1, 564, 0, Edge, Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0) Art(rail, "Reputación", titleArt, new Rect(0, 0, 1, 1), 18, 8, 220, 67);
        else Label(rail, "Reputación", "Reputación", 23, 10, 214, 64, 36, Ivory);
        if (decoration != null)
        {
            Art(rail, "Planta y luz", decoration, new Rect(0, 0, 92f / 489, 101f / 241), 0, 327, 239, 237);
            var c = new Color32(53, 46, 36, 255); Box(rail, "Degradado", 0, 327, 239, 57, 0, c, new Color(c.r / 255f, c.g / 255f, c.b / 255f, 0));
        }
        var tab = Button(rail, "Valoración y opiniones", "", 10, 91, 228, 70, () => { DismissModal(); Invalidate(); }, ButtonStyle.Selected);
        Icon(tab, "reputation-outline", 20, 22, 27, Ivory);
        Para(tab, "Texto", "Valoración\ny opiniones", 65, 8, 156, 56, 22, Ivory);
    }
    RectTransform Tray(string title, float x, float y, float w, float h, string glyph)
    {
        var r = Box(body, title, x, y, w, h, 14, Stone, Coal, Edge);
        Icon(r, glyph, 15, 13, 20, Ivory); Label(r, "Cabecera", title, 44, 0, w - 58, 43, 19, Ivory, bold: true);
        return Box(r, "Marfil", 1, 43, w - 2, h - 45, 12, Cream, Paper, Ivory);
    }
    void Para(RectTransform p, string name, string text, float x, float y, float w, float h, float fs = 17, Color? color = null, bool bold = false)
    { var t = Label(p, name, text, x, y, w, h, fs, color ?? GoldInk, bold: bold); t.textWrappingMode = TextWrappingModes.Normal; }
    void DrawPerception()
    {
        var paper = Tray("Percepción del restaurante", 260, 71, 520, Known ? 188 : 228, "reputation-outline");
        Label(paper, "Etiqueta global", "Valoración global", 21, 9, 242, 25, 15, GoldInk);
        Label(paper, "Valoración global", Known ? Score(data.globalScoreBasisPoints) : "—", 21, 37, 184, 54, 44, Ink, overrideFont: BistroBuilderTypography.Title);
        Label(paper, "Escala", "/ 100", 139, 59, 59, 27, 15, GoldInk);
        Label(paper, "Banda", "Satisfacción global", 300, 9, 197, 25, 15, GoldInk);
        var band = Known ? Band(data.satisfactionBand) : "Sin datos suficientes";
        Pill(paper, band, 300, 40, Known ? 106 : 194, Known && data.globalScoreBasisPoints >= 6500);
        Label(paper, "Última experiencia etiqueta", "Última experiencia", 300, 80, 122, 25, 14, GoldInk);
        Label(paper, "Última experiencia", Known && data.hasLatestExperience ? Score(data.latestSatisfactionBasisPoints) + " %" : "—", 423, 80, 74, 25, 17, GoldInk, TextAlignmentOptions.MidlineRight, true);
        if (!Known) Label(paper, "Valor inicial", "Valor inicial: " + Score(data.globalScoreBasisPoints) + " / 100 · sin contrastar", 21, 91, 274, 26, 13, GoldInk);
        float y = Known ? 107 : 124;
        Box(paper, "Separador", 21, y, 476, 1, 0, Brass, Brass);
        Label(paper, "Visitas", data.totalExperiences + " visitas evaluadas · " + data.activeVisitCount + " en curso", 21, y + 5, 231, 27, 13, GoldInk);
        Button(paper, "Experiencias y orígenes", "Experiencias y orígenes →", 238, y + 5, 166, 27, ShowExperiences, ButtonStyle.Rail, textSize: 14);
        Button(paper, "Habituales", "Habituales →", 405, y + 5, 94, 27, ShowHabituals, ButtonStyle.Rail, textSize: 14);
        // Rail controls on paper use the same brown text as the approved HTML.
        foreach (var b in paper.GetComponentsInChildren<Button>()) foreach (var t in b.GetComponentsInChildren<TMP_Text>()) t.color = GoldInk;
        if (!Known) Para(paper, "Sin evidencia", "Aún no hay experiencias ni opiniones de clientes.", 21, 157, 476, 23, 13);
    }
    void DrawAspects()
    {
        var paper = Tray("Cómo perciben tu restaurante", 260, Known ? 271 : 311, 520, Known ? 254 : 214, "econ-chart");
        int[] scores = Scores; int min = scores.Min(), max = scores.Max(); float row = Known ? 33 : 26;
        for (int i = 0; i < 5; i++)
        {
            int index = i; float y = 5 + i * row;
            var b = Button(paper, "Aspecto " + i, "", 16, y, 486, row, () => ShowAspect(index), ButtonStyle.Rail);
            Label(b, "Nombre", AspectNames[i], 4, 0, 233, row, 15, Ink);
            Box(b, "Pista", 240, row / 2 - 2, 172, 5, 3, new Color32(224, 208, 183, 255), new Color32(224, 208, 183, 255));
            if (Known && scores[i] > 0) Box(b, "Puntuación", 240, row / 2 - 2, 172 * Mathf.Clamp01(scores[i] / 10000f), 5, 3, Known && min != max && scores[i] == max ? Green : Brass, Brass);
            Label(b, "Valor", Known ? Score(scores[i]) : "—", 428, 0, 50, row, 15, Known && min != max && scores[i] == max ? Green : Ink, TextAlignmentOptions.MidlineRight, true);
            if (i < 4) Box(b, "Separador", 4, row - 1, 474, .5f, 0, new Color(0.6f, .45f, .25f, .14f), new Color(0.6f, .45f, .25f, .14f));
        }
        string note = !Known ? "Las primeras experiencias permitirán comparar estos aspectos." : min == max ? "Los cinco aspectos tienen la misma puntuación." : "Menor puntuación: " + AspectNames[Array.IndexOf(scores, min)] + ". Ver detalle.";
        Label(paper, "Orientación", note, 20, 9 + row * 5, 476, 27, 13, GoldInk);
    }
    void DrawReviews()
    {
        var paper = Tray("Opiniones recientes", 805, 71, 455, 454, "reputation-review");
        Label(paper.parent as RectTransform, "Contador", data.recentReviews.Count == 0 ? "Sin opiniones" : Math.Min(8, data.recentReviews.Count) + " de " + data.reviewCount, 291, 5, 147, 30, 14, Ivory, TextAlignmentOptions.MidlineRight);
        var scroll = Scroll(paper, "Opiniones", 1, 2, 451, 365, Math.Max(365, Math.Min(8, data.recentReviews.Count) * 72));
        if (data.recentReviews.Count == 0)
        {
            Icon(scroll, "reputation-review", 202, 74, 46, Brass);
            Para(scroll, "Sin opiniones", "Las opiniones llegarán con las visitas", 29, 138, 393, 74, 26, Ink);
            Para(scroll, "Explicación", "Aún no hay reseñas registradas. Las experiencias del restaurante darán forma a esta lista.", 29, 226, 393, 90, 19);
        }
        for (int i = 0; i < Math.Min(8, data.recentReviews.Count); i++)
        {
            var review = data.recentReviews[i]; float y = i * 72;
            for (int star = 0; star < 5; star++) Icon(scroll, star < review.stars ? "star" : "reputation-outline", 18 + star * 21, y + 14, 16, star < review.stars ? new Color32(187, 139, 49, 255) : new Color32(215, 197, 168, 255));
            Label(scroll, "Día opinión", "Día " + review.dayIndex, 342, y + 12, 82, 25, 13, GoldInk, TextAlignmentOptions.MidlineRight);
            Label(scroll, "Resumen opinión", ReviewLabel(review.summaryKey), 18, y + 37, 408, 29, 18, review.summaryKey.StartsWith("negative.", StringComparison.Ordinal) ? new Color32(154, 76, 45, 255) : Ink, bold: true);
            Box(scroll, "Separador", 0, y + 71, 446, .5f, 0, Brass, Brass);
        }
        Label(paper, "Límite", "Hasta 8 opiniones recientes", 17, 375, 214, 25, 13, GoldInk);
        var help = Button(paper, "Cómo se generan", "Cómo se generan", 288, 373, 151, 29, ShowReviewHelp, ButtonStyle.Rail, textSize: 14);
        help.GetComponentInChildren<TMP_Text>().color = GoldInk;
    }
    RectTransform Info(string title, float height = 430)
    { var card = Dialog(title, 690, height); return Scroll(card, "Información", 23, 55, 644, height - 119, height - 109); }
    void FinishInfo(RectTransform content)
    { var card = content.parent.parent as RectTransform; Button(card, "Entendido", "Entendido", 495, card.rect.height / sy - 49, 171, 34, DismissModal, ButtonStyle.Gold); }
    void ShowScope()
    {
        var p = Info("Cada valoración tiene su alcance", 475);
        Label(p, "Subtítulo", "Una misma experiencia, distintas lecturas", 0, 0, 635, 39, 24, Ink, bold: true);
        float? hud = BistroBuilderAnimatedHud.ReadSatisfaction(tracking, reputation, data.dayIndex);
        string[] labels = { "Valoración global", "Satisfacción global", "Última experiencia", "Satisfacción de E5.5" };
        string[] values = { Known ? Score(data.globalScoreBasisPoints) + " / 100" : "Sin datos contrastados", Known ? Band(data.satisfactionBand) : "Sin datos suficientes", Known && data.hasLatestExperience ? Score(data.latestSatisfactionBasisPoints) + " %" : "Sin registrar", hud.HasValue ? hud.Value.ToString("0.#", BistroBuilderInterfaceLanguage.Culture) + " %" : "Sin valoraciones del día" };
        for (int i = 0; i < 4; i++) { Label(p, "Alcance", labels[i], 0, 48 + i * 43, 285, 32, 19, Ink); Label(p, "Lectura", values[i], 300, 48 + i * 43, 334, 32, 20, GoldInk, TextAlignmentOptions.MidlineRight); }
        Para(p, "Diferencia", "E5.5 pondera por comensales las experiencias del día y las visitas en curso evaluables. Puede diferir de la percepción acumulada y de la última experiencia.", 0, 226, 630, 73, 17);
        Para(p, "Estrellas", "La valoración global no se convierte en estrellas. Cada opinión conserva las suyas, de 1 a 5.", 0, 306, 630, 53, 17, Ink);
        FinishInfo(p);
    }
    void ShowAspect(int index)
    {
        var p = Info(AspectNames[index], 370);
        Label(p, "Puntuación", Known ? Score(Scores[index]) + " / 100" : "Todavía sin valoración contrastada", 0, 0, 630, 49, 30, Ink, bold: true);
        Para(p, "Descripción", AspectHelp[index], 0, 61, 630, 57, 21, Ink);
        Para(p, "Alcance", Known ? "La comparación describe las puntuaciones registradas. No identifica por sí sola una causa concreta ni promete una mejora cuantificada." : "Las primeras experiencias permitirán contrastar este aspecto. El valor neutro inicial no se presenta como una opinión de los comensales.", 0, 130, 630, 100, 19);
        FinishInfo(p);
    }
    void ShowExperiences()
    {
        var p = Info("Experiencias y origen de los clientes", 485);
        string[] names = { "Totales", "Positivas", "Intermedias", "Negativas" };
        int[] counts = { data.totalExperiences, data.positiveExperiences, data.totalExperiences - data.positiveExperiences - data.negativeExperiences, data.negativeExperiences };
        for (int i = 0; i < 4; i++) { Label(p, names[i], names[i], i * 160, 0, 150, 27, 16, GoldInk); Label(p, "Cantidad", counts[i].ToString(), i * 160, 29, 150, 42, 31, Ink); }
        Label(p, "Visitas en curso", data.activeVisitCount + " visitas en curso · se muestran aparte de las evaluadas", 0, 82, 630, 31, 18, GoldInk);
        Label(p, "Orígenes", "Cómo se descubrió el restaurante", 0, 125, 630, 35, 23, Ink, bold: true);
        for (int i = 0; i < 5; i++) { Label(p, "Origen", OriginNames[i], 0, 168 + i * 31, 520, 29, 18, Ink); Label(p, "Visitas de origen", Origins[i].ToString(), 540, 168 + i * 31, 90, 29, 18, GoldInk, TextAlignmentOptions.MidlineRight); }
        Label(p, "Aclaración", "Son registros de visitas, no personas identificadas.", 0, 331, 630, 30, 17, GoldInk);
        FinishInfo(p);
    }
    void ShowImpact()
    {
        var p = Info("Efecto de la reputación en el negocio", 410);
        Label(p, "Subtítulo", "Modificadores, no promesas de ventas", 0, 0, 630, 39, 25, Ink, bold: true);
        string[] names = { "Boca a boca", "Demanda persistente", "Repetición orgánica" };
        int[] values = { data.wordOfMouthBasisPoints, data.persistentDemandBasisPoints, data.organicRepeatVisitBasisPoints };
        for (int i = 0; i < 3; i++) { Label(p, "Modificador", names[i], 0, 57 + i * 42, 370, 34, 21, Ink); Label(p, "Valor", Signed(values[i]), 400, 57 + i * 42, 230, 34, 25, values[i] < 0 ? new Color32(154, 76, 45, 255) : Green, TextAlignmentOptions.MidlineRight, true); }
        Para(p, "Explicación", "Son modificadores que el juego aplica al evaluar la actividad. No representan clientes garantizados ni ingresos monetarios atribuidos.", 0, 192, 630, 70, 19);
        Label(p, "Nota", Known ? "Las campañas se contratan en Marketing." : "Un efecto de demanda no acredita opiniones ni satisfacción contrastada.", 0, 264, 630, 30, 16, GoldInk);
        FinishInfo(p);
    }
    void ShowHabituals()
    {
        var p = Info("Relación con clientes habituales", 335);
        Label(p, "Grupos", data.recurrentCohortCount + " grupos de habituales", 0, 0, 630, 49, 30, Ink, bold: true);
        Label(p, "Potencial", "Potencial orgánico de repetición: " + Signed(data.organicRepeatVisitBasisPoints), 0, 63, 630, 35, 22, GoldInk);
        Para(p, "Explicación", "Grupos agregados con patrones de relación compartidos. No equivalen a un número de clientes individuales identificados ni garantizan comensales.", 0, 112, 630, 86, 21, Ink);
        FinishInfo(p);
    }
    void ShowReviewHelp()
    {
        var p = Info("Cómo se generan las opiniones", 410);
        Label(p, "Subtítulo", "Opiniones derivadas de visitas del juego", 0, 0, 630, 39, 25, Ink, bold: true);
        Para(p, "Formato", "Cada reseña combina el día, sus estrellas y una frase breve sobre el aspecto destacado o criticado. No hay textos libres, nombres ni perfiles de clientes reales.", 0, 53, 630, 87, 21, Ink);
        Label(p, "Colección", data.reviewCount + " opiniones conservadas · hasta 8 recientes en esta vista", 0, 155, 630, 33, 21, GoldInk);
        Para(p, "Límite", "La colección es acotada: hasta 128 reseñas y 256 experiencias recientes. No es un archivo histórico completo.", 0, 202, 630, 67, 19);
        Label(p, "Lectura", "Consulta de solo lectura. Las opiniones no se responden ni editan aquí.", 0, 270, 630, 28, 16, GoldInk);
        FinishInfo(p);
    }
    static string Score(int n) => (n / 100m).ToString("0.0", BistroBuilderInterfaceLanguage.Culture);
    static string Signed(int n) => (n > 0 ? "+" : n < 0 ? "−" : "") + (Math.Abs(n) / 100m).ToString("0.##", BistroBuilderInterfaceLanguage.Culture) + " %";
    static string Band(BistroBuilderCustomerSatisfactionBand b) => b switch { BistroBuilderCustomerSatisfactionBand.VeryBad => "Muy mala", BistroBuilderCustomerSatisfactionBand.Bad => "Mala", BistroBuilderCustomerSatisfactionBand.Neutral => "Correcta", BistroBuilderCustomerSatisfactionBand.Good => "Buena", BistroBuilderCustomerSatisfactionBand.Excellent => "Excelente", _ => "Sin datos" };
    static string ReviewLabel(string key)
    {
        string aspect = key != null && key.Contains(".") ? key.Substring(key.IndexOf('.') + 1) : "";
        string label = aspect switch { "service" => "servicio", "waiting" => "tiempos de espera", "food" => "comida", "value" => "relación calidad/precio", "ambience" => "ambiente", _ => "experiencia general" };
        return key != null && key.StartsWith("negative.", StringComparison.Ordinal) ? "Crítica sobre " + label : "Destaca " + label;
    }
}
