using UnityEngine;

/// <summary>Reserve the approved bar's physical height while keeping each window's original horizontal/bottom geometry.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderV21ViewportInset : MonoBehaviour
{
    private RectTransform rect;
    private Vector2 originalMin, originalMax;
    public static void Attach(RectTransform panel)
    {
        if (panel.GetComponent<BistroBuilderV21ViewportInset>() != null) return;
        var inset=panel.gameObject.AddComponent<BistroBuilderV21ViewportInset>();
        inset.rect=panel; inset.originalMin=panel.offsetMin; inset.originalMax=panel.offsetMax; inset.Apply();
    }
    private void LateUpdate() => Apply();
    private void Apply()
    {
        if(rect==null) return;
        var parent=rect.parent as RectTransform; if(parent==null) return;
        var canvas=rect.GetComponentInParent<Canvas>()?.rootCanvas;
        Camera camera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        Vector2 Pixel(Vector3 p) => RectTransformUtility.WorldToScreenPoint(camera,parent.TransformPoint(p));
        float pixelsPerUnit=Mathf.Abs(Pixel(Vector3.up).y-Pixel(Vector3.zero).y);
        if(pixelsPerUnit<=0) return;
        float originalTop=Pixel(new Vector3(0,parent.rect.yMin+parent.rect.height*rect.anchorMax.y+originalMax.y)).y;
        float originalBottom=Pixel(new Vector3(0,parent.rect.yMin+parent.rect.height*rect.anchorMin.y+originalMin.y)).y;
        float header=BistroBuilderHudAppearance.HeaderHeight;
        float shiftDown=Mathf.Max(0,originalTop-(Screen.height-header-12*pixelsPerUnit))/pixelsPerUnit;
        float shiftUp=Mathf.Max(0,BistroBuilderHudAppearance.FooterHeight-originalBottom)/pixelsPerUnit;
        Vector2 max=new(originalMax.x,originalMax.y-shiftDown),min=new(originalMin.x,originalMin.y+shiftUp);
        if(Vector2.Distance(rect.offsetMax,max)>.1f) rect.offsetMax=max;
        if(Vector2.Distance(rect.offsetMin,min)>.1f) rect.offsetMin=min;
    }
}
