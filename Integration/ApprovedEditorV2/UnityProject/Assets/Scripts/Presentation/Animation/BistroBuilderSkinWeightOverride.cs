using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Pesos de piel corregidos para el camarero Meshy (hombros, axilas, brazos). Meshy asigno al hueso
/// del brazo casi todo el costado del pecho y nada a la clavicula: al bajar el brazo desde la pose
/// en T el torso se rasgaba bajo la axila y quedaba una "hombrera" hinchada. Los pesos nuevos se
/// calcularon y probaron fuera de Unity (poses colgando, bandeja, alcanzar y codo a 140 grados:
/// -71 % de estiramientos y -66 % de arrugas). Aqui solo se aplican: cada vertice de la malla de
/// Unity se empareja por posicion con su punto del FBX. Si la malla no coincide (otro personaje),
/// no se toca nada.
/// </summary>
public static class BistroBuilderSkinWeightOverride
{
    private sealed class Data
    {
        public string[] bones;
        public Vector3[] points;
        public byte[] index;
        public float[] weight;
        public Dictionary<Vector3Int, List<int>> grid;
    }

    private const float Cell = 0.002f;
    private const float Tolerance = 0.0008f;
    private static readonly Dictionary<string, Data> loaded = new Dictionary<string, Data>();
    private static readonly Dictionary<Mesh, Mesh> fixedMeshes = new Dictionary<Mesh, Mesh>();

