using System.Collections.Generic;
using UnityEngine;

/// <summary>Subdivides only the finished wall faces. The edit document and colliders keep the structural wall.</summary>
internal static class BistroBuilderWallFinishRelief
{
    internal static void Apply(Mesh mesh, float pitch, float depth, HashSet<int> profileFaces)
    {
        if (profileFaces == null || profileFaces.Count == 0) return;

        var source = mesh.vertices;
        var sourceNormals = mesh.normals;
        var sourceUv = mesh.uv;
        var sourceTriangles = mesh.triangles;
        var vertices = new List<Vector3>(source.Length);
        var normals = new List<Vector3>(source.Length);
        var uv = new List<Vector2>(source.Length);
        var triangles = new List<int>(sourceTriangles.Length);
        for (int face = 0; face < sourceTriangles.Length;)
        {
            int triangleStart = face;
            int first = (sourceTriangles[face] / 4) * 4;
            face += 3;
            if (face < sourceTriangles.Length && sourceTriangles[face] / 4 == first / 4) face += 3;
            bool profiled = face - triangleStart == 6 && profileFaces.Contains(first / 4);
            bool reversed = sourceTriangles[triangleStart + 1] == first + 2;
            var axis = source[first + 1] - source[first];
            float width = axis.magnitude;
            float textureWidth = sourceUv[first + 1].x - sourceUv[first].x;
            if (!profiled || width <= .0001f || Mathf.Abs(textureWidth) <= .0001f)
            {
                int start = vertices.Count;
                for (int corner = 0; corner < 4; corner++)
                {
                    vertices.Add(source[first + corner]);
                    normals.Add(sourceNormals[first + corner]);
                    uv.Add(sourceUv[first + corner]);
                }
                for (int index = triangleStart; index < face; index++)
                    triangles.Add(start + sourceTriangles[index] - first);
                continue;
            }

            var tangent = axis / width;
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(textureWidth) * 18f / pitch), 1, 4096);
            int strip = vertices.Count;
            for (int step = 0; step <= steps; step++)
            {
                float t = step / (float)steps;
                Sample(first, first + 1, t);
                Sample(first + 3, first + 2, t);
                if (step == 0) continue;
                int start = strip + (step - 1) * 2;
                triangles.Add(start);
                triangles.Add(start + (reversed ? 3 : 2));
                triangles.Add(start + (reversed ? 2 : 3));
                triangles.Add(start);
                triangles.Add(start + (reversed ? 1 : 3));
                triangles.Add(start + (reversed ? 3 : 1));
            }

            void Sample(int left, int right, float t)
            {
                Vector2 texture = Vector2.Lerp(sourceUv[left], sourceUv[right], t);
                Vector3 normal = Vector3.Lerp(sourceNormals[left], sourceNormals[right], t).normalized;
                float phase = Mathf.Repeat(texture.x / pitch, 1f);
                float edge = Mathf.Min(phase, 1f - phase);
                const float shoulder = .206f;
                float profile = Mathf.Clamp01((edge - .014f) / shoulder);
                float offset = depth * profile * profile * (3f - 2f * profile);
                float slope = depth * 6f * profile * (1f - profile) / (pitch * shoulder);
                slope *= (phase <= .5f ? 1f : -1f) * textureWidth / width;
                vertices.Add(Vector3.Lerp(source[left], source[right], t) + normal * offset);
                normals.Add((normal - tangent * slope).normalized);
                uv.Add(texture);
            }
        }

        mesh.Clear();
        mesh.indexFormat = vertices.Count > ushort.MaxValue
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0, true);
    }
}
