using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Instala la camarera de Meshy (esqueleto de 24 huesos, sin dedos) como visual del camarero,
/// reutilizando el sistema existente: WaiterService.controller, clips de servicio, Motion Recipes
/// y el perfil BistroBuilderWaiterServiceProfile. No toca escenas ni prefabs de mobiliario.
///
/// - Importa el FBX como Humanoid (con mapeo explicito de huesos si el automatico falla).
/// - Crea material URP, prefab, controlador propio (umbral de caminata calibrado) y WaitressProfile.
/// - Hace una copia de seguridad del DefaultProfile y lo apunta a la camarera.
/// - Es idempotente: se puede ejecutar varias veces.
/// Se ejecuta solo una vez de forma automatica al detectar el FBX (ver BistroBuilderWaitressAutoInstall).
/// </summary>
public static class BistroBuilderWaitressInstaller
{
    public const string Art = "Assets/Art/Characters/MeshyWaitress";
    public const string CharacterSource = Art + "/MeshyWaitress.fbx";
    public const string MarkerPath = BistroBuilderWaiterServiceInstaller.Root + "/Backup/.waitress_installed";

    private const string Root = BistroBuilderWaiterServiceInstaller.Root;
    private const string DefaultPath = BistroBuilderWaiterServiceInstaller.ProfilePath;
    private const string BaseColorPath = Art + "/MeshyWaitress_BaseColor.png";
    private const string NormalPath = Art + "/MeshyWaitress_Normal.png";
    private const string MetallicSmoothnessPath = Art + "/MeshyWaitress_MetallicSmoothness.png";
    private const string MaterialPath = Root + "/MeshyWaitress.mat";
    private const string PrefabPath = Root + "/MeshyWaitress_Service.prefab";
    private const string SourceControllerPath = Root + "/WaiterService.controller";
    private const string ControllerPath = Root + "/WaitressService.controller";
    private const string WaitressProfilePath = Root + "/WaitressProfile.asset";
    private const string BackupPath = Root + "/Backup/DefaultProfile_PreWaitress.asset";
    private const string WalkSource = BistroBuilderWaiterServiceInstaller.Art + "/MixamoWalk.fbx";

    [MenuItem("Bistro Builder/Waiters/Waitress/Install Meshy waitress (and use her)")]
    public static void Install()
    {
        if (!File.Exists(CharacterSource))
            throw new FileNotFoundException("No existe " + CharacterSource);

        Directory.CreateDirectory(Root + "/Backup");
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(CharacterSource, ImportAssetOptions.ForceSynchronousImport);

        ConfigureTextures();
        ImportHumanoid();

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSource);
        if (model == null) throw new InvalidOperationException("No se pudo cargar " + CharacterSource);
        AnimationClip walk = AssetDatabase.LoadAllAssetsAtPath(WalkSource).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__", StringComparison.Ordinal));
        AnimationClip carry = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/carry.anim");
        AnimationClip takeOrder = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/TakeOrder.anim");
        if (walk == null || carry == null || takeOrder == null)
            throw new InvalidOperationException("Faltan clips del sistema de servicio (MixamoWalk / carry / TakeOrder).");

