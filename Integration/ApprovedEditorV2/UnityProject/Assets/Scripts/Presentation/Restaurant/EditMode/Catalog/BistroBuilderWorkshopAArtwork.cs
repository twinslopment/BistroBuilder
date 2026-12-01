using UnityEngine;
using UnityEngine.UI;

/// <summary>Publication data for the approved artwork. The original pixels remain untouched.</summary>
public sealed class BistroBuilderWorkshopAArtwork : ScriptableObject
{
    public Texture2D approved;
    public Texture2D backgroundMask;
    public Texture2D backgroundRamps;
    public Rect toolbarUv;
    public Rect[] tiles;
    public string sourceSha256;
    public float sourceWidth,sourceHeight;
    static BistroBuilderWorkshopAArtwork cached;
    public static BistroBuilderWorkshopAArtwork Load()=>cached!=null?cached:cached=Resources.Load<BistroBuilderWorkshopAArtwork>("BistroBuilder/Construction/WorkshopA/Artwork");
    public float HeightForWidth(float width)=>width*sourceHeight/sourceWidth;
}

