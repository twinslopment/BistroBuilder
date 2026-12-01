using UnityEngine;

/// <summary>Preserves an authored native pose after Humanoid's reduced joint representation.
/// This component owns presentation only. The service flow supplies time and custody.</summary>
[DefaultExecutionOrder(22000)]
[DisallowMultipleComponent]
public sealed class BistroBuilderNativePosePlayer : MonoBehaviour
{
    public BistroBuilderNativePoseClip clip;
    [Range(0,1)] public float normalizedTime;
    [Range(0,1)] public float weight=1;
    public bool reverse;
    private BistroBuilderNativePoseClip boundClip;
    private Transform[] nodes;
    public void Bind()
    {
        if(!TryBind(out string error))throw new System.InvalidOperationException(error);
    }
    public bool TryBind(out string error)
    {
        error=string.Empty;nodes=null;boundClip=null;
        if(clip==null || !clip.IsValid){error="Native pose data is invalid.";return false;}
        bool matchingMesh=false;
        foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))if(skin.sharedMesh==clip.sourceMesh)matchingMesh=true;
        if(!matchingMesh){error="Native poses belong to another mesh. Recalibrate and rebuild this character.";return false;}
        var resolved=new Transform[clip.paths.Length];
        for(int i=0;i<resolved.Length;i++)
        {
            resolved[i]=transform.Find(clip.paths[i]);
            if(resolved[i]==null){error="Native pose path missing: "+clip.paths[i];return false;}
        }
        nodes=resolved;boundClip=clip;return true;
    }
    public void SetNormalizedTime(float time,bool reversed=false){normalizedTime=Mathf.Clamp01(time);reverse=reversed;}
    private void LateUpdate(){ApplyNow();}
    public void ApplyNow()
    {
        if(clip==null || !clip.IsValid || weight<=0)return;
        if(nodes==null || boundClip!=clip)Bind();
        float t=(reverse?1-normalizedTime:normalizedTime)*(clip.frameCount-1);
        int a=Mathf.FloorToInt(t),b=Mathf.Min(a+1,clip.frameCount-1);float alpha=t-a;
        int count=nodes.Length;
        for(int i=0;i<count;i++)
        {
            int first=a*count+i,last=b*count+i;var node=nodes[i];
            Vector3 p=Vector3.LerpUnclamped(clip.positions[first],clip.positions[last],alpha);
            Quaternion q=Quaternion.SlerpUnclamped(clip.rotations[first],clip.rotations[last],alpha);
            Vector3 s=Vector3.LerpUnclamped(clip.scales[first],clip.scales[last],alpha);
            node.localPosition=Vector3.LerpUnclamped(node.localPosition,p,weight);
            node.localRotation=Quaternion.SlerpUnclamped(node.localRotation,q,weight);
            node.localScale=Vector3.LerpUnclamped(node.localScale,s,weight);
        }
    }
}

