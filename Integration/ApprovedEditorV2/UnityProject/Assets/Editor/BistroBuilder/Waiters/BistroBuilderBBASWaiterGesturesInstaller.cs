using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Gestos de camarero de BB Anim Studio (aprobados el 30/11/2026), horneados en Blender para CADA camarero con su
/// propio esqueleto y proporciones. Cada FBX trae la malla, el esqueleto y las acciones BBAS_G_Camarero_*.
/// Este instalador es aditivo e idempotente: importa los FBX como Humanoid con su avatar, nombra y configura los
/// clips y registra una Motion Recipe por gesto y camarero (waiter.bbas.&lt;gesto&gt;.&lt;camarero&gt;) en el catálogo V1,
/// sin tocar las recetas existentes ni la presentación de servicio. El validador comprueba el resultado.
/// </summary>
public static class BistroBuilderBBASWaiterGesturesInstaller
{
    public const string Root = "Assets/Data/Animation/BBAnimStudio/Waiters";
    public const string CatalogPath = "Assets/Data/Animation/V1/BistroBuilderMotionRecipeCatalog.asset";
    public const string MotionPrefix = "waiter.bbas.";

    public struct GestureInfo
    {
        public string Gesture; public int Frames; public bool Loop; public int ContactFrame;
        public GestureInfo(string g, int n, bool loop, int contact) { Gesture = g; Frames = n; Loop = loop; ContactFrame = contact; }
    }

    // Los gestos se revisaron y aprobaron en Blender a 24 fps (la escena y la animación base de Quaternius van a 24),
    // y el FBX se exporta a 24 fps: esa es la velocidad aprobada.
    public const float Fps = 24f;

    // Duración (fotogramas), bucle y fotograma de contacto de cada gesto, tal como están en gestures_lib.py.
    public static readonly GestureInfo[] Gestures =
    {
        new GestureInfo("PaseABandeja", 110, false, 32),
        new GestureInfo("ServirDesdeBandeja", 126, false, 86),
        new GestureInfo("TomarNota", 90, true, 13),
        new GestureInfo("AndarConBandeja", 41, true, 1),
        new GestureInfo("ServirAgua", 110, true, 44),
        new GestureInfo("ServirVino", 120, true, 46),
        new GestureInfo("RecogerPlato", 126, false, 41),
        new GestureInfo("DejarCuenta", 90, false, 44),
        new GestureInfo("Cobrar", 120, true, 44),
        new GestureInfo("EntregarCarta", 96, false, 48),
        new GestureInfo("LimpiarMesa", 96, true, 48),   // (21/12) limpiar hecho desde cero: 96 f, dos pasadas en zigzag (la 2.ª desde el f48)
    };

    // (17/12/2026) Gestos rehechos solo para un camarero (la camarera conserva los suyos): duración y contacto propios.
    // Clave "<waiterId>/<gesto>". Plato del pase a la bandeja del camarero: 84 f, coge el plato en el f24.
    public static readonly Dictionary<string, GestureInfo> WaiterOverrides = new Dictionary<string, GestureInfo>
    {
        { "meshywaiter_servicerig/PaseABandeja", new GestureInfo("PaseABandeja", 84, false, 24) },
        { "meshywaiter_servicerig/RecogerPlato", new GestureInfo("RecogerPlato", 84, false, 24) },   // el camarero recoge con el gesto del pase
        // (21/12/2026) la camarera usa ya el limpiar nuevo (96 f, la 2.ª pasada desde el f48), como el camarero
    };

    public static GestureInfo For(GestureInfo g, string waiterId)
    {
        return waiterId != null && WaiterOverrides.TryGetValue(waiterId + "/" + g.Gesture, out GestureInfo o) ? o : g;
    }

