using UnityEngine;

/// <summary>Calibration for one reviewed character, dish and furniture envelope.
/// Resolves existing furniture data and proposes a pose to Navigation; never moves an actor.</summary>
[CreateAssetMenu(menuName="Bistro Builder/Waiters/Native Transfer Calibration")]
public sealed class BistroBuilderNativeTransferCalibration : ScriptableObject
{
    public BistroBuilderNativePoseClip poses;
    public Mesh plateMesh, trayMesh;
    public Vector3 plateScale=Vector3.one, trayScale=Vector3.one;
    public string platePath="NativePlate", trayPath="NativeTray";
    public Vector3 placementInActor;
    public Vector3 tableCenterInActor=new Vector3(.2f,.375f,.72f);
    public Vector3 tableSize=new Vector3(1.2f,.75f,.72f);
    public float tableHeight=.75f;
    public int gripFrame=44, liftFrame=52, placeFrame=128;
    [Min(.0001f)] public float tolerance=.002f;
    public bool IsValid => poses!=null && poses.IsValid && plateMesh!=null && trayMesh!=null &&
        gripFrame>=1 && liftFrame>=gripFrame && placeFrame>liftFrame && placeFrame<=poses.frameCount && tolerance>0;
    public float PlacementTime(bool reverse) => (reverse?poses.frameCount-liftFrame:placeFrame-1)/(float)(poses.frameCount-1);
    public float LiftTime(bool reverse) => (reverse?poses.frameCount-placeFrame:liftFrame-1)/(float)(poses.frameCount-1);

    public bool TryResolveApproach(GameObject target, Vector3 placement, float floorY, Quaternion heading,
        out Pose approach, out string error)
    {
        approach=default;error=string.Empty;
        if(!IsValid){error="Native transfer data or phase markers are invalid.";return false;}
        var subject=target!=null?target.GetComponent<BistroBuilderSpatialSubject>():null;
        if(subject==null || subject.Contract==null || !subject.Contract.HasTrait("service.table"))
        {error="The existing BBSIS table subject is required.";return false;}
        if(!BistroBuilderWaiterServiceProps.TryResolveSurface(target,out var surface))
        {error="The configured furniture Transfer surface is missing.";return false;}
        if(Vector3.Dot(surface.up,Vector3.up)<.9999f || Mathf.Abs(surface.position.y-floorY-tableHeight)>tolerance)
        {error="This surface needs a motion calibrated for its height or tilt.";return false;}
        var forward=Vector3.ProjectOnPlane(heading*Vector3.forward,Vector3.up);
        if(forward.sqrMagnitude<.99f){error="A level navigation heading is required.";return false;}
        Quaternion rotation=Quaternion.LookRotation(forward.normalized,Vector3.up);
        placement.y=surface.position.y+placementInActor.y-tableHeight;
        Vector3 position=placement-rotation*placementInActor;
        if(Mathf.Abs(position.y-floorY)>tolerance){error="The proposed contact would move the feet off the floor.";return false;}
        position.y=floorY;
        // Compare the real renderer's local bounds through all eight corners. A world AABB
        // cannot validate a rotated table. Unsupported envelopes request another take.
        var renderer=target.GetComponent<Renderer>();
        if(renderer==null){error="The furniture's physical render envelope is unavailable.";return false;}
        Bounds local=renderer.localBounds;
        Bounds relative=new Bounds();bool first=true;
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
        {
            Vector3 corner=local.center+Vector3.Scale(local.extents,new Vector3(x,y,z));
            Vector3 point=Quaternion.Inverse(rotation)*(renderer.transform.TransformPoint(corner)-position);
            if(first){relative=new Bounds(point,Vector3.zero);first=false;}else relative.Encapsulate(point);
        }
        if((relative.center-tableCenterInActor).magnitude>tolerance || (relative.size-tableSize).magnitude>tolerance)
        {error="This placement or furniture envelope needs another reviewed contact take.";return false;}
        approach=new Pose(position,rotation);return true;
    }
}
