using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Banco de pruebas de los gestos: los reproduce fotograma a fotograma en el editor (sin compilar la build), con mesa y objetos
/// reales, guarda hojas de imágenes desde dos cámaras y mide fallos (atravesar la mesa, muñeca doblada, codo, tirones, brazo que no llega).
/// Uso: -executeMethod BistroBuilderWaiterGestureLab.Run -labOut carpeta [-labOnly Serve,Pickup] [-labProfile waitress]</summary>
public static class BistroBuilderWaiterGestureLab
{
    private sealed class Case { public string name; public BistroBuilderWaiterGesture gesture; public bool drink, wine, tray; public Vector3 target; public float surface = .77f, edge = .21f; public bool chained; public bool approach; }
    private static string Arg(string key) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        try { Execute(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    private static void Execute()
    {
        string output = Arg("-labOut"); Directory.CreateDirectory(output); string only = Arg("-labOnly");
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        bool waitress = Arg("-labProfile") == "waitress";
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles[waitress ? 1 : 0]);
        var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.25f; light.transform.rotation = Quaternion.Euler(48f, 205f, 0f); light.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .62f, .66f);
        Material Paint(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .2f); return m; }
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.GetComponent<Renderer>().sharedMaterial = Paint(new Color(.62f, .60f, .58f));
        var wood = Paint(new Color(.42f, .24f, .15f)); var cushion = Paint(new Color(.35f, .42f, .52f));

