using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(30000)]
public sealed class BistroBuilderLocalizedView : MonoBehaviour
{
    private sealed class DisplayText : ITextPreprocessor
    {
        public ITextPreprocessor Before;
        public string PreprocessText(string value) =>
            BistroBuilderInterfaceLanguage.Text(Before == null ? value : Before.PreprocessText(value));
    }

    private sealed class OriginalText : ITextPreprocessor
    {
        public ITextPreprocessor Before;
        public string PreprocessText(string value) => Before == null ? value : Before.PreprocessText(value);
    }

    private sealed class LegacyText
    {
        public string Source;
        public string Rendered;
    }

    private readonly HashSet<TMP_Text> pendingRefresh = new();
    private readonly Dictionary<Text, LegacyText> legacy = new();
    private readonly List<Text> removedLegacy = new();
    private float nextScan;
    private bool repaint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var host = new GameObject("Bistro Builder · idiomas");
        DontDestroyOnLoad(host);
        host.AddComponent<BistroBuilderLocalizedView>();
    }

    private void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(TextCreatedOrChanged);
        BistroBuilderInterfaceLanguage.Changed += ChangeLanguage;
        repaint = BistroBuilderInterfaceLanguage.Selected != 0;
    }

    private void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(TextCreatedOrChanged);
        BistroBuilderInterfaceLanguage.Changed -= ChangeLanguage;
    }

    public static void Preserve(TMP_Text text)
    {
        if (text == null || text.textPreprocessor is OriginalText) return;
        ITextPreprocessor previous = text.textPreprocessor is DisplayText translated
            ? translated.Before : text.textPreprocessor;
        text.textPreprocessor = new OriginalText { Before = previous };
        text.havePropertiesChanged = true;
        text.SetAllDirty();
    }

    private void ChangeLanguage()
    {
        repaint = true;
        nextScan = 0;
    }

    private void TextCreatedOrChanged(Object target)
    {
        if (BistroBuilderInterfaceLanguage.Selected == 0 || target is not TMP_Text label) return;
        if (Bind(label)) pendingRefresh.Add(label);
    }

    private static bool Bind(TMP_Text label)
    {
        if (label.textPreprocessor is DisplayText || label.textPreprocessor is OriginalText ||
            label.GetComponentInParent<BistroBuilderOpcionesView>() != null ||
            label.GetComponentInParent<TMP_InputField>(true)?.textComponent == label)
            return false;
        label.textPreprocessor = new DisplayText { Before = label.textPreprocessor };
        return true;
    }

    private void LateUpdate()
    {
        bool enabledLocale = BistroBuilderInterfaceLanguage.Selected != 0;
        if (!enabledLocale && !repaint) return;
        if (!repaint && pendingRefresh.Count == 0 && Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + .18f;
        foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            bool queued = pendingRefresh.Remove(label);
            bool attached = enabledLocale && Bind(label);
            if (queued || attached || repaint && label.textPreprocessor is DisplayText)
                label.ForceMeshUpdate();
        }
        pendingRefresh.Clear();
        var legacyLabels = FindObjectsByType<Text>(repaint ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
            FindObjectsSortMode.None);
        foreach (var label in legacyLabels)
        {
            if (label.GetComponentInParent<InputField>(true)?.textComponent == label) continue;
            if (!legacy.TryGetValue(label, out var item))
                legacy.Add(label, item = new LegacyText { Source = label.text });
            else if (label.text != item.Rendered)
                item.Source = label.text;
            item.Rendered = BistroBuilderInterfaceLanguage.Text(item.Source);
            if (label.text != item.Rendered) label.text = item.Rendered;
        }
        removedLegacy.Clear();
        foreach (var pair in legacy)
            if (pair.Key == null) removedLegacy.Add(pair.Key);
        foreach (var label in removedLegacy) legacy.Remove(label);
        repaint = false;
    }
}

