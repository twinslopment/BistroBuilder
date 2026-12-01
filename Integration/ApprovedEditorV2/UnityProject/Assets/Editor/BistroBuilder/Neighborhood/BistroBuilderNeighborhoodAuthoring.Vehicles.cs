using System.Linq;
using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private const float Axle = 1.19f;
    private const float TireHeight = .176f;
    private const float WheelOpening = .38f;

    private void Car(string paint, bool estate)
    {
        var shell=Part(paint);
        float[] stations={-2.04f,-2.00f,-1.92f,-1.77f,-1.60f,-1.57f,-1.52f,-1.43f,-1.32f,
            -1.19f,-1.06f,-.95f,-.86f,-.81f,-.48f,0,.48f,.81f,.86f,.95f,1.06f,
            1.19f,1.32f,1.43f,1.52f,1.57f,1.61f,1.77f,1.91f,2.02f,2.06f};

        Vector3[] Section(float z)
        {
            float tip = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.58f,2.07f,Mathf.Abs(z)));
            float width=.821f-.137f*tip+.016f*Mathf.Abs(z)*.5f;
            float hood=z>0?.724f-.151f*tip:.737f-.112f*tip;
            float wheel=Mathf.Abs(Mathf.Abs(z)-Axle);
            float lower = wheel < WheelOpening
                ? TireHeight+Mathf.Sqrt(WheelOpening*WheelOpening-wheel*wheel)
                : .174f+.051f*tip;
            float edge=Mathf.Min(lower+.049f,hood-.063f);
            return new[]
            {
                new Vector3(-width*.91f,lower,z),new Vector3(-width,edge,z),
                new Vector3(-width,hood-.087f,z),new Vector3(-width*.894f,hood-.003f,z),
                new Vector3(-width*.63f,hood+.022f,z),new Vector3(width*.63f,hood+.022f,z),
                new Vector3(width*.894f,hood-.003f,z),new Vector3(width,hood-.087f,z),
                new Vector3(width,edge,z),new Vector3(width*.91f,lower,z)
            };
        }

        Vector3[][] sections=stations.Select(Section).ToArray();
        shell.SmoothLoft(sections);
        Cap(sections[0],Vector3.back);
        Cap(sections[sections.Length-1],Vector3.forward);
        void Cap(Vector3[] section,Vector3 forward)
        {
            var center = new Vector3(0,.378f,section[0].z);
            for(int i=0;i<section.Length;i++)
                shell.Triangle(center,section[i],section[(i+1)%section.Length],forward);
        }

        float backBase=estate?-1.73f:-1.26f;
        float backTop=estate?-1.56f:-.96f;
        float roof=estate?1.46f:1.34f;
        var topLeftFront = new Vector3(-.581f,roof-.082f,.24f);
        var topRightFront = new Vector3(.581f,roof-.082f,.24f);
        var topLeftBack = new Vector3(-.561f,roof-.085f,backTop);
        var topRightBack = new Vector3(.561f,roof-.085f,backTop);
        var bottomLeftFront = new Vector3(-.707f,.738f,.83f);
        var bottomRightFront = new Vector3(.707f,.738f,.83f);
        var bottomLeftBack = new Vector3(-.695f,.750f,backBase);
        var bottomRightBack = new Vector3(.695f,.750f,backBase);
        GlazedPanel(bottomLeftFront,bottomRightFront,topRightFront,topLeftFront,new Vector3(0,.48f,1),.074f);
        GlazedPanel(bottomRightBack,bottomLeftBack,topLeftBack,topRightBack,new Vector3(0,.44f,-1),.094f);
        BeveledBlock(paint,new Vector3(0,roof-.063f,(backTop+.25f)*.5f),
            new Vector3(1.23f,.157f,.43f-backTop),.073f);
        if(estate)
        {
            foreach(int side in new[]{-1,1})
                Tube("Cromo",new Vector3(side*.455f,roof+.053f,backTop+.15f),
                    new Vector3(side*.455f,roof+.053f,.15f),.021f,.018f,8);
        }
        foreach(int side in new[]{-1,1})
        {
            Vector3 f=side<0?bottomLeftFront:bottomRightFront;
            Vector3 b=side<0?bottomLeftBack:bottomRightBack;
            Vector3 ft=side<0?topLeftFront:topRightFront;
            Vector3 bt=side<0?topLeftBack:topRightBack;
            Vector3 outward=new Vector3(side,.28f,0);
            GlazedPanel(f,b,bt,ft,outward,.058f);
            var lo=Vector3.Lerp(f,b,estate?.41f:.50f);
            var hi=Vector3.Lerp(ft,bt,estate?.41f:.50f);
            var offset=Vector3.right*.018f*side;
            var pillar=Vector3.forward*.036f;
            Part("Caucho").Quad(lo-pillar+offset,lo+pillar+offset,hi+pillar+offset,hi-pillar+offset,outward);
            Tube("Cromo",f+offset,b+offset,.012f,.009f,6);
            Tube("Caucho",new Vector3(side*.68f,.795f,.63f),new Vector3(side*.87f,.86f,.67f),.024f,.027f,8);
            BeveledBlock(paint,new Vector3(side*.896f,.862f,.66f),new Vector3(.171f,.102f,.154f),.037f);
            BeveledBlock("Cristal automóvil",new Vector3(side*.900f,.861f,.591f),new Vector3(.135f,.073f,.016f),.012f);

            foreach(float door in new[]{.10f,-.75f})
            {
                BeveledBlock("Caucho",new Vector3(side*.824f,.656f,door),new Vector3(.011f,.047f,.153f),.014f);
                BeveledBlock("Cromo",new Vector3(side*.833f,.661f,door),new Vector3(.015f,.021f,.119f),.009f);
            }
            Tube("Caucho",new Vector3(side*.825f,.254f,-.77f),new Vector3(side*.825f,.254f,.77f),.018f,.018f,6);
            Part("Burdeos").Quad(new Vector3(side*.825f,.275f,-.34f),new Vector3(side*.825f,.275f,-.35f),
                new Vector3(side*.825f,.691f,-.358f),new Vector3(side*.825f,.691f,-.343f),outward);
            Wheel(side,-Axle);
            Wheel(side,Axle);
            WheelArch(side,-Axle,paint);
            WheelArch(side,Axle,paint);
            Tube("Caucho",new Vector3(side*.513f,.516f,1.992f),new Vector3(side*.513f,.516f,2.053f),.136f,.126f,24);
            Tube("Cromo",new Vector3(side*.513f,.516f,2.044f),new Vector3(side*.513f,.516f,2.070f),.116f,.111f,24);
            Tube("Difusor coche",new Vector3(side*.513f,.516f,2.066f),new Vector3(side*.513f,.516f,2.084f),.098f,.078f,24);
            BeveledBlock("Caucho",new Vector3(side*.585f,.523f,-2.021f),new Vector3(.247f,.165f,.053f),.032f);
            BeveledBlock("Piloto",new Vector3(side*.587f,.540f,-2.055f),new Vector3(.207f,.093f,.035f),.023f);
            BeveledBlock("Cornisa",new Vector3(side*.587f,.486f,-2.055f),new Vector3(.207f,.030f,.026f),.01f);
        }
        foreach(int sign in new[]{-1,1})
        {
            BeveledBlock("Caucho",new Vector3(0,.286f,sign*2.026f),new Vector3(1.37f,.145f,.183f),.06f);
            BeveledBlock("Cromo",new Vector3(0,.317f,sign*2.089f),new Vector3(1.32f,.055f,.085f),.023f);
            BeveledBlock("Forja",new Vector3(0,.377f,sign*2.067f),new Vector3(.342f,.110f,.070f),.015f);
            BeveledBlock("Cornisa",new Vector3(0,.377f,sign*2.110f),new Vector3(.304f,.083f,.019f),.01f);
        }
        BeveledBlock("Caucho",new Vector3(0,.528f,2.054f),new Vector3(.688f,.191f,.061f),.039f);
        for(int i=0;i<5;i++)
            Box("Cromo",0,.462f+i*.029f,2.091f,.607f,.012f,.014f);
        BeveledBlock("Bronce",new Vector3(0,.681f,1.887f),new Vector3(.065f,.042f,.083f),.016f);
        Tube("Cromo",new Vector3(-.512f,.116f,-1.91f),new Vector3(-.512f,.116f,-2.042f),.033f,.036f,12);
    }

    private void GlazedPanel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 direction,float inset)
    {
        var center=(a+b+c+d)*.25f;
        Part("Caucho").Quad(a,b,c,d,direction);
        var offset=direction*.011f;
        Part("Cristal automóvil").Quad(Vector3.Lerp(a,center,inset)+offset,Vector3.Lerp(b,center,inset)+offset,
            Vector3.Lerp(c,center,inset)+offset,Vector3.Lerp(d,center,inset)+offset,direction);
    }

    private void Wheel(int side,float z)
    {
        Vector3 At(float x) => new Vector3(side*x,TireHeight,z);
        Tube("Caucho",At(.653f),At(.689f),.286f,.342f,32);
        Tube("Caucho",At(.689f),At(.820f),.342f,.342f,32);
        Tube("Caucho",At(.820f),At(.872f),.342f,.291f,32);
        Tube("Forja",At(.868f),At(.879f),.221f,.221f,32);
        Tube("Cromo",At(.878f),At(.889f),.202f,.198f,32);
        Tube("Forja",At(.889f),At(.892f),.173f,.173f,32);
        for(int spoke=0;spoke<6;spoke++)
        {
            float angle=spoke*Mathf.PI/3;
            var vec=new Vector3(0,Mathf.Sin(angle),Mathf.Cos(angle));
            Tube("Cromo",At(.900f)+vec*.051f,At(.900f)+vec*.169f,.020f,.012f,8);
        }
        Tube("Cromo",At(.890f),At(.908f),.064f,.053f,18);
        Tube("Bronce",At(.906f),At(.911f),.026f,.024f,12);
    }

    private void WheelArch(int side,float z,string paint)
    {
        var shell=Part(paint);
        for(int i=0;i<16;i++)
        {
            Vector3 At(int step,float radius,float x)
            {
                float angle=step*Mathf.PI/16;
                return new Vector3(side*x,TireHeight+radius*Mathf.Sin(angle),z+radius*Mathf.Cos(angle));
            }
            var a=At(i,.372f,.830f); var b=At(i+1,.372f,.830f);
            var c=At(i+1,.416f,.821f); var d=At(i,.416f,.821f);
            shell.Quad(a,b,c,d,Vector3.right*side);
            Part("Caucho").Quad(a,At(i,.372f,.776f),At(i+1,.372f,.776f),b,Vector3.down);
        }
    }
}
