using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

/// <summary>Imports an isolated native take, verifies engine skin and creates a playable review scene.</summary>
public static class BistroBuilderNativeMotionReview
{
    static string Folder;
    static string Fbx => Folder + "/Waiter_Serve.fbx";
    static string ScenePath;
    static string FilmPrefix,ValidationName;
    const string Output = "output/WaiterMotion_20261022";
    static BistroBuilderNativePoseClip NativePoses;
    static Transform[] CaptureNodes;
    [Serializable] public class Segment { public float ar, az, br, bz; }
    [Serializable] public class Sample { public int frame; public float[] positions, plate, tray; }
    [Serializable] public class Expected { public int fps, frame_count; public int[] grasp_frames; public string[] bone_names; public Sample[] samples; public Segment[] segments; public float[] table_bounds; }
    [Serializable] public class TableGeneral { public float width_m,depth_m,height_m; }
    [Serializable] public class TableFamily { public float tabletop_thickness_m,table_leg_thickness_m,table_apron_height_m; }
    [Serializable] public class Families { public TableFamily table; }
    [Serializable] public class TableRecipe { public TableGeneral general; public Families families; }
    [Serializable] public class ModeResult
    {
        public string mode, sampling; public bool avatarValid, avatarHuman, passed; public float maxBoneErrorMm;
        public float minimumSoleMm = float.PositiveInfinity, minimumContactGapMm = float.PositiveInfinity;
        public float maximumContactGapMm, maximumTrayPenetrationMm; public int testedFrames, meshVertices;
        public List<string> failures = new List<string>();
    }
    [Serializable] public class Report { public string scene, fbx; public bool nativePlaybackPassed; public List<ModeResult> modes = new List<ModeResult>(); public string scope; }

