using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Niveles de detalle automáticos (Mesh LOD de Unity 6.3) para las mallas pesadas de la escena, solo dentro de la build:
/// de cerca se ve el modelo original y, según se aleja la cámara, Unity dibuja versiones con menos triángulos.
/// No modifica ningún asset ni la escena del proyecto: trabaja sobre copias que se guardan en la build.
/// </summary>
public sealed class BistroBuilderBuildMeshLods : IProcessSceneWithReport
{
    private const int MinimumTriangles = 2500;
    public int callbackOrder => 50;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null) return;
        var copies = new Dictionary<Mesh, Mesh>();
        var weight = new Dictionary<Mesh, long>(); long total = 0; int replaced = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || filter.GetComponent<MeshRenderer>() == null) continue;
                long triangles = 0; for (int i = 0; i < mesh.subMeshCount; i++) if (mesh.GetTopology(i) == MeshTopology.Triangles) triangles += mesh.GetIndexCount(i) / 3;
                total += triangles; weight.TryGetValue(mesh, out long sum); weight[mesh] = sum + triangles;
                if (triangles < MinimumTriangles || mesh.lodCount > 1) continue;
                if (!copies.TryGetValue(mesh, out Mesh copy))
                {
                    copy = Object.Instantiate(mesh); copy.name = mesh.name + "_LOD";
                    try { MeshLodUtility.GenerateMeshLods(copy, -1); }
                    catch (System.Exception error) { Debug.LogWarning("BUILD_MESH_LODS|" + mesh.name + ": " + error.Message); copy = null; }
                    copies[mesh] = copy;
                }
                if (copy == null) continue;
                filter.sharedMesh = copy; replaced++;
            }
        var text = new StringBuilder("BUILD_MESH_LODS|" + scene.name + "|triangulos=" + total + "|mallas=" + copies.Count + "|objetos=" + replaced);
        foreach (var pair in weight.OrderByDescending(p => p.Value).Take(18))
            text.Append("\nBUILD_MESH_LODS|  ").Append(pair.Key != null ? pair.Key.name : "?").Append(' ').Append(pair.Value).Append(" niveles=")
                .Append(copies.TryGetValue(pair.Key, out Mesh c) && c != null ? c.lodCount : pair.Key.lodCount);
        Debug.Log(text.ToString());
    }

    /// <summary>Lo mismo para los camareros (121.000 vértices cada uno), en la importación del modelo.</summary>
    public static void EnableWaiterLods()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Characters" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.Contains("MeshyWait")) continue;
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer) || importer.generateMeshLods) continue;
            importer.generateMeshLods = true; importer.SaveAndReimport();
            Debug.Log("BUILD_MESH_LODS|camarero|" + path);
        }
    }
}
