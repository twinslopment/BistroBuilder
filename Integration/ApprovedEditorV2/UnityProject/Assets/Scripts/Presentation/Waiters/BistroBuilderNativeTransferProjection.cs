using UnityEngine;

/// <summary>Projects a canonical item's existing visual onto native contact markers.
/// The owner must confirm custody first, then call ConfirmDestination. No domain mutations.</summary>
[DefaultExecutionOrder(23000)]
[DisallowMultipleComponent]
public sealed class BistroBuilderNativeTransferProjection : MonoBehaviour
{
    private BistroBuilderNativePosePlayer pose;
    private BistroBuilderNativeTransferCalibration calibration;
    private Transform item,tray,marker,trayMarker,source,destination,furniture;
    private Vector3 originalPosition,originalScale;
    private Quaternion originalRotation;
    private Matrix4x4 destinationMatrix;
    private bool reverse,committed;
    public bool IsActive {get;private set;}
    public bool DestinationConfirmed => committed;
    public string Error {get;private set;}=string.Empty;

    public bool TryBegin(BistroBuilderNativePosePlayer player,BistroBuilderNativeTransferCalibration data,
        Transform itemVisual,Transform trayVisual,Transform sourceSupport,Transform destinationSupport,bool reversed,out string error)
    {
        error=string.Empty;
        if(IsActive){error="A native item transfer is already active.";return false;}
        if(player==null || data==null || !data.IsValid || player.clip!=data.poses || !player.TryBind(out error))return false;
        var plateNode=player.transform.Find(data.platePath);var trayNode=player.transform.Find(data.trayPath);
        if(plateNode==null || trayNode==null || itemVisual==null || trayVisual==null || sourceSupport==null || destinationSupport==null)
        {error="The calibrated item, supports or contact markers are missing.";return false;}
        if(!Matches(itemVisual,data.plateMesh,data.plateScale,data.tolerance) || !Matches(trayVisual,data.trayMesh,data.trayScale,data.tolerance))
        {error="Recalibrate the grip for this dish or tray geometry and scale.";return false;}
        if(Vector3.Distance(itemVisual.position,plateNode.position)>data.tolerance || Quaternion.Angle(itemVisual.rotation,plateNode.rotation)>.2f)
        {error="The item is outside the reviewed source slot.";return false;}
        pose=player;calibration=data;item=itemVisual;tray=trayVisual;marker=plateNode;trayMarker=trayNode;
        source=sourceSupport;destination=destinationSupport;reverse=reversed;committed=false;
        originalPosition=item.localPosition;originalRotation=item.localRotation;originalScale=item.localScale;
        furniture=reverse?source:destination;
        destinationMatrix=furniture.localToWorldMatrix;Error=string.Empty;IsActive=true;return true;
    }
    private static bool Matches(Transform target,Mesh mesh,Vector3 scale,float tolerance)
    {
        var filter=target.GetComponent<MeshFilter>();
        return filter!=null && filter.sharedMesh==mesh && (target.lossyScale-scale).magnitude<=tolerance;
    }
    private void LateUpdate(){ApplyNow();}
    public bool ApplyNow()
    {
        if(!IsActive)return false;
        if(item==null || tray==null || marker==null || source==null || destination==null)
        {Error="A transfer support was removed.";Cancel();return false;}
        if(!SameMatrix(furniture.localToWorldMatrix,destinationMatrix))
        {Error="The destination moved during a contact transfer.";Cancel();return false;}
        tray.SetPositionAndRotation(trayMarker.position,trayMarker.rotation);
        if(!committed)
        {
            if(pose.normalizedTime>=calibration.LiftTime(reverse) && item.parent==source)
                item.SetParent(marker,true);
            item.SetPositionAndRotation(marker.position,marker.rotation);
        }
        return true;
    }
    public bool ConfirmDestination()
    {
        if(!IsActive)return false;
        if(committed)return true;
        if(pose.normalizedTime+1e-5f<calibration.PlacementTime(reverse))return false;
        if(!ApplyNow())return false;
        item.SetParent(destination,true);committed=true;return true;
    }
    public void Finish(){if(!committed)Cancel();else IsActive=false;}
    public void Cancel()
    {
        if(IsActive && !committed && item!=null && source!=null)
        {
            item.SetParent(source,false);item.SetLocalPositionAndRotation(originalPosition,originalRotation);item.localScale=originalScale;
        }
        IsActive=false;
    }
    private void OnDisable(){Cancel();}
    private static bool SameMatrix(Matrix4x4 a,Matrix4x4 b)
    {for(int i=0;i<16;i++)if(Mathf.Abs(a[i]-b[i])>1e-5f)return false;return true;}
}