    [MenuItem("Bistro Builder/Waiters/Review native serve and clear")]
    public static void Run() => RunReview(false);
    [MenuItem("Bistro Builder/Waiters/Review fluid service with furniture binding")]
    public static void RunFluid() => RunReview(true);
    static void RunReview(bool fluid)
    {
        Folder=fluid?"Assets/Art/Characters/WaiterNativeFluid_20261026":"Assets/Art/Characters/WaiterNativeReview_20261026";
        ScenePath=fluid?"Assets/Scenes/WaiterNativeFluid_Review_20261026.unity":"Assets/Scenes/WaiterNativeMotion_Review_20261026.unity";
        FilmPrefix=fluid?"UnityFluid":"Unity";
        ValidationName=fluid?"UnityFluidValidation_20261026.json":"UnityNativeValidation_20261026.json";
        Directory.CreateDirectory(Output);
        var report = new Report { scene = ScenePath, fbx = Fbx,
            scope = "Engine Playables and skinned-vertex checks at every integer and half frame. Restaurant automatic flow and uncalibrated furniture not certified." };
        try
        {
            AssetDatabase.Refresh();
            Configure(Fbx, false, true);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var serve = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var generic = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<Avatar>().FirstOrDefault();
            var expected = JsonUtility.FromJson<Expected>(File.ReadAllText(Folder + "/expected.json"));
            if (expected.segments == null || expected.segments.Length == 0) throw new Exception("Missing lathe profile");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var actor = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            var animator = actor.GetComponent<Animator>() ?? actor.AddComponent<Animator>();
            animator.avatar = generic;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var body = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            body.updateWhenOffscreen = true;
            // Camera.Render is called repeatedly within one editor update for this capture.
            body.forceMatrixRecalculationPerRender = true;
            SetMaterials(actor);
            PrepareNativePoseCapture(actor,expected);
            report.modes.Add(Check(actor, animator, serve, expected, "Generic"));
            string humanPath = Folder + "/Waiter_HumanAvatar.fbx";
            if (!File.Exists(humanPath)) AssetDatabase.CopyAsset(Fbx, humanPath);
            Configure(humanPath, true, true);
            var human = AssetDatabase.LoadAllAssetsAtPath(humanPath).OfType<Avatar>().FirstOrDefault();
            if (human != null && human.isValid && human.isHuman)
            {
                animator.avatar = human; animator.Rebind();
                var humanServe = AssetDatabase.LoadAllAssetsAtPath(humanPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                var humanResult = Check(actor, animator, humanServe, expected, "Humanoid imported native take");
                report.modes.Add(humanResult);
                if (humanResult.passed) serve = humanServe;
                else
                {
                    var correction=actor.AddComponent<BistroBuilderNativePosePlayer>();correction.enabled=false;correction.clip=NativePoses;correction.Bind();
                    var correctedResult=Check(actor,animator,humanServe,expected,"Humanoid with preserved native joint poses",correction);
                    report.modes.Add(correctedResult);
                    if(correctedResult.passed)
                    {
                        var half=Check(actor,animator,humanServe,expected,"Humanoid native poses between keys",correction,true);
                        report.modes.Add(half);correctedResult.passed=half.passed;
                        if(half.passed)serve=humanServe;
                    }
                }
            }
            var best = report.modes.LastOrDefault(r => r.passed && r.avatarHuman);
            if (best == null) throw new Exception("Native engine contact validation failed");
            animator.avatar = best.avatarHuman ? human : generic; animator.Rebind();
            var defaultProfile=Resources.Load<BistroBuilderWaiterServiceProfile>(BistroBuilderWaiterServiceProfile.ResourcePath);
            if(defaultProfile!=null)animator.runtimeAnimatorController=defaultProfile.controller;
            var adapter=actor.AddComponent<BistroBuilderCharacterRigAdapter>();
            if(!adapter.EnsureRuntimeRig(out string rigError))throw new Exception(rigError);
            adapter.SetServiceContactOwnership(true);
            var clear = Reverse(serve);
            var nativePlayer=actor.GetComponent<BistroBuilderNativePosePlayer>();
            CheckReverse(actor, animator, clear, expected,nativePlayer);
            var serveRecipe=CreateRecipe(serve,false);var clearRecipe=CreateRecipe(clear,true);
            var recipePlayer=actor.AddComponent<BistroBuilderMotionRecipePlayerV1>();recipePlayer.ConfigureRuntime(animator,null);
            CheckRecipePlayer(actor,recipePlayer,serveRecipe,expected,false);
            CheckRecipePlayer(actor,recipePlayer,clearRecipe,expected,true);
            var player = actor.AddComponent<BistroBuilderNativeMotionReviewPlayer>();
            player.enabled = false; player.animator = animator; player.serve = serve; player.clear = clear;
            player.nativePose=nativePlayer;
            player.recipePlayer=recipePlayer;player.serveRecipe=serveRecipe;player.clearRecipe=clearRecipe;
            CreateTable(expected);
            if(fluid)BistroBuilderNativeFurnitureReview.ConfigureAndCheck(actor,nativePlayer,recipePlayer,serveRecipe,clearRecipe,player,Folder);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Review floor"; floor.transform.localScale = Vector3.one * .6f;
            var camera = new GameObject("Review camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(-3, 2.7f, 4.15f); camera.transform.LookAt(new Vector3(0, 1, .35f));
            camera.orthographic = true; camera.orthographicSize = 1.4f; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f,.14f,.16f);
            var light = new GameObject("Review light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.5f; light.transform.rotation = Quaternion.Euler(45,-35,0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.6f,.6f,.6f);
            float placementTime=(expected.grasp_frames[1]-1f)/(expected.frame_count-1);
            serve.SampleAnimation(actor, placementTime*serve.length);
            if(nativePlayer!=null){nativePlayer.weight=1;nativePlayer.SetNormalizedTime(placementTime);nativePlayer.ApplyNow();}
            if(fluid)
            {
                BistroBuilderNativeFurnitureReview.BeginMovie(actor,false);
                nativePlayer.SetNormalizedTime(placementTime);nativePlayer.ApplyNow();
                BistroBuilderNativeFurnitureReview.ApplyMovie(actor);
            }
            Capture(camera, Output + "/"+FilmPrefix+"_Serve_Placement_20261026.png");
            RenderNativeMovies(camera,actor,animator,serve,clear,nativePlayer);
            serve.SampleAnimation(actor, 0);
            if(nativePlayer!=null){nativePlayer.SetNormalizedTime(0);nativePlayer.ApplyNow();nativePlayer.enabled=true;}
            player.enabled = true;
            EditorSceneManager.SaveScene(scene, ScenePath);
            if(!fluid)PrefabUtility.SaveAsPrefabAsset(actor, Folder + "/WaiterNativeReview.prefab");
            AssetDatabase.SaveAssets();
            report.nativePlaybackPassed=true;
            File.WriteAllText(Output + "/"+ValidationName, JsonUtility.ToJson(report, true));
            Debug.Log("WAITER_NATIVE_REVIEW|PASS|" + ScenePath);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText(Output + "/"+ValidationName, JsonUtility.ToJson(report, true));
            Debug.LogException(error); if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
        }
    }
    public static void RunRegressionFromCommandLine()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            BistroBuilderWaiterServiceTests.Run();
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        catch(Exception error){Debug.LogException(error);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
    }
    static void Configure(string path, bool human, bool animation)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new Exception("FBX importer missing: " + path);
        importer.animationType = human ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = animation; importer.isReadable = true; importer.optimizeGameObjects = false;
        importer.importBlendShapes = false; importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.skinWeights = ModelImporterSkinWeights.Custom; importer.maxBonesPerVertex = 32; importer.minBoneWeight = 0f;
        importer.optimizeMeshPolygons = false; importer.optimizeMeshVertices = false;
        if (animation)
        {
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.name = "NativeServe"; clip.loopTime = false; clip.loopPose = false; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true; clip.keepOriginalOrientation = true; clip.lockRootRotation = true; clip.lockRootPositionXZ = true; clip.lockRootHeightY = true; }
            importer.clipAnimations = clips;
        }
        importer.SaveAndReimport();
    }
    static Vector3 Native(float[] values, int offset = 0) => new Vector3(-values[offset], values[offset+2], -values[offset+1]);
    static Transform Find(GameObject actor, string suffix) => actor.GetComponentsInChildren<Transform>(true).Single(t => t.name == suffix || t.name.EndsWith(":" + suffix) || t.name.EndsWith("_" + suffix));
    internal static ModeResult Check(GameObject actor, Animator animator, AnimationClip clip, Expected expected, string mode,BistroBuilderNativePosePlayer correction=null,bool halfFrames=false,BistroBuilderNativeContactRig contacts=null)
    {
        var result = new ModeResult { mode = mode, sampling=halfFrames?"half frames":"integer frames",avatarValid = animator.avatar != null && animator.avatar.isValid, avatarHuman = animator.isHuman };
        int sampleCount=halfFrames?expected.frame_count-1:expected.frame_count;
        var bones = expected.bone_names.Select(n => Find(actor,n)).ToArray();
        var plate = Find(actor, "NativePlate"); var tray = Find(actor,"NativeTray");
        var body = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        result.meshVertices = body.sharedMesh.vertexCount;
        var members = Members(body);
        var vertices = new List<Vector3>(result.meshVertices); var mesh = new Mesh();
        var graph = PlayableGraph.Create("Native contact validation");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var playable = AnimationClipPlayable.Create(graph,clip); playable.SetSpeed(0); playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
        AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(playable); graph.Play();
        try
        {
            for (int frame=1; frame<=sampleCount; frame++)
            {
                float authoredFrame=frame+(halfFrames ? .5f : 0f);
                playable.SetTime((authoredFrame-1f)/expected.fps); graph.Evaluate(0);
                if(correction!=null){correction.SetNormalizedTime((authoredFrame-1f)/(expected.frame_count-1));correction.ApplyNow();}
                if(mode=="Generic")CaptureNativePose(frame);
                var sample = halfFrames?null:expected.samples.FirstOrDefault(s=>s.frame==frame);
                if (sample != null)
                    for (int i=0;i<bones.Length;i++) result.maxBoneErrorMm = Mathf.Max(result.maxBoneErrorMm,Vector3.Distance(bones[i].position,Native(sample.positions,i*3))*1000);
                if (result.maxBoneErrorMm > 2f) { result.failures.Add("Bone reproduction exceeds2mm at frame" + frame + ": " + result.maxBoneErrorMm); break; }
                if(contacts!=null && !contacts.ApplyNow()){result.failures.Add(contacts.Error);break;}
                if(frame==1)
                {
                    body.BakeMesh(mesh,false);var unscaled=mesh.bounds;
                    body.BakeMesh(mesh,true);var scaled=mesh.bounds;
                    int vertex=members[0][0],cursor=0;Vector3 cpu=Vector3.zero;
                    using(var counts=body.sharedMesh.GetBonesPerVertex())
                    using(var weights=body.sharedMesh.GetAllBoneWeights())
                    {
                        for(int i=0;i<vertex;i++)cursor+=counts[i];var p=body.sharedMesh.vertices[vertex];var binds=body.sharedMesh.bindposes;
                        for(int i=0;i<counts[vertex];i++){var w=weights[cursor++];cpu+=(body.bones[w.boneIndex].localToWorldMatrix*binds[w.boneIndex]).MultiplyPoint3x4(p)*w.weight;}
                    }
                    Debug.Log("NATIVE_SKIN_DIAG|mode="+mode+"|scale="+body.transform.lossyScale+"|source="+body.sharedMesh.bounds+"|bakeFalse="+unscaled+"|bakeTrue="+scaled+"|renderer="+body.bounds+"|cpuVertex="+cpu);
                }
                body.BakeMesh(mesh,true); mesh.GetVertices(vertices); var matrix = body.localToWorldMatrix;
                float gap = float.PositiveInfinity, sole = float.PositiveInfinity, leftTop = float.NegativeInfinity;
                bool tableCross = false;
                foreach (int index in members[0])
                {
                    Vector3 p = matrix.MultiplyPoint3x4(vertices[index]);
                    float distance = SignedPlate(p-plate.position,expected.segments); gap=Mathf.Min(gap,distance);
                    if (distance < -.0002f) result.failures.Add("Hand inside plate at frame" + frame);
                    if (p.x>-.4f && p.x<.8f && p.z>.36f && p.z<1.08f && p.y<.7498f) tableCross=true;
                }
                if(tableCross) result.failures.Add("Hand below table at frame" + frame);
                foreach(int index in members[1]) leftTop=Mathf.Max(leftTop,matrix.MultiplyPoint3x4(vertices[index]).y);
                foreach(int index in members[2]) sole=Mathf.Min(sole,matrix.MultiplyPoint3x4(vertices[index]).y);
                float trayBase=tray.GetComponent<Renderer>().bounds.min.y;
                result.maximumTrayPenetrationMm=Mathf.Max(result.maximumTrayPenetrationMm,(leftTop-trayBase)*1000);
                result.minimumSoleMm=Mathf.Min(result.minimumSoleMm,sole*1000);
                if(leftTop>trayBase+.0002f)result.failures.Add("Left hand crosses tray at frame"+frame);
                if(sole<-.0002f)result.failures.Add("Sole below floor at frame"+frame);
                if(authoredFrame>=expected.grasp_frames[0] && authoredFrame<=expected.grasp_frames[1])
                {
                    result.minimumContactGapMm=Mathf.Min(result.minimumContactGapMm,gap*1000);
                    result.maximumContactGapMm=Mathf.Max(result.maximumContactGapMm,gap*1000);
                    if(gap>.003f)result.failures.Add("Plate grasp gap exceeds3mm at frame"+frame);
                }
                result.testedFrames++;
            }
        }
        finally { graph.Destroy(); UnityEngine.Object.DestroyImmediate(mesh); }
        if(result.testedFrames==0){result.minimumSoleMm=0;result.minimumContactGapMm=0;}
        result.passed=result.testedFrames==sampleCount && result.failures.Count==0 && result.maxBoneErrorMm<=2;
        Debug.Log("WAITER_NATIVE_MODE|" + JsonUtility.ToJson(result)); return result;
    }
    internal static List<int>[] Members(SkinnedMeshRenderer body)
    {
        var lists = new[]{new List<int>(),new List<int>(),new List<int>()};
        using(var counts=body.sharedMesh.GetBonesPerVertex())
        using(var weights=body.sharedMesh.GetAllBoneWeights())
        {
            int cursor=0;
            for(int vertex=0;vertex<counts.Length;vertex++)
            {
                float right=0,left=0,feet=0;
                for(int j=0;j<counts[vertex];j++)
                {
                    var weight=weights[cursor++];string name=body.bones[weight.boneIndex].name;
                    if(name.Contains("RightHand"))right+=weight.weight;
                    if(name.Contains("LeftHand"))left+=weight.weight;
                    if(name.Contains("Foot") || name.Contains("Toe"))feet+=weight.weight;
                }
                if(right>.8f)lists[0].Add(vertex);if(left>.8f)lists[1].Add(vertex);if(feet>.8f)lists[2].Add(vertex);
            }
        }
        if(lists.Any(l=>l.Count==0))throw new Exception("Weighted hand/foot regions missing");
        return lists;
    }
    static float SignedPlate(Vector3 p, Segment[] segments)
    {
        float r=new Vector2(p.x,p.z).magnitude,z=p.y,minimum=float.PositiveInfinity;bool inside=false;
        foreach(var s in segments)
        {
            float dr=s.br-s.ar,dz=s.bz-s.az,t=Mathf.Clamp01(((r-s.ar)*dr+(z-s.az)*dz)/(dr*dr+dz*dz));
            minimum=Mathf.Min(minimum,new Vector2(r-s.ar-dr*t,z-s.az-dz*t).magnitude);
            if((s.az>z)!=(s.bz>z) && r<s.ar+(s.br-s.ar)*(z-s.az)/(s.bz-s.az))inside=!inside;
        }
        return inside?-minimum:minimum;
    }
    static AnimationClip Reverse(AnimationClip source)
    {
        string path=Folder+"/NativeClear.anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.ClearCurves();clip.name="NativeClear";clip.frameRate=source.frameRate;
        foreach(var binding in AnimationUtility.GetCurveBindings(source))
        {
            var curve=AnimationUtility.GetEditorCurve(source,binding);
            var keys=curve.keys.Reverse().Select(k=>new Keyframe(source.length-k.time,k.value,-k.outTangent,-k.inTangent,k.outWeight,k.inWeight){weightedMode=k.weightedMode}).ToArray();
            AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(keys));
        }
        clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);return clip;
    }
    static void PrepareNativePoseCapture(GameObject actor,Expected expected)
    {
        string path=Folder+"/NativeServePoses.asset";
        NativePoses=AssetDatabase.LoadAssetAtPath<BistroBuilderNativePoseClip>(path);
        if(NativePoses==null){NativePoses=ScriptableObject.CreateInstance<BistroBuilderNativePoseClip>();AssetDatabase.CreateAsset(NativePoses,path);}
        CaptureNodes=actor.GetComponentsInChildren<Transform>(true).Where(t=>t!=actor.transform).ToArray();
        NativePoses.paths=CaptureNodes.Select(t=>AnimationUtility.CalculateTransformPath(t,actor.transform)).ToArray();
        NativePoses.frameRate=expected.fps;NativePoses.frameCount=expected.frame_count;
        NativePoses.sourceMesh=actor.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
        int length=CaptureNodes.Length*expected.frame_count;
        NativePoses.positions=new Vector3[length];NativePoses.rotations=new Quaternion[length];NativePoses.scales=new Vector3[length];
    }
    static void CaptureNativePose(int frame)
    {
        int offset=(frame-1)*CaptureNodes.Length;
        for(int i=0;i<CaptureNodes.Length;i++)
        {
            NativePoses.positions[offset+i]=CaptureNodes[i].localPosition;
            NativePoses.rotations[offset+i]=CaptureNodes[i].localRotation;
            NativePoses.scales[offset+i]=CaptureNodes[i].localScale;
        }
        EditorUtility.SetDirty(NativePoses);
    }
    static BistroBuilderMotionRecipe CreateRecipe(AnimationClip clip,bool reversed)
    {
        string path=Folder+(reversed?"/ClearRecipe.asset":"/ServeRecipe.asset");
        var recipe=AssetDatabase.LoadAssetAtPath<BistroBuilderMotionRecipe>(path);
        if(recipe==null){recipe=ScriptableObject.CreateInstance<BistroBuilderMotionRecipe>();AssetDatabase.CreateAsset(recipe,path);}
        var variant=new BistroBuilderMotionRecipeVariant();
        variant.ConfigureForEditor("native",clip,"",0,null,false,1,BistroBuilderAnimationQualityTier.Q1,.25f);
        variant.ConfigureNativePoseForEditor(NativePoses,reversed);
        recipe.ConfigureForEditor(reversed?"review.waiter.native.clear":"review.waiter.native.serve",
            BistroBuilderAnimationBodyMode.FullBody,false,.975f,false,BistroBuilderMotionInterruptPolicy.AtSafeMarker,"",
            new List<BistroBuilderMotionRecipeVariant>{variant},new List<BistroBuilderMotionSyncPoint>(),false,"",
            "bb.native.pose.v1","1.0",1,1,"Blender native authoring","Camarero_UnityReview_20261026.blend","Project character","20261026");
        if(!recipe.ValidateConfiguration(out string error))throw new Exception(error);
        EditorUtility.SetDirty(recipe);return recipe;
    }
    static void CheckRecipePlayer(GameObject actor,BistroBuilderMotionRecipePlayerV1 player,BistroBuilderMotionRecipe recipe,Expected expected,bool reverse)
    {
        var bones=expected.bone_names.Select(n=>Find(actor,n)).ToArray();
        foreach(float tempo in new[]{.75f,1f,1.25f})
        {
            if(!player.TryPlay(recipe,recipe.Variants[0],tempo,out float duration))throw new Exception("Native recipe rejected");
            if(Mathf.Abs(duration-recipe.Variants[0].Clip.length/tempo)>.001f)throw new Exception("Native recipe tempo duration mismatch");
            int previous=1;
            var samples=reverse?expected.samples.Reverse():expected.samples.AsEnumerable();
            foreach(var sample in samples)
            {
                int frame=reverse?expected.frame_count-sample.frame+1:sample.frame;
                if(!player.EvaluateForEditor((frame-previous)/(float)expected.fps/tempo))throw new Exception("Native recipe graph missing");
                previous=frame;
                for(int i=0;i<bones.Length;i++)
                    if(Vector3.Distance(bones[i].position,Native(sample.positions,i*3))>.002f)throw new Exception("Recipe pose mismatch at"+frame+", tempo"+tempo+", bone"+expected.bone_names[i]);
            }
            player.Stop();
            if(actor.GetComponent<BistroBuilderNativePosePlayer>().weight!=0)throw new Exception("Native pose ownership leaked after Stop");
        }
        Debug.Log("WAITER_NATIVE_RECIPE|PASS|"+recipe.MotionId+"|tempos=0.75,1,1.25");
    }
    static void CheckReverse(GameObject actor,Animator animator,AnimationClip clip,Expected expected,BistroBuilderNativePosePlayer correction)
    {
        var bones=expected.bone_names.Select(n=>Find(actor,n)).ToArray();
        foreach(var sample in expected.samples)
        {
            clip.SampleAnimation(actor,(expected.frame_count-sample.frame)/(float)expected.fps);
            if(correction!=null){correction.SetNormalizedTime((expected.frame_count-sample.frame)/(float)(expected.frame_count-1),true);correction.ApplyNow();}
            for(int i=0;i<bones.Length;i++)
                if(Vector3.Distance(bones[i].position,Native(sample.positions,i*3))>.002f)throw new Exception("Reversed clip mismatch at source frame"+sample.frame);
        }
    }
    static void SetMaterials(GameObject actor)
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Animation/WaiterService/MeshyWaiter.mat");
        foreach(var renderer in actor.GetComponentsInChildren<Renderer>())
        {
            string role=renderer is SkinnedMeshRenderer ? "MeshyWaiter" : renderer.name.Contains("Tray") ? "Tray" : "Plate";
            var mat=role=="MeshyWaiter"?material:AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Animation/WaiterService/"+role+".mat");
            if(mat!=null)renderer.sharedMaterials=Enumerable.Repeat(mat,renderer.sharedMaterials.Length).ToArray();
        }
    }
    static void CreateTable(Expected expected)
    {
        var recipe=JsonUtility.FromJson<TableRecipe>(File.ReadAllText("Assets/AssetStudioBB/Recipes/table_bistro_rect_01.bbrecipe.json"));
        var size=recipe.general;var family=recipe.families.table;
        if(Mathf.Abs(size.width_m-(expected.table_bounds[1]-expected.table_bounds[0]))>.0001f || Mathf.Abs(size.depth_m-(expected.table_bounds[3]-expected.table_bounds[2]))>.0001f || Mathf.Abs(size.height_m-expected.table_bounds[4])>.0001f)
            throw new Exception("The table recipe dimensions changed. Recalibrate the source contact motion.");
        var parent=new GameObject("Table from table_bistro_rect_01.bbrecipe.json");
        var wood=new Material(Shader.Find("Universal Render Pipeline/Lit"));wood.color=new Color(.43f,.26f,.12f);
        var metal=new Material(wood.shader);metal.color=new Color(.035f,.035f,.035f);
        AssetDatabase.CreateAsset(wood,Folder+"/ReviewOak.mat");AssetDatabase.CreateAsset(metal,Folder+"/ReviewMetal.mat");
        float topBase=size.height_m-family.tabletop_thickness_m,xLeg=size.width_m*.5f-.065f,zLeg=size.depth_m*.5f-.065f;
        Cube("Top",new Vector3(.2f,size.height_m-family.tabletop_thickness_m*.5f,.72f),new Vector3(size.width_m,family.tabletop_thickness_m,size.depth_m),wood,parent.transform);
        foreach(float x in new[]{-xLeg,xLeg})foreach(float z in new[]{-zLeg,zLeg})
            Cube("Leg",new Vector3(.2f+x,topBase*.5f,.72f+z),new Vector3(family.table_leg_thickness_m,topBase,family.table_leg_thickness_m),metal,parent.transform);
        foreach(float z in new[]{-zLeg,zLeg})Cube("Apron",new Vector3(.2f,topBase-family.table_apron_height_m*.5f,.72f+z),new Vector3(xLeg*2,family.table_apron_height_m,.035f),wood,parent.transform);
        foreach(float x in new[]{-xLeg,xLeg})Cube("Apron",new Vector3(.2f+x,topBase-family.table_apron_height_m*.5f,.72f),new Vector3(.035f,family.table_apron_height_m,zLeg*2),wood,parent.transform);
    }
    static void Cube(string name,Vector3 position,Vector3 scale,Material material,Transform parent)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
    }
    static void RenderNativeMovies(Camera camera,GameObject actor,Animator animator,AnimationClip serve,AnimationClip clear,BistroBuilderNativePosePlayer poses)
    {
        var rt=new RenderTexture(640,640,24);var image=new Texture2D(640,640,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try
        {
            camera.targetTexture=rt;
            for(int kind=0;kind<2;kind++)
            {
                string label=FilmPrefix+(kind==0?"Serve":"Clear"),folder=Output+"/"+label;
                Directory.CreateDirectory(folder);
                var graph=PlayableGraph.Create("Native engine review frames");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable=AnimationClipPlayable.Create(graph,kind==0?serve:clear);playable.SetSpeed(0);playable.SetApplyFootIK(false);playable.SetApplyPlayableIK(false);
                AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(playable);graph.Play();
                try
                {
                    BistroBuilderNativeFurnitureReview.BeginMovie(actor,kind==1);
                    for(int frame=1;frame<=NativePoses.frameCount;frame++)
                    {
                        playable.SetTime((frame-1f)/30);graph.Evaluate(0);
                        if(poses!=null){poses.weight=1;poses.SetNormalizedTime((frame-1f)/(NativePoses.frameCount-1),kind==1);poses.ApplyNow();}
                        BistroBuilderNativeFurnitureReview.ApplyMovie(actor);
                        camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();
                        File.WriteAllBytes(folder+"/"+label+"_"+frame.ToString("D4")+".png",image.EncodeToPNG());
                    }
                }
                finally{graph.Destroy();}
                Debug.Log("WAITER_NATIVE_RENDER|"+label+"|"+NativePoses.frameCount+" native engine frames");
            }
        }
        finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);}
    }
    static void Capture(Camera camera,string path)
    {
        var rt=new RenderTexture(960,800,24);var old=RenderTexture.active;
        var image=new Texture2D(960,800,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,960,800),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
        finally{camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(rt);}
    }
}

