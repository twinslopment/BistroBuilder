using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private const string Folder = "Assets/Resources/BistroBuilder/Neighborhood";
    private const string PrefabPath = Folder + "/Barrio de los Tilos.prefab";
    private const string GeometryPath = "Assets/Art/Barrio de los Tilos.asset";
    private const string OviedoPrefabPath = Folder + "/Calle Miguel Ángel Blanco.prefab";
    private const string OviedoGeometryPath = "Assets/Art/Calle Miguel Ángel Blanco.asset";
    private readonly string geometryPath;
    private readonly Dictionary<string, UnityEngine.Object> assets = new();
    private readonly HashSet<string> usedAssets = new();
    private readonly List<Light> lights = new();
    private readonly List<Renderer> lanternGlass = new();
    private readonly List<Renderer> apartmentGlass = new();
    private readonly GameObject root;
    private readonly Dictionary<string, Material> palette = new();
    private Transform group;
    private readonly Dictionary<string, Geometry> geometry = new();
    private readonly Dictionary<string, Geometry> awningGeometry = new();
    private readonly List<MeshFilter> windLeaves = new();
    private readonly List<MeshFilter> windAwnings = new();
    private readonly List<Bounds> rainRoads = new();
    private readonly List<MeshRenderer> rainAsphalt = new();

    [MenuItem("Bistro Builder/Entorno/Generar Barrio de los Tilos")]
    internal static void Bake() => BakePreview(false);

    [MenuItem("Bistro Builder/Entorno/Generar calle Miguel Ángel Blanco")]
    internal static void BakeOviedo() => BakePreview(true);

    private BistroBuilderNeighborhoodAuthoring(bool oviedo)
    {
        photoFinishes = !oviedo;
        geometryPath = oviedo ? OviedoGeometryPath : GeometryPath;
        root = new GameObject(oviedo ? "Calle Miguel Ángel Blanco" : "Barrio de los Tilos");
    }

    private static void BakePreview(bool oviedo)
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Resources/BistroBuilder", "Neighborhood");
        if (!oviedo)
            ConfigurePhotoImporters();

        var authoring = new BistroBuilderNeighborhoodAuthoring(oviedo);
        try
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(authoring.geometryPath))
                authoring.assets.Add(asset.name, asset);
            authoring.BuildPalette();
            if (oviedo)
            {
                authoring.BuildOviedoPalette();
                authoring.BuildOviedo();
                authoring.root.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                authoring.BuildBranchMaterials();
                authoring.BuildNeighborhood();
            }
            authoring.FlushGeometry();
            authoring.Validate();
            var component = authoring.root.AddComponent<BistroBuilderNeighborhood>();
            var serialized = new SerializedObject(component);
            SetObjects(serialized.FindProperty("streetlights"), authoring.lights);
            SetObjects(serialized.FindProperty("lanternGlass"), authoring.lanternGlass);
            SetObjects(serialized.FindProperty("apartmentGlass"), authoring.apartmentGlass);
            if (oviedo)
                serialized.FindProperty("daylightSkybox").objectReferenceValue = authoring.CreateOviedoSky();
            else
            {
                var environment = authoring.CreatePhotoSky();
                serialized.FindProperty("daylightSkybox").objectReferenceValue = environment.Sky;
                serialized.FindProperty("daylightReflection").objectReferenceValue = environment.Reflection;
                var weather = authoring.root.AddComponent<BistroBuilderNeighborhoodWeather>();
                var weatherData = new SerializedObject(weather);
                SetObjects(weatherData.FindProperty("leaves"), authoring.windLeaves);
                SetObjects(weatherData.FindProperty("awnings"), authoring.windAwnings);
                SetObjects(weatherData.FindProperty("asphalt"), authoring.rainAsphalt);
                var roads = weatherData.FindProperty("roads");
                roads.arraySize = authoring.rainRoads.Count;
                for (int i = 0; i < roads.arraySize; i++)
                    roads.GetArrayElementAtIndex(i).boundsValue = authoring.rainRoads[i];
                weatherData.ApplyModifiedPropertiesWithoutUndo();
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            if (PrefabUtility.SaveAsPrefabAsset(authoring.root, oviedo ? OviedoPrefabPath : PrefabPath) == null)
                throw new InvalidOperationException("No se pudo guardar el prefab del entorno.");
            authoring.PruneGeneratedAssets();
            AssetDatabase.SaveAssets();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(authoring.root);
        }
    }

    private void Validate()
    {
        if (lights.Count < 12 || lanternGlass.Count == 0 || apartmentGlass.Count < 8 ||
            root.GetComponentsInChildren<Collider>(true).Length != 0)
            throw new InvalidOperationException("El barrio requiere alumbrado, viviendas y geometría exclusivamente visual.");
        foreach (string material in new[] { "Asfalto", "Caliza", "Teja", "Pizarra", "Corteza" })
            if (!palette[material].IsKeywordEnabled("_NORMALMAP") || palette[material].GetTexture("_BumpMap") == null)
                throw new InvalidOperationException($"Falta el relieve de {material}.");
        if (photoFinishes)
        {
            int mappedMaterials = palette.Values.Count(material =>
                material.IsKeywordEnabled("_NORMALMAP") && material.GetTexture("_OcclusionMap") != null);
            if (mappedMaterials != palette.Count || photography.Count < 16)
                throw new InvalidOperationException("El barrio necesita materiales PBR en todas las superficies.");
            if (rainRoads.Count != 4 || rainAsphalt.Count < 2 || windLeaves.Count == 0 || windAwnings.Count == 0 ||
                Resources.Load<Shader>("BistroBuilder/Weather/RoadPuddles") == null ||
                Resources.Load<Shader>("BistroBuilder/Weather/RoadRain") == null)
                throw new InvalidOperationException("Faltan superficies de lluvia o mallas flexibles en los Tilos.");
        }

        foreach (int minute in new[] { 0, 360, 435, 720, 1170, 1245, 1439 })
        {
            float expected = minute is <= 360 or >= 1245 ? 1f : 0f;
            if (!Mathf.Approximately(BistroBuilderNeighborhood.NightFraction(minute), expected))
                throw new InvalidOperationException($"Transición de luz inválida a los {minute} minutos.");
        }

        var premises = new Bounds(Vector3.up * 6f, new Vector3(19.98f, 12f, 19.98f));
        foreach (Transform block in root.transform)
        {
            if (!block.name.StartsWith("Vivienda", StringComparison.Ordinal))
                continue;
            if (block.GetComponentsInChildren<Renderer>().Any(renderer => renderer.bounds.Intersects(premises)))
                throw new InvalidOperationException($"La fachada {block.name} invade la parcela del restaurante.");
        }
    }

    private static void SetObjects<T>(SerializedProperty property, List<T> objects) where T : UnityEngine.Object
    {
        property.arraySize = objects.Count;
        for (int index = 0; index < objects.Count; index++)
            property.GetArrayElementAtIndex(index).objectReferenceValue = objects[index];
    }

    private T SaveAsset<T>(T value, string name) where T : UnityEngine.Object
    {
        value.name = name;
        usedAssets.Add(name);
        if (assets.TryGetValue(name, out var existing))
        {
            EditorUtility.CopySerialized(value, existing);
            UnityEngine.Object.DestroyImmediate(value);
            EditorUtility.SetDirty(existing);
            return (T)existing;
        }

        if (assets.Count == 0)
            AssetDatabase.CreateAsset(value, geometryPath);
        else
            AssetDatabase.AddObjectToAsset(value, geometryPath);
        assets.Add(name, value);
        return value;
    }

    private void PruneGeneratedAssets()
    {
        foreach (var (name, asset) in assets)
            if (!usedAssets.Contains(name) && AssetDatabase.IsSubAsset(asset))
                UnityEngine.Object.DestroyImmediate(asset, true);
    }

    private void Begin(string name, float x = 0f, float z = 0f, float yaw = 0f)
    {
        FlushGeometry();
        group = new GameObject(name).transform;
        group.SetParent(root.transform, false);
        group.localPosition = new Vector3(x, 0, z);
        group.localRotation = Quaternion.Euler(0, yaw, 0);
    }

    private void FlushGeometry()
    {
        foreach (var (key, part) in geometry)
        {
            var renderer = AddGeometry(key, key, part, out var filter);
            if (key is "Vidrio encendido" or "Difusor")
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                (key == "Difusor" ? lanternGlass : apartmentGlass).Add(renderer);
            }
            if (!photoFinishes) continue;
            if (key is GreenBranches or GoldenBranches)
                windLeaves.Add(filter);
            if (key is "Asfalto" or "Asfalto oscuro")
                rainAsphalt.Add(renderer);
        }
        geometry.Clear();
        foreach (var (key, part) in awningGeometry)
        {
            AddGeometry("Toldo · " + key, key, part, out var filter);
            windAwnings.Add(filter);
        }
        awningGeometry.Clear();
    }

    private MeshRenderer AddGeometry(string name, string key, Geometry part, out MeshFilter filter)
    {
        var child = new GameObject(name) { layer = 2 };
        child.transform.SetParent(group, false);
        Material material = palette[key];
        filter = child.AddComponent<MeshFilter>();
        filter.sharedMesh = SaveAsset(part.ToMesh(material.IsKeywordEnabled("_NORMALMAP")), group.name + " · " + name);
        var renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private Geometry Part(string material)
    {
        if (!geometry.TryGetValue(material, out var part))
        {
            part = new Geometry();
            geometry.Add(material, part);
        }
        return part;
    }

    private void BuildPalette()
    {
        AddMaterial("Asfalto", 0x474C51, .24f, grain: .25f);
        AddMaterial("Asfalto oscuro", 0x373F46, .28f, grain: .23f);
        AddMaterial("Marca vial", 0xE8DECA, .24f, grain: .20f);
        AddMaterial("Bordillo", 0xB2A693, .14f, grain: .08f);
        AddMaterial("Junta", 0x81766A, .09f);
        AddMaterial("Piedra clara", 0xC2AB91, .14f, grain: .09f);
        AddMaterial("Piedra media", 0xB09B85, .12f, grain: .08f);
        AddMaterial("Piedra tostada", 0xA48D76, .13f, grain: .09f);
        AddMaterial("Adoquín rojo", 0x9D6B59, .13f, grain: .24f);
        AddMaterial("Grava", 0xA69B81, .12f, grain: .24f);
        AddMaterial("Tierra", 0x5A5144, .10f, grain: .20f);
        AddMaterial("Hierba", 0x677656, .14f, grain: .34f);
        AddMaterial("Hierba oscura", 0x566647, .12f, grain: .31f);
        AddMaterial("Caliza", 0xD0BD9A, .19f, grain: .06f);
        AddMaterial("Cornisa", 0xE7CDB0, .18f, grain: .06f);
        AddMaterial("Ocre", 0xD2A06A, .17f, grain: .09f);
        AddMaterial("Rosa", 0xB87965, .16f, grain: .08f);
        AddMaterial("Verde salvia", 0x96A890, .17f, grain: .08f);
        AddMaterial("Marfil", 0xE2CAA9, .18f, grain: .08f);
        AddMaterial("Arena", 0xB69173, .16f, grain: .08f);
        AddMaterial("Ladrillo", 0x985B4C, .19f, grain: .22f);
        AddMaterial("Ladrillo oscuro", 0x7B5448, .16f, grain: .22f);
        AddMaterial("Teja", 0x9F5949, .28f, grain: .21f);
        AddMaterial("Teja clara", 0xB47056, .28f, grain: .22f);
        AddMaterial("Pizarra", 0x4E535F, .34f, grain: .18f);
        AddMaterial("Zinc", 0x87929A, .49f, metallic: .55f);
        AddMaterial("Forja", 0x303734, .36f, metallic: .33f);
        AddMaterial("Bronce", 0x9F8359, .49f, metallic: .38f);
        AddMaterial("Madera", 0x795235, .32f, grain: .21f);
        AddMaterial("Corteza", 0x605044, .19f, grain: .27f);
        AddMaterial("Verde botella", 0x3D5C55, .28f, grain: .05f);
        AddMaterial("Azul petróleo", 0x3F5C69, .28f);
        AddMaterial("Burdeos", 0x774140, .29f);
        AddMaterial("Vidrio", 0x455D6B, .56f);
        AddMaterial("Vidrio encendido", 0x65717B, .43f, emission: true);
        AddMaterial("Difusor", 0xE2CFAC, .50f, emission: true);
        AddMaterial("Olivo", 0x62704B, .12f);
        AddMaterial("Hoja clara", 0x839A54, .24f);
        AddMaterial("Hoja oscura", 0x3B5940, .24f);
        AddMaterial("Copa dorada", 0xB3A052, .23f);
        AddMaterial("Hoja fresca", 0x6D8849, .24f);
        AddMaterial("Flor", 0xD99382, .16f);
        AddMaterial("Caucho", 0x21282A, .18f);
        AddMaterial("Verde automóvil", 0x346C60, .73f, metallic: .30f);
        AddMaterial("Rojo automóvil", 0xA2463D, .72f, metallic: .25f);
        AddMaterial("Marfil automóvil", 0xD4C599, .71f, metallic: .17f);
        AddMaterial("Cristal automóvil", 0x455A65, .84f, metallic: .20f);
        AddMaterial("Difusor coche", 0xDED7BD, .58f);
        AddMaterial("Cromo", 0xB8BCC0, .65f, metallic: .65f);
        AddMaterial("Piloto", 0xA93531, .56f);
    }

    private void AddMaterial(string key, uint rgb, float smoothness, float grain = 0f, bool emission = false, float metallic = 0f)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        if (photoFinishes)
        {
            ConfigurePhotographicMaterial(material,key,color);
        }
        else if (grain > 0f)
        {
            SetSurfaceTextures(material, key, color, grain);
            material.SetColor("_BaseColor", Color.white);
        }
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }
        palette.Add(key, SaveAsset(material, key));
    }

    private void Box(string material, float x, float y, float z, float w, float h, float d, float yaw = 0f)
    {
        var part = Part(material);
        var center = new Vector3(x, y, z);
        var rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 Corner(float a, float b, float c) => center + rotation * new Vector3(a * w / 2, b * h / 2, c * d / 2);
        Vector3 offset = photoFinishes ? group.localPosition*.19f : Vector3.zero;
        offset += photoFinishes ? center : Vector3.zero;
        Vector2 xy = new Vector2(offset.x,offset.y), zy = new Vector2(offset.z,offset.y), xz = new Vector2(offset.x,offset.z);
        part.Quad(Corner(-1,-1,-1), Corner(1,-1,-1), Corner(1,1,-1), Corner(-1,1,-1), rotation * Vector3.back,origin:xy);
        part.Quad(Corner(1,-1,1), Corner(-1,-1,1), Corner(-1,1,1), Corner(1,1,1), rotation * Vector3.forward,origin:xy);
        part.Quad(Corner(1,-1,-1), Corner(1,-1,1), Corner(1,1,1), Corner(1,1,-1), rotation * Vector3.right,origin:zy);
        part.Quad(Corner(-1,-1,1), Corner(-1,-1,-1), Corner(-1,1,-1), Corner(-1,1,1), rotation * Vector3.left,origin:zy);
        part.Quad(Corner(-1,1,-1), Corner(1,1,-1), Corner(1,1,1), Corner(-1,1,1), Vector3.up,origin:xz);
        part.Quad(Corner(-1,-1,1), Corner(1,-1,1), Corner(1,-1,-1), Corner(-1,-1,-1), Vector3.down,origin:xz);
    }

    private void Tube(string material, Vector3 bottom, Vector3 top, float lower, float upper, int sides = 8)
    {
        var part = Part(material);
        var axis = (top - bottom).normalized;
        var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up).normalized;
        var across = Vector3.Cross(axis, side);
        for (int i = 0; i < sides; i++)
        {
            Vector3 Ring(int index)
            {
                float angle = index * Mathf.PI * 2 / sides;
                return Mathf.Cos(angle) * side + Mathf.Sin(angle) * across;
            }
            Vector3 a = Ring(i), b = Ring(i + 1);
            var uv = photoFinishes ? new Vector2(i*Mathf.PI*2f*lower/sides,bottom.y) : Vector2.zero;
            part.Quad(bottom + a * lower, bottom + b * lower, top + b * upper, top + a * upper, a + b,origin:uv);
            part.Triangle(top, top + a * upper, top + b * upper, axis);
            part.Triangle(bottom, bottom + b * lower, bottom + a * lower, -axis);
        }
    }

    private void Ellipsoid(string material, Vector3 center, Vector3 radius, int sides = 10, int rows = 6)
    {
        var part = Part(material);
        Vector3 Vertex(int column, int row)
        {
            float latitude = Mathf.PI * ((float)row / rows - .5f);
            float longitude = Mathf.PI * 2 * column / sides;
            return center + Vector3.Scale(radius, new Vector3(
                Mathf.Cos(latitude) * Mathf.Cos(longitude),
                Mathf.Sin(latitude), Mathf.Cos(latitude) * Mathf.Sin(longitude)));
        }
        for (int row = 0; row < rows; row++)
        for (int side = 0; side < sides; side++)
        {
            Vector3 a = Vertex(side, row), b = Vertex(side + 1, row);
            Vector3 c = Vertex(side + 1, row + 1), d = Vertex(side, row + 1);
            Vector3 normal = (a + b + c + d) / 4 - center;
            if (row == 0) part.Triangle(a, c, d, normal);
            else if (row == rows - 1) part.Triangle(a, b, c, normal);
            else part.Quad(a, b, c, d, normal);
        }
    }

    private sealed class Geometry
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Vector2> uv = new();
        private readonly List<Vector2> clothFlex = new();
        private readonly List<int> indices = new();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            var normal = FaceNormal(a, b, c, outward);
            normals.Add(normal); normals.Add(normal); normals.Add(normal);
            uv.Add(Vector2.zero);
            uv.Add(new Vector2(Vector3.Distance(a,b), 0));
            uv.Add(new Vector2(Vector3.Dot(c-a,(b-a).normalized), Vector3.Cross(b-a,c-a).magnitude / Mathf.Max(.001f,Vector3.Distance(a,b))));
            AddTriangle(start, start + 1, start + 2, Vector3.Dot(Vector3.Cross(b-a,c-a), outward) < 0f);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, bool normalizedUV = false,
            Vector2 origin = default)
        {
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            var normal = FaceNormal(a, b, c, outward);
            normals.Add(normal); normals.Add(normal); normals.Add(normal); normals.Add(normal);
            if (normalizedUV)
            {
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            }
            else
            {
                Vector3 u = (b-a).normalized;
                Vector3 v = Vector3.Cross(normal,u).normalized;
                if (Vector3.Dot(d-a,v) < 0f) v = -v;
                Vector2 Project(Vector3 vertex) => origin + new Vector2(Vector3.Dot(vertex-a,u),Vector3.Dot(vertex-a,v));
                uv.Add(origin); uv.Add(Project(b)); uv.Add(Project(c)); uv.Add(Project(d));
            }
            bool flip = Vector3.Dot(Vector3.Cross(b-a,c-a), outward) < 0f;
            AddTriangle(start, start + 1, start + 2, flip);
            AddTriangle(start, start + 2, start + 3, flip);
        }

        public void Card(Vector3 bottom, Vector3 axis, Vector3 width, Rect coordinates)
        {
            int start = vertices.Count;
            var normal = Vector3.Cross(width,axis).normalized;
            // Rounded branch normals soften the edge between the intersecting leaves.
            normal = (normal + Vector3.up*.40f).normalized;
            vertices.Add(bottom-width);
            vertices.Add(bottom+width);
            vertices.Add(bottom+axis+width*.73f);
            vertices.Add(bottom+axis-width*.73f);
            normals.Add(normal); normals.Add(normal); normals.Add(normal); normals.Add(normal);
            uv.Add(new Vector2(coordinates.xMin,coordinates.yMin));
            uv.Add(new Vector2(coordinates.xMax,coordinates.yMin));
            uv.Add(new Vector2(coordinates.xMax,coordinates.yMax));
            uv.Add(new Vector2(coordinates.xMin,coordinates.yMax));
            AddTriangle(start,start+1,start+2,false);
            AddTriangle(start,start+2,start+3,false);
        }

        public void Cloth(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward,
            Vector2 origin, float flexNear, float flexFar)
        {
            Quad(a, b, c, d, outward, origin: origin);
            clothFlex.Add(new Vector2(flexNear, 0));
            clothFlex.Add(new Vector2(flexNear, 0));
            clothFlex.Add(new Vector2(flexFar, 0));
            clothFlex.Add(new Vector2(flexFar, 0));
        }

        private static Vector3 FaceNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            var normal = Vector3.Cross(b-a,c-a).normalized;
            return Vector3.Dot(normal,outward) < 0f ? -normal : normal;
        }

        public void SmoothCrown(Vector3 center, Vector3 radius, float phase, int sides, int rows)
        {
            int start = vertices.Count;
            for (int row = 0; row <= rows; row++)
            {
                float v = (float)row / rows;
                float latitude = Mathf.PI * (v - .5f);
                for (int column = 0; column <= sides; column++)
                {
                    float u = (float)column / sides;
                    float longitude = u * Mathf.PI * 2;
                    var radial = new Vector3(Mathf.Cos(longitude) * Mathf.Cos(latitude),
                        Mathf.Sin(latitude), Mathf.Sin(longitude) * Mathf.Cos(latitude));
                    float shape = 1f + Mathf.Cos(latitude)*(
                        .105f*Mathf.Sin(longitude*3 + phase)*Mathf.Cos(latitude*3)
                        + .079f*Mathf.Sin(latitude*7 + longitude*5 - phase));
                    vertices.Add(center + Vector3.Scale(radial, radius) * shape);
                    normals.Add(new Vector3(radial.x/radius.x, radial.y/radius.y, radial.z/radius.z).normalized);
                    uv.Add(new Vector2(u,v));
                }
            }
            int stride = sides + 1;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < sides; column++)
            {
                int a = start + stride*row + column, b = a+1, c = b+stride, d = a+stride;
                if (row != 0) AddTriangle(a,b,c,true);
                if (row != rows-1) AddTriangle(a,c,d,true);
            }
        }

        public void SmoothLoft(Vector3[][] sections)
        {
            int first = vertices.Count;
            int width = sections[0].Length;
            for (int row = 0; row < sections.Length; row++)
            {
                Vector3[] section = sections[row];
                Vector3[] front = sections[Mathf.Min(row+1, sections.Length-1)];
                Vector3[] back = sections[Mathf.Max(row-1, 0)];
                for (int column = 0; column < width; column++)
                {
                    Vector3 across = section[Mathf.Min(column+1, width-1)] - section[Mathf.Max(column-1,0)];
                    Vector3 along = front[column] - back[column];
                    vertices.Add(section[column]);
                    normals.Add(Vector3.Cross(along,across).normalized);
                    uv.Add(new Vector2((float)column/(width-1),(float)row/(sections.Length-1)));
                }
            }
            for (int row = 0; row < sections.Length-1; row++)
            for (int column = 0; column < width-1; column++)
            {
                int a = first + row*width + column;
                AddTriangle(a,a+1,a+width+1,true);
                AddTriangle(a,a+width+1,a+width,true);
            }
        }

        private void AddTriangle(int a, int b, int c, bool flip)
        {
            indices.Add(a);
            indices.Add(flip ? c : b);
            indices.Add(flip ? b : c);
        }

        public Mesh ToMesh(bool needsTangents)
        {
            var mesh = new Mesh { indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            if (clothFlex.Count != 0)
                mesh.SetUVs(1, clothFlex);
            mesh.SetTriangles(indices, 0);
            if (needsTangents)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
