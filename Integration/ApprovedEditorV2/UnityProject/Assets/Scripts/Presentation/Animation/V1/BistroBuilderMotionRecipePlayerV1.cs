using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Animations.Rigging;

[DisallowMultipleComponent]
public sealed class BistroBuilderMotionRecipePlayerV1 : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private BistroBuilderCharacterAnimationDriver legacyDriver;
    [SerializeField, Min(0f)] private float defaultBlendSeconds = 0.12f;

    private PlayableGraph graph;
    private bool graphActive;
    private RigBuilder externalRig;
    private AnimationLayerMixerPlayable serviceMixer;
    private float blendStartedAt;
    private float blendDuration;
    private AnimationClipPlayable activeClip;
    private BistroBuilderNativePosePlayer nativePosePlayer;
    private bool reverseNativePose;
    private float nativeClipLength;

    public Animator Animator => animator != null ? animator : GetComponentInChildren<Animator>(true);

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (legacyDriver == null) legacyDriver = GetComponent<BistroBuilderCharacterAnimationDriver>();
    }

    private void OnDisable() => Stop();
    private void OnDestroy() => Stop();

    public bool TryPlay(BistroBuilderMotionRecipe recipe, BistroBuilderMotionRecipeVariant variant, float tempo, out float duration)
    {
        duration = 0.6f;
        Stop();
        Animator targetAnimator = Animator;
        if (variant == null || targetAnimator == null) return false;
        if(variant.NativePoseClip!=null && (recipe==null || recipe.BodyMode!=BistroBuilderAnimationBodyMode.FullBody || !variant.ValidateConfiguration(out _)))return false;
        float safeTempo = Mathf.Clamp(tempo, 0.5f, 1.5f);

        if (!string.IsNullOrWhiteSpace(variant.AnimatorStateName) && targetAnimator.runtimeAnimatorController != null)
        {
            targetAnimator.speed = safeTempo;
            targetAnimator.CrossFadeInFixedTime(
                Animator.StringToHash(variant.AnimatorStateName),
                Mathf.Max(0f, defaultBlendSeconds),
                variant.AnimatorLayer);
            duration = 0.6f / safeTempo;
            return true;
        }

        AnimationClip clip = variant.Clip;
        if (clip == null) return false;
        if(variant.NativePoseClip!=null)
        {
            nativePosePlayer=targetAnimator.GetComponent<BistroBuilderNativePosePlayer>();
            if(nativePosePlayer==null)nativePosePlayer=targetAnimator.gameObject.AddComponent<BistroBuilderNativePosePlayer>();
            nativePosePlayer.weight=0;nativePosePlayer.clip=variant.NativePoseClip;
            if(!nativePosePlayer.TryBind(out _)){nativePosePlayer=null;return false;}
            nativePosePlayer.enabled=true;reverseNativePose=variant.ReverseNativePose;nativeClipLength=clip.length;
            nativePosePlayer.SetNormalizedTime(0,reverseNativePose);nativePosePlayer.weight=1;
        }
        if (legacyDriver != null) legacyDriver.StopTransientMotion();
        duration = Mathf.Max(0.01f, clip.length) / safeTempo;
        graph = PlayableGraph.Create("BBV1_Motion_" + GetInstanceID());
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "BB V1 Motion", targetAnimator);
        AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
        activeClip=playable;
        playable.SetApplyFootIK(false);
        playable.SetSpeed(safeTempo);

        bool needsLayerMixer = recipe != null &&
            (recipe.BodyMode != BistroBuilderAnimationBodyMode.FullBody || variant.AvatarMask != null) &&
            targetAnimator.runtimeAnimatorController != null;
        if (needsLayerMixer)
        {
            AnimatorControllerPlayable baseController = AnimatorControllerPlayable.Create(graph, targetAnimator.runtimeAnimatorController);
            AnimationLayerMixerPlayable mixer = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(baseController, 0, mixer, 0);
            graph.Connect(playable, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 1f);
            serviceMixer = mixer;
            blendStartedAt = Time.time;
            blendDuration = duration;
            if (variant.AvatarMask != null) mixer.SetLayerMaskFromAvatarMask(1, variant.AvatarMask);
            mixer.SetLayerAdditive(1, recipe.BodyMode == BistroBuilderAnimationBodyMode.Additive);
            output.SetSourcePlayable(mixer);
        }
        else
        {
            output.SetSourcePlayable(playable);
        }

        externalRig = targetAnimator.GetComponent<RigBuilder>();
        if (externalRig != null && externalRig.isActiveAndEnabled) externalRig.Build(graph);
        graph.Play();
        graphActive = true;
        return true;
    }

    public void Stop()
    {
        if(nativePosePlayer!=null)nativePosePlayer.weight=0;
        nativePosePlayer=null;activeClip=default;
        if (graphActive && graph.IsValid()) graph.Destroy();
        graphActive = false;
        serviceMixer = default;
        if (externalRig != null && externalRig.isActiveAndEnabled) externalRig.Build();
        externalRig = null;
        Animator targetAnimator = Animator;
        if (targetAnimator != null) targetAnimator.speed = 1f;
    }

    private void Update()
    {
        if (graphActive && externalRig != null) externalRig.SyncLayers();
        if (graphActive && serviceMixer.IsValid() && defaultBlendSeconds > 0f)
        {
            float elapsed = Time.time - blendStartedAt;
            float weight = Mathf.Clamp01(Mathf.Min(elapsed, blendDuration - elapsed) / defaultBlendSeconds);
            serviceMixer.SetInputWeight(1, Mathf.SmoothStep(0f, 1f, weight));
        }
    }

    private void LateUpdate() => SyncNativePose();
    private void SyncNativePose()
    {
        if(graphActive && nativePosePlayer!=null && activeClip.IsValid())
            nativePosePlayer.SetNormalizedTime((float)activeClip.GetTime()/Mathf.Max(.01f,nativeClipLength),reverseNativePose);
    }

    public bool ReturnToBaselinePose()
    {
        Stop();
        if (legacyDriver == null) legacyDriver = GetComponent<BistroBuilderCharacterAnimationDriver>();
        if (Animator != null && Animator.runtimeAnimatorController != null) return true;
        return legacyDriver != null && legacyDriver.ReturnToBaselinePose();
    }

    public void ConfigureRuntime(Animator configuredAnimator, BistroBuilderCharacterAnimationDriver configuredLegacyDriver)
    {
        animator = configuredAnimator != null ? configuredAnimator : GetComponentInChildren<Animator>(true);
        legacyDriver = configuredLegacyDriver != null ? configuredLegacyDriver : GetComponent<BistroBuilderCharacterAnimationDriver>();
    }
#if UNITY_EDITOR
    public bool EvaluateForEditor(float deltaTime)
    {
        if(!graphActive || !graph.IsValid())return false;
        graph.Evaluate(deltaTime);SyncNativePose();nativePosePlayer?.ApplyNow();return true;
    }

    public void ConfigureForEditor(Animator configuredAnimator, BistroBuilderCharacterAnimationDriver configuredLegacyDriver)
    {
        animator = configuredAnimator;
        legacyDriver = configuredLegacyDriver;
    }
#endif
}
