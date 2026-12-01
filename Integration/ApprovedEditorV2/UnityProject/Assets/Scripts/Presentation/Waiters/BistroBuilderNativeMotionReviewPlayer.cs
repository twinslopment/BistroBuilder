using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Isolated review playback. Does not own orders, reservations or dish custody.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(24000)]
public sealed class BistroBuilderNativeMotionReviewPlayer : MonoBehaviour
{
    public Animator animator;
    public AnimationClip serve;
    public AnimationClip clear;
    public BistroBuilderNativePosePlayer nativePose;
    public BistroBuilderMotionRecipePlayerV1 recipePlayer;
    public BistroBuilderMotionRecipe serveRecipe,clearRecipe;
    public BistroBuilderNativeTransferCalibration transferCalibration;
    public Transform projectedPlate,projectedTray,tableSupport;
    public BistroBuilderNativeTransferProjection transferProjection;
    [Min(.1f)] public float speed = 1f;
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable serving, clearing;
    private double elapsed;
    private bool recipeServing;
    private float recipeDuration;
    private void OnEnable()
    {
        if (animator == null || serve == null || clear == null) return;
        if(recipePlayer!=null && serveRecipe!=null && clearRecipe!=null)
        {elapsed=0;recipeServing=true;StartRecipe();return;}
        graph = PlayableGraph.Create("Waiter native contact review");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 2);
        serving = AnimationClipPlayable.Create(graph, serve);
        clearing = AnimationClipPlayable.Create(graph, clear);
        serving.SetApplyFootIK(false); clearing.SetApplyFootIK(false);
        serving.SetApplyPlayableIK(false); clearing.SetApplyPlayableIK(false);
        serving.SetSpeed(0); clearing.SetSpeed(0);
        graph.Connect(serving, 0, mixer, 0); graph.Connect(clearing, 0, mixer, 1);
        AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(mixer);
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        elapsed = 0; graph.Play(); Sample();
    }
    private void Update()
    {
        if(recipePlayer!=null && serveRecipe!=null && clearRecipe!=null)
        {
            elapsed+=Time.deltaTime;
            if(elapsed>=recipeDuration+.3)
            {elapsed=0;recipeServing=!recipeServing;StartRecipe();}
        }
        else if (graph.IsValid()) { elapsed += Time.deltaTime * speed; Sample(); }
    }
    private void StartRecipe()
    {
        transferProjection?.Finish();
        var recipe=recipeServing?serveRecipe:clearRecipe;
        if(!recipePlayer.TryPlay(recipe,recipe.Variants[0],speed,out recipeDuration))return;
        if(transferCalibration==null || nativePose==null)return;
        nativePose.ApplyNow();
        BeginProjection(!recipeServing);
    }
    public bool BeginProjection(bool reversed)
    {
        if(transferCalibration==null || transferProjection==null)return true;
        transferProjection.Finish();
        return transferProjection.TryBegin(nativePose,transferCalibration,projectedPlate,projectedTray,
            reversed?tableSupport:projectedTray,reversed?projectedTray:tableSupport,reversed,out _);
    }
    // Review-only owner: production must call ConfirmDestination after its existing
    // authoritative callback. This demo has no orders, customers or custody grants.
    private void LateUpdate(){ApplyProjection();}
    public void ApplyProjection()
    {
        if(transferProjection==null || !transferProjection.IsActive)return;
        transferProjection.ApplyNow();
        if(nativePose.normalizedTime>=transferCalibration.PlacementTime(nativePose.reverse))
            transferProjection.ConfirmDestination();
    }
    private void Sample()
    {
        const double hold = .3;
        double duration = serve.length + clear.length + 2 * hold;
        double time = elapsed % duration;
        bool first = time < serve.length + hold;
        mixer.SetInputWeight(0, first ? 1 : 0); mixer.SetInputWeight(1, first ? 0 : 1);
        serving.SetTime(System.Math.Min(time, serve.length));
        clearing.SetTime(System.Math.Max(0, System.Math.Min(time - serve.length - hold, clear.length)));
        graph.Evaluate(0f);
        if(nativePose!=null)nativePose.SetNormalizedTime(first?(float)System.Math.Min(time/serve.length,1):(float)System.Math.Max(0,System.Math.Min((time-serve.length-hold)/clear.length,1)),!first);
    }
    private void OnDisable() { transferProjection?.Cancel(); if (graph.IsValid()) graph.Destroy(); if(recipePlayer!=null)recipePlayer.Stop(); }
}

