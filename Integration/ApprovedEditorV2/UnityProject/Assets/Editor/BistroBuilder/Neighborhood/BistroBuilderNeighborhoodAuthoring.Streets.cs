using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private const float Street = 16.6f;
    private const float InnerCurb = 13.15f;
    private const float OuterCurb = 20.05f;
    private const float Length = 112f;
    private static readonly string[] Pavers = { "Piedra clara", "Piedra media", "Piedra tostada" };

    private void BuildNeighborhood()
    {
        Begin("Terreno");
        Box("Hierba oscura", 0, -.44f, 0, 150, .26f, 150);

        Begin("Calzadas");
        foreach (int sign in new[] { -1, 1 })
        {
            Road(sign * Street, -.23f, 0, OuterCurb - InnerCurb, Length);
            Road(0, -.232f, sign * Street, Length, OuterCurb - InnerCurb);
            RoadMarkings(sign);
        }
        Crossing(-4, -Street, true, false);

        Begin("Acera del restaurante");
        // Four strips meet outside the restaurant's original 20 x 20 m floor.
        Pavement(0, -11.575f, 26.3f, 3.15f, true);
        Pavement(0, 11.575f, 26.3f, 3.15f, true);
        Pavement(-11.575f, 0, 3.15f, 20, false);
        Pavement(11.575f, 0, 3.15f, 20, false);
        Box("Adoquín rojo", -4, -.006f, -11.6f, 2.05f, .013f, 3.1f);
        Box("Piedra clara", -4, .002f, -11.6f, 1.61f, .009f, 3.1f);
        foreach (int sign in new[] { -1, 1 })
        {
            Box("Bordillo", 0, -.072f, sign * InnerCurb, 26.39f, .16f, .15f);
            Box("Bordillo", sign * InnerCurb, -.072f, 0, .15f, .16f, 26.2f);
            for (int i = -1; i <= 1; i++)
            {
                Streetlight(sign * 12.63f, i * 8.6f, 90 * sign);
                Streetlight(i * 8.6f, sign * 12.63f, sign == 1 ? 0 : 180);
            }
            Planter(sign * 9.8f, -11.3f, .9f, false);
            Planter(sign * 11.45f, 8.9f, .95f, true);
            Bench(sign * 7.2f, -11.25f, 180);
        }
        Bollard(-5.24f, -12.8f);
        Bollard(-2.76f, -12.8f);

        Begin("Manzana norte");
        CityBlock(0, 23.75f, true);
        Courtyard(0,31.2f,true);
        Tree(-10.8f, 21.9f, .65f, false);
        Tree(1.1f, 21.85f, .64f, true);
        Tree(10.9f, 21.85f, .64f, false);
        Bench(-7.9f, 21.6f, 180);
        Bench(7.6f, 21.6f, 180);

        Begin("Manzana sur · plaza");
        CityBlock(0, -23.75f, true);
        PocketSquare(0, -24.65f);
        Courtyard(0,-33.7f,true);

        Begin("Manzana este");
        CityBlock(23.75f, 0, false);
        Courtyard(31.7f,0,false);
        Tree(21.8f, -9.6f, .70f, true);
        Tree(21.8f, .1f, .64f, false);
        Tree(21.8f, 8.6f, .70f, false);
        Bench(21.55f, 4.3f, 90);
        CycleRack(21.5f, -4.1f, 90);

        Begin("Manzana oeste · jardín");
        CityBlock(-23.75f, 0, false);
        Courtyard(-31.7f,0,false);
        Pavement(-25.6f, 5.1f, 7.4f, 9.7f, false);
        Box("Adoquín rojo", -25.8f, -.013f, 5.1f, 6.05f, .028f, 8.0f);
        Box("Hierba", -26.25f, .025f, 5.1f, 4.8f, .10f, 6.4f);
        Tree(-26.9f, 6.85f, 1.05f, true);
        Tree(-27.0f, 3.4f, .90f, false);
        Tree(-22.15f, -8.3f, .7f, true);
        ShrubBed(-28.1f,5.1f,1.15f,6.8f);
        ShrubBed(-25.5f,9.6f,4.9f,1.1f);
        Bench(-23.4f, 5.1f, -90);
        Bin(-22.6f, 4f);
        CycleRack(-21.75f, 8.1f, -90);

        foreach (int xSign in new[] { -1, 1 })
        foreach (int zSign in new[] { -1, 1 })
        {
            Begin($"Esquina {xSign:+0;-0} {zSign:+0;-0}");
            Box("Junta", xSign * 35, -.098f, zSign * 35, 30, .18f, 30);
            Pavement(xSign * 34.5f, zSign * 21.55f, 28.8f, 2.84f, true);
            Pavement(xSign * 21.55f, zSign * 35.93f, 2.84f, 25.91f, false);
            Box("Hierba", xSign * 36, -.045f, zSign * 36, 25.8f, .12f, 25.8f);
            Box("Bordillo", xSign * 35, -.07f, zSign * 20.15f, 29.7f, .15f, .16f);
            Box("Bordillo", xSign * 20.15f, -.07f, zSign * 35, .16f, .15f, 29.7f);
            Streetlight(xSign * 20.75f, zSign * 22.2f, -90 * xSign);
            Streetlight(xSign * 26.6f, zSign * 20.75f, zSign == 1 ? 180 : 0);
            for (int i = 0; i < 5; i++)
            {
                Tree(xSign * (25.5f + i * 3.8f), zSign * (32.8f + (i % 2) * 3.6f),
                    .82f + (i % 3) * .14f, i % 3 == 0, distant:true);
                Tree(xSign * (24.8f + (i % 2) * 3.3f), zSign * (37f + i * 2.75f), .87f, i % 4 == 0, distant:true);
            }
            ShrubBed(xSign*38.4f,zSign*23.5f,8.0f,1.75f);
            ShrubBed(xSign*23.5f,zSign*29.0f,1.8f,10.5f);
            Pavement(xSign*38.5f,zSign*28.4f,2.3f,10.9f,false);
        }

        Begin("Arbolado de fondo");
        for (int index=0;index<10;index++)
        {
            float offset = (index-4.5f)*5.4f;
            if (Mathf.Abs(Mathf.Abs(offset)-Street)<4.1f)
                continue;
            float variation = Mathf.Sin(index*2.2f)*1.9f;
            Tree(-48+variation,offset,.92f+(index%3)*.21f,index%4==0,distant:true);
            Tree(49-variation,offset+1,.95f+(index%2)*.27f,index%3==0,distant:true);
            Tree(offset,-46+variation,1.16f+(index%3)*.12f,index%4==1,distant:true);
            Tree(offset-1,46-variation,1.07f+(index%2)*.27f,index%4==0,distant:true);
        }

        BuildHouses();

        Begin("Vehículo norte", 5.9f, 19.08f, 90);
        Car("Verde automóvil", false);
        Begin("Vehículo oeste", -18.92f, -5.1f, 180);
        Car("Marfil automóvil", true);
        Begin("Vehículo este", 18.93f, 7.3f);
        Car("Rojo automóvil", false);
        Begin("Vehículo sur", 6.7f, -19.0f, -90);
        Car("Marfil automóvil", false);
    }

    private void Road(float x, float y, float z, float width, float length)
    {
        const float thickness = .12f;
        Box("Asfalto", x, y, z, width, thickness, length);
        rainRoads.Add(new Bounds(new Vector3(x, y + thickness * .5f, z), new Vector3(width, 0, length)));
    }

    private void RoadMarkings(int sign)
    {
        foreach (int side in new[] { -1, 1 })
        {
            float channel = sign * Street + side * 3.19f;
            foreach (float center in new[] { -38.2f, 0, 38.2f })
            {
                float length = center == 0 ? 25.7f : 34.8f;
                Box("Asfalto oscuro", channel, -.166f, center, .48f, .012f, length);
                Box("Asfalto oscuro", center, -.167f, channel, length, .012f, .48f);
            }
            float crossing = side * 11.7f;
            Crossing(sign * Street, crossing, false, side > 0);
            Crossing(crossing, sign * Street, true, side < 0);
            LampDrain(sign * 19.76f, side * 6f, 90);
            LampDrain(side * 5.3f, sign * 19.76f, 0);
        }

        for (int i = -19; i <= 19; i++)
        {
            float run = i * 2.8f;
            if (Mathf.Abs(run) > 9 && Mathf.Abs(run) < 23)
                continue;
            Box("Marca vial", sign * Street, -.159f, run, .088f, .012f, 1.18f);
            if (sign > 0 || Mathf.Abs(run + 4f) > 1.4f)
                Box("Marca vial", run, -.159f, sign * Street, 1.18f, .012f, .088f);
        }
    }

    private void Crossing(float x, float z, bool horizontal, bool positive)
    {
        for (int i = -4; i <= 4; i++)
        {
            float offset = i * .72f;
            Box("Marca vial", x + (horizontal ? 0 : offset), -.155f, z + (horizontal ? offset : 0),
                horizontal ? 1.82f : .37f, .012f, horizontal ? .37f : 1.82f);
        }
        float direction = positive ? 1 : -1;
        Box("Marca vial", x + (horizontal ? direction * 1.4f : -.2f), -.155f,
            z + (horizontal ? .2f : direction * 1.4f), horizontal ? .11f : 3f, .011f, horizontal ? 3f : .11f);
    }

    private void CityBlock(float x, float z, bool horizontal)
    {
        Box("Junta", x + (horizontal ? 0 : Mathf.Sign(x) * 6.9f), -.10f,
            z + (horizontal ? Mathf.Sign(z) * 6.9f : 0), horizontal ? 26.30f : 20.95f, .175f, horizontal ? 20.95f : 26.30f);
        float curb = (horizontal ? Mathf.Sign(z) : Mathf.Sign(x)) * OuterCurb;
        float sidewalk = (horizontal ? Mathf.Sign(z) : Mathf.Sign(x)) * 21.53f;
        Pavement(horizontal ? 0 : sidewalk, horizontal ? sidewalk : 0, horizontal ? 26.26f : 2.9f, horizontal ? 2.9f : 26.26f, horizontal);
        Box("Bordillo", horizontal ? 0 : curb, -.076f, horizontal ? curb : 0,
            horizontal ? 26.3f : .16f, .158f, horizontal ? .16f : 26.3f);

        for (int index = -1; index <= 1; index++)
        {
            float offset = index * 9.65f + 2f;
            Streetlight(horizontal ? offset : sidewalk, horizontal ? sidewalk : offset,
                horizontal ? (z > 0 ? 180f : 0f) : (x > 0 ? -90f : 90f));
        }
        Bin(horizontal ? -12f : sidewalk, horizontal ? sidewalk : -12f);
    }

    private void Pavement(float x, float z, float w, float d, bool horizontal)
    {
        Box("Junta", x, -.082f, z, w, .154f, d);
        int columns = Mathf.CeilToInt(w / (horizontal ? .78f : .58f));
        int rows = Mathf.CeilToInt(d / (horizontal ? .58f : .78f));
        float width = w / columns, depth = d / rows;
        for (int row = 0; row < rows; row++)
        for (int col = 0; col < columns; col++)
        {
            int tone = (row * 13 + col * 7 + row * col * 3) % 13;
            string stone = tone < 8 ? Pavers[0] : tone < 12 ? Pavers[1] : Pavers[2];
            float startX=x-w*.5f+col*width;
            if (row%2==0)
                PavingStone(stone,startX+width*.5f,z-d*.5f+(row+.5f)*depth,width,depth);
            else
            {
                if (col==0)
                    PavingStone(stone,startX+width*.25f,z-d*.5f+(row+.5f)*depth,width*.5f,depth);
                float segment = col == columns-1 ? width*.5f : width;
                PavingStone(stone,startX+width*.5f+segment*.5f,z-d*.5f+(row+.5f)*depth,segment,depth);
            }
        }
    }

    private void PavingStone(string material, float x, float z, float width, float depth)
    {
        var part = Part(material);
        float w=width*.5f-.0065f, d=depth*.5f-.0065f;
        Vector3 Point(float a,float b,float y) => new Vector3(x+a,y,z+b);
        const float bevel=.013f;
        Vector3 a=Point(-w+bevel,-d+bevel,-.001f), b=Point(w-bevel,-d+bevel,-.001f);
        Vector3 c=Point(w-bevel,d-bevel,-.001f), e=Point(-w+bevel,d-bevel,-.001f);
        Vector2 origin = photoFinishes ? new Vector2(x-w,z-d) : Vector2.zero;
        part.Quad(a,b,c,e,Vector3.up,origin:origin);
        part.Quad(Point(-w,-d,-.013f),Point(w,-d,-.013f),b,a,Vector3.back+Vector3.up);
        part.Quad(Point(w,-d,-.013f),Point(w,d,-.013f),c,b,Vector3.right+Vector3.up);
        part.Quad(Point(w,d,-.013f),Point(-w,d,-.013f),e,c,Vector3.forward+Vector3.up);
        part.Quad(Point(-w,d,-.013f),Point(-w,-d,-.013f),a,e,Vector3.left+Vector3.up);
    }

    private void Streetlight(float x, float z, float yaw)
    {
        Quaternion rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 Pos(float y, float offset = 0) => new Vector3(x, y, z) + rotation * Vector3.forward * offset;
        Tube("Forja", Pos(.01f), Pos(.35f), .17f, .12f);
        Tube("Bronce", Pos(.32f), Pos(.41f), .122f, .095f);
        Tube("Forja", Pos(.38f), Pos(3.42f), .083f, .044f);
        Tube("Forja", Pos(3.38f), Pos(3.59f, .34f), .042f, .036f);
        Tube("Forja", Pos(3.59f, .34f), Pos(3.56f, .65f), .036f, .035f);
        Tube("Bronce", Pos(3.49f,.65f), Pos(3.57f,.65f), .265f, .14f, 6);
        Tube("Difusor", Pos(3.20f,.65f), Pos(3.49f,.65f), .16f, .237f, 6);
        Tube("Forja", Pos(3.16f,.65f), Pos(3.21f,.65f), .17f, .17f, 6);

        var lamp = new GameObject("Farola");
        lamp.transform.SetParent(group, false);
        lamp.transform.localPosition = Pos(3.13f,.65f);
        lamp.transform.localRotation = Quaternion.LookRotation(Vector3.down, rotation * Vector3.forward);
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = 114f;
        light.innerSpotAngle = 73f;
        light.color = new Color(1f, .69f, .38f);
        light.range = 8.1f;
        light.intensity = 0f;
        light.shadows = LightShadows.None;
        light.enabled = false;
        lights.Add(light);
    }

    private void PocketSquare(float x, float z)
    {
        Pavement(x, z - 2.7f, 12.5f, 9.65f, true);
        Box("Adoquín rojo", x, .003f, z-2.6f, 9.4f, .018f, 6.1f);
        Box("Piedra media", x, .011f, z-2.6f, 8.88f, .018f, 5.6f);
        RoundFlowerbed(x,z-2.60f,1.29f);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float side = x + sign * 3.6f;
            Planter(side, z - 2f, 1.55f, true);
            Bench(side - sign * 1.02f, z - 3.8f, sign * 90);
        }
        Tree(x, z - 6.1f, 1.18f, true);
        Bin(x+5.2f, z-.4f);
        CycleRack(x-5f, z-1f, 0);
    }

    private void Planter(float x, float z, float size, bool tree)
    {
        BeveledBlock("Caliza",new Vector3(x,.18f,z),new Vector3(size+.17f,.37f,size+.17f),.045f);
        Box("Tierra", x, .371f, z, size, .012f, size);
        if (tree)
            Tree(x, z, size * .52f, false, .35f);
        else
        {
            if (photoFinishes)
                PhotographicShrub(new Vector3(x,.383f,z),size*.52f,x+z);
            else
                Ellipsoid("Hoja oscura", new Vector3(x,.51f,z), new Vector3(size*.45f,.22f,size*.44f));
            for (int point = 0; point < 6; point++)
            {
                float angle = point * Mathf.PI / 3f;
                Ellipsoid("Flor", new Vector3(x+Mathf.Sin(angle)*size*.26f,.65f,z+Mathf.Cos(angle)*size*.25f),
                    new Vector3(.07f,.05f,.07f), 5, 4);
            }
        }
    }

    private void Bench(float x, float z, float yaw)
    {
        var rotate = Quaternion.Euler(0, yaw, 0);
        void Piece(string material, float offsetX, float y, float offsetZ, float w, float h, float d)
        {
            var at = new Vector3(x, y, z) + rotate * new Vector3(offsetX, 0, offsetZ);
            Box(material, at.x, at.y, at.z, w, h, d, yaw);
        }
        foreach (int sign in new[] { -1, 1 })
        {
            Piece("Forja", sign*.67f, .22f, .148f, .051f, .43f, .06f);
            Piece("Forja", sign*.67f, .22f, -.138f, .051f, .43f, .056f);
            Piece("Forja", sign*.67f, .414f, .02f, .07f, .056f, .36f);
            Piece("Forja", sign*.67f, .66f, .22f, .042f, .48f, .044f);
            var side = new Vector3(x,0,z) + rotate*new Vector3(sign*.67f,0,0);
            Vector3 At(float y, float z0) => side+rotate*new Vector3(0,y,z0);
            Tube("Forja",At(.49f,-.13f),At(.62f,-.14f),.022f,.02f,10);
            Tube("Forja",At(.62f,-.14f),At(.657f,-.06f),.02f,.02f,10);
            Tube("Forja",At(.657f,-.06f),At(.657f,.205f),.02f,.02f,10);
        }
        for (int slat = 0; slat < 4; slat++)
            Piece("Madera", 0, .45f, -.145f + slat * .108f, 1.65f, .056f, .09f);
        for (int slat = 0; slat < 3; slat++)
            Piece("Madera", 0, .61f + slat * .1f, .22f, 1.65f, .079f, .056f);
    }

    private void Bin(float x, float z)
    {
        Tube("Verde botella", new Vector3(x,.02f,z), new Vector3(x,.69f,z), .21f, .235f);
        Tube("Forja", new Vector3(x,.66f,z), new Vector3(x,.73f,z), .247f, .247f);
        Tube("Caucho", new Vector3(x,.732f,z), new Vector3(x,.74f,z), .162f, .162f);
    }

    private void Bollard(float x, float z)
    {
        Tube("Forja", new Vector3(x,0,z), new Vector3(x,.69f,z), .09f, .067f);
        Tube("Bronce", new Vector3(x,.58f,z), new Vector3(x,.63f,z), .075f, .075f);
        Ellipsoid("Forja", new Vector3(x,.681f,z), new Vector3(.072f,.075f,.072f), 8, 4);
    }

    private void LampDrain(float x, float z, float yaw)
    {
        Box("Forja", x, -.157f, z, .35f, .016f, .54f, yaw);
        var rotation = Quaternion.Euler(0,yaw,0);
        for (int i = -2; i <= 2; i++)
        {
            var at = new Vector3(x,-.145f,z) + rotation * Vector3.forward * i * .087f;
            Box("Zinc", at.x, at.y, at.z, .29f, .005f, .018f, yaw);
        }
    }

    private void CycleRack(float x, float z, float yaw)
    {
        var rotation = Quaternion.Euler(0,yaw,0);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 Pos(float y, float offset) => new Vector3(x,y,z)+rotation*new Vector3(i*.44f,0,offset);
            Tube("Forja", Pos(.02f,-.32f), Pos(.69f,-.32f), .028f, .028f);
            Tube("Forja", Pos(.69f,-.32f), Pos(.69f,.32f), .028f, .028f);
            Tube("Forja", Pos(.69f,.32f), Pos(.02f,.32f), .028f, .028f);
        }
    }

}
