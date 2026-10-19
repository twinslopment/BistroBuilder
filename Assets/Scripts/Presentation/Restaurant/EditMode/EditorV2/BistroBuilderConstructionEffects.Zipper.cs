using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class ZipperEffect : IEffect
    {
        public string Code=>"K";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;var settings=f.Owner.Configuration;Color Gold=settings.filament;
            float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress,t=f.Time;bool preview=f.Preview;int wall=f.Wall,count=f.Count;

        float local=preview?-1:Mathf.Clamp01((p/.94f)*count-wall),face=pool.Face*(d*.5f+.012f);
        float front=l*Mathf.Max(0,local),pending=preview?0:Mathf.Min(l,front+settings.zipperTooth+.008f);
        if((preview||local<1)&&pending<l-.003f)
        {
            // Only the unbuilt region owns a transparent guide. Never lay coplanar glass/grid over plaster.
            pool.WallBox((pending+l)/2,h/2,0,l-pending,h,d,new Color(.91f,.87f,.77f,.055f),2);
            pool.Beam(new Vector3(pending,.022f,face),new Vector3(l,.022f,face),.055f,Alpha(Gold,.50f));
            pool.Beam(new Vector3(pending,h,face),new Vector3(l,h,face),.028f,Alpha(Gold,.24f));
            pool.Beam(new Vector3(l,0,face),new Vector3(l,h,face),.028f,Alpha(Gold,.25f));
            int columns=Mathf.CeilToInt(l/.42f),rows=Mathf.CeilToInt(h/.38f);
            for(int j=1;j<columns;j++){float x=l*j/columns;if(x>=pending)pool.Beam(new Vector3(x,0,face),new Vector3(x,h,face),.018f,Alpha(Gold,.07f));}
            for(int j=1;j<rows;j++)pool.Beam(new Vector3(pending,h*j/rows,face),new Vector3(l,h*j/rows,face),.018f,Alpha(Gold,.07f));
        }
        if(preview){Handles(pool,l,d,Alpha(Gold,.7f),count==1);return;}
        if(local>=1)
        {
            pool.WallBox(l/2,h/2,0,l,h,d,Plaster,0);
            if(wall==count-1&&p>.95f){pool.Ring(new Vector3(l,h,face),.40f,Alpha(Gold,.12f));pool.Ring(new Vector3(l,h,face),.62f,Alpha(Gold,.055f));}
            return;
        }
        if(local<=0)return;
        float teeth=settings.zipperTooth*Mathf.Min(Smooth(local/.08f),1-Smooth((local-.94f)/.06f));const int courses=12;float step=h/courses;
        for(int j=0;j<courses;j++)
        {
            float width=Mathf.Clamp(front+(j%2==0?teeth:-teeth),.002f,l);
            pool.WallBox(width/2,(j+.5f)*step,0,width,step,d,Plaster,0,uvOrigin:new Vector2(0,j*step));
            pool.Beam(new Vector3(width,j*step,face),new Vector3(width,(j+1)*step,face),.065f,Alpha(Gold,.72f));
            if(j<courses-1){float next=Mathf.Clamp(front+(j%2==0?-teeth:teeth),0,l);pool.Beam(new Vector3(width,(j+1)*step,face),new Vector3(next,(j+1)*step,face),.065f,Alpha(Gold,.72f));}
        }
        Motes(pool,new Vector3(front,0,face),h,5,t,wall,.35f);
        if(local>.88f){float q=(local-.88f)/.12f;pool.Orb(new Vector3(l,h,face),.22f,Alpha(Gold,1-q));pool.Ring(new Vector3(l,h,face),.22f+q*.34f,Alpha(Gold,(1-q)*.18f));}
        }
    }
}
