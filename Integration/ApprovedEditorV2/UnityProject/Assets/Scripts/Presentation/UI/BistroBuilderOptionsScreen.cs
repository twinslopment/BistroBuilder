using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

// Preferences remain independent of the canonical SaveGame.
public sealed class BistroBuilderOptionsScreen : MonoBehaviour
{
    const string Pref = "BB.Options.";
    BistroBuilderOpcionesView view;
    BistroBuilderSaveGameService saves;
    GameClock clock;
    BistroBuilderGeneralGameStateService game;
    IDisposable pauseLock;
    int requestVersion, metadataVersion, pendingSlot;
    bool verifying, ownOperation;
    BistroBuilderSaveOperationKind pendingKind;
    string confirmation = "";
    const double SaveReminderSeconds = 300;
    float nextAutosave;
    double lastSavedAt;
    string lastSavedGameId;
    public event Action Changed;
    public bool IsOpen => view != null && view.IsOpen;
    public bool IsBusy => verifying || saves != null && saves.IsBusy;
    public int Page { get; private set; }
    public static bool ReducedMotion => PlayerPrefs.GetInt(Pref + "ReducedMotion", 0) == 1;
    public float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(Pref + "Volume", 1));
    public bool PauseOptions => PlayerPrefs.GetInt(Pref + "PauseOptions", 1) == 1;
    public bool Autosave => PlayerPrefs.GetInt(Pref + "Autosave", 0) == 1;
    public int RequestedFps { get { int f = PlayerPrefs.GetInt(Pref + "FrameRate", 60); return f == 30 || f == 60 || f == 120 ? f : 60; } }
    public GameClock Clock => clock;
    public BistroBuilderSaveGameService Saves => saves;
    public string Restaurant => game != null ? game.RestaurantName : "Mi restaurante";
    public int Day => game != null ? game.DayIndex : 1;
    public IReadOnlyList<BistroBuilderSaveSlotSummary> Slots { get; private set; } = new List<BistroBuilderSaveSlotSummary>();
    public bool SlotsKnown { get; private set; }

    void Awake()
    {
        saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        clock = FindFirstObjectByType<GameClock>();
        game = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        if (saves != null) saves.OperationCompleted += Saved;
        if (clock != null) { clock.SpeedChanged += SpeedChanged; clock.PauseChanged += PauseChanged; clock.RuntimeSuspensionChanged += PauseChanged; }
        AudioListener.volume = Volume;
        if (PlayerPrefs.HasKey(Pref + "VSync")) QualitySettings.vSyncCount = PlayerPrefs.GetInt(Pref + "VSync") == 1 ? 1 : 0;
        if (PlayerPrefs.HasKey(Pref + "FrameRate")) Application.targetFrameRate = RequestedFps;
        nextAutosave = Time.unscaledTime + 300;
    }
    void OnDestroy()
    {
        pauseLock?.Dispose();
        if (saves != null) saves.OperationCompleted -= Saved;
        if (clock != null) { clock.SpeedChanged -= SpeedChanged; clock.PauseChanged -= PauseChanged; clock.RuntimeSuspensionChanged -= PauseChanged; }
        if (view != null) Destroy(view.transform.parent.gameObject);
    }
    void Update()
    {
        if (Time.unscaledTime < nextAutosave) return;
        nextAutosave = Time.unscaledTime + 300;
        if (!Autosave || saves == null || IsBusy || IsOpen || BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking) return;
        saves.TrySaveSlot(999, "Autoguardado", out _);
    }
    void SpeedChanged(float _) => Notify();
    void PauseChanged(bool _) => Notify();
    void Notify() { Changed?.Invoke(); if (view != null) view.Invalidate(); }
    public void Toggle() { if (IsOpen) Close(); else Open(); }
    public void Open()
    {
        EnsureView();
        if (IsOpen) return;
        Page = 0; view.Open(); ApplyPauseLock(); Notify(); RefreshSlotMetadata();
    }
    public void Close()
    {
        if (IsBusy) { view?.ShowBusy(); return; }
        CancelUiRequest();
        if (view != null) view.Close();
        pauseLock?.Dispose(); pauseLock = null; PlayerPrefs.Save(); Notify();
    }
    public bool TryCloseForNavigation() { if (IsBusy) { view?.ShowBusy(); return false; } Close(); return true; }
    public void ShowPage(int page)
    {
        if (IsBusy || page < -1 || page > 8) return;
        CancelUiRequest(); Page = page; view?.DismissModal(); Notify();
    }
    public void CancelUiRequest() { requestVersion++; confirmation = ""; }
    void ApplyPauseLock()
    {
        if (IsOpen && PauseOptions && pauseLock == null) pauseLock = clock?.AcquireSimulationLock("Opciones");
        if ((!IsOpen || !PauseOptions) && pauseLock != null) { pauseLock.Dispose(); pauseLock = null; }
    }
    public void SetToggle(string key, bool value)
    {
        if (IsBusy || key != "Autosave" && key != "PauseOptions" && key != "ReducedMotion" && key != "VSync") return;
        PlayerPrefs.SetInt(Pref + key, value ? 1 : 0); PlayerPrefs.Save();
        if (key == "VSync") QualitySettings.vSyncCount = value ? 1 : 0;
        if (key == "PauseOptions") ApplyPauseLock();
        Notify();
    }
    public void SetLanguage(int value)
    {
        if (IsBusy) return;
        BistroBuilderInterfaceLanguage.Choose(value);
        Notify();
    }
    public void SetVolume(float value)
    {
        if (IsBusy) return;
        value = Mathf.Clamp01(value); AudioListener.volume = value; PlayerPrefs.SetFloat(Pref + "Volume", value); PlayerPrefs.Save();
    }
    public void SetFullscreen(bool value)
    {
        if (IsBusy) return;
        BistroBuilderDisplaySettings.SetFullscreen(value); PlayerPrefs.SetInt(Pref + "FullScreen", value ? 1 : 0); PlayerPrefs.Save(); Notify();
    }
    public void SetFps(int value)
    {
        if (IsBusy || value != 30 && value != 60 && value != 120) return;
        Application.targetFrameRate = value; PlayerPrefs.SetInt(Pref + "FrameRate", value); PlayerPrefs.Save(); Notify();
    }
    public void SetBarTextScale(int value) { if (!IsBusy && (value == 100 || value == 125 || value == 150)) { BistroBuilderHudAppearance.SetTextScale(value / 100f); Notify(); } }
    public void SetSpeed(int value) { if (!IsBusy && value >= 1 && value <= 3) clock?.SetSpeedMultiplier(value); }
    async void RefreshSlotMetadata()
    {
        if (saves == null || saves.IsBusy) return;
        int request = ++metadataVersion;
        try { var next = await saves.ReadSlotSummariesAsync(CancellationToken.None); if (this == null || request != metadataVersion) return; Slots = next; SlotsKnown = true; Notify(); }
        catch { if (this != null && request == metadataVersion) { SlotsKnown = false; Notify(); } }
    }
    public async void RequestSlots(bool save, bool onlyAutosave = false)
    {
        if (!IsOpen || IsBusy) return;
        CancelUiRequest(); int request = requestVersion;
        view.ShowSlotLoading();
        if (saves == null) { view.ShowError("El sistema de partidas no está disponible ahora."); return; }
        try
        {
            var next = await saves.ReadSlotSummariesAsync(CancellationToken.None);
            if (this == null || !IsOpen || request != requestVersion) return;
            Slots = next; SlotsKnown = true;
            view.ShowSlots(save, onlyAutosave); Notify();
        }
        catch (Exception e) { if (this != null && IsOpen && request == requestVersion) view.ShowError("No se pudieron consultar las partidas. " + e.Message); }
    }
    public int FirstFreeSlot()
    {
        var occupied = new HashSet<int>(Slots.Select(s => s.SlotIndex));
        for (int i = 1; i < 999; i++) if (!occupied.Contains(i)) return i;
        return -1;
    }
    public void RequestNewSave(int slot)
    {
        if (slot < 1 || slot >= 999 || IsBusy) return;
        StartVerified(BistroBuilderSaveOperationKind.Save, slot, null, true);
    }
    public void RequestExisting(BistroBuilderSaveSlotSummary slot, bool save)
    {
        if (!IsOpen || slot == null || IsBusy || save && slot.SlotIndex == 999) return;
        string token = confirmation = Guid.NewGuid().ToString("N");
        view.ShowConfirmation(slot, save, () =>
        {
            if (confirmation != token || IsBusy) return;
            confirmation = "";
            StartVerified(save ? BistroBuilderSaveOperationKind.Save : BistroBuilderSaveOperationKind.Load, slot.SlotIndex, slot.GenerationId, false);
        });
    }
    async void StartVerified(BistroBuilderSaveOperationKind kind, int slot, string generation, bool newSlot)
    {
        if (!IsOpen || IsBusy || saves == null || slot < 1 || slot > 999 || kind == BistroBuilderSaveOperationKind.Save && slot == 999) return;
        verifying = true; view.ShowBusy();
        try
        {
            var fresh = await saves.ReadSlotSummariesAsync(CancellationToken.None);
            if (this == null) return;
            var current = fresh.FirstOrDefault(s => s.SlotIndex == slot);
            if (newSlot ? current != null : current == null || current.GenerationId != generation)
            { verifying = false; view.ShowError("La ranura ha cambiado o ya no está disponible. Vuelve a elegir la partida."); return; }
            pendingKind = kind; pendingSlot = slot; ownOperation = true;
            bool accepted = kind == BistroBuilderSaveOperationKind.Save ? saves.TrySaveSlot(slot, Restaurant, out var error) : saves.TryLoadSlot(slot, out error);
            verifying = false;
            if (!accepted) { ownOperation = false; view.ShowError(error); }
            else if (ownOperation) view.ShowBusy();
        }
        catch (Exception e) { verifying = false; ownOperation = false; if (this != null && IsOpen) view.ShowError("No se pudo iniciar la operación. " + e.Message); }
    }
    void Saved(BistroBuilderSaveOperationResult result)
    {
        if (result.Succeeded && (result.OperationKind == BistroBuilderSaveOperationKind.Save ||
                result.OperationKind == BistroBuilderSaveOperationKind.Load))
        {
            lastSavedAt = Time.realtimeSinceStartupAsDouble;
            lastSavedGameId = game?.GameId;
        }
        if (ownOperation && result.SlotIndex == pendingSlot && result.OperationKind == pendingKind)
        {
            ownOperation = false; verifying = false; requestVersion++; confirmation = "";
            if (IsOpen) view.ShowResult(result);
        }
        else if (IsOpen) view.ExternalOperationEnded();
        RefreshSlotMetadata(); Notify();
    }
    public void ConfirmExit()
    {
        if (IsBusy) { view?.ShowBusy(); return; }
        bool suggestSaving = lastSavedGameId == null || lastSavedGameId != game?.GameId ||
            Time.realtimeSinceStartupAsDouble - lastSavedAt >= SaveReminderSeconds;
        CancelUiRequest();
        view.ShowExit(suggestSaving, () =>
        {
            if (IsBusy) { view.ShowBusy(); return; }
            PlayerPrefs.Save();
            Application.Quit();
        });
    }
    void EnsureView()
    {
        if (view != null) return;
        var host = new GameObject("BB_ApprovedOptionsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = host.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30000;
        var scaler = host.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var rect = new GameObject("Opciones aprobado", typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(host.transform, false);
        view = rect.gameObject.AddComponent<BistroBuilderOpcionesView>(); view.Configure(this);
    }
}
