using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sustituye las piezas provisionales del servicio de camareros por los modelos reales de Meshy (bandeja, plato, comida,
/// vaso, copa, jarra, botella, tablet, datáfono, carta y porta-cuentas). Idempotente: reescribe los mismos prefabs, así
/// que los perfiles conservan sus referencias. Modelos en Assets/Art/Props/WaiterService (metros, centrados).
/// </summary>
public static class BistroBuilderWaiterRealPropsInstaller
{
    public const string Art = "Assets/Art/Props/WaiterService";
    private const string Prefabs = BistroBuilderWaiterServiceInstaller.Root;

    [MenuItem("Bistro Builder/Waiters/Instalar modelos reales del servicio")]
    public static void Install()
    {
        foreach (string file in Directory.GetFiles(Art))
        {
            string path = file.Replace('\\', '/');
            if (path.EndsWith(".obj", StringComparison.Ordinal)) ImportModel(path);
            else if (path.EndsWith(".png", StringComparison.Ordinal)) ImportTexture(path);
        }

        Material ceramic = Lit("Plate", new Color(.93f, .92f, .89f), 0f, .72f);
        Material glass = Transparent("Glass", new Color(.86f, .94f, .97f, .20f), .96f, 3010);
        Material liquid = Transparent("Liquid", new Color(.72f, .86f, .92f, .38f), .9f, 3000);
        Material steak = Textured("Steak"), tray = Textured("Tray"), tablet = Textured("Tablet"), bottle = Textured("Bottle"),
            terminal = Textured("Terminal"), bill = Textured("Bill"), menu = Textured("Menu");

        var plate = Root("Plate"); Mesh(plate, "Model", "Plate", ceramic, .0217f);
        var food = Mesh(plate, "Food", "Steak", steak, .046f); food.transform.localScale = new Vector3(1f, .7f, 1f);
        var platePrefab = Save(plate, "Plate");

        var drink = Root("Drink"); Mesh(drink, "Model", "Glass", glass, .0563f, false); Liquid(drink, "GlassLiquid", liquid, .0563f, .0024f);
        var drinkPrefab = Save(drink, "Drink");
        var wine = Root("WineGlass"); Mesh(wine, "Model", "WineGlass", glass, .10525f, false); Liquid(wine, "WineLiquid", liquid, .105f, .0945f);
        var winePrefab = Save(wine, "WineGlass");

        var trayRoot = Root("Tray"); Body(trayRoot, "TrayBody", new Vector3(.36f, .0142f, .36f)); Mesh(trayRoot, "Model", "Tray", tray, .00525f);
        var trayPrefab = Save(trayRoot, "Tray");
        var tabletRoot = Root("Tablet"); Body(tabletRoot, "TabletBody", new Vector3(.0755f, .0058f, .145f)); Mesh(tabletRoot, "Model", "Tablet", tablet, 0f); Contact(tabletRoot, .003f);
        var tabletPrefab = Save(tabletRoot, "Tablet");
        var terminalRoot = Root("Terminal"); Body(terminalRoot, "TerminalBody", new Vector3(.079f, .05f, .205f)); Mesh(terminalRoot, "Model", "Terminal", terminal, 0f); Contact(terminalRoot, .025f);
        var terminalPrefab = Save(terminalRoot, "Terminal");

        var billRoot = Root("Bill"); Mesh(billRoot, "Model", "Bill", bill, 0f); var billPrefab = Save(billRoot, "Bill");
        var menuRoot = Root("Menu"); Mesh(menuRoot, "Model", "Menu", menu, 0f); var menuPrefab = Save(menuRoot, "Menu");
        var bottleRoot = Root("Bottle"); Mesh(bottleRoot, "Model", "Bottle", bottle, 0f); var bottlePrefab = Save(bottleRoot, "Bottle");
        var jug = Root("Jug"); Mesh(jug, "Model", "Jug", glass, 0f, false); Mesh(jug, "Water", "JugLiquid", liquid, 0f, false); var jugPrefab = Save(jug, "Jug");

        foreach (string path in BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(path);
            if (profile == null) continue;
            profile.platePrefab = platePrefab; profile.drinkPrefab = drinkPrefab; profile.wineGlassPrefab = winePrefab;
            profile.trayPrefab = trayPrefab; profile.tabletPrefab = tabletPrefab; profile.terminalPrefab = terminalPrefab;
            profile.billPrefab = billPrefab; profile.menuPrefab = menuPrefab; profile.bottlePrefab = bottlePrefab; profile.jugPrefab = jugPrefab;
            EditorUtility.SetDirty(profile);
        }
        AssetDatabase.SaveAssets();
        BistroBuilderBBASWaiterGesturesInstaller.ConnectToService();
        bool ok = BistroBuilderBBASWaiterGesturesInstaller.Validate() && Validate();
        Debug.Log("WAITER_REAL_PROPS_INSTALL|" + (ok ? "PASS" : "FAIL"));
        if (!ok) throw new InvalidOperationException("Los modelos reales del servicio no pasan la validación.");
    }

    /// <summary>Ningún objeto del servicio puede volver a ser una pieza básica de Unity.</summary>
    public static bool Validate()
    {
        bool ok = true;
        foreach (string path in BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles)
        {
            var p = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(path);
            if (p == null) continue;
            foreach (var prefab in new[] { p.platePrefab, p.drinkPrefab, p.wineGlassPrefab, p.trayPrefab, p.tabletPrefab, p.terminalPrefab, p.billPrefab, p.menuPrefab, p.bottlePrefab, p.jugPrefab })
            {
                if (prefab == null) { Debug.LogError("WAITER_REAL_PROPS|" + path + ": falta un modelo"); ok = false; continue; }
                foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh == null || !AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(Art, StringComparison.Ordinal))
                    { Debug.LogError("WAITER_REAL_PROPS|" + prefab.name + "/" + filter.name + ": no usa un modelo real"); ok = false; }
            }
        }
        return ok;
    }

    public static void InstallBatch()
    {
        try { Install(); Preview(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static void ImportModel(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.globalScale = 1f; importer.useFileScale = true; importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import; importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None; importer.isReadable = false;
        importer.SaveAndReimport();
    }

    private static void ImportTexture(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool normal = path.EndsWith("_normal.png", StringComparison.Ordinal), data = path.EndsWith("_metalsmooth.png", StringComparison.Ordinal);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !normal && !data; importer.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.maxTextureSize = path.Contains("/Menu_color") || path.Contains("/Terminal_color") ? 2048 : 1024;
        importer.mipmapEnabled = true; importer.anisoLevel = 4;
        importer.SaveAndReimport();
    }

    private static Material Asset(string name)
    {
        string path = Art + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        return material;
    }

    private static Material Lit(string name, Color color, float metallic, float smoothness)
    {
        var m = Asset(name); m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m); return m;
    }

    private static Material Textured(string name)
    {
        var m = Lit(name, Color.white, 0f, .45f);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + name + "_color.png"));
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + name + "_normal.png");
        var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/" + name + "_metalsmooth.png");
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (metal != null) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); }
        EditorUtility.SetDirty(m); return m;
    }

    private static Material Transparent(string name, Color color, float smoothness, int queue)
    {
        var m = Lit(name, color, 0f, smoothness);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = queue;
        EditorUtility.SetDirty(m); return m;
    }

    private static GameObject Root(string name) => new GameObject(name);

    private static GameObject Mesh(GameObject root, string name, string model, Material material, float y, bool shadow = true)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/" + model + ".obj");
        var filter = source != null ? source.GetComponentInChildren<MeshFilter>() : null;
        if (filter == null) throw new InvalidOperationException("Falta el modelo " + model);
        var go = new GameObject(name); go.transform.SetParent(root.transform, false); go.transform.localPosition = new Vector3(0f, y, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
        var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
        if (!shadow) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // El líquido cuelga de un pivote en el fondo del vaso para poder subir el nivel.
    private static void Liquid(GameObject root, string model, Material material, float centre, float bottom)
    {
        var pivot = new GameObject("Liquid"); pivot.transform.SetParent(root.transform, false); pivot.transform.localPosition = new Vector3(0f, bottom, 0f);
        Mesh(pivot, "Mesh", model, material, centre - bottom, false);
    }

    private static void Body(GameObject root, string name, Vector3 size)
    {
        var body = new GameObject(name); body.transform.SetParent(root.transform, false); body.transform.localScale = size;
    }

    private static void Contact(GameObject root, float y)
    {
        var contact = new GameObject("ScreenContact"); contact.transform.SetParent(root.transform, false); contact.transform.localPosition = new Vector3(0f, y, 0f);
    }

    private static GameObject Save(GameObject root, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    /// <summary>Foto de todos los objetos juntos para revisarlos (output/modelos_reales.png).</summary>
    private static void Preview()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects);
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceInstaller.ProfilePath);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.localScale = new Vector3(2.4f, .02f, 1.4f); floor.transform.position = new Vector3(0f, -.01f, 0f);
        floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.36f, .20f, .13f) };
        void Put(GameObject prefab, float x, float z, float y, Vector3 euler) => UnityEngine.Object.Instantiate(prefab, new Vector3(x, y, z), Quaternion.Euler(euler));
        Put(profile.platePrefab, -.55f, -.18f, 0f, Vector3.zero); Put(profile.trayPrefab, -.15f, -.15f, .008f, Vector3.zero);
        foreach (var pair in new[] { new { d = "dish_agua", x = .12f }, new { d = "dish_vino", x = .25f }, new { d = "dish_refresco", x = .38f } })
        { var holder = new GameObject("h").transform; holder.position = new Vector3(pair.x, 0f, -.2f); BistroBuilderWaiterServiceItemVisual.Create(profile, holder, pair.d, true, true); }
        Put(profile.jugPrefab, .56f, -.1f, .116f, Vector3.zero); Put(profile.bottlePrefab, .74f, -.1f, .151f, new Vector3(0f, 180f, 0f));
        Put(profile.tabletPrefab, -.62f, .25f, .06f, new Vector3(-50f, 0f, 0f)); Put(profile.terminalPrefab, -.38f, .25f, .06f, new Vector3(-50f, 0f, 180f));
        Put(profile.billPrefab, -.1f, .28f, .06f, new Vector3(-30f, 0f, 0f)); Put(profile.menuPrefab, .3f, .3f, .15f, new Vector3(0f, 90f, 0f));
        var go = new GameObject("cam"); var camera = go.AddComponent<Camera>(); camera.fieldOfView = 34f; camera.nearClipPlane = .02f;
        go.transform.position = new Vector3(.05f, 1.05f, -1.75f); go.transform.LookAt(new Vector3(.05f, .06f, .03f));
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.6f, .65f, .7f);
        var rt = new RenderTexture(1920, 1000, 24); camera.targetTexture = rt; camera.Render(); camera.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1920, 1000, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1920, 1000), 0, 0); tex.Apply();
        Directory.CreateDirectory("Logs"); File.WriteAllBytes("Logs/modelos_reales.png", tex.EncodeToPNG());
    }
}
