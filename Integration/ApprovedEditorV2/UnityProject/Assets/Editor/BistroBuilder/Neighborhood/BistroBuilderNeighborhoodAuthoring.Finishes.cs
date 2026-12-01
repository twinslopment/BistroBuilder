using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private void SetSurfaceTextures(Material material, string key, Color32 color, float grain)
    {
        const int size = 128;
        var albedo = new Texture2D(size, size, TextureFormat.RGB24, true);
        var normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        var heights = new float[size * size];
        var colors = new Color32[heights.Length];
        var normals = new Color32[heights.Length];
        var random = new System.Random(151);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (float)x / size, v = (float)y / size;
            float broad = TileNoise(u, v, 5, 7);
            float medium = TileNoise(u, v, 19, 29);
            float fine = (float)random.NextDouble();
            float contrast = (broad-.5f)*.72f + (medium-.5f)*.51f + (fine-.5f)*.29f;
            float relief = medium*.44f + fine*.17f + broad*.39f;

            if (key.StartsWith("Ladrillo"))
            {
                if (key.EndsWith("sardinel"))
                    (u,v) = (v,u);
                const int rows = 12, columns = 4;
                float row = v*rows + .012f*(medium-.5f);
                float column = u*columns + (Mathf.FloorToInt(row)%2 == 0 ? 0f : .5f);
                float joint = Mathf.Min(Mathf.Abs(Mathf.Repeat(row+.5f,1f)-.5f),
                    Mathf.Abs(Mathf.Repeat(column+.5f,1f)-.5f)*2.2f);
                float grout = 1f - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.018f,.067f,joint));
                float brickTone = TileNoise((Mathf.Floor(column)+.5f)/columns,
                    (Mathf.Floor(row)+.5f)/rows, 4, 41);
                float factor = 1f - .19f*grout + .31f*(brickTone-.5f);
                Color32 baseColor = Tint(color, factor + contrast*grain*.52f);
                colors[y*size+x] = key.Contains("Oviedo")
                    ? Color32.Lerp(baseColor,new Color32(151,137,122,255),grout*.78f) : baseColor;
                heights[y*size+x] = relief*.34f + (1f-grout)*.44f;
                continue;
            }
            if (key is "Teja" or "Teja clara" or "Pizarra")
            {
                float course = v*(key=="Pizarra" ? 5f : 4f);
                float lane = u*(key=="Pizarra" ? 5f : 7f);
                float seam = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.14f,Mathf.Repeat(course,1f)));
                float roll = .5f+.5f*Mathf.Cos(Mathf.PI*2f*lane);
                float tone = TileNoise((Mathf.Floor(lane)+.5f)/8f,(Mathf.Floor(course)+.5f)/4f,7,13);
                contrast += .72f*(seam-.82f) + .42f*(tone-.5f);
                relief = .40f*relief + .35f*seam + (key=="Pizarra" ? .08f : .29f)*roll;
            }
            if (key is "Madera" or "Corteza")
            {
                float warped = u + .085f*TileNoise(u,v,3,13);
                float fibers = TileNoise(Mathf.Repeat(warped,1f),v,12,49);
                float lines = .5f + .5f * Mathf.Sin(warped*(key=="Madera" ? 88f : 126f)*Mathf.PI);
                contrast += (fibers-.5f)*.56f + (lines-.5f)*.38f;
                relief = .52f*relief + .34f*fibers + .14f*lines;
            }
            if (key == "Persiana marfil")
            {
                float groove = Mathf.Pow(.5f+.5f*Mathf.Cos(v*Mathf.PI*24f),8f);
                contrast = .35f*contrast - groove*.24f;
                relief = .31f*relief - groove*.10f;
            }
            if (key is "Asfalto" or "Asfalto oscuro" or "Grava" or "Tierra")
            {
                contrast += (fine-.5f)*.65f;
                relief += fine*.44f;
            }
            colors[y*size+x] = Tint(color, 1f + grain*contrast);
            heights[y*size+x] = relief;
        }

        float bump = key is "Asfalto" or "Asfalto oscuro" or "Grava" ? .27f : .40f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float At(int xx, int yy) => heights[((yy+size)%size)*size + (xx+size)%size];
            var direction = new Vector3((At(x-1,y)-At(x+1,y))*bump, (At(x,y-1)-At(x,y+1))*bump, 1).normalized;
            normals[y*size+x] = new Color(direction.x*.5f+.5f,direction.y*.5f+.5f,direction.z*.5f+.5f,1f);
        }
        albedo.SetPixels32(colors);
        normal.SetPixels32(normals);
        foreach (Texture2D texture in new[] { albedo, normal })
        {
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;
            texture.Apply(true);
        }
        material.SetTexture("_BaseMap", SaveAsset(albedo, key + " · textura"));
        material.SetTexture("_BumpMap", SaveAsset(normal, key + " · relieve"));
        material.SetFloat("_BumpScale", .92f);
        material.EnableKeyword("_NORMALMAP");
    }

    private static Color32 Tint(Color32 color, float factor)
    {
        byte Channel(byte value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value*factor),0,255);
        return new Color32(Channel(color.r),Channel(color.g),Channel(color.b),255);
    }

    private static float TileNoise(float u, float v, int frequency, float seed)
    {
        u = Mathf.Repeat(u,1f);
        v = Mathf.Repeat(v,1f);
        float x = u*frequency + seed, y = v*frequency - seed;
        float a = Mathf.Lerp(Mathf.PerlinNoise(x,y), Mathf.PerlinNoise(x-frequency,y), Mathf.SmoothStep(0,1,u));
        float b = Mathf.Lerp(Mathf.PerlinNoise(x,y-frequency), Mathf.PerlinNoise(x-frequency,y-frequency), Mathf.SmoothStep(0,1,u));
        return Mathf.Lerp(a,b,Mathf.SmoothStep(0,1,v));
    }

    private void BeveledBlock(string material, Vector3 center, Vector3 size, float bevel, float heading = 0)
    {
        var part = Part(material);
        Quaternion rotation = Quaternion.Euler(0,heading,0);
        float w = size.x*.5f, h = size.y*.5f, d = size.z*.5f;
        bevel = Mathf.Min(bevel,w*.48f,h*.48f,d*.48f);

        Vector3[] Ring(float height, float inset)
        {
            float x = w-inset, z = d-inset, corner = Mathf.Max(.002f,bevel-inset*.56f);
            var local = new[]
            {
                new Vector3(-x+corner,height,-z), new Vector3(x-corner,height,-z),
                new Vector3(x,height,-z+corner), new Vector3(x,height,z-corner),
                new Vector3(x-corner,height,z), new Vector3(-x+corner,height,z),
                new Vector3(-x,height,z-corner), new Vector3(-x,height,-z+corner),
            };
            for (int i=0;i<local.Length;i++)
                local[i] = center + rotation * local[i];
            return local;
        }
        var rings = new[] { Ring(-h,bevel),Ring(-h+bevel,0),Ring(h-bevel,0),Ring(h,bevel) };
        for (int profile=0;profile<rings.Length-1;profile++)
        for (int i=0;i<8;i++)
        {
            int next=(i+1)%8;
            Vector3 a=rings[profile][i], b=rings[profile][next], c=rings[profile+1][next], d0=rings[profile+1][i];
            Vector3 face=(a+b+c+d0)*.25f-center;
            part.Quad(a,b,c,d0,face);
        }
        for (int i=1;i<7;i++)
        {
            part.Triangle(rings[0][0],rings[0][i],rings[0][i+1],Vector3.down);
            part.Triangle(rings[3][0],rings[3][i],rings[3][i+1],Vector3.up);
        }
    }
}
