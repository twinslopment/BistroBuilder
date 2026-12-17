using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared presentation policy for complete option captions and explicit content pages.</summary>
[DefaultExecutionOrder(22000)]
public sealed class BistroBuilderUiReadability:MonoBehaviour
{
    private float nextScan;
    private Button[] pending;
    private int cursor;
    private readonly System.Collections.Generic.List<TMP_Text> captions = new();
    private readonly System.Collections.Generic.List<Text> legacy = new();

    // Periodic discovery passes must not all land on the same frame.
    // Initialization, explicit refreshes and input handling remain immediate.
    private static int sweepFrame = -1;
    internal static bool BeginSweep(float due)
    {
        if (Time.unscaledTime < due) return false;
        if (sweepFrame == Time.frameCount && Time.unscaledTime - due < .18f) return false;
        sweepFrame = Time.frameCount;
        return true;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot(){var host=new GameObject("UI · páginas y títulos completos");DontDestroyOnLoad(host);host.AddComponent<BistroBuilderUiReadability>();}
    private void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if (pending == null || cursor >= pending.Length)
        {
            if (!BeginSweep(nextScan)) return;
            nextScan = Time.unscaledTime + .15f;
            foreach (var scroll in FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
                if (!scroll.TryGetComponent<BistroBuilderPagedViewport>(out _)) BistroBuilderPagedViewport.Install(scroll);
            pending = FindObjectsByType<Button>(FindObjectsSortMode.None);
            cursor = 0;
        }
        int end = Mathf.Min(cursor + 24, pending.Length);
        for (; cursor < end; cursor++)
        {
            var button = pending[cursor];
            if (button == null || !button.gameObject.activeInHierarchy) continue;
            if(button.name.StartsWith("BBNav_",StringComparison.Ordinal))continue; // Native V21 has its own complete responsive labels.
            button.GetComponentsInChildren(false, captions);
            foreach(var text in captions)
            {
                if(text.TryGetComponent<BistroBuilderCompleteCaption>(out _) ||
                    text.GetComponentInParent<TMP_InputField>()!=null||text.GetComponentInParent<Button>()!=button)continue;
                bool caption=text.name=="Texto"||text.name=="Label"||text.name=="Text"||text.name=="Title"||text.name=="Caption"||text.name=="Orden"||text.name=="Etiqueta"||text.name=="Nombre";
                if(caption)text.gameObject.AddComponent<BistroBuilderCompleteCaption>();
            }
            button.GetComponentsInChildren(false, legacy);
            foreach(var text in legacy)
            {text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.resizeTextForBestFit=true;text.resizeTextMaxSize=Mathf.Max(text.resizeTextMaxSize,text.fontSize);text.resizeTextMinSize=Mathf.Min(text.fontSize,12);}
        }
            }
        finally { BistroBuilderPerfProbe.End("UI: legibilidad botones", __perf); }
    }
}

[DisallowMultipleComponent]
public sealed class BistroBuilderCompleteCaption:MonoBehaviour
{
    private TMP_Text text;private float maximum;private Vector2 size;private string value;private int locale;
    private void Awake(){text=GetComponent<TMP_Text>();if(text!=null)maximum=text.fontSize;Apply();}
    private void LateUpdate(){if(text!=null&&(value!=text.text||locale!=BistroBuilderInterfaceLanguage.Selected||(text.rectTransform.rect.size-size).sqrMagnitude>.1f))Apply();}
    private void Apply()
    {
        if(text==null)return;size=text.rectTransform.rect.size;value=text.text;locale=BistroBuilderInterfaceLanguage.Selected;
        var root=text.canvas!=null?text.canvas.rootCanvas:null;var camera=root!=null&&root.renderMode!=RenderMode.ScreenSpaceOverlay?root.worldCamera:null;
        float pixel=Mathf.Max(.01f,Vector2.Distance(RectTransformUtility.WorldToScreenPoint(camera,text.transform.TransformPoint(Vector3.zero)),RectTransformUtility.WorldToScreenPoint(camera,text.transform.TransformPoint(Vector3.up))));
        text.enableAutoSizing=false;text.fontSize=maximum;text.fontSizeMax=maximum;text.fontSizeMin=Mathf.Min(maximum,Mathf.Max(14/pixel,maximum*.8f));
        text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;
        var preferred=text.GetPreferredValues(text.textPreprocessor?.PreprocessText(value) ?? BistroBuilderInterfaceLanguage.Text(value),Mathf.Max(1,size.x),float.PositiveInfinity);
        text.enableAutoSizing=preferred.x>size.x+.5f||preferred.y>size.y+.5f;
    }
}