    public static int Apply(GameObject root, string resourcePath)
    {
        if (root == null) return 0;
        Data data = Load(resourcePath);
        if (data == null) return 0;
        int applied = 0;
        foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Mesh source = smr.sharedMesh;
            if (source == null) continue;
            if (fixedMeshes.TryGetValue(source, out Mesh done))
            {
                if (done != null) { smr.sharedMesh = done; applied++; }
                continue;
            }
            if (source.name.EndsWith("_BBSkin")) { applied++; continue; }
            Mesh result = Build(source, smr.bones, data);
            fixedMeshes[source] = result;
            if (result != null) { smr.sharedMesh = result; applied++; }
        }
        return applied;
    }

    private static Data Load(string resourcePath)
    {
        if (loaded.TryGetValue(resourcePath, out Data cached)) return cached;
        Data data = null;
        TextAsset asset = Resources.Load<TextAsset>(resourcePath);
        if (asset == null)
            Debug.LogWarning("[PIEL] No se encontro " + resourcePath + "; se usan los pesos originales.");
        else
        {
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(asset.bytes)))
                {
                    if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "BBSW") throw new IOException("cabecera");
                    reader.ReadInt32();
                    int nb = reader.ReadInt32();
                    data = new Data { bones = new string[nb] };
                    for (int i = 0; i < nb; i++) data.bones[i] = Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32()));
                    int n = reader.ReadInt32();
                    data.points = new Vector3[n];
                    for (int i = 0; i < n; i++) data.points[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    data.index = reader.ReadBytes(n * 4);
                    data.weight = new float[n * 4];
                    for (int i = 0; i < n * 4; i++) data.weight[i] = reader.ReadSingle();
                }
                data.grid = new Dictionary<Vector3Int, List<int>>(data.points.Length);
                for (int i = 0; i < data.points.Length; i++)
                {
                    Vector3Int key = Key(data.points[i]);
                    if (!data.grid.TryGetValue(key, out List<int> list)) data.grid[key] = list = new List<int>(2);
                    list.Add(i);
                }
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[PIEL] Archivo de pesos ilegible (" + error.Message + "); se usan los originales.");
                data = null;
            }
        }
        loaded[resourcePath] = data;
        return data;
    }

    private static Vector3Int Key(Vector3 p) =>
        new Vector3Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell), Mathf.FloorToInt(p.z / Cell));

    private static int Nearest(Data data, Vector3 p)
    {
        Vector3Int k = Key(p);
        int best = -1; float bestSq = Tolerance * Tolerance;
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    if (!data.grid.TryGetValue(new Vector3Int(k.x + x, k.y + y, k.z + z), out List<int> list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        float d = (data.points[list[i]] - p).sqrMagnitude;
                        if (d < bestSq) { bestSq = d; best = list[i]; }
                    }
                }
        return best;
    }

    private static Vector3 Map(Vector3 v, int[] perm, Vector3 sign, float scale) =>
        new Vector3(v[perm[0]] * sign.x, v[perm[1]] * sign.y, v[perm[2]] * sign.z) * scale;

    private static Mesh Build(Mesh source, Transform[] smrBones, Data data)
    {
        if (!source.isReadable)
        {
            Debug.LogWarning("[PIEL] La malla " + source.name + " no es legible; se usan los pesos originales.");
            return null;
        }
        Vector3[] vertices = source.vertices;
        if (vertices.Length == 0 || smrBones == null) return null;

        // Unity puede invertir X, escalar y cambiar el eje vertical (Z arriba en Blender, Y arriba en Unity): se prueban todas
        // las permutaciones de ejes con sus signos y tres escalas, y se elige la que encaja (17/12: con solo X/escala no encajaba
        // la malla del prefab y los pesos corregidos no se aplicaban).
        int probe = Mathf.Min(400, vertices.Length);
        int[][] perms = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };

        int[] bestPerm = perms[0]; Vector3 bestSign = Vector3.one; float bestScale = 1f; int bestHits = -1;
        // el origen de la malla puede no coincidir (centro o pies): se alinean los centros de las cajas
        Vector3 dMin = data.points[0], dMax = data.points[0];
        foreach (Vector3 q in data.points) { dMin = Vector3.Min(dMin, q); dMax = Vector3.Max(dMax, q); }
        Vector3 dataCenter = (dMin + dMax) * 0.5f;
        Vector3 meshCenter = source.bounds.center;
        // escala deducida de las cajas: el FBX del prefab se importa con globalScale 0,89921 (camarero igualado en altura a la
        // camarera), así que la malla de Unity no está ni a 1 ni a 0,01 de los puntos guardados
        float meshSize = source.bounds.size.magnitude;
        float autoScale = meshSize > 1e-9f ? (dMax - dMin).magnitude / meshSize : 1f;
        float[] scales = { 1f, 0.01f, 100f, autoScale };
        Vector3 bestOffset = Vector3.zero;
        foreach (int[] perm in perms)
            for (int sg = 0; sg < 8; sg++)
            {
                var sign = new Vector3((sg & 1) != 0 ? -1f : 1f, (sg & 2) != 0 ? -1f : 1f, (sg & 4) != 0 ? -1f : 1f);
                foreach (float sc in scales)
                {
                    for (int withOffset = 0; withOffset < 2; withOffset++)
                    {
                        Vector3 off = withOffset == 1 ? dataCenter - Map(meshCenter, perm, sign, sc) : Vector3.zero;
                        int hits = 0;
                        for (int i = 0; i < probe; i++)
                            if (Nearest(data, Map(vertices[i * vertices.Length / probe], perm, sign, sc) + off) >= 0) hits++;
                        if (hits > bestHits) { bestHits = hits; bestPerm = perm; bestSign = sign; bestScale = sc; bestOffset = off; }
                    }
                }
            }
        if (bestHits < probe * 0.95f)
        {
            Debug.Log("[PIEL] " + source.name + " no es la malla del camarero corregida (" + bestHits + "/" + probe + "; caja malla " + source.bounds +
                      " caja datos " + dMin + "-" + dMax + "; v0 " + vertices[0].ToString("F5") + " v1 " + vertices[1].ToString("F5") +
                      " n " + vertices.Length + " mejor " + bestPerm[0] + bestPerm[1] + bestPerm[2] + bestSign + bestScale + "); sin cambios.");
            return null;
        }
        string chosen = "ejes " + bestPerm[0] + bestPerm[1] + bestPerm[2] + " signo " + bestSign + " escala " + bestScale + " desplazamiento " + bestOffset;

        var boneSlot = new int[data.bones.Length];
        for (int b = 0; b < data.bones.Length; b++)
        {
            boneSlot[b] = -1;
            for (int j = 0; j < smrBones.Length; j++)
                if (smrBones[j] != null && smrBones[j].name == data.bones[b]) { boneSlot[b] = j; break; }
        }

        BoneWeight[] weights = source.boneWeights;
        int matched = 0, skipped = 0;
        for (int v = 0; v < vertices.Length; v++)
        {
            int p = Nearest(data, Map(vertices[v], bestPerm, bestSign, bestScale) + bestOffset);
            if (p < 0) { skipped++; continue; }
            var bw = new BoneWeight();
            bool ok = true;
            for (int k = 0; k < 4; k++)
            {
                float w = data.weight[p * 4 + k];
                int slot = w > 0f ? boneSlot[data.index[p * 4 + k]] : 0;
                if (w > 0f && slot < 0) { ok = false; break; }
                switch (k)
                {
                    case 0: bw.boneIndex0 = slot; bw.weight0 = w; break;
                    case 1: bw.boneIndex1 = slot; bw.weight1 = w; break;
                    case 2: bw.boneIndex2 = slot; bw.weight2 = w; break;
                    default: bw.boneIndex3 = slot; bw.weight3 = w; break;
                }
            }
            if (!ok) { skipped++; continue; }
            weights[v] = bw;
            matched++;
        }
        if (matched < vertices.Length * 0.95f)
        {
            Debug.LogWarning("[PIEL] Solo " + matched + "/" + vertices.Length + " vertices emparejados en " + source.name + "; sin cambios.");
            return null;
        }
        Mesh copy = Object.Instantiate(source);
        copy.name = source.name + "_BBSkin";
        copy.boneWeights = weights;
        Debug.Log("[PIEL] Pesos de piel corregidos en " + source.name + ": " + matched + "/" + vertices.Length +
            " vertices (ajuste " + chosen + ", " + skipped + " sin pareja conservan los suyos).");
        return copy;
    }
}
