using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Presentation only. Artwork is clipped as UI geometry; original PNGs remain intact.</summary>
[DefaultExecutionOrder(12000), DisallowMultipleComponent]
public sealed class BistroBuilderAnimatedHud : MonoBehaviour
{
    const string Art = "BistroBuilder/UI/AnimatedHud/";
    BistroBuilderUiShell shell;
    GameClock clock;
    RestaurantEditModeService edit;
    BistroBuilderFinanceService finance;
    BistroBuilderClimateService climate;
    BistroBuilderCustomerExperienceTrackingService experience;
    BistroBuilderReputationService reputation;
    BistroBuilderGeneralGameStateService game;
    RestaurantServiceStateService serviceState;
    BistroBuilderEndOfDayPlayerScreen serviceScreen;
    BistroBuilderEndOfDayService endOfDay;
    BistroBuilderNewGameOpeningService opening;
    BistroBuilderTableSelectionController tableSelection;
    BistroBuilderAdvancedKitchenPlayerScreen kitchenScreen;
    Canvas canvas;
    RectTransform root, bottom, coin, gauge, weather, speed, needlePivot;
    CanvasGroup visibility, needleVisibility;
    TMP_Text balance, satisfaction, temperature, weatherLabel, clockLabel, restaurantName, serviceStatus;
    RectTransform serviceMenu,serviceChevron,serviceMenuSurface;
    Button serviceMenuButton,serviceClosureButton,serviceOpenButton,serviceMenuDismiss;
    TMP_Text serviceMenuHeading,serviceClosureLabel,serviceFeedback;
    Image weatherImage, weatherTransition;
    Image dialImage,hubImage;
    Image legacyBottomSurface;
    RectTransform speedMarker;
    int markerPart=-2;
    BistroBuilderHudButtonChrome serviceMenuChrome;
    BistroBuilderHudArtworkGraphic speedArt;
    readonly List<Sprite> sprites = new();
    readonly List<Button> controls = new();
    readonly List<RectTransform> separators = new();
    readonly List<RectTransform> actions = new();
    readonly List<BistroBuilderHudArtworkGraphic> speedPlates = new();
    readonly List<TMP_Text> speedPlateLabels = new();
    readonly Dictionary<string,Sprite> nativeSprites = new();
    Vector2 weatherHome,coinHome;
    int previousWeatherKind;
    Sprite[] weatherSprites;
    HudConfig config;
    float nextRead, needleAngle = 90, needleVelocity, targetAngle = 90, coinChanged = -100, weatherChanged = -100;
    float flashAt = -100;
    int weatherKind = -1, lastWidth, lastHeight;
    float layoutCanvasWidth;
    float layoutTextScale;
    long lastBalance;
    bool hasBalance, ready;
    BistroBuilderStaffPlayerScreen personal;
    BistroBuilderMenuPortfolioRuntimeView carta;
    BistroBuilderFinanceRuntimeView economia;
    BistroBuilderMarketingPlayerScreen marketing;
    BistroBuilderReputationPlayerScreen reputacion;
    BistroBuilderInventoryWarehouseRuntimeView inventory;
    BistroBuilderSupplierPlayerRuntimeView suppliers;
    BistroBuilderReservationPlayerScreen reservations;
    public float? SatisfactionPercent { get; private set; }
    public float NeedleAngle => needleAngle;
    public bool IsVisible => visibility != null && visibility.alpha > .99f;
    public bool HasClickGlow => speedArt != null && speedArt.Flash > .001f;
    public int WeatherKind => weatherKind;
    public int SpeedControlCount => controls.Count;
    public string DisplayedRestaurantName => restaurantName!=null?restaurantName.text:string.Empty;
    public bool IsServiceMenuOpen => serviceMenu!=null&&serviceMenu.gameObject.activeSelf;
    public int SelectedSpeedPart=>clock==null?-1:clock.IsEffectivelyPaused?0:Mathf.Clamp(Mathf.RoundToInt(clock.SpeedMultiplier),1,3);
    public bool HasSpeedSelectionMarker=>speedMarker!=null&&speedMarker.gameObject.activeSelf;
    public int VisibleSpeedMarkerPart=>markerPart;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var host = new GameObject("Animated HUD installer");
        host.AddComponent<BistroBuilderAnimatedHudInstaller>();
    }

    public void Initialize(BistroBuilderUiShell owner)
    {
        if (ready) return;
        shell = owner;
        bottom = FindRect(owner.transform, BistroBuilderUiShell.BottomBarName);
        legacyBottomSurface=bottom!=null?bottom.GetComponent<Image>():null;
        canvas = bottom != null ? bottom.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        config = JsonUtility.FromJson<HudConfig>(Resources.Load<TextAsset>(Art + "catalog").text);
        clock = FindFirstObjectByType<GameClock>();
        edit = FindFirstObjectByType<RestaurantEditModeService>();
        finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        climate = FindFirstObjectByType<BistroBuilderClimateService>();
        experience = FindFirstObjectByType<BistroBuilderCustomerExperienceTrackingService>();
        reputation = FindFirstObjectByType<BistroBuilderReputationService>();
        game = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        serviceState = FindFirstObjectByType<RestaurantServiceStateService>();
        serviceScreen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>(FindObjectsInactive.Include);
        endOfDay = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        opening = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        tableSelection = FindFirstObjectByType<BistroBuilderTableSelectionController>();
        kitchenScreen = FindFirstObjectByType<BistroBuilderAdvancedKitchenPlayerScreen>(FindObjectsInactive.Include);
        personal = FindFirstObjectByType<BistroBuilderStaffPlayerScreen>(FindObjectsInactive.Include);
        carta = FindFirstObjectByType<BistroBuilderMenuPortfolioRuntimeView>(FindObjectsInactive.Include);
        economia = FindFirstObjectByType<BistroBuilderFinanceRuntimeView>(FindObjectsInactive.Include);
        marketing = FindFirstObjectByType<BistroBuilderMarketingPlayerScreen>(FindObjectsInactive.Include);
        reputacion = FindFirstObjectByType<BistroBuilderReputationPlayerScreen>(FindObjectsInactive.Include);
        inventory = FindFirstObjectByType<BistroBuilderInventoryWarehouseRuntimeView>(FindObjectsInactive.Include);
        suppliers = FindFirstObjectByType<BistroBuilderSupplierPlayerRuntimeView>(FindObjectsInactive.Include);
        reservations = FindFirstObjectByType<BistroBuilderReservationPlayerScreen>(FindObjectsInactive.Include);
        root = Rect("AnimatedOperations", canvas.transform);
        root.gameObject.AddComponent<BistroBuilderUiThemeScope>().Configure(null);
        visibility = root.gameObject.AddComponent<CanvasGroup>();
        BistroBuilderHudSurface.Attach(root,true);
        for (int i = 0; i < 5; i++)
        {
            var separator = Rect("Divider" + i, root); Surface(separator, new Color32(122, 103, 68, 110)); separators.Add(separator);
        }
        coin = Picture("GoldCoins", root, LoadSprite("coins", config.coins)).rectTransform;
        balance = Text("CashValue", root, "—", 18, true);
        balance.enableAutoSizing=true;balance.fontSizeMin=15;balance.fontSizeMax=18;
        Caption("CashCaption", root, "CAJA");
        gauge = Rect("SatisfactionGauge", root);
        dialImage = Picture("Dial", gauge, null); Fill(dialImage.rectTransform);
        needlePivot = Rect("NeedlePivot", gauge);
        needleVisibility = needlePivot.gameObject.AddComponent<CanvasGroup>();
        needlePivot.anchorMin = needlePivot.anchorMax = new Vector2((config.needleCenter.x - config.gauge.x) / config.gauge.width,
            1 - (config.needleCenter.y - config.gauge.y) / config.gauge.height);
        needlePivot.sizeDelta = Vector2.zero;
        var needle = Picture("Needle",needlePivot,LoadSprite("Native/needle-filtered",config.gauge));
        needle.preserveAspect=false;
        needle.rectTransform.pivot = needlePivot.anchorMin; needle.rectTransform.anchoredPosition = Vector2.zero;
        // The original hub covers the base of the moving pointer, preserving the brushed gold cap.
        hubImage=Picture("Hub",gauge,null);Fill(hubImage.rectTransform);
        satisfaction = Text("SatisfactionValue", root, "—", 18, true);
        Caption("SatisfactionCaption", root, "SATISFACCIÓN");
        weatherSprites = new Sprite[5];
        int initialEdge=Screen.width<=1450?44:48;
        string[] names = { "weather-sun", "weather-partly", "weather-cloudy", "weather-rain", "weather-snow" };
        for (int i = 0; i < names.Length; i++) weatherSprites[i] = NativeSprite(names[i]+"-"+initialEdge);
        weatherImage = Picture("WeatherIcon", root, weatherSprites[0]); weather = weatherImage.rectTransform;
        weatherTransition = Picture("WeatherTransition", root, weatherSprites[1]); weatherTransition.color = new Color(1,1,1,0);
        temperature = Text("Temperature", root, "—", 18, true);
        weatherLabel = Text("WeatherCaption", root, "CLIMA", 12);
        clockLabel = Text("Clock", root, "", 18, true);
        Caption("ClockCaption", root, "HORA LOCAL");
        restaurantName=Text("RestaurantIdentity",root,"",26,true);
        restaurantName.font=BistroBuilderTypography.Title;restaurantName.alignment=TextAlignmentOptions.Center;
        restaurantName.enableAutoSizing=true;restaurantName.fontSizeMin=17;restaurantName.fontSizeMax=26;
        restaurantName.textWrappingMode=TextWrappingModes.Normal;restaurantName.richText=false;
        serviceMenuButton=ServiceButton("RestaurantServiceMenu",root,new Color32(47,46,38,245));
        serviceMenuChrome=serviceMenuButton.gameObject.AddComponent<BistroBuilderHudButtonChrome>();serviceMenuChrome.Initialize(()=>SetServiceMenu(false));
        serviceMenuButton.onClick.AddListener(()=>SetServiceMenu(!IsServiceMenuOpen));
        serviceStatus=Text("RestaurantServiceState",serviceMenuButton.transform,"",11);
        serviceStatus.alignment = TextAlignmentOptions.Center;
        serviceChevron=Rect("ServiceMenuChevron",serviceMenuButton.transform);
        var leftStroke=Rect("Left",serviceChevron);Surface(leftStroke,new Color32(192,163,109,255));Place(leftStroke,2.5f,1,1,4);leftStroke.localRotation=Quaternion.Euler(0,0,45);
        var rightStroke=Rect("Right",serviceChevron);Surface(rightStroke,new Color32(192,163,109,255));Place(rightStroke,2.5f,1,1,4);rightStroke.localRotation=Quaternion.Euler(0,0,-45);
        speed = Rect("SpeedControl", root);
        speedArt = Rect("UnlitArtwork", speed).gameObject.AddComponent<BistroBuilderHudArtworkGraphic>();
        speedArt.ConfigureNative(Resources.Load<Texture2D>(Art+"Native/speed-80")); Fill(speedArt.rectTransform);
        for(int part=1;part<=3;part++)
        {
            var plate=Rect("SharpSpeedPlate"+part,speed).gameObject.AddComponent<BistroBuilderHudArtworkGraphic>();
            speedPlates.Add(plate);
            var label=Text("NativeSpeedLabel"+part,plate.transform,"×"+part,11.5f,true);
            label.alignment=TextAlignmentOptions.Center;Fill(label.rectTransform);label.overflowMode=TextOverflowModes.Overflow;
            speedPlateLabels.Add(label);
        }
        speedMarker=Rect("ActiveSpeedMarker",speed);Surface(speedMarker,new Color32(197,172,120,255));
        foreach (var hit in config.controls)
        {
            var area = Rect(hit.name, speed);
            area.anchorMin = area.anchorMax = new Vector2((hit.x+hit.width*.5f)/config.speed.width,
                1-(hit.y+hit.height*.5f)/config.speed.height);
            area.pivot=new Vector2(.5f,.5f);area.anchoredPosition=Vector2.zero;
            var image = Surface(area, Color.clear); image.raycastTarget = true;
            var button = area.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.None;
            var captured = hit;
            button.onClick.AddListener(() => Press(captured)); controls.Add(button);
        }
        foreach (string name in new[] { BistroBuilderUiShell.ServiceActionName, BistroBuilderUiShell.SecondaryContextActionName, BistroBuilderUiShell.TertiaryContextActionName })
        { var action = bottom.Find(name) as RectTransform; if (action != null) actions.Add(action); }
        BuildServiceMenu();
        ready = true; RefreshReadModels(); Layout();
    }

    void Press(HudControl hit)
    {
        if (!ready || clock == null || !IsVisible || shell.GetComponent<BistroBuilderOptionsScreen>()?.IsBusy == true) return;
        if (hit.name == "Pause") clock.SetPaused(true);
        else if (hit.name == "Play") clock.SetPaused(false);
        else { clock.SetSpeedMultiplier(hit.multiplier); if(shell.GetComponent<BistroBuilderOptionsScreen>()?.IsOpen != true) clock.SetPaused(false); }
        speedArt.ActivePart = hit.part; flashAt = Time.unscaledTime;
    }

    void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if (!ready) return;
        bool personalOpen = (personal != null && personal.IsVisible) || (carta != null && carta.IsOpen) || (economia != null && economia.IsOpen) || (marketing != null && marketing.IsVisible) || (reputacion != null && reputacion.IsVisible)
            || (inventory != null && inventory.IsOpen) || (suppliers != null && suppliers.IsOpen) || (reservations != null && reservations.IsVisible);
        bool optionsOpen=shell.GetComponent<BistroBuilderOptionsScreen>()?.IsOpen==true;
        bool visible = !(edit != null && edit.IsEditModeActive) && !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking
            && (!shell.HasManagementScreenOpen || personalOpen || optionsOpen);
        visibility.alpha = visible ? 1 : 0; visibility.interactable = visibility.blocksRaycasts = visible;
        if(legacyBottomSurface!=null)legacyBottomSurface.enabled=!visible;
        // Keep the original authorities and their buttons alive; suppress duplicate presentation only.
        Hide(bottom.Find("StatusContent")); Hide(bottom.Find("BottomDateTime"));
        Hide(canvas.transform.Find("BB_368B_TimeControlsDock"));
        LayoutActions(visible && !personalOpen && !optionsOpen);
        if(optionsOpen)SetServiceMenu(false);
        if (!visible) { SetServiceMenu(false);speedArt.Flash = 0; flashAt = -100; return; }
        if(IsServiceMenuOpen)
        {
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            bool escape=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
            bool outside=Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame&&
                !RectTransformUtility.RectangleContainsScreenPoint(serviceMenu,Mouse.current.position.ReadValue(),camera)&&
                !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)serviceMenuButton.transform,Mouse.current.position.ReadValue(),camera);
            if(escape||outside)SetServiceMenu(false);
        }
        if (lastWidth != Screen.width || lastHeight != Screen.height ||
            Mathf.Abs(layoutCanvasWidth-((RectTransform)canvas.transform).rect.width)>.01f||!Mathf.Approximately(layoutTextScale,BistroBuilderHudAppearance.TextScale)) Layout();
        if (Time.unscaledTime >= nextRead) { RefreshReadModels(); nextRead = Time.unscaledTime + .35f; }
        bool reduced = BistroBuilderOptionsScreen.ReducedMotion;
        needleAngle = reduced ? targetAngle : Mathf.SmoothDampAngle(needleAngle, targetAngle, ref needleVelocity, .28f, 280f, Time.unscaledDeltaTime);
        needlePivot.localRotation = Quaternion.Euler(0, 0, needleAngle - config.needleRestAngle);
        float pulse = reduced ? 0 : Mathf.Sin(Mathf.Clamp01((Time.unscaledTime - coinChanged) / .65f) * Mathf.PI);
        coin.localScale = Vector3.one;
        coin.anchoredPosition=coinHome+Vector2.up*Mathf.Round(pulse*2);
        float wave = reduced ? 0 : Mathf.Sin(Time.unscaledTime * (weatherKind >= 3 ? 3.2f : 1.25f));
        // Whole-pixel movement keeps the new native artwork sharp throughout its idle animation.
        weather.localRotation=Quaternion.identity;weather.localScale=Vector3.one;
        weather.anchoredPosition=weatherHome+Vector2.up*Mathf.Round(wave*.8f);
        weatherTransition.rectTransform.anchoredPosition=weather.anchoredPosition;
        float transition = reduced ? 1 : Mathf.Clamp01((Time.unscaledTime - weatherChanged) / .85f);
        weatherImage.color = new Color(1, 1, 1, transition);
        weatherTransition.color = new Color(1, 1, 1, 1-transition);
        float elapsed = Time.unscaledTime - flashAt;
        speedArt.Flash = elapsed < .55f ? Mathf.Sin(Mathf.Clamp01(elapsed / .55f) * Mathf.PI) : 0;
        for(int i=0;i<speedPlates.Count;i++)
        {
            speedPlates[i].ActivePart=speedArt.ActivePart;speedPlates[i].Flash=speedArt.Flash;
            speedPlateLabels[i].color=speedArt.ActivePart==i+1&&speedArt.Flash>.3f?new Color32(35,29,19,255):new Color32(255,243,215,255);
        }
        foreach (var control in controls) control.interactable = clock != null && !clock.IsRuntimeSuspended;
        UpdateSpeedMarker();
            }
        finally { BistroBuilderPerfProbe.End("UI: HUD animado", __perf); }
    }

    void RefreshReadModels()
    {
        if (finance != null)
        {
            long amount = finance.CurrentBalanceCents;
            if (hasBalance && amount != lastBalance) coinChanged = Time.unscaledTime;
            hasBalance = true; lastBalance = amount; balance.text = BistroBuilderFinanceUiFormat.Money(amount);
        }
        SatisfactionPercent = ReadSatisfaction(experience, reputation, game != null ? game.DayIndex : 1);
        needleVisibility.alpha = SatisfactionPercent.HasValue ? 1 : 0;
        targetAngle = SatisfactionPercent.HasValue ? Mathf.Lerp(180, 0, Mathf.Clamp01(SatisfactionPercent.Value / 100)) : 90;
        satisfaction.text = SatisfactionPercent.HasValue ? SatisfactionPercent.Value.ToString("0") + "%" : "—";
        var caption = root.Find("SatisfactionCaption").GetComponent<TMP_Text>();
        caption.text = SatisfactionPercent.HasValue ? "SATISFACCIÓN" : "SIN VALORACIONES";
        var state = climate != null ? climate.CurrentWeather : null;
        if (state != null)
        {
            int kind = state.isSnowing ? 4 : state.isRaining ? 3 : state.cloudState == BistroBuilderCloudState.Cloudy ? 2 : 0;
            if (kind != weatherKind)
            {
                previousWeatherKind=weatherKind>=0&&(kind==0||kind==2)&&(weatherKind==0||weatherKind==2)?1:Mathf.Max(0,weatherKind);
                weatherTransition.sprite = weatherSprites[previousWeatherKind];
                weatherImage.sprite = weatherSprites[kind]; weatherKind = kind; weatherChanged = Time.unscaledTime;
            }
            temperature.text = state.temperatureC.ToString("0") + " °C";
            weatherLabel.text = kind == 4 ? "NIEVE" : kind == 3 ? "LLUVIA" : kind == 2 ? "NUBLADO" : "SOLEADO";
            if (state.isWindy) weatherLabel.text += " · VIENTO";
        }
        clockLabel.text = clock != null ? clock.Hour.ToString("00") + ":" + clock.Minute.ToString("00") : "—";
        root.Find("ClockCaption").GetComponent<TMP_Text>().text = game != null
            ? "DÍA " + game.DayIndex + " · " + game.CalendarDay.ToString("00") + "/" + game.CalendarMonth.ToString("00") : "HORA LOCAL";
        restaurantName.text=game!=null?game.RestaurantName:"Mi restaurante";
        if (serviceState == null) serviceState = FindFirstObjectByType<RestaurantServiceStateService>();
        RestaurantServiceState operatingState=serviceState!=null?serviceState.CurrentState:RestaurantServiceState.Closed;
        string statusLabel=operatingState==RestaurantServiceState.Open?"Servicio abierto":operatingState==RestaurantServiceState.Closing?"Cierre en curso":
            operatingState==RestaurantServiceState.Preparing?"Preparando servicio":"Restaurante cerrado";
        if (serviceStatus.text != statusLabel)
        {
            serviceStatus.text = statusLabel;
            if (layoutTextScale > 0)
                LayoutServiceEntry(layoutTextScale);
        }
        UpdateServiceActions(operatingState);
    }

    void UpdateServiceActions(RestaurantServiceState state)
    {
        bool summary=endOfDay?.Phase==BistroBuilderEndOfDayPhase.SummaryReady;
        bool canOpen=(state is RestaurantServiceState.Closed or RestaurantServiceState.Preparing) && !summary;
        serviceOpenButton.gameObject.SetActive(canOpen);
        serviceOpenButton.interactable=opening!=null && serviceState!=null;
        serviceClosureButton.gameObject.SetActive(!canOpen);
        serviceClosureButton.interactable=serviceScreen!=null;
        serviceClosureLabel.text=summary?"Resumen y siguiente día":
            state==RestaurantServiceState.Closing?"Ver cierre":"Fin de servicio";
    }

    void BuildServiceMenu()
    {
        serviceMenu=Rect("RestaurantServiceActions",root);
        Surface(serviceMenu,new Color32(171,137,78,255)).raycastTarget=true;
        serviceMenuSurface=Rect("Surface",serviceMenu);Surface(serviceMenuSurface,new Color32(28,29,26,255));
        serviceMenuHeading=Text("Heading",serviceMenu,"Servicio",18,true);serviceMenuHeading.font=BistroBuilderTypography.Title;
        serviceMenuDismiss=ServiceButton("CloseRestaurantServiceMenu",serviceMenu,Color.clear);
        var closeText=Text("CloseLabel",serviceMenuDismiss.transform,"×",21);closeText.alignment=TextAlignmentOptions.Center;Fill(closeText.rectTransform);
        serviceMenuDismiss.onClick.AddListener(()=>SetServiceMenu(false));
        serviceClosureButton=ServiceButton("OpenRestaurantServiceClosure",serviceMenu,new Color32(63,55,36,255));
        serviceClosureLabel=Text("Label",serviceClosureButton.transform,"Fin de servicio",13,true);
        serviceClosureLabel.alignment=TextAlignmentOptions.Center;Fill(serviceClosureLabel.rectTransform);
        serviceClosureButton.onClick.AddListener(()=>{SetServiceMenu(false);if(serviceScreen!=null)serviceScreen.Show();});
        serviceOpenButton=ServiceButton("OpenRestaurantService",serviceMenu,new Color32(115,81,43,255));
        var openLabel=Text("Label",serviceOpenButton.transform,"Abrir servicio",14,true);
        openLabel.alignment=TextAlignmentOptions.Center;Fill(openLabel.rectTransform);
        serviceOpenButton.onClick.AddListener(OpenService);
        serviceFeedback=Text("ServiceFeedback",serviceMenu,string.Empty,13);
        serviceFeedback.textWrappingMode=TextWrappingModes.Normal;
        serviceFeedback.alignment=TextAlignmentOptions.TopLeft;
        serviceMenu.gameObject.SetActive(false);
    }

    void OpenService()
    {
        if(opening==null)return;
        if(shell.HasManagementScreenOpen)
            serviceFeedback.text="Cierra el menú de gestión antes de abrir el servicio.";
        else if(opening.TryOpenFromManagement(out string error))
        {
            RefreshReadModels();
            SetServiceMenu(false);
            return;
        }
        else serviceFeedback.text=error;
        LayoutServiceMenu();
    }

    void LayoutServiceMenu()
    {
        bool hasFeedback=!string.IsNullOrWhiteSpace(serviceFeedback.text);
        float extra=hasFeedback?Mathf.Clamp(serviceFeedback.GetPreferredValues(serviceFeedback.text,240,0).y+12,42,132):0;
        float height=102+extra;
        Place(serviceMenu,root.rect.width*.5f-136,root.rect.height+9,272,height);
        Place(serviceMenuSurface,1,1,270,height-2);
        Place(serviceMenuHeading.rectTransform,17,64+extra,200,28);
        Place((RectTransform)serviceMenuDismiss.transform,231,65+extra,26,26);
        Place((RectTransform)serviceClosureButton.transform,16,15+extra,240,37);
        Place((RectTransform)serviceOpenButton.transform,16,15+extra,240,37);
        Place(serviceFeedback.rectTransform,16,8,240,extra);
    }

    void SetServiceMenu(bool open)
    {
        if(serviceMenu==null)return;
        serviceMenu.gameObject.SetActive(open);
        if(serviceMenuChrome!=null)serviceMenuChrome.SetOpen(open);
        if(open)
        {
            serviceFeedback.text=string.Empty;
            UpdateServiceActions(serviceState!=null?serviceState.CurrentState:RestaurantServiceState.Closed);
            LayoutServiceMenu();
            serviceMenu.SetAsLastSibling();
        }
    }
    static Button ServiceButton(string name,Transform parent,Color background)
    {
        var rect=Rect(name,parent);var image=Surface(rect,background);image.raycastTarget=true;
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.15f,1.1f,.95f,1);
        colors.pressedColor=new Color(.85f,.8f,.65f,1);colors.selectedColor=colors.highlightedColor;button.colors=colors;return button;
    }

    /// <summary>Current visitors use the same evaluator as the table HUD. Completed visits come from Reputation, including restored games.</summary>
    public static float? ReadSatisfaction(BistroBuilderCustomerExperienceTrackingService tracking, BistroBuilderReputationService history, int day)
    {
        long weighted = 0; int guests = 0;
        var recorded = history != null ? history.CreateSnapshot() : null;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (recorded?.recentExperiences != null) foreach (var result in recorded.recentExperiences)
        {
            if (result == null || result.dayIndex != day || !ids.Add(result.experienceId)) continue;
            int weight = Mathf.Max(1, result.partySize); weighted += (long)result.overallSatisfactionBasisPoints * weight; guests += weight;
        }
        var runtime = tracking != null ? tracking.CreateRuntimeSnapshot() : null;
        if (runtime?.visits != null) foreach (var visit in runtime.visits)
        {
            if (visit == null || visit.finalized || !BistroBuilderCustomerExperienceEvaluator.TryEvaluate(visit, Mathf.Max(1, day), out var result, out _) ||
                !ids.Add(result.experienceId)) continue;
            int weight = Mathf.Max(1, result.partySize); weighted += (long)result.overallSatisfactionBasisPoints * weight; guests += weight;
        }
        return guests == 0 ? (float?)null : Mathf.Clamp(weighted / (float)guests / 100, 0, 100);
    }

    void Layout()
    {
        lastWidth = Screen.width; lastHeight = Screen.height;
        float width = Screen.width;
        layoutCanvasWidth=((RectTransform)canvas.transform).rect.width;
        // CanvasScaler applies the new viewport after Screen.width changes. Measure the actual
        // parent rectangle and also invalidate on its subsequent update; scaleFactor can be stale.
        float unit=layoutCanvasWidth/Mathf.Max(1,width);
        float height=BistroBuilderHudAppearance.FooterHeight;
        float textScale=BistroBuilderHudAppearance.TextScale;layoutTextScale=textScale;
        root.anchorMin = root.anchorMax = root.pivot = Vector2.zero;
        root.anchoredPosition = Vector2.zero; root.sizeDelta = new Vector2(width, height);
        root.localScale = Vector3.one * unit; root.SetAsLastSibling();
        // Equal side wings keep the saved restaurant identity at the exact viewport center.
        // Left: finances and satisfaction. Right: weather, time and the icon-only time control.
        float wing=Mathf.Round(width*.35f),leftCell=wing*.5f,rightCell=wing/3,rightStart=width-wing;
        float edge=Screen.width<=1450?44:48,centerY=height*.5f;
        float valueHeight=Mathf.Round(25*textScale),captionHeight=Mathf.Round(18*textScale);
        float captionY=centerY-(valueHeight+captionHeight+2)*.5f,valueY=captionY+captionHeight+2;
        balance.fontSizeMin=15*textScale;balance.fontSizeMax=18*textScale;
        satisfaction.fontSize=temperature.fontSize=clockLabel.fontSize=18*textScale;
        UseNativeArtwork((int)edge);
        float cashWidth=Mathf.Min(194,leftCell-20),cashX=(leftCell-cashWidth)*.5f;
        Place(coin,cashX,centerY-edge*.5f,edge,edge);
        Place(balance.rectTransform,cashX+edge+12,valueY,cashWidth-edge-12,valueHeight);
        var cashCaption=root.Find("CashCaption").GetComponent<TMP_Text>();cashCaption.fontSize=12*textScale;
        Place(cashCaption.rectTransform,cashX+edge+12,captionY,cashWidth-edge-12,captionHeight);
        float gaugeWidth=edge==44?62:68,gaugeGroup=gaugeWidth+14+102,gaugeX=leftCell+(leftCell-gaugeGroup)*.5f;
        Place(gauge,gaugeX,centerY-edge*.5f,gaugeWidth,edge);
        Place(needlePivot.GetChild(0) as RectTransform,0,0,gaugeWidth,edge,false);
        Place(satisfaction.rectTransform,gaugeX+gaugeWidth+14,valueY,102,valueHeight);
        var satisfactionCaption=root.Find("SatisfactionCaption").GetComponent<TMP_Text>();satisfactionCaption.fontSize=12*textScale;
        satisfactionCaption.enableAutoSizing=true;satisfactionCaption.fontSizeMin=10;satisfactionCaption.fontSizeMax=12*textScale;
        Place(satisfactionCaption.rectTransform,gaugeX+gaugeWidth+14,captionY,112,captionHeight);
        restaurantName.fontSizeMax=24*textScale;
        Place(restaurantName.rectTransform,wing+16,centerY+1,width-2*wing-32,32+20*(textScale-1));
        LayoutServiceEntry(textScale);
        LayoutServiceMenu();
        float weatherCaptionWidth=Mathf.Min(110,rightCell-edge-26),weatherGroup=edge+12+weatherCaptionWidth;
        float weatherX=rightStart+(rightCell-weatherGroup)*.5f;
        Place(weather,weatherX,centerY-edge*.5f,edge,edge);
        Place(weatherTransition.rectTransform,weatherX,centerY-edge*.5f,edge,edge);
        coinHome=coin.anchoredPosition;weatherHome=weather.anchoredPosition;
        Place(temperature.rectTransform,weatherX+edge+12,valueY,weatherCaptionWidth,valueHeight);
        Place(weatherLabel.rectTransform,weatherX+edge+12,captionY,weatherCaptionWidth,captionHeight);
        weatherLabel.enableAutoSizing=true;weatherLabel.fontSizeMin=9;weatherLabel.fontSizeMax=12*textScale;
        Place(clockLabel.rectTransform,rightStart+rightCell+8,valueY,rightCell-16,valueHeight);clockLabel.alignment=TextAlignmentOptions.Center;
        var clockCaption=root.Find("ClockCaption").GetComponent<TMP_Text>();
        clockCaption.fontSize=12*textScale;
        Place(clockCaption.rectTransform,rightStart+rightCell+8,captionY,rightCell-16,captionHeight);clockCaption.alignment=TextAlignmentOptions.Center;
        float speedHeight=80,speedWidth=120;
        Place(speed,rightStart+rightCell*2+(rightCell-speedWidth)*.5f,centerY-speedHeight*.5f,speedWidth,speedHeight);
        var plateTexture=Resources.Load<Texture2D>(Art+"Native/speed-plate-44");
        Vector2[] labelCenters={new Vector2(490,201),new Vector2(892,111),new Vector2(1290,311)};
        for(int i=0;i<speedPlates.Count;i++)
        {
            speedPlates[i].ConfigureNative(plateTexture,1,i+1);
            Place(speedPlates[i].rectTransform,labelCenters[i].x/config.speed.width*speedWidth-plateTexture.width*.5f,
                (1-labelCenters[i].y/config.speed.height)*speedHeight-plateTexture.height*.5f,plateTexture.width,plateTexture.height);
            speedPlateLabels[i].enableAutoSizing=true;speedPlateLabels[i].fontSizeMin=11.5f;speedPlateLabels[i].fontSizeMax=12*textScale;
        }
        for(int i=0;i<controls.Count;i++)
        {
            var hit=config.controls[i];
            ((RectTransform)controls[i].transform).sizeDelta=new Vector2(Mathf.Max(30,hit.width/config.speed.width*speedWidth),
                Mathf.Max(25,hit.height/config.speed.height*speedHeight));
        }
        float[] divisions={leftCell,wing,rightStart,rightStart+rightCell,rightStart+2*rightCell};
        for(int i=0;i<separators.Count;i++)Place(separators[i],divisions[i],centerY-21,1,42);
        markerPart=-2;UpdateSpeedMarker();
    }

    void LayoutServiceEntry(float textScale)
    {
        const float padding = 12;
        const float arrowSize = 6;
        const float arrowGap = 8;
        float height = 24 + 8 * (textScale - 1);
        serviceStatus.fontSize = 12 * textScale;
        float labelWidth = Mathf.Ceil(serviceStatus.GetPreferredValues(serviceStatus.text).x) + 1;
        float width = 2 * padding + labelWidth + arrowGap + arrowSize;
        Place((RectTransform)serviceMenuButton.transform, (root.rect.width - width) * .5f,
            root.rect.height * .5f - height - 7, width, height);
        Place(serviceStatus.rectTransform, padding, 0, labelWidth, height);
        Place(serviceChevron, padding + labelWidth + arrowGap, (height - arrowSize) * .5f, arrowSize, arrowSize);
    }

    void UpdateSpeedMarker()
    {
        int part=SelectedSpeedPart;if(speedMarker==null||part==markerPart)return;markerPart=part;
        speedMarker.gameObject.SetActive(part>=0);if(part<0)return;
        if(part==0)
        {
            var pause=config.controls[0];
            Place(speedMarker,(pause.x+pause.width*.5f)/config.speed.width*speed.rect.width-5,
                (1-(pause.y+pause.height)/config.speed.height)*speed.rect.height-3,10,2);
        }
        else
        {
            var plate=speedPlates[part-1].rectTransform;
            Place(speedMarker,plate.anchoredPosition.x+plate.rect.width*.5f-5,plate.anchoredPosition.y-3,10,2);
        }
    }

    void LayoutActions(bool normalVisible)
    {
        float unit=bottom.rect.width/Mathf.Max(1,Screen.width),count=0;
        bool contextual=(tableSelection!=null&&tableSelection.SelectedTable!=null)||(kitchenScreen!=null&&kitchenScreen.IsOpen);
        foreach (var action in actions)
        {
            bool main=action.name==BistroBuilderUiShell.ServiceActionName;
            var group=action.GetComponent<CanvasGroup>()??action.gameObject.AddComponent<CanvasGroup>();
            bool show=!main||contextual;group.alpha=show?1:0;group.interactable=group.blocksRaycasts=show;
            if (!action.gameObject.activeSelf) continue;
            if(!show||!normalVisible)continue;
            action.anchorMin = action.anchorMax = action.pivot = new Vector2(1,0);
            float y=root.rect.height+10+count*34;
            action.anchoredPosition = new Vector2(-(Screen.width-258)*unit,y*unit);
            action.sizeDelta = new Vector2(240*unit,28*unit);
            var actionCanvas=action.GetComponent<Canvas>()??action.gameObject.AddComponent<Canvas>();
            actionCanvas.overrideSorting=true;actionCanvas.sortingOrder=65;
            if(action.GetComponent<GraphicRaycaster>()==null)action.gameObject.AddComponent<GraphicRaycaster>();
            count++;
        }
    }

    Sprite LoadSprite(string name, HudRect crop)
    {
        var texture = Resources.Load<Texture2D>(Art + name);
        var sprite = Sprite.Create(texture, new UnityEngine.Rect(crop.x,texture.height-crop.y-crop.height,crop.width,crop.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        sprite.name=name; sprites.Add(sprite); return sprite;
    }
    Sprite NativeSprite(string name)
    {
        if(nativeSprites.TryGetValue(name,out var sprite))return sprite;
        var texture=Resources.Load<Texture2D>(Art+"Native/"+name);
        if(texture==null)throw new InvalidOperationException("Missing native HUD artwork: "+name);
        sprite=Sprite.Create(texture,new UnityEngine.Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        sprite.name=name;nativeSprites.Add(name,sprite);sprites.Add(sprite);return sprite;
    }
    void UseNativeArtwork(int edge)
    {
        coin.GetComponent<Image>().sprite=NativeSprite("coins-"+edge);
        dialImage.sprite=NativeSprite("dial-"+edge);hubImage.sprite=NativeSprite("hub-"+edge);
        string[] names={"weather-sun","weather-partly","weather-cloudy","weather-rain","weather-snow"};
        for(int i=0;i<names.Length;i++)weatherSprites[i]=NativeSprite(names[i]+"-"+edge);
        weatherImage.sprite=weatherSprites[Mathf.Max(0,weatherKind)];weatherTransition.sprite=weatherSprites[previousWeatherKind];
        speedArt.ConfigureNative(Resources.Load<Texture2D>(Art+"Native/speed-80"));
    }
    public bool ValidateNativeArtwork(out string error)
    {
        error="";
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        foreach(var image in new[]{coin.GetComponent<Image>(),dialImage,hubImage,weatherImage})
        {
            var texture=image.sprite.texture;var corners=new Vector3[4];image.rectTransform.GetWorldCorners(corners);
            var low=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);var high=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
            if(texture.mipmapCount!=1||texture.filterMode!=FilterMode.Point||!Uncompressed(texture)||
                Mathf.Abs(high.x-low.x-texture.width)>.1f||Mathf.Abs(high.y-low.y-texture.height)>.1f||
                Mathf.Abs(low.x-Mathf.Round(low.x))>.1f||Mathf.Abs(low.y-Mathf.Round(low.y))>.1f)
            {error="Native raster is resampled, compressed or off the pixel grid: "+image.name;return false;}
        }
        var frame=speedArt.NativeFrameSize;var rect=speedArt.rectTransform.rect;
        var speedTexture=speedArt.mainTexture as Texture2D;
        if(frame.x!=Mathf.RoundToInt(rect.width)||frame.y!=Mathf.RoundToInt(rect.height)||speedTexture==null||
            !Uncompressed(speedTexture)||speedTexture.mipmapCount!=1||speedTexture.filterMode!=FilterMode.Point||speedPlateLabels.Count!=3)
        {error="Speed control is not using its native atlas and live labels";return false;}
        var pointer=needlePivot.GetChild(0).GetComponent<Image>().sprite.texture;
        if(pointer.mipmapCount<=1||pointer.filterMode!=FilterMode.Trilinear||!Uncompressed(pointer))
        {error="Rotating needle has no alpha-aware minification";return false;}
        return true;
    }
    public bool ValidateComposition(out string error)
    {
        error="";var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        Vector2 nameCenter=RectTransformUtility.WorldToScreenPoint(camera,restaurantName.rectTransform.TransformPoint(restaurantName.rectTransform.rect.center));
        if(game==null||restaurantName.text!=game.RestaurantName||Mathf.Abs(nameCenter.x-Screen.width*.5f)>1)
        {error="The actual restaurant name is not at the physical center";return false;}
        foreach(var rect in new[]{coin,gauge})
            if(RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center)).x>=nameCenter.x)
            {error="Cash or satisfaction moved to the right of the identity";return false;}
        foreach(var rect in new[]{weather,clockLabel.rectTransform,speed})
            if(RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center)).x<=nameCenter.x)
            {error="Weather, clock or speed moved to the left of the identity";return false;}
        Vector2 coinCenter=RectTransformUtility.WorldToScreenPoint(camera,coin.TransformPoint(coin.rect.center));
        Vector2 speedCenter=RectTransformUtility.WorldToScreenPoint(camera,speed.TransformPoint(speed.rect.center));
        if(Mathf.Abs(coinCenter.y-speedCenter.y)>1||root.Find("SpeedState")!=null||root.Find("ServiceStatus")!=null)
        {error="Redundant footer text or a vertically displaced speed icon remains";return false;}
        var global=bottom.Find(BistroBuilderUiShell.ServiceActionName)?.GetComponent<CanvasGroup>();
        if(tableSelection?.SelectedTable==null&&(global==null||global.alpha>.001f||global.blocksRaycasts))
        {error="The old global service button still draws or intercepts the clock";return false;}
        return true;
    }
    static bool Uncompressed(Texture2D texture)=>texture.format==TextureFormat.RGBA32||texture.format==TextureFormat.ARGB32||texture.format==TextureFormat.BGRA32;
    static void Hide(Transform target) { if(target==null)return; var group=target.GetComponent<CanvasGroup>()??target.gameObject.AddComponent<CanvasGroup>(); group.alpha=0; group.interactable=group.blocksRaycasts=false; }
    static RectTransform FindRect(Transform parent,string name) { foreach(var rect in parent.GetComponentsInChildren<RectTransform>(true)) if(rect.name==name)return rect; return null; }
    static RectTransform Rect(string name,Transform parent) {var go=new GameObject(name,typeof(RectTransform)); go.layer=5;go.transform.SetParent(parent,false);return go.GetComponent<RectTransform>();}
    static Image Surface(RectTransform rect,Color color) {var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
    static Image Picture(string name,Transform parent,Sprite sprite) {var image=Surface(Rect(name,parent),Color.white);image.sprite=sprite;image.preserveAspect=true;return image;}
    static TMP_Text Text(string name,Transform parent,string value,float size,bool emphasis=false)
    {var label=Rect(name,parent).gameObject.AddComponent<TextMeshProUGUI>();label.text=value;label.font=emphasis?BistroBuilderTypography.Emphasis:BistroBuilderTypography.Body;label.fontSize=size;label.color=emphasis?BistroBuilderHudAppearance.Ivory:BistroBuilderHudAppearance.Secondary;label.alignment=TextAlignmentOptions.MidlineLeft;label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;label.raycastTarget=false;return label;}
    static void Caption(string name,Transform parent,string value) {Text(name,parent,value,10);}
    static void Fill(RectTransform rect) {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static void Place(RectTransform rect,float x,float y,float w,float h,bool anchored=true)
    {if(rect==null)return;if(anchored){rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;rect.anchoredPosition=new Vector2(Mathf.Round(x),Mathf.Round(y));}rect.sizeDelta=new Vector2(Mathf.Round(w),Mathf.Round(h));}
    static HudShape Circle(float x,float y,float radius,int part)
    {var shape=new HudShape{part=part,points=new Vector2[48]};for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;shape.points[i]=new Vector2(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius);}return shape;}
    void OnDestroy() {foreach(var sprite in sprites)if(sprite!=null)Destroy(sprite);if(root!=null)Destroy(root.gameObject);}

    [Serializable] public sealed class HudConfig
    { public HudRect coins,gauge,weather,speed; public Vector2 needleCenter;public float needleRestAngle,hubRadius;public Vector2[] needle; public HudShape[] speedShapes;public HudControl[] controls; }
    [Serializable] public sealed class HudRect {public float x,y,width,height;}
    [Serializable] public sealed class HudShape {public int part;public Vector2[] points;}
    [Serializable] public sealed class HudControl {public string name;public float x,y,width,height,multiplier;public int part;}
}

sealed class BistroBuilderAnimatedHudInstaller : MonoBehaviour
{
    IEnumerator Start()
    {
        float deadline=Time.realtimeSinceStartup+60;
        while(Time.realtimeSinceStartup<deadline)
        {
            var shell=FindFirstObjectByType<BistroBuilderUiShell>();
            if(shell!=null&&shell.GetComponentsInChildren<RectTransform>(true).Length>5)
            {var hud=shell.GetComponent<BistroBuilderAnimatedHud>()??shell.gameObject.AddComponent<BistroBuilderAnimatedHud>();hud.Initialize(shell);Destroy(gameObject);yield break;}
            yield return null;
        }
        Destroy(gameObject);
    }
}