        // Copia de seguridad del perfil por defecto ANTES de tocarlo (solo la primera vez).
        var defaultProfile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(DefaultPath);
        if (defaultProfile == null) throw new InvalidOperationException("No existe " + DefaultPath);
        if (AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BackupPath) == null)
        {
            if (!AssetDatabase.CopyAsset(DefaultPath, BackupPath))
                throw new InvalidOperationException("No se pudo crear la copia de seguridad " + BackupPath);
        }

        GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(model);
        actor.name = "MeshyWaitress_Service";
        GameObject prefab;
        float walkSpeed;
        Vector3 trayPosition = Vector3.zero, trayEuler = Vector3.zero, tabletPosition = Vector3.zero, tabletEuler = Vector3.zero;
        bool flipped;
        float height;
        try
        {
            Animator animator = actor.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException("La camarera debe importarse como Humanoid valido.");
            animator.applyRootMotion = false;
            animator.Rebind();
            animator.Update(0f);

            flipped = FaceForward(actor, animator);
            animator.Rebind();
            animator.Update(0f);

            walkSpeed = CalibrateWalkSpeed(actor, animator, walk);

            Material material = EnsureMaterial();
            foreach (SkinnedMeshRenderer renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.sharedMaterial = material;

            Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (hand == null) throw new InvalidOperationException("La camarera no tiene mano izquierda Humanoid.");
            Vector3 tp = Vector3.zero, te = Vector3.zero, bp = Vector3.zero, be = Vector3.zero;
            WithPoseRestore(actor, () =>
            {
                carry.SampleAnimation(actor, 0.5f);
                tp = hand.InverseTransformVector(actor.transform.up * 0.025f + actor.transform.forward * 0.055f);
                te = (Quaternion.Inverse(hand.rotation) * actor.transform.rotation).eulerAngles;
                takeOrder.SampleAnimation(actor, 1.8f);
                bp = hand.InverseTransformVector(actor.transform.up * 0.04f + actor.transform.forward * 0.12f);
                be = (Quaternion.Inverse(hand.rotation) * actor.transform.rotation * Quaternion.Euler(-25f, 0f, 0f)).eulerAngles;
            });
            trayPosition = tp; trayEuler = te; tabletPosition = bp; tabletEuler = be;

            height = 0f;
            foreach (SkinnedMeshRenderer renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                height = Mathf.Max(height, renderer.bounds.size.y);

            prefab = PrefabUtility.SaveAsPrefabAsset(actor, PrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(actor);
        }

        AnimatorController controller = BuildController(walkSpeed);
        // Se asigna el controlador al prefab para que tambien funcione si se arrastra a una escena.
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Animator prefabAnimator = prefabContents.GetComponentInChildren<Animator>();
            prefabAnimator.runtimeAnimatorController = controller;
            prefabAnimator.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(prefabContents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        // Perfil de la camarera: parte del perfil original (copia de seguridad) para conservar gestos y props.
        if (AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(WaitressProfilePath) != null)
            AssetDatabase.DeleteAsset(WaitressProfilePath);
        if (!AssetDatabase.CopyAsset(BackupPath, WaitressProfilePath))
            throw new InvalidOperationException("No se pudo crear " + WaitressProfilePath);
        var waitress = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(WaitressProfilePath);
        waitress.characterPrefab = prefab;
        waitress.controller = controller;
        waitress.walkSpeed = walkSpeed;
        waitress.trayLocalPosition = trayPosition;
        waitress.trayLocalEuler = trayEuler;
        waitress.tabletLocalPosition = tabletPosition;
        waitress.tabletLocalEuler = tabletEuler;
        waitress.fingerRest.Clear(); // El esqueleto de Meshy no tiene huesos de dedos.
        EditorUtility.SetDirty(waitress);
        AssetDatabase.SaveAssets();

        UseWaitress();

        File.WriteAllText(MarkerPath, DateTime.UtcNow.ToString("o"));
        Debug.Log("WAITRESS_INSTALL|PASS|walkSpeed=" + walkSpeed.ToString("F2") + "|height=" + height.ToString("F2")
            + "|flippedToFaceForward=" + flipped + "|profile=" + WaitressProfilePath);
    }

    [MenuItem("Bistro Builder/Waiters/Waitress/Use Meshy waitress")]
    public static void UseWaitress()
    {
        var waitress = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(WaitressProfilePath);
        var target = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(DefaultPath);
        if (waitress == null || target == null)
        {
            Debug.LogWarning("WAITRESS|No se encontro WaitressProfile o DefaultProfile. Ejecuta Install primero.");
            return;
        }
        EditorUtility.CopySerialized(waitress, target);
        target.name = "DefaultProfile";
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
        Debug.Log("WAITRESS|DefaultProfile apunta ahora a la camarera.");
    }

    [MenuItem("Bistro Builder/Waiters/Waitress/Restore previous waiter")]
    public static void RestorePreviousWaiter()
    {
        var backup = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BackupPath);
        var target = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(DefaultPath);
        if (backup == null || target == null)
        {
            Debug.LogWarning("WAITRESS|No hay copia de seguridad del camarero anterior.");
            return;
        }
        EditorUtility.CopySerialized(backup, target);
        target.name = "DefaultProfile";
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
        Debug.Log("WAITRESS|DefaultProfile restaurado al camarero anterior.");
    }

    private static void ConfigureTextures()
    {
        var normal = AssetImporter.GetAtPath(NormalPath) as TextureImporter;
        if (normal != null && normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        var packed = AssetImporter.GetAtPath(MetallicSmoothnessPath) as TextureImporter;
        if (packed != null && packed.sRGBTexture)
        {
            packed.sRGBTexture = false; // Mapa de datos: debe leerse en espacio lineal.
            packed.SaveAndReimport();
        }
    }

    private static void ImportHumanoid()
    {
        var importer = AssetImporter.GetAtPath(CharacterSource) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("No hay ModelImporter para " + CharacterSource);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = false;
        importer.isReadable = true; // El sistema de contacto de manos muestrea la malla.
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        UnityEngine.Avatar avatar = LoadAvatar();
        if (avatar != null && avatar.isHuman && avatar.isValid) return;

        // El mapeo automatico fallo: mapeo explicito del esqueleto de Meshy (columna Hips > Spine02 > Spine01 > Spine).
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSource);
        var skeleton = new List<SkeletonBone>();
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });

        var human = new List<HumanBone>();
        Action<HumanBodyBones, string> map = (bone, boneName) =>
            human.Add(new HumanBone { humanName = HumanTrait.BoneName[(int)bone], boneName = boneName, limit = new HumanLimit { useDefaultValues = true } });
        map(HumanBodyBones.Hips, "Hips");
        map(HumanBodyBones.Spine, "Spine02");
        map(HumanBodyBones.Chest, "Spine01");
        map(HumanBodyBones.UpperChest, "Spine");
        map(HumanBodyBones.Neck, "neck");
        map(HumanBodyBones.Head, "Head");
        map(HumanBodyBones.LeftShoulder, "LeftShoulder");
        map(HumanBodyBones.LeftUpperArm, "LeftArm");
        map(HumanBodyBones.LeftLowerArm, "LeftForeArm");
        map(HumanBodyBones.LeftHand, "LeftHand");
        map(HumanBodyBones.RightShoulder, "RightShoulder");
        map(HumanBodyBones.RightUpperArm, "RightArm");
        map(HumanBodyBones.RightLowerArm, "RightForeArm");
        map(HumanBodyBones.RightHand, "RightHand");
        map(HumanBodyBones.LeftUpperLeg, "LeftUpLeg");
        map(HumanBodyBones.LeftLowerLeg, "LeftLeg");
        map(HumanBodyBones.LeftFoot, "LeftFoot");
        map(HumanBodyBones.LeftToes, "LeftToeBase");
        map(HumanBodyBones.RightUpperLeg, "RightUpLeg");
        map(HumanBodyBones.RightLowerLeg, "RightLeg");
        map(HumanBodyBones.RightFoot, "RightFoot");
        map(HumanBodyBones.RightToes, "RightToeBase");

        importer.humanDescription = new HumanDescription
        {
            human = human.ToArray(),
            skeleton = skeleton.ToArray(),
            upperArmTwist = 0.5f,
            lowerArmTwist = 0.5f,
            upperLegTwist = 0.5f,
            lowerLegTwist = 0.5f,
            armStretch = 0.05f,
            legStretch = 0.05f,
            feetSpacing = 0f,
            hasTranslationDoF = false
        };
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();

        avatar = LoadAvatar();
        if (avatar == null || !avatar.isHuman || !avatar.isValid)
            throw new InvalidOperationException("La camarera no se pudo importar como Humanoid ni con mapeo explicito.");
    }

    private static UnityEngine.Avatar LoadAvatar()
    {
        return AssetDatabase.LoadAllAssetsAtPath(CharacterSource).OfType<UnityEngine.Avatar>().FirstOrDefault();
    }

    /// <summary>Gira el prefab 180 grados si la camarera mira hacia -Z (el sistema asume que mira a +Z).</summary>
    private static bool FaceForward(GameObject actor, Animator animator)
    {
        Vector3 sum = Vector3.zero;
        sum += ToeDirection(animator, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
        sum += ToeDirection(animator, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
        sum.y = 0f;
        if (sum.sqrMagnitude < 1e-6f) return false;
        if (Vector3.Dot(sum.normalized, actor.transform.forward) >= 0f) return false;
        actor.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * actor.transform.rotation;
        return true;
    }

    private static Vector3 ToeDirection(Animator animator, HumanBodyBones foot, HumanBodyBones toes)
    {
        Transform f = animator.GetBoneTransform(foot);
        Transform t = animator.GetBoneTransform(toes);
        return f != null && t != null ? t.position - f.position : Vector3.zero;
    }

    private static void WithPoseRestore(GameObject actor, Action action)
    {
        Transform[] transforms = actor.GetComponentsInChildren<Transform>();
        Vector3[] positions = transforms.Select(t => t.localPosition).ToArray();
        Quaternion[] rotations = transforms.Select(t => t.localRotation).ToArray();
        try { action(); }
        finally
        {
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].localPosition = positions[i];
                transforms[i].localRotation = rotations[i];
            }
        }
    }

    /// <summary>Misma calibracion que BistroBuilderWaiterServiceInstaller: velocidad de apoyo del pie en la caminata.</summary>
    private static float CalibrateWalkSpeed(GameObject actor, Animator animator, AnimationClip walk)
    {
        var left = new List<Vector3>();
        var right = new List<Vector3>();
        const int samples = 64;
        WithPoseRestore(actor, () =>
        {
            for (int i = 0; i <= samples; i++)
            {
                walk.SampleAnimation(actor, walk.length * i / samples);
                left.Add(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position);
                right.Add(animator.GetBoneTransform(HumanBodyBones.RightFoot).position);
            }
        });
        var speeds = new List<float>();
        foreach (List<Vector3> foot in new[] { left, right })
        {
            float floor = foot.Min(p => p.y);
            for (int i = 1; i < foot.Count; i++)
            {
                if (foot[i].y < floor + 0.025f && foot[i - 1].y < floor + 0.025f)
                {
                    float speed = -(foot[i].z - foot[i - 1].z) / (walk.length / samples);
                    if (speed > 0.2f && speed < 2.5f) speeds.Add(speed);
                }
            }
        }
        speeds.Sort();
        float result = speeds.Count > 3 ? Mathf.Clamp(speeds[speeds.Count / 2], 0.5f, 1.4f) : 0.85f;
        Debug.Log("WAITRESS_WALK_CALIBRATION|speed=" + result.ToString("F2") + "|stance samples=" + speeds.Count);
        return result;
    }

    /// <summary>Copia WaiterService.controller (idle/walk/carry/dedos) y ajusta el umbral de caminata a la camarera.</summary>
    private static AnimatorController BuildController(float walkSpeed)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);
        if (!AssetDatabase.CopyAsset(SourceControllerPath, ControllerPath))
            throw new InvalidOperationException("No se pudo copiar " + SourceControllerPath);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            foreach (ChildAnimatorState child in layer.stateMachine.states)
            {
                var tree = child.state.motion as BlendTree;
                if (tree == null || tree.blendParameter != "Speed") continue;
                ChildMotion[] children = tree.children;
                if (children.Length < 2) continue;
                children[children.Length - 1].threshold = walkSpeed;
                tree.children = children;
            }
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static Material EnsureMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MetallicSmoothnessPath));
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Smoothness", 1f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }
}

/// <summary>Ejecuta la instalacion una sola vez cuando aparece el FBX de la camarera.</summary>
[InitializeOnLoad]
internal static class BistroBuilderWaitressAutoInstall
{
    private const string FailKey = "BistroBuilderWaitress.AutoInstallFailed";

    static BistroBuilderWaitressAutoInstall()
    {
        EditorApplication.delayCall += Tick;
    }

    private static void Tick()
    {
        if (File.Exists(BistroBuilderWaitressInstaller.MarkerPath)) return;
        if (SessionState.GetBool(FailKey, false)) return;
        if (!File.Exists(BistroBuilderWaitressInstaller.CharacterSource)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += Tick;
            return;
        }
        try
        {
            BistroBuilderWaitressInstaller.Install();
        }
        catch (Exception exception)
        {
            SessionState.SetBool(FailKey, true);
            Debug.LogError("WAITRESS_INSTALL|FAIL|" + exception);
        }
    }
}
