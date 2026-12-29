using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Desvanece los platos y bebidas que quedan en una mesa cuando el camarero la limpia (segunda pasada del paño).
/// Solo afecta a esos objetos: cada uno recibe copias propias de sus materiales en modo transparente y su opacidad
/// baja de 1 a 0 con una curva suave. Al terminar se ocultan; la proyección visual del servicio los destruye cuando
/// la mesa vuelve a estar libre. Funciona con URP/Lit y con materiales que tengan _BaseColor o _Color.
/// </summary>
public static class BistroBuilderTableItemsFade
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int Surface = Shader.PropertyToID("_Surface");
    private static readonly int Blend = Shader.PropertyToID("_Blend");
    private static readonly int SrcBlend = Shader.PropertyToID("_SrcBlend");
    private static readonly int DstBlend = Shader.PropertyToID("_DstBlend");
    private static readonly int SrcBlendAlpha = Shader.PropertyToID("_SrcBlendAlpha");
    private static readonly int DstBlendAlpha = Shader.PropertyToID("_DstBlendAlpha");
    private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");

    /// <summary>Platos y bebidas que siguen apoyados en esta mesa (no los que lleva un camarero).</summary>
    public static List<BistroBuilderWaiterServiceItemVisual> ItemsOn(RestaurantTable table)
    {
        var result = new List<BistroBuilderWaiterServiceItemVisual>();
        if (table == null) return result;
        var items = Object.FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
        for (int i = 0; i < items.Length; i++)
            if (items[i] != null && items[i].CarrierId == 0 && items[i].Table == table) result.Add(items[i]);
        return result;
    }

    /// <summary>Desvanece los objetos en 'duration' segundos (tiempo de juego).</summary>
    public static IEnumerator FadeOut(List<BistroBuilderWaiterServiceItemVisual> items, float duration)
    {
        var objects = new List<GameObject>();
        for (int i = 0; i < items.Count; i++) if (items[i] != null) objects.Add(items[i].gameObject);
        return FadeObjects(objects, duration);
    }

    public static IEnumerator FadeObjects(List<GameObject> items, float duration)
    {
        var mats = new List<Material>();
        var starts = new List<Color>();
        var props = new List<int>();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null) continue;
            foreach (var r in items[i].GetComponentsInChildren<Renderer>(true))
            {
                Material[] own = r.materials;   // copias propias: no se toca el material compartido
                for (int m = 0; m < own.Length; m++)
                {
                    Material mat = own[m];
                    if (mat == null) continue;
                    int prop = mat.HasProperty(BaseColor) ? BaseColor : mat.HasProperty(ColorId) ? ColorId : -1;
                    if (prop < 0) continue;
                    MakeTransparent(mat);
                    mats.Add(mat); props.Add(prop); starts.Add(mat.GetColor(prop));
                }
                r.materials = own;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // la sombra no se desvanece: fuera desde el principio
            }
        }
        float t = 0f;
        duration = Mathf.Max(0.05f, duration);
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            for (int i = 0; i < mats.Count; i++)
            {
                if (mats[i] == null) continue;
                Color c = starts[i]; c.a = starts[i].a * a;
                mats[i].SetColor(props[i], c);
            }
            yield return null;
        }
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null) items[i].SetActive(false);
    }

    /// <summary>El color principal del material, o -1 si no tiene.</summary>
    public static int ColorOf(Material mat) => mat.HasProperty(BaseColor) ? BaseColor : mat.HasProperty(ColorId) ? ColorId : -1;

    public static void MakeTransparent(Material mat, bool keepsDepth = false)
    {
        if (mat.HasProperty(Surface)) mat.SetFloat(Surface, 1f);
        if (mat.HasProperty(Blend)) mat.SetFloat(Blend, 0f);
        if (mat.HasProperty(SrcBlend)) mat.SetFloat(SrcBlend, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty(DstBlend)) mat.SetFloat(DstBlend, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty(SrcBlendAlpha)) mat.SetFloat(SrcBlendAlpha, (float)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty(DstBlendAlpha)) mat.SetFloat(DstBlendAlpha, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty(ZWrite)) mat.SetFloat(ZWrite, keepsDepth ? 1f : 0f);   // un objeto de una pieza no enseña su interior al desvanecerse
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
