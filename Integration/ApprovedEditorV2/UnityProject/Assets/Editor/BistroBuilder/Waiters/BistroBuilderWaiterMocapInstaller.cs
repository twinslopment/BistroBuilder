using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Captura de movimiento de Mixamo (Assets/Art/Characters/MixamoMotion) como base del cuerpo de los camareros:
/// estar de pie, andar y el acompañamiento del tronco al alargar el brazo. Idempotente.</summary>
public static class BistroBuilderWaiterMocapInstaller
{
    public const string Source = "Assets/Art/Characters/MixamoMotion";
    private const string Data = "Assets/Resources/BistroBuilder/WaiterService/WaiterMocap.json";

    public static void EnsureForBuild()
    {
        if (!Directory.Exists(Source)) return;
        AnimationClip idle = Import("Idle", true), walk = ShorterStride(Import("Walking", true)), reach = Import("ReachingOut", false);
        AnimationClip start = File.Exists(Source + "/StartWalking.fbx") ? Import("StartWalking", false, true) : null;
        var file = new BistroBuilderWaiterMocap.File();
        foreach (string path in BistroBuilderBBASWaiterGesturesInstaller.ServiceProfiles)
        {
            var profile = AssetDatabase.LoadAssetAtPath<BistroBuilderWaiterServiceProfile>(path);
            if (profile == null || profile.characterPrefab == null || !(profile.controller is AnimatorController controller)) continue;
            var actor = (GameObject)UnityEngine.Object.Instantiate(profile.characterPrefab, Vector3.zero, Quaternion.identity);
            try
            {
                var animator = actor.GetComponentInChildren<Animator>();
                string character = animator.avatar.name.IndexOf("Waitress", StringComparison.OrdinalIgnoreCase) >= 0 ? "waitress" : "waiter";
                float speed = StrideSpeed(animator, walk);
                if (Mathf.Abs(profile.walkClipSpeed - speed) > .001f) { profile.walkClipSpeed = speed; EditorUtility.SetDirty(profile); }
                Vector3 join = start != null ? MatchStart(animator, start, walk) : Vector3.zero;   // desde, hasta, fase del andar
                Rebuild(controller, idle, walk, start, join);
                file.arms.Add(MeasureArms(animator, idle, walk, character));
                file.takes.Add(Bake(animator, idle, character, "Idle"));
                file.takes.Add(Bake(animator, reach, character, "ReachingOut"));
                Debug.Log("WAITER_MOCAP|" + character + "|paso del clip=" + speed.ToString("0.00") + " m/s|andar=" + profile.walkSpeed.ToString("0.00") + " m/s");
            }
            finally { UnityEngine.Object.DestroyImmediate(actor); }
        }
        string json = JsonUtility.ToJson(file);
        if (!File.Exists(Data) || File.ReadAllText(Data) != json) { File.WriteAllText(Data, json); AssetDatabase.ImportAsset(Data); }
        AssetDatabase.SaveAssets();
        Debug.Log("WAITER_MOCAP|PASS|tomas=" + file.takes.Count);
    }

