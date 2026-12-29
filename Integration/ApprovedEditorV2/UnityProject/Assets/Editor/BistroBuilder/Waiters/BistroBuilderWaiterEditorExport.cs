using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Saca los gestos del juego (esqueleto, malla con sus pesos y objetos reales) para BB Pose Studio. Uso: -executeMethod BistroBuilderWaiterEditorExport.Run -labOut carpeta [-labProfile waitress]</summary>
public static class BistroBuilderWaiterEditorExport
{
    private sealed class Case { public string name, label; public BistroBuilderWaiterGesture gesture; public bool drink, wine, tray, walk, loaded; public Vector3 target; public float surface = .77f, edge = .21f; public bool chained, approach; }
    private sealed class Visual { public string key, name; public GameObject go; public Transform skip; public Func<int, bool> shown; public List<float> data = new List<float>(); public int fade0 = -1, fade1; }
    private static string Arg(string key) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    public static void Run() { try { Execute(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); } }

    private static string F(IEnumerable<float> v) { var a = v.ToArray(); var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return "\"" + Convert.ToBase64String(b) + "\""; }
    private static string I(IEnumerable<int> v) { var a = v.ToArray(); var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return "\"" + Convert.ToBase64String(b) + "\""; }
    private static string S(string s) => "\"" + (s ?? "").Replace("\\", "/").Replace("\"", "'") + "\"";
    private static IEnumerable<float> V(Vector3 v) { yield return v.x; yield return v.y; yield return v.z; }
    private static IEnumerable<float> Q(Quaternion q) { yield return q.x; yield return q.y; yield return q.z; yield return q.w; }
    private static IEnumerable<float> M(Matrix4x4 m) { for (int i = 0; i < 16; i++) yield return m[i]; }   // por columnas

    private static readonly Dictionary<string, string> meshes = new Dictionary<string, string>();
    private static readonly List<string> gestures = new List<string>();
    private static List<Transform> bones; private static string rig;

