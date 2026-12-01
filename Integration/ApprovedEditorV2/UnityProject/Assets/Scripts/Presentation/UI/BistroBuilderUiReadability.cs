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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot(){var host=new GameObject("UI · páginas y títulos completos");DontDestroyOnLoad(host);host.AddComponent<BistroBuilderUiReadability>();}
    private void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if(Time.unscaledTime<nextScan)return;nextScan=Time.unscaledTime+.15f;
        foreach(var scroll in FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))BistroBuilderPagedViewport.Install(scroll);
        foreach(var button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if(button.name.StartsWith("BBNav_",StringComparison.Ordinal))continue; // Native V21 has its own complete responsive labels.
            foreach(var text in button.GetComponentsInChildren<TMP_Text>())
            {
                if(text.GetComponentInParent<TMP_InputField>()!=null||text.GetComponentInParent<Button>()!=button)continue;
                bool caption=text.name=="Texto"||text.name=="Label"||text.name=="Text"||text.name=="Title"||text.name=="Caption"||text.name=="Orden"||text.name=="Etiqueta"||text.name=="Nombre";
                if(caption&&text.GetComponent<BistroBuilderCompleteCaption>()==null)text.gameObject.AddComponent<BistroBuilderCompleteCaption>();
            }
            foreach(var text in button.GetComponentsInChildren<Text>())
            {text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Overflow;text.resizeTextForBestFit=true;text.resizeTextMaxSize=Mathf.Max(text.resizeTextMaxSize,text.fontSize);text.resizeTextMinSize=Mathf.Min(text.fontSize,12);}
        }
            }
        finally { BistroBuilderPerfProbe.End("UI: legibilidad botones", __perf); }
    }
}

[DisallowMultipleComponent]
public sealed class BistroBuilderCompleteCaption:MonoBehaviour
{
    private TMP_Text text;private float maximum;private Vector2 size;private string value;
    private void Awake(){text=GetComponent<TMP_Text>();if(text!=null)maximum=text.fontSize;Apply();}
    private void LateUpdate(){if(text!=null&&(value!=text.text||(text.rectTransform.rect.size-size).sqrMagnitude>.1f))Apply();}
    private void Apply()
    {
        if(text==null)return;size=text.rectTransform.rect.size;value=text.text;
        var root=text.canvas!=null?text.canvas.rootCanvas:null;var camera=root!=null&&root.renderMode!=RenderMode.ScreenSpaceOverlay?root.worldCamera:null;
        float pixel=Mathf.Max(.01f,Vector2.Distance(RectTransformUtility.WorldToScreenPoint(camera,text.transform.TransformPoint(Vector3.zero)),RectTransformUtility.WorldToScreenPoint(camera,text.transform.TransformPoint(Vector3.up))));
        text.enableAutoSizing=false;text.fontSize=maximum;text.fontSizeMax=maximum;text.fontSizeMin=Mathf.Min(maximum,Mathf.Max(14/pixel,maximum*.8f));
        text.textWrappingMode=TextWrappingModes.Normal;text.overflowMode=TextOverflowModes.Overflow;
        var preferred=text.GetPreferredValues(value,Mathf.Max(1,size.x),float.PositiveInfinity);
        text.enableAutoSizing=preferred.x>size.x+.5f||preferred.y>size.y+.5f;
    }
}
