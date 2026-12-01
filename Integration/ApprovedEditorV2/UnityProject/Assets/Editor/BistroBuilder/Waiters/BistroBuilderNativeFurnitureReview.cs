using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Exercises real furniture contracts and separately projected props, including interruption.
/// This is a review fixture, not another restaurant task/custody system.</summary>
public static class BistroBuilderNativeFurnitureReview
{
    const string Output="output/WaiterMotion_20261022";
    [Serializable] sealed class Report
    {
        public string tablePrefab="Assets/Prefabs/Restaurant/Furniture/Table_Basic.prefab";
        public string spatialContract="spatial.contract.table.table_basic_2_rectangular";
        public int approachCases,transferFrames,confirmations,foodSkinFrames;
        public bool passed;
        public float maximumProjectionErrorMm;
        public List<string> checks=new List<string>();
        public string scope="One calibrated table envelope, one plate with the project's Food visual. Review driver only; automatic restaurant flow not enabled.";
    }
    static Transform Node(GameObject actor,string name)=>actor.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    public static void ConfigureAndCheck(GameObject actor,BistroBuilderNativePosePlayer native,BistroBuilderMotionRecipePlayerV1 player,
        BistroBuilderMotionRecipe serve,BistroBuilderMotionRecipe clear,BistroBuilderNativeMotionReviewPlayer review,string folder)
    {
        var result=new Report();
        try
        {
            if(native==null)throw new Exception("The native pose player is required for furniture review.");
            native.weight=1;native.SetNormalizedTime(0);native.ApplyNow();
            var table=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(result.tablePrefab));
            table.name="Configured Table_Basic (recipe dimensions)";
            table.transform.SetPositionAndRotation(new Vector3(.2f,.375f,.72f),Quaternion.identity);
            table.transform.localScale=new Vector3(1.2f,.75f,.72f);
            var contract=Resources.Load<BistroBuilderSpatialContractDefinition>("BistroBuilder/Spatial/Contracts/BB_SpatialContract_Table_table_basic_2_rectangular");
            if(!BistroBuilderSpatialBindingUtility.BindTable(table.GetComponent<RestaurantTableSeatingConfiguration>(),contract,"review.native.table"))throw new Exception("Canonical BBSIS table binding failed.");
            BistroBuilderWaiterServiceInstaller.EnsureTransferDescriptor(table,table.GetComponent<RestaurantTable>().WaiterServicePoint);
            if(!BistroBuilderWaiterServiceProps.TryResolveSurface(table,out var surface))throw new Exception("Real prefab Transfer descriptor did not resolve.");
            var stateView=table.GetComponent<TableStateView>();if(stateView!=null)stateView.enabled=false;
            var calibration=ScriptableObject.CreateInstance<BistroBuilderNativeTransferCalibration>();
            calibration.poses=native.clip;
            var plateMarker=Node(actor,"NativePlate");var trayMarker=Node(actor,"NativeTray");
            calibration.platePath=AnimationUtility.CalculateTransformPath(plateMarker,actor.transform);
            calibration.trayPath=AnimationUtility.CalculateTransformPath(trayMarker,actor.transform);
            calibration.plateMesh=plateMarker.GetComponent<MeshFilter>().sharedMesh;calibration.trayMesh=trayMarker.GetComponent<MeshFilter>().sharedMesh;
            calibration.plateScale=plateMarker.lossyScale;calibration.trayScale=trayMarker.lossyScale;
            native.SetNormalizedTime((128f-1)/(native.clip.frameCount-1));native.ApplyNow();
            calibration.placementInActor=actor.transform.InverseTransformPoint(plateMarker.position);
            AssetDatabase.CreateAsset(calibration,folder+"/TableTransferCalibration.asset");
            var tablePosition=table.transform.position;
            foreach(float yaw in new[]{0f,37f,90f,180f})foreach(Vector3 delta in new[]{Vector3.zero,new Vector3(2.1f,0,-1.7f)})
            {
                var q=Quaternion.Euler(0,yaw,0);table.transform.SetPositionAndRotation(q*tablePosition+delta,q);
                Vector3 place=q*calibration.placementInActor+delta;
                if(!calibration.TryResolveApproach(table,place,0,q,out var pose,out string error))throw new Exception(error);
                if(Vector3.Distance(pose.position,delta)>.002f || Quaternion.Angle(pose.rotation,q)>.01f)throw new Exception("Rotated/translated furniture alignment failed.");
                result.approachCases++;
            }
            table.transform.SetPositionAndRotation(tablePosition,Quaternion.identity);
            Vector3 requested=calibration.placementInActor;
            table.transform.position+=Vector3.up*.10f;
            Require(!calibration.TryResolveApproach(table,requested,0,Quaternion.identity,out _,out _),"Reject an uncalibrated table height",result);
            table.transform.position=tablePosition;
            Require(!calibration.TryResolveApproach(table,requested+Vector3.forward*.15f,0,Quaternion.identity,out _,out _),"Reject an unreviewed placement slot instead of stretching the arm",result);
            Require(Vector3.Distance(actor.transform.position,Vector3.zero)<.00001f,"Approach planning does not move the logical actor",result);
            // The original prefab remains the spatial/render-envelope authority; the project
            // recipe's top/legs already created by the caller supply the visible furniture.
            table.GetComponent<Renderer>().enabled=false;
            native.SetNormalizedTime(0);native.ApplyNow();
            var tray=CopyVisual(trayMarker,actor.transform,"Projected service tray");
            var plate=CopyVisual(plateMarker,tray,"Projected canonical plate");
            var sourceFood=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Animation/WaiterService/Plate.prefab").transform.Find("Food");
            var food=UnityEngine.Object.Instantiate(sourceFood.gameObject).transform;
            // Preserve metre dimensions and world-up orientation before parenting. The FBX
            // marker has scale100 and a rotated local basis, so division of scale alone fails.
            food.localScale=sourceFood.localScale;
            float foodHalfHeight=sourceFood.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y*sourceFood.localScale.y;
            food.SetPositionAndRotation(plate.position+Vector3.up*(-.005f+foodHalfHeight+.0005f),Quaternion.identity);
            food.SetParent(plate,true);
            trayMarker.GetComponent<Renderer>().enabled=false;plateMarker.GetComponent<Renderer>().enabled=false;
            var projection=actor.AddComponent<BistroBuilderNativeTransferProjection>();
            review.nativePose=native;review.transferCalibration=calibration;review.projectedPlate=plate;review.projectedTray=tray;review.tableSupport=surface;review.transferProjection=projection;
            var originalRoot=actor.transform.localToWorldMatrix;
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            var handVertices=BistroBuilderNativeMotionReview.Members(skin)[0];
            var skinSnapshot=new Mesh();var skinPoints=new List<Vector3>();
            try
            {
            for(int kind=0;kind<2;kind++)
            {
                bool reversed=kind==1;var recipe=reversed?clear:serve;
                if(!player.TryPlay(recipe,recipe.Variants[0],1,out _))throw new Exception("Bound native recipe rejected.");
                if(!player.EvaluateForEditor(0))throw new Exception("Native graph did not evaluate.");
                if(!review.BeginProjection(reversed))throw new Exception("The real item could not bind to its reviewed source support.");
                int calls=0;var ticket=new BistroBuilderWaiterGestureResult();
                Require(!projection.ConfirmDestination(),"No destination transfer before the contact marker",result);
                for(int frame=1;frame<=native.clip.frameCount;frame++)
                {
                    if(frame>1)player.EvaluateForEditor(1f/native.clip.frameRate);
                    if(!projection.ApplyNow())throw new Exception(projection.Error);
                    skin.BakeMesh(skinSnapshot,true);skinSnapshot.GetVertices(skinPoints);
                    Bounds foodBounds=food.GetComponent<Renderer>().bounds;
                    foreach(int index in handVertices)
                        if(foodBounds.Contains(skin.localToWorldMatrix.MultiplyPoint3x4(skinPoints[index])))throw new Exception("Hand crosses the Food visual bounds at frame"+frame);
                    result.foodSkinFrames++;
                    result.maximumProjectionErrorMm=Mathf.Max(result.maximumProjectionErrorMm,Vector3.Distance(plate.position,plateMarker.position)*1000);
                    if(native.normalizedTime+1e-5f>=calibration.PlacementTime(reversed))
                    {
                        bool approved=ticket.TryCommit(()=>{calls++;return true;});
                        if(!approved || !projection.ConfirmDestination())throw new Exception("Approved contact did not project to its destination.");
                    }
                    if(Vector3.Distance(plate.lossyScale,calibration.plateScale)>.001f)throw new Exception("Item dimensions changed after reparenting.");
                    result.transferFrames++;
                }
                Require(calls==1 && ticket.Committed,"One owner callback despite repeated contact polling",result);result.confirmations+=calls;
                Require(plate.parent==(reversed?tray:surface),"Confirmed item has exactly one destination support",result);
                projection.Cancel();
                Require(plate.parent==(reversed?tray:surface),"Interrupt after approval preserves the committed destination",result);
                player.Stop();
            }
            }
            finally{UnityEngine.Object.DestroyImmediate(skinSnapshot);}
            native.weight=1;native.SetNormalizedTime(0);native.ApplyNow();
            tray.SetPositionAndRotation(trayMarker.position,trayMarker.rotation);
            plate.SetParent(tray,true);plate.SetPositionAndRotation(plateMarker.position,plateMarker.rotation);
            var saved=plate.localPosition;
            Require(review.BeginProjection(false),"Begin interruption probe",result);
            native.SetNormalizedTime(.4f);native.ApplyNow();projection.ApplyNow();projection.Cancel();
            Require(plate.parent==tray && Vector3.Distance(plate.localPosition,saved)<.00001f,"Interrupt before approval restores the original support and slot",result);
            native.SetNormalizedTime(0);native.ApplyNow();tray.SetPositionAndRotation(trayMarker.position,trayMarker.rotation);plate.SetPositionAndRotation(plateMarker.position,plateMarker.rotation);
            Require(review.BeginProjection(false),"Begin moved-furniture probe",result);
            surface.localPosition+=Vector3.right*.01f;
            Require(!projection.ApplyNow() && !projection.IsActive && plate.parent==tray,"Moved target stops the transfer and restores the source",result);
            surface.localPosition-=Vector3.right*.01f;
            plate.localScale*=1.1f;
            Require(!review.BeginProjection(false),"Reject a differently sized plate",result);plate.localScale/=1.1f;
            int reviewedPlaceFrame=calibration.placeFrame;calibration.placeFrame=calibration.liftFrame;
            Require(!review.BeginProjection(false),"Reject invalid phase markers",result);calibration.placeFrame=reviewedPlaceFrame;
            var foodRenderer=food.GetComponent<Renderer>();
            Vector3 foodSize=Vector3.Scale(sourceFood.GetComponent<MeshFilter>().sharedMesh.bounds.size,sourceFood.localScale);
            Require(Vector3.Distance(foodRenderer.bounds.size,foodSize)<.001f,"Food preserves metre dimensions under an imported FBX prop",result);
            Require(actor.transform.localToWorldMatrix==originalRoot,"Transfers leave navigation's root untouched",result);
            if(result.maximumProjectionErrorMm>.01f)throw new Exception("Native projection drift exceeds .01 mm.");
            result.passed=true;Debug.Log("WAITER_NATIVE_FURNITURE|PASS|"+JsonUtility.ToJson(result));
        }
        finally{File.WriteAllText(Output+"/FurnitureTransferValidation_20261026.json",JsonUtility.ToJson(result,true));}
    }
    static Transform CopyVisual(Transform marker,Transform parent,string name)
    {
        var visual=UnityEngine.Object.Instantiate(marker.gameObject).transform;visual.name=name;
        visual.SetParent(parent,true);visual.SetPositionAndRotation(marker.position,marker.rotation);
        visual.localScale=Vector3.Scale(marker.lossyScale,new Vector3(1/parent.lossyScale.x,1/parent.lossyScale.y,1/parent.lossyScale.z));return visual;
    }
    static void Require(bool condition,string detail,Report result)
    {if(!condition)throw new Exception(detail);result.checks.Add(detail);}
    public static void BeginMovie(GameObject actor,bool reverse)
    {
        var review=actor.GetComponent<BistroBuilderNativeMotionReviewPlayer>();if(review==null || review.transferCalibration==null)return;
        review.transferProjection.Finish();review.nativePose.weight=1;review.nativePose.SetNormalizedTime(0,reverse);review.nativePose.ApplyNow();
        var trayMarker=actor.transform.Find(review.transferCalibration.trayPath);var plateMarker=actor.transform.Find(review.transferCalibration.platePath);
        review.projectedTray.SetPositionAndRotation(trayMarker.position,trayMarker.rotation);
        review.projectedPlate.SetParent(reverse?review.tableSupport:review.projectedTray,true);
        review.projectedPlate.SetPositionAndRotation(plateMarker.position,plateMarker.rotation);
        if(!review.BeginProjection(reverse))throw new Exception("Movie projection failed to bind.");
    }
    public static void ApplyMovie(GameObject actor)
    {actor.GetComponent<BistroBuilderNativeMotionReviewPlayer>()?.ApplyProjection();}
}
