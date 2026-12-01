using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private static float NorthCurb(float x)
    {
        float sweep = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-23f,19f,x));
        return 16.40f+2.83f*sweep+.48f*Mathf.Sin((x+5f)*.082f);
    }

    private void BuildOviedoGround()
    {
        Begin("Calzada de Miguel Ángel Blanco");
        const int segments=144;
        const float start=-66f, end=70f;
        for (int i=0;i<segments;i++)
        {
            float x0=Mathf.Lerp(start,end,(float)i/segments);
            float x1=Mathf.Lerp(start,end,(float)(i+1)/segments);
            float curb0=NorthCurb(x0), curb1=NorthCurb(x1);
            QuadOnGround("Asfalto",x0,x1,10.18f,10.18f,curb0,curb1,-.157f);
            QuadOnGround("Asfalto oscuro",x0,x1,curb0-.43f,curb1-.43f,curb0,curb1,-.154f);
            QuadOnGround("Pintura amarilla",x0,x1,curb0-.208f,curb1-.208f,curb0-.108f,curb1-.108f,-.151f);
            QuadOnGround(OviedoGranite,x0,x1,curb0,curb1,curb0+.224f,curb1+.224f,-.007f);
            Part(OviedoGranite).Quad(new Vector3(x0,-.157f,curb0),new Vector3(x1,-.157f,curb1),
                new Vector3(x1,-.007f,curb1),new Vector3(x0,-.007f,curb0),Vector3.back);
            QuadOnGround("Losa rosada",x0,x1,curb0+.224f,curb1+.224f,curb0+.668f,curb1+.668f,-.007f);
        }
        for (float x=22f;x<65;x+=4.6f)
        {
            Box("Marca vial",x,-.149f,14.52f,1.95f,.008f,.105f);
            Box("Marca vial",x+1.38f,-.148f,12.19f,.085f,.008f,.68f);
        }
        for (int stripe=0;stripe<9;stripe++)
            Box("Marca vial",-43.4f+.46f*(stripe%2),-.149f,10.63f+stripe*.66f,2.22f,.009f,.303f);
        Box("Marca vial",22.4f,-.147f,13.22f,1.38f,.008f,.13f,35);
        Box("Marca vial",22.4f,-.146f,13.22f,1.38f,.008f,.13f,-35);
        LampDrain(-5.2f,NorthCurb(-5.2f)-.38f,90);
        LampDrain(7.8f,NorthCurb(7.8f)-.38f,90);

        Begin("Pavimento de la plaza y aceras");
        for (int i=0;i<segments;i++)
        {
            float x0=Mathf.Lerp(start,end,(float)i/segments);
            float x1=Mathf.Lerp(start,end,(float)(i+1)/segments);
            QuadOnGround("Junta",x0,x1,NorthCurb(x0)+.67f,NorthCurb(x1)+.67f,31.6f,31.6f,-.016f);
        }
        const float width=.66f, depth=.65f;
        for (int col=0;col<196;col++)
        {
            float x=-63+col*width;
            float edge=NorthCurb(x)+.660f;
            for(int row=0;row<25;row++)
            {
                float z=16.31f+(row+.5f)*depth;
                if (z-depth*.48f<edge || z>31.2f)
                    continue;
                if(x>-15.3f&&x<21.8f&&z<24.3f)
                    continue;
                int tone=(2*col+13*row+col*row)%31;
                string stone=tone<25?"Piedra clara":tone<29?"Piedra media":"Piedra tostada";
                PavingStone(stone,x,z,width,depth);
            }
        }
        OviedoCobbles(-15.65f,22.25f,24.24f);
        Box("Losa rosada",-15.42f,-.004f,21.90f,.59f,.013f,5.20f);
        Box("Losa rosada",20.99f,-.004f,22.92f,.68f,.013f,3.15f);
        Box("Losa rosada",2.98f,-.003f,24.38f,37.02f,.013f,.52f);
        Box("Losa rosada",-.39f,-.002f,21.63f,26.9f,.011f,.59f,-5);
        Box("Marca vial",-10.3f,.0006f,22.75f,.93f,.006f,.105f,19);
        Box("Marca vial",-10.3f,.0010f,22.75f,.93f,.006f,.105f,-71);
        Pavement(-28.6f,33.77f,12.45f,17.2f,false);
        Pavement(0,10.14f,20f,.27f,true);
        Pavement(38.3f,10.0f,52.0f,1.65f,true);
        Pavement(-31.7f,9.85f,40.6f,1.79f,true);
        foreach (float x in new[] { -29.0f,-20.9f,-11.2f,-5.6f,2.6f,10.9f,19.6f,29.2f,39.7f,50.8f })
        {
            float z=NorthCurb(x)+1.19f;
            Tube(OviedoSlate,new Vector3(x,-.013f,z),new Vector3(x,.003f,z),.34f,.324f,20);
            Tube("Forja",new Vector3(x,.003f,z),new Vector3(x,.004f,z),.264f,.264f,20);
            for(int slot=-3;slot<=3;slot++)
                Box("Zinc",x+slot*.06f,.004f,z,.013f,.003f,.337f);
        }

        Begin("Aceras laterales del restaurante");
        Pavement(-11.455f,0,2.91f,20,false);
        Pavement(11.455f,0,2.91f,20,false);
        Pavement(0,-11.40f,25.77f,2.78f,true);
        Box("Asfalto",0,-.229f,-16.49f,96,.13f,7.22f);
        Box("Bordillo",0,-.075f,-12.8f,26.28f,.15f,.17f);
        Box("Bordillo",0,-.075f,-20.20f,91,.15f,.19f);
        Pavement(0,-21.36f,92,2.21f,true);
        for(int index=-11;index<=11;index++)
            Box("Marca vial",index*3.9f,-.157f,-16.42f,1.76f,.013f,.10f);
    }

    private void QuadOnGround(string material,float x0,float x1,float near0,float near1,
        float far0,float far1,float y)
    {
        Part(material).Quad(new Vector3(x0,y,near0),new Vector3(x1,y,near1),
            new Vector3(x1,y,far1),new Vector3(x0,y,far0),Vector3.up);
    }

    private void OviedoCobbles(float left,float right,float far)
    {
        const float dx=.262f,dz=.143f;
        for (int r=0;r<59;r++)
        {
            float z=15.91f+r*dz;
            if(z>far) break;
            for (int c=0;c<(right-left)/dx;c++)
            {
                float x=left+(.5f+(r%2)*.5f+c)*dx;
                if (z<NorthCurb(x)+.65f)
                    continue;
                int tone = (r*67+c*31+r*c*13)%23;
                string stone=tone<17?"Adoquín gris":tone<20?"Adoquín gris claro":"Adoquín gris oscuro";
                if (Mathf.Abs(x+4.3f-.49f*(z-17f))<1.28f)
                    stone="Adoquín gris oscuro";
                float y=-.0018f+(tone%3)*.0007f;
                QuadOnGround(stone,x-dx*.482f,x+dx*.482f,z-dz*.478f,z-dz*.478f,z+dz*.478f,z+dz*.478f,y);
            }
        }
    }

    private void OviedoSquareFurniture()
    {
        Bench(-15.3f,19.72f,4);
        Bench(-23.7f,24.75f,112);
        Bench(-30.1f,35.6f,81);
        DecorativePot(1.08f,18.90f,.96f);
        DecorativePot(-25.6f,27.86f,.8f);
        DecorativePot(16.2f,26.05f,.9f);
        ShrubBed(-17.5f,23.34f,8.95f,1.14f);
        ShrubBed(-22.05f,24.74f,1.17f,3.07f);
        ShrubBed(-37.85f,41.3f,4.05f,1.21f);
        for(int index=0;index<3;index++)
        {
            float x=-20.6f+index*2.52f;
            float z=25.35f+Mathf.Sin(index)*.35f;
            CafeUmbrella(x,z,2.61f);
            CafeTable(x,z);
            CafeTable(x+.43f,z+1.14f);
        }
        CafeUmbrella(-31.1f,37.23f,2.42f);
        CafeTable(-31.1f,37.23f);
        NoEntryPole(-20.65f,21.93f);
        for(int index=0;index<5;index++)
            Bollard(-15.13f,22.33f+index*.8f);
        Tree(-36.2f,40.8f,.94f,false);
        Tree(-41.6f,47.2f,1.14f,false);
        Tree(43.55f,23.21f,.99f,false);
        Tree(53.6f,23.05f,1.12f,false);
        Tree(37.1f,11.32f,.92f,false);
        Tree(49.5f,11.25f,1.02f,false);
    }

    private void CafeUmbrella(float x,float z,float span)
    {
        var apex=new Vector3(x,3.05f,z);
        Tube("Forja",new Vector3(x,.05f,z),apex,.027f,.023f,8);
        Vector3 Edge(int point)
        {
            float angle=(point+.5f)*Mathf.PI*.25f;
            return new Vector3(x+Mathf.Sin(angle)*span*.5f,2.59f,z+Mathf.Cos(angle)*span*.5f);
        }
        for(int i=0;i<8;i++)
        {
            var a=Edge(i);var b=Edge(i+1);
            Part("Lona terraza").Triangle(apex,a,b,Vector3.up);
            Part("Lona terraza").Triangle(apex,b,a,Vector3.down);
            Part("Lona terraza").Quad(a,b,b+Vector3.down*.117f,a+Vector3.down*.117f,(a+b)*.5f-apex);
            Tube("Zinc",apex+Vector3.down*.034f,a+Vector3.down*.006f,.009f,.008f,5);
        }
    }

    private void CafeTable(float x,float z)
    {
        Tube("Forja",new Vector3(x,0,z),new Vector3(x,.746f,z),.040f,.04f,10);
        Tube("Piedra media",new Vector3(x,.739f,z),new Vector3(x,.779f,z),.34f,.34f,18);
        for(int i=0;i<3;i++)
        {
            float angle=i*2.094f+.43f;
            float xx=x+Mathf.Sin(angle)*.53f, zz=z+Mathf.Cos(angle)*.53f;
            BeveledBlock("Arena",new Vector3(xx,.442f,zz),new Vector3(.36f,.049f,.35f),.017f,angle*Mathf.Rad2Deg);
            Vector3 back=new Vector3(xx+Mathf.Sin(angle)*.142f,.68f,zz+Mathf.Cos(angle)*.142f);
            BeveledBlock("Piedra media",back,new Vector3(.37f,.26f,.06f),.021f,angle*Mathf.Rad2Deg);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 at=new Vector3(xx+Mathf.Cos(angle)*side*.12f,.02f,zz-Mathf.Sin(angle)*side*.12f);
                Tube("Forja",at,at+Vector3.up*.67f,.016f,.014f,6);
            }
        }
    }

    private void DecorativePot(float x,float z,float scale)
    {
        BeveledBlock("Forja oscura",new Vector3(x,.304f*scale,z),new Vector3(.82f,.60f,.78f)*scale,.065f*scale);
        Box("Forja",x,.615f*scale,z,.86f*scale,.068f*scale,.81f*scale);
        Box("Tierra",x,.65f*scale,z,.73f*scale,.013f,.70f*scale);
        foreach(int sign in new[]{-1,1})
        {
            Box("Latón envejecido",x+sign*.294f*scale,.313f*scale,z-.405f*scale,.034f*scale,.41f*scale,.018f);
            Ellipsoid("Latón envejecido",new Vector3(x+sign*.329f*scale,.309f*scale,z-.413f*scale),
                new Vector3(.043f,.072f,.022f)*scale,7,5);
        }
        Ellipsoid("Latón envejecido",new Vector3(x,.33f*scale,z-.405f*scale),new Vector3(.112f,.149f,.021f)*scale,9,5);
        for(int i=0;i<6;i++)
        {
            float radius=(.284f-i*.031f)*scale;
            Part(i%3==0?"Hoja fresca":"Hoja oscura").SmoothCrown(new Vector3(x,(.77f+i*.139f)*scale,z),new Vector3(radius,.21f*scale,radius),i*1.7f,12,6);
        }
    }

    private void NoEntryPole(float x,float z)
    {
        Tube("Forja",new Vector3(x,0,z),new Vector3(x,2.73f,z),.036f,.033f,12);
        Tube("Zinc",new Vector3(x,2.43f,z-.048f),new Vector3(x,2.43f,z+.026f),.356f,.356f,32);
        Tube("Rojo señal",new Vector3(x,2.43f,z-.056f),new Vector3(x,2.43f,z-.049f),.335f,.335f,32);
        Box("Marca vial",x,2.43f,z-.058f,.486f,.099f,.012f);
    }

    private void OviedoLantern(float x,float z,float yaw)
    {
        Quaternion turn=Quaternion.Euler(0,yaw,0);
        Vector3 At(float cross,float y,float depth=0) => new Vector3(x,y,z)+turn*new Vector3(cross,0,depth);
        var baseAt=At(0,.125f);
        BeveledBlock(OviedoGranite,baseAt,new Vector3(.625f,.25f,.625f),.034f,yaw);
        Tube("Forja oscura",At(0,.23f),At(0,.473f),.268f,.222f,12);
        Tube("Forja oscura",At(0,.47f),At(0,1.33f),.168f,.106f,14);
        Tube("Forja oscura",At(0,1.33f),At(0,4.29f),.085f,.052f,14);
        Tube("Forja oscura",At(0,4.24f),At(0,4.72f),.068f,.024f,9);
        Ellipsoid("Forja oscura",At(0,4.47f),new Vector3(.092f,.16f,.090f),10,6);
        foreach (int side in new[]{-1,1})
        {
            for(int segment=0;segment<12;segment++)
            {
                Vector3 Hook(int step)
                {
                    float angle=step*Mathf.PI/12f;
                    return At(side*(.35f-.35f*Mathf.Cos(angle)),4.06f-.145f*Mathf.Sin(angle));
                }
                Tube("Forja oscura",Hook(segment),Hook(segment+1),.035f,.033f,7);
            }
            float arm=side*.70f;
            Tube("Forja oscura",At(arm,4.02f),At(arm,4.32f),.048f,.086f,9);
            Tube("Forja oscura",At(arm,4.29f),At(arm,4.37f),.126f,.139f,8);
            Tube("Difusor",At(arm,4.37f),At(arm,4.75f),.134f,.215f,8);
            Tube("Forja oscura",At(arm,4.75f),At(arm,4.87f),.229f,.117f,12);
            Tube("Forja oscura",At(arm,4.87f),At(arm,5.004f),.093f,.017f,10);
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f;
                Tube("Forja oscura",At(arm+Mathf.Cos(angle)*.144f,4.35f,Mathf.Sin(angle)*.144f),
                    At(arm+Mathf.Cos(angle)*.224f,4.77f,Mathf.Sin(angle)*.224f),.012f,.012f,5);
            }
            var lamp=new GameObject("Farola de dos brazos");
            lamp.transform.SetParent(group,false);
            lamp.transform.localPosition=At(arm,4.37f);
            lamp.transform.localRotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
            Light light=lamp.AddComponent<Light>();
            light.type=LightType.Spot;
            light.spotAngle=121f;
            light.innerSpotAngle=79f;
            light.color=new Color(1,.74f,.47f);
            light.range=12f;
            light.intensity=0f;
            light.enabled=false;
            lights.Add(light);
        }
    }
}
