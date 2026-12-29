using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// La camarera tiene los cinco dedos modelados, pero su esqueleto de origen no trae huesos para ellos y su mano es muy sencilla
/// (200 puntos): no podía doblar un dedo. Aquí se carga su misma malla con más detalle en las manos, la posición de cada
/// falange y a qué falange sigue cada punto. Así agarra con el mismo sistema que el camarero.
/// Datos: Resources/BistroBuilder/WaiterService/WaitressHands.bytes. Si la malla no coincide, no se toca nada.
/// </summary>
public sealed class BistroBuilderWaiterHandDetail
{
    public static readonly string[] FingerNames = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
    public Vector3[] vertices, normals; public Vector4[] tangents; public Vector2[] uv; public BoneWeight[] weights; public int[] triangles;
    public byte[] finger; public float[] fingerWeight;      // tres por punto: falange (0-14, de pulgar a meñique) y cuánto de la mano se lleva
    public Vector3[] joints;                                 // mano (izquierda, derecha) x dedo x (tres articulaciones y la punta), en la malla
    private int sourceCount; private string[] bones;
    private static BistroBuilderWaiterHandDetail loaded; private static bool tried;
    private static readonly Dictionary<Mesh, bool> fits = new Dictionary<Mesh, bool>();

    public static BistroBuilderWaiterHandDetail For(Mesh source, Transform[] sourceBones)
    {
        if (!tried)
        {
            tried = true; var asset = Resources.Load<TextAsset>("BistroBuilder/WaiterService/WaitressHands");
            if (asset != null) try { loaded = Read(asset.bytes); } catch (IOException e) { Debug.LogWarning("[MANOS] WaitressHands.bytes ilegible: " + e.Message); }
        }
        if (loaded == null) return null;
        if (!fits.TryGetValue(source, out bool ok)) fits[source] = ok = loaded.Matches(source, sourceBones);
        return ok ? loaded : null;
    }

    private bool Matches(Mesh source, Transform[] sourceBones)
    {
        if (source.vertexCount != sourceCount || sourceBones.Length != bones.Length || !source.isReadable) return false;
        for (int i = 0; i < bones.Length; i++) if (sourceBones[i] == null || sourceBones[i].name != bones[i]) return false;
        var original = source.vertices; int far = 0; for (int i = 0; i < original.Length; i += 7) if ((original[i] - vertices[i]).sqrMagnitude > .0036f * .0036f) far++;
        if (far > original.Length / 7 / 50) { Debug.LogWarning("[MANOS] La malla de la camarera ha cambiado: se usa la mano sencilla. Hay que volver a sacar WaitressHands.bytes."); return false; }
        return true;
    }

    private static BistroBuilderWaiterHandDetail Read(byte[] bytes)
    {
        using (var r = new BinaryReader(new MemoryStream(bytes)))
        {
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BBHD" || r.ReadInt32() != 1) throw new IOException("cabecera");
            var d = new BistroBuilderWaiterHandDetail { sourceCount = r.ReadInt32() }; int n = r.ReadInt32(), faces = r.ReadInt32(); d.bones = new string[r.ReadInt32()];
            for (int i = 0; i < d.bones.Length; i++) d.bones[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            float[] F(int count) { var a = new float[count]; System.Buffer.BlockCopy(r.ReadBytes(count * 4), 0, a, 0, count * 4); return a; }
            Vector3[] V3(int count) { var a = F(count * 3); var o = new Vector3[count]; for (int i = 0; i < count; i++) o[i] = new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); return o; }
            d.vertices = V3(n); d.normals = V3(n); var t = F(n * 4); d.tangents = new Vector4[n]; for (int i = 0; i < n; i++) d.tangents[i] = new Vector4(t[i * 4], t[i * 4 + 1], t[i * 4 + 2], t[i * 4 + 3]);
            var u = F(n * 2); d.uv = new Vector2[n]; for (int i = 0; i < n; i++) d.uv[i] = new Vector2(u[i * 2], u[i * 2 + 1]);
            var index = r.ReadBytes(n * 4); var w = F(n * 4); d.weights = new BoneWeight[n];
            for (int i = 0; i < n; i++) d.weights[i] = new BoneWeight { boneIndex0 = index[i * 4], boneIndex1 = index[i * 4 + 1], boneIndex2 = index[i * 4 + 2], boneIndex3 = index[i * 4 + 3], weight0 = w[i * 4], weight1 = w[i * 4 + 1], weight2 = w[i * 4 + 2], weight3 = w[i * 4 + 3] };
            d.finger = r.ReadBytes(n * 3); d.fingerWeight = F(n * 3); d.triangles = new int[faces * 3]; System.Buffer.BlockCopy(r.ReadBytes(faces * 12), 0, d.triangles, 0, faces * 12); d.joints = V3(40);
            if (d.joints.Length != 40 || d.triangles.Length != faces * 3) throw new IOException("incompleto");
            return d;
        }
    }

    public Vector3 Joint(bool right, int fingerIndex, int joint) => joints[(right ? 20 : 0) + fingerIndex * 4 + joint];

    /// <summary>La malla de origen con los puntos de esta.</summary>
    public Mesh Build(Mesh source)
    {
        var mesh = Object.Instantiate(source); mesh.Clear(false); mesh.indexFormat = vertices.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = vertices; mesh.normals = normals; mesh.tangents = tangents; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateBounds(); return mesh;
    }
}
