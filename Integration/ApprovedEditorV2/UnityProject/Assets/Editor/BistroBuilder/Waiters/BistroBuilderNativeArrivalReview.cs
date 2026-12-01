using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds a reviewed closing step between the calibrated walk and service idle.
/// Root samples are a reference for a navigation owner; this editor fixture moves its actor.
/// No restaurant orders, navigation agent or custody authority are installed here.</summary>
public static class BistroBuilderNativeArrivalReview
{
    const string Folder="Assets/Art/Characters/WaiterNativeGrounded_20261027";
    const string Output="output/WaiterMotion_20261022";
    const int Frames=26;
    [Serializable] sealed class Report
    {
        public bool passed;public int samples,recipeSamples;
        public float brakeDistanceM,brakeDurationS,closingStepM;
        public float minimumSoleMm=float.PositiveInfinity,maximumPlantDriftMm,maximumTrayPenetrationMm,maximumPelvisDropMm;
        public float maximumEndpointPositionErrorMm,maximumEndpointAngleErrorDegrees;
        public string maximumEndpointPositionPath,maximumEndpointAnglePath;
        public Vector3[] referenceRoot;
        public string scope="Straight closing step on calibrated ground and table; reference actor travel only. Real Navigation integration and turns pending.";
    }
    sealed class Snapshot
    {
        public Vector3[] positions,scales;public Quaternion[] rotations;
        public Vector3[] worldPositions;
        public float[] soles;
        public Vector3[] hands,feet;public Quaternion[] handRotations,footRotations;
        public Matrix4x4 trayInHand,plateInTray,cupInTray;
    }
    [MenuItem("Bistro Builder/Waiters/Review walk to service arrival")]
    public static void Run()
    {
        var report=new Report();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/WaiterGroundedService_Review_20261027.unity");
            var pose=UnityEngine.Object.FindFirstObjectByType<BistroBuilderNativePosePlayer>();var actor=pose.gameObject;
            actor.GetComponent<BistroBuilderNativeMotionReviewPlayer>().enabled=false;
            var rig=actor.GetComponent<BistroBuilderNativeContactRig>();
            var walk=AssetDatabase.LoadAssetAtPath<BistroBuilderNativePoseClip>(Folder+"/NativeWalkPoses.asset");
            var service=AssetDatabase.LoadAssetAtPath<BistroBuilderNativePoseClip>(Folder+"/NativeServicePoses.asset");
            var nodes=service.paths.Select(p=>actor.transform.Find(p)).ToArray();
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();skin.forceMatrixRecalculationPerRender=true;skin.updateWhenOffscreen=true;
            var animator=actor.GetComponent<Animator>();
            var a=Sample(pose,rig,walk,4/80f,nodes,animator);
            var b=Sample(pose,rig,service,0,nodes,animator);
            float rootStart=b.feet[0].z-a.feet[0].z;
            report.brakeDistanceM=-rootStart;report.brakeDurationS=2*report.brakeDistanceM/.975f;
            report.closingStepM=Mathf.Abs(b.feet[1].z-(a.feet[1].z+rootStart));
            if(report.closingStepM<.6f || report.closingStepM>.7f)throw new Exception("The closing step is outside 60–70cm.");
            report.referenceRoot=new Vector3[Frames];
            var data=ScriptableObject.CreateInstance<BistroBuilderNativePoseClip>();data.name="NativeArrivalPoses";
            data.frameRate=30;data.frameCount=Frames;data.sourceMesh=service.sourceMesh;data.paths=(string[])service.paths.Clone();
            data.positions=new Vector3[Frames*nodes.Length];data.rotations=new Quaternion[data.positions.Length];data.scales=new Vector3[data.positions.Length];
            var definition=AssetDatabase.LoadAssetAtPath<BistroBuilderNativeContactClip>(Folder+"/ServiceContacts.asset");
            var contacts=UnityEngine.Object.Instantiate(definition);contacts.pose=data;
            foreach(var chain in contacts.feet.Concat(contacts.hands)){chain.positions=new Vector3[Frames];chain.rotations=new Quaternion[Frames];}
            for(int frame=0;frame<Frames;frame++)
            {
                float time=frame/30f,u=frame/(float)(Frames-1),blend=Smooth(u),step=Mathf.Clamp01(time/report.brakeDurationS);
                var root=new Vector3(0,0,rootStart*(1-step)*(1-step));report.referenceRoot[frame]=root;
                for(int i=0;i<nodes.Length;i++)
                {
                    int n=frame*nodes.Length+i;data.positions[n]=Vector3.Lerp(a.positions[i],b.positions[i],blend);
                    data.rotations[n]=Quaternion.Slerp(a.rotations[i],b.rotations[i],blend);data.scales[n]=Vector3.Lerp(a.scales[i],b.scales[i],blend);
                }
                contacts.feet[0].positions[frame]=new Vector3(b.feet[0].x,Mathf.Lerp(a.feet[0].y,b.feet[0].y,Smooth(step)),b.feet[0].z)-root;
                contacts.feet[1].positions[frame]=Vector3.Lerp(a.feet[1]+Vector3.forward*rootStart,b.feet[1],Smooth(step))-root+Vector3.up*(.04f*Mathf.Pow(Mathf.Sin(Mathf.PI*step),2));
                for(int side=0;side<2;side++)
                {
                    contacts.feet[side].rotations[frame]=Quaternion.Slerp(a.footRotations[side],b.footRotations[side],Smooth(step));
                    contacts.hands[side].positions[frame]=Vector3.Lerp(a.hands[side],b.hands[side],blend);
                    contacts.hands[side].rotations[frame]=Quaternion.Slerp(a.handRotations[side],b.handRotations[side],blend);
                }
            }
            data=BistroBuilderNativeSoleAuthor.Save(data,Folder+"/NativeArrivalPoses.asset");contacts.pose=data;
            contacts=BistroBuilderNativeSoleAuthor.Save(contacts,Folder+"/ArrivalContacts.asset");
            rig.clips=new[]{contacts,definition,AssetDatabase.LoadAssetAtPath<BistroBuilderNativeContactClip>(Folder+"/WalkContacts.asset")};
            pose.clip=data;pose.weight=1;pose.Bind();
            var members=FootMembers(skin);var mesh=new Mesh();var vertices=new List<Vector3>();
            var tray=nodes.Single(t=>t.name=="NativeTray");var plate=nodes.Single(t=>t.name=="NativePlate");var cup=nodes.Single(t=>t.name=="NativeCup");
            var leftHand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            try
            {
                for(int frame=0;frame<Frames;frame++)
                {
                    float u=frame/(float)(Frames-1),step=Mathf.Clamp01((frame/30f)/report.brakeDurationS);
                    // The first/last samples must retain their reviewed take's exact contact.
                    // The right foot is already lifting at the start of this closing step.
                    for(int iteration=0;iteration<(frame==0 || frame==Frames-1?0:2);iteration++)
                    {
                        pose.SetNormalizedTime(u);pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
                        skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);
                        for(int side=0;side<2;side++)
                        {
                            float minimum=members[side].Min(i=>skin.localToWorldMatrix.MultiplyPoint3x4(vertices[i]).y);
                            float desired=Mathf.Lerp(a.soles[side],b.soles[side],Smooth(step))+(side==1?.04f*Mathf.Pow(Mathf.Sin(Mathf.PI*step),2):0);
                            contacts.feet[side].positions[frame]+=Vector3.up*(desired-minimum);
                        }
                    }
                    pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
                    var trayLocal=Mix(a.trayInHand,b.trayInHand,Smooth(u));SetWorld(tray,leftHand.localToWorldMatrix*trayLocal);
                    SetWorld(plate,tray.localToWorldMatrix*Mix(a.plateInTray,b.plateInTray,Smooth(u)));
                    SetWorld(cup,tray.localToWorldMatrix*Mix(a.cupInTray,b.cupInTray,Smooth(u)));
                    for(int i=0;i<nodes.Length;i++)if(nodes[i]==tray || nodes[i]==plate || nodes[i]==cup)
                    {int n=frame*nodes.Length+i;data.positions[n]=nodes[i].localPosition;data.rotations[n]=nodes[i].localRotation;data.scales[n]=nodes[i].localScale;}
                }
                var skinMembers=BistroBuilderNativeMotionReview.Members(skin);Dictionary<int,Vector2> reference=null;
                for(int sample=0;sample<2*Frames-1;sample++)
                {
                    float frame=sample*.5f,u=frame/(Frames-1);pose.SetNormalizedTime(u);pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
                    report.maximumPelvisDropMm=Mathf.Max(report.maximumPelvisDropMm,rig.PelvisDrop*1000);
                    skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var matrix=skin.localToWorldMatrix;
                    float sole=skinMembers[2].Min(i=>matrix.MultiplyPoint3x4(vertices[i]).y);
                    report.minimumSoleMm=Mathf.Min(report.minimumSoleMm,sole*1000);
                    float penetration=skinMembers[1].Max(i=>matrix.MultiplyPoint3x4(vertices[i]).y)-tray.GetComponent<Renderer>().bounds.min.y;
                    report.maximumTrayPenetrationMm=Mathf.Max(report.maximumTrayPenetrationMm,penetration*1000);
                    int first=Mathf.FloorToInt(frame),last=Mathf.Min(first+1,Frames-1);var root=Vector3.Lerp(report.referenceRoot[first],report.referenceRoot[last],frame-first);
                    if(reference==null)reference=members[0].Where(i=>matrix.MultiplyPoint3x4(vertices[i]).y<.0025f).ToDictionary(i=>i,i=>XZ(matrix.MultiplyPoint3x4(vertices[i])+root));
                    if(reference.Count==0)throw new Exception("No planted sole region.");
                    foreach(var row in reference)report.maximumPlantDriftMm=Mathf.Max(report.maximumPlantDriftMm,Vector2.Distance(row.Value,XZ(matrix.MultiplyPoint3x4(vertices[row.Key])+root))*1000);
                    if(sole<-.0002f || penetration>.0002f)throw new Exception("Arrival skin crosses ground or tray at frame "+frame);
                    report.samples++;
                }
                foreach(var endpoint in new[]{new {Frame=0,Pose=a},new {Frame=Frames-1,Pose=b}})
                {
                    pose.SetNormalizedTime(endpoint.Frame/(float)(Frames-1));pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
                    for(int i=0;i<nodes.Length;i++)
                    {
                        float position=Vector3.Distance(nodes[i].position,endpoint.Pose.worldPositions[i])*1000;
                        float angle=Quaternion.Angle(nodes[i].localRotation,endpoint.Pose.rotations[i]);
                        if(position>report.maximumEndpointPositionErrorMm){report.maximumEndpointPositionErrorMm=position;report.maximumEndpointPositionPath=nodes[i].name;}
                        if(angle>report.maximumEndpointAngleErrorDegrees){report.maximumEndpointAngleErrorDegrees=angle;report.maximumEndpointAnglePath=nodes[i].name;}
                    }
                }
                if(report.maximumPlantDriftMm>2 || report.maximumEndpointPositionErrorMm>2 || report.maximumEndpointAngleErrorDegrees>2)throw new Exception("Arrival foot planting or boundary pose continuity failed.");
            }
            finally{UnityEngine.Object.DestroyImmediate(mesh);}
            EditorUtility.SetDirty(data);EditorUtility.SetDirty(contacts);AssetDatabase.SaveAssets();
            File.WriteAllText(Folder+"/ArrivalContacts.json",JsonUtility.ToJson(contacts,true));
            var recipe=CreateRecipe(data);
            var recipePlayer=actor.GetComponent<BistroBuilderMotionRecipePlayerV1>();var rootBefore=actor.transform.position;
            foreach(float tempo in new[]{.75f,1f,1.25f})
            {
                if(!recipePlayer.TryPlay(recipe,recipe.Variants[0],tempo,out float duration))throw new Exception("Arrival Motion Recipe rejected.");
                for(int frame=0;frame<Frames;frame++)
                {
                    recipePlayer.EvaluateForEditor(frame==0?0:duration/(Frames-1));if(!rig.ApplyNow())throw new Exception(rig.Error);
                    if(Vector3.Distance(actor.transform.position,rootBefore)>1e-6f)throw new Exception("Arrival recipe moved the navigation root.");report.recipeSamples++;
                }
                if(pose.normalizedTime<.9999f)throw new Exception("Arrival recipe tempo did not reach the last pose.");
                recipePlayer.Stop();if(pose.weight!=0)throw new Exception("Arrival recipe left native pose active after Stop.");
            }
            RenderSequence(actor,pose,rig,report,walk,data,service);
            report.passed=true;File.WriteAllText(Output+"/ArrivalValidation_20261027.json",JsonUtility.ToJson(report,true));
            Debug.Log("WAITER_ARRIVAL|PASS|"+JsonUtility.ToJson(report));
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception error)
        {File.WriteAllText(Output+"/ArrivalValidation_20261027.json",JsonUtility.ToJson(report,true));Debug.LogException(error);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }
    static Snapshot Sample(BistroBuilderNativePosePlayer pose,BistroBuilderNativeContactRig rig,BistroBuilderNativePoseClip clip,float time,Transform[] nodes,Animator animator)
    {
        pose.clip=clip;pose.weight=1;pose.SetNormalizedTime(time);pose.Bind();pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
        var hand=new[]{animator.GetBoneTransform(HumanBodyBones.LeftHand),animator.GetBoneTransform(HumanBodyBones.RightHand)};
        var feet=new[]{animator.GetBoneTransform(HumanBodyBones.LeftFoot),animator.GetBoneTransform(HumanBodyBones.RightFoot)};
        var tray=nodes.Single(t=>t.name=="NativeTray");var plate=nodes.Single(t=>t.name=="NativePlate");var cup=nodes.Single(t=>t.name=="NativeCup");
        var skin=pose.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();var points=new List<Vector3>();float[] soles;
        try{skin.BakeMesh(mesh,true);mesh.GetVertices(points);soles=FootMembers(skin).Select(region=>region.Min(i=>skin.localToWorldMatrix.MultiplyPoint3x4(points[i]).y)).ToArray();}
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
        return new Snapshot{positions=nodes.Select(t=>t.localPosition).ToArray(),worldPositions=nodes.Select(t=>t.position).ToArray(),soles=soles,scales=nodes.Select(t=>t.localScale).ToArray(),rotations=nodes.Select(t=>t.localRotation).ToArray(),
            hands=hand.Select(t=>t.position).ToArray(),handRotations=hand.Select(t=>t.rotation).ToArray(),feet=feet.Select(t=>t.position).ToArray(),footRotations=feet.Select(t=>t.rotation).ToArray(),
            trayInHand=hand[0].worldToLocalMatrix*tray.localToWorldMatrix,plateInTray=tray.worldToLocalMatrix*plate.localToWorldMatrix,cupInTray=tray.worldToLocalMatrix*cup.localToWorldMatrix};
    }
    static BistroBuilderMotionRecipe CreateRecipe(BistroBuilderNativePoseClip data)
    {
        var clip=new AnimationClip{name="NativeArrival",frameRate=30};
        // A marker-only timing curve. Native poses provide the reviewed body channels.
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("NativeTray",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Constant(0,(Frames-1)/30f,0));
        clip=BistroBuilderNativeSoleAuthor.Save(clip,Folder+"/NativeArrival.anim");
        var recipe=ScriptableObject.CreateInstance<BistroBuilderMotionRecipe>();var variant=new BistroBuilderMotionRecipeVariant();
        variant.ConfigureForEditor("native",clip,"",0,null,false,1,BistroBuilderAnimationQualityTier.Q1,.25f);variant.ConfigureNativePoseForEditor(data,false);
        recipe.ConfigureForEditor("review.waiter.grounded.arrival",BistroBuilderAnimationBodyMode.FullBody,false,.975f,false,
            BistroBuilderMotionInterruptPolicy.AtSafeMarker,"",new List<BistroBuilderMotionRecipeVariant>{variant},new List<BistroBuilderMotionSyncPoint>(),false,"",
            "bb.native.contact.v1","1.0",.75f,1.25f,"Shared native walk/service with bounded contact IK","NativeArrivalPoses.asset","Project character","20261027");
        if(!recipe.ValidateConfiguration(out string error))throw new Exception(error);
        return BistroBuilderNativeSoleAuthor.Save(recipe,Folder+"/ArrivalRecipe.asset");
    }
    static List<int>[] FootMembers(SkinnedMeshRenderer skin)
    {
        var result=new[]{new List<int>(),new List<int>()};
        using(var counts=skin.sharedMesh.GetBonesPerVertex())using(var weights=skin.sharedMesh.GetAllBoneWeights())
        {int cursor=0;for(int i=0;i<counts.Length;i++){float left=0,right=0;for(int j=0;j<counts[i];j++){var w=weights[cursor++];string n=skin.bones[w.boneIndex].name;if(n.Contains("Foot")||n.Contains("Toe")){if(n.Contains("Left"))left+=w.weight;else right+=w.weight;}}if(left>.8f)result[0].Add(i);if(right>.8f)result[1].Add(i);}}
        return result;
    }
    static void RenderSequence(GameObject actor,BistroBuilderNativePosePlayer pose,BistroBuilderNativeContactRig rig,Report report,BistroBuilderNativePoseClip walk,BistroBuilderNativePoseClip arrival,BistroBuilderNativePoseClip service)
    {
        var review=actor.GetComponent<BistroBuilderNativeMotionReviewPlayer>();var player=actor.GetComponent<BistroBuilderMotionRecipePlayerV1>();
        var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
        var texture=new RenderTexture(640,640,24);var image=new Texture2D(640,640,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        string directory=Output+"/ArrivalSequence";Directory.CreateDirectory(directory);int number=0;
        var tray=actor.GetComponentsInChildren<Transform>().Single(t=>t.name=="NativeTray");var plate=actor.GetComponentsInChildren<Transform>().Single(t=>t.name=="NativePlate");
        Action capture=()=>
        {
            camera.transform.position=actor.transform.position+new Vector3(-3,2.2f,4.15f);camera.transform.LookAt(actor.transform.position+Vector3.up*1.02f);
            camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();
            File.WriteAllBytes(directory+"/ArrivalSequence_"+(++number).ToString("D4")+".png",image.EncodeToPNG());
        };
        try
        {
            camera.targetTexture=texture;
            foreach(var kind in new[]{0,1})
            {
                pose.clip=kind==0?walk:arrival;pose.weight=1;pose.Bind();
                int count=kind==0?45:Frames;
                for(int frame=kind==0?0:1;frame<count;frame++)
                {
                    actor.transform.position=kind==0?Vector3.forward*(report.referenceRoot[0].z+(frame-44)*.0325f):report.referenceRoot[frame];
                    pose.SetNormalizedTime(kind==0?(frame%40)/80f:frame/(float)(Frames-1));pose.ApplyNow();if(!rig.ApplyNow())throw new Exception(rig.Error);
                    review.projectedTray.SetPositionAndRotation(tray.position,tray.rotation);review.projectedPlate.SetPositionAndRotation(plate.position,plate.rotation);
                    capture();
                }
            }
            actor.transform.position=Vector3.zero;
            for(int kind=0;kind<2;kind++)
            {
                var recipe=kind==0?review.serveRecipe:review.clearRecipe;
                if(!player.TryPlay(recipe,recipe.Variants[0],1,out _))throw new Exception("Sequence service recipe rejected.");
                player.EvaluateForEditor(0);if(!rig.ApplyNow() || !review.BeginProjection(kind==1))throw new Exception("Sequence transfer did not bind.");
                for(int frame=0;frame<service.frameCount;frame++)
                {
                    if(frame>0)player.EvaluateForEditor(1/30f);
                    if(!rig.ApplyNow())throw new Exception(rig.Error);review.ApplyProjection();
                    if(!review.transferProjection.IsActive)throw new Exception(review.transferProjection.Error);capture();
                }
                review.transferProjection.Finish();player.Stop();
            }
        }
        finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(texture);}
        if(number!=482)throw new Exception("Unexpected sequence frame count.");
        Debug.Log("WAITER_ARRIVAL_SEQUENCE|frames="+number+"|walk, close, serve, clear|reference fixture");
    }
    static Matrix4x4 Mix(Matrix4x4 a,Matrix4x4 b,float u)=>Matrix4x4.TRS(Vector3.Lerp(a.GetColumn(3),b.GetColumn(3),u),Quaternion.Slerp(a.rotation,b.rotation,u),Vector3.Lerp(a.lossyScale,b.lossyScale,u));
    static void SetWorld(Transform node,Matrix4x4 world){node.SetPositionAndRotation(world.GetColumn(3),world.rotation);node.localScale=world.lossyScale;}
    static float Smooth(float u)=>u*u*u*(u*(u*6-15)+10);
    static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
}
