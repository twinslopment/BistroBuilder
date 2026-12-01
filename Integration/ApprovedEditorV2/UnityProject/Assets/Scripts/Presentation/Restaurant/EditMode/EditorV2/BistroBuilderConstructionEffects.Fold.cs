using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class FoldEffect : IEffect
    {
        public string Code=>"E";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;var settings=f.Owner.Configuration;Color Gold=settings.filament;
            float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress,t=f.Time;bool preview=f.Preview;int wall=f.Wall,count=f.Count;

        float face=pool.Face*(d*.5f+.015f);
        if(preview)
        {
            // The architectural guide stays neutral; HDR gold belongs to fine edges, never a face wash.
            var neutral=new Color(.96f,.95f,.90f,1);
            Guide(pool,l,h,d,neutral,.035f);Outline(pool,l,h,d,Gold,.28f);
            var plannedFold=Quaternion.Euler(-f.FoldLimit,0,0);var plannedCentre=plannedFold*new Vector3(l/2,h/2,0);
            pool.WallBox(plannedCentre.x,plannedCentre.y,plannedCentre.z,l,h,d,Alpha(neutral,.075f),2,-f.FoldLimit);
            pool.Beam(new Vector3(0,.025f,0),new Vector3(l,.025f,0),.065f,Alpha(Gold,.85f),l*8);Handles(pool,l,d,Gold,count==1);return;
        }
        float local=settings.Motion(Code,(p-wall*settings.Find(Code).cornerStagger)/.80f),angle=-f.FoldLimit*(1-local);var fold=Quaternion.Euler(angle,0,0);var center=fold*new Vector3(l/2,h/2,0);
        pool.WallBox(center.x,center.y,center.z,l,h,d,Plaster,0,angle);
        pool.Beam(new Vector3(0,.025f,0),new Vector3(l,.025f,0),.04f,Alpha(Gold,1-p),l*8);
        Vector3 topA=fold*new Vector3(0,h,0),topB=fold*new Vector3(l,h,0);
        pool.Beam(topA,topB,.04f,Alpha(Gold,.25f*(1-p)));
        if(p<.78f&&f.FoldLimit>3)
        {
            Vector3 previous=default;const int steps=16;float radius=.58f;
            for(int i=0;i<=steps;i++){float a=Mathf.Lerp(1.40f,.10f,i/(float)steps);Vector3 point=new Vector3(l+.18f,h*.49f+Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+.08f);if(i>0)pool.Beam(previous,point,.055f,Alpha(Gold,.62f*(1-p)));previous=point;}
            pool.Beam(previous,previous+new Vector3(0,-.13f,.09f),.055f,Alpha(Gold,.68f*(1-p)));pool.Beam(previous,previous+new Vector3(0,-.13f,-.07f),.055f,Alpha(Gold,.68f*(1-p)));
        }
        if(p>.80f){float flash=Mathf.Sin((p-.8f)/.2f*Mathf.PI);pool.Star(new Vector3(0,h,face),.25f,Alpha(Gold,flash));pool.Star(new Vector3(l,h,face),.25f,Alpha(Gold,flash));}
        }
    }
}
