using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BistroBuilder.CameraSystem;

[DisallowMultipleComponent]
public sealed partial class BistroBuilderOpcionesView : MonoBehaviour
{
    BistroBuilderOptionsScreen owner;
    BistroBuilderProfessionalCameraController cameraController;
    RestaurantEditInteractionController editController;
    bool cameraBefore, editBefore, gated, dirty, busyModal;
    Canvas canvas;
    RectTransform surface, body, modal, progressFill;
    CanvasGroup bodyGroup;
    TMP_FontAsset font;
    TMP_Text progressLabel, progressStatus;
    Texture2D decoration, titleArt;
    Vector2 size;
    float sx, sy, unit;
    string feedback = "Los ajustes se conservan automáticamente.";
    static readonly string[] Categories = { "Partida", "Audio", "Vídeo", "Jugabilidad", "Interfaz", "Controles", "Accesibilidad", "Idioma", "Créditos / Legal" };
    static readonly string[] Glyphs = { "opt-save", "opt-audio", "opt-video", "opt-game", "opt-interface", "opt-controls", "opt-access", "opt-language", "opt-legal" };
    public bool IsOpen => surface != null && surface.gameObject.activeSelf;

    public void Configure(BistroBuilderOptionsScreen controller)
    {
        owner = controller; canvas = GetComponentInParent<Canvas>().rootCanvas;
        cameraController = FindFirstObjectByType<BistroBuilderProfessionalCameraController>();
        editController = FindFirstObjectByType<RestaurantEditInteractionController>();
        font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable"));
        font.name = "Opciones Roboto Condensed"; font.boldStyle = .4f; font.boldSpacing = 0; font.fallbackFontAssetTable = new() { BistroBuilderTypography.Body };
        decoration = Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");
        titleArt = Resources.Load<Texture2D>("BistroBuilder/UI/Opciones/opciones-title");
        surface = new GameObject("Contenido Opciones aprobado", typeof(RectTransform), typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(transform, false); Stretch(surface); surface.gameObject.SetActive(false);
    }
    void OnDestroy() { RestoreGate(); if (font != null) Destroy(font); }
    public void Invalidate() => dirty = true;
    public void Open()
    {
        surface.gameObject.SetActive(true);
        if (!gated)
        {
            if (cameraController != null) { cameraBefore = cameraController.enabled; cameraController.enabled = false; }
            if (editController != null) { editBefore = editController.enabled; editController.enabled = false; }
            gated = true;
        }
        Layout(); Draw(); dirty = true;
    }
    public void Close() { DismissModal(); surface.gameObject.SetActive(false); RestoreGate(); }
    void RestoreGate() { if (!gated) return; if (cameraController != null) cameraController.enabled = cameraBefore; if (editController != null) editController.enabled = editBefore; gated = false; }
    void Layout()
    {
        var rect = (RectTransform)transform; float scale = Mathf.Max(.01f, canvas.scaleFactor);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new(0, BistroBuilderHudAppearance.FooterHeight / scale); rect.offsetMax = new(0, -BistroBuilderHudAppearance.HeaderHeight / scale);
        size = rect.rect.size; if (size.x < 1 || size.y < 1) size = new Vector2(Screen.width / scale, (Screen.height - BistroBuilderHudAppearance.HeaderHeight - BistroBuilderHudAppearance.FooterHeight) / scale);
        sx = size.x / 1280; sy = size.y / 564; unit = Mathf.Min(sx, sy);
    }
    void LateUpdate()
    {
        if (!IsOpen) return;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { if (modal != null) RequestDismiss(); else owner.Close(); return; }
        if (Keyboard.current?.tabKey.wasPressedThisFrame == true) MoveFocus(Keyboard.current.shiftKey.isPressed ? -1 : 1);
        var before = size; Layout();
        if ((before - size).sqrMagnitude > .25f)
        {
            // Never dismiss a pending destructive confirmation merely because the window changed.
            dirty = true;
            if (modal != null) { CenterModal(); if (busyModal) UpdateProgress(); return; }
        }
        if (owner.IsBusy) { if (!busyModal) ShowBusy(); UpdateProgress(); }
        if (!dirty || modal != null) return;
        var selectedObject=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
        string focus=selectedObject!=null?selectedObject.name:null;
        bool restore=selectedObject!=null&&selectedObject.transform.IsChildOf(transform);
        dirty = false; Draw();
        if (restore) { var selectable = body.GetComponentsInChildren<Selectable>().FirstOrDefault(s => s.name == focus && s.IsInteractable()); if (selectable != null) EventSystem.current.SetSelectedGameObject(selectable.gameObject); }
    }
    void MoveFocus(int direction)
    {
        if (owner.IsBusy) return;
        var list = (modal != null ? modal : body).GetComponentsInChildren<Selectable>().Where(s => s.IsInteractable() && s.gameObject.activeInHierarchy).ToArray();
        if (list.Length == 0) return;
        BistroBuilderOptionsFocusOutline.KeyboardNavigation=true;
        int index = Array.FindIndex(list, s => s.gameObject == EventSystem.current?.currentSelectedGameObject);
        EventSystem.current?.SetSelectedGameObject(list[(index + direction + list.Length) % list.Length].gameObject);
    }
    string ClockState => owner.Clock == null ? "Reloj no disponible" : !owner.Clock.IsEffectivelyPaused ? "Simulación en marcha" : owner.Clock.IsPaused ? "Pausa del jugador" : owner.PauseOptions ? "Partida en pausa" : "Otra pausa activa";
    void Draw()
    {
        Clear(surface); body = Box(surface, "SettingsContent", 0, 0, 1280, 564, 0, new Color32(49, 44, 37, 255), new Color32(41, 39, 35, 255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget = true; bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
        Sidebar();
        Label(body, "Título", owner.Page < 0 ? "Menú de pausa" : Categories[owner.Page], 260, 16, 700, 42, 26, Ivory, bold: true);
        Label(body, "Estado del tiempo", ClockState, 862, 24, 241, 29, 15, Ivory, TextAlignmentOptions.MidlineRight);
        Button(body, "OptionsClose", "Continuar · Esc", 1114, 24, 145, 29, owner.Close, textSize: 15, enabled: !owner.IsBusy);
        switch (owner.Page) { case -1: DrawPause(); break; case 0: DrawGame(); break; case 1: DrawAudio(); break; case 2: DrawVideo(); break; case 3: DrawGameplay(); break; case 4: DrawMotion(false); break; case 5: DrawControls(); break; case 6: DrawMotion(true); break; case 7: DrawLanguage(); break; case 8: DrawCredits(); break; }
        Label(body, "Estado", feedback, 265, 535, 730, 24, 14, Ivory);
        Button(body, "Salir del juego", "Salir del juego", 1042, 525, 217, 35,
            owner.ConfirmExit, ButtonStyle.Danger, enabled: !owner.IsBusy, textSize: 17);
    }
    void Sidebar()
    {
        const float railHeight = 564, firstRow = 84, rowStep = 43, rowHeight = 39;
        var graphite = new Color32(49, 43, 35, 255);
        var rail = Box(body, "Lateral", 0, 0, 240, railHeight, 0, graphite, graphite);
        Box(rail, "Separador", 239, 0, 1, railHeight, 0, Edge, Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0)
            Art(rail, "Opciones", titleArt, new Rect(0, 0, 1, 1), 21, 8, 217, 67);
        else
            Label(rail, "Opciones", "Opciones", 21, 8, 208, 67, 33, Ivory, overrideFont: BistroBuilderTypography.Title);
        float artTop = firstRow + (Categories.Length - 1) * rowStep + rowHeight + 12;
        float artHeight = railHeight - artTop;
        if (decoration != null && artHeight >= 40)
        {
            const float tileWidth = 92f / 489, tileHeight = 101f / 241;
            float visibleHeight = Mathf.Min(tileHeight, tileWidth * decoration.width / decoration.height * artHeight / 239);
            float cropBottom = (tileHeight - visibleHeight) * .42f;
            Art(rail, "Planta y luz", decoration, new Rect(0, cropBottom, tileWidth, visibleHeight),
                0, artTop, 239, artHeight).color = new Color(1, 1, 1, .58f);
            var clear = (Color)graphite;
            clear.a = 0;
            Box(rail, "Degradado", 0, artTop, 239, 28, 0, graphite, clear);
        }
        for (int i = 0; i < Categories.Length; i++)
        {
            int index = i;
            var b = Button(rail, "OptionsCategory" + i, "", 10, firstRow + i * rowStep, 228, rowHeight, () => owner.ShowPage(index), i == owner.Page ? ButtonStyle.Selected : ButtonStyle.Rail);
            Icon(b, Glyphs[i], 17, 9, 21, Ivory); Label(b, "Nombre", Categories[i], 52, 0, 167, rowHeight, 19, Ivory);
        }
    }
    RectTransform Tray(string title, float x, float y, float w, float h, string glyph)
    {
        var r = Box(body, title, x, y, w, h, 14, Stone, Coal, Edge); Icon(r, glyph, 15, 13, 20, Ivory); Label(r, "Cabecera", title, 44, 0, w - 59, 43, 19, Ivory, bold: true);
        return Box(r, "Marfil", 1, 43, w - 2, h - 45, 12, Cream, Paper, Ivory);
    }
    void Para(RectTransform p, string name, string text, float x, float y, float w, float h, float fs = 17, Color? color = null, bool bold = false)
    { var t = Label(p, name, text, x, y, w, h, fs, color ?? GoldInk, bold: bold); t.textWrappingMode = TextWrappingModes.Normal; }
    void Line(RectTransform p, float y, float w) => Box(p, "Separador", 20, y, w - 40, .6f, 0, new Color(.6f, .45f, .25f, .25f), new Color(.6f, .45f, .25f, .25f));
    void Note(RectTransform p, string text, float y, float w, float h = 71)
    { var n = Box(p, "Información", 20, y, w - 40, h, 6, new Color32(238, 224, 200, 255), Paper, Brass); Para(n, "Texto", text, 14, 10, w - 68, h - 20, 16); }
    void Fact(RectTransform p, string label, string value, float y, float w)
    { Label(p, "Etiqueta", label, 20, y, w * .48f, 29, 16, GoldInk); Label(p, "Valor", value, w * .49f, y, w * .51f - 22, 29, 17, Ink, TextAlignmentOptions.MidlineRight, true); }
    void Switch(RectTransform p, string key, bool value, float x, float y, float w)
    {
        var b = Button(p, "Ajuste " + key, "", x, y, w, 32, () => { owner.SetToggle(key, !value); feedback = "Preferencia actualizada."; }, ButtonStyle.Rail);
        Label(b, "Estado", value ? "Activado" : "Desactivado", 0, 0, w - 48, 32, 15, value ? Green : GoldInk, TextAlignmentOptions.MidlineRight);
        Box(b, "Pista", w - 39, 5, 39, 23, 12, value ? new Color32(153, 168, 104, 255) : new Color32(195, 182, 155, 255), value ? Green : new Color32(178, 164, 136, 255), Edge);
        Box(b, "Control", w - (value ? 20 : 36), 8, 17, 17, 9, Cream, Paper, Ivory);
    }
    void Selection(RectTransform p, string prefix, string[] names, int selected, float x, float y, float width, Action<int> action)
    { float w = (width - (names.Length - 1) * 5) / names.Length; for (int i = 0; i < names.Length; i++) { int n = i; Button(p, prefix + i, names[i], x + i * (w + 5), y, w, 39, () => action(n), selected == i ? ButtonStyle.Gold : ButtonStyle.Dark, textSize: 17); } }
    void DrawGame()
    {
        var p = Tray("Tu restaurante", 260, 71, 545, 276, "opt-save");
        Icon(p, "econ-overview", 22, 23, 44, GoldInk); Label(p, "Restaurante", owner.Restaurant, 92, 14, 428, 42, 28, Ink, overrideFont: BistroBuilderTypography.Title);
        Label(p, "Día", string.Format(BistroBuilderInterfaceLanguage.Text("Día {0}"), owner.Day), 93, 57, 420, 26, 16, GoldInk);
        Button(p, "Guardar partida", "Guardar partida", 21, 95, 245, 43, () => owner.RequestSlots(true), ButtonStyle.Gold, owner.Saves != null);
        Button(p, "Cargar partida", "Cargar partida", 277, 95, 245, 43, () => owner.RequestSlots(false), ButtonStyle.Paper, owner.Saves != null);
        Line(p, 152, 543);
        var manual = owner.Slots.Where(s => s.SlotIndex != 999).ToList(); var latest = manual.OrderByDescending(s => s.CreatedUtc, StringComparer.Ordinal).FirstOrDefault();
        Fact(p, "Último guardado manual", !owner.SlotsKnown ? "Consultando…" : latest == null ? "Sin guardados" : Date(latest.CreatedUtc), 155, 543);
        Fact(p, "Guardados manuales", owner.SlotsKnown ? manual.Count.ToString() : "—", 178, 543);
        Fact(p, "Autoguardado disponible", owner.SlotsKnown ? owner.Slots.Any(s => s.SlotIndex == 999) ? "Sí · independiente" : "Todavía no" : "—", 201, 543);
        var a = Tray("Autoguardado", 820, 71, 440, 276, "calendar");
        Label(a, "Intervalo", "Cada cinco minutos reales", 21, 15, 267, 32, 20, Ink, bold: true); Switch(a, "Autosave", owner.Autosave, 277, 15, 139);
        Note(a, "Se suspende al abrir Opciones, durante la apertura o si ya se está guardando o cargando.", 66, 438, 71);
        Para(a, "Independencia", "Ranura 999 · independiente de las manuales.\nEl intervalo es real; no se mide por días.", 21, 143, 394, 52, 16);
        if (owner.Slots.Any(s => s.SlotIndex == 999)) { var b = Button(a, "Ver autoguardado", "Ver autoguardado →", 20, 203, 181, 27, () => owner.RequestSlots(false, true), ButtonStyle.Rail, textSize: 16); b.GetComponentInChildren<TMP_Text>().color = GoldInk; }
        var d = Tray("Menú de pausa", 260, 362, 545, 105, "opt-access");
        Button(d, "Abrir menú de pausa", "Abrir menú de pausa", 20, 12, 504, 35,
            () => owner.ShowPage(-1), ButtonStyle.Paper, textSize: 16);
    }
    void DrawAudio()
    {
        var p = Tray("Volumen general", 260, 71, 650, 362, "opt-audio");
        Label(p, "Maestro", "Todos los sonidos del juego", 21, 18, 510, 32, 21, Ink, bold: true); Label(p, "Aplicación", "Cambio inmediato · un único volumen maestro", 21, 51, 595, 26, 16, GoldInk);
        var value = Label(p, "Volumen actual", Mathf.RoundToInt(owner.Volume * 100) + " %", 21, 98, 401, 57, 43, Ink, overrideFont: BistroBuilderTypography.Title);
        var status = Label(p, "Estado de audio", owner.Volume == 0 ? "En silencio" : "Volumen activo", 435, 115, 190, 28, 16, GoldInk, TextAlignmentOptions.MidlineRight);
        var sliderRect = Place(p, "Volumen general", 24, 184, 598, 28); var hit=sliderRect.gameObject.AddComponent<Image>(); hit.color=Color.clear; hit.raycastTarget=true; var slider = sliderRect.gameObject.AddComponent<Slider>();
        var track = Box(sliderRect, "Pista", 0, 10, 598, 7, 4, new Color32(208, 188, 153, 255), Paper, Brass);
        var handle = Box(sliderRect, "Control", 0, 1, 23, 23, 12, GoldTop, GoldBottom, GoldInk);
        track.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true; handle.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;
        slider.targetGraphic = handle.GetComponent<BistroBuilderPersonalSurface>(); slider.handleRect = handle; slider.minValue = 0; slider.maxValue = 1;
        handle.pivot=new Vector2(.5f,.5f); handle.anchoredPosition=Vector2.zero; handle.sizeDelta=new Vector2(23*sx,-5*sy);
        slider.SetValueWithoutNotify(owner.Volume); sliderRect.gameObject.AddComponent<BistroBuilderOptionsFocusOutline>();
        slider.onValueChanged.AddListener(v => { owner.SetVolume(v); value.text = Mathf.RoundToInt(v * 100) + " %"; status.text = BistroBuilderInterfaceLanguage.Text(v == 0 ? "En silencio" : "Volumen activo"); });
        Label(p, "Silencio", "Silencio · 0 %", 23, 222, 290, 24, 14, GoldInk); Label(p, "Máximo", "100 %", 434, 222, 188, 24, 14, GoldInk, TextAlignmentOptions.MidlineRight);
        Line(p, 259, 648); Para(p, "Teclado", "Arrastra el deslizador o selecciónalo con Tab y usa las flechas.", 21, 275, 606, 42, 16);
        var a = Tray("Un control, todo el sonido", 925, 71, 335, 265, "opt-audio"); Para(a, "Alcance", "Un volumen maestro para el sonido del juego.\n\nAl 0 % queda en silencio; súbelo de nuevo para escucharlo.", 21, 20, 291, 130, 19, Ink); Note(a, "El dispositivo y el volumen de Windows se gestionan en el sistema operativo.", 157, 333, 62);
    }
    void DrawVideo()
    {
        var p = Tray("Pantalla y rendimiento", 260, 71, 650, 454, "opt-video");
        Label(p, "Pantalla", "Modo de pantalla", 21, 15, 600, 31, 21, Ink, bold: true); Label(p, "Descripción", "Elige cómo se presenta el juego en tu monitor.", 21, 47, 600, 26, 16, GoldInk);
        Selection(p, "Pantalla ", new[] { "Completa sin bordes", "Ventana" }, Screen.fullScreenMode == FullScreenMode.FullScreenWindow ? 0 : 1, 21, 82, 376, i => owner.SetFullscreen(i == 0));
        Line(p, 134, 648); Label(p, "VSync", "Sincronización vertical", 21, 145, 422, 31, 21, Ink, bold: true); Label(p, "Descripción", "Sincroniza la presentación con la frecuencia del monitor.", 21, 178, 470, 26, 16, GoldInk); Switch(p, "VSync", QualitySettings.vSyncCount > 0, 478, 157, 146);
        Line(p, 217, 648); Label(p, "FPS", "Límite solicitado de FPS", 21, 228, 600, 31, 21, Ink, bold: true); Label(p, "Descripción", "El rendimiento efectivo depende del equipo y del modo de juego.", 21, 259, 605, 26, 16, GoldInk);
        Selection(p, "FPS ", new[] { "30 FPS", "60 FPS", "120 FPS" }, owner.RequestedFps == 30 ? 0 : owner.RequestedFps == 60 ? 1 : 2, 21, 294, 287, i => owner.SetFps(new[] { 30, 60, 120 }[i]));
        Note(p, QualitySettings.vSyncCount > 0 ? "Con VSync activado, el monitor puede determinar los FPS efectivos aunque elijas otro límite." : "El límite elegido es una solicitud. Otros límites internos pueden seguir aplicándose.", 345, 648, 61);
        var a = Tray("Configuración actual", 925, 71, 335, 188, "opt-video"); Fact(a, "Pantalla", Screen.fullScreenMode == FullScreenMode.FullScreenWindow ? "Completa sin bordes" : "Ventana", 17, 333); Line(a, 56, 333); Fact(a, "VSync", QualitySettings.vSyncCount > 0 ? "Activado" : "Desactivado", 65, 333); Line(a, 104, 333); Fact(a, "Límite solicitado", owner.RequestedFps + " FPS", 113, 333);
        var b = Tray("Cambios directos", 925, 274, 335, 190, "opt-interface"); Para(b, "Ayuda", "Las selecciones quedan identificadas y se conservan para este equipo.\n\nNo se garantiza una frecuencia de fotogramas concreta.", 21, 18, 291, 119, 18);
    }
    void DrawGameplay()
    {
        var p = Tray("Ritmo del juego", 260, 71, 650, 350, "opt-game");
        Label(p, "Pausa", "Pausar al abrir Opciones", 21, 16, 425, 31, 21, Ink, bold: true); Para(p, "Alcance", "Al cerrar se libera esta pausa, respetando las que mantengan otros sistemas.", 21, 50, 430, 43, 16); Switch(p, "PauseOptions", owner.PauseOptions, 478, 30, 146);
        Line(p, 103, 648); Label(p, "Velocidad", "Velocidad de simulación", 21, 116, 601, 31, 21, Ink, bold: true); Label(p, "Alcance", "Es la misma velocidad que seleccionas en la barra inferior.", 21, 149, 601, 26, 16, GoldInk);
        int selected = Mathf.RoundToInt(owner.Clock != null ? owner.Clock.SpeedMultiplier : 1) - 1;
        Selection(p, "Velocidad ", new[] { "×1", "×2", "×3" }, selected, 21, 184, 181, i => owner.SetSpeed(i + 1));
        Note(p, "Elegir una velocidad no elimina una pausa. El multiplicador se guarda con la partida.", 244, 648, 61);
        var a = Tray("Estado del tiempo", 925, 71, 335, 338, "calendar"); Label(a, "Tiempo", ClockState, 21, 17, 291, 34, 22, Ink, bold: true);
        Fact(a, "Velocidad", "×" + (owner.Clock != null ? owner.Clock.SpeedMultiplier.ToString("0") : "—"), 77, 333);
        Line(a, 115, 333); Fact(a, "Pausa de Opciones", owner.PauseOptions ? "Activa" : "Desactivada", 129, 333);
        Line(a, 167, 333); Fact(a, "Pausa del jugador", owner.Clock != null && owner.Clock.IsPaused ? "Activa" : "Sin activar", 181, 333);
        Para(a, "Independencia", "Cerrar Opciones libera su bloqueo, sin forzar la reanudación de otros sistemas.", 21, 226, 291, 65, 17);
    }
    void DrawMotion(bool accessibility)
    {
        var p = Tray(accessibility ? "Comodidad visual" : "Movimiento de la interfaz", 260, 71, 650, 249, accessibility ? "opt-access" : "opt-interface");
        Label(p, "Movimiento", "Movimiento reducido", 21, 15, 436, 31, 21, Ink, bold: true); Para(p, "Alcance", "Reduce los movimientos y cambios de escala decorativos de botones e iconos.", 21, 50, 430, 43, 16); Switch(p, "ReducedMotion", BistroBuilderOptionsScreen.ReducedMotion, 478, 28, 146);
        Note(p, "Este ajuste se comparte entre Interfaz y Accesibilidad.", 108, 648, 58);
        Label(p, "Permanencia", "La selección, el foco y los avisos siguen siendo visibles sin animación.", 21, 174, 606, 27, 16, GoldInk);
        var scale = Tray("Texto de las barras", 260, 337, 650, 162, "opt-interface");
        Label(scale,"Alcance","Tamaño del texto de las barras",21,14,606,29,19,Ink);
        for(int i=0;i<3;i++){int percent=new[]{100,125,150}[i];Button(scale,"BarTextScale"+percent,percent+" %",21+i*106,56,99,36,()=>owner.SetBarTextScale(percent),Mathf.Abs(BistroBuilderHudAppearance.TextScale-percent/100f)<.001f?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);}
        var a = Tray(accessibility ? "Información visible" : "El mismo sistema visual", 925, 71, 335, 305, "opt-interface");
        Para(a, "Estados", "Los estados combinan texto, iconos y contraste. El movimiento no es la única señal.", 21, 18, 291, 69, 19);
        var sample=Box(a,"Selección visible",21,106,129,26,5,GoldTop,Paper,Brass);Label(sample,"Texto","✓ Seleccionado",5,0,119,26,14,GoldInk,TextAlignmentOptions.Center);
        var focusSample=Box(a,"Muestra de foco",21,148,235,30,5,Cream,Paper,new Color32(111,144,172,255));Label(focusSample,"Foco","Foco azul de teclado",5,0,225,30,17,Ink,TextAlignmentOptions.Center);
        Para(a, "Teclado", "Tab y Mayús + Tab recorren controles. Intro activa botones y Esc vuelve.", 21, 192, 291, 64, 17);
    }
    void DrawControls()
    {
        var p = Tray("Modo Juego", 260, 71, 545, 435, "opt-controls");
        string[] names = { "Seleccionar", "Acercar / alejar", "Desplazar cámara", "Girar cámara" }; string[] keys = { "Clic izquierdo", "Rueda", "Central + arrastrar", "Derecho + arrastrar" };
        for (int i = 0; i < 4; i++) { Fact(p, names[i], keys[i], 17 + i * 43, 543); Line(p, 53 + i * 43, 543); }
        Label(p, "Edición", "Modo Edición", 21, 204, 501, 32, 21, Ink, bold: true);
        Fact(p, "Seleccionar / colocar", "Clic izquierdo", 245, 543); Para(p, "Herramienta", "Con la herramienta y el modo adecuados.", 21, 274, 501, 28, 15);
        Fact(p, "Mover un elemento", "Clic + arrastrar", 312, 543); Para(p, "Herramienta", "Cuando la herramienta lo permita.", 21, 341, 501, 28, 15);
        var a = Tray("Navegación de interfaz", 820, 71, 440, 340, "opt-controls");
        string[] controls = { "Siguiente control", "Control anterior", "Activar botón", "Cerrar Opciones" }; string[] bindings = { "Tab", "Mayús + Tab", "Intro", "Esc" };
        for (int i = 0; i < 4; i++) { Fact(a, controls[i], bindings[i], 17 + i * 42, 438); Line(a, 52 + i * 42, 438); }
        Note(a, "Guía informativa. La herramienta activa concreta las acciones disponibles en cada modo.", 203, 438, 79);
    }
    void DrawLanguage()
    {
        var p = Tray("Idioma de la interfaz", 260, 71, 650, 388, "opt-language");
        Para(p, "Elección", "Elige el idioma de la interfaz del juego.", 21, 13, 606, 34, 18);
        string[] names = { "Español", "English", "Français", "Deutsch" };
        string[] codes = { "ES", "EN", "FR", "DE" };
        int current = BistroBuilderInterfaceLanguage.Selected;
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            bool selected = i == current;
            var button = Button(p, "OptionsLanguage" + i, "", 21, 54 + i * 58, 606, 49,
                () => owner.SetLanguage(index), selected ? ButtonStyle.SelectedPaper : ButtonStyle.Paper);
            var mark = Box(button, "Código", 11, 8, 43, 33, 5, selected ? GoldTop : Cream, Paper, Brass);
            Label(mark, "Código", codes[i], 0, 0, 43, 33, 15, GoldInk, TextAlignmentOptions.Center, true);
            Label(button, "Idioma", names[i], 69, 0, 318, 49, 23, Ink, overrideFont: BistroBuilderTypography.Title);
            if (selected) Label(button, "Activo", "Idioma activo", 389, 0, 167, 49, 17, Green,
                TextAlignmentOptions.MidlineRight, true);
            Label(button, "Marca", selected ? "✓" : "›", 561, 0, 32, 49, 20,
                selected ? Green : GoldInk, TextAlignmentOptions.Center);
        }
        Label(p, "Preferencia", "Se guarda para este equipo.", 21, 293, 606, 27, 16, GoldInk);
        var scope = Tray("Textos del juego", 925, 71, 335, 214, "opt-interface");
        Para(scope, "Alcance", "Inicio, modo Edición, catálogo y pantallas de gestión.\n\nTus nombres y partidas conservan su contenido.",
            21, 18, 291, 136, 18);
    }
    void DrawCredits()
    {
        var p = Tray("Bistro Builder", 260, 71, 650, 443, "opt-legal"); var scroll = Scroll(p, "Créditos y licencias", 2, 2, 644, 393, 589);
        Label(scroll, "Nombre", "Bistro Builder", 21, 10, 600, 49, 31, Ink, overrideFont: BistroBuilderTypography.Title);
        Label(scroll, "Descripción", "Diseña, gestiona y haz crecer tu restaurante.", 21, 65, 600, 29, 19, GoldInk);
        Label(scroll, "Versión instalada", string.Format(BistroBuilderInterfaceLanguage.Text("Versión {0}"), Application.version), 21, 102, 600, 28, 16, GoldInk);
        string[] titles = { "Unity", "Roboto Condensed", "Inter", "Fraunces", "Lucide / Feather", "Iconos de Opciones" };
        string[] captions = { "Motor del videojuego", "The Roboto Project Authors · OFL 1.1", "The Inter Project Authors · OFL 1.1", "The Fraunces Project Authors · OFL 1.1", "Iconografía base · ISC / MIT", "Trazos locales para Bistro Builder" };
        for (int i = 0; i < titles.Length; i++) { int index = i; float y = 151 + i * 70; Label(scroll, "Recurso", titles[i], 21, y, 400, 29, 21, Ink, bold: true); Label(scroll, "Atribución", captions[i], 21, y + 29, 400, 27, 15, GoldInk); if (i > 0 && i < 5) Button(scroll, "Licencia " + i, "Ver licencia", 475, y + 13, 141, 32, () => ShowLicense(index), ButtonStyle.Paper, textSize: 16); Line(scroll, y + 64, 644); }
        var a = Tray("Créditos y documentación", 925, 71, 335, 337, "opt-legal"); Label(a, "Referencia", "Referencia tipográfica", 21, 16, 291, 31, 21, Ink, bold: true); Para(a, "Recoleta", "Recoleta Regular DEMO — Latinotype aparece en el material heredado del proyecto.\n\nLa autorización comercial de ese recurso no está acreditada por esta pantalla.", 21, 58, 291, 151, 18); Note(a, "Las licencias incluidas se consultan sin conexión.", 226, 333, 62);
    }
    void DrawPause()
    {
        var p = Tray("Tu restaurante, a tu manera", 260, 71, 545, 381, "econ-overview"); Label(p, "Restaurante", owner.Restaurant, 21, 16, 499, 49, 29, Ink, overrideFont: BistroBuilderTypography.Title);
        Button(p, "Continuar jugando", "Continuar jugando", 21, 89, 499, 43, owner.Close, ButtonStyle.Gold); Button(p, "Cargar desde pausa", "Cargar partida", 21, 147, 499, 43, () => owner.RequestSlots(false), ButtonStyle.Paper);
        Button(p, "Opciones desde pausa", "Opciones", 21, 205, 499, 43, () => owner.ShowPage(0), ButtonStyle.Paper);
        var a = Tray("Volver a tu partida", 820, 71, 440, 218, "opt-game"); Para(a, "Pausa", "Continúa cuando quieras. Este menú se muestra dentro de Opciones y conserva la partida actual.\n\nLa salida siempre requiere confirmación.", 21, 20, 396, 150, 21);
    }
    public void ShowSlotLoading() { var p = Dialog("Consultar partidas", 700, 240); Para(p, "Buscando", "Consultando partidas guardadas…", 24, 70, 652, 64, 24, Ink); }
    public void ShowSlots(bool save, bool onlyAutosave)
    {
        var card = Dialog(save ? "Elige dónde guardar" : onlyAutosave ? "Autoguardado independiente" : "Elige una partida", 790, 480);
        var slots = owner.Slots.Where(s => save ? s.SlotIndex != 999 : !onlyAutosave || s.SlotIndex == 999).OrderBy(s => s.SlotIndex).ToList();
        var scroll = Scroll(card, "Partidas disponibles", 22, 62, 746, 298, Math.Max(298, slots.Count * 92));
        if (slots.Count == 0) { Label(scroll, "Vacío", save ? "Tu primer guardado" : "Todavía no hay partidas guardadas", 15, 53, 705, 47, 29, Ink); Para(scroll, "Ayuda", save ? "Crea una ranura nueva para conservar tu restaurante." : "Podrás volver aquí después de guardar tu restaurante.", 15, 124, 705, 63, 21); }
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i]; var r = Box(scroll, "Ranura " + slot.SlotIndex, 2, i * 92, 735, 84, 7, slot.SlotIndex == 999 ? new Color32(232, 231, 212, 255) : Cream, Paper, Brass);
            Label(r, "Nombre de guardado", slot.SlotDisplayName, 15, 8, 526, 30, 23, Ink, bold: true); Label(r, "Fecha", (slot.SlotIndex == 999 ? "Autoguardado · " : "") + string.Format(BistroBuilderInterfaceLanguage.Text("Ranura {0}"), slot.SlotIndex) + " · " + Date(slot.CreatedUtc), 15, 44, 526, 28, 17, GoldInk);
            Button(r, (save ? "Sobrescribir " : "Cargar ") + slot.SlotIndex, save ? "Sobrescribir" : "Cargar", 558, 24, 158, 36, () => owner.RequestExisting(slot, save), save ? ButtonStyle.Paper : ButtonStyle.Gold);
        }
        if (save) { int free = owner.FirstFreeSlot(); Button(card, "Crear nuevo guardado", "Crear nuevo guardado", 23, 379, 343, 36, () => owner.RequestNewSave(free), ButtonStyle.Gold, free > 0); }
        Label(card, "Regla", save ? "Las ranuras manuales nunca utilizan la 999." : "Cargar reemplaza el progreso actual sin guardar.", 23, save ? 430 : 379, save ? 550 : 600, 28, 17, GoldInk);
        Button(card, "Volver de ranuras", "Volver", 617, 428, 148, 33, RequestDismiss, ButtonStyle.Paper);
    }
    public void ShowConfirmation(BistroBuilderSaveSlotSummary slot, bool save, Action accept)
    {
        var p = Dialog(save ? "¿Sobrescribir esta partida?" : "¿Cargar esta partida?", 730, 335);
        Label(p, "Partida", slot.SlotDisplayName, 24, 63, 680, 43, 28, Ink, bold: true); Label(p, "Identificación", string.Format(BistroBuilderInterfaceLanguage.Text("Ranura {0}"), slot.SlotIndex) + " · " + Date(slot.CreatedUtc), 24, 109, 680, 31, 19, GoldInk);
        Para(p, "Advertencia", save ? "El guardado de esta ranura será reemplazado por el estado actual del restaurante." : "Los cambios sin guardar de la partida actual se perderán.", 24, 165, 680, 81, 22, new Color32(143, 84, 47, 255));
        Button(p, "Volver confirmación", "Volver", 342, 278, 142, 36, () => owner.RequestSlots(save), ButtonStyle.Paper);
        Button(p, "Confirmar partida", save ? "Sobrescribir ranura " + slot.SlotIndex : "Cargar partida", 497, 278, 208, 36, accept, save ? ButtonStyle.Danger : ButtonStyle.Gold);
    }
    public void ShowBusy()
    {
        if (!IsOpen || busyModal && modal != null) return;
        var p = Dialog("Operación en curso", 620, 282); busyModal = true;
        Label(p, "Proceso", "Conservando tu progreso", 25, 69, 570, 45, 29, Ink, bold: true);
        var track = Box(p, "Progreso", 25, 139, 570, 8, 4, Paper, Paper, Brass); progressFill = Box(track, "Avance", 0, 0, 0, 8, 4, Brass, GoldBottom);
        progressLabel = Label(p, "Porcentaje", "", 25, 163, 570, 35, 24, GoldInk, TextAlignmentOptions.Center);
        progressStatus = Label(p, "Estado de la operación", "Comprobando la partida…", 25, 213, 570, 29, 18, GoldInk, TextAlignmentOptions.Center);
        var x = p.Find("Cerrar diálogo"); if (x != null) x.gameObject.SetActive(false); UpdateProgress();
    }
    void UpdateProgress()
    {
        if (!busyModal || progressLabel == null) return;
        bool active = owner.Saves != null && owner.Saves.IsBusy;
        float value = active ? Mathf.Clamp01(owner.Saves.CurrentProgress) : 0;
        var track=(RectTransform)progressFill.parent; progressFill.sizeDelta = new Vector2(track.rect.width * value, track.rect.height);
        progressLabel.text = active ? Mathf.RoundToInt(value * 100) + " %" : "";
        progressStatus.text = active ? owner.Saves.CurrentStatusMessage : "Comprobando la partida…";
    }
    public void ExternalOperationEnded() { if (busyModal) DismissModal(); Invalidate(); }
    public void ShowResult(BistroBuilderSaveOperationResult result)
    {
        var p = Dialog(result.Succeeded ? result.OperationKind == BistroBuilderSaveOperationKind.Load ? "Partida cargada" : "Partida guardada" : "La operación no ha terminado", 700, 290);
        Label(p, "Ranura", string.Format(BistroBuilderInterfaceLanguage.Text("Ranura {0}"), result.SlotIndex), 25, 64, 650, 41, 28, Ink, bold: true);
        Para(p, "Resultado", result.Message, 25, 119, 650, 83, 21);
        if (result.Succeeded && result.OperationKind == BistroBuilderSaveOperationKind.Load) Button(p, "Continuar tras carga", "Continuar jugando", 419, 230, 256, 36, owner.Close, ButtonStyle.Gold);
        else Button(p, "Aceptar resultado", "Entendido", 479, 230, 196, 36, RequestDismiss, ButtonStyle.Gold);
    }
    public void ShowError(string message)
    {
        var p = Dialog("No se pudo completar la solicitud", 700, 295); Para(p, "Error", message, 25, 67, 650, 128, 23, new Color32(143, 84, 47, 255));
        Button(p, "Volver del error", "Volver", 497, 235, 177, 36, RequestDismiss, ButtonStyle.Paper);
    }
    public void ShowExit(bool sinceLastSave, Action accept)
    {
        var p = Dialog("¿Quieres realmente salir del juego?", 750, sinceLastSave ? 305 : 216);
        if (sinceLastSave)
        {
            Para(p, "Recordatorio", "Guarda tu partida antes de salir si quieres conservar los últimos avances.",
                25, 68, 700, 50, 23, Ink, true);
            Para(p, "Advertencia", "Si sales sin guardar, perderás los avances desde el último guardado.",
                25, 135, 700, 63, 21, GoldInk);
            Button(p, "Guardar antes de salir", "Guardar partida", 25, 245, 220, 37,
                () => owner.RequestSlots(true), ButtonStyle.Gold, owner.Saves != null);
        }
        float y = sinceLastSave ? 245 : 151;
        Button(p, "Seguir jugando", "Seguir jugando", 258, y, 222, 37, RequestDismiss, ButtonStyle.Paper);
        Button(p, "Confirmar salida", sinceLastSave ? "Salir sin guardar" : "Salir del juego", 495, y, 230, 37,
            accept, ButtonStyle.Danger);
    }
    void ShowLicense(int index)
    {
        string[] names = { "", "Roboto Condensed", "Inter", "Fraunces", "Lucide / Feather" };
        string[] paths = { "", "Personal/RobotoCondensed-LICENSE", "Typography/Inter-LICENSE", "Typography/Fraunces-LICENSE", "Opciones/Lucide-LICENSE" };
        var asset = Resources.Load<TextAsset>("BistroBuilder/UI/" + paths[index]);
        if (asset == null) { ShowError("El texto de esta licencia no está disponible en la instalación."); return; }
        var p = Dialog("Licencia · " + names[index], 850, 490);
        var t = Label(p, "Licencia", asset.text, 0, 0, 776, 1000, 15, Ink); t.textWrappingMode = TextWrappingModes.Normal;
        float h = t.GetPreferredValues(asset.text, 776 * sx, 100000).y / sy + 20;
        var content = Scroll(p, "Texto legal", 25, 61, 800, 352, h); t.rectTransform.SetParent(content, false); t.rectTransform.anchoredPosition = new Vector2(10 * sx, 0); t.rectTransform.sizeDelta = new Vector2(776 * sx, h * sy);
        Button(p, "Volver a Créditos", "Volver a Créditos", 581, 436, 244, 34, RequestDismiss, ButtonStyle.Paper);
    }
    void RequestDismiss() { if (owner.IsBusy) return; owner.CancelUiRequest(); DismissModal(); Invalidate(); }
    public static string Date(string value) => DateTime.TryParse(value, out var parsed) ? parsed.ToLocalTime().ToString("g", BistroBuilderInterfaceLanguage.Culture) : BistroBuilderInterfaceLanguage.Text("Fecha no disponible");
}
