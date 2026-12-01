using UnityEngine;

/// <summary>Presentation preferences shared by the normal HUD. No simulation state.</summary>
public static class BistroBuilderHudAppearance
{
    const string TextKey="BB.Options.BarTextScale";
    public static float TextScale=>Mathf.Clamp(PlayerPrefs.GetFloat(TextKey,1),1,1.5f);
    public static void SetTextScale(float value){PlayerPrefs.SetFloat(TextKey,Mathf.Clamp(value,1,1.5f));PlayerPrefs.Save();}
    public static bool Compact=>Screen.width<=1450;
    public static float HeaderHeight=>(Compact?76:84)+Mathf.Round(18*(TextScale-1));
    public static float FooterHeight=>(Compact?80:88)+Mathf.Round(16*(TextScale-1));
    public static Color Ivory=>new Color32(242,231,208,255);
    public static Color Secondary=>new Color32(204,198,181,255);
    public static Color Brass=>new Color32(178,148,93,255);
}
