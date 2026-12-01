using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private enum Architecture { Cornice, Mansard, Terrace, Gable }

    private sealed class House
    {
        public readonly string Name, Wall, Roof, Joinery;
        public readonly float X, Z, Yaw, Width, Depth;
        public readonly int Floors;
        public readonly bool Balconies, Awning;
        public readonly Architecture Style;

        public House(string name, float x, float z, float yaw, float width, float depth, int floors,
            string wall, string roof, string joinery, bool balconies = true, bool awning = false,
            Architecture style = Architecture.Cornice)
        {
            Name = name;
            X = x;
            Z = z;
            Yaw = yaw;
            Width = width;
            Depth = depth;
            Floors = floors;
            Wall = wall;
            Roof = roof;
            Joinery = joinery;
            Balconies = balconies;
            Awning = awning;
            Style = style;
        }
    }

    private void BuildHouses()
    {
        var houses = new[]
        {
            new House("Olmo", -9.75f, 26.25f, 0, 5.55f, 6.2f, 3, "Ocre", "Teja", "Verde botella", true, true),
            new House("Álamo", -3.52f, 26.05f, 0, 6.36f, 6.15f, 4, "Rosa", "Pizarra", "Burdeos", style:Architecture.Mansard),
            new House("La Hiedra", 3.44f, 26.55f, 0, 6.4f, 6.95f, 3, "Verde salvia", "Teja clara", "Azul petróleo", true, true, Architecture.Terrace),
            new House("Las Golondrinas", 9.93f, 26.0f, 0, 5.3f, 5.9f, 3, "Marfil", "Teja", "Verde botella", false, style:Architecture.Gable),
            new House("Castaño", 26.7f, -9.05f, 90, 5.2f, 6.8f, 3, "Rosa", "Teja", "Burdeos", true, true),
            new House("Ciprés", 26.45f, -2.74f, 90, 6.42f, 6.5f, 3, "Marfil", "Pizarra", "Verde botella", style:Architecture.Mansard),
            new House("Madreselva", 26.6f, 4.71f, 90, 7.15f, 6.8f, 4, "Ocre", "Teja clara", "Azul petróleo"),
            new House("Rosal", -26.65f, -8.9f, -90, 6.2f, 6.8f, 3, "Marfil", "Teja clara", "Burdeos", style:Architecture.Terrace),
            new House("La Parra", -26.2f, -2.52f, -90, 5.67f, 5.9f, 2, "Ladrillo oscuro", "Pizarra", "Verde botella", false, true),
            new House("Lavanda", -10.01f, -25.9f, 180, 5.45f, 5.6f, 2, "Verde salvia", "Teja", "Verde botella", true, style:Architecture.Gable),
            new House("Naranjo", 10.0f, -26.15f, 180, 5.65f, 6.0f, 2, "Ocre", "Teja clara", "Azul petróleo", false),
            new House("Mirador", -27.1f, 26.7f, 0, 6.42f, 6.8f, 3, "Arena", "Teja", "Verde botella"),
            new House("San Telmo", 27.1f, 27.95f, 0, 7.0f, 8.3f, 3, "Rosa", "Pizarra", "Verde botella", style:Architecture.Mansard),
        };
        for (int index = 0; index < houses.Length; index++)
            BuildHouse(houses[index], index);
    }

    private void BuildHouse(House house, int seed)
    {
        Begin("Vivienda · " + house.Name, house.X, house.Z, house.Yaw);
        float w = house.Width, d = house.Depth;
        float front = -d * .5f;
        const float ground = 2.55f;
        const float floor = 2.19f;
        float top = ground + (house.Floors - 1) * floor;
        BeveledBlock("Piedra tostada",new Vector3(0,-.017f,.05f),new Vector3(w+.58f,.15f,d+.63f),.038f);
        Box(house.Style==Architecture.Terrace?"Arena":"Caliza", 0, ground*.5f, 0, w, ground, d);
        Box(house.Wall, 0, (ground+top)*.5f, 0, w, top-ground, d);
        Box("Piedra tostada", 0, .22f, 0, w+.055f, .40f, d+.055f);
        Cornice(ground,w,d,false);
        Cornice(top,w,d,true);

        for (int corner = -1; corner <= 1; corner += 2)
        {
            for (int course = 0; course < 7; course++)
                BeveledBlock(course%2==0?"Cornisa":"Caliza",new Vector3(corner*(w*.5f-.14f),.47f+course*.281f,front-.017f),
                    new Vector3(course%2==0?.44f:.31f,.257f,.131f),.023f);

            if (house.Style == Architecture.Mansard)
            {
                Box("Caliza",corner*(w*.5f-.23f),(ground+top)*.5f,front-.012f,.236f,top-ground-.29f,.122f);
                BeveledBlock("Cornisa",new Vector3(corner*(w*.5f-.23f),top-.42f,front-.08f),
                    new Vector3(.347f,.146f,.226f),.021f);
            }
            RenderDownpipe(corner*(w*.5f-.085f),front-.122f,top);
        }
        Rustication(w,front,house.Awning);

        Door(0, front - .014f, house.Joinery);
        if (house.Awning)
        {
            ShopWindow(-w*.27f, front, house.Joinery);
            ShopWindow(w*.27f, front, house.Joinery);
        }
        else
        {
            Window(-w*.27f, 1.43f, front, house.Joinery, false, false);
            Window(w*.27f, 1.43f, front, house.Joinery, seed % 2 == 0, false);
        }

        bool twoBays = house.Style == Architecture.Gable || seed == 8;
        for (int storey = 1; storey < house.Floors; storey++)
        {
            float y = ground + (storey - .49f) * floor;
            Box("Caliza", 0, y-.918f, 0, w+.066f, .065f, d+.066f);
            for (int bay = -1; bay <= 1; bay++)
            {
                if (twoBays && bay == 0)
                    continue;
                float x = bay * w * (twoBays ? .225f : .285f);
                bool balcony = house.Balconies && (twoBays || bay == 0 || storey%2 == 0 && w>5.6f);
                bool lit = (seed*5 + bay*7 + storey*3 + 40) % 7 < 3;
                Window(x, y, front, house.Joinery, lit, balcony);
                if (house.Style==Architecture.Mansard || house.Style==Architecture.Gable)
                    StoneArch(x,y+.46f,front-.133f,balcony?.48f:.45f,.15f);
                if (balcony && (seed + storey + bay) % 3 == 0)
                    WindowBox(x+.28f, y-.55f, front-.62f);

                SideWindow(x, y, w*.5f, d*.5f, house.Joinery, (seed+bay+storey)%3==0);
                SideWindow(x, y, -w*.5f, d*.5f, house.Joinery, (seed+bay+storey)%3==1);
                BackWindow(x, y, d*.5f, (seed+bay+storey)%3==2);
            }
        }
        switch (house.Style)
        {
            case Architecture.Mansard: Mansard(w,d,top,house.Joinery); break;
            case Architecture.Terrace: TerraceRoof(w,d,top,house.Joinery); break;
            case Architecture.Gable: GabledRoof(w,d,top,house.Roof,house.Wall); break;
            default: Roof(w,d,top,house.Roof,seed); break;
        }
    }

    private void Door(float x, float face, string joinery)
    {
        Box("Cornisa", x, .96f, face-.004f, 1.16f, 1.92f, .155f);
        Arch("Cornisa", x, 1.86f, face-.097f, .58f, .44f, .15f);
        Box(joinery, x, .97f, face-.095f, .89f, 1.79f, .12f);
        Arch(joinery, x, 1.84f, face-.146f, .445f, .37f, .049f);
        Box("Forja", x, 1.73f, face-.158f, .86f, .036f, .023f);
        Box("Bronce", x+.29f, .91f, face-.171f, .059f, .052f, .032f);
        foreach (int panel in new[] { -1, 1 })
        {
            Box("Madera", x+panel*.195f, .48f, face-.164f, .29f, .55f, .024f);
            Box("Vidrio", x+panel*.195f, 1.32f, face-.168f, .30f, .61f, .024f);
        }
        StoneArch(x,1.86f,face-.191f,.47f,.365f);
        BeveledBlock("Caliza",new Vector3(x,.035f,face-.20f),new Vector3(1.25f,.088f,.46f),.024f);
        BeveledBlock("Piedra tostada",new Vector3(x,.014f,face-.36f),new Vector3(1.32f,.046f,.35f),.017f);
        Box("Bronce", x-.69f, 1.46f, face-.07f, .14f, .115f, .068f);
        float sconce=x+.72f;
        Tube("Forja",new Vector3(sconce,1.69f,face-.033f),new Vector3(sconce,1.72f,face-.21f),.025f,.025f,8);
        Tube("Difusor",new Vector3(sconce,1.75f,face-.20f),new Vector3(sconce,1.96f,face-.20f),.092f,.12f,6);
        Tube("Forja",new Vector3(sconce,1.96f,face-.20f),new Vector3(sconce,2.056f,face-.20f),.131f,.032f,6);
        Tube("Forja",new Vector3(sconce,1.72f,face-.20f),new Vector3(sconce,1.76f,face-.20f),.085f,.098f,6);
    }

    private void Window(float x, float y, float face, string joinery, bool lit, bool balcony)
    {
        float width = balcony ? .94f : .88f;
        float bottom = balcony ? -.76f : -.52f;
        float head = .48f;
        string glass = lit ? "Vidrio encendido" : "Vidrio";
        Box("Cornisa", x, y+(head+bottom)/2, face-.015f, width+.2f, head-bottom+.03f, .109f);
        Arch("Cornisa", x, y+head, face-.074f, width*.5f+.10f, .19f, .12f);
        Box("Forja", x, y+(head+bottom)/2, face-.085f, width, head-bottom, .078f);
        Arch("Forja", x, y+head, face-.125f, width*.5f, .112f, .093f);
        const float rebate=.041f;
        Box(glass, x, y+(head+bottom)/2, face-.131f, width-.10f, head-bottom-2f*rebate, .028f);
        Arch(glass, x, y+head-rebate, face-.145f, width*.5f-.05f, .112f, .075f);
        Box("Forja", x, y+(head+bottom)/2, face-.160f, .041f, head-bottom+.023f, .026f);
        Box("Forja", x, y+.11f, face-.161f, width-.061f, .038f, .029f);
        Box("Caliza", x, y+bottom-.066f, face-.132f, width+.27f, .084f, .29f);
        if (balcony)
        {
            float platform = y+bottom-.09f;
            BeveledBlock("Caliza",new Vector3(x,platform,face-.44f),new Vector3(1.49f,.132f,.91f),.035f);
            BeveledBlock("Cornisa",new Vector3(x,platform-.087f,face-.40f),new Vector3(1.37f,.066f,.71f),.023f);
            foreach (int sign in new[] { -1, 1 })
            {
                Vector3 a=new(x+sign*.49f,platform-.34f,face-.082f);
                Vector3 b=new(x+sign*.49f,platform-.087f,face-.58f);
                Tube("Caliza",a,b,.049f,.071f,6);
            }
            for (int i = -5; i <= 5; i++)
                Box("Forja", x+i*.122f, platform+.39f, face-.851f, .026f, .68f, .028f);
            Box("Forja", x, platform+.744f, face-.851f, 1.35f, .055f, .053f);
            Box("Forja", x, platform+.165f, face-.851f, 1.31f, .033f, .033f);
            for (int scroll=-2;scroll<=2;scroll++)
            {
                float cx=x+scroll*.244f;
                for (int n=0;n<7;n++)
                {
                    Vector3 At(int i)
                    {
                        float angle=i*Mathf.PI*2/7;
                        return new Vector3(cx+.073f*Mathf.Cos(angle),platform+.395f+.085f*Mathf.Sin(angle),face-.865f);
                    }
                    Tube("Forja",At(n),At(n+1),.010f,.010f,5);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                Box("Forja", x+side*.653f, platform+.744f, face-.48f, .042f, .055f, .765f);
                Box("Forja", x+side*.653f, platform+.165f, face-.48f, .038f, .033f, .745f);
                for (int i = 0; i < 4; i++)
                    Box("Forja", x+side*.653f, platform+.39f, face-.16f-i*.17f, .026f, .68f, .028f);
            }
        }
        else
        {
            foreach (int side in new[] { -1, 1 })
            {
                float shutter = x+side*(width*.5f+.109f);
                Box(joinery, shutter, y-.01f, face-.102f, .176f, .91f, .048f, side * 8f);
                for (int horizontal = 0; horizontal < 9; horizontal++)
                    Box(joinery=="Burdeos"?"Madera":"Forja", shutter, y-.35f+horizontal*.081f, face-.129f, .153f, .011f, .012f, side * 8f);
            }
        }
    }

    private void SideWindow(float bay, float y, float side, float extent, string joinery, bool lit)
    {
        float z = Mathf.Clamp(bay, -extent+.68f, extent-.68f);
        float sign = Mathf.Sign(side);
        float x = side+sign*.029f;
        Box("Cornisa", x,y,z,.092f,1.16f,.94f);
        Box(joinery, x+sign*.05f,y,z,.048f,1.01f,.79f);
        Box(lit ? "Vidrio encendido" : "Vidrio", x+sign*.077f,y,z,.035f,.91f,.69f);
        Box("Forja", x+sign*.100f,y,z,.028f,.94f,.037f);
        Box("Forja", x+sign*.101f,y+.14f,z,.028f,.032f,.74f);
        Box("Caliza", x+sign*.063f,y-.59f,z,.21f,.081f,1.08f);
    }

    private void BackWindow(float x, float y, float z, bool lit)
    {
        Box("Cornisa", x,y,z+.03f,1.04f,1.15f,.098f);
        Box("Forja", x,y,z+.081f,.90f,1.01f,.071f);
        Box(lit ? "Vidrio encendido" : "Vidrio", x,y,z+.12f,.81f,.91f,.028f);
        Box("Forja", x,y,z+.14f,.040f,.92f,.032f);
        Box("Caliza", x,y-.585f,z+.10f,1.14f,.081f,.22f);
    }

    private void ShopWindow(float x, float face, string joinery)
    {
        Box(joinery, x, 1.16f, face-.04f, 1.39f, 1.44f, .16f);
        Box("Vidrio", x, 1.32f, face-.131f, 1.20f, 1.02f, .025f);
        Box("Forja", x, 1.32f, face-.155f, .055f, 1.01f, .038f);
        Box("Madera", x, .64f, face-.131f, 1.09f, .26f, .063f);
        BeveledBlock("Cornisa",new Vector3(x,2.12f,face-.071f),new Vector3(1.51f,.193f,.156f),.025f);
        const float stripe = .185f;
        for (int i = -4; i <= 4; i++)
        {
            string cloth = i % 2 == 0 ? joinery : "Marfil";
            float left = x + (i-.5f)*stripe, right = left+stripe;
            if (photoFinishes)
            {
                FlexibleAwningStripe(cloth, left, right, face);
                continue;
            }
            Part(cloth).Quad(new Vector3(left,2.02f,face-.07f),new Vector3(right,2.02f,face-.07f),
                new Vector3(right,1.75f,face-.78f),new Vector3(left,1.75f,face-.78f),Vector3.up);
            var scallop=Part(cloth);
            float mid=(right+left)*.5f;
            Vector3 a=new(left,1.758f,face-.788f), b=new(right,1.758f,face-.788f);
            Vector3 c=new(right,1.635f,face-.783f), d0=new(left,1.635f,face-.783f);
            scallop.Quad(a,b,c,d0,Vector3.back);
            scallop.Triangle(d0,c,new Vector3(mid,1.609f,face-.783f),Vector3.back);
        }
        Tube("Forja",new Vector3(x-.875f,1.745f,face-.769f),new Vector3(x+.875f,1.745f,face-.769f),.018f,.018f,8);
    }

    private void FlexibleAwningStripe(string key, float left, float right, float face)
    {
        if (!awningGeometry.TryGetValue(key, out var fabric))
        {
            fabric = new Geometry();
            awningGeometry.Add(key, fabric);
        }

        Vector3 Canopy(float x, float along) =>
            new Vector3(x, Mathf.Lerp(2.02f, 1.75f, along), face - Mathf.Lerp(.07f, .78f, along));
        Vector3 Valance(float x, float down)
        {
            float rounding = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(left, right, x));
            return new Vector3(x, 1.753f - down * (.116f + .027f * rounding), face - .789f);
        }

        const int columns = 3;
        const int depth = 6;
        const int hemRows = 3;
        for (int column = 0; column < columns; column++)
        {
            float a = Mathf.Lerp(left, right, (float)column / columns);
            float b = Mathf.Lerp(left, right, (float)(column + 1) / columns);
            for (int row = 0; row < depth; row++)
            {
                float u = (float)row / depth, v = (float)(row + 1) / depth;
                fabric.Cloth(Canopy(a, u), Canopy(b, u), Canopy(b, v), Canopy(a, v), Vector3.up,
                    new Vector2(a, u * .76f), .47f * Mathf.Sin(u * Mathf.PI), .47f * Mathf.Sin(v * Mathf.PI));
            }

            for (int row = 0; row < hemRows; row++)
            {
                float u = (float)row / hemRows, v = (float)(row + 1) / hemRows;
                fabric.Cloth(Valance(a, u), Valance(b, u), Valance(b, v), Valance(a, v), Vector3.back,
                    new Vector2(a, u * .142f), u * u, v * v);
            }
        }
    }

    private void WindowBox(float x, float y, float z)
    {
        Box("Ladrillo", x,y,z,.49f,.18f,.235f);
        foreach (int seed in new[] { -1, 0, 1 })
        {
            if (photoFinishes)
                PhotographicShrub(new Vector3(x+seed*.139f,y+.063f,z),.22f,x+z+seed);
            else
                Ellipsoid("Olivo", new Vector3(x+seed*.139f,y+.12f,z), new Vector3(.14f,.118f,.13f), 6, 4);
            Ellipsoid("Flor", new Vector3(x+seed*.152f,y+.21f,z-.015f), new Vector3(.056f,.044f,.059f), 6, 4);
        }
    }

    private void Arch(string material, float x, float y, float z, float width, float height, float depth)
    {
        var part = Part(material);
        for (int i = 0; i < 12; i++)
        {
            Vector3 Point(int index, float zz)
            {
                float angle = index * Mathf.PI / 12;
                return new Vector3(x + Mathf.Cos(angle)*width, y + Mathf.Sin(angle)*height, zz);
            }
            Vector3 a = Point(i,z), b = Point(i+1,z), c = Point(i+1,z+depth), d = Point(i,z+depth);
            part.Triangle(new Vector3(x,y,z),a,b,Vector3.back);
            part.Quad(a,b,c,d,new Vector3((a.x+b.x)*.5f-x,(a.y+b.y)*.5f-y,0));
        }
    }

    private void Roof(float width, float depth, float top, string material, int seed)
    {
        float w = width*.5f+.17f, d = depth*.5f+.16f;
        float rise = depth*(seed%3 == 1 ? .26f : .20f);
        float ridgeLength = Mathf.Max(.91f, w-d*.69f);
        Vector3 a = new(-w,top,-d), b = new(w,top,-d);
        Vector3 c = new(w,top,d), e = new(-w,top,d);
        Vector3 left = new(-ridgeLength,top+rise,0), right = new(ridgeLength,top+rise,0);
        Part(material).Quad(a,b,right,left,Vector3.up);
        Part(material).Quad(c,e,left,right,Vector3.up);
        Part(material).Triangle(b,c,right,Vector3.up);
        Part(material).Triangle(e,a,left,Vector3.up);
        string trim=material=="Pizarra"?"Zinc":"Teja";
        HipCap(trim,a,left);
        HipCap(trim,e,left);
        HipCap(trim,b,right);
        HipCap(trim,c,right);
        HipCap(trim,left,right);
        Tube("Zinc",a+Vector3.down*.025f,b+Vector3.down*.025f,.049f,.049f,12);
        Tube("Zinc",e+Vector3.down*.025f,c+Vector3.down*.025f,.049f,.049f,12);
        RoofChimney(Mathf.Min(ridgeLength*.67f,1.79f),top+rise-.23f,.53f,seed%2==0);
    }

    private void Cornice(float y,float w,float d,bool crown)
    {
        BeveledBlock("Caliza",new Vector3(0,y-.111f,0),new Vector3(w+.113f,.15f,d+.11f),.033f);
        BeveledBlock("Cornisa",new Vector3(0,y-.031f,0),new Vector3(w+.23f,.085f,d+.23f),.019f);
        if (!crown) return;
        BeveledBlock("Cornisa",new Vector3(0,y+.061f,0),new Vector3(w+.39f,.10f,d+.39f),.027f);
        int corbels=Mathf.FloorToInt(w/.36f)-1;
        for(int i=0;i<corbels;i++)
        {
            float x=(i-(corbels-1)*.5f)*.344f;
            foreach(int side in new[]{-1,1})
                BeveledBlock("Caliza",new Vector3(x,y-.229f,side*(d*.5f+.047f)),new Vector3(.139f,.16f,.167f),.031f);
        }
    }

    private void Rustication(float w,float face,bool shops)
    {
        for(int line=0;line<6;line++)
        {
            float y=.47f+line*.269f;
            float edge=w*.5f-.40f, aisle=.67f;
            float windowX=w*.27f, opening=shops?.765f:.60f;
            foreach(int side in new[]{-1,1})
            {
                StoneBand(side,aisle,windowX-opening);
                StoneBand(side,windowX+opening,edge);
                if(line is 0 or 5 && !shops)
                    StoneBand(side,windowX-opening,windowX+opening);
                void StoneBand(int direction,float from,float to)
                {
                    if(to-from<.05f) return;
                    BeveledBlock(line%3==1?"Caliza":"Cornisa",
                        new Vector3(direction*(to+from)*.5f,y,face-.019f),new Vector3(to-from,.226f,.066f),.012f);
                }
            }
        }
    }

    private void RenderDownpipe(float x,float z,float top)
    {
        Vector3 At(float y,float cross,float depth) => new Vector3(x+cross,y,z+depth);
        Tube("Zinc",At(.13f,0,-.012f),At(top-.27f,0,0),.035f,.035f,10);
        Tube("Zinc",At(top-.27f,0,0),At(top-.015f,0,-.081f),.035f,.030f,10);
        Tube("Zinc",At(.13f,0,-.012f),At(.078f,0,-.117f),.035f,.035f,10);
        for (float h=.48f;h<top-.33f;h+=1.07f)
            Tube("Forja",At(h,0,0),At(h+.026f,0,0),.043f,.043f,10);
    }

    private void StoneArch(float x,float y,float face,float radius,float rise)
    {
        const int stones=9;
        for(int index=0;index<stones;index++)
        {
            float angleA=(index+.025f)*Mathf.PI/stones;
            float angleB=(index+.975f)*Mathf.PI/stones;
            var stone = Part(index==4?"Cornisa":"Caliza");
            float rim=index==4?.111f:.081f;
            Vector3 At(float angle,float inset,float depth) =>
                new Vector3(x+Mathf.Cos(angle)*(radius+inset),y+Mathf.Sin(angle)*(rise+inset),face+depth);
            var a=At(angleA,0,0); var b=At(angleB,0,0);
            var c=At(angleB,rim,0); var d=At(angleA,rim,0);
            stone.Quad(a,b,c,d,Vector3.back);
            stone.Quad(d,c,At(angleB,rim,.071f),At(angleA,rim,.071f),new Vector3(c.x-x,c.y-y,0));
        }
    }

    private void HipCap(string material,Vector3 from,Vector3 to)
    {
        int pieces=Mathf.CeilToInt(Vector3.Distance(from,to)/.29f);
        for(int index=0;index<pieces;index++)
        {
            var a=Vector3.Lerp(from,to,(float)index/pieces)+Vector3.up*.035f;
            var b=Vector3.Lerp(from,to,Mathf.Min(1f,(index+1.03f)/pieces))+Vector3.up*.035f;
            Tube(material,a,b,.067f,.058f,9);
        }
    }

    private void RoofChimney(float x,float y,float z,bool dual)
    {
        float width=dual?.69f:.47f;
        BeveledBlock("Ladrillo",new Vector3(x,y+.34f,z),new Vector3(width,.87f,.51f),.028f);
        BeveledBlock("Zinc",new Vector3(x,y+.02f,z),new Vector3(width+.105f,.084f,.63f),.019f);
        BeveledBlock("Caliza",new Vector3(x,y+.78f,z),new Vector3(width+.14f,.118f,.664f),.028f);
        foreach(float offset in dual?new[]{-.154f,.154f}:new[]{0f})
        {
            Tube("Teja",new Vector3(x+offset,y+.82f,z),new Vector3(x+offset,y+1.015f,z),.123f,.107f,12);
            Tube("Caucho",new Vector3(x+offset,y+1.015f,z),new Vector3(x+offset,y+1.020f,z),.081f,.081f,12);
        }
    }

    private void Mansard(float width,float depth,float y,string joinery)
    {
        float w=width*.5f+.09f, d=depth*.5f+.085f;
        float innerW=w-.63f, innerD=d-.68f;
        const float rise=1.41f;
        Vector3[] bottom={new(-w,y,-d),new(w,y,-d),new(w,y,d),new(-w,y,d)};
        Vector3[] roof={new(-innerW,y+rise,-innerD),new(innerW,y+rise,-innerD),
            new(innerW,y+rise,innerD),new(-innerW,y+rise,innerD)};
        var slate=Part("Pizarra");
        for(int i=0;i<4;i++)
        {
            int next=(i+1)%4;
            Vector3 outward=(bottom[i]+bottom[next])*.5f-new Vector3(0,y,0)+Vector3.up;
            slate.Quad(bottom[i],bottom[next],roof[next],roof[i],outward);
            HipCap("Zinc",bottom[i],roof[i]);
            Tube("Zinc",roof[i],roof[next],.045f,.045f,10);
        }
        Box("Zinc",0,y+rise+.025f,0,innerW*2,.07f,innerD*2);
        for(int i=-1;i<=1;i++)
        {
            float x=i*width*.255f, z=-d+.167f;
            BeveledBlock("Caliza",new Vector3(x,y+.645f,z+.10f),new Vector3(.914f,1.08f,.57f),.046f);
            Box(joinery,x,y+.62f,z-.195f,.704f,.739f,.080f);
            Box(i==0?"Vidrio encendido":"Vidrio",x,y+.62f,z-.247f,.566f,.605f,.030f);
            Box("Forja",x,y+.62f,z-.266f,.035f,.625f,.022f);
            Box("Cornisa",x,y+.24f,z-.216f,.84f,.075f,.18f);
            Vector3 left=new(x-.51f,y+1.15f,z-.27f), right=new(x+.51f,y+1.15f,z-.27f);
            Vector3 top=new(x,y+1.46f,z-.27f);
            slate.Quad(left,top,top+Vector3.forward*.80f,left+Vector3.forward*.80f,Vector3.up);
            slate.Quad(top,right,right+Vector3.forward*.80f,top+Vector3.forward*.80f,Vector3.up);
            Part("Cornisa").Triangle(left,right,top,Vector3.back);
        }
        RoofChimney(innerW*.68f,y+rise,.59f,true);
    }

    private void TerraceRoof(float w,float d,float top,string joinery)
    {
        Box("Adoquín rojo",0,top+.058f,0,w-.11f,.12f,d-.12f);
        foreach(int side in new[]{-1,1})
        {
            BeveledBlock("Caliza",new Vector3(0,top+.33f,side*(d*.5f-.11f)),new Vector3(w,.54f,.21f),.034f);
            BeveledBlock("Cornisa",new Vector3(0,top+.62f,side*(d*.5f-.11f)),new Vector3(w+.05f,.092f,.29f),.025f);
            BeveledBlock("Caliza",new Vector3(side*(w*.5f-.11f),top+.33f,0),new Vector3(.21f,.54f,d-.27f),.034f);
            BeveledBlock("Cornisa",new Vector3(side*(w*.5f-.11f),top+.62f,0),new Vector3(.29f,.092f,d-.23f),.025f);
            foreach(int depth in new[]{-1,1})
                BeveledBlock("Madera",new Vector3(side*1.24f,top+1.16f,depth*.92f+.24f),
                    new Vector3(.121f,2.08f,.121f),.017f);
            BeveledBlock("Madera",new Vector3(side*1.24f,top+2.21f,.24f),
                new Vector3(.171f,.174f,2.36f),.022f);
            WindowBox(side*(w*.5f-.50f),top+.24f,-d*.5f+.51f);
            WindowBox(side*(w*.5f-.59f),top+.24f,d*.5f-.64f);
        }
        for(int i=-4;i<=4;i++)
            BeveledBlock("Madera",new Vector3(0,top+2.34f,.24f+i*.237f),new Vector3(2.83f,.102f,.092f),.018f);
        BeveledBlock(joinery,new Vector3(w*.31f,top+.53f,d*.28f),new Vector3(.89f,.98f,1.04f),.055f);
        RoofChimney(-w*.35f,top+.12f,d*.27f,false);
    }

    private void GabledRoof(float width,float depth,float top,string material,string wall)
    {
        float w=width*.5f+.16f,d=depth*.5f+.22f;
        float rise=width*.29f;
        Vector3 a=new(-w,top,-d), b=new(w,top,-d);
        Vector3 c=new(w,top,d), e=new(-w,top,d);
        Vector3 ridgeFront=new(0,top+rise,-d),ridgeBack=new(0,top+rise,d);
        Part(material).Quad(a,ridgeFront,ridgeBack,e,Vector3.up);
        Part(material).Quad(ridgeFront,b,c,ridgeBack,Vector3.up);
        Part(wall).Triangle(a+Vector3.forward*.20f,b+Vector3.forward*.20f,ridgeFront+Vector3.forward*.20f,Vector3.back);
        Part(wall).Triangle(c+Vector3.back*.20f,e+Vector3.back*.20f,ridgeBack+Vector3.back*.20f,Vector3.forward);
        HipCap("Teja",ridgeFront,ridgeBack);
        Tube("Cornisa",a,ridgeFront,.074f,.074f,9);
        Tube("Cornisa",ridgeFront,b,.074f,.074f,9);
        Tube("Zinc",a,e,.053f,.053f,9);
        Tube("Zinc",b,c,.053f,.053f,9);
        Tube("Cornisa",new Vector3(0,top+.53f,-d+.18f),new Vector3(0,top+.53f,-d+.14f),.242f,.231f,24);
        Tube("Forja",new Vector3(0,top+.53f,-d+.14f),new Vector3(0,top+.53f,-d+.123f),.184f,.184f,24);
        RoofChimney(w*.39f,top+rise*.4f,d*.46f,false);
    }
}
