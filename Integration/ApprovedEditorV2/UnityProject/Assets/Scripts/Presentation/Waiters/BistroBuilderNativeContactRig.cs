using UnityEngine;

/// <summary>Bounded presentation IK after native FK. Keeps soles planted between pose keys.
/// It never translates the actor root, stretches bones or changes custody.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(22500)]
public sealed class BistroBuilderNativeContactRig : MonoBehaviour
{
    public BistroBuilderNativePosePlayer player;
    public BistroBuilderNativeContactClip[] clips;
    public string Error {get;private set;}=string.Empty;
    public float PelvisDrop {get;private set;}
    sealed class Chain {public Transform upper,middle,end;}
    BistroBuilderNativeContactClip bound;
    Transform hips;
    Chain[] feet,hands;
    Vector3[] targets,handPositions;
    Quaternion[] rotations,handRotations;
    void LateUpdate(){ApplyNow();}
    public bool ApplyNow()
    {
        Error=string.Empty;PelvisDrop=0;
        if(player==null || player.weight<=0)return true;
        BistroBuilderNativeContactClip selected=null;
        if(clips!=null)foreach(var candidate in clips)if(candidate!=null && candidate.pose==player.clip){selected=candidate;break;}
        if(selected==null)return true;
        if(bound!=selected && !Bind(selected))return false;
        float frame=(player.reverse?1-player.normalizedTime:player.normalizedTime)*(selected.pose.frameCount-1);
        int a=Mathf.FloorToInt(frame),b=Mathf.Min(a+1,selected.pose.frameCount-1);float alpha=frame-a;
        float drop=0;
        for(int i=0;i<feet.Length;i++)
        {
            var data=selected.feet[i];
            targets[i]=Vector3.Lerp(feet[i].end.position,transform.TransformPoint(Vector3.Lerp(data.positions[a],data.positions[b],alpha)),player.weight);
            rotations[i]=Quaternion.Slerp(feet[i].end.rotation,transform.rotation*Quaternion.Slerp(data.rotations[a],data.rotations[b],alpha),player.weight);
            float length=(feet[i].middle.position-feet[i].upper.position).magnitude+(feet[i].end.position-feet[i].middle.position).magnitude;
            Vector3 delta=targets[i]-feet[i].upper.position;
            float horizontal=delta.x*delta.x+delta.z*delta.z,maximum=length*.9995f;
            if(horizontal>=maximum*maximum)return Fail("The foot target is outside the calibrated leg reach.");
            float highest=targets[i].y+Mathf.Sqrt(maximum*maximum-horizontal);
            drop=Mathf.Max(drop,feet[i].upper.position.y-highest);
        }
        if(drop>selected.maximumPelvisDrop)return Fail("The foot target requires an unreviewed pelvis correction.");
        bool authoredHands=false;
        for(int i=0;i<hands.Length;i++)
        {
            var data=selected.hands[i];
            bool authored=data.positions!=null && data.rotations!=null && data.positions.Length==selected.pose.frameCount && data.rotations.Length==selected.pose.frameCount;
            authoredHands|=authored;
            handPositions[i]=authored?transform.TransformPoint(Vector3.Lerp(data.positions[a],data.positions[b],alpha)):hands[i].end.position;
            handRotations[i]=authored?transform.rotation*Quaternion.Slerp(data.rotations[a],data.rotations[b],alpha):hands[i].end.rotation;
        }
        if(drop>0){PelvisDrop=drop+.00001f;hips.position-=Vector3.up*PelvisDrop;}
        for(int i=0;i<feet.Length;i++)if(!Solve(feet[i],targets[i],rotations[i]))return false;
        if(drop>0 || authoredHands)for(int i=0;i<hands.Length;i++)if(!Solve(hands[i],handPositions[i],handRotations[i]))return false;
        return true;
    }
    bool Bind(BistroBuilderNativeContactClip data)
    {
        bound=null;
        if(data.pose==null || !data.pose.IsValid || data.feet==null || data.feet.Length!=2)return Fail("Native contact data is invalid.");
        hips=transform.Find(data.hipsPath);feet=Resolve(data.feet);hands=Resolve(data.hands);
        if(hips==null || feet==null || hands==null)return Fail("Native contact hierarchy is missing.");
        foreach(var foot in data.feet)if(foot.positions==null || foot.rotations==null || foot.positions.Length!=data.pose.frameCount || foot.rotations.Length!=data.pose.frameCount)return Fail("Native foot sample counts differ from the pose.");
        targets=new Vector3[feet.Length];rotations=new Quaternion[feet.Length];handPositions=new Vector3[hands.Length];handRotations=new Quaternion[hands.Length];bound=data;return true;
    }
    Chain[] Resolve(BistroBuilderNativeContactChain[] definitions)
    {
        if(definitions==null)return new Chain[0];var result=new Chain[definitions.Length];
        for(int i=0;i<result.Length;i++)
        {
            var d=definitions[i];var c=new Chain{upper=transform.Find(d.upperPath),middle=transform.Find(d.middlePath),end=transform.Find(d.endPath)};
            if(c.upper==null || c.middle==null || c.end==null || c.middle.parent!=c.upper || c.end.parent!=c.middle)return null;result[i]=c;
        }
        return result;
    }
    bool Solve(Chain chain,Vector3 target,Quaternion rotation)
    {
        Vector3 hip=chain.upper.position,knee=chain.middle.position,ankle=chain.end.position;
        float a=(knee-hip).magnitude,b=(ankle-knee).magnitude,d=(target-hip).magnitude;
        if(d<.0001f || d>a+b+.00002f || d<Mathf.Abs(a-b)+.00001f)return Fail("A native contact cannot be reached without stretching.");
        Vector3 axis=(target-hip)/d,pole=knee-hip;pole-=axis*Vector3.Dot(pole,axis);
        if(pole.sqrMagnitude<1e-10f){pole=transform.forward-axis*Vector3.Dot(transform.forward,axis);}
        pole.Normalize();float along=(a*a-b*b+d*d)/(2*d),height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        Vector3 desiredKnee=hip+axis*along+pole*height;
        chain.upper.rotation=Quaternion.FromToRotation(knee-hip,desiredKnee-hip)*chain.upper.rotation;
        chain.middle.rotation=Quaternion.FromToRotation(chain.end.position-chain.middle.position,target-chain.middle.position)*chain.middle.rotation;
        chain.end.rotation=rotation;return true;
    }
    bool Fail(string error){Error=error;return false;}
}
