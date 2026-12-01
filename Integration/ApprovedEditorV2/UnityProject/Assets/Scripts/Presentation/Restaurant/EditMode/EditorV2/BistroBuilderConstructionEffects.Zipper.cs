using UnityEngine;

/// <summary>K2 presentation: a short, continuous lamellar assembly with a fixed-time seal.</summary>
public sealed partial class BistroBuilderConstructionEffects
{
    internal static float LaminarAdvance(float time,float duration,float confirm,float seal,float easing)
    {
        float u=Mathf.Clamp01((time-confirm)/Mathf.Max(.01f,duration-confirm-seal));
        return Mathf.Clamp01(u-Mathf.Clamp(easing,0,.4f)*Mathf.Sin(u*Mathf.PI*2)/(Mathf.PI*2));
    }
    internal static float LaminarTip(float y,float travel,float perimeter,float wave,float band)
    {
        float amplitude=Mathf.Min(wave,perimeter*.035f);
        float envelope=Smooth(travel/(band+amplitude))*Smooth((perimeter-travel)/(band+amplitude));
        float phase=travel/Mathf.Max(.025f,perimeter)*.6f;
        return Mathf.Clamp(travel+amplitude*(Mathf.Sin(y*Mathf.PI*2+phase)*.68f+Mathf.Sin(y*Mathf.PI)*.32f)*envelope,0,perimeter);
    }
    internal static Vector3 LaminarMiter(Vector3 a,Vector3 b)
    {
        float divisor=1+Vector3.Dot(a,b);
        return divisor>.25f?(a+b)/divisor:b;
    }
    sealed class ZipperEffect : IEffect
    {
        public string Code=>"K";
        public void Render(Frame f)
        {
            var pool=f.Pool;var settings=f.Owner.Configuration;
            float l=f.Length,h=f.Height,d=f.Thickness;
            float duration=settings.Duration("K",f.Count>1,f.PathLength),time=f.Progress*duration;
            float sealStart=duration-settings.laminarSealSeconds;
            float progress=settings.Motion("K",LaminarAdvance(time,duration,settings.laminarConfirmSeconds,
                settings.laminarSealSeconds,settings.laminarVelocityEasing));
            float travel=progress*f.PathLength;
            float amplitude=Mathf.Min(settings.laminarWave,f.PathLength*.035f);
            float band=Mathf.Min(settings.laminarBand,f.PathLength*.28f);
            float settled=Mathf.Max(0,travel-amplitude-band);
            float pending=f.Preview?0:Mathf.Clamp(travel+amplitude-f.PathOffset+.015f,0,l);
            float face=pool.Face*(d*.5f+.014f);
            Color surface=f.Owner.SurfaceColor,gold=settings.filament;
            if((f.Preview||progress<1)&&pending<l-.003f)
            {
                pool.WallBox((pending+l)*.5f,h*.5f,0,l-pending,h,d,new Color(.91f,.89f,.83f,.032f),2);
                pool.Beam(new Vector3(pending,.018f,face),new Vector3(l,.018f,face),.032f,Alpha(gold,.36f));
                pool.Beam(new Vector3(pending,h,face),new Vector3(l,h,face),.020f,Alpha(gold,.18f));
                pool.Beam(new Vector3(l,0,face),new Vector3(l,h,face),.018f,Alpha(gold,.19f));
                int columns=Mathf.CeilToInt(l/.65f),rows=Mathf.CeilToInt(h/.65f);
                for(int j=1;j<columns;j++){float x=l*j/columns;if(x>=pending)pool.Beam(new Vector3(x,0,face),new Vector3(x,h,face),.016f,Alpha(gold,.05f));}
                for(int j=1;j<rows;j++)pool.Beam(new Vector3(pending,h*j/rows,face),new Vector3(l,h*j/rows,face),.016f,Alpha(gold,.05f));
            }
            if(f.Preview){Handles(pool,l,d,Alpha(gold,.55f),f.Count==1);return;}
            if(time<settings.laminarConfirmSeconds)
            {
                float pulse=Mathf.Sin(Mathf.Clamp01(time/settings.laminarConfirmSeconds)*Mathf.PI);
                pool.Beam(new Vector3(0,.020f,face),new Vector3(l,.020f,face),.045f,Alpha(gold,pulse*.50f));
                return;
            }
            if(progress>=1||settled>=f.PathOffset+l)
                pool.WallBox(l*.5f,h*.5f,0,l,h,d,surface,0);
            else
            {
                float back=Mathf.Clamp(settled-f.PathOffset,0,l);
                if(back>.0001f)pool.WallBox(back*.5f,h*.5f,0,back,h,d,surface,0);
                int courses=Mathf.Clamp(settings.laminarRows,12,36);
                Vector3 startJoin=Join(f,true),endJoin=Join(f,false),previousFront=default;
                bool hasPrevious=false;
                float envelope=Smooth(travel/(band+amplitude))*Smooth((f.PathLength-travel)/(band+amplitude));
                float maxFlex=BistroBuilderOptionsScreen.ReducedMotion?0:Mathf.Min(settings.laminarFlex,band*.09f);
                int segments=f.Owner.Quality==BistroBuilderConstructionEffectsQuality.Ultra?12:8;
                for(int row=0;row<courses;row++)
                {
                    float y=(row+.5f)/courses,tip=LaminarTip(y,travel,f.PathLength,amplitude,band);
                    float end=Mathf.Clamp(tip-f.PathOffset,0,l);
                    if(end<=back+.0001f){hasPrevious=false;continue;}
                    float flex=maxFlex*envelope*(.65f+.35f*Mathf.Sin(y*Mathf.PI));
                    pool.LaminarRibbon(back,end,row*h/courses,(row+1)*h/courses,d,
                        f.PathOffset,tip,Mathf.Max(.008f,band),flex,settings.laminarGap,settings.laminarOcclusion,
                        f.PathSide,startJoin,endJoin,segments,surface);
                    if(tip>f.PathOffset&&tip<f.PathOffset+l)
                    {
                        float z=f.PathSide*flex+face;
                        var front=new Vector3(end-.006f,y*h,z);
                        // One flowing seam instead of a luminous rectangle around every row.
                        if(hasPrevious)pool.Beam(previousFront,front,.040f,Alpha(gold,.72f));
                        else pool.Beam(new Vector3(front.x,row*h/courses,z),front,.040f,Alpha(gold,.72f));
                        if(row==courses-1)pool.Beam(front,new Vector3(front.x,h,z),.040f,Alpha(gold,.72f));
                        if(row%3==0)pool.Beam(new Vector3(Mathf.Max(back,end-.13f),(row+1)*h/courses,z),
                            new Vector3(end-.010f,(row+1)*h/courses,z),.024f,Alpha(gold,.26f));
                        previousFront=front;hasPrevious=true;
                    }
                    else hasPrevious=false;
                }
            }
            if(time>=sealStart)
            {
                float seal=Mathf.Clamp01((time-sealStart)/Mathf.Max(.01f,settings.laminarSealSeconds));
                float cursor=Smooth(seal)*f.PathLength-f.PathOffset;
                float x=Mathf.Clamp(cursor,0,l),tail=Mathf.Clamp(cursor-.60f,0,l);
                if(x>tail)pool.Beam(new Vector3(tail,h+.004f,face),new Vector3(x,h+.004f,face),
                    .044f,Alpha(gold,Mathf.Sin(seal*Mathf.PI)*.55f));
                if(f.Wall==f.Count-1&&seal>.55f)
                {
                    float q=(seal-.55f)/.45f;
                    pool.Star(new Vector3(l,h,face),.12f,Alpha(gold,(1-q)*.5f));
                    pool.FloorRing(new Vector3(l,.018f,0),.16f+q*.25f,Alpha(gold,(1-q)*.10f));
                }
            }
        }
        static Vector3 Join(Frame f,bool start)
        {
            var poses=f.Path;int i=f.Wall,neighbour=start?i-1:i+1;
            if(neighbour<0)neighbour=poses.Count-1;if(neighbour>=poses.Count)neighbour=0;
            var pose=poses[i];var other=poses[neighbour];
            if(poses.Count<2||(start?(pose.Start-other.End).sqrMagnitude:(pose.End-other.Start).sqrMagnitude)>.00001f)return Vector3.forward;
            Vector2 v=other.End-other.Start;Vector3 axis=new Vector3(v.x,0,v.y).normalized;
            var local=Quaternion.Inverse(Quaternion.FromToRotation(Vector3.right,new Vector3(pose.End.x-pose.Start.x,0,pose.End.y-pose.Start.y).normalized));
            return LaminarMiter(Vector3.forward,local*Vector3.Cross(axis,Vector3.up));
        }
    }
}
