using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Checks serving/clearing on the exact rigid-sole mesh used by walking.</summary>
public static class BistroBuilderGroundedServiceReview
{
    const string Folder="Assets/Art/Characters/WaiterNativeGrounded_20261027";
    const string Source="Assets/Art/Characters/WaiterNativeFluid_20261026";
    const string Output="output/WaiterMotion_20261022";
    [Serializable] sealed class Report
    {
        public bool passed;public int transferFrames;
        public List<BistroBuilderNativeMotionReview.ModeResult> skin=new List<BistroBuilderNativeMotionReview.ModeResult>();
        public string scope="Shared walking/service mesh with rigid soles and contact IK. Review fixture, no automatic restaurant flow.";
    }
    [MenuItem("Bistro Builder/Waiters/Review grounded serve and clear")]
    public static void Run()
    {
        var report=new Report();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/WaiterNativeFluid_Review_20261026.unity");
            var pose=UnityEngine.Object.FindFirstObjectByType<BistroBuilderNativePosePlayer>();var actor=pose.gameObject;
            var review=actor.GetComponent<BistroBuilderNativeMotionReviewPlayer>();review.enabled=false;
            var player=actor.GetComponent<BistroBuilderMotionRecipePlayerV1>();player.Stop();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/RigidSoles.asset");if(mesh==null)throw new Exception("Run the grounded walk review first.");
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();skin.sharedMesh=mesh;
            // This capture renders many different poses inside a single editor update.
            skin.forceMatrixRecalculationPerRender=true;skin.updateWhenOffscreen=true;
            var data=UnityEngine.Object.Instantiate(pose.clip);data.name="NativeServicePoses";data.sourceMesh=mesh;
            data=BistroBuilderNativeSoleAuthor.Save(data,Folder+"/NativeServicePoses.asset");pose.clip=data;pose.weight=1;pose.Bind();
            var contacts=BistroBuilderNativeSoleAuthor.Capture(actor,pose,Folder,false);
            var rig=actor.AddComponent<BistroBuilderNativeContactRig>();rig.player=pose;
            rig.clips=new[]{contacts,AssetDatabase.LoadAssetAtPath<BistroBuilderNativeContactClip>(Folder+"/WalkContacts.asset")};
            var expected=JsonUtility.FromJson<BistroBuilderNativeMotionReview.Expected>(File.ReadAllText(Source+"/expected.json"));
            report.skin.Add(BistroBuilderNativeMotionReview.Check(actor,actor.GetComponent<Animator>(),review.serve,expected,"Grounded service integer frames",pose,false,rig));
            report.skin.Add(BistroBuilderNativeMotionReview.Check(actor,actor.GetComponent<Animator>(),review.serve,expected,"Grounded service half frames",pose,true,rig));
            if(report.skin.Any(row=>!row.passed))throw new Exception("Grounded service skin validation failed.");
            var calibration=UnityEngine.Object.Instantiate(review.transferCalibration);calibration.poses=data;
            calibration=BistroBuilderNativeSoleAuthor.Save(calibration,Folder+"/TableTransferCalibration.asset");review.transferCalibration=calibration;
            review.serveRecipe=Recipe(review.serve,false,data);review.clearRecipe=Recipe(review.clear,true,data);
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var texture=new RenderTexture(640,640,24);var image=new Texture2D(640,640,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=texture;
                for(int kind=0;kind<2;kind++)
                {
                    var recipe=kind==0?review.serveRecipe:review.clearRecipe;
                    if(!player.TryPlay(recipe,recipe.Variants[0],1,out _))throw new Exception("Grounded service recipe rejected.");
                    player.EvaluateForEditor(0);if(!rig.ApplyNow() || !review.BeginProjection(kind==1))throw new Exception("Grounded source contact did not bind.");
                    string label=kind==0?"GroundedServe":"GroundedClear";Directory.CreateDirectory(Output+"/"+label);
                    for(int frame=1;frame<=data.frameCount;frame++)
                    {
                        if(frame>1)player.EvaluateForEditor(1/30f);
                        if(!rig.ApplyNow())throw new Exception(rig.Error);
                        review.ApplyProjection();if(!review.transferProjection.IsActive)throw new Exception(review.transferProjection.Error);
                        camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();
                        File.WriteAllBytes(Output+"/"+label+"/"+label+"_"+frame.ToString("D4")+".png",image.EncodeToPNG());report.transferFrames++;
                    }
                    review.transferProjection.Finish();player.Stop();
                }
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(texture);}
            pose.weight=1;pose.SetNormalizedTime(0);pose.ApplyNow();rig.ApplyNow();review.enabled=true;
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Scenes/WaiterGroundedService_Review_20261027.unity");AssetDatabase.SaveAssets();
            report.passed=true;File.WriteAllText(Output+"/GroundedServiceValidation_20261027.json",JsonUtility.ToJson(report,true));
            Debug.Log("WAITER_GROUNDED_SERVICE|PASS|"+JsonUtility.ToJson(report));if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception error){File.WriteAllText(Output+"/GroundedServiceValidation_20261027.json",JsonUtility.ToJson(report,true));Debug.LogException(error);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }
    static BistroBuilderMotionRecipe Recipe(AnimationClip clip,bool reverse,BistroBuilderNativePoseClip data)
    {
        var recipe=ScriptableObject.CreateInstance<BistroBuilderMotionRecipe>();var variant=new BistroBuilderMotionRecipeVariant();
        variant.ConfigureForEditor("native",clip,"",0,null,false,1,BistroBuilderAnimationQualityTier.Q1,.25f);variant.ConfigureNativePoseForEditor(data,reverse);
        recipe.ConfigureForEditor(reverse?"review.waiter.grounded.clear":"review.waiter.grounded.serve",BistroBuilderAnimationBodyMode.FullBody,false,.975f,false,
            BistroBuilderMotionInterruptPolicy.AtSafeMarker,"",new List<BistroBuilderMotionRecipeVariant>{variant},new List<BistroBuilderMotionSyncPoint>(),false,"",
            "bb.native.contact.v1","1.0",1,1,"Blender native authoring + evaluated contact calibration","Camarero_ServiceFluid_Final_20261026.blend","Project character","20261027");
        if(!recipe.ValidateConfiguration(out string error))throw new Exception(error);
        return BistroBuilderNativeSoleAuthor.Save(recipe,Folder+(reverse?"/ClearRecipe.asset":"/ServeRecipe.asset"));
    }
}
