using System; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;

/// <summary>Banco del andar: reproduce arrancar, andar y frenar en el editor y guarda cada fotograma (de lado y de tres cuartos).
/// -executeMethod BistroBuilderWaiterWalkLab.Run -labOut carpeta [-labProfile waitress] [-labTray 1] [-labSpeed 1.45]</summary>
public static class BistroBuilderWaiterWalkLab
{
    private static string Arg(string key) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, key); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    public static void Run() { try { Execute(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); } }

    private static void Execute()
    {
        string output = Arg("-labOut"); Directory.CreateDirectory(output);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        bool waitress = Arg("-labProfile") == "waitress", withTray = Arg("-labTray") == "1"; float top = float.Parse(Arg("-labSpeed") ?? "1.45", System.Globalization.CultureInfo.InvariantCulture);
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles[waitress ? 1 : 0]);
        var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.25f; light.transform.rotation = Quaternion.Euler(48f, 205f, 0f); light.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .62f, .66f);
        Material Paint(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", .2f); return m; }
        for (int i = 0; i < 40; i++) { var tile = GameObject.CreatePrimitive(PrimitiveType.Cube); tile.transform.localScale = new Vector3(6f, .02f, .5f); tile.transform.position = new Vector3(0f, -.01f, i * .5f - 3f); tile.GetComponent<Renderer>().sharedMaterial = Paint(i % 2 == 0 ? new Color(.62f, .60f, .58f) : new Color(.56f, .54f, .52f)); }
        var actor = UnityEngine.Object.Instantiate(profile.characterPrefab); actor.SetActive(true); var animator = actor.GetComponentInChildren<Animator>();
        BistroBuilderSkinWeightOverride.Apply(actor, "BistroBuilder/WaiterService/MeshyWaiter_SkinWeights");
        var idle = AssetDatabase.LoadAllAssetsAtPath(BistroBuilderWaiterMocapInstaller.Source + "/Idle.fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__"));
        var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Data/Animation/WaiterService/MocapWalkWaiter.anim");
        var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>(); skin.updateWhenOffscreen = true; skin.forceMatrixRecalculationPerRender = true; skin.forceMeshLod = 0;
        Vector3 localAt = animator.transform.localPosition; Quaternion localTurn = animator.transform.localRotation;
        idle.SampleAnimation(animator.gameObject, 0f);
        var body = new BistroBuilderWaiterBody(animator, profile); var play = new BistroBuilderWaiterChoreography(body); var mocap = new BistroBuilderWaiterMocap(animator); var gait = new BistroBuilderWaiterGait(animator);
        var s = new BistroBuilderWaiterChoreography.Scene { gait = gait };
        if (withTray)
        {
            var tray = UnityEngine.Object.Instantiate(profile.trayPrefab); tray.SetActive(true); var bodyT = tray.transform.Find("TrayBody"); var model = tray.transform.Find("Model"); float ring = .1405f / Mathf.Sin(Mathf.PI / 3f), k = Mathf.Max(1f, (ring + .055f) / .172f);
            bodyT.localScale *= k; model.localScale *= k; model.localPosition *= k; s.tray = tray.transform; s.hasTray = true; s.trayHalf = bodyT.localScale * .5f; s.trayLoaded = true;
            for (int i = 0; i < 3; i++) { float a = (-30f + i * 120f) * Mathf.Deg2Rad; var item = UnityEngine.Object.Instantiate(i == 1 ? profile.drinkPrefab : profile.platePrefab, tray.transform); item.SetActive(true); item.transform.localPosition = new Vector3(Mathf.Cos(a) * ring, s.trayHalf.y + .001f, Mathf.Sin(a) * ring); }
        }
        const int W = 480, H = 720; const float dt = 1f / 30f; var side = Cam(); var front = Cam(); var texture = new RenderTexture(W, H, 24) { antiAliasing = 4 }; var image = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
        float z = 0f, v = 0f, clip = 0f, mix = 0f, floor = 0f; var log = new System.Text.StringBuilder("f;v;fase;cadera;rodillaI;rodillaD;pieIz;pieIy;pieDz;pieDy;deslizI;deslizD\n"); Vector3 lastL = Vector3.zero, lastR = Vector3.zero;
        for (int f = 0; f < 165; f++)
        {
            float time = f * dt; bool go = time > .5f && time < 4.4f; v = Mathf.MoveTowards(v, go ? top : 0f, (go ? 2.1f : 2.6f) * dt); bool walking = v > .22f; mix = Mathf.MoveTowards(mix, walking ? 1f : 0f, dt / .2f);
            animator.transform.localPosition = localAt; animator.transform.localRotation = localTurn;
            // mezcla de las dos capturas, como hace el controlador
            idle.SampleAnimation(animator.gameObject, (3f + time) % idle.length); var bones = animator.GetComponentsInChildren<Transform>(); var rest = bones.Select(b => b.localRotation).ToArray(); var hips = animator.GetBoneTransform(HumanBodyBones.Hips); Vector3 restHips = hips.localPosition;
            clip += dt * (gait.Weight > 0f ? gait.ClipRate : 1f) / walk.length;
            if (mix > 0f) { walk.SampleAnimation(animator.gameObject, Mathf.Repeat(clip, 1f) * walk.length); for (int i = 0; i < bones.Length; i++) if (bones[i] != animator.transform) bones[i].localRotation = Quaternion.Slerp(rest[i], bones[i].localRotation, mix); hips.localPosition = Vector3.Lerp(restHips, hips.localPosition, mix); }
            animator.transform.localPosition = localAt; animator.transform.localRotation = localTurn; z += v * dt; actor.transform.position = new Vector3(0f, 0f, z); actor.transform.rotation = Quaternion.identity;
            body.KeepLengths(); mocap.FixArms(); if (f < 12) { floor = Mathf.Min(gait.Left.foot.position.y - gait.Left.sole, gait.Right.foot.position.y - gait.Right.sole); gait.Learn(dt); }
            Vector3 fl = gait.Left.foot.position, fr = gait.Right.foot.position; Quaternion ql = gait.Left.foot.rotation, qr = gait.Right.foot.rotation;
            gait.Update(walking, v, floor, mix > 0f ? Mathf.Repeat(clip, 1f) : -1f, dt); if (gait.JustStarted) clip = gait.Phase + BistroBuilderWaiterGait.ClipLeftStrike;
            float w = gait.Weight; Leg(animator, gait.Left, Vector3.Lerp(fl, gait.Left.target, w), Quaternion.Slerp(ql, gait.Left.rotation, w)); Leg(animator, gait.Right, Vector3.Lerp(fr, gait.Right.target, w), Quaternion.Slerp(qr, gait.Right.rotation, w)); gait.Toes();
            play.Update(s, dt);
            float Knee(BistroBuilderWaiterGait.Leg g) => 180f - Vector3.Angle(g.upper.position - g.lower.position, g.foot.position - g.lower.position);
            Vector3 pl = gait.Left.foot.position, pr = gait.Right.foot.position; log.AppendLine(string.Join(";", new[] { f, v, gait.Phase, hips.position.y - floor, Knee(gait.Left), Knee(gait.Right), pl.z - z, pl.y - floor, pr.z - z, pr.y - floor, gait.Left.planted && gait.Left.pitch == 0f ? (pl - lastL).magnitude / dt : 0f, gait.Right.planted && gait.Right.pitch == 0f ? (pr - lastR).magnitude / dt : 0f }.Select(x => x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))); lastL = pl; lastR = pr;
            var cams = new[] { side, front }; side.transform.position = new Vector3(-3.1f, 1.0f + floor, z); side.transform.LookAt(new Vector3(0f, .93f + floor, z)); front.transform.position = new Vector3(-1.75f, 1.25f + floor, z + 2.7f); front.transform.LookAt(new Vector3(0f, .93f + floor, z));
            for (int k = 0; k < 2; k++) { cams[k].targetTexture = texture; cams[k].Render(); RenderTexture.active = texture; image.ReadPixels(new Rect(0, 0, W, H), k * W, 0, false); RenderTexture.active = null; }
            image.Apply(); File.WriteAllBytes(Path.Combine(output, f.ToString("000") + ".jpg"), image.EncodeToJPG(88));
        }
        File.WriteAllText(Path.Combine(output, "andar.csv"), log.ToString()); Debug.Log("LAB ANDAR|PASS suela " + gait.Left.sole + " suelo " + floor);
    }

    private static void Leg(Animator animator, BistroBuilderWaiterGait.Leg f, Vector3 target, Quaternion rotation)
    {
        float a = Vector3.Distance(f.upper.position, f.lower.position), b = Vector3.Distance(f.lower.position, f.foot.position); Vector3 delta = target - f.upper.position, direction = delta.normalized;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, (a + b) * .9995f); Vector3 pole = animator.transform.forward + Vector3.ProjectOnPlane(f.lower.position - (f.upper.position + f.foot.position) * .5f, Vector3.up) * 4f, bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance); Vector3 knee = f.upper.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        f.upper.rotation = Quaternion.FromToRotation(f.lower.position - f.upper.position, knee - f.upper.position) * f.upper.rotation; f.lower.rotation = Quaternion.FromToRotation(f.foot.position - f.lower.position, target - f.lower.position) * f.lower.rotation; f.foot.rotation = rotation;
    }
    private static Camera Cam() { var cam = new GameObject("Cam").AddComponent<Camera>(); cam.fieldOfView = 36f; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.86f, .87f, .89f); cam.enabled = false; return cam; }
}
