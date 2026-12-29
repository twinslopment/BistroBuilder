using System;
using UnityEngine;

/// <summary>
/// La comida que va desapareciendo del plato mientras el comensal come. Son siete estados cortados del mismo filete con guarnición
/// (Resources/BistroBuilder/WaiterService/FoodStages.bytes): cada uno trae la comida que queda, la cara del corte y la salsa del plato.
/// </summary>
public static class BistroBuilderEatenFood
{
    private const string Path = "BistroBuilder/WaiterService/FoodStages";
    private static Mesh[] stages; private static Material inside; private static bool tried;

    /// <summary>Cuántos estados distintos hay, contando el plato lleno.</summary>
    public static int Count => Ready() ? stages.Length + 1 : 1;

    private static bool Ready()
    {
        if (stages != null && stages.Length > 0 && stages[0] != null && inside != null) return true;
        if (tried && stages == null) return false;
        tried = true; stages = null;
        var asset = Resources.Load<TextAsset>(Path); Shader lit = Shader.Find("Universal Render Pipeline/Lit"); if (asset == null || lit == null) return false;
        try
        {
            byte[] raw = asset.bytes; if (raw.Length < 12 || raw[0] != 'B' || raw[1] != 'B' || raw[2] != 'F' || raw[3] != 'S' || BitConverter.ToInt32(raw, 4) != 1) return false;
            int at = 12; var made = new Mesh[BitConverter.ToInt32(raw, 8)];
            float[] Floats(int n) { var a = new float[n]; Buffer.BlockCopy(raw, at, a, 0, n * 4); at += n * 4; return a; }
            int[] Ints(int n) { var a = new int[n]; Buffer.BlockCopy(raw, at, a, 0, n * 4); at += n * 4; return a; }
            for (int k = 0; k < made.Length; k++)
            {
                int[] size = Ints(3); int n = size[0]; float[] p = Floats(n * 3), q = Floats(n * 3), t = Floats(n * 2);
                var v = new Vector3[n]; var m = new Vector3[n]; var uv = new Vector2[n];
                for (int i = 0; i < n; i++) { v[i] = new Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]); m[i] = new Vector3(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]).normalized; uv[i] = new Vector2(t[i * 2], t[i * 2 + 1]); }
                var mesh = new Mesh { name = "FoodStage" + (k + 1) }; mesh.vertices = v; mesh.normals = m; mesh.uv = uv; mesh.subMeshCount = 2;
                mesh.SetTriangles(Ints(size[1]), 0); mesh.SetTriangles(Ints(size[2]), 1); mesh.RecalculateTangents(); mesh.RecalculateBounds(); made[k] = mesh;
            }
            inside = new Material(lit) { name = "FoodInside" }; inside.SetTexture("_BaseMap", Resources.Load<Texture2D>("BistroBuilder/WaiterService/FoodInside")); inside.SetColor("_BaseColor", Color.white); inside.SetFloat("_Smoothness", .42f);
            stages = made; return true;
        }
        catch (Exception e) { Debug.LogWarning("[PLATO] No se pudieron leer los estados de la comida (" + e.Message + "); los platos se quedan llenos."); stages = null; return false; }
    }

    /// <summary>Estado (0 = lleno) que corresponde a lo que lleva comido (0-1).</summary>
    public static int StageFor(float eaten) => eaten <= .02f || !Ready() ? 0 : eaten >= .985f ? stages.Length : Mathf.Clamp(1 + Mathf.FloorToInt((eaten - .02f) / .965f * (stages.Length - 1)), 1, stages.Length - 1);

    /// <summary>Pone el plato en ese estado. Devuelve falso si el plato no lleva esta comida.</summary>
    public static bool Show(Transform plate, int stage)
    {
        if (plate == null || !Ready()) return false;
        Transform food = plate.Find("Food"); var filter = food != null ? food.GetComponent<MeshFilter>() : null; var renderer = food != null ? food.GetComponent<MeshRenderer>() : null;
        if (filter == null || renderer == null || stage <= 0) return false;
        filter.sharedMesh = stages[Mathf.Min(stage, stages.Length) - 1];
        var now = renderer.sharedMaterials; if (now.Length != 2) renderer.sharedMaterials = new[] { now[0], inside };
        return true;
    }
}
