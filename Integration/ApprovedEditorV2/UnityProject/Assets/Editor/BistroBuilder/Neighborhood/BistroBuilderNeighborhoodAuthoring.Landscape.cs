using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private void Courtyard(float x,float z,bool horizontal)
    {
        float across = horizontal ? Mathf.Sign(z) : Mathf.Sign(x);
        Vector3 At(float along, float outward)
        {
            return horizontal ? new Vector3(x+along,0,z+outward*across) : new Vector3(x+outward*across,0,z+along);
        }

        var lawn=At(0,4.5f);
        Box("Hierba",lawn.x,.014f,lawn.z,horizontal?25.65f:8.85f,.09f,horizontal?8.85f:25.65f);
        var walk=At(0,2.7f);
        Box("Grava",walk.x,.064f,walk.z,horizontal?24.8f:1.85f,.015f,horizontal?1.85f:24.8f);
        var border=At(0,7.5f);
        Box("Bordillo",border.x,.14f,border.z,horizontal?25.4f:.21f,.20f,horizontal?.21f:25.4f);
        for(int i=-2;i<=2;i++)
        {
            var hedge=At(i*4.65f,6.9f);
            ShrubBed(hedge.x,hedge.z,horizontal?4.2f:1.12f,horizontal?1.12f:4.2f);
        }
        foreach (int side in new[] { -1, 1 })
        {
            var tree=At(side*8.55f,4.7f);
            Tree(tree.x,tree.z,.9f,side>0,.065f,true);
            var bench=At(side*4.75f,3.96f);
            Bench(bench.x,bench.z,horizontal?(across>0?0f:180f):90f*across);
        }
    }

    private void ShrubBed(float x,float z,float w,float d)
    {
        Box("Caliza",x,.09f,z,w,.16f,d);
        Box("Tierra",x,.177f,z,w-.15f,.025f,d-.15f);
        bool horizontal=w>d;
        int plants=Mathf.Max(2,Mathf.RoundToInt(Mathf.Max(w,d)/.55f));
        for(int i=0;i<plants;i++)
        {
            float offset=(i+.5f)/plants-.5f;
            var center=new Vector3(x+(horizontal?offset*(w-.24f):Mathf.Sin(i*3.7f)*.14f),
                .36f+(i%3)*.037f,z+(horizontal?Mathf.Sin(i*3.7f)*.14f:offset*(d-.24f)));
            if (photoFinishes)
                PhotographicShrub(center-Vector3.up*.105f,.48f,i*.81f);
            else
                Part(i%3==0?"Hoja fresca":"Olivo").SmoothCrown(center,new Vector3(.32f,.28f,.31f),i*.73f,9,5);
            if(i%2==0)
                for(int n=0;n<4;n++)
                {
                    float angle=(n+i*.24f)*1.59f;
                    var flower=center+new Vector3(.18f*Mathf.Cos(angle),.20f+.034f*(n%2),.18f*Mathf.Sin(angle));
                    Ellipsoid("Flor",flower,new Vector3(.037f,.032f,.038f),6,4);
                }
        }
    }

    private void RoundFlowerbed(float x,float z,float radius)
    {
        Vector3 At(float y) => new Vector3(x,y,z);
        Tube("Piedra tostada",At(.028f),At(.132f),radius+.068f,radius,32);
        Tube("Caliza",At(.131f),At(.29f),radius,radius,32);
        Tube("Cornisa",At(.282f),At(.326f),radius+.065f,radius+.033f,32);
        Tube("Tierra",At(.324f),At(.337f),radius-.105f,radius-.105f,32);
        for (int index=0;index<13;index++)
        {
            float angle=index*Mathf.PI*2f/13;
            float distance=index%3==0?radius*.42f:radius*.68f;
            var center=At(.45f)+new Vector3(Mathf.Cos(angle)*distance,index%3*.035f,Mathf.Sin(angle)*distance);
            if (photoFinishes)
                PhotographicShrub(center-Vector3.up*.075f,.39f,angle);
            else
                Part(index%3==0?"Olivo":"Hoja fresca").SmoothCrown(center,new Vector3(.28f,.21f,.29f),angle,9,5);
            for (int blossom=0;blossom<3;blossom++)
            {
                float seed=angle+blossom*2.13f;
                var bloom=center+new Vector3(Mathf.Cos(seed)*.14f,.177f+blossom*.021f,Mathf.Sin(seed)*.14f);
                Ellipsoid(index%4==0?"Cornisa":"Flor",bloom,new Vector3(.055f,.041f,.055f),7,4);
            }
        }
    }

    private void Tree(float x,float z,float size,bool golden,float y=0,bool distant=false)
    {
        if (photoFinishes)
        {
            PhotographicTree(x,z,y,size,golden,distant);
            return;
        }
        int seed=Mathf.RoundToInt(x*79+z*163+size*137);
        var random=new System.Random(seed);
        float Range(float lo,float hi) => Mathf.Lerp(lo,hi,(float)random.NextDouble());
        Vector3 Pos(float a,float b,float c) => new Vector3(x+a*size,y+b*size,z+c*size);
        Vector3 lower=Pos(0,0,0), mid=Pos(.015f,1.24f,.07f), fork=Pos(-.084f,2.23f,.02f), top=Pos(.087f,3.57f,.08f);
        Tube("Corteza",lower,mid,.184f*size,.111f*size,12);
        Tube("Corteza",mid,fork,.112f*size,.076f*size,12);
        Tube("Corteza",fork,top,.076f*size,.023f*size,10);
        float phase=Range(0,Mathf.PI*2f);

        if (y==0 && !distant)
        {
            Tube("Forja",lower-Vector3.up*.008f,lower+Vector3.up*.012f,.38f,.36f,12);
            Tube("Tierra",lower+Vector3.up*.012f,lower+Vector3.up*.019f,.27f,.27f,12);
        }
        for (int rootIndex=0;rootIndex<4;rootIndex++)
        {
            float angle=phase+rootIndex*Mathf.PI*.5f;
            Tube("Corteza",Pos(Mathf.Sin(angle)*.32f,.025f,Mathf.Cos(angle)*.29f),
                Pos(Mathf.Sin(angle)*.075f,.36f,Mathf.Cos(angle)*.069f),size*.036f,size*.081f,7);
        }

        Part(golden?"Copa dorada":"Hoja fresca").SmoothCrown(Pos(.01f,3.42f,.04f),
            new Vector3(.86f,.93f,.83f)*size,phase,14,9);
        for (int branch=0;branch<6;branch++)
        {
            float radial=phase+branch*Mathf.PI/3+Range(-.23f,.23f);
            float dx=Mathf.Cos(radial), dz=Mathf.Sin(radial);
            Vector3 shoulder=Vector3.Lerp(mid,fork,Range(.49f,.97f));
            Vector3 elbow=Pos(dx*.62f,Range(2.48f,2.90f),dz*.59f);
            Vector3 cloud=Pos(dx*Range(.91f,1.28f),Range(3.04f,3.56f),dz*Range(.87f,1.19f));
            Tube("Corteza",shoulder,elbow,size*.063f,size*.030f,9);
            Tube("Corteza",elbow,cloud,size*.030f,size*.011f,7);
            for (int bunch=0;bunch<(distant?2:5);bunch++)
            {
                var center=cloud+size*new Vector3(Range(-.44f,.38f),Range(-.32f,.43f),Range(-.38f,.43f));
                var radius=size*new Vector3(Range(.35f,.58f),Range(.36f,.58f),Range(.34f,.59f));
                string color=bunch%3==0?"Hoja oscura":golden&&bunch%2==0?"Copa dorada":bunch%2==0?"Hoja clara":"Olivo";
                Part(color).SmoothCrown(center,radius,phase+branch*1.43f+bunch*.67f,distant?9:12,distant?5:7);
                if (distant) continue;
                for (int leaf=0;leaf<14;leaf++)
                {
                    float yaw=Range(0,Mathf.PI*2), vertical=Range(-.64f,.94f);
                    float ring=Mathf.Sqrt(1-vertical*vertical);
                    var normal=new Vector3(Mathf.Cos(yaw)*ring,vertical,Mathf.Sin(yaw)*ring);
                    var leafCenter=center+Vector3.Scale(normal,radius)*Range(.98f,1.21f);
                    Leaf(leaf%4==0?"Hoja clara":color,leafCenter,normal,size*Range(.065f,.128f));
                }
            }
        }
    }

    private void Leaf(string material,Vector3 center,Vector3 normal,float length)
    {
        Vector3 edge=Vector3.Cross(normal,Vector3.up).normalized;
        Vector3 stem=Vector3.Cross(edge,normal).normalized;
        Vector3 a=center-stem*length, b=center+edge*length*.45f;
        Vector3 c=center+stem*length, d=center-edge*length*.47f;
        Vector3 rib=center+normal*length*.21f;
        var part=Part(material);
        part.Triangle(a,b,rib,normal);
        part.Triangle(b,c,rib,normal);
        part.Triangle(c,d,rib,normal);
        part.Triangle(d,a,rib,normal);
        part.Quad(a,d,c,b,-normal);
    }
}
