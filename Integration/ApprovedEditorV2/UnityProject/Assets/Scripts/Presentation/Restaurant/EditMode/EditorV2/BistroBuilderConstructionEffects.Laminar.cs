using UnityEngine;

/// <summary>Closed curved strips with rounded noses and local crease shading share the existing solid batch.</summary>
public sealed partial class BistroBuilderConstructionEffects
{
    public sealed partial class Pool
    {
        public void LaminarRibbon(float begin,float end,float low,float high,float depth,float pathOffset,float tip,float band,
            float flex,float gap,float occlusion,float side,Vector3 startJoin,Vector3 endJoin,int segments,Color color)
        {
            if(!canonicalHandoff)solids.LaminarRibbon(origin,rotation,wallLength,begin,end,low,high,depth,pathOffset,tip,band,
                flex,gap,occlusion,side,startJoin,endJoin,segments,color);
        }
    }
    sealed partial class SolidBatch
    {
        readonly Vector3[] laminarSection=new Vector3[4],laminarPrevious=new Vector3[4];
        readonly Vector2[] laminarUv=new Vector2[4],laminarPreviousUv=new Vector2[4];
        readonly Vector2[] laminarCapUv=new Vector2[4],laminarPreviousCapUv=new Vector2[4];
        void LaminarQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud,Vector3 size,Vector4 shades)
        {
            var normal=Vector3.Cross(b-a,c-a);if(normal.sqrMagnitude<1e-14f)return;normal.Normalize();
            surfaceUvs.Add(ua);surfaceUvs.Add(ub);surfaceUvs.Add(uc);surfaceUvs.Add(ud);
            locals.Add(Vector3.zero);locals.Add(Vector3.zero);locals.Add(Vector3.zero);locals.Add(Vector3.zero);
            Quad(a,b,c,d,normal,size,new Vector4(1,-5,1,0));
            int at=colors.Count-4;colors[at]*=shades.x;colors[at+1]*=shades.y;colors[at+2]*=shades.z;colors[at+3]*=shades.w;
        }
        public void LaminarRibbon(Vector3 point,Quaternion direction,float length,float begin,float end,float low,float high,float depth,
            float pathOffset,float tip,float band,float flex,float gap,float occlusion,float side,Vector3 startJoin,Vector3 endJoin,int segments,Color tint)
        {
            Count++;var size=new Vector3(length,high-low,depth);PrepareVertexData(tint,size);
            float bevel=Mathf.Min(.017f,(high-low)*.16f,depth*.15f,(end-begin)*.20f);
            bool realTip=tip>pathOffset+.00001f&&tip<pathOffset+length-.00001f;
            int bevelSteps=realTip?3:0,total=segments+bevelSteps;
            float previousCrease=0;
            for(int step=0;step<=total;step++)
            {
                float angle=step>segments?(step-segments)*Mathf.PI/(2*bevelSteps):0;
                float s=step<=segments?Mathf.Lerp(begin,realTip?Mathf.Max(begin,end-bevel):end,step/(float)segments):
                    end-bevel+bevel*Mathf.Sin(angle);
                float u=Mathf.Clamp01((pathOffset+s-(tip-band))/band);
                float displacement=side*flex*(1-Mathf.Cos(u*Mathf.PI*.5f));
                float slit=Mathf.Min(gap,(high-low)*.16f)*u*u*.5f,b=step>segments?bevel*(1-Mathf.Cos(angle)):0;
                float crease=Mathf.Clamp01(occlusion)*u*u;
                Vector3 normal=Vector3.forward;float margin=Mathf.Max(depth*.55f,.06f);
                if(s<margin)normal=Vector3.Lerp(startJoin,normal,Mathf.Clamp01(s/margin));
                else if(length-s<margin)normal=Vector3.Lerp(endJoin,normal,Mathf.Clamp01((length-s)/margin));
                Vector3 centre=point+direction*(Vector3.right*s+normal*displacement),across=direction*normal;
                float y0=low+slit+b,y1=high-slit-b,z=depth*.5f-b;
                laminarSection[0]=centre+Vector3.up*y0+across*z;
                laminarSection[1]=centre+Vector3.up*y1+across*z;
                laminarSection[2]=centre+Vector3.up*y1-across*z;
                laminarSection[3]=centre+Vector3.up*y0-across*z;
                laminarUv[0]=new Vector2(s,y0);laminarUv[1]=new Vector2(s,y1);
                laminarUv[2]=new Vector2(length-s,y1);laminarUv[3]=new Vector2(length-s,y0);
                float frontZ=normal.z*(displacement+z),backZ=normal.z*(displacement-z);
                laminarCapUv[0]=laminarCapUv[1]=new Vector2(s,depth*.5f-frontZ);
                laminarCapUv[2]=laminarCapUv[3]=new Vector2(s,depth*.5f-backZ);
                if(step==0)
                    LaminarQuad(laminarSection[0],laminarSection[1],laminarSection[2],laminarSection[3],
                        new Vector2(depth-laminarCapUv[0].y,y0),new Vector2(depth-laminarCapUv[1].y,y1),
                        new Vector2(depth-laminarCapUv[2].y,y1),new Vector2(depth-laminarCapUv[3].y,y0),size,Vector4.one);
                else for(int face=0;face<4;face++)
                {
                    int next=(face+1)%4;
                    Vector2 a=laminarPreviousUv[face],buv=laminarUv[face],c=laminarUv[next],e=laminarPreviousUv[next];
                    if(face==1||face==3)
                    {
                        a=laminarPreviousCapUv[face];buv=laminarCapUv[face];c=laminarCapUv[next];e=laminarPreviousCapUv[next];
                        if(face==3){a.y=depth-a.y;buv.y=depth-buv.y;c.y=depth-c.y;e.y=depth-e.y;}
                    }
                    Vector4 shade=face==0?new Vector4(1-previousCrease*.7f,1-crease*.7f,1-crease*.25f,1-previousCrease*.25f):
                        face==2?new Vector4(1-previousCrease*.25f,1-crease*.25f,1-crease*.7f,1-previousCrease*.7f):
                        new Vector4(1-previousCrease,1-crease,1-crease,1-previousCrease);
                    LaminarQuad(laminarPrevious[face],laminarSection[face],laminarSection[next],laminarPrevious[next],a,buv,c,e,size,shade);
                }
                for(int j=0;j<4;j++){laminarPrevious[j]=laminarSection[j];laminarPreviousUv[j]=laminarUv[j];laminarPreviousCapUv[j]=laminarCapUv[j];}
                previousCrease=crease;
            }
            LaminarQuad(laminarSection[3],laminarSection[2],laminarSection[1],laminarSection[0],
                new Vector2(laminarCapUv[3].y,laminarUv[3].y),new Vector2(laminarCapUv[2].y,laminarUv[2].y),
                new Vector2(laminarCapUv[1].y,laminarUv[1].y),new Vector2(laminarCapUv[0].y,laminarUv[0].y),size,Vector4.one);
        }
    }
}