        var cases = new List<Case>
        {
            new Case { name = "DeliverMenu", gesture = BistroBuilderWaiterGesture.DeliverMenu, target = new Vector3(.10f, 0f, .21f), approach = true },
            new Case { name = "TakeOrder", gesture = BistroBuilderWaiterGesture.TakeOrder, chained = true },
            new Case { name = "PickupPlate", gesture = BistroBuilderWaiterGesture.Pickup, tray = true, target = new Vector3(.15f, 0f, .19f), surface = .93f },
            new Case { name = "PickupGlass", gesture = BistroBuilderWaiterGesture.Pickup, tray = true, drink = true, target = new Vector3(.15f, 0f, .22f), surface = .93f },
            new Case { name = "ServePlate", gesture = BistroBuilderWaiterGesture.Serve, tray = true, target = new Vector3(.15f, 0f, .16f) },
            new Case { name = "ServePlateFar", gesture = BistroBuilderWaiterGesture.Serve, tray = true, target = new Vector3(.32f, 0f, .40f) },
            new Case { name = "ServeWine", gesture = BistroBuilderWaiterGesture.Serve, tray = true, drink = true, wine = true, target = new Vector3(.12f, 0f, .20f) },
            new Case { name = "PourWater", gesture = BistroBuilderWaiterGesture.PourWater, target = new Vector3(.05f, 0f, .16f), approach = true },
            new Case { name = "PourWine", gesture = BistroBuilderWaiterGesture.PourWine, wine = true, target = new Vector3(.05f, 0f, .18f), approach = true },
            new Case { name = "PresentBill", gesture = BistroBuilderWaiterGesture.PresentBill, target = new Vector3(.10f, 0f, .15f), approach = true },
            new Case { name = "CollectPayment", gesture = BistroBuilderWaiterGesture.CollectPayment, chained = true },
            new Case { name = "ClearTable", gesture = BistroBuilderWaiterGesture.ClearTable, approach = true },
        };
        var report = new StringBuilder("caso;max muneca;codo min;codo max;error alcance cm;vel mano m/s;vel giro mano g/s;inclinacion;vertices en mesa;prof mesa cm;vertices en objeto;prof objeto cm\n");
        foreach (var c in cases)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(c.name)) continue;
            Play(c, profile, output, wood, cushion, report);
        }
        File.WriteAllText(Path.Combine(output, "medidas.csv"), report.ToString()); Debug.Log("LAB|PASS\n" + report);
    }

    private static void Play(Case c, BistroBuilderWaiterServiceProfile profile, string output, Material wood, Material cushion, StringBuilder report)
    {
        var root = new GameObject("Caso"); GameObject New(GameObject prefab) { var g = UnityEngine.Object.Instantiate(prefab, root.transform); g.SetActive(true); return g; }
        var actor = New(profile.characterPrefab); actor.transform.position = Vector3.zero; actor.transform.rotation = Quaternion.identity;
        var animator = actor.GetComponentInChildren<Animator>();
        BistroBuilderSkinWeightOverride.Apply(actor, "BistroBuilder/WaiterService/MeshyWaiter_SkinWeights");
        var idle = AssetDatabase.LoadAllAssetsAtPath(BistroBuilderWaiterMocapInstaller.Source + "/Idle.fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__"));
        idle.SampleAnimation(animator.gameObject, 0f);
        var body = new BistroBuilderWaiterBody(animator, profile); var play = new BistroBuilderWaiterChoreography(body); var mocap = new BistroBuilderWaiterMocap(animator);
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>(); skin.updateWhenOffscreen = true; skin.forceMatrixRecalculationPerRender = true;
        skin.forceMeshLod = 0;
        bool counter = c.gesture == BistroBuilderWaiterGesture.Pickup; float w = counter ? 1.6f : .80f, d = counter ? .6f : .80f, thick = .035f;
        var table = GameObject.CreatePrimitive(PrimitiveType.Cube); table.transform.SetParent(root.transform); table.GetComponent<Renderer>().sharedMaterial = wood;
        table.transform.localScale = new Vector3(w, thick, d); table.transform.position = new Vector3(0f, c.surface - thick * .5f, c.edge + d * .5f);
        Vector3 target = new Vector3(c.target.x, c.surface, c.edge + c.target.z);
        var s = new BistroBuilderWaiterChoreography.Scene { gesture = c.gesture, surfaceY = c.surface, chained = c.chained, hasDiner = true, diner = new Vector3(-.62f, 1.15f, c.edge + .40f) };
        var solids = new List<Vector4>();   // cilindros estáticos x, z, radio, alto
        var fader = new List<GameObject>();
        if (c.tray)
        {
            var tray = New(profile.trayPrefab); var bodyT = tray.transform.Find("TrayBody"); var model = tray.transform.Find("Model"); float ring = .1405f / Mathf.Sin(Mathf.PI / 3f), k = Mathf.Max(1f, (ring + .055f) / .172f);
            bodyT.localScale *= k; model.localScale *= k; model.localPosition *= k; s.tray = tray.transform; s.hasTray = true; s.trayHalf = bodyT.localScale * .5f; s.trayLoaded = true;
            Transform slot = null;
            for (int i = 0; i < 3; i++)
            {
                float a = (-30f + i * 120f) * Mathf.Deg2Rad; var t = new GameObject("Load").transform; t.SetParent(tray.transform, false); t.localPosition = new Vector3(Mathf.Cos(a) * ring, s.trayHalf.y + .001f, Mathf.Sin(a) * ring);
                if (i == 0) slot = t; else if (i == 1) { var other = New(c.drink ? profile.platePrefab : profile.drinkPrefab); other.transform.SetParent(t, false); s.tallestCarried = c.drink ? .085f : .1126f; }
            }
            GameObject prefab = !c.drink ? profile.platePrefab : c.wine ? profile.wineGlassPrefab : profile.drinkPrefab; var item = New(prefab); s.item = item.transform;
            s.drink = c.drink; s.wine = c.wine; s.itemRadius = !c.drink ? BistroBuilderWaiterServiceItemVisual.PlateRadius : c.wine ? BistroBuilderWaiterServiceItemVisual.WineRadius : BistroBuilderWaiterServiceItemVisual.GlassRadius;
            s.itemHeight = !c.drink ? BistroBuilderWaiterServiceItemVisual.PlateHeight : c.wine ? BistroBuilderWaiterServiceItemVisual.WineHeight : BistroBuilderWaiterServiceItemVisual.GlassHeight;
            s.plateGrip = BistroBuilderWaiterGrips.Find(animator, "Plate");
            if (counter) { item.transform.position = target; } else item.transform.SetParent(slot, false);
            root.name = "slot"; slot.name = "Destino";
        }
        else
        {
            GameObject prefab = c.gesture == BistroBuilderWaiterGesture.DeliverMenu ? profile.menuPrefab : c.gesture == BistroBuilderWaiterGesture.PresentBill ? profile.billPrefab : c.gesture == BistroBuilderWaiterGesture.TakeOrder ? profile.tabletPrefab :
                c.gesture == BistroBuilderWaiterGesture.CollectPayment ? profile.terminalPrefab : c.gesture == BistroBuilderWaiterGesture.PourWater ? profile.jugPrefab : c.gesture == BistroBuilderWaiterGesture.PourWine ? profile.bottlePrefab : null;
            GameObject prop = prefab != null ? New(prefab) : Cloth(root.transform); s.prop = prop.transform; if (c.gesture == BistroBuilderWaiterGesture.TakeOrder) BistroBuilderWaiterServiceProps.DressTablet(prop);
            s.spot = target; s.spotRotation = Quaternion.identity;
            if (c.gesture == BistroBuilderWaiterGesture.PourWater || c.gesture == BistroBuilderWaiterGesture.PourWine)
            { var g = New(c.wine ? profile.wineGlassPrefab : profile.drinkPrefab); g.transform.position = target; s.glass = target; s.hasGlass = true; s.glassHeight = c.wine ? .21f : .1126f; solids.Add(new Vector4(target.x, target.z, c.wine ? .0476f : .04f, s.glassHeight)); }
            if (c.gesture == BistroBuilderWaiterGesture.ClearTable)
            {
                s.wipeEdge = new Vector3(0f, c.surface, c.edge); s.wipeForward = Vector3.forward; s.wipeRight = Vector3.right; s.wipeWidth = w; s.wipeDepth = d;
                void Put(GameObject p, float x, float z, float r) { var g = New(p); g.transform.position = new Vector3(x, c.surface, c.edge + z); s.obstacles.Add(new Vector4(x, c.edge + z, r, 1f)); fader.Add(g); }
                Put(profile.platePrefab, -.25f, .40f, .135f); Put(profile.drinkPrefab, -.21f, .20f, .04f); Put(profile.platePrefab, .25f, .40f, .135f); Put(profile.drinkPrefab, .20f, .60f, .04f);
            }
        }
        var destination = root.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Destino");
        var timing = BistroBuilderWaiterGestureTimings.For(c.gesture); s.seconds = timing.Seconds;
        int size = int.Parse(Arg("-labSize") ?? "330"), columns = int.Parse(Arg("-labCols") ?? "12"); var cams = new[] { Camera(new Vector3(1.25f, 1.55f, 1.35f), 42f), Camera(new Vector3(-1.35f, 1.50f, 1.25f), 42f), Camera(new Vector3(.55f, 1.75f, -1.25f), 42f) };
        var texture = new RenderTexture(size, size, 24) { antiAliasing = 4 }; var sheet = new Texture2D(size * columns, size * cams.Length, TextureFormat.RGB24, false);
        const float dt = 1f / 30f; float lead = c.approach ? .5f : .25f, tail = .35f; int frames = Mathf.CeilToInt((lead + s.seconds + tail) / dt); var baked = new Mesh();
        float wrist = 0f, elbowMin = 180f, elbowMax = 0f, error = 0f, speed = 0f, spin = 0f, lean = 0f, depthTable = 0f, depthItem = 0f; int inTable = 0, inItem = 0; Vector3 lastHand = Vector3.zero; Quaternion lastTurn = Quaternion.identity; string when = "";
        Vector3 releasedAt = Vector3.zero; Quaternion releasedTurn = Quaternion.identity; float releasedTime = -1f;
        int shot = 0;
        for (int f = 0; f <= frames; f++)
        {
            float time = f * dt, local = (time - lead) / s.seconds;
            idle.SampleAnimation(animator.gameObject, (3f + time) % idle.length); actor.transform.position = Vector3.zero; actor.transform.rotation = Quaternion.identity;
            body.KeepLengths(); mocap.FixArms();
            s.active = local >= 0f && local < 1f; s.approaching = c.approach && local < 0f; s.t = Mathf.Clamp01(local);
            if (c.tray)
            {
                if (counter) { s.source = target; s.destination = destination.position; s.destinationRotation = destination.rotation; }
                else { if (s.t < .30f) s.source = destination.position; s.destination = target; s.destinationRotation = Quaternion.identity; }
                if (local >= timing.Contact && !s.confirmed) { s.confirmed = true; if (counter) { s.item.SetParent(destination, false); s.item.localPosition = Vector3.zero; s.item.localRotation = Quaternion.identity; } else { s.item.SetParent(root.transform, true); s.item.position = target; s.item.rotation = Quaternion.identity; } }
                if (local >= 1f && s.item != null) s.item = null;
            }
            if ((c.gesture == BistroBuilderWaiterGesture.DeliverMenu || c.gesture == BistroBuilderWaiterGesture.PresentBill) && local >= timing.Contact)
            {
                if (!s.propReleased) { s.propReleased = true; releasedAt = s.prop.position; releasedTurn = s.prop.rotation; releasedTime = time; }
            }
            if (c.gesture == BistroBuilderWaiterGesture.ClearTable) { float alpha = 1f - Mathf.SmoothStep(0f, 1f, (local - .5f) * s.seconds / .8f); for (int i = 0; i < s.obstacles.Count; i++) { var o = s.obstacles[i]; o.w = alpha; s.obstacles[i] = o; if (fader[i].activeSelf && alpha <= .3f) fader[i].SetActive(false); } }
            play.Update(s, dt);
            if (s.prop != null && !s.active && !s.approaching && !s.propReleased) s.prop.gameObject.SetActive(false);
            else if (s.prop != null) s.prop.gameObject.SetActive(s.approaching || s.active || s.propReleased);
            if (s.propReleased) { float k = Mathf.SmoothStep(0f, 1f, (time - releasedTime) / .16f); Vector3 up = releasedTurn * (c.gesture == BistroBuilderWaiterGesture.DeliverMenu ? Vector3.right : Vector3.up); if (up.y < 0f) up = -up; s.prop.rotation = Quaternion.Slerp(releasedTurn, Quaternion.FromToRotation(up, Vector3.up) * releasedTurn, k); s.prop.position = Vector3.Lerp(releasedAt, new Vector3(target.x, c.surface + .008f, target.z), k); }
            // medidas
            var arm = body.Right; if (s.active)
            {
                if (arm.WristBend > wrist) { wrist = arm.WristBend; when = "t=" + s.t.ToString("0.00"); }
                float elbow = 180f - Vector3.Angle(arm.upper.position - arm.lower.position, arm.hand.position - arm.lower.position); elbow = 180f - elbow; elbowMin = Mathf.Min(elbowMin, elbow); elbowMax = Mathf.Max(elbowMax, elbow);
                error = Mathf.Max(error, play.ReachError); lean = Mathf.Max(lean, body.LeanShown);
            }
            if (f > 2) { speed = Mathf.Max(speed, Vector3.Distance(lastHand, arm.hand.position) / dt); spin = Mathf.Max(spin, Quaternion.Angle(lastTurn, arm.hand.rotation) / dt); }
            lastHand = arm.hand.position; lastTurn = arm.hand.rotation;
            if (f % 3 == 0)
            {
                skin.BakeMesh(baked, true); var m = skin.transform.localToWorldMatrix; var b = new Bounds(table.transform.position, table.transform.localScale); int count = 0, items = 0;
                foreach (var v in baked.vertices)
                {
                    Vector3 p = m.MultiplyPoint3x4(v);
                    if (b.Contains(p)) { float q = Mathf.Min(p.z - b.min.z, Mathf.Min(b.max.y - p.y, p.y - b.min.y)); if (q > .004f) { count++; depthTable = Mathf.Max(depthTable, q); } }
                    if (s.item != null && s.t > .3f && s.t < .64f) { Vector3 q = p - s.item.position; float r = s.drink && s.wine ? (q.y < .10f ? .005f : s.itemRadius * .9f) : s.drink ? s.itemRadius : (q.y < .018f ? .04f : s.itemRadius); float e = Mathf.Min(r - new Vector2(q.x, q.z).magnitude, Mathf.Min(q.y, s.itemHeight - q.y)); if (e > .003f) { items++; depthItem = Mathf.Max(depthItem, e); } }
                    foreach (var o in solids) { Vector2 q = new Vector2(p.x - o.x, p.z - o.y); float e = Mathf.Min(o.z - q.magnitude, Mathf.Min(p.y - c.surface, c.surface + o.w - p.y)); if (e > .003f) { items++; depthItem = Mathf.Max(depthItem, e); } }
                    if (c.gesture == BistroBuilderWaiterGesture.ClearTable) foreach (var o in s.obstacles) if (o.w > .3f) { float e = Mathf.Min(o.z - new Vector2(p.x - o.x, p.z - o.y).magnitude, Mathf.Min(p.y - c.surface, .04f + c.surface - p.y)); if (e > .003f) { items++; depthItem = Mathf.Max(depthItem, e); } }
                }
                inTable = Mathf.Max(inTable, count); inItem = Mathf.Max(inItem, items);
            }
            float due = shot / (columns - 1f) * (lead + s.seconds + tail);
            if (shot < columns && time + dt * .5f >= due)
            {
                for (int k = 0; k < cams.Length; k++)
                {
                    cams[k].targetTexture = texture; cams[k].Render(); RenderTexture.active = texture; sheet.ReadPixels(new Rect(0, 0, size, size), shot * size, (cams.Length - 1 - k) * size, false); RenderTexture.active = null;
                }
                shot++;
            }
        }
        sheet.Apply(); File.WriteAllBytes(Path.Combine(output, c.name + ".jpg"), sheet.EncodeToJPG(86));
        report.AppendLine(string.Join(";", new[] { c.name, wrist.ToString("0") + " " + when, elbowMin.ToString("0"), elbowMax.ToString("0"), (error * 100f).ToString("0.0"), speed.ToString("0.00"), spin.ToString("0"), lean.ToString("0"), inTable.ToString(), (depthTable * 100f).ToString("0.0"), inItem.ToString(), (depthItem * 100f).ToString("0.0") }));
        foreach (var cam in cams) UnityEngine.Object.DestroyImmediate(cam.gameObject); UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(sheet); texture.Release();
    }

    private static Camera Camera(Vector3 position, float fov)
    {
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.transform.position = position; cam.transform.LookAt(new Vector3(.02f, 1.02f, .22f)); cam.fieldOfView = fov; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.78f, .80f, .84f); cam.enabled = false; return cam;
    }

    private static GameObject Cloth(Transform parent)
    {
        var holder = new GameObject("Pano"); holder.transform.SetParent(parent); var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.SetParent(holder.transform, false); cube.transform.localScale = new Vector3(.20f, .031f, .154f);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.92f, .9f, .84f)); cube.GetComponent<Renderer>().sharedMaterial = m; return holder;
    }
}
