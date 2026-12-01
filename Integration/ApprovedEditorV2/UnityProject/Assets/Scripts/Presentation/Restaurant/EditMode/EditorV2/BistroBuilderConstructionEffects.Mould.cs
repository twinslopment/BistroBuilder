using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    sealed class MouldEffect : IEffect
    {
        public string Code=>"T";
        public void Render(Frame f)
        {
            Color Plaster=f.Owner.SurfaceColor;
            var pool=f.Pool;var settings=f.Owner.Configuration;Color Gold=settings.filament;
            float l=f.Length,h=f.Height,d=f.Thickness,p=f.Progress,t=f.Time;bool preview=f.Preview;int wall=f.Wall,count=f.Count;

        float fill=preview?0:Smooth(p/.78f),shell=preview?1:1-Smooth((p-.72f)/.27f),latches=preview?1:1-Smooth((p-.84f)/.14f);
        if(fill>.998f)pool.WallBox(l/2,h/2,0,l,h,d,Plaster,0);
        else if(fill>.002f)for(int side=0;side<2;side++)pool.OrganicHalf(l,h,d,fill,side,wall*13+side,settings.organicRelief,f.Owner.Quality==BistroBuilderConstructionEffectsQuality.Ultra?36:24,Plaster);
        if(shell>.001f)pool.WallBox(l/2,h/2,0,l+.024f,h+.02f,d+.045f,new Color(.89f,.94f,.98f,.17f),3,0,new Vector4(1,-5,shell,2));
        if(shell>.001f)
        {
            Color edge=Alpha(White,.25f*shell);float face=pool.Face*(d*.5f+.027f);
            pool.Beam(new Vector3(0,0,face),new Vector3(l,0,face),.025f,edge);pool.Beam(new Vector3(0,h,face),new Vector3(l,h,face),.025f,edge);
            pool.Beam(new Vector3(0,0,face),new Vector3(0,h,face),.025f,edge);pool.Beam(new Vector3(l,0,face),new Vector3(l,h,face),.025f,edge);
        }
        if(latches>.001f)for(int side=0;side<2;side++)for(int top=0;top<2;top++)
        {
            float x=side*l,y=top*h,dx=side==0?1:-1,dy=top==0?1:-1,s=.105f*latches;
            var brass=new Color(.64f,.38f,.12f,1);
            pool.WallBox(x+dx*s*.36f,y+dy*.014f,0,s,.028f*latches,d+.105f*latches,brass,1);
            pool.WallBox(x,y+dy*s*.34f,pool.Face*(d*.5f+.032f),.028f*latches,s,.035f*latches,brass,1);
            pool.WallSphere(x+dx*.028f,y+dy*.030f,pool.Face*(d*.5f+.054f),.018f*latches,.018f*latches,.008f*latches,new Color(.21f,.12f,.035f,1),1);
        }
        }
    }
}
