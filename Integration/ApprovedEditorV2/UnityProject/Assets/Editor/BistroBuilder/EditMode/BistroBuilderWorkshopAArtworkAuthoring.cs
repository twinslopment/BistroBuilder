using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

/// <summary>Publishes the literal approved image, atlas coordinates and a separate background-only selection mask.</summary>
public static class BistroBuilderWorkshopAArtworkAuthoring
{
    const string Folder="Assets/Resources/BistroBuilder/Construction/WorkshopA/";
    const string ExpectedSha="A3D5F82E0A9F4626AE8E5AC5944B075AA0574C63DC52FA845703DC7E77A56888";
    static readonly int[] Columns={24,308,576,844,1111,1384,1662};
    static readonly RectInt[] Faces={new RectInt(34,223,268,350),new RectInt(315,224,255,349),new RectInt(582,224,257,349),new RectInt(850,224,256,349),new RectInt(1119,224,260,349),new RectInt(1391,224,258,349)};
    // Optical silhouettes only delimit the background operation. All displayed RGB still comes from Approved.png.
    static readonly Vector2[][] Silhouettes={
        new[]{new Vector2(58,296),new Vector2(160,243),new Vector2(284,289),new Vector2(287,446),new Vector2(165,498),new Vector2(57,446)},
        new[]{new Vector2(357,309),new Vector2(522,242),new Vector2(535,249),new Vector2(535,425),new Vector2(368,500),new Vector2(356,493)},
        new[]{new Vector2(632,268),new Vector2(759,233),new Vector2(783,253),new Vector2(783,452),new Vector2(647,499),new Vector2(631,486)},
        new[]{new Vector2(896,260),new Vector2(1050,233),new Vector2(1062,249),new Vector2(1062,450),new Vector2(1018,489),new Vector2(1010,469),new Vector2(927,499),new Vector2(896,483)},
        new[]{new Vector2(1166,277),new Vector2(1333,240),new Vector2(1346,438),new Vector2(1187,500),new Vector2(1166,480)},
        new[]{new Vector2(1410,280),new Vector2(1615,233),new Vector2(1630,256),new Vector2(1630,461),new Vector2(1471,500),new Vector2(1408,479)}
    };
    const int Top=208,Bottom=590;
    public static void Publish()
    {
        byte[] bytes=File.ReadAllBytes(Folder+"Approved.png");string hash;
        using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
        if(hash!=ExpectedSha)throw new InvalidOperationException("Approved A source was changed");
        Import(Folder+"Approved.png",true,true);
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(bytes);
        try
        {
            if(source.width!=1681||source.height!=936)throw new InvalidOperationException("Unexpected approved artwork dimensions");
            int width=Columns[6]-Columns[0],height=Bottom-Top;
            var mask=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
            var ramps=new Texture2D(2,height,TextureFormat.RGBA32,false);
            try
            {
                Color Pixel(int x,int y)=>source.GetPixel(Mathf.Clamp(x,0,source.width-1),source.height-1-Mathf.Clamp(y,0,source.height-1));
                Color Background(int tile,int y)
                {
                    var f=Faces[tile];Color sum=Color.black;
                    // Empty side strips of the approved cards; no lighting/material is invented.
                    for(int n=0;n<4;n++)sum+=Pixel(f.x+9+n,y)+Pixel(f.xMax-10-n,y);
                    return sum/8;
                }
                for(int y=Top;y<Bottom;y++)
                {
                    int row=Bottom-1-y;var ivory=Background(0,y);var gold=Background(1,y);
                    ivory.a=gold.a=1;ramps.SetPixel(0,row,ivory);ramps.SetPixel(1,row,gold);
                    var backgrounds=new Color[6];for(int i=0;i<6;i++)backgrounds[i]=Background(i,y);
                    int tile=0;
                    for(int x=Columns[0];x<Columns[6];x++)
                    {
                        while(tile<5&&x>=Columns[tile+1])tile++;
                        var face=Faces[tile];var pixel=Pixel(x,y);var bg=backgrounds[tile];
                        float difference=Mathf.Max(Mathf.Abs(pixel.r-bg.r),Mathf.Abs(pixel.g-bg.g),Mathf.Abs(pixel.b-bg.b));
                        float coverage=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.024f,.082f,difference));
                        if(y<510&&!Contains(Silhouettes[tile],new Vector2(x,y)))coverage=1;
                        if(y>=510)coverage=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.65f,pixel.grayscale));
                        float dx=Mathf.Max(face.x+16-x,x-(face.xMax-16)),dy=Mathf.Max(face.y+16-y,y-(face.yMax-16));
                        float distance=new Vector2(Mathf.Max(dx,0),Mathf.Max(dy,0)).magnitude+Mathf.Min(Mathf.Max(dx,dy),0)-16;
                        coverage*=1-Mathf.Clamp01(distance+1);
                        if(!face.Contains(new Vector2Int(x,y)))coverage=0;
                        mask.SetPixel(x-Columns[0],row,new Color(coverage,coverage,coverage,1));
                    }
                }
                mask.Apply();ramps.Apply();File.WriteAllBytes(Folder+"BackgroundMask.png",mask.EncodeToPNG());File.WriteAllBytes(Folder+"BackgroundRamps.png",ramps.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(mask);UnityEngine.Object.DestroyImmediate(ramps);}
            AssetDatabase.Refresh();Import(Folder+"BackgroundMask.png",false,true);Import(Folder+"BackgroundRamps.png",true,false);
            string path=Folder+"Artwork.asset";var data=AssetDatabase.LoadAssetAtPath<BistroBuilderWorkshopAArtwork>(path);
            if(data==null){data=ScriptableObject.CreateInstance<BistroBuilderWorkshopAArtwork>();AssetDatabase.CreateAsset(data,path);}
            data.approved=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Approved.png");data.backgroundMask=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"BackgroundMask.png");data.backgroundRamps=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"BackgroundRamps.png");
            data.sourceWidth=width;data.sourceHeight=height;data.sourceSha256=hash;data.toolbarUv=new Rect(Columns[0]/(float)source.width,(source.height-Bottom)/(float)source.height,width/(float)source.width,height/(float)source.height);
            data.tiles=new Rect[6];for(int i=0;i<6;i++)data.tiles[i]=new Rect(Columns[i]/(float)source.width,data.toolbarUv.y,(Columns[i+1]-Columns[i])/(float)source.width,data.toolbarUv.height);
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
            Debug.Log("BB_WORKSHOP_A_PUBLICATION=PASS|ORIGINAL_RGB=UNMODIFIED|SHA256="+hash+"|NATIVE_BUTTONS=6");
        }
        finally{UnityEngine.Object.DestroyImmediate(source);}
    }
    static bool Contains(Vector2[] polygon,Vector2 point)
    {
        bool inside=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++)
            if((polygon[i].y>point.y)!=(polygon[j].y>point.y)&&point.x<(polygon[j].x-polygon[i].x)*(point.y-polygon[i].y)/(polygon[j].y-polygon[i].y)+polygon[i].x)inside=!inside;
        return inside;
    }
    static void Import(string path,bool srgb,bool mipmaps)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.sRGBTexture=srgb;importer.alphaIsTransparency=false;importer.mipmapEnabled=mipmaps;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=mipmaps?FilterMode.Trilinear:FilterMode.Bilinear;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Standalone",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.RGBA32});importer.SaveAndReimport();
    }
}
