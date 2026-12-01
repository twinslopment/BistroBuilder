using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import-time UI rasterization, at the exact physical sizes used by the HUD.
/// Original PNGs are immutable. Silhouettes, premultiplied alpha and final pixels
/// are resolved here instead of sampling a 1,254 px illustration through 44 pixels.
/// </summary>
public static class BistroBuilderHudNativeArtBaker
{
    const string Root="Assets/Resources/BistroBuilder/UI/AnimatedHud";
    const int Supersample=4;
    static readonly Dictionary<string,Source> sources=new();
    static BistroBuilderAnimatedHud.HudConfig catalog;

    public static void Bake()
    {
        catalog=JsonUtility.FromJson<BistroBuilderAnimatedHud.HudConfig>(File.ReadAllText(Root+"/catalog.json"));
        Directory.CreateDirectory(Root+"/Native");
        foreach(int edge in new[]{44,48})
        {
            Debug.Log("Baking native HUD artwork for "+edge+" physical pixels");
            int gaugeWidth=edge==44?62:68,speedHeight=edge==44?80:90,speedWidth=speedHeight*3/2;
            Save("coins-"+edge,Render(Get("coins"),catalog.coins,edge,edge));
            Save("dial-"+edge,Render(Get("satisfaction-base"),catalog.gauge,gaugeWidth,edge,false));
            Save("hub-"+edge,Render(Get("satisfaction-original"),catalog.gauge,gaugeWidth,edge,false,
                (x,y)=>Vector2.SqrMagnitude(new Vector2(x,y)-catalog.needleCenter)<=catalog.hubRadius*catalog.hubRadius));
            foreach(string name in new[]{"weather-sun","weather-partly","weather-cloudy","weather-rain","weather-snow"})
                Save(name+"-"+edge,Render(Get(name),catalog.weather,edge,edge));
            var speedSource=Get("speed-unlit");
            var atlas=new Frame(speedWidth*6,speedHeight);
            for(int part=-1;part<=4;part++)
            {
                int selected=part;
                var contours=Array.FindAll(catalog.speedShapes,s=>s.part==selected);
                var bounds=Bounds(contours);
                Frame frame=Render(speedSource,catalog.speed,speedWidth,speedHeight,false,
                    (x,y)=>bounds.Contains(new Vector2(x,y))&&InsideAny(x,y,contours));
                atlas.Blit(frame,(part+1)*speedWidth,0);
            }
            Save("speed-"+speedHeight,atlas);
            Save("speed-plate-"+edge,Plate(edge==44?29:31,edge==44?18:20));
        }
        // The only freely rotating element keeps a high-resolution, alpha-isolated texture
        // with mipmaps. Its transparent silhouette is filtered along with the gold pixels.
        Source original=Get("satisfaction-original");
        var needle=new Frame(original.width,original.height);
        var contour=new[]{new BistroBuilderAnimatedHud.HudShape{points=catalog.needle}};
        for(int y=0;y<original.height;y++)for(int x=0;x<original.width;x++)
        {
            if(!InsideAny(x+.5f,y+.5f,contour))continue;
            needle.pixels[y*original.width+x]=original.pixels[y*original.width+x];
        }
        Save("needle-filtered",needle,false);
        sources.Clear();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(string file in Directory.GetFiles(Root+"/Native","*.png"))
        {
            string path=file.Replace('\\','/');
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            bool rotating=path.EndsWith("needle-filtered.png",StringComparison.Ordinal);
            importer.textureType=TextureImporterType.Default;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.crunchedCompression=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=rotating;
            importer.filterMode=rotating?FilterMode.Trilinear:FilterMode.Point;
            importer.wrapMode=TextureWrapMode.Clamp;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;
            // Clear a platform override too: defaults alone do not guarantee the player format.
            importer.ClearPlatformTextureSettings("Standalone");
            importer.SaveAndReimport();
        }
        File.WriteAllText(Root+"/Native/rasterization.json",JsonUtility.ToJson(new BakeReport(),true));
    }