    private static void Execute()
    {
        string output = Arg("-labOut"); Directory.CreateDirectory(output); BistroBuilderWaiterRetouches.Disabled = Arg("-labRetoques") == null;
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        bool waitress = Arg("-labProfile") == "waitress"; float top = waitress ? 1.36f : 1.45f;
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles[waitress ? 1 : 0]);
        var cases = new List<Case>
        {
            new Case { name = "Andar", label = "Andar", walk = true },
            new Case { name = "DeliverMenu", label = "Entregar la carta", gesture = BistroBuilderWaiterGesture.DeliverMenu, target = new Vector3(.10f, 0f, .21f), approach = true },
            new Case { name = "TakeOrder", label = "Tomar nota", gesture = BistroBuilderWaiterGesture.TakeOrder, chained = true },
            new Case { name = "TakeTray", label = "Coger la bandeja", gesture = BistroBuilderWaiterGesture.TakeTray },
            new Case { name = "PickupPlate", label = "Plato del pase a la bandeja", gesture = BistroBuilderWaiterGesture.Pickup, tray = true, target = new Vector3(.15f, 0f, .19f), surface = .93f },
            new Case { name = "PickupGlass", label = "Vaso del pase a la bandeja", gesture = BistroBuilderWaiterGesture.Pickup, tray = true, drink = true, target = new Vector3(.15f, 0f, .22f), surface = .93f },
            new Case { name = "AndarBandeja", label = "Andar con la bandeja cargada", walk = true, tray = true, loaded = true },
            new Case { name = "ServePlate", label = "Servir plato desde la bandeja", gesture = BistroBuilderWaiterGesture.Serve, tray = true, target = new Vector3(.15f, 0f, .16f) },
            new Case { name = "ServeWine", label = "Servir copa desde la bandeja", gesture = BistroBuilderWaiterGesture.Serve, tray = true, drink = true, wine = true, target = new Vector3(.12f, 0f, .20f) },
            new Case { name = "AndarVacia", label = "Andar con la bandeja vacía", walk = true, tray = true },
            new Case { name = "StowTray", label = "Guardar la bandeja", gesture = BistroBuilderWaiterGesture.StowTray },
            new Case { name = "PourWater", label = "Servir agua", gesture = BistroBuilderWaiterGesture.PourWater, target = new Vector3(.05f, 0f, .16f), approach = true },
            new Case { name = "PourWine", label = "Servir vino", gesture = BistroBuilderWaiterGesture.PourWine, wine = true, target = new Vector3(.05f, 0f, .18f), approach = true },
            new Case { name = "PresentBill", label = "Dejar la cuenta", gesture = BistroBuilderWaiterGesture.PresentBill, target = new Vector3(.10f, 0f, .15f), approach = true },
            new Case { name = "CollectPayment", label = "Cobrar con datáfono", gesture = BistroBuilderWaiterGesture.CollectPayment, chained = true },
            new Case { name = "ClearTable", label = "Limpiar la mesa", gesture = BistroBuilderWaiterGesture.ClearTable, approach = true },
        };
        foreach (var c in cases) Play(c, profile, top);
        File.WriteAllText(Path.Combine(output, "gestos.json"), "{\"rig\":" + rig + ",\n\"dedos\":" + fingers + ",\n\"meshes\":{" + string.Join(",\n", meshes.Select(m => S(m.Key) + ":" + m.Value)) + "},\n\"gestures\":[" + string.Join(",\n", gestures) + "]}");
        Debug.Log("EXPORTACION|PASS " + gestures.Count + " gestos, " + meshes.Count + " objetos, " + bones.Count + " huesos");
    }

    private static string MeshJson(GameObject go, Transform skip)
    {
        var parts = new List<string>();
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || !r.enabled || (skip != null && r.transform.IsChildOf(skip))) continue;
            for (var t = r.transform; t != go.transform && t != null; t = t.parent) if (!t.gameObject.activeSelf) goto next;
            var mesh = f.sharedMesh; Matrix4x4 local = go.transform.worldToLocalMatrix * r.transform.localToWorldMatrix; var uv = mesh.uv; if (uv.Length != mesh.vertexCount) uv = new Vector2[mesh.vertexCount]; var normals = mesh.normals; if (normals.Length != mesh.vertexCount) { mesh = UnityEngine.Object.Instantiate(mesh); mesh.RecalculateNormals(); normals = mesh.normals; }
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var m = r.sharedMaterials[Mathf.Min(sub, r.sharedMaterials.Length - 1)]; Color color = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; var texture = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null; string path = texture != null ? AssetDatabase.GetAssetPath(texture) : "", raw = "";
                if (texture != null && string.IsNullOrEmpty(path)) { try { raw = Convert.ToBase64String(texture.EncodeToPNG()); } catch { } }
                parts.Add("{\"m\":" + F(M(local)) + ",\"p\":" + F(mesh.vertices.SelectMany(V)) + ",\"n\":" + F(normals.SelectMany(V)) + ",\"uv\":" + F(uv.SelectMany(x => new[] { x.x, x.y })) + ",\"i\":" + I(mesh.GetTriangles(sub)) + ",\"color\":[" + string.Join(",", new[] { color.r, color.g, color.b, color.a }.Select(x => x.ToString("0.####", CultureInfo.InvariantCulture))) + "],\"queue\":" + m.renderQueue +
                    ",\"st\":" + F(m.HasProperty("_BaseMap") ? new[] { m.GetTextureScale("_BaseMap").x, m.GetTextureScale("_BaseMap").y, m.GetTextureOffset("_BaseMap").x, m.GetTextureOffset("_BaseMap").y } : new[] { 1f, 1f, 0f, 0f }) +
                    ",\"metal\":" + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f).ToString("0.###", CultureInfo.InvariantCulture) + ",\"smooth\":" + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : .3f).ToString("0.###", CultureInfo.InvariantCulture) + ",\"tex\":" + S(path) + ",\"png\":" + S(raw) + "}");
            }
            next:;
        }
        return "[" + string.Join(",", parts) + "]";
    }

    private static void Rig(Transform root, SkinnedMeshRenderer skin)
    {
        var set = new HashSet<Transform>(); foreach (var b in skin.bones) for (var t = b; t != null && t != root; t = t.parent) set.Add(t);
        bones = root.GetComponentsInChildren<Transform>(true).Where(t => set.Contains(t) || set.Any(x => t.IsChildOf(x) && t.GetComponent<Renderer>() == null && t.name.StartsWith("mixamorig"))).ToList();
        var mesh = skin.sharedMesh; var bind = mesh.bindposes; Matrix4x4 at = skin.transform.localToWorldMatrix; var index = new Dictionary<Transform, int>(); for (int i = 0; i < skin.bones.Length; i++) index[skin.bones[i]] = i;
        var rest = new Dictionary<Transform, Quaternion>(); var sb = new StringBuilder("{\"bones\":["); bool first = true;
        foreach (var b in bones)
        {
            Quaternion parent = b.parent != null && rest.TryGetValue(b.parent, out var pq) ? pq : b.parent.rotation;
            rest[b] = index.TryGetValue(b, out int k) ? (at * bind[k].inverse).rotation : parent * b.localRotation;
            sb.Append(first ? "" : ",").Append("{\"n\":" + S(Unique(b)) + ",\"parent\":" + bones.IndexOf(b.parent) + ",\"r\":" + F(Q(rest[b])) + ",\"l\":" + F(V(b.parent != null && bones.Contains(b.parent) ? Vector3.Scale(b.localPosition, b.parent.lossyScale) : b.position)) + ",\"s\":" + F(V(b.lossyScale)) + "}"); first = false;
        }
        sb.Append("],\"joints\":[" + string.Join(",", skin.bones.Select(b => bones.IndexOf(b))) + "],\"bind\":" + F(bind.SelectMany(M)));
        sb.Append(",\"p\":" + F(mesh.vertices.SelectMany(V)) + ",\"n\":" + F(mesh.normals.SelectMany(V)) + ",\"uv\":" + F(mesh.uv.SelectMany(x => new[] { x.x, x.y })) + ",\"i\":" + I(Enumerable.Range(0, mesh.subMeshCount).SelectMany(x => mesh.GetTriangles(x))));
        var w = mesh.boneWeights; sb.Append(",\"wi\":" + I(w.SelectMany(x => new[] { x.boneIndex0, x.boneIndex1, x.boneIndex2, x.boneIndex3 })) + ",\"ww\":" + F(w.SelectMany(x => new[] { x.weight0, x.weight1, x.weight2, x.weight3 })) + "}"); rig = sb.ToString();
    }

    private static void Play(Case c, BistroBuilderWaiterServiceProfile profile, float top)
    {
        var root = new GameObject("Caso"); GameObject New(GameObject prefab) { var g = UnityEngine.Object.Instantiate(prefab, root.transform); g.SetActive(true); return g; }
        var visuals = new List<Visual>();
        Visual Show(string key, string name, GameObject go, Transform skip = null, Func<int, bool> shown = null) { if (!meshes.ContainsKey(key)) meshes[key] = MeshJson(go, skip); var v = new Visual { key = key, name = name, go = go, skip = skip, shown = shown }; visuals.Add(v); return v; }
        var actor = New(profile.characterPrefab); actor.transform.position = Vector3.zero; actor.transform.rotation = Quaternion.identity; var animator = actor.GetComponentInChildren<Animator>();
        BistroBuilderSkinWeightOverride.Apply(actor, "BistroBuilder/WaiterService/MeshyWaiter_SkinWeights");
        var idle = AssetDatabase.LoadAllAssetsAtPath(BistroBuilderWaiterMocapInstaller.Source + "/Idle.fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__")); var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Data/Animation/WaiterService/MocapWalkWaiter.anim");
        Vector3 localAt = animator.transform.localPosition; Quaternion localTurn = animator.transform.localRotation;
        idle.SampleAnimation(animator.gameObject, 0f);
        if (!rawDone) { rawDone = true; Raw(actor, animator); }
        var body = new BistroBuilderWaiterBody(animator, profile); var play = new BistroBuilderWaiterChoreography(body); var mocap = new BistroBuilderWaiterMocap(animator); var gait = new BistroBuilderWaiterGait(animator);
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        bool counter = c.gesture == BistroBuilderWaiterGesture.Pickup && !c.walk, trays = c.gesture == BistroBuilderWaiterGesture.TakeTray || c.gesture == BistroBuilderWaiterGesture.StowTray; float w = counter ? 1.6f : .80f, d = counter ? .6f : .80f, thick = .035f;
        Vector3 target = new Vector3(c.target.x, c.surface, c.edge + c.target.z);
        if (!c.walk && !trays)
        {
            var wood = new Material(Shader.Find("Universal Render Pipeline/Lit")); wood.SetColor("_BaseColor", counter ? new Color(.46f, .27f, .17f) : new Color(.42f, .24f, .15f)); wood.SetFloat("_Smoothness", .25f);
            var table = new GameObject("Mueble"); table.transform.SetParent(root.transform); table.transform.position = new Vector3(0f, c.surface, c.edge + d * .5f);
            void Box(Vector3 at, Vector3 size) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(table.transform, false); b.transform.localPosition = at; b.transform.localScale = size; b.GetComponent<Renderer>().sharedMaterial = wood; }
            Box(new Vector3(0f, -thick * .5f, 0f), new Vector3(w, thick, d));
            if (counter) Box(new Vector3(0f, -(c.surface + thick) * .5f, .03f), new Vector3(w - .06f, c.surface - thick, d - .10f));
            else foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Box(new Vector3(x * (w * .5f - .05f), -(c.surface + thick) * .5f, z * (d * .5f - .05f)), new Vector3(.05f, c.surface - thick, .05f));
            Show(counter ? "pase_real" : "mesa_real", counter ? "pase" : "mesa", table);
        }
        var s = new BistroBuilderWaiterChoreography.Scene { gesture = c.gesture, surfaceY = c.surface, chained = c.chained, hasDiner = !c.walk && !trays, diner = new Vector3(-.62f, 1.15f, c.edge + .40f) }; if (c.walk) s.gait = gait;
        GameObject Glass(bool wine, string name, out Transform liquid) { var g = New(wine ? profile.wineGlassPrefab : profile.drinkPrefab); liquid = g.transform.Find("Liquid"); if (liquid != null) liquid.gameObject.SetActive(false); Show(wine ? "copa_real" : "vaso_real", name, g, liquid); return g; }
        var timing = c.walk ? null : BistroBuilderWaiterGestureTimings.For(c.gesture); if (timing != null) s.seconds = timing.Seconds; Transform slot = null, fill = null; Visual fillShown = null; var fader = new List<Visual>();
        const float dt = 1f / 30f; float lead = c.approach ? .5f : .25f, tail = .35f; int frames = c.walk ? 165 : Mathf.CeilToInt((lead + s.seconds + tail) / dt) + 1; float Local(int f) => (f * dt - lead) / s.seconds;
        if (c.tray || trays)
        {
            var tray = New(profile.trayPrefab); var bodyT = tray.transform.Find("TrayBody"); var model = tray.transform.Find("Model"); float ring = .1405f / Mathf.Sin(Mathf.PI / 3f), k = Mathf.Max(1f, (ring + .055f) / .172f);
            bodyT.localScale *= k; model.localScale *= k; model.localPosition *= k; s.tray = tray.transform; s.hasTray = true; s.trayHalf = bodyT.localScale * .5f; s.trayLoaded = c.loaded || (c.tray && !c.walk);
            Show("bandeja_real", "bandeja", tray, null, !trays ? (Func<int, bool>)null : f => c.gesture == BistroBuilderWaiterGesture.TakeTray ? Local(f) > .03f : Local(f) < .97f);
            if (trays) { var v = visuals[visuals.Count - 1]; bool take = c.gesture == BistroBuilderWaiterGesture.TakeTray; int from = Mathf.RoundToInt((lead + (take ? .03f : .50f) * s.seconds) / dt), to = Mathf.RoundToInt((lead + (take ? .45f : .96f) * s.seconds) / dt); v.fade0 = take ? to : from; v.fade1 = take ? from : to; }   // al revés = aparece
            if (s.trayLoaded) for (int i = 0; i < 3; i++)
            {
                float a = (-30f + i * 120f) * Mathf.Deg2Rad; var t = new GameObject("Load").transform; t.SetParent(tray.transform, false); t.localPosition = new Vector3(Mathf.Cos(a) * ring, s.trayHalf.y + .001f, Mathf.Sin(a) * ring);
                if (c.walk) { if (i == 1) Glass(false, "vaso", out _).transform.SetParent(t, false); else { var p = New(profile.platePrefab); p.transform.SetParent(t, false); Show("plato_real", "plato" + i, p); } }
                else if (i == 0) { slot = t; s.slot = t.localPosition; s.hasSlot = true; } else if (i == 1) { GameObject other; if (c.drink) { other = New(profile.platePrefab); Show("plato_real", "plato_bandeja", other); } else other = Glass(false, "vaso_bandeja", out _); other.transform.SetParent(t, false); s.tallestCarried = c.drink ? .085f : .1126f; }
            }
            if (c.tray && !c.walk)
            {
                GameObject item; if (c.drink) item = Glass(c.wine, c.wine ? "copa" : "vaso", out _); else { item = New(profile.platePrefab); Show("plato_real", "plato", item); } s.item = item.transform;
                s.drink = c.drink; s.wine = c.wine; s.itemRadius = !c.drink ? BistroBuilderWaiterServiceItemVisual.PlateRadius : c.wine ? BistroBuilderWaiterServiceItemVisual.WineRadius : BistroBuilderWaiterServiceItemVisual.GlassRadius;
                s.itemHeight = !c.drink ? BistroBuilderWaiterServiceItemVisual.PlateHeight : c.wine ? BistroBuilderWaiterServiceItemVisual.WineHeight : BistroBuilderWaiterServiceItemVisual.GlassHeight; s.plateGrip = BistroBuilderWaiterGrips.Find(animator, "Plate");
                if (counter) item.transform.position = target; else item.transform.SetParent(slot, false);
            }
        }
        else if (!c.walk)
        {
            GameObject prefab = c.gesture == BistroBuilderWaiterGesture.DeliverMenu ? profile.menuPrefab : c.gesture == BistroBuilderWaiterGesture.PresentBill ? profile.billPrefab : c.gesture == BistroBuilderWaiterGesture.TakeOrder ? profile.tabletPrefab :
                c.gesture == BistroBuilderWaiterGesture.CollectPayment ? profile.terminalPrefab : c.gesture == BistroBuilderWaiterGesture.PourWater ? profile.jugPrefab : c.gesture == BistroBuilderWaiterGesture.PourWine ? profile.bottlePrefab : null;
            string key = c.gesture == BistroBuilderWaiterGesture.DeliverMenu ? "carta" : c.gesture == BistroBuilderWaiterGesture.PresentBill ? "cuenta" : c.gesture == BistroBuilderWaiterGesture.TakeOrder ? "tablet" : c.gesture == BistroBuilderWaiterGesture.CollectPayment ? "datafono" : c.gesture == BistroBuilderWaiterGesture.PourWater ? "jarra" : c.gesture == BistroBuilderWaiterGesture.PourWine ? "botella" : "pano";
            GameObject prop = prefab != null ? New(prefab) : Cloth(root.transform); s.prop = prop.transform; if (key == "tablet") BistroBuilderWaiterServiceProps.DressTablet(prop); Show(key + "_real", key, prop);
            s.spot = target; s.spotRotation = Quaternion.identity;
            if (key == "jarra" || key == "botella")
            {
                var g = Glass(c.wine, c.wine ? "copa" : "vaso", out fill); g.transform.position = target; s.glass = target; s.hasGlass = true; s.glassHeight = c.wine ? .21f : .1126f;
                if (fill != null) { fill.gameObject.SetActive(true); fill.localScale = Vector3.one; var m = new Material(fill.GetComponentInChildren<Renderer>(true).sharedMaterial); m.SetColor("_BaseColor", c.wine ? new Color(.30f, .015f, .05f, 1f) : new Color(.72f, .86f, .92f, .38f)); foreach (var r in fill.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = m; fillShown = Show(c.wine ? "vino_real" : "agua_real", c.wine ? "vino" : "agua", fill.gameObject); }
            }
            if (c.gesture == BistroBuilderWaiterGesture.ClearTable)
            {
                s.wipeEdge = new Vector3(0f, c.surface, c.edge); s.wipeForward = Vector3.forward; s.wipeRight = Vector3.right; s.wipeWidth = w; s.wipeDepth = d;
                void Put(bool drink, string name, float x, float z, float r) { GameObject g; if (drink) g = Glass(false, name, out _); else { g = New(profile.platePrefab); if (BistroBuilderEatenFood.Show(g.transform, 99)) Show("plato_usado", name, g); else Show("plato_real", name, g); } g.transform.position = new Vector3(x, c.surface, c.edge + z); s.obstacles.Add(new Vector4(x, c.edge + z, r, 1f)); var v = visuals[visuals.Count - 1]; v.fade0 = Mathf.RoundToInt((lead + .5f * s.seconds) / dt); v.fade1 = v.fade0 + 24; }
                Put(false, "plato_1", -.25f, .40f, .135f); Put(true, "vaso_1", -.21f, .20f, .04f); Put(false, "plato_2", .25f, .40f, .135f); Put(true, "vaso_2", .20f, .60f, .04f);
            }
        }
        if (c.walk)
        {
            var ground = new GameObject("Suelo"); ground.transform.SetParent(root.transform); for (int i = 0; i < 28; i++) { var tile = GameObject.CreatePrimitive(PrimitiveType.Cube); tile.transform.SetParent(ground.transform, false); tile.transform.localScale = new Vector3(2.6f, .004f, .5f); tile.transform.localPosition = new Vector3(0f, .001f, i * .5f - 4f); var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", i % 2 == 0 ? new Color(.30f, .32f, .36f) : new Color(.36f, .385f, .43f)); m.SetFloat("_Smoothness", .1f); tile.GetComponent<Renderer>().sharedMaterial = m; }
            Show("suelo", "suelo", ground);
        }
        List<float> turns = new List<float>(), hipsAt = new List<float>(), check = new List<float>(), held = new List<float>(), curl = new List<float>(); var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var probes = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(b => animator.GetBoneTransform(b)).ToArray();
        float v0 = 0f, travelled = 0f, clip = 0f, mix = 0f, floor = 0f; Vector3 releasedAt = Vector3.zero; Quaternion releasedTurn = Quaternion.identity; float releasedTime = -1f; Vector2 gazeAngles = Vector2.zero, gazeVelocity = Vector2.zero;
        for (int f = -40; f < frames; f++)
        {
            float time = f * dt, local = c.walk ? -1f : Local(f);
            if (c.walk)
            {
                bool go = time > .5f && time < 4.4f; v0 = Mathf.MoveTowards(v0, go ? top : 0f, (go ? 2.1f : 2.6f) * dt); bool walking = v0 > .22f; mix = Mathf.MoveTowards(mix, walking ? 1f : 0f, dt / .2f);
                animator.transform.localPosition = localAt; animator.transform.localRotation = localTurn; idle.SampleAnimation(animator.gameObject, (4f + time) % idle.length); var all = animator.GetComponentsInChildren<Transform>(); var rest = all.Select(b => b.localRotation).ToArray(); Vector3 restHips = hips.localPosition;
                clip += dt * (gait.Weight > 0f ? gait.ClipRate : 1f) / walk.length;
                if (mix > 0f) { walk.SampleAnimation(animator.gameObject, Mathf.Repeat(clip, 1f) * walk.length); for (int i = 0; i < all.Length; i++) if (all[i] != animator.transform) all[i].localRotation = Quaternion.Slerp(rest[i], all[i].localRotation, mix); hips.localPosition = Vector3.Lerp(restHips, hips.localPosition, mix); }
                animator.transform.localPosition = localAt; animator.transform.localRotation = localTurn; travelled += v0 * dt; actor.transform.position = new Vector3(0f, 0f, travelled); actor.transform.rotation = Quaternion.identity; body.KeepLengths(); mocap.FixArms();
                if (f < 12) { floor = Mathf.Min(gait.Left.foot.position.y - gait.Left.sole, gait.Right.foot.position.y - gait.Right.sole); gait.Learn(dt); }
                Vector3 fl = gait.Left.foot.position, fr = gait.Right.foot.position; Quaternion ql = gait.Left.foot.rotation, qr = gait.Right.foot.rotation;
                gait.Update(walking, v0, floor, mix > 0f ? Mathf.Repeat(clip, 1f) : -1f, dt); if (gait.JustStarted) clip = gait.Phase + BistroBuilderWaiterGait.ClipLeftStrike;
                float gw = gait.Weight; Leg(animator, gait.Left, Vector3.Lerp(fl, gait.Left.target, gw), Quaternion.Slerp(ql, gait.Left.rotation, gw)); Leg(animator, gait.Right, Vector3.Lerp(fr, gait.Right.target, gw), Quaternion.Slerp(qr, gait.Right.rotation, gw)); gait.Toes();
            }
            else
            {
                idle.SampleAnimation(animator.gameObject, (4f + time) % idle.length); actor.transform.position = Vector3.zero; actor.transform.rotation = Quaternion.identity; body.KeepLengths(); mocap.FixArms();
                s.active = local >= 0f && local < 1f; s.approaching = c.approach && local < 0f; s.t = Mathf.Clamp01(local);
                if (trays) s.hasTray = c.gesture == BistroBuilderWaiterGesture.TakeTray ? local >= 0f : local < 1f;
                if (c.tray)
                {
                    if (counter) { s.source = target; s.destination = slot.position; s.destinationRotation = slot.rotation; } else { if (s.t < .30f) s.source = slot.position; s.destination = target; s.destinationRotation = Quaternion.identity; }
                    if (local >= timing.Contact && !s.confirmed) { s.confirmed = true; if (counter) { s.item.SetParent(slot, false); s.item.localPosition = Vector3.zero; s.item.localRotation = Quaternion.identity; } else { s.item.SetParent(root.transform, true); s.item.position = target; s.item.rotation = Quaternion.identity; } }
                    if (local >= 1f && s.item != null) s.item = null;
                }
                if ((c.gesture == BistroBuilderWaiterGesture.DeliverMenu || c.gesture == BistroBuilderWaiterGesture.PresentBill) && local >= timing.Contact && !s.propReleased) { s.propReleased = true; releasedAt = s.prop.position; releasedTurn = s.prop.rotation; releasedTime = time; }
                if (c.gesture == BistroBuilderWaiterGesture.ClearTable) { float alpha = 1f - Mathf.SmoothStep(0f, 1f, (local - .5f) * s.seconds / .8f); for (int i = 0; i < s.obstacles.Count; i++) { var o = s.obstacles[i]; o.w = alpha; s.obstacles[i] = o; } }
            }
            Vector3? eyes = null; float gt = s.t;
            if (!c.walk && s.active && !trays)
            {
                if (c.gesture == BistroBuilderWaiterGesture.ClearTable) eyes = s.prop.position;
                else if (s.item != null) { if (gt <= .74f) eyes = gt > .40f ? s.destination : s.item.position; }
                else if (s.hasGlass) eyes = s.glass;
                else if (s.prop != null) { bool there = c.gesture == BistroBuilderWaiterGesture.TakeOrder ? gt > .34f && gt < .72f : c.gesture == BistroBuilderWaiterGesture.CollectPayment ? gt > .20f && gt < .48f : gt < .44f; eyes = there ? s.propReleased ? s.spot : s.prop.position : s.diner; }
            }
            Gaze(animator, eyes, ref gazeAngles, ref gazeVelocity, dt);
            play.Update(s, dt);
            bool propShown = s.prop == null || s.approaching || s.active || s.propReleased;
            if (s.propReleased) { float k = Mathf.SmoothStep(0f, 1f, (time - releasedTime) / .16f); Vector3 up = releasedTurn * (c.gesture == BistroBuilderWaiterGesture.DeliverMenu ? Vector3.right : Vector3.up); if (up.y < 0f) up = -up; s.prop.rotation = Quaternion.Slerp(releasedTurn, Quaternion.FromToRotation(up, Vector3.up) * releasedTurn, k); s.prop.position = Vector3.Lerp(releasedAt, new Vector3(target.x, c.surface + .008f, target.z), k); }
            float level = fill != null ? Mathf.Clamp01((s.t - .38f) / .30f) : 0f; if (fill != null) fill.localScale = new Vector3(1f, Mathf.Max(.02f, level), 1f);
            if (f < 0) continue;   // antes de grabar, el cuerpo ya ha llegado a su postura (bandeja en alto, objeto en la mano)
            if (rig == null) { Rig(actor.transform, skin); fingers = Fingers(body); }
            // el actor se queda en el sitio: lo que avanza es el suelo
            Vector3 off = new Vector3(0f, 0f, c.walk ? travelled : 0f);
            if (bones[0] == null || !bones[0].IsChildOf(actor.transform)) { var byName = actor.GetComponentsInChildren<Transform>(true).GroupBy(Unique).ToDictionary(g => g.Key, g => g.First()); bones = bones.Select((b, i) => byName[names[i]]).ToList(); }
            if (names == null) names = bones.Select(Unique).ToArray();
            foreach (var b in bones) turns.AddRange(Q(b.rotation)); hipsAt.AddRange(V(hips.position - off)); foreach (var p in probes) check.AddRange(V(p.position - off)); held.Add(body.Left.held); held.Add(body.Right.held); foreach (var arm in new[] { body.Left, body.Right }) { foreach (var finger in arm.fingers) curl.AddRange(finger.angle); curl.Add(arm.fingers.Length > 0 ? arm.fingers[0].oppose : 0f); }
            foreach (var v in visuals)
            {
                bool on = v.shown == null || v.shown(f); if (s.prop != null && v.go == s.prop.gameObject) on = propShown; if (v == fillShown) on = level > .01f;
                Vector3 at = v.key == "suelo" ? new Vector3(0f, 0f, -travelled) : v.go.transform.position - off; v.data.AddRange(V(at)); v.data.AddRange(Q(v.go.transform.rotation)); v.data.AddRange(V(on ? v.go.transform.lossyScale : Vector3.one * .0005f));
            }
        }
        gestures.Add("{\"name\":" + S(c.name) + ",\"label\":" + S(c.label) + ",\"n\":" + frames + ",\"walk\":" + (c.walk ? "true" : "false") + ",\"lead\":" + lead.ToString("0.####", CultureInfo.InvariantCulture) + ",\"seconds\":" + s.seconds.ToString("0.####", CultureInfo.InvariantCulture) + ",\"hipsBone\":" + S(hips.name) + ",\"probes\":[" + string.Join(",", probes.Select(p => S(p.name))) + "],\"q\":" + F(turns) + ",\"hips\":" + F(hipsAt) + ",\"check\":" + F(check) + ",\"held\":" + F(held) + ",\"curva\":" + F(curl) + ",\"props\":[" + string.Join(",", visuals.Select(v => "{\"key\":" + S(v.key) + ",\"name\":" + S(v.name) + ",\"d\":" + F(v.data) + (v.fade0 >= 0 ? ",\"fade\":[" + v.fade0 + "," + v.fade1 + "]" : "") + "}")) + "]}");
        UnityEngine.Object.DestroyImmediate(root);
    }
    private static bool rawDone; private static string fingers = "[]";
    /// <summary>Ejes con los que dobla cada falange (en el espacio de su hueso) y marco de la palma, para los mandos de dedos del editor.</summary>
    private static string Fingers(BistroBuilderWaiterBody body) => "[" + string.Join(",", new[] { body.Left, body.Right }.Where(a => a.fingers.Length == 5).Select(a => "{\"mano\":" + bones.IndexOf(a.hand) + ",\"h\":[" + string.Join(",", a.fingers.SelectMany(f => f.bone).Select(b => bones.IndexOf(b))) + "],\"ejes\":" + F(a.fingers.SelectMany(f => f.axis).SelectMany(V)) + ",\"dedos\":" + F(V(a.palmForward)) + ",\"palma\":" + F(V(a.palmNormal)) + "}")) + "]";
    /// <summary>La malla tal como viene (antes de recolocar los brazos), para calcular fuera las articulaciones y los pesos: crudo.json.</summary>
    private static void Raw(GameObject actor, Animator animator)
    {
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>(); var mesh = skin.sharedMesh; var w = mesh.boneWeights; var sb = new StringBuilder("{\"mesh\":" + S(mesh.name));
        sb.Append(",\"scale\":" + F(V(skin.transform.lossyScale)) + ",\"at\":" + F(M(skin.transform.localToWorldMatrix)));
        sb.Append(",\"bones\":[" + string.Join(",", skin.bones.Select(b => "{\"n\":" + S(b.name) + ",\"p\":" + S(b.parent != null ? b.parent.name : "") + ",\"w\":" + F(V(b.position)) + ",\"l\":" + F(V(b.localPosition)) + ",\"s\":" + F(V(b.lossyScale)) + "}")) + "]");
        sb.Append(",\"bind\":" + F(mesh.bindposes.SelectMany(M)) + ",\"v\":" + F(mesh.vertices.SelectMany(V)) + ",\"n\":" + F(mesh.normals.SelectMany(V)) + ",\"i\":" + I(Enumerable.Range(0, mesh.subMeshCount).SelectMany(x => mesh.GetTriangles(x))));
        sb.Append(",\"t\":" + F(mesh.tangents.SelectMany(x => new[] { x.x, x.y, x.z, x.w })) + ",\"uv\":" + F(mesh.uv.SelectMany(x => new[] { x.x, x.y })) + ",\"subs\":" + mesh.subMeshCount + ",\"formas\":" + mesh.blendShapeCount);
        sb.Append(",\"wi\":" + I(w.SelectMany(x => new[] { x.boneIndex0, x.boneIndex1, x.boneIndex2, x.boneIndex3 })) + ",\"ww\":" + F(w.SelectMany(x => new[] { x.weight0, x.weight1, x.weight2, x.weight3 })) + "}");
        File.WriteAllText(Path.Combine(Arg("-labOut"), "crudo.json"), sb.ToString());
    }
    private static string[] names;
    // Los huesos auxiliares (torsión, dedos) se llaman igual en los dos brazos: aquí llevan el lado, o el brazo derecho se queda con los giros del izquierdo.
    private static string Unique(Transform t)
    {
        if (!t.name.StartsWith("BB_")) return t.name;
        for (var p = t.parent; p != null; p = p.parent) { if (p.name.Contains("Left")) return "Left" + t.name.Substring(3); if (p.name.Contains("Right")) return "Right" + t.name.Substring(3); }
        return t.name;
    }

    // La misma mirada del juego (BistroBuilderWaiterFluidMotion.Gaze).
    private static void Gaze(Animator animator, Vector3? gaze, ref Vector2 angles, ref Vector2 velocity, float dt)
    {
        Transform a = animator.transform, head = animator.GetBoneTransform(HumanBodyBones.Head), neck = animator.GetBoneTransform(HumanBodyBones.Neck), chest = animator.GetBoneTransform(HumanBodyBones.Chest); if (head == null) return; Vector2 wanted = Vector2.zero;
        if (gaze.HasValue)
        {
            Vector3 local = Quaternion.Inverse(a.rotation) * (gaze.Value - head.position); float yaw = Mathf.Atan2(local.x, Mathf.Max(.05f, local.z)) * Mathf.Rad2Deg, pitch = Mathf.Atan2(-local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            Vector3 up = Quaternion.Inverse(a.rotation) * (neck != null ? head.position - neck.position : head.up); float tilt = Mathf.Clamp(Mathf.Atan2(up.z, Mathf.Max(.01f, up.y)) * Mathf.Rad2Deg - 15f, -20f, 60f);
            wanted = new Vector2(Mathf.Clamp(yaw, -55f, 55f), Mathf.Clamp(pitch - tilt, -22f, 22f));
        }
        angles.x = Mathf.SmoothDampAngle(angles.x, wanted.x, ref velocity.x, .20f, 240f, dt); angles.y = Mathf.SmoothDampAngle(angles.y, wanted.y, ref velocity.y, .20f, 160f, dt); Vector2 now = angles;
        Quaternion Turn(float share) => Quaternion.AngleAxis(now.x * share, a.up) * Quaternion.AngleAxis(now.y * share, a.right);
        if (chest != null && gaze.HasValue) chest.rotation = Quaternion.AngleAxis(now.x * .12f, a.up) * chest.rotation;
        if (neck != null) neck.rotation = Turn(.35f) * neck.rotation; head.rotation = Turn(neck != null ? .5f : .85f) * head.rotation;
    }

    private static void Leg(Animator animator, BistroBuilderWaiterGait.Leg f, Vector3 target, Quaternion rotation)
    {
        float a = Vector3.Distance(f.upper.position, f.lower.position), b = Vector3.Distance(f.lower.position, f.foot.position); Vector3 delta = target - f.upper.position, direction = delta.normalized;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, (a + b) * .9995f); Vector3 pole = animator.transform.forward + Vector3.ProjectOnPlane(f.lower.position - (f.upper.position + f.foot.position) * .5f, Vector3.up) * 4f, bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance); Vector3 knee = f.upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        f.upper.rotation = Quaternion.FromToRotation(f.lower.position - f.upper.position, knee - f.upper.position) * f.upper.rotation; f.lower.rotation = Quaternion.FromToRotation(f.foot.position - f.lower.position, target - f.lower.position) * f.lower.rotation; f.foot.rotation = rotation;
    }

    private static GameObject Cloth(Transform parent)
    {
        var helper = new GameObject("Ayuda"); var owner = helper.AddComponent<BistroBuilderWaiterServiceProps>(); var method = typeof(BistroBuilderWaiterServiceProps).GetMethod("CreateCloth", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var made = method != null ? (GameObject)method.Invoke(owner, null) : null; if (made != null) { made.transform.SetParent(parent, true); made.SetActive(true); } UnityEngine.Object.DestroyImmediate(helper); if (made != null) return made;
        var holder = new GameObject("Pano"); holder.transform.SetParent(parent); var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.SetParent(holder.transform, false); cube.transform.localScale = new Vector3(.20f, .031f, .154f);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.92f, .9f, .84f)); cube.GetComponent<Renderer>().sharedMaterial = m; return holder;
    }
}