    // Un FBX por camarero del juego (carpeta Root). Para un camarero nuevo: hornear con
    // Tools/BBAnimStudio/EJECUTAR_GESTOS_CAMAREROS.cmd y copiar su FBX aquí con el mismo patrón de nombre.
    public static string[] WaiterFiles()
    {
        if (!Directory.Exists(Root)) return new string[0];
        return Directory.GetFiles(Root, "BBAS_Camareros_*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
    }

    public static string WaiterId(string fbxPath)
    {
        return Path.GetFileNameWithoutExtension(fbxPath).Substring("BBAS_Camareros_".Length).ToLowerInvariant();
    }

    public static string MotionId(string gesture, string waiterId)
    {
        return MotionPrefix + gesture.ToLowerInvariant() + "." + waiterId;
    }

    [MenuItem("Bistro Builder/Waiters/BB Anim Studio/Instalar gestos de camarero")]
    public static void Install()
    {
        string[] files = WaiterFiles();
        if (files.Length == 0) throw new InvalidOperationException("No hay FBX BBAS_Camareros_*.fbx en " + Root);
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>(CatalogPath);
        if (catalog == null) throw new InvalidOperationException("Falta el catálogo " + CatalogPath);
        var recipes = catalog.Recipes.Where(r => r != null && !r.MotionId.StartsWith(MotionPrefix, StringComparison.Ordinal)).ToList();
        int created = 0;
        foreach (string fbx in files)
        {
            ImportHumanoid(fbx);
            string waiterId = WaiterId(fbx);
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__", StringComparison.Ordinal)).ToList();
            string folder = Root + "/Recipes_" + waiterId;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Recipes_" + waiterId);
            foreach (GestureInfo g0 in Gestures)
            {
                GestureInfo g = For(g0, waiterId);
                AnimationClip clip = clips.FirstOrDefault(c => c.name == "BBAS_" + g.Gesture);
                if (clip == null) throw new InvalidOperationException(fbx + " no tiene el clip BBAS_" + g.Gesture);
                string path = folder + "/" + g.Gesture + ".asset";
                var recipe = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipe>(path);
                if (recipe == null) { recipe = ScriptableObject.CreateInstance<BistroBuilderMotionRecipe>(); AssetDatabase.CreateAsset(recipe, path); }
                var variant = new BistroBuilderMotionRecipeVariant();
                variant.ConfigureForEditor("primary", clip, string.Empty, 0, null, false, 1f, BistroBuilderAnimationQualityTier.Q2, 0.35f);
                var contact = new BistroBuilderMotionSyncPoint();
                contact.ConfigureForEditor("contact", g.Frames > 1 ? (g.ContactFrame - 1f) / (g.Frames - 1f) : 0f, BistroBuilderMotionSyncPointKind.SyncMarker);
                recipe.ConfigureForEditor(MotionId(g.Gesture, waiterId), BistroBuilderAnimationBodyMode.FullBody, g.Loop, 0.01f, false,
                    BistroBuilderMotionInterruptPolicy.AtSafeMarker, string.Empty,
                    new List<BistroBuilderMotionRecipeVariant> { variant }, new List<BistroBuilderMotionSyncPoint> { contact },
                    true, "bbas.waiter." + waiterId + ".20261130", "bb.anim.studio.0.1.0", "1.0", 0.95f, 1.05f,
                    "Bistro Builder", "BB Anim Studio (Tools/BBAnimStudio), gesto Camarero_" + g.Gesture,
                    "Gestos propios horneados en Blender sobre el personaje del proyecto; base Quaternius UAL1 (CC0).", "2026-11-30");
                EditorUtility.SetDirty(recipe);
                recipes.Add(recipe);
                created++;
            }
        }
        catalog.ConfigureForEditor(recipes);
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("BBAS_WAITER_GESTURES_INSTALL|PASS|waiters=" + files.Length + "|recipes=" + created);
        ConnectToService();
        Validate();
    }

    private static void ImportHumanoid(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new InvalidOperationException("No se puede importar " + path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.resampleCurves = false;                       // fotogramas horneados tal cual
        importer.animationCompression = ModelImporterAnimationCompression.Off;   // contactos al milímetro
        var source = importer.defaultClipAnimations;
        var result = new List<ModelImporterClipAnimation>();
        foreach (GestureInfo g in Gestures)
        {
            ModelImporterClipAnimation take = source.FirstOrDefault(c => c.takeName.EndsWith("BBAS_G_Camarero_" + g.Gesture, StringComparison.Ordinal)
                                                                         || c.takeName == "BBAS_G_Camarero_" + g.Gesture);
            if (take == null) throw new InvalidOperationException(path + " no tiene la toma BBAS_G_Camarero_" + g.Gesture);
            take.name = "BBAS_" + g.Gesture;
            take.loopTime = g.Loop;
            take.loopPose = false;                             // el bucle ya cierra en Blender (<1 mm)
            take.lockRootRotation = true; take.lockRootPositionXZ = true; take.lockRootHeightY = true;
            take.keepOriginalOrientation = true; take.keepOriginalPositionXZ = true; take.keepOriginalPositionY = true;
            take.heightFromFeet = false;
            result.Add(take);
        }
        importer.clipAnimations = result.ToArray();
        importer.SaveAndReimport();
    }

    // Gesto del servicio del juego -> gesto aprobado de BB Anim Studio y fotograma del contacto (el momento en que
    // el juego confirma la acción: coger del pase, dejar en la mesa, cobrar...). Sin equivalente aprobado (Unload,
    // TakeTray, StowTray: clips antiguos que ella decidió no rehacer) se mantienen las recetas waiter.service.*.
    public static readonly Dictionary<BistroBuilderWaiterGesture, KeyValuePair<string, int>> ServiceMap =
        new Dictionary<BistroBuilderWaiterGesture, KeyValuePair<string, int>>
        {
            { BistroBuilderWaiterGesture.TakeOrder, new KeyValuePair<string, int>("TomarNota", 45) },
            { BistroBuilderWaiterGesture.Pickup, new KeyValuePair<string, int>("PaseABandeja", 32) },
            { BistroBuilderWaiterGesture.Serve, new KeyValuePair<string, int>("ServirDesdeBandeja", 86) },
            { BistroBuilderWaiterGesture.PresentBill, new KeyValuePair<string, int>("DejarCuenta", 44) },
            { BistroBuilderWaiterGesture.CollectPayment, new KeyValuePair<string, int>("Cobrar", 60) },
            { BistroBuilderWaiterGesture.DeliverMenu, new KeyValuePair<string, int>("EntregarCarta", 48) },
            { BistroBuilderWaiterGesture.PourWater, new KeyValuePair<string, int>("ServirAgua", 44) },
            { BistroBuilderWaiterGesture.PourWine, new KeyValuePair<string, int>("ServirVino", 46) },
            { BistroBuilderWaiterGesture.ClearTable, new KeyValuePair<string, int>("LimpiarMesa", 48) },   // (17/12) limpiar = pasar el paño; los platos se desvanecen
        };

    public static readonly string[] ServiceProfiles =
    {
        BistroBuilderWaiterServiceInstaller.ProfilePath,
        BistroBuilderWaiterServiceInstaller.Root + "/WaitressProfile.asset",
    };

    /// <summary>Camarero BB Anim Studio que corresponde al personaje de un perfil (por el FBX de su avatar).</summary>
    public static string WaiterIdForProfile(BistroBuilderWaiterServiceProfile profile)
    {
        if (profile == null || profile.characterPrefab == null) return null;
        Animator animator = profile.characterPrefab.GetComponentInChildren<Animator>(true);
        string source = animator != null && animator.avatar != null ? AssetDatabase.GetAssetPath(animator.avatar) : AssetDatabase.GetAssetPath(profile.characterPrefab);
        string file = Path.GetFileNameWithoutExtension(source ?? string.Empty);
        string id = file.ToLowerInvariant();
        return WaiterFiles().Select(WaiterId).Contains(id) ? id : null;
    }

    /// <summary>Apunta los gestos del servicio de cada perfil a las recetas aprobadas de su propio camarero.
    /// Idempotente: solo escribe si algo cambia. Devuelve cuántos perfiles quedaron conectados.</summary>
    [MenuItem("Bistro Builder/Waiters/BB Anim Studio/Conectar gestos al servicio")]
    public static int ConnectToService()
    {
        int connected = 0;
        foreach (string path in ServiceProfiles)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(path);
            if (profile == null) continue;
            string waiterId = WaiterIdForProfile(profile);
            if (waiterId == null) { Debug.LogWarning("BBAS_WAITER_GESTURES_CONNECT|SKIP|" + path + "|personaje sin gestos BB Anim Studio"); continue; }
            bool changed = false;
            foreach (var pair in ServiceMap)
            {
                GestureInfo baseInfo = Gestures.First(g => g.Gesture == pair.Value.Key);
                GestureInfo info = For(baseInfo, waiterId);
                string id = MotionId(info.Gesture, waiterId);
                int contactFrame = pair.Value.Value == baseInfo.ContactFrame ? info.ContactFrame
                    : Mathf.RoundToInt(1f + (pair.Value.Value - 1f) * (info.Frames - 1f) / (baseInfo.Frames - 1f));
                float contact = (contactFrame - 1f) / (info.Frames - 1f);
                var definition = profile.gestures.FirstOrDefault(d => d != null && d.gesture == pair.Key);
                if (definition == null) { definition = new BistroBuilderWaiterGestureDefinition { gesture = pair.Key }; profile.gestures.Add(definition); changed = true; }
                if (definition.motionId != id || Mathf.Abs(definition.contactTime - contact) > 1e-4f)
                { definition.motionId = id; definition.contactTime = contact; changed = true; }
            }
            if (changed) { EditorUtility.SetDirty(profile); AssetDatabase.SaveAssetIfDirty(profile); }
            connected++;
            Debug.Log("BBAS_WAITER_GESTURES_CONNECT|PASS|" + path + "|" + waiterId + (changed ? "|actualizado" : "|sin cambios"));
        }
        return connected;
    }

    /// <summary>Lo que se ejecuta antes de cada build: instala si falta algo, conecta y valida.</summary>
    public static void EnsureForBuild()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>(CatalogPath);
        bool missing = catalog == null || WaiterFiles().Any(f => Gestures.Any(g => !catalog.TryResolve(MotionId(g.Gesture, WaiterId(f)), out _)));
        if (missing) Install();
        ConnectToService();
        if (!Validate()) throw new InvalidOperationException("Los gestos de camarero de BB Anim Studio no pasan la validación (ver consola).");
    }