    static Source Get(string name)
    {
        if(sources.TryGetValue(name,out var source))return source;
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(Root+"/"+name+".png")))throw new InvalidDataException(name);
        source=new Source{width=texture.width,height=texture.height,pixels=texture.GetPixels32()};
        // All catalogue coordinates use the supplied PNG's top-left origin.
        for(int y=0;y<source.height/2;y++)for(int x=0;x<source.width;x++)
        {int a=y*source.width+x,b=(source.height-y-1)*source.width+x;var swap=source.pixels[a];source.pixels[a]=source.pixels[b];source.pixels[b]=swap;}
        UnityEngine.Object.DestroyImmediate(texture);sources[name]=source;return source;
    }

    static Frame Render(Source source,BistroBuilderAnimatedHud.HudRect crop,int width,int height,bool contain=true,Func<float,float,bool> mask=null)
    {
        int hiWidth=width*Supersample,hiHeight=height*Supersample;
        var hi=new Color[hiWidth*hiHeight];
        float targetWidth=hiWidth,targetHeight=hiHeight;
        if(contain)
        {
            float fit=Mathf.Min(hiWidth/crop.width,hiHeight/crop.height);
            targetWidth=crop.width*fit;targetHeight=crop.height*fit;
        }
        float left=(hiWidth-targetWidth)*.5f,top=(hiHeight-targetHeight)*.5f;
        for(int y=0;y<hiHeight;y++)for(int x=0;x<hiWidth;x++)
        {
            float x0=crop.x+(x-left)/targetWidth*crop.width,x1=crop.x+(x+1-left)/targetWidth*crop.width;
            float y0=crop.y+(y-top)/targetHeight*crop.height,y1=crop.y+(y+1-top)/targetHeight*crop.height;
            hi[y*hiWidth+x]=Area(source,x0,y0,x1,y1,crop,mask);
        }
        var output=new Frame(width,height);
        // A proper Lanczos reconstruction of the supersampled raster, in premultiplied alpha.
        // Padding stays transparent; coloured edge pixels never bleed into a dark halo.
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            Color sum=Color.clear;float weights=0;
            float centerX=(x+.5f)*Supersample-.5f,centerY=(y+.5f)*Supersample-.5f;
            for(int sy=Mathf.FloorToInt(centerY-3*Supersample)+1;sy<=centerY+3*Supersample;sy++)
            {
                float wy=Lanczos((sy-centerY)/Supersample);if(Mathf.Abs(wy)<.00001f)continue;
                for(int sx=Mathf.FloorToInt(centerX-3*Supersample)+1;sx<=centerX+3*Supersample;sx++)
                {
                    float w=wy*Lanczos((sx-centerX)/Supersample);weights+=w;
                    if(sx>=0&&sx<hiWidth&&sy>=0&&sy<hiHeight)sum+=hi[sy*hiWidth+sx]*w;
                }
            }
            if(Mathf.Abs(weights)>.00001f)sum/=weights;
            sum.a=Mathf.Clamp01(sum.a);
            if(sum.a>.0001f){sum.r=Mathf.Clamp01(sum.r/sum.a);sum.g=Mathf.Clamp01(sum.g/sum.a);sum.b=Mathf.Clamp01(sum.b/sum.a);}else sum=Color.clear;
            output.pixels[y*width+x]=sum;
        }
        // Restrained local contrast, limited to opaque interiors. It cannot create an edge halo.
        Color32[] before=(Color32[])output.pixels.Clone();
        for(int y=1;y<height-1;y++)for(int x=1;x<width-1;x++)
        {
            int i=y*width+x;if(before[i].a<245)continue;
            Color c=before[i],average=((Color)before[i-1]+(Color)before[i+1]+(Color)before[i-width]+(Color)before[i+width])*.25f;
            if(average.a<.96f)continue;
            c.r=Mathf.Clamp01(c.r+(c.r-average.r)*.22f);c.g=Mathf.Clamp01(c.g+(c.g-average.g)*.22f);c.b=Mathf.Clamp01(c.b+(c.b-average.b)*.22f);
            output.pixels[i]=c;
        }
        return output;
    }

    static Color Area(Source source,float x0,float y0,float x1,float y1,BistroBuilderAnimatedHud.HudRect crop,Func<float,float,bool> mask)
    {
        Color sum=Color.clear;float area=(x1-x0)*(y1-y0);
        int startX=Mathf.Max(0,Mathf.FloorToInt(Mathf.Max(x0,crop.x))),endX=Mathf.Min(source.width,Mathf.CeilToInt(Mathf.Min(x1,crop.x+crop.width)));
        int startY=Mathf.Max(0,Mathf.FloorToInt(Mathf.Max(y0,crop.y))),endY=Mathf.Min(source.height,Mathf.CeilToInt(Mathf.Min(y1,crop.y+crop.height)));
        for(int y=startY;y<endY;y++)for(int x=startX;x<endX;x++)
        {
            if(mask!=null&&!mask(x+.5f,y+.5f))continue;
            float coverage=Mathf.Max(0,Mathf.Min(x+1,Mathf.Min(x1,crop.x+crop.width))-Mathf.Max(x,Mathf.Max(x0,crop.x)))*
                Mathf.Max(0,Mathf.Min(y+1,Mathf.Min(y1,crop.y+crop.height))-Mathf.Max(y,Mathf.Max(y0,crop.y)));
            Color c=source.pixels[y*source.width+x];float a=c.a;sum+=new Color(c.r*a,c.g*a,c.b*a,a)*coverage;
        }
        return area>.00001f?sum/area:Color.clear;
    }

    static float Lanczos(float x){x=Mathf.Abs(x);if(x<.00001f)return 1;if(x>=3)return 0;float p=Mathf.PI*x;return Mathf.Sin(p)/p*Mathf.Sin(p/3)/(p/3);}
    static bool InsideAny(float x,float y,BistroBuilderAnimatedHud.HudShape[] contours)
    {
        foreach(var contour in contours)
        {
            bool inside=false;var p=contour.points;
            for(int i=0,j=p.Length-1;i<p.Length;j=i++)if((p[i].y>y)!=(p[j].y>y)&&x<(p[j].x-p[i].x)*(y-p[i].y)/(p[j].y-p[i].y)+p[i].x)inside=!inside;
            if(inside)return true;
        }
        return false;
    }
    static Rect Bounds(BistroBuilderAnimatedHud.HudShape[] contours)
    {
        Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
        foreach(var contour in contours)foreach(var point in contour.points){min=Vector2.Min(min,point);max=Vector2.Max(max,point);}
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }

    static Frame Plate(int width,int height)
    {
        var hi=new Frame(width*4,height*4);
        for(int y=0;y<hi.height;y++)for(int x=0;x<hi.width;x++)
        {
            float px=(x+.5f)/4,py=(y+.5f)/4;
            float radius=6.5f;Vector2 q=new Vector2(Mathf.Abs(px-width*.5f)-(width*.5f-radius),Mathf.Abs(py-height*.5f)-(height*.5f-radius));
            float distance=Vector2.Max(q,Vector2.zero).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
            if(distance>0)continue;
            Color color=distance>-.9f?Color.Lerp(new Color32(250,227,164,255),new Color32(145,92,32,255),py/height):
                distance>-1.8f?new Color32(104,69,30,255):Color.Lerp(new Color32(43,37,28,255),new Color32(20,20,18,255),py/height);
            hi.pixels[y*hi.width+x]=color;
        }
        // The procedural plate is already antialiased by an exact 4x area resolve.
        var result=new Frame(width,height);
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)
        {
            Color c=Color.clear;for(int yy=0;yy<4;yy++)for(int xx=0;xx<4;xx++)c+=(Color)hi.pixels[(y*4+yy)*hi.width+x*4+xx];
            c/=16;if(c.a>.00001f){c.r/=c.a;c.g/=c.a;c.b/=c.a;}result.pixels[y*width+x]=c;
        }
        return result;
    }

    static void Save(string name,Frame frame,bool native=true)
    {
        string path=Root+"/Native/"+name+".png";
        var texture=new Texture2D(frame.width,frame.height,TextureFormat.RGBA32,false);
        var flipped=new Color32[frame.pixels.Length];for(int y=0;y<frame.height;y++)Array.Copy(frame.pixels,y*frame.width,flipped,(frame.height-y-1)*frame.width,frame.width);
        texture.SetPixels32(flipped);texture.Apply(false,false);File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
    }
    sealed class Source{public int width,height;public Color32[] pixels;}
    sealed class Frame
    {
        public readonly int width,height;public readonly Color32[] pixels;
        public Frame(int w,int h){width=w;height=h;pixels=new Color32[w*h];}
        public void Blit(Frame other,int x,int y){for(int row=0;row<other.height;row++)Array.Copy(other.pixels,row*other.width,pixels,(y+row)*width+x,other.width);}
    }
    [Serializable]sealed class BakeReport
    {
        public string source="Immutable supplied PNGs and catalogued UI silhouettes";
        public string reconstruction="4x area integration, Lanczos3 in premultiplied alpha, restrained opaque-interior contrast";
        public string rendering="Exact 44/48 physical pixel variants, uncompressed RGBA, point sampling, no mipmaps; rotating needle uses an isolated alpha texture and trilinear mipmaps";
    }
}