    /// <summary>Del arranque grabado: cuándo empieza a moverse y en qué instante encaja con el ciclo de andar (misma postura y velocidad de pies).</summary>
    private static Vector3 MatchStart(Animator animator, AnimationClip start, AnimationClip walk)
    {
        Vector3[] Feet(AnimationClip clip, float t)
        {
            Vector3[] At(float x)
            {
                clip.SampleAnimation(animator.gameObject, Mathf.Repeat(x, clip.length)); Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position; hips.y = animator.transform.position.y;
                return new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot).position - hips, animator.GetBoneTransform(HumanBodyBones.RightFoot).position - hips };
            }
            var a = At(t); var b = At(t + .034f); return new[] { a[0], a[1], (b[0] - a[0]) / .034f, (b[1] - a[1]) / .034f };
        }
        float from = 0f;
        for (float t = 0f; t < start.length * .6f; t += .034f) { var f = Feet(start, t); if (Mathf.Max(f[2].magnitude, f[3].magnitude) > .30f) { from = Mathf.Max(0f, t - .07f); break; } }
        float best = float.PositiveInfinity, to = from + .8f, phase = 0f; var cycle = new List<Vector3[]>(); const int n = 48; for (int i = 0; i < n; i++) cycle.Add(Feet(walk, walk.length * i / n));
        for (float t = from + .55f; t < Mathf.Min(start.length - .1f, from + 1.25f); t += .034f)
        {
            var f = Feet(start, t);
            for (int i = 0; i < n; i++) { float cost = 0f; for (int k = 0; k < 4; k++) cost += (f[k] - cycle[i][k]).magnitude * (k < 2 ? 1f : .10f); if (cost < best) { best = cost; to = t; phase = i / (float)n; } }
        }
        Debug.Log("WAITER_MOCAP|arranque|desde " + from.ToString("0.00") + " s hasta " + to.ToString("0.00") + " s|fase " + phase.ToString("0.00") + "|diferencia " + best.ToString("0.000"));
        return new Vector3(from / start.length, to / start.length, phase);
    }

    private static AnimationClip Import(string name, bool loop, bool travels = false)
    {
        string path = Source + "/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer.animationType != ModelImporterAnimationType.Human || importer.clipAnimations.Length == 0)
        {
            importer.animationType = ModelImporterAnimationType.Human; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = true;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = "Mocap_" + name; clip.loopTime = loop; clip.loopPose = loop;
                clip.lockRootRotation = true; clip.lockRootPositionXZ = !travels; clip.lockRootHeightY = true;
                clip.keepOriginalOrientation = true; clip.keepOriginalPositionXZ = true; clip.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips; importer.SaveAndReimport();
        }
        var result = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__", StringComparison.Ordinal));
        if (result == null || !result.isHumanMotion) throw new InvalidOperationException("La captura " + path + " no se ha importado como Humanoid.");
        return result;
    }

    // El andar grabado da zancadas de 1,76 m/s, largas para servir entre mesas: se acorta el paso (cadera) y se conserva todo lo
    // demás: balanceo, brazos, tronco y ritmo.
    private const float Stride = .74f;
    private static AnimationClip ShorterStride(AnimationClip source)
    {
        const string path = BistroBuilderWaiterServiceInstaller.Root + "/MocapWalkWaiter.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool created = clip == null; if (created) clip = new AnimationClip();
        clip.ClearCurves(); clip.frameRate = source.frameRate;
        foreach (var binding in AnimationUtility.GetCurveBindings(source))
        {
            var curve = AnimationUtility.GetEditorCurve(source, binding);
            float keep = binding.propertyName.Contains("Upper Leg Front-Back") ? Stride : binding.propertyName.Contains("Foot Up-Down") ? .82f :
                binding.propertyName == "RootT.y" ? .65f : 1f;
            if (keep < 1f && curve.length > 1)
            {
                var keys = curve.keys; float mean = keys.Average(k => k.value);
                for (int i = 0; i < keys.Length; i++) { keys[i].value = mean + (keys[i].value - mean) * keep; keys[i].inTangent *= keep; keys[i].outTangent *= keep; }
                curve.keys = keys;
            }
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }
        AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(source));
        if (created) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
        return clip;
    }

    // Velocidad a la que hay que avanzar para que el pie de apoyo no patine.
    private static float StrideSpeed(Animator animator, AnimationClip walk)
    {
        const int n = 120; var speeds = new List<float>(); float dt = walk.length / n;
        foreach (var id in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
        {
            var p = new List<Vector3>();
            for (int i = 0; i <= n; i++) { walk.SampleAnimation(animator.gameObject, dt * i); p.Add(animator.GetBoneTransform(id).position); }
            float floor = p.Min(v => v.y);
            for (int i = 1; i <= n; i++) if (p[i].y < floor + .012f && p[i - 1].y < floor + .012f) speeds.Add(-(p[i].z - p[i - 1].z) / dt);
        }
        speeds = speeds.Where(v => v > .2f && v < 3f).OrderBy(v => v).ToList();
        return speeds.Count > 5 ? speeds[speeds.Count / 2] : 1.4f;
    }

    private static BistroBuilderWaiterMocap.Arms MeasureArms(Animator animator, AnimationClip idle, AnimationClip walk, string character)
    {
        Transform B(HumanBodyBones id) => animator.GetBoneTransform(id);
        float Upper(bool right)
        {
            // Plano de flexión del codo al andar: el antebrazo tiene que ir hacia delante (y un poco hacia dentro).
            Vector3 inward = right ? Vector3.left : Vector3.right; float sin = 0f, cos = 0f;
            for (int i = 0; i < 60; i++)
            {
                walk.SampleAnimation(animator.gameObject, walk.length * i / 60f);
                Vector3 s = B(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm).position, e = B(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm).position, h = B(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position;
                Vector3 axis = (e - s).normalized, bend = Vector3.ProjectOnPlane((h - e).normalized, axis);
                float angle = Vector3.SignedAngle(bend, Vector3.ProjectOnPlane(Vector3.forward + inward * .10f, axis), axis) * Mathf.Deg2Rad;
                sin += Mathf.Sin(angle) * bend.sqrMagnitude; cos += Mathf.Cos(angle) * bend.sqrMagnitude;   // pesan más los fotogramas con el codo doblado
            }
            return Mathf.Atan2(sin, cos) * Mathf.Rad2Deg;
        }
        float Hand(bool right, float upper)
        {
            // Sin huesos de dedos no hay con qué medir la palma: se deja la mano como viene.
            if (B(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal) == null || B(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal) == null) return 0f;
            Vector3 inward = right ? Vector3.left : Vector3.right; float sin = 0f, cos = 0f;
            for (int i = 0; i < 40; i++)
            {
                idle.SampleAnimation(animator.gameObject, idle.length * i / 40f);
                BistroBuilderWaiterMocap.Fix(animator, right, upper, 0f);
                Vector3 e = B(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm).position, h = B(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand).position, axis = (h - e).normalized;
                Vector3 toIndex = B(right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal).position - B(right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal).position;
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(toIndex, axis), Vector3.ProjectOnPlane(Vector3.forward + inward * .12f, axis), axis) * Mathf.Deg2Rad;
                sin += Mathf.Sin(angle); cos += Mathf.Cos(angle);
            }
            return Mathf.Atan2(sin, cos) * Mathf.Rad2Deg;
        }
        var arms = new BistroBuilderWaiterMocap.Arms { character = character, leftUpper = Upper(false), rightUpper = Upper(true) };
        arms.leftHand = Hand(false, arms.leftUpper); arms.rightHand = Hand(true, arms.rightUpper);
        Debug.Log("WAITER_MOCAP|" + character + "|brazos: izq " + arms.leftUpper.ToString("0") + "/" + arms.leftHand.ToString("0") + " der " + arms.rightUpper.ToString("0") + "/" + arms.rightHand.ToString("0"));
        return arms;
    }

    private static BistroBuilderWaiterMocap.Take Bake(Animator animator, AnimationClip clip, string character, string name)
    {
        int n = Mathf.RoundToInt(clip.length * 15f) + 1;
        var take = new BistroBuilderWaiterMocap.Take { character = character, name = name, length = clip.length, frames = n };
        var ids = BistroBuilderWaiterMocap.Bones; var rest = new Quaternion[ids.Length]; Vector3 restHips = Vector3.zero;
        for (int f = 0; f < n; f++)
        {
            clip.SampleAnimation(animator.gameObject, clip.length * f / (n - 1f));
            for (int i = 0; i < ids.Length; i++)
            {
                var bone = animator.GetBoneTransform(ids[i]); Quaternion q = bone != null ? bone.localRotation : Quaternion.identity;
                if (f == 0) rest[i] = q;
                take.rotations.Add(Quaternion.Inverse(rest[i]) * q);
            }
            Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            if (f == 0) restHips = hips;
            take.hips.Add(hips - restHips);
        }
        return take;
    }

    // Dos estados en vez de una mezcla: mezclando de pie (8 s) y andar (0,9 s) el paso se alargaba y los pies patinaban al arrancar y frenar.
    private static void Rebuild(AnimatorController controller, AnimationClip idle, AnimationClip walk, AnimationClip start, Vector3 join)
    {
        if (!controller.parameters.Any(p => p.name == "WalkRate"))
            controller.AddParameter(new AnimatorControllerParameter { name = "WalkRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
        var machine = controller.layers[0].stateMachine;
        var states = machine.states.Select(s => s.state).ToList();
        var idleState = states.FirstOrDefault(s => s.name == "MocapIdle"); var walkState = states.FirstOrDefault(s => s.name == "MocapWalk");
        var startState = states.FirstOrDefault(s => s.name == "MocapStart");
        if (idleState != null && walkState != null && idleState.motion == idle && walkState.motion == walk && (start == null || startState != null && startState.motion == start)) return;
        foreach (var state in states) machine.RemoveState(state);
        idleState = machine.AddState("MocapIdle"); idleState.motion = idle; idleState.iKOnFeet = false;
        walkState = machine.AddState("MocapWalk"); walkState.motion = walk; walkState.iKOnFeet = false;
        walkState.speedParameterActive = true; walkState.speedParameter = "WalkRate";
        machine.defaultState = idleState;
        void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float speed, float seconds)
        {
            var t = from.AddTransition(to); t.hasExitTime = false; t.hasFixedDuration = true; t.duration = seconds;
            t.interruptionSource = TransitionInterruptionSource.Destination; t.AddCondition(mode, speed, "Speed");
        }
        if (start != null)
        {
            startState = machine.AddState("MocapStart"); startState.motion = start; startState.iKOnFeet = false; startState.speedParameterActive = true; startState.speedParameter = "WalkRate";
            var go = idleState.AddTransition(startState); go.hasExitTime = false; go.hasFixedDuration = true; go.duration = .14f; go.offset = join.x; go.AddCondition(AnimatorConditionMode.Greater, .16f, "Speed"); go.interruptionSource = TransitionInterruptionSource.Destination;
            var on = startState.AddTransition(walkState); on.hasExitTime = true; on.exitTime = join.y; on.hasFixedDuration = true; on.duration = .16f; on.offset = join.z;
            Link(startState, idleState, AnimatorConditionMode.Less, .12f, .25f);
        }
        else Link(idleState, walkState, AnimatorConditionMode.Greater, .16f, .20f);
        Link(walkState, idleState, AnimatorConditionMode.Less, .12f, .28f);
        // La mano derecha relajada sale también de la captura.
        var layers = controller.layers;
        for (int i = 1; i < layers.Length; i++)
            if (layers[i].name == "RelaxedRightFingers") foreach (var s in layers[i].stateMachine.states) s.state.motion = idle;
        EditorUtility.SetDirty(controller);
    }
}