    [MenuItem("Bistro Builder/Waiters/BB Anim Studio/Validar gestos de camarero")]
    public static bool Validate()
    {
        var errors = new List<string>();
        string[] files = WaiterFiles();
        if (files.Length < 2) errors.Add("se esperaban al menos 2 camareros (MeshyWaitress y MeshyWaiter_ServiceRig), hay " + files.Length);
        var catalog = AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipeCatalog>(CatalogPath);
        if (catalog == null) errors.Add("falta el catálogo");
        else if (!catalog.ValidateConfiguration(out string catalogError)) errors.Add("catálogo: " + catalogError);
        foreach (string fbx in files)
        {
            string waiterId = WaiterId(fbx);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            Animator animator = model != null ? model.GetComponentInChildren<Animator>() : null;
            Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman) errors.Add(waiterId + ": avatar Humanoid no válido");
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().ToDictionary(c => c.name, c => c);
            foreach (GestureInfo g0 in Gestures)
            {
                GestureInfo g = For(g0, waiterId);
                if (!clips.TryGetValue("BBAS_" + g.Gesture, out AnimationClip clip)) { errors.Add(waiterId + ": falta el clip BBAS_" + g.Gesture); continue; }
                float expected = (g.Frames - 1) / Fps;
                if (Mathf.Abs(clip.length - expected) > 1.5f / Fps) errors.Add(waiterId + "/" + g.Gesture + ": dura " + clip.length + " s, se esperaban " + expected);
                if (clip.isLooping != g.Loop) errors.Add(waiterId + "/" + g.Gesture + ": bucle " + clip.isLooping);
                if (!clip.isHumanMotion) errors.Add(waiterId + "/" + g.Gesture + ": no es un clip Humanoid");
                if (catalog != null)
                {
                    if (!catalog.TryResolve(MotionId(g.Gesture, waiterId), out BistroBuilderMotionRecipe recipe)) errors.Add("no se resuelve " + MotionId(g.Gesture, waiterId));
                    else if (recipe.Variants.Count != 1 || recipe.Variants[0].Clip != clip) errors.Add(MotionId(g.Gesture, waiterId) + ": la receta no apunta a su clip");
                }
            }
            if (animator == null) errors.Add(waiterId + ": el FBX no tiene Animator");
        }
        int connectedProfiles = 0;
        foreach (string path in ServiceProfiles)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(path);
            if (profile == null) continue;
            string waiterId = WaiterIdForProfile(profile);
            if (waiterId == null) continue;
            connectedProfiles++;
            if (!profile.Validate(out string profileError)) errors.Add(path + ": " + profileError);
            foreach (var pair in ServiceMap)
                if (!profile.TryGet(pair.Key, out var definition) || definition.motionId != MotionId(pair.Value.Key, waiterId) ||
                    catalog == null || !catalog.TryResolve(definition.motionId, out _))
                    errors.Add(path + ": " + pair.Key + " no usa waiter.bbas." + pair.Value.Key.ToLowerInvariant() + "." + waiterId);
        }
        var defaultProfile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceInstaller.ProfilePath);
        if (defaultProfile == null || WaiterIdForProfile(defaultProfile) == null) errors.Add("el perfil del juego (DefaultProfile) no está conectado a un camarero con gestos BB Anim Studio");
        bool ok = errors.Count == 0;
        Debug.Log("BBAS_WAITER_GESTURES_VALIDATE|" + (ok ? "PASS" : "FAIL") + "|waiters=" + files.Length + "|gestures=" + Gestures.Length + "|perfiles=" + connectedProfiles +
                  (ok ? string.Empty : "|" + string.Join(" ; ", errors)));
        return ok;
    }
}


/// <summary>Cada build del proyecto (cualquier lanzador) instala si falta, conecta y valida los gestos de camarero
/// de BB Anim Studio antes de compilar. Si no pasan la validación, la build se detiene.</summary>
public sealed class BistroBuilderBBASWaiterGesturesBuildStep : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
    {
        try { BistroBuilderBBASWaiterGesturesInstaller.EnsureForBuild(); }
        catch (Exception error) { throw new UnityEditor.Build.BuildFailedException("Gestos de camarero BB Anim Studio: " + error.Message); }
    }
}
