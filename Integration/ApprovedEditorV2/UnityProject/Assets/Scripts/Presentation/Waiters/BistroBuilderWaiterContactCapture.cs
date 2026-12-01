#if UNITY_EDITOR
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Native evaluated geometry for Blender contact review; excluded from builds.</summary>
public static class BistroBuilderWaiterContactCapture
{
    public static void Export(string path)
    {
        var text = new StringBuilder(12000000);
        text.AppendLine("# BistroBuilder evaluated Unity geometry, metres; Blender X,-Z,Y conversion.");
        int offset = 1;
        foreach (var skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
        {
            if (!skin.enabled || !skin.gameObject.activeInHierarchy) continue;
            var mesh = new Mesh(); skin.BakeMesh(mesh, true);
            Debug.Log("CONTACT_SKIN_CAPTURE|transform=" + skin.transform.lossyScale + "|mesh=" + mesh.bounds + "|renderer=" + skin.bounds);
            Append(mesh, skin.transform, skin.name); Object.Destroy(mesh);
        }
        foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled || !filter.gameObject.activeInHierarchy || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
            Append(filter.sharedMesh, filter.transform, filter.name);
        }
        File.WriteAllText(path, text.ToString());
        var actor = Object.FindFirstObjectByType<Animator>();
        var bones = new StringBuilder();
        if (actor != null && actor.isHuman)
            foreach (var bone in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand })
            {
                Transform t = actor.GetBoneTransform(bone);
                bones.AppendLine(bone + "=" + t.position.ToString("F5") + " rotation=" + t.rotation.ToString("F5"));
            }
        File.WriteAllText(path + ".bones.txt", bones.ToString());

        void Append(Mesh mesh, Transform transform, string name)
        {
            text.AppendLine("o " + name.Replace(' ', '_'));
            var vertices = mesh.vertices;
            foreach (var vertex in vertices)
            {
                Vector3 p = transform.TransformPoint(vertex);
                text.AppendFormat(CultureInfo.InvariantCulture, "v {0:F6} {1:F6} {2:F6}\n", p.x, -p.z, p.y);
            }
            foreach (var uv in mesh.uv) text.AppendFormat(CultureInfo.InvariantCulture, "vt {0:F6} {1:F6}\n", uv.x, uv.y);
            int[] triangles = mesh.triangles;
            bool hasUV = mesh.uv.Length == vertices.Length;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = offset + triangles[i], b = offset + triangles[i + 1], c = offset + triangles[i + 2];
                if (hasUV) text.AppendFormat("f {0}/{0} {1}/{1} {2}/{2}\n", a, b, c);
                else text.AppendFormat("f {0} {1} {2}\n", a, b, c);
            }
            offset += vertices.Length;
        }
    }
}
#endif
