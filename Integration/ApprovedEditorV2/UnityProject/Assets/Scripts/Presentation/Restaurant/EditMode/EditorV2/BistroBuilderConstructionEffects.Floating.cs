using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class FloatingEffect : IEffect
    {
        public string Code=>"C";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;var settings=f.Owner.Configuration;Color Gold=settings.filament;
            float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress,t=f.Time;bool preview=f.Preview;int wall=f.Wall,count=f.Count;

        float local=preview?0:settings.Motion(Code,(p-wall*settings.Find(Code).cornerStagger)/.78f);
        float anticipation=preview?0:Mathf.Sin(Mathf.Clamp01(p/.16f)*Mathf.PI)*.020f;
        float lift=preview?settings.assemblyLift+.008f*Mathf.Sin(t*2.2f+wall):settings.assemblyLift*(1-local)+anticipation;
        float inset=count>1?.035f*(1-local):0,face=pool.Face*(d*.5f+.012f);
        pool.WallBox(l/2,h/2+lift,count>1?-.035f*(1-local):0,l-inset*2,h,d,Plaster,0);
        float power=preview?.85f:1-Smooth((p-.78f)/.22f);
        pool.Beam(new Vector3(inset,lift,face),new Vector3(l-inset,lift,face),.09f,Alpha(Gold,power));
        if(preview)
        {
            pool.Beam(new Vector3(0,.022f,face),new Vector3(l,.022f,face),.025f,Alpha(White,.55f),l*10);
            pool.Beam(new Vector3(0,.022f,-face),new Vector3(l,.022f,-face),.025f,Alpha(White,.40f),l*10);
            pool.Beam(new Vector3(0,.022f,face),new Vector3(0,.022f,-face),.025f,Alpha(White,.45f));
            pool.Beam(new Vector3(l,.022f,face),new Vector3(l,.022f,-face),.025f,Alpha(White,.45f));
            Handles(pool,l,d,Gold,count==1);
            for(int i=0;i<2;i++)pool.Beam(new Vector3(i*l,.03f,face),new Vector3(i*l,lift+.03f,face),.025f,Alpha(White,.7f),4);
            pool.Beam(new Vector3(0,h+lift,0),new Vector3(l,h+lift,0),.032f,Alpha(Gold,.25f));
        }
        else if(p>.55f&&p<.96f)
        {
            float burst=(p-.55f)/.41f;
            for(int side=0;side<2;side++)ContactBurst(pool,new Vector3(side*l,.025f,face),burst,wall*17+side);
        }
        }
    }
}
