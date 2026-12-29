using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Reproducible service authoring on the existing humanoid, Motion Recipes and furniture descriptors.</summary>
public static class BistroBuilderWaiterServiceInstaller
{
    public const string Root = "Assets/Data/Animation/WaiterService";
    public const string Art = "Assets/Art/Characters/MeshyWaiter";
    public const string CharacterSource = Art + "/MeshyWaiter_ServiceRig.fbx";
    public const string ProfilePath = "Assets/Resources/BistroBuilder/WaiterService/DefaultProfile.asset";
    public const string DemoPath = "Assets/Scenes/WaiterService_Review.unity";
    private const string Prototype = "Assets/Scenes/Prototype_Restaurant.unity";
    private static readonly HumanBodyBones[] ArmBones = {
        HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
        HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
        HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head
    };

    [MenuItem("Bistro Builder/Waiters/Install complete service presentation")]
    public static void Install()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
        AssetDatabase.Refresh();
        ImportHumanoid(CharacterSource, false);
        ImportHumanoid(Art + "/MixamoWalk.fbx", true);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSource);
        AnimationClip walk = AssetDatabase.LoadAllAssetsAtPath(Art + "/MixamoWalk.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(ProfilePath);
        if (profile == null) { profile = ScriptableObject.CreateInstance<BistroBuilderWaiterServiceProfile>(); AssetDatabase.CreateAsset(profile, ProfilePath); }

        GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(model);
        actor.name = "MeshyWaiter_Service";
        Animator animator = actor.GetComponentInChildren<Animator>();
        profile.fingerRest.Clear();
        foreach (HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
        {
            string name = bone.ToString();
            if (!name.Contains("Thumb") && !name.Contains("Index") && !name.Contains("Middle") && !name.Contains("Ring") && !name.Contains("Little")) continue;
            Transform mapped = animator.GetBoneTransform(bone);
            if (mapped == null) continue;
            Transform raw = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == mapped.name);
            if (raw != null) profile.fingerRest.Add(new BistroBuilderWaiterFingerRest { bone = bone, localPosition = raw.localPosition, localRotation = raw.localRotation });
        }
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
            throw new InvalidOperationException("The Meshy waiter must import as a valid Humanoid.");
        animator.applyRootMotion = false;
        animator.Rebind();
        animator.Update(0f);
        float walkSpeed = CalibrateWalkSpeed(actor, animator, walk);
        Material bodyMaterial = EnsureBodyMaterial();
        foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.sharedMaterial = bodyMaterial;
        var clips = BistroBuilderWaiterServiceClipAuthor.Build(animator, Root);
        Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        clips["carry"].SampleAnimation(actor, 0.5f);
        Vector3 trayPosition = hand.InverseTransformVector(actor.transform.up * 0.025f + actor.transform.forward * 0.055f);
        Vector3 trayEuler = (Quaternion.Inverse(hand.rotation) * actor.transform.rotation).eulerAngles;
        clips["TakeOrder"].SampleAnimation(actor, 1.8f);
        Vector3 tabletPosition = hand.InverseTransformVector(actor.transform.up * 0.04f + actor.transform.forward * 0.12f);
        Vector3 tabletEuler = (Quaternion.Inverse(hand.rotation) * actor.transform.rotation * Quaternion.Euler(-25f, 0f, 0f)).eulerAngles;
        AnimatorController controller = BuildController(clips["idle"], walk, clips["carry"], walkSpeed);
        animator.runtimeAnimatorController = controller;
        profile.controller = controller;
        profile.walkSpeed = walkSpeed;
        profile.characterPrefab = PrefabUtility.SaveAsPrefabAsset(actor, Root + "/MeshyWaiter_Service.prefab");
        UnityEngine.Object.DestroyImmediate(actor);

        profile.trayPrefab = MakeProp("Tray", new Vector3(0.42f, 0.018f, 0.31f), new Color(0.09f, 0.075f, 0.05f), PrimitiveType.Cube);
        profile.tabletPrefab = MakeProp("Tablet", new Vector3(0.22f, 0.012f, 0.15f), new Color(0.14f, 0.16f, 0.18f), PrimitiveType.Cube, true);
        profile.terminalPrefab = MakeProp("Terminal", new Vector3(0.075f, 0.025f, 0.14f), new Color(0.04f, 0.045f, 0.05f), PrimitiveType.Cube, true);
        profile.platePrefab = MakeProp("Plate", new Vector3(0.19f, 0.012f, 0.19f), new Color(0.9f, 0.88f, 0.8f), PrimitiveType.Cylinder);
        profile.drinkPrefab = MakeProp("Drink", new Vector3(0.055f, 0.07f, 0.055f), new Color(0.55f, 0.17f, 0.045f), PrimitiveType.Cylinder);
        profile.trayLocalPosition = trayPosition;
        profile.trayLocalEuler = trayEuler;
        profile.tabletLocalPosition = tabletPosition;
        profile.tabletLocalEuler = tabletEuler;
        profile.gestures.Clear();
        var serviceMask = LoadOrCreate<AvatarMask>(Root + "/ServiceUpperBody.mask");
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) serviceMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
            serviceMask.SetHumanoidBodyPartActive(part, true);
        EditorUtility.SetDirty(serviceMask);
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>("Assets/Data/Animation/V1/BistroBuilderMotionRecipeCatalog.asset");
        var recipes = catalog.Recipes.Where(r => r != null && !r.MotionId.StartsWith("waiter.service.", StringComparison.Ordinal)).ToList();
        foreach (BistroBuilderWaiterGesture gesture in Enum.GetValues(typeof(BistroBuilderWaiterGesture)))
        {
            if (gesture > BistroBuilderWaiterGesture.StowTray) continue;   // solo existen en BB Anim Studio (los conecta su instalador)
            string id = "waiter.service." + gesture.ToString().ToLowerInvariant();
            var recipe = LoadOrCreate<BistroBuilderMotionRecipe>(Root + "/" + gesture + ".asset");
            var variant = new BistroBuilderMotionRecipeVariant();
            variant.ConfigureForEditor("primary", clips[gesture.ToString()], string.Empty, 0, serviceMask, false, 1f, BistroBuilderAnimationQualityTier.Q4, 0.35f);
            var contact = new BistroBuilderMotionSyncPoint();
            contact.ConfigureForEditor("contact", 0.64f, BistroBuilderMotionSyncPointKind.SyncMarker);
            recipe.ConfigureForEditor(id, BistroBuilderAnimationBodyMode.UpperBody, false, 0.01f, false,
                BistroBuilderMotionInterruptPolicy.Immediate, string.Empty, new List<BistroBuilderMotionRecipeVariant> { variant },
                new List<BistroBuilderMotionSyncPoint> { contact }, false, string.Empty, "bb.waiter.service.author.1", "1.0", 0.85f, 1.15f,
                "Bistro Builder", "Meshy waiter + authored service gestures", "User supplied character; original authored gestures.", "2026-10-20");
            EditorUtility.SetDirty(recipe);
            recipes.Add(recipe);
            profile.gestures.Add(new BistroBuilderWaiterGestureDefinition { gesture = gesture, motionId = id, contactTime = 0.64f });
        }
        catalog.ConfigureForEditor(recipes);
        EditorUtility.SetDirty(catalog);
        EditorUtility.SetDirty(profile);

        foreach (string prefabPath in new[] { "Assets/Prefabs/Restaurant/Furniture/Table_Basic.prefab", "Assets/Prefabs/Restaurant/Furniture/Table_Basic_4.prefab" })
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var table = contents.GetComponent<RestaurantTable>();
                if (table != null) EnsureTransferDescriptor(contents, table.WaiterServicePoint);
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        // Extend the existing descriptors in place; never replace BBSIS contracts or table/seating configuration.
        var scene = EditorSceneManager.OpenScene(Prototype);
        foreach (var table in UnityEngine.Object.FindObjectsByType<RestaurantTable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureTransferDescriptor(table.gameObject, table.WaiterServicePoint);
        foreach (var kitchen in UnityEngine.Object.FindObjectsByType<KitchenSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            EnsureTransferDescriptor(kitchen.gameObject, kitchen.PickupPoint);
        foreach (var waiter in UnityEngine.Object.FindObjectsByType<Waiter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (waiter.GetComponent<WaiterTableServiceFlow>() == null) waiter.gameObject.AddComponent<WaiterTableServiceFlow>();
            if (waiter.GetComponent<FoodDeliveryServiceFlow>() == null) waiter.gameObject.AddComponent<FoodDeliveryServiceFlow>();
            if (waiter.GetComponent<BillServiceFlow>() == null) waiter.gameObject.AddComponent<BillServiceFlow>();
            if (waiter.GetComponent<TableCleaningServiceFlow>() == null) waiter.gameObject.AddComponent<TableCleaningServiceFlow>();
            var presenter = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
            if (presenter == null) presenter = waiter.gameObject.AddComponent<BistroBuilderWaiterServicePresentation>();
            // Serialize only the profile. Runtime creates the visual and binds components once.
            var so = new SerializedObject(presenter);
            so.FindProperty("profile").objectReferenceValue = profile;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("WAITER_SERVICE_INSTALL|PASS|" + ProfilePath + "|clips=" + clips.Count);
    }

    private static void ImportHumanoid(string path, bool animation)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!animation)
        {
            // This derived asset is regenerated by Blender. Rebuild the avatar from the current rest skeleton.
            importer.humanDescription = new HumanDescription();
        }
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = animation;
        if (!animation) importer.isReadable = true; // Calibrated hand-surface samples for visual contacts.
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        if (animation)
        {
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = "Mixamo_Walk"; clip.loopTime = true; clip.loopPose = true;
                clip.lockRootRotation = true; clip.lockRootPositionXZ = true; clip.lockRootHeightY = true; clip.heightFromFeet = true;
            }
            importer.clipAnimations = clips;
        }
        importer.SaveAndReimport();
    }

    private static float CalibrateWalkSpeed(GameObject actor, Animator animator, AnimationClip walk)
    {
        var transforms = actor.GetComponentsInChildren<Transform>();
        var positions = transforms.Select(t => t.localPosition).ToArray();
        var rotations = transforms.Select(t => t.localRotation).ToArray();
        var left = new List<Vector3>(); var right = new List<Vector3>();
        const int samples = 64;
        for (int i = 0; i <= samples; i++)
        {
            walk.SampleAnimation(actor, walk.length * i / samples);
            left.Add(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position);
            right.Add(animator.GetBoneTransform(HumanBodyBones.RightFoot).position);
        }
        var speeds = new List<float>();
        foreach (var foot in new[] { left, right })
        {
            float floor = foot.Min(p => p.y);
            for (int i = 1; i < foot.Count; i++)
                if (foot[i].y < floor + 0.025f && foot[i - 1].y < floor + 0.025f)
                {
                    float speed = -(foot[i].z - foot[i - 1].z) / (walk.length / samples);
                    if (speed > 0.2f && speed < 2.5f) speeds.Add(speed);
                }
        }
        for (int i = 0; i < transforms.Length; i++) { transforms[i].localPosition = positions[i]; transforms[i].localRotation = rotations[i]; }
        speeds.Sort();
        float result = speeds.Count > 3 ? Mathf.Clamp(speeds[speeds.Count / 2], 0.5f, 1.4f) : 0.85f;
        Debug.Log("WAITER_WALK_CALIBRATION|speed=" + result + "|stance samples=" + speeds.Count);
        return result;
    }

    private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip carry, float nominalSpeed)
    {
        string path = Root + "/WaiterService.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller != null) AssetDatabase.DeleteAsset(path);
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Acceleration", AnimatorControllerParameterType.Float);
        controller.AddParameter("TurnRate", AnimatorControllerParameterType.Float);
        var tree = new BlendTree { name = "Service locomotion", blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
        tree.AddChild(idle, 0f); tree.AddChild(walk, nominalSpeed);
        AssetDatabase.AddObjectToAsset(tree, controller);
        var state = controller.layers[0].stateMachine.AddState("Locomotion");
        state.motion = tree;
        // Authored idle clips contain muscle curves, not Mecanim foot-goal curves.
        // Enabling foot IK here pulls both feet to undefined goals during service actions.
        state.iKOnFeet = false;
        controller.layers[0].stateMachine.defaultState = state;
        var mask = LoadOrCreate<AvatarMask>(Root + "/CarryLeft.mask");
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
        EditorUtility.SetDirty(mask);
        controller.AddLayer("CarryLeft");
        var layers = controller.layers;
        layers[1].avatarMask = mask; layers[1].defaultWeight = 0f;
        var carryState = layers[1].stateMachine.AddState("TrayLeft");
        carryState.motion = carry; layers[1].stateMachine.defaultState = carryState;
        controller.layers = layers;
        var relaxedMask = LoadOrCreate<AvatarMask>(Root + "/RightFingers.mask");
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) relaxedMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        relaxedMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        EditorUtility.SetDirty(relaxedMask);
        controller.AddLayer("RelaxedRightFingers");
        layers = controller.layers;
        layers[2].avatarMask = relaxedMask; layers[2].defaultWeight = 1f;
        var relaxed = layers[2].stateMachine.AddState("Relaxed hand");
        relaxed.motion = idle; layers[2].stateMachine.defaultState = relaxed;
        controller.layers = layers;
        return controller;
    }

    private static Material EnsureBodyMaterial()
    {
        var material = LoadOrCreate<Material>(Root + "/MeshyWaiter.mat", Shader.Find("Universal Render Pipeline/Lit"));
        string prefix = Art + "/Meshy_AI_Full_body_3D_characte_1013120746_texture";
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + ".png"));
        string normalPath = prefix + "_normal.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.SaveAndReimport(); }
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP"); material.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static GameObject MakeProp(string name, Vector3 size, Color color, PrimitiveType primitive, bool screen = false)
    {
        var root = new GameObject(name);
        var mesh = GameObject.CreatePrimitive(primitive);
        mesh.name = name + "Body"; mesh.transform.SetParent(root.transform, false); mesh.transform.localScale = size;
        if (primitive == PrimitiveType.Cylinder) mesh.transform.localPosition = Vector3.up * size.y;
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<Collider>());
        var material = LoadOrCreate<Material>(Root + "/" + name + ".mat", Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color; EditorUtility.SetDirty(material); mesh.GetComponent<Renderer>().sharedMaterial = material;
        if (screen)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Screen";
            panel.transform.SetParent(root.transform, false); panel.transform.localPosition = new Vector3(0f, size.y * 0.65f, 0f);
            panel.transform.localScale = new Vector3(size.x * 0.84f, 0.002f, size.z * 0.78f);
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
            var glass = LoadOrCreate<Material>(Root + "/Screen.mat", Shader.Find("Universal Render Pipeline/Lit"));
            glass.color = new Color(0.13f, 0.42f, 0.52f); EditorUtility.SetDirty(glass); panel.GetComponent<Renderer>().sharedMaterial = glass;
            var contact = new GameObject("ScreenContact").transform;
            contact.SetParent(root.transform, false); contact.localPosition = new Vector3(0f, panel.transform.localPosition.y + panel.transform.localScale.y * .5f, 0f);
        }
        if (name == "Plate")
        {
            var food = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            food.name = "Food"; food.transform.SetParent(root.transform, false);
            food.transform.localPosition = new Vector3(0f, 0.035f, 0f); food.transform.localScale = new Vector3(0.10f, 0.025f, 0.065f);
            UnityEngine.Object.DestroyImmediate(food.GetComponent<Collider>());
            var cooked = LoadOrCreate<Material>(Root + "/Food.mat", Shader.Find("Universal Render Pipeline/Lit"));
            cooked.color = new Color(0.30f, 0.105f, 0.035f); EditorUtility.SetDirty(cooked); food.GetComponent<Renderer>().sharedMaterial = cooked;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    public static void EnsureTransferDescriptor(GameObject target, Transform approach)
    {
        if (approach == null) return;
        var descriptor = target.GetComponent<BistroBuilderAssetInteractionDescriptor>();
        if (descriptor == null) descriptor = target.AddComponent<BistroBuilderAssetInteractionDescriptor>();
        bool hasSurface = BistroBuilderWaiterServiceProps.TryResolveSurface(target, out var existingSurface);
        // Only recalibrate our own generated support. User-authored/custom descriptors remain authoritative.
        if (hasSurface && (existingSurface == null || existingSurface.name != "BB_ServiceSurface")) return;
        var surface = target.transform.Find("BB_ServiceSurface");
        if (surface == null)
        {
            surface = new GameObject("BB_ServiceSurface").transform;
            surface.SetParent(target.transform, false);
        }
        // A KitchenSystem can live on GameSystems; its pickup anchor belongs to the actual pass furniture.
        bool kitchen = target.GetComponent<KitchenSystem>() != null;
        Renderer renderer = kitchen ? approach.GetComponentInParent<Renderer>() : target.GetComponent<Renderer>();
        if (renderer == null && !kitchen) renderer = target.GetComponentInChildren<Renderer>();
        Vector3 point = renderer != null ? (kitchen ? renderer.bounds.ClosestPoint(approach.position) : renderer.bounds.center) : approach.position;
        if (renderer != null) point.y = renderer.bounds.max.y;
        surface.position = point;
        if (hasSurface) return;
        var slots = descriptor.Slots.ToList();
        var slot = new BistroBuilderAnimationInteractionSlotDefinition();
        slot.ConfigureForEditor("service.transfer", BistroBuilderInteractionFamily.Transfer, approach, null, approach, surface);
        slots.Add(slot);
        descriptor.ConfigureForEditor(slots);
        EditorUtility.SetDirty(descriptor);
    }

    private static T LoadOrCreate<T>(string path, Shader shader = null) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = typeof(T) == typeof(Material) ? new Material(shader) as T : typeof(T) == typeof(AvatarMask) ? new AvatarMask() as T : ScriptableObject.CreateInstance(typeof(T)) as T;
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
