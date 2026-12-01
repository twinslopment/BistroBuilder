using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private static readonly Color InkBlue = new(.112f,.198f,.326f);
    private static readonly Color SignWhite = new(.89f,.88f,.81f);

    private void OviedoBrickBlock(float w,float d)
    {
        const float ground=3.8f, floor=2.81f;
        const int storeys=6;
        float top=ground+storeys*floor, face=-d*.5f;
        OviedoEnvelope(w,d,top,face,OviedoBrick);
        float[] widths={3.63f,3.38f,6.93f,3.39f,3.82f,3.95f,3.48f,7.51f,4.91f};
        float left=-w*.5f;
        for (int bay=0;bay<widths.Length;bay++)
        {
            float width=widths[bay], x=left+width*.5f;
            float z=face+(bay>=4?.34f:0f)+(bay==5?.13f:0f);
            if (bay==4)
            {
                Box(OviedoBrick,left+.024f,top*.5f,face+.178f,.143f,top,.44f);
                Box(OviedoHeader,left+.091f,ground-.135f,face+.131f,.207f,.119f,.55f);
            }
            for(int story=0;story<storeys;story++)
            {
                float y=ground+story*floor;
                bool terrace=story>0&&(bay is 2 or 7);
                if (terrace)
                    OviedoLoggia(x,y,z,width,floor,story+bay,OviedoBrick,false);
                else if (bay is 2 or 7)
                {
                    for(int n=-1;n<=1;n+=2)
                        OviedoWindowBay(x+n*width*.25f,y,z,width*.5f,floor,OviedoBrick,story*11+bay+n,true,false);
                }
                else
                    OviedoWindowBay(x,y,z,width,floor,OviedoBrick,story*17+bay,true,story>0);
                Box(OviedoHeader,x,y+.05f,z-.053f,width,.136f,.128f);
            }
            Box(OviedoBrick,x,top+.122f,z+.021f,width,.275f,.55f);
            Box(OviedoHeader,x,top+.291f,z-.078f,width,.115f,.649f);
            left+=width;
        }
        Box(OviedoHeader,-w*.25f,ground-.025f,face-.017f,w*.5f,.30f,.28f);
        Box(OviedoHeader,w*.25f,ground-.025f,face+.17f,w*.5f,.30f,.32f);
        Box(OviedoSlate,0,top+.427f,-.13f,w+.242f,.196f,d+.177f);
        for(int plant=0;plant<5;plant++)
        {
            float x=-w*.38f+plant*w*.175f;
            Box(OviedoGranite,x,top+.56f,2.7f,.88f,.291f,1.1f);
            Box("Zinc",x,top+.78f,2.7f,.62f,.35f,.72f);
        }
        // The recessed service bay, rental units and blue shop fascia sit below the continuous brick lintel.
        Shop(-17.74f,5.35f,face+.085f,ground,OviedoSlate,null,null,4,true);
        Shop(-12.43f,4.90f,face+.12f,ground,OviedoGranite,"TRASTEROS Y ALMACENES","DE ALQUILER",12);
        Shop(-6.96f,4.88f,face+.14f,ground,"Blanco rotulación","SmartLast","OVIEDO",22);
        Shop(-1.82f,4.86f,face+.14f,ground,"Azul rótulo","Controla tus trámites","GESTIONES Y SERVICIOS",31);
        Shop(3.40f,5.16f,face+.36f,ground,"Blanco rotulación","SOLUCIONES A MEDIDA","GESTIÓN Y CONSULTORÍA",41);
        Shop(8.55f,4.63f,face+.35f,ground,OviedoGranite,null,null,48,true);
        Shop(13.95f,5.53f,face+.37f,ground,OviedoSlate,"ALMACÉN","ENTRADA DE MERCANCÍAS",51);
        Shop(18.66f,3.64f,face+.37f,ground,OviedoGranite,"LOCAL","",55);
        foreach(float x in new[]{-20.26f,-15.04f,-9.85f,-4.48f,.78f,5.94f,11.08f,16.85f,20.34f})
            Box(OviedoBrick,x,1.74f,face+(x>.3f?.35f:.121f),.37f,3.46f,.54f);
        float cableY=ground+.102f;
        Tube("Caucho",new Vector3(-20.46f,cableY,face-.158f),new Vector3(.82f,cableY,face-.158f),.021f,.022f,6);
        Tube("Caucho",new Vector3(.82f,cableY,face-.158f),new Vector3(20.34f,cableY+.003f,face+.176f),.021f,.021f,6);
        for (int i=-4;i<=4;i++)
            Box("Caucho",i*4.63f,cableY+.052f,face+(i>0?.14f:-.16f),.205f,.153f,.13f);
    }

    private void OviedoEnvelope(float w,float d,float top,float face,string wall)
    {
        Box(wall,0,top*.50f,(face+1.65f+d*.5f)*.5f,w,top,d-1.65f);
        float sideWidth=.38f;
        Box(wall,-w*.5f+sideWidth*.5f,top*.50f,face+.76f,sideWidth,top,1.63f);
        Box(wall,w*.5f-sideWidth*.5f,top*.50f,face+.76f,sideWidth,top,1.63f);
        Box(OviedoGranite,0,.14f,d*.5f-.008f,w+.028f,.29f,.096f);
        for(int direction=-1;direction<=1;direction+=2)
        {
            float x=direction*w*.5f;
            for (float y=5.8f;y<top-.85f;y+=2.81f)
            for (int bay=0;bay<4;bay++)
            {
                float z=-d*.295f+bay*d*.188f;
                Box(OviedoMetal,x+direction*.023f,y,z,.092f,1.42f,1.76f);
                Box((bay+Mathf.RoundToInt(y))%5==0?"Vidrio encendido":OviedoWindow,
                    x+direction*.073f,y,z,.024f,1.24f,1.59f);
                Box(OviedoMetal,x+direction*.095f,y,z,.038f,1.26f,.044f);
                Box(OviedoGranite,x+direction*.071f,y-.738f,z,.22f,.096f,1.85f);
            }
        }
        for (float y=5.8f;y<top-.8f;y+=2.81f)
        for (float x=-w*.40f;x<w*.45f;x+=3.1f)
        {
            Box(OviedoMetal,x,y,d*.5f+.025f,1.94f,1.41f,.098f);
            Box(Mathf.RoundToInt(x+y)%4==0?"Vidrio encendido":OviedoWindow,x,y,d*.5f+.081f,1.72f,1.23f,.031f);
            Box(OviedoGranite,x,y-.75f,d*.5f+.059f,2.04f,.10f,.214f);
        }
    }

    private void OviedoWindowBay(float x,float y,float face,float w,float floor,string wall,int seed,bool brick,bool shutters=true)
    {
        float aperture=Mathf.Min(w-.62f,w*(w>4.42f?.71f:.76f));
        const float sill=.82f, open=1.43f;
        float head=floor-sill-open;
        Box(wall,x,y+sill*.5f,face+.316f,w,sill,.65f);
        Box(wall,x,y+floor-head*.5f,face+.316f,w,head,.65f);
        foreach(int side in new[]{-1,1})
            Box(wall,x+side*(w+aperture)*.25f,y+sill+open*.5f,face+.316f,(w-aperture)*.5f,open,.65f);
        if (brick)
            Box(OviedoHeader,x,y+sill+open+.079f,face-.024f,aperture+.354f,.145f,.113f);
        Box(OviedoGranite,x,y+sill-.038f,face+.052f,aperture+.126f,.077f,.325f);
        OviedoGlazing(x,y+sill,face+.246f,aperture,open,seed,shutters);
    }

    private void OviedoGlazing(float x,float y,float z,float width,float height,int seed,bool shutters=true)
    {
        Box(OviedoSlate,x,y+height*.5f,z+.279f,width,height,.061f);
        float glassW=width-.133f, glassH=height-.103f;
        bool lit=(seed+133)%8==2;
        string pane=lit?"Vidrio encendido":seed%4==0?"Vidrio comercial":OviedoWindow;
        Box(pane,x,y+height*.5f,z+.091f,glassW,glassH,.028f);
        bool curtain=!lit&&seed%3!=1;
        if (curtain)
        {
            float left=x-glassW*.5f+.031f;
            float cover=glassW*(seed%3==0?.925f:.43f);
            int pleats=Mathf.Max(4,Mathf.RoundToInt(cover/.117f));
            for(int i=0;i<pleats;i++)
            {
                float span=cover/pleats;
                string cloth=i%5==1?"Visillo claro":OviedoCurtain;
                Box(cloth,left+(i+.5f)*span,y+height*.5f,z+.068f-Mathf.Sin(i*2f)*.007f,span*.83f,glassH-.036f,.017f);
            }
        }
        string metal=seed%6==3?"Zinc":OviedoMetal;
        foreach(int side in new[]{-1,1})
        {
            Box(metal,x+side*(width-.058f)*.5f,y+height*.5f,z,.059f,height,.092f);
            Box(metal,x,y+height*.5f+side*(height-.056f)*.5f,z,width,.059f,.095f);
        }
        int divisions=width>2.46f?3:2;
        for(int split=1;split<divisions;split++)
            Box(metal,x-width*.5f+split*width/divisions,y+height*.5f,z-.004f,.056f,height,.087f);
        if (seed%5!=1)
            Box(metal,x,y+height*.323f,z-.006f,width,.052f,.081f);
        float roller=(seed%7) switch { 0=>.93f, 1=>.65f, 3=>.35f, 4=>.15f, _=>0f };
        if (shutters && roller>.03f)
        {
            float rollHeight=height*roller;
            Box(OviedoRoller,x,y+height-rollHeight*.5f-.036f,z-.037f,width-.088f,rollHeight,.031f);
            Box(OviedoMetal,x,y+height-rollHeight-.04f,z-.06f,width-.097f,.035f,.026f);
        }
    }

    private void OviedoLoggia(float x,float y,float face,float w,float floor,int seed,string wall,bool white)
    {
        float pillar=white?.355f:.555f, bottom=white?.225f:.46f;
        const float recess=1.59f;
        float front=face-(white?.25f:.44f);
        Box(white?"Blanco rotulación":wall,x,y+bottom*.48f,front+.21f,w,bottom,.51f);
        Box(white?"Blanco rotulación":OviedoHeader,x,y+floor-.117f,front+.15f,w,.221f,.593f);
        Box(OviedoSlate,x,y+bottom-.033f,face+recess*.5f,w,.123f,recess);
        Box(OviedoSlate,x,y+floor-.29f,face+recess*.38f,w,.152f,recess+.192f);
        foreach(int side in new[]{-1,1})
            Box(wall,x+side*(w*.5f-pillar*.5f),y+floor*.50f,face+recess*.46f,pillar,floor,recess+.22f);
        Box(wall,x,y+floor*.50f,face+recess+.30f,w,floor,.21f);
        for(int side=-1;side<=1;side+=2)
            OviedoGlazing(x+side*w*.225f,y+bottom+.065f,face+recess-.052f,w*.417f,floor-bottom-.386f,seed+side*5);
        float railY=y+bottom+.26f;
        string rail=white?"Zinc":"Latón envejecido";
        Box(rail,x,railY+.302f,front+.164f,w-2f*pillar,.054f,.047f);
        Box(rail,x,railY-.225f,front+.166f,w-2f*pillar,.041f,.042f);
        int count=Mathf.CeilToInt((w-2*pillar)/.106f);
        for(int n=0;n<=count;n++)
        {
            float bar=x+(w-2f*pillar)*((float)n/count-.5f);
            Box(rail,bar,railY+.04f,front+.169f,.021f,.536f,.026f);
        }
        if(seed%3==1)
        {
            Box("Adoquín rojo",x+w*.26f,y+bottom+.124f,face+.325f,.47f,.29f,.25f);
            Part("Olivo").SmoothCrown(new Vector3(x+w*.26f,y+bottom+.345f,face+.325f),
                new Vector3(.26f,.18f,.17f),seed,8,5);
        }
    }

    private void OviedoApartments(float w,float d,int storeys,string wall,bool balconies,bool shops,bool gallery=false)
    {
        const float ground=3.44f, floor=2.73f;
        float top=ground+storeys*floor, face=-d*.5f;
        OviedoEnvelope(w,d,top,face,wall);
        int bayCount=Mathf.Max(3,Mathf.RoundToInt(w/3.12f));
        float pitch=w/bayCount;
        for(int i=0;i<bayCount;i++)
        {
            float x=(i-(bayCount-1)*.5f)*pitch;
            float step=i==bayCount-1&&wall==OviedoSand?-.48f:0f;
            for(int j=0;j<storeys;j++)
            {
                float y=ground+j*floor;
                int seed=j*7+i*21;
                if (gallery)
                {
                    Box("Blanco rotulación",x,y+.19f,face-.339f,pitch,.38f,.894f);
                    Box("Blanco rotulación",x,y+floor-.064f,face-.339f,pitch,.151f,.894f);
                    OviedoGlazing(x,y+.38f,face-.746f,pitch-.153f,floor-.522f,seed+4);
                }
                else if (balconies&&(i%3==1||w<13&&i==2)&&j>0)
                    OviedoLoggia(x,y,face+step,pitch,floor,seed,wall,true);
                else
                {
                    OviedoWindowBay(x,y,face+step,pitch,floor,wall,seed,wall!=OviedoSlate);
                    if (balconies)
                        Box("Blanco rotulación",x,y+.43f,face+step-.096f,pitch,.307f,.214f);
                }
            }
            if (shops)
                Shop(x,pitch-.10f,face,ground,OviedoSlate,i==1?"CAFETERÍA":i==0?"COMERCIO":null,"",i*11,i%4==3);
            else
                Shop(x,pitch-.12f,face,ground,OviedoGranite,null,null,i*11,i==0);
        }
        RoofOviedo(w,d,top,wall=="Marfil");
        if (wall==OviedoSand)
        {
            Box(OviedoSlate,w*.5f-.99f,ground-.31f,face-.095f,1.98f,.46f,.44f);
            for (int story=0;story<storeys;story++)
            {
                float y=ground+story*floor;
                Box(OviedoSlate,w*.5f-1.05f,y+.292f,face-.65f,2.04f,.558f,1.53f);
                Box(OviedoGranite,w*.5f-1.05f,y+.65f,face-1.315f,2.07f,.158f,.14f);
                if(story%3!=1)
                    OviedoGlazing(w*.5f-1.05f,y+.72f,face-1.335f,1.95f,1.47f,story+4);
            }
        }
    }

    private void RoofOviedo(float w,float d,float y,bool pitched)
    {
        if (pitched)
        {
            Roof(w,d,y,"Pizarra",4);
            return;
        }
        Box(OviedoSlate,0,y+.16f,0,w+.11f,.32f,d+.12f);
        Box("Blanco rotulación",0,y+.57f,-d*.5f+.06f,w+.08f,.79f,.186f);
        Box("Zinc",0,y+.988f,-d*.5f+.06f,w+.132f,.095f,.254f);
        Box(OviedoGranite,-w*.25f,y+.71f,d*.17f,1.63f,1.31f,2.14f);
    }

    private void OviedoCornerHouse(float w,float d,bool green)
    {
        const float ground=3.50f, floor=2.79f;
        int floors=green?6:7;
        float top=ground+floor*floors, face=-d*.5f;
        string wall=green?"Ladrillo Oviedo tostado":OviedoSand;
        OviedoEnvelope(w,d,top,face,wall);
        int count=5;
        float width=w/count;
        for (int j=0;j<floors;j++)
        {
            float y=ground+j*floor;
            for(int i=0;i<count;i++)
            {
                float x=(i-2)*width;
                OviedoWindowBay(x,y,face,width,floor,j==0?OviedoSlate:wall,j*7+i,true);
                if(j%2==1)
                    Box(wall,x,y+.223f,face-.39f,width,.44f,.87f);
            }
        }
        Box(wall,0,ground-.24f,face-.54f,w+.24f,.43f,1.18f);
        for(int i=-2;i<=2;i++)
        {
            if (green)
                Shop(i*width,width-.11f,face,ground,"Verde local",i==0?"ROSTICERÍA":i==1?"ALAMEDA":null,"",i+20);
            else
                ClosedShop(i*width,width-.07f,face,ground);
        }
        if (green)
        {
            Box("Pintura amarilla",w*.34f,ground+.216f,face-.37f,1.38f,.72f,.13f);
            OviedoLabel("ALAMEDA",new Vector3(w*.34f,ground+.217f,face-.447f),1.27f,.56f,new Color(.16f,.17f,.10f),true);
        }
        RoofOviedo(w,d,top,false);
    }

    private void ClosedShop(float x,float w,float face,float height)
    {
        Box(OviedoGranite,x,height*.5f,face+.202f,w,height,.80f);
        Box("Persiana azul",x,1.35f,face-.253f,w-.34f,2.39f,.131f);
        for (int row=0;row<22;row++)
            Box(OviedoSlate,x,.23f+row*.104f,face-.324f,w-.38f,.019f,.023f);
        Box("Blanco rotulación",x,2.83f,face-.282f,w-.18f,.551f,.082f);
    }

    private void Shop(float x,float w,float face,float height,string material,string title,string subtitle,int seed,bool recess=false)
    {
        float opening=Mathf.Max(.76f,w-.37f);
        const float lintel=.635f;
        float glassHeight=height-lintel-.35f;
        string frame=material=="Verde local"?"Verde local":seed%3==0?OviedoMetal:"Zinc";
        Box(OviedoSlate,x,glassHeight*.51f,face+(recess?1.32f:.391f),opening,glassHeight+.054f,.20f);
        foreach(int side in new[]{-1,1})
            Box(material,x+side*(w+opening)*.25f,(height-lintel)*.50f,face+.24f,(w-opening)*.5f,height-lintel,.69f);
        Box(material,x,height-lintel*.57f-.07f,face-.079f,w,lintel,.195f);
        Box(OviedoGranite,x,.032f,face-.194f,opening,.066f,.63f);
        if(!recess)
        {
            Box("Vidrio comercial",x,.096f+glassHeight*.5f,face+.129f,opening-.052f,glassHeight,.046f);
            int panels=w>3.5f?4:2;
            for(int n=0;n<=panels;n++)
            {
                float rail=x+opening*((float)n/panels-.5f);
                Box(frame,rail,.088f+glassHeight*.5f,face+.058f,.078f,glassHeight+.078f,.144f);
            }
            Box(frame,x,glassHeight+.10f,face+.049f,opening,.093f,.146f);
            Box(frame,x,.169f,face+.053f,opening,.078f,.145f);
            Box(OviedoGranite,x,.33f,face+.017f,opening,.35f,.089f);
            Box("Cromo",x-.178f,1.03f,face-.032f,.031f,.37f,.083f);
            if (seed%3==0 || seed==12)
            {
                float side=x-opening*.305f;
                for(int poster=0;poster<3;poster++)
                {
                    string tint=poster==0?"Blanco rotulación":poster==1?"Azul reparto":"Losa rosada";
                    Box(tint,side+(poster%2)*opening*.128f,.97f+poster*.48f,face+.090f,opening*.147f,.324f,.016f);
                }
            }
            if (seed==12)
            {
                Box("Blanco rotulación",x-opening*.331f,1.426f,face+.055f,opening*.306f,2.073f,.035f);
                OviedoLabel("TRASTEROS",new Vector3(x-opening*.331f,2.20f,face+.032f),opening*.289f,.226f,InkBlue,true);
                for(int icon=0;icon<3;icon++)
                    Tube("Azul reparto",new Vector3(x-opening*.423f+icon*.304f,1.91f,face+.034f),
                        new Vector3(x-opening*.423f+icon*.304f,1.91f,face+.025f),.068f,.064f,16);
                for(int line=0;line<5;line++)
                    Box(line%2==0?"Azul reparto":"Pintura amarilla",x-opening*.339f,.62f+line*.142f,face+.013f,.84f,.087f,.024f);
            }
            if (seed is 22 or 31)
            {
                Box(seed==22?"Blanco rotulación":"Azul reparto",x+opening*.165f,1.72f,face+.080f,opening*.147f,.29f,.016f);
                Box(seed==22?"Pintura amarilla":"Blanco rotulación",x-opening*.26f,1.58f,face+.079f,opening*.147f,.307f,.018f);
            }
        }
        if (title==null)
            return;
        Color ink=material=="Azul rótulo"||material==OviedoSlate||material=="Verde local"?SignWhite:InkBlue;
        OviedoLabel(title,new Vector3(x,height-.342f,face-.181f),w-.17f,.39f,ink,true);
        if (!string.IsNullOrEmpty(subtitle))
            OviedoLabel(subtitle,new Vector3(x,height-.548f,face-.181f),w-.22f,.21f,ink);
    }
}
