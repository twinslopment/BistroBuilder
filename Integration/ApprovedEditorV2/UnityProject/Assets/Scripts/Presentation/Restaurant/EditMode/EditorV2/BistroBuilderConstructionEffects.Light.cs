using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class LightEffect : IEffect
    {
        public string Code=>"A";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress;
            Color gold=f.Owner.Configuration.filament;float face=pool.Face*(d*.5f+.014f);
            float traced=Mathf.Clamp01((f.Preview?f.Owner.TraceProgress:p/.33f)*f.Count-f.Wall);
            float power=f.Preview?1:1-Smooth((p-.57f)/.43f);
            if(f.Preview||p<.5f)Guide(pool,l,h,d,new Color(1,.92f,.73f,1),.065f*(f.Preview?1:1-p*2));
            if(!f.Preview)
            {
                // A volumetric material front follows the drawing; the canonical object never scales.
                float filled=l*Smooth((p-.16f)/.43f);
                if(filled>.002f)pool.WallBox(filled/2,h/2,0,filled,h,d,Plaster,0);
            }
            float remaining=traced*(l*2+h*2);
            Vector3 a=new Vector3(0,.025f,face),b=new Vector3(l,.025f,face),c=new Vector3(l,h,face),e=new Vector3(0,h,face);
            Trace(pool,a,b,ref remaining,.085f,Alpha(gold,power));
            Trace(pool,b,c,ref remaining,.065f,Alpha(gold,power*.85f));
            Trace(pool,c,e,ref remaining,.045f,Alpha(gold,power*.40f));
            Trace(pool,e,a,ref remaining,.035f,Alpha(gold,power*.34f));
            if(traced>0)Handles(pool,l,d,Alpha(gold,power),f.Count==1&&traced>.30f);
            if(f.Preview)Motes(pool,new Vector3(l,.12f,face),h,f.Owner.Quality==BistroBuilderConstructionEffectsQuality.Ultra?7:4,f.Time,f.Wall,.45f);
            else
            {
                float cursor=l*Smooth((p-.50f)/.42f),seal=Mathf.Sin(Mathf.Clamp01((p-.50f)/.5f)*Mathf.PI);
                pool.Beam(new Vector3(Mathf.Max(0,cursor-.60f),h+.012f,0),new Vector3(cursor,h+.012f,0),.12f,Alpha(gold,seal));
                pool.Star(new Vector3(cursor,h+.017f,0),.26f,Alpha(gold,seal));
            }
        }
        static void Trace(Pool pool,Vector3 a,Vector3 b,ref float remaining,float diameter,Color tint)
        {
            float length=Vector3.Distance(a,b),drawn=Mathf.Clamp(remaining,0,length);
            if(drawn>.001f)
            {
                Vector3 tip=Vector3.Lerp(a,b,drawn/length);pool.Beam(a,tip,diameter,tint);
                if(drawn<length)pool.Star(tip,.19f,tint);
            }
            remaining-=length;
        }
    }
}
