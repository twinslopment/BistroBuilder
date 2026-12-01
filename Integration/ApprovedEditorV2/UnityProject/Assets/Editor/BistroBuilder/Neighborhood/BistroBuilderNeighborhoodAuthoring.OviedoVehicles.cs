using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private void DeliveryVan()
    {
        const string orange="Naranja furgón", coffee="Café rotulación";
        VanShell(orange,1f);
        foreach(int side in new[]{-1,1})
        {
            float x=side*1.039f;
            Vector3 Point(float z,float y) => new Vector3(x,y,z);
            Vector3 Stripe(float z,float y) => Point(z,y)+Vector3.right*(side*.006f);
            Part(coffee).Quad(Point(-2.58f,.72f),Point(-.15f,.72f),Point(.99f,2.56f),Point(-2.74f,2.56f),Vector3.right*side);
            Part(orange).Quad(Stripe(-2.73f,.75f),Stripe(-1.95f,.75f),Stripe(-1.11f,2.56f),Stripe(-1.82f,2.56f),Vector3.right*side);
            OviedoLabel("CANDELAS",new Vector3(side*1.053f,1.83f,-.676f),1.57f,.35f,SignWhite,true,-90f*side);
            OviedoLabel("CAFÉ",new Vector3(side*1.054f,1.58f,-.676f),.92f,.20f,SignWhite,false,-90f*side);
            Ellipsoid(orange,new Vector3(side*1.050f,2.165f,-.81f),new Vector3(.010f,.153f,.105f),12,8);
        }
        Box(coffee,-.459f,1.665f,-2.831f,.91f,1.855f,.028f);
        Box(coffee,.453f,1.665f,-2.833f,.904f,1.855f,.028f);
        Ellipsoid(orange,new Vector3(.47f,1.463f,-2.862f),new Vector3(.425f,.713f,.031f),16,12);
        Ellipsoid(coffee,new Vector3(.547f,1.65f,-2.900f),new Vector3(.156f,.382f,.025f),12,10);
        OviedoLabel("CANDELAS",new Vector3(-.435f,2.16f,-2.858f),.79f,.305f,SignWhite,true);
    }

    private void ServiceVan()
    {
        VanShell("Blanco furgón",.87f);
        foreach(int side in new[]{-1,1})
            OviedoLabel("Liano",new Vector3(side*.919f,1.66f,-.91f),1.10f,.48f,InkBlue,true,-90f*side);
    }

    private void VanShell(string paint,float scale)
    {
        float[] z={-2.83f,-2.73f,-2.45f,-1.75f,-.84f,.35f,1.06f,1.35f,1.56f,1.88f,2.17f,2.43f,2.67f,2.83f};
        var sections = new Vector3[z.Length][];
        for(int index=0;index<z.Length;index++)
        {
            float zz=z[index];
            float top=zz<1.06f?2.67f:Mathf.Lerp(2.67f,1.19f,Mathf.InverseLerp(1.06f,2.48f,zz));
            if (index==0) top=2.56f;
            float taper=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.11f,2.87f,zz));
            float halfWidth=1.032f-.079f*taper-(index==0?.05f:0f);
            float wheel=Mathf.Min(Mathf.Abs(zz+1.66f),Mathf.Abs(zz-1.94f));
            float lower=wheel<.45f?.30f+Mathf.Sqrt(.45f*.45f-wheel*wheel):.285f;
            Vector3 Point(float x,float y) => new Vector3(x*halfWidth,y,zz)*scale;
            sections[index]=new[]
            {
                Point(-.91f,lower),Point(-1,lower+.085f),Point(-1,top-.27f),Point(-.953f,top-.089f),
                Point(-.84f,top),Point(.84f,top),Point(.953f,top-.089f),Point(1,top-.27f),Point(1,lower+.085f),Point(.91f,lower)
            };
        }
        Part(paint).SmoothLoft(sections);
        VehicleCap(paint,sections[0],Vector3.back);
        VehicleCap(paint,sections[sections.Length-1],Vector3.forward);
        Vector3 At(float x,float y,float z0) => new Vector3(x,y,z0)*scale;
        GlazedPanel(At(-.845f,1.42f,2.263f),At(.845f,1.42f,2.263f),
            At(.801f,2.593f,1.186f),At(-.801f,2.593f,1.186f),new Vector3(0,.82f,1f),.045f);
        foreach(int side in new[]{-1,1})
        {
            Vector3 Orient(float z0,float y) => At(side*1.038f,y,z0);
            GlazedPanel(Orient(.635f,1.388f),Orient(2.21f,1.359f),
                Orient(1.43f,2.394f),Orient(.637f,2.419f),Vector3.right*side,.082f);
            BeveledBlock("Forja oscura",At(side*1.129f,1.671f,1.84f),new Vector3(.252f,.245f,.151f)*scale,.045f);
            Tube("Caucho",At(side*.995f,1.572f,1.883f),At(side*1.162f,1.618f,1.877f),.021f,.019f,6);
            Box("Caucho",side*1.050f*scale,.888f*scale,-.527f*scale,.031f,.152f*scale,4.412f*scale);
            Box("Zinc",side*1.064f*scale,1.31f*scale,.674f*scale,.026f,.058f,.292f*scale);
            Box("Piloto",side*.914f*scale,1.19f*scale,-2.852f*scale,.161f*scale,.61f*scale,.081f);
            Box("Cornisa",side*.914f*scale,1.108f*scale,-2.896f*scale,.141f*scale,.143f*scale,.031f);
            VehicleWheel(side,1.94f*scale,scale,.332f*scale);
            VehicleWheel(side,-1.66f*scale,scale,.332f*scale);
        }
        BeveledBlock("Caucho",At(0,.539f,2.804f),new Vector3(1.87f,.255f,.216f)*scale,.079f);
        BeveledBlock("Caucho",At(0,.49f,-2.838f),new Vector3(1.956f,.28f,.234f)*scale,.066f);
        BeveledBlock("Forja oscura",At(0,.878f,2.839f),new Vector3(1.06f,.269f,.089f)*scale,.03f);
        for(int sign=-1;sign<=1;sign+=2)
            BeveledBlock("Difusor coche",At(sign*.72f,.972f,2.852f),new Vector3(.322f,.23f,.079f)*scale,.045f);
        Box("Caucho",0,1.48f*scale,-2.866f*scale,.042f,1.89f*scale,.027f);
        Box("Blanco rotulación",0,.683f*scale,-2.97f*scale,.281f*scale,.107f*scale,.022f);
    }

    private void BoxTruck(bool furniture)
    {
        string top=furniture?"Rojo reparto":"Blanco furgón";
        string lower=furniture?"Amarillo reparto":"Blanco furgón";
        float length=furniture?5.52f:4.94f;
        float far=-3.74f, near=far+length;
        float depth=(far+near)*.5f;
        BeveledBlock("Forja oscura",new Vector3(0,.36f,-.223f),new Vector3(1.98f,.36f,7.04f),.069f);
        BeveledBlock(top,new Vector3(0,2.151f,depth),new Vector3(2.39f,2.45f,length),.054f);
        Box(lower,0,1.073f,depth,2.412f,.476f,length+.019f);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*1.215f;
            float rotation=-90f*side;
            Vector3 At(float y,float z) => new Vector3(x,y,z);
            if (furniture)
            {
                OviedoLabel("Mueblería y Carpintería",At(2.92f,depth),length-.22f,.445f,SignWhite,false,rotation);
                OviedoLabel("Eladio",At(2.25f,depth),length-.28f,1.20f,SignWhite,true,rotation);
                OviedoLabel("MUEBLES A MEDIDA · COCINAS · PUERTAS",At(1.27f,depth),length-.36f,.272f,InkBlue,true,rotation);
            }
            else
            {
                float edge=near-.2f, onTail=far+.183f;
                Part("Foto de reparto").Quad(At(1.247f,onTail),At(1.247f,edge-.56f),At(2.90f,edge-.56f),At(2.90f,onTail),
                    Vector3.right*side,true);
                float x2=x+side*.007f;
                Part("Azul reparto").Quad(new Vector3(x2,1.381f,far+.033f),new Vector3(x2,1.554f,near-.032f),
                    new Vector3(x2,1.783f,near-.032f),new Vector3(x2,1.55f,far+.033f),Vector3.right*side);
                Box("Azul reparto",x2,2.883f,near-1.04f,.022f,.387f,1.53f);
                OviedoLabel("bofrost*",new Vector3(x2+side*.023f,2.88f,near-1.04f),1.48f,.398f,SignWhite,true,rotation);
            }
            Box("Zinc",side*1.201f,.821f,depth,.076f,.105f,length);
            Box("Zinc",side*1.208f,3.317f,depth,.094f,.092f,length);
            Box("Caucho",side*.972f,.599f,-2.08f,.22f,.105f,1.21f);
            VehicleWheel(side,-2.06f,1.09f,.244f);
            VehicleWheel(side,2.69f,1.045f,.244f);
        }
        foreach(int sign in new[]{-1,1})
        {
            Box("Zinc",sign*1.153f,2.134f,far-.028f,.096f,2.27f,.136f);
            Box("Piloto",sign*1.006f,.613f,far-.093f,.29f,.155f,.108f);
            Box("Cromo",sign*.604f,1.62f,far-.080f,.193f,.097f,.071f);
        }
        if(!furniture)
            Part("Foto de reparto").Quad(new Vector3(-1.064f,1.25f,far-.048f),new Vector3(1.064f,1.25f,far-.048f),
                new Vector3(1.064f,3.126f,far-.048f),new Vector3(-1.064f,3.126f,far-.048f),Vector3.back,true);
        Box("Zinc",0,2.13f,far-.067f,.09f,2.26f,.093f);
        Box("Caucho",0,.471f,far-.067f,2.32f,.18f,.24f);
        Box("Blanco rotulación",.12f,.578f,far-.196f,.37f,.098f,.049f);
        TruckCab(lower,near);
    }

    private void TruckCab(string paint,float bulkhead)
    {
        float rear=bulkhead+.032f;
        Vector3[][] cabin=new Vector3[5][];
        float[] z={rear,1.90f,2.39f,3.2f,3.77f};
        float[] y={2.99f,2.97f,2.81f,1.67f,1.14f};
        for(int i=0;i<z.Length;i++)
        {
            float width=1.058f-i*.018f, top=y[i];
            cabin[i]=new[]
            {
                new Vector3(-width*.87f,.51f,z[i]),new Vector3(-width,.65f,z[i]),new Vector3(-width,top-.23f,z[i]),
                new Vector3(-width*.86f,top,z[i]),new Vector3(-width*.68f,top+.032f,z[i]),
                new Vector3(width*.68f,top+.032f,z[i]),new Vector3(width*.86f,top,z[i]),
                new Vector3(width,top-.23f,z[i]),new Vector3(width,.65f,z[i]),new Vector3(width*.87f,.51f,z[i])
            };
        }
        Part(paint).SmoothLoft(cabin);
        VehicleCap(paint,cabin[cabin.Length-1],Vector3.forward);
        GlazedPanel(new Vector3(-.844f,1.755f,3.143f),new Vector3(.844f,1.755f,3.143f),
            new Vector3(.795f,2.788f,2.433f),new Vector3(-.795f,2.788f,2.433f),new Vector3(0,.64f,1),.042f);
        foreach(int side in new[]{-1,1})
        {
            float x=side*1.044f;
            GlazedPanel(new Vector3(x,1.56f,1.621f),new Vector3(x,1.56f,3.20f),
                new Vector3(x,2.729f,2.39f),new Vector3(x,2.743f,1.621f),Vector3.right*side,.043f);
            Box("Caucho",side*1.158f,1.90f,2.82f,.229f,.383f,.17f);
            Tube("Forja",new Vector3(x,1.70f,2.81f),new Vector3(side*1.201f,1.897f,2.815f),.024f,.021f,8);
            Box("Difusor coche",side*.718f,.975f,3.813f,.351f,.247f,.111f);
            Box("Cromo",side*1.041f,1.49f,1.832f,.047f,.066f,.188f);
        }
        BeveledBlock("Caucho",new Vector3(0,.602f,3.83f),new Vector3(2.02f,.29f,.23f),.06f);
        Box("Forja oscura",0,.922f,3.821f,.898f,.218f,.10f);
        for(int i=0;i<5;i++)
            Box("Cromo",0,.844f+i*.035f,3.879f,.82f,.013f,.039f);
    }

    private void VehicleCap(string material,Vector3[] ring,Vector3 outward)
    {
        var center=(ring[0]+ring[ring.Length/2])*.5f;
        for(int i=0;i<ring.Length;i++)
            Part(material).Triangle(center,ring[i],ring[(i+1)%ring.Length],outward);
    }

    private void VehicleWheel(int side,float z,float scale,float y)
    {
        Vector3 At(float x)=>new Vector3(side*x*scale,y,z);
        Tube("Caucho",At(.84f),At(.978f),.31f*scale,.383f*scale,30);
        Tube("Caucho",At(.978f),At(1.061f),.383f*scale,.33f*scale,30);
        Tube("Zinc",At(1.061f),At(1.072f),.224f*scale,.212f*scale,28);
        Tube("Forja oscura",At(1.073f),At(1.082f),.151f*scale,.151f*scale,23);
        Tube("Zinc",At(1.084f),At(1.121f),.093f*scale,.078f*scale,16);
        for(int bolt=0;bolt<6;bolt++)
        {
            float angle=bolt*Mathf.PI/3;
            var radial=new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle))*.123f*scale;
            Tube("Cromo",At(1.082f)+radial,At(1.095f)+radial,.022f*scale,.022f*scale,6);
        }
    }
}
