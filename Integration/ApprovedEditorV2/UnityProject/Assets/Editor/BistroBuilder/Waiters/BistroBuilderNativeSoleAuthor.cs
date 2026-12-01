using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

/// <summary>Calibrates rigid shoe soles and native foot targets on a copied mesh.
/// Rest vertices, normals, UVs, bindposes and hierarchy stay unchanged.</summary>
public static class BistroBuilderNativeSoleAuthor
{
    public static Mesh RigidSoles(SkinnedMeshRenderer skin,string folder)
    {
        var source=skin.sharedMesh;var mesh=UnityEngine.Object.Instantiate(source);mesh.name="Waiter_RigidSoles";
        var vertices=mesh.vertices;var binds=mesh.bindposes;var names=skin.bones.Select(t=>t.name).ToArray();
        int[] foot={Array.FindIndex(names,n=>n.EndsWith("LeftFoot")),Array.FindIndex(names,n=>n.EndsWith("RightFoot"))};
        int[] toe={Array.FindIndex(names,n=>n.EndsWith("LeftToeBase")),Array.FindIndex(names,n=>n.EndsWith("RightToeBase"))};
        if(foot.Any(i=>i<0)||toe.Any(i=>i<0))throw new Exception("Calibrate the shoe bones before redistributing weights.");
        Vector3[] anchors=foot.Select(i=>skin.localToWorldMatrix.MultiplyPoint3x4(binds[i].inverse.MultiplyPoint3x4(Vector3.zero))).ToArray();
        var output=new List<BoneWeight1>();var countsOut=new byte[mesh.vertexCount];int changed=0;
        using(var counts=source.GetBonesPerVertex())using(var weights=source.GetAllBoneWeights())
        {
            int cursor=0;
            for(int v=0;v<vertices.Length;v++)
            {
                var values=new Dictionary<int,float>();for(int j=0;j<counts[v];j++){var w=weights[cursor++];values[w.boneIndex]=w.weight;}
                float[] totals={Weight(values,foot[0])+Weight(values,toe[0]),Weight(values,foot[1])+Weight(values,toe[1])};
                int side=totals[0]>totals[1]?0:1;
                Vector3 point=skin.localToWorldMatrix.MultiplyPoint3x4(vertices[v]);
                float blend=totals[side]>.15f?Mathf.SmoothStep(0,1,Mathf.InverseLerp(anchors[side].y+.025f,anchors[side].y-.035f,point.y)):0;
                if(blend>0)
                {
                    float total=values.Values.Sum(),ratio=Weight(values,foot[side])/totals[side];
                    foreach(int key in values.Keys.ToArray())values[key]*=1-blend;
                    values[foot[side]]=Weight(values,foot[side])+total*blend*ratio;
                    values[toe[side]]=Weight(values,toe[side])+total*blend*(1-ratio);changed++;
                }
                var active=values.Where(p=>p.Value>1e-8f).OrderByDescending(p=>p.Value).ToArray();countsOut[v]=(byte)active.Length;
                foreach(var row in active)output.Add(new BoneWeight1{boneIndex=row.Key,weight=row.Value});
            }
        }
        using(var counts=new NativeArray<byte>(countsOut,Allocator.Temp))using(var weights=new NativeArray<BoneWeight1>(output.ToArray(),Allocator.Temp))mesh.SetBoneWeights(counts,weights);
        if(!mesh.vertices.SequenceEqual(source.vertices) || !mesh.triangles.SequenceEqual(source.triangles) || !mesh.uv.SequenceEqual(source.uv) || !mesh.bindposes.SequenceEqual(source.bindposes))throw new Exception("Sole calibration changed rest geometry.");
        mesh=Save(mesh,folder+"/RigidSoles.asset");Debug.Log("NATIVE_RIGID_SOLES|vertices="+changed+"|rest geometry unchanged");return mesh;
    }
    // Keep asset identities stable when recalibrating a previously reviewed character.
    public static T Save<T>(T value,string path) where T:UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing==null){AssetDatabase.CreateAsset(value,path);return value;}
        EditorUtility.CopySerialized(value,existing);EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(value);return existing;
    }
    static float Weight(Dictionary<int,float> values,int index)=>values.TryGetValue(index,out float value)?value:0;
    public static BistroBuilderNativeContactClip Capture(GameObject actor,BistroBuilderNativePosePlayer pose,string folder,bool walking)
    {
        var animator=actor.GetComponent<Animator>();var data=ScriptableObject.CreateInstance<BistroBuilderNativeContactClip>();data.pose=pose.clip;data.walking=walking;
        data.hipsPath=AnimationUtility.CalculateTransformPath(animator.GetBoneTransform(HumanBodyBones.Hips),actor.transform);
        data.feet=new[]{Definition(actor,animator,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot),Definition(actor,animator,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot)};
        data.hands=new[]{Definition(actor,animator,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand),Definition(actor,animator,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand)};
        foreach(var foot in data.feet){foot.positions=new Vector3[data.pose.frameCount];foot.rotations=new Quaternion[data.pose.frameCount];}
        var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();var points=new List<Vector3>();
        var members=new[]{new List<int>(),new List<int>()};
        using(var counts=skin.sharedMesh.GetBonesPerVertex())using(var weights=skin.sharedMesh.GetAllBoneWeights())
        {
            int cursor=0;
            for(int v=0;v<counts.Length;v++)
            {
                float left=0,right=0;
                for(int j=0;j<counts[v];j++){var w=weights[cursor++];string name=skin.bones[w.boneIndex].name;if(name.Contains("Foot")||name.Contains("Toe")){if(name.Contains("Left"))left+=w.weight;else right+=w.weight;}}
                if(left>.8f)members[0].Add(v);if(right>.8f)members[1].Add(v);
            }
        }
        try
        {
            for(int frame=0;frame<data.pose.frameCount;frame++)
            {
                pose.SetNormalizedTime(frame/(float)(data.pose.frameCount-1));pose.ApplyNow();skin.BakeMesh(mesh,true);mesh.GetVertices(points);
                if(points.Count!=skin.sharedMesh.vertexCount)throw new Exception("Foot calibration bake returned "+points.Count+" vertices; expected "+skin.sharedMesh.vertexCount+" at frame "+(frame+1));
                for(int side=0;side<2;side++)
                {
                    var end=actor.transform.Find(data.feet[side].endPath);
                    float minimum=members[side].Min(i=>skin.localToWorldMatrix.MultiplyPoint3x4(points[i]).y);
                    float phase=walking?Mathf.Repeat(frame/(float)data.cycleFrames-(side==0?0:.5f),1):0;
                    float sole=.0005f+(phase>.56f?data.swingClearance*Mathf.Pow(Mathf.Sin(Mathf.PI*(phase-.56f)/.44f),2):0);
                    data.feet[side].positions[frame]=actor.transform.InverseTransformPoint(end.position+Vector3.up*(actor.transform.position.y+sole-minimum));
                    data.feet[side].rotations[frame]=Quaternion.Inverse(actor.transform.rotation)*end.rotation;
                }
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);}
        data=Save(data,folder+(walking?"/WalkContacts.asset":"/ServiceContacts.asset"));
        File.WriteAllText(folder+(walking?"/WalkContacts.json":"/ServiceContacts.json"),JsonUtility.ToJson(data,true));return data;
    }
    static BistroBuilderNativeContactChain Definition(GameObject actor,Animator animator,HumanBodyBones upper,HumanBodyBones middle,HumanBodyBones end)
    {return new BistroBuilderNativeContactChain{upperPath=AnimationUtility.CalculateTransformPath(animator.GetBoneTransform(upper),actor.transform),middlePath=AnimationUtility.CalculateTransformPath(animator.GetBoneTransform(middle),actor.transform),endPath=AnimationUtility.CalculateTransformPath(animator.GetBoneTransform(end),actor.transform)};}
}
