using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class StrataEffect : IEffect
    {
        public string Code=>"I";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;var settings=f.Owner.Configuration;Color Gold=settings.filament;
            float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress,t=f.Time;bool preview=f.Preview;int wall=f.Wall,count=f.Count;

        float face=pool.Face*(d*.5f+.01f);
        if(preview)
        {
            Outline(pool,l,h,d,White,.6f);
            for(int j=1;j<5;j++)pool.Beam(new Vector3(0,h*j/5,face),new Vector3(l,h*j/5,face),.024f,Alpha(White,.36f),l*4);
            return;
        }
        int rows=settings.strata;float slab=h/rows;
        for(int row=0;row<rows;row++)
        {
            float onset=row*settings.strataOverlap,local=settings.Motion(Code,(p-onset)/Mathf.Max(.25f,.85f-rows*settings.strataOverlap)),remain=1-local;
            if(p<onset)continue;
            float gap=settings.strataSeparation*remain,offset=(row%2==0?.020f:-.020f)*remain;
            float y=(row+.5f)*slab+gap*row;float sweep=p*1.7f-.20f-row*.012f;
            pool.WallBox(l/2+offset,y,0,l,slab-gap*.22f,d,Plaster,0,0,new Vector4(1,sweep,1,0),new Vector2(0,row*slab));
        }
        }
    }
}
