using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Validates the in-place LBS walk on the same mesh/avatar used by serving.
/// Reference travel in this fixture is a measurement harness, not restaurant navigation.</summary>
public static class BistroBuilderNativeWalkReview
{
    const string Folder="Assets/Art/Characters/WaiterNativeGrounded_20261027";
    const string WalkSource="Assets/Art/Characters/WaiterNativeWalk_20261026";
    const string Service="Assets/Art/Characters/WaiterNativeFluid_20261026";
    const string Output="output/WaiterMotion_20261022";
    [Serializable] sealed class Contact {public int frame;public string side;public Vector3 world;}
    [Serializable] sealed class Report
    {
        public bool passed,bindGeometryCompatible,humanAvatar;
        public int integerFrames,halfFrames,flatStanceSamples;
        public float minimumSoleMm=float.PositiveInfinity,maximumLeftTrayPenetrationMm;
        public float maximumSampledBoneErrorMm,maximumFlatStanceDriftMm;
        public float minimumForwardKneeOffsetMm=float.PositiveInfinity;
        public float maximumPelvisDropMm;
        public List<Contact> contacts=new List<Contact>();
        public List<float> alternatingContactDistancesM=new List<float>();
        public string scope="Straight reference travel 0.975m/s, 1.3m per cycle. No route, start/stop, turning or service transition certified.";
    }
    [MenuItem("Bistro Builder/Waiters/Review native65cm walk")]
    public static void Run()
    {
        var report=new Report();
        try
        {
            AssetDatabase.Refresh();
            string fbx=WalkSource+"/Waiter_Walk.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
            if(importer==null)throw new Exception("Export the reviewed linear walk before running this fixture.");
            importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.isReadable=true;importer.optimizeGameObjects=false;
            importer.importBlendShapes=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.animationCompression=ModelImporterAnimationCompression.Off;
            importer.skinWeights=ModelImporterSkinWeights.Custom;importer.maxBonesPerVertex=32;importer.minBoneWeight=0;
            importer.optimizeMeshPolygons=false;importer.optimizeMeshVertices=false;importer.SaveAndReimport();
            var expected=JsonUtility.FromJson<BistroBuilderNativeMotionReview.Expected>(File.ReadAllText(WalkSource+"/expected.json"));
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var source=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            var target=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Service+"/Waiter_Serve.fbx"));
            var sourceSkin=source.GetComponentInChildren<SkinnedMeshRenderer>();var skin=target.GetComponentInChildren<SkinnedMeshRenderer>();
            MatchBindGeometry(sourceSkin,skin);report.bindGeometryCompatible=true;
            skin.sharedMesh=BistroBuilderNativeSoleAuthor.RigidSoles(skin,Folder);
            var clip=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
            var data=ScriptableObject.CreateInstance<BistroBuilderNativePoseClip>();data.frameRate=30;data.frameCount=81;data.sourceMesh=skin.sharedMesh;
            var nodes=source.GetComponentsInChildren<Transform>(true).Where(t=>t!=source.transform).ToArray();
            data.paths=nodes.Select(t=>AnimationUtility.CalculateTransformPath(t,source.transform)).ToArray();
            data.positions=new Vector3[nodes.Length*81];data.rotations=new Quaternion[nodes.Length*81];data.scales=new Vector3[nodes.Length*81];
            for(int frame=1;frame<=81;frame++)
            {
                clip.SampleAnimation(source,(frame-1)/30f);
                for(int i=0;i<nodes.Length;i++){int index=(frame-1)*nodes.Length+i;data.positions[index]=nodes[i].localPosition;data.rotations[index]=nodes[i].localRotation;data.scales[index]=nodes[i].localScale;}
            }
            data=BistroBuilderNativeSoleAuthor.Save(data,Folder+"/NativeWalkPoses.asset");
            var animator=target.GetComponent<Animator>();
            animator.avatar=AssetDatabase.LoadAllAssetsAtPath(Service+"/Waiter_HumanAvatar.fbx").OfType<Avatar>().First();
            animator.runtimeAnimatorController=Resources.Load<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceProfile.ResourcePath).controller;
            animator.applyRootMotion=false;animator.Rebind();report.humanAvatar=animator.isHuman && animator.avatar.isValid;
            if(!report.humanAvatar)throw new Exception("The shared service avatar is invalid for this walk.");
            var pose=target.AddComponent<BistroBuilderNativePosePlayer>();pose.clip=data;pose.weight=1;pose.Bind();
            var contacts=BistroBuilderNativeSoleAuthor.Capture(target,pose,Folder,true);
            var contactRig=target.AddComponent<BistroBuilderNativeContactRig>();contactRig.player=pose;contactRig.clips=new[]{contacts};
            UnityEngine.Object.DestroyImmediate(source);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Animation/WaiterService/MeshyWaiter.mat");skin.sharedMaterial=material;
            foreach(var renderer in target.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Animation/WaiterService/"+(renderer.name.Contains("Tray")?"Tray":"Plate")+".mat");
            skin.forceMatrixRecalculationPerRender=true;skin.updateWhenOffscreen=true;
            var members=BistroBuilderNativeMotionReview.Members(skin);var footMembers=FootMembers(skin);
            var bones=expected.bone_names.Select(n=>target.GetComponentsInChildren<Transform>().Single(t=>t.name.EndsWith(n))).ToArray();
            var tray=target.GetComponentsInChildren<Transform>().Single(t=>t.name=="NativeTray");
            var mesh=new Mesh();var vertices=new List<Vector3>();
            var flatReferences=new Dictionary<string,Dictionary<int,Vector2>>();
            try
            {
                for(int kind=0;kind<2;kind++)for(int sample=0;sample<(kind==0?81:80);sample++)
                {
                    float frame=sample+1+(kind==1?.5f:0);
                    target.transform.position=Vector3.zero;pose.SetNormalizedTime((frame-1)/80);pose.ApplyNow();
                    var rawReference=kind==0?expected.samples.FirstOrDefault(s=>s.frame==frame):null;
                    if(rawReference!=null)for(int i=0;i<bones.Length;i++)report.maximumSampledBoneErrorMm=Mathf.Max(report.maximumSampledBoneErrorMm,Vector3.Distance(bones[i].position,Native(rawReference.positions,i*3))*1000);
                    if(!contactRig.ApplyNow())throw new Exception(contactRig.Error);
                    report.maximumPelvisDropMm=Mathf.Max(report.maximumPelvisDropMm,contactRig.PelvisDrop*1000);
                    skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var matrix=skin.localToWorldMatrix;
                    float sole=members[2].Min(i=>matrix.MultiplyPoint3x4(vertices[i]).y);
                    float handTop=members[1].Max(i=>matrix.MultiplyPoint3x4(vertices[i]).y);
                    float trayBase=tray.GetComponent<Renderer>().bounds.min.y;
                    report.minimumSoleMm=Mathf.Min(report.minimumSoleMm,sole*1000);
                    report.maximumLeftTrayPenetrationMm=Mathf.Max(report.maximumLeftTrayPenetrationMm,(handTop-trayBase)*1000);
                    if(sole<-.0002f || handTop>trayBase+.0002f)throw new Exception("Ground or tray skin crossing at frame"+frame);
                    foreach(bool left in new[]{true,false})
                    {
                        Vector3 hip=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg).position;
                        Vector3 knee=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg).position;
                        Vector3 ankle=animator.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot).position;
                        Vector3 axis=(ankle-hip).normalized;
                        float forward=Vector3.Dot(knee-hip-axis*Vector3.Dot(knee-hip,axis),Vector3.forward);
                        report.minimumForwardKneeOffsetMm=Mathf.Min(report.minimumForwardKneeOffsetMm,forward*1000);
                        if(forward<-.0002f)throw new Exception("Knee bends backwards at frame"+frame);
                    }
                    if(kind==0)
                    {
                        report.integerFrames++;
                        if((sample%20)==0)
                        {
                            string side=(sample/20)%2==0?"Left":"Right";
                            var foot=animator.GetBoneTransform(side=="Left"?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                            report.contacts.Add(new Contact{frame=sample+1,side=side,world=foot.position+Vector3.forward*(sample*.0325f)});
                        }
                        foreach(string side in new[]{"Left","Right"})
                        {
                            float offset=side=="Left"?0:.5f,time=sample/40f-offset,phase=time-Mathf.Floor(time);
                            if(phase<.10f || phase>.42f)continue;
                            float anchor=1.3f*(Mathf.Floor(time)+offset)+.325f;
                            Vector3 travel=Vector3.forward*(sample*.0325f-anchor);
                            if(!flatReferences.ContainsKey(side))flatReferences[side]=footMembers[side].Where(i=>matrix.MultiplyPoint3x4(vertices[i]).y<.0025f).ToDictionary(i=>i,i=>XZ(matrix.MultiplyPoint3x4(vertices[i])+travel));
                            if(flatReferences[side].Count==0)throw new Exception("No sole vertices at the flat stance reference.");
                            foreach(var row in flatReferences[side])report.maximumFlatStanceDriftMm=Mathf.Max(report.maximumFlatStanceDriftMm,Vector2.Distance(row.Value,XZ(matrix.MultiplyPoint3x4(vertices[row.Key])+travel))*1000);
                            report.flatStanceSamples++;
                        }
                    }
                    else report.halfFrames++;
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(mesh);}
            for(int i=1;i<report.contacts.Count;i++)report.alternatingContactDistancesM.Add(Mathf.Abs(report.contacts[i].world.z-report.contacts[i-1].world.z));
            if(report.maximumSampledBoneErrorMm>2 || report.alternatingContactDistancesM.Any(d=>d<.6f || d>.7f) || report.maximumFlatStanceDriftMm>2)throw new Exception("Walk reproduction, step length or flat-stance drift exceeds review limits.");
            report.passed=true;
            RenderReferenceWalk(target,pose);
            pose.SetNormalizedTime(0);pose.ApplyNow();contactRig.ApplyNow();
            target.transform.position=Vector3.zero;
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/WaiterNativeWalk_Review_20261027.unity");AssetDatabase.SaveAssets();
            Debug.Log("WAITER_NATIVE_WALK|PASS|"+JsonUtility.ToJson(report));
            File.WriteAllText(Output+"/UnityWalkValidation_20261027.json",JsonUtility.ToJson(report,true));
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception error){Debug.LogException(error);WriteReport(report);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
        finally{File.WriteAllText(Output+"/UnityWalkValidation_20261027.json",JsonUtility.ToJson(report,true));}
    }
    static Vector3 Native(float[] values,int i)=>new Vector3(-values[i],values[i+2],-values[i+1]);
    static void WriteReport(Report report)
    {
        if(float.IsInfinity(report.minimumSoleMm))report.minimumSoleMm=0;
        if(float.IsInfinity(report.minimumForwardKneeOffsetMm))report.minimumForwardKneeOffsetMm=0;
        File.WriteAllText(Output+"/UnityWalkValidation_20261027.json",JsonUtility.ToJson(report,true));
    }
    static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
    static void RenderReferenceWalk(GameObject actor,BistroBuilderNativePosePlayer pose,string label="UnityWalk",bool reuseStage=false)
    {
        Camera camera;
        if(reuseStage)camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
        else
        {
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="Reference ground";floor.transform.localScale=Vector3.one*.8f;
        var ground=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.21f,.23f,.25f)};
        ground=BistroBuilderNativeSoleAuthor.Save(ground,Folder+"/ReferenceGround.mat");floor.GetComponent<Renderer>().sharedMaterial=ground;
        var line=new Material(ground.shader){color=new Color(.45f,.47f,.49f)};line=BistroBuilderNativeSoleAuthor.Save(line,Folder+"/ReferenceGrid.mat");
        for(int i=-3;i<=8;i++)
        {
            var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);mark.name="65cm ground interval";
            mark.transform.position=new Vector3(0,.001f,i*.65f);mark.transform.localScale=new Vector3(5,.001f,.012f);mark.GetComponent<Renderer>().sharedMaterial=line;
        }
        camera=new GameObject("Reference camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.25f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.09f,.11f,.13f);
        var light=new GameObject("Reference key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.5f;light.transform.rotation=Quaternion.Euler(45,-35,0);
        RenderSettings.ambientLight=Color.gray;
        }
        var texture=new RenderTexture(640,640,24);var image=new Texture2D(640,640,TextureFormat.RGB24,false);var old=RenderTexture.active;
        Directory.CreateDirectory(Output+"/"+label);
        try
        {
            camera.targetTexture=texture;
            for(int frame=1;frame<=81;frame++)
            {
                actor.transform.position=Vector3.forward*((frame-1)*.0325f);
                pose.SetNormalizedTime((frame-1)/80f);pose.ApplyNow();
                var contactRig=actor.GetComponent<BistroBuilderNativeContactRig>();if(contactRig!=null && !contactRig.ApplyNow())throw new Exception(contactRig.Error);
                camera.transform.position=actor.transform.position+new Vector3(-3,2.2f,4.15f);camera.transform.LookAt(actor.transform.position+Vector3.up*1.02f);
                camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();
                File.WriteAllBytes(Output+"/"+label+"/"+label+"_"+frame.ToString("D4")+".png",image.EncodeToPNG());
            }
        }
        finally{camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(texture);}
        camera.transform.position=new Vector3(-3,2.2f,4.15f);camera.transform.LookAt(Vector3.up*1.02f);
    }
    // A genuine baseline on the original service mesh with no sole/IK correction.
    public static void RenderComparison()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/WaiterNativeWalk_Review_20261027.unity");
            var pose=UnityEngine.Object.FindFirstObjectByType<BistroBuilderNativePosePlayer>();
            var actor=pose.gameObject;var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.forceMatrixRecalculationPerRender=true;skin.updateWhenOffscreen=true;
            foreach(var mark in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if(mark.name=="65cm ground interval")mark.position=new Vector3(mark.position.x,.001f,mark.position.z);
            RenderReferenceWalk(actor,pose,"UnityWalk",true);
            UnityEngine.Object.DestroyImmediate(actor.GetComponent<BistroBuilderNativeContactRig>());
            var original=AssetDatabase.LoadAssetAtPath<GameObject>(Service+"/Waiter_Serve.fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            var data=UnityEngine.Object.Instantiate(pose.clip);data.sourceMesh=original;skin.sharedMesh=original;pose.clip=data;pose.Bind();
            MeasureBaseline(actor,pose,skin);
            RenderReferenceWalk(actor,pose,"UnityWalkBefore",true);
            Debug.Log("WAITER_WALK_COMPARISON|PASS|81 before and 81 after frames; identical reference travel and camera");
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception error){Debug.LogException(error);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }
    static void MeasureBaseline(GameObject actor,BistroBuilderNativePosePlayer pose,SkinnedMeshRenderer skin)
    {
        var result=new Report{bindGeometryCompatible=true,humanAvatar=actor.GetComponent<Animator>().isHuman,
            scope="Negative control: original mesh weights and native FK, without sole/contact correction. Same reference travel and thresholds as the corrected walk."};
        actor.transform.position=Vector3.zero;
        var feet=FootMembers(skin);var members=BistroBuilderNativeMotionReview.Members(skin);
        var references=new Dictionary<string,Dictionary<int,Vector2>>();var mesh=new Mesh();var vertices=new List<Vector3>();
        try
        {
            for(int sample=0;sample<161;sample++)
            {
                float frame=sample*.5f;pose.SetNormalizedTime(frame/80);pose.ApplyNow();skin.BakeMesh(mesh,true);mesh.GetVertices(vertices);var matrix=skin.localToWorldMatrix;
                result.minimumSoleMm=Mathf.Min(result.minimumSoleMm,members[2].Min(i=>matrix.MultiplyPoint3x4(vertices[i]).y)*1000);
                if(sample%2!=0){result.halfFrames++;continue;}result.integerFrames++;
                foreach(string side in new[]{"Left","Right"})
                {
                    float offset=side=="Left"?0:.5f,time=frame/40-offset,phase=time-Mathf.Floor(time);if(phase<.10f || phase>.42f)continue;
                    float anchor=1.3f*(Mathf.Floor(time)+offset)+.325f;var travel=Vector3.forward*(frame*.0325f-anchor);
                    if(!references.ContainsKey(side))references[side]=feet[side].Where(i=>matrix.MultiplyPoint3x4(vertices[i]).y<.0025f).ToDictionary(i=>i,i=>XZ(matrix.MultiplyPoint3x4(vertices[i])+travel));
                    if(references[side].Count==0)throw new Exception("No original sole reference vertices.");
                    foreach(var row in references[side])result.maximumFlatStanceDriftMm=Mathf.Max(result.maximumFlatStanceDriftMm,Vector2.Distance(row.Value,XZ(matrix.MultiplyPoint3x4(vertices[row.Key])+travel))*1000);
                    result.flatStanceSamples++;
                }
            }
            result.minimumForwardKneeOffsetMm=0;
            result.passed=result.maximumFlatStanceDriftMm<=2 && result.minimumSoleMm>=-.2f;
            File.WriteAllText(Output+"/UnityWalkBeforeValidation_20261027.json",JsonUtility.ToJson(result,true));
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
    }
    static Dictionary<string,List<int>> FootMembers(SkinnedMeshRenderer body)
    {
        var result=new Dictionary<string,List<int>>{{"Left",new List<int>()},{"Right",new List<int>()}};
        using(var counts=body.sharedMesh.GetBonesPerVertex())using(var weights=body.sharedMesh.GetAllBoneWeights())
        {
            int cursor=0;
            for(int vertex=0;vertex<counts.Length;vertex++)
            {
                float left=0,right=0;
                for(int i=0;i<counts[vertex];i++){var w=weights[cursor++];string name=body.bones[w.boneIndex].name;if(name.Contains("Foot")||name.Contains("Toe")){if(name.Contains("Left"))left+=w.weight;else if(name.Contains("Right"))right+=w.weight;}}
                if(left>.8f)result["Left"].Add(vertex);if(right>.8f)result["Right"].Add(vertex);
            }
        }
        return result;
    }
    static void MatchBindGeometry(SkinnedMeshRenderer source,SkinnedMeshRenderer target)
    {
        var a=source.sharedMesh;var b=target.sharedMesh;
        if(a.vertexCount!=b.vertexCount || !a.triangles.SequenceEqual(b.triangles))throw new Exception("Walk and service topology differ; do not reuse native calibration.");
        var av=a.vertices;var bv=b.vertices;var au=a.uv;var bu=b.uv;
        for(int i=0;i<av.Length;i++)if(Vector3.Distance(av[i],bv[i])>1e-6f || Vector2.Distance(au[i],bu[i])>1e-6f)throw new Exception("Walk and service rest geometry/UV differ at vertex"+i);
        var names=target.bones.Select(t=>t.name).ToArray();var map=source.bones.Select(t=>Array.IndexOf(names,t.name)).ToArray();
        for(int i=0;i<map.Length;i++)
        {
            if(map[i]<0)throw new Exception("Walk bind bone is missing in the service actor.");
            for(int j=0;j<16;j++)if(Mathf.Abs(a.bindposes[i][j]-b.bindposes[map[i]][j])>1e-4f)throw new Exception("Walk and service bindposes differ.");
        }
        using(var ac=a.GetBonesPerVertex())using(var bc=b.GetBonesPerVertex())using(var aw=a.GetAllBoneWeights())using(var bw=b.GetAllBoneWeights())
        {
            int ai=0,bi=0;
            for(int v=0;v<ac.Length;v++)
            {
                if(ac[v]!=bc[v])throw new Exception("Walk/service weight counts differ.");
                for(int j=0;j<ac[v];j++)
                {
                    var weight=aw[ai+j];bool found=false;
                    for(int k=0;k<bc[v];k++)if(bw[bi+k].boneIndex==map[weight.boneIndex] && Mathf.Abs(bw[bi+k].weight-weight.weight)<1e-6f)found=true;
                    if(!found)throw new Exception("Walk/service skin weights differ.");
                }
                ai+=ac[v];bi+=bc[v];
            }
        }
    }
}
