using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>SOLO BUILD DE REVISION "BistroBuilderSueloCaliza". Registra, cada vez que cambia lo que
/// se dibuja, que objetos pintan suelos y paredes (arquitectura confirmada, borrador, vista previa y
/// escena), con sus medidas reales, los datos del documento de reforma y una captura de pantalla.
/// No modifica nada del juego. F8 fuerza un registro.</summary>
public static class BistroBuilderSurfaceDiagnosticsBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Off by default (the 19/11 surface investigation is closed). To record again, start the
        // game with the argument -bbdiagsuperficies (or add it to the editor's command line).
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bbdiagsuperficies") < 0) return;
        var go = new GameObject("BB_SurfaceDiagnostics");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<BistroBuilderSurfaceDiagnostics>();
    }
}

public sealed class BistroBuilderSurfaceDiagnostics : MonoBehaviour
{
    const int MaxSnapshots = 60;
    string folder;
    float nextCheck;
    string lastSignature;
    int written;

    void Awake()
    {
        try
        {
            folder = Application.isEditor ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Diagnostico_Superficies")
                                          : Path.Combine(Path.GetDirectoryName(Application.dataPath), "Diagnostico_Superficies");
            Directory.CreateDirectory(folder);
            Debug.Log("[DIAG SUPERFICIES] Carpeta: " + folder);
        }
        catch (Exception e) { Debug.LogWarning("[DIAG SUPERFICIES] No se pudo preparar: " + e.Message); enabled = false; }
    }

    void Update()
    {
        bool manual = Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame;
        if (!manual && Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 1.5f;
        if (!manual && written >= MaxSnapshots) return;
        try
        {
            var renderers = Collect();
            string signature = Signature(renderers);
            if (!manual && signature == lastSignature) return;
            lastSignature = signature;
            Write(manual ? "manual" : "cambio", renderers);
        }
        catch (Exception e) { Debug.LogWarning("[DIAG SUPERFICIES] Fallo al registrar: " + e); }
    }

    static bool Interesting(Renderer r)
    {
        string n = r.gameObject.name;
        if (n.StartsWith("SurfaceFinish_", StringComparison.Ordinal) || n.StartsWith("Wall_", StringComparison.Ordinal) ||
            n.StartsWith("WallVisualModule_", StringComparison.Ordinal) || n.StartsWith("RoomFloor_", StringComparison.Ordinal) ||
            n == "Floor_Test" || n == "Terrace") return true;
        string lower = n.ToLowerInvariant();
        if (lower.Contains("wall") || lower.Contains("pared") || lower.Contains("muro") || lower.Contains("shell") || lower.Contains("facade") || lower.Contains("fachada")) return true;
        // Any big wall-like or floor-like object of the scene, whoever created it.
        var size = r.bounds.size;
        if (size.y > 1.5f && Mathf.Max(size.x, size.z) > 3f) return true;
        if (size.y < .3f && size.x > 3f && size.z > 3f) return true;
        for (var t = r.transform.parent; t != null; t = t.parent)
        {
            string p = t.name;
            if (p == "WorkshopSurfacePreview" || p == "WorkshopDraftSurfaceProjection" || p == "BB18_GeneratedArchitecture") return true;
        }
        return false;
    }

    static List<Renderer> Collect()
    {
        var list = new List<Renderer>();
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (r != null && Interesting(r)) list.Add(r);
        list.Sort((a, b) => string.CompareOrdinal(PathOf(a.transform), PathOf(b.transform)));
        return list;
    }

    static string Signature(List<Renderer> renderers)
    {
        var sb = new StringBuilder();
        var coordinator = UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        sb.Append(coordinator != null && coordinator.HasSession ? "S" + coordinator.Session.DraftRevision : "N").Append('|');
        int modules = 0;
        foreach (var r in renderers)
        {
            if (r.gameObject.name.StartsWith("WallVisualModule_", StringComparison.Ordinal)) { modules++; continue; }
            var b = r.bounds;
            sb.Append(r.gameObject.name).Append(r.enabled && r.gameObject.activeInHierarchy ? '+' : '-')
              .Append(r.sharedMaterial != null ? r.sharedMaterial.name : "null")
              .Append(Mathf.RoundToInt(b.center.x * 100)).Append(',').Append(Mathf.RoundToInt(b.center.y * 100)).Append(',').Append(Mathf.RoundToInt(b.center.z * 100))
              .Append(';');
        }
        sb.Append("modules=").Append(modules);
        return sb.ToString();
    }

    void Write(string reason, List<Renderer> renderers)
    {
        written++;
        string stamp = DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture) + "_" + written.ToString("D2");
        string jsonPath = Path.Combine(folder, "superficies_" + stamp + ".json");
        string shotPath = Path.Combine(folder, "superficies_" + stamp + ".png");
        var j = new StringBuilder(1 << 16);
        j.Append("{\n\"motivo\":").Append(Q(reason)).Append(",\n\"hora\":").Append(Q(DateTime.Now.ToString("HH:mm:ss"))).Append(",\n\"tiempo\":").Append(F(Time.unscaledTime));
        var cam = Camera.main;
        if (cam != null) j.Append(",\n\"camara\":{\"pos\":").Append(V(cam.transform.position)).Append(",\"rot\":").Append(V(cam.transform.eulerAngles)).Append(",\"fov\":").Append(F(cam.fieldOfView)).Append(",\"orto\":").Append(cam.orthographic ? "true" : "false").Append('}');

        var coordinator = UnityEngine.Object.FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        bool session = coordinator != null && coordinator.HasSession;
        j.Append(",\n\"sesionEdicion\":").Append(session ? "true" : "false");
        var premises = new List<BistroBuilderWallRecord>();
        if (session) { premises.AddRange(coordinator.Session.PremisesBoundaryWalls); j.Append(",\n\"revisionBorrador\":").Append(coordinator.Session.DraftRevision).Append(",\n\"borradorConCambios\":").Append(coordinator.IsDirty ? "true" : "false"); }
        else BistroBuilderPremisesBoundaryRuntimeProvider.TryResolve(gameObject.scene.IsValid() && gameObject.scene.name != "DontDestroyOnLoad" ? gameObject.scene : UnityEngine.SceneManagement.SceneManager.GetActiveScene(), premises);
        j.Append(",\n\"paredesDelLocal\":"); Walls(j, premises);
        if (session)
        {
            j.Append(",\n\"documentoConfirmado\":"); Document(j, coordinator.Session.Baseline);
            j.Append(",\n\"documentoBorrador\":"); Document(j, coordinator.Session.Draft);
        }
        var materializer = UnityEngine.Object.FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        if (materializer != null) { j.Append(",\n\"documentoDibujado\":"); Document(j, materializer.LastDocument); }

        j.Append(",\n\"objetos\":[");
        int modules = 0; bool first = true;
        foreach (var r in renderers)
        {
            bool module = r.gameObject.name.StartsWith("WallVisualModule_", StringComparison.Ordinal);
            if (module) modules++;
            if (!first) j.Append(','); first = false;
            var b = r.bounds;
            j.Append("\n {\"ruta\":").Append(Q(PathOf(r.transform))).Append(",\"visible\":").Append(r.enabled && r.gameObject.activeInHierarchy ? "true" : "false")
             .Append(",\"material\":").Append(Q(r.sharedMaterial != null ? r.sharedMaterial.name : "null"))
             .Append(",\"min\":").Append(V(b.min)).Append(",\"max\":").Append(V(b.max));
            var filter = r.GetComponent<MeshFilter>();
            if (!module && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable && filter.sharedMesh.vertexCount <= 600)
            {
                var mesh = filter.sharedMesh; var verts = mesh.vertices; var tris = mesh.triangles;
                j.Append(",\"malla\":").Append(Q(mesh.name)).Append(",\"vertices\":[");
                for (int i = 0; i < verts.Length; i++) { if (i > 0) j.Append(','); j.Append(V(r.transform.TransformPoint(verts[i]))); }
                j.Append("],\"triangulos\":[");
                for (int i = 0; i < tris.Length; i++) { if (i > 0) j.Append(','); j.Append(tris[i]); }
                j.Append(']');
            }
            j.Append('}');
        }
        j.Append("\n],\n\"modulosDePared\":").Append(modules).Append("\n}\n");
        File.WriteAllText(jsonPath, j.ToString(), new UTF8Encoding(false));
        ScreenCapture.CaptureScreenshot(shotPath);
        Debug.Log("[DIAG SUPERFICIES] Registro " + written + " (" + reason + "): " + jsonPath);
    }

    static void Document(StringBuilder j, BistroBuilderEditDocument d)
    {
        if (d == null) { j.Append("null"); return; }
        j.Append("{\"revision\":").Append(d.revision).Append(",\"paredes\":"); Walls(j, d.walls);
        j.Append(",\"huecos\":[");
        for (int i = 0; i < d.openings.Count; i++)
        {
            var o = d.openings[i]; if (i > 0) j.Append(',');
            j.Append("{\"id\":").Append(Q(o.openingId.Value)).Append(",\"pared\":").Append(Q(o.hostWallId.Value)).Append(",\"pos\":").Append(F(o.axisPosition01))
             .Append(",\"ancho\":").Append(F(o.width)).Append(",\"alto\":").Append(F(o.height)).Append(",\"base\":").Append(F(o.bottomElevation)).Append(",\"tipo\":").Append(Q(o.openingType)).Append('}');
        }
        j.Append("],\"acabados\":[");
        for (int i = 0; i < d.surfaces.Count; i++)
        {
            var s = d.surfaces[i]; if (i > 0) j.Append(',');
            j.Append("{\"id\":").Append(Q(s.surfacePatchId.Value)).Append(",\"rol\":").Append(Q(s.surfaceRole)).Append(",\"acabado\":").Append(Q(s.finishDefinitionId))
             .Append(",\"plano\":").Append(Q(s.buildPlaneId)).Append(",\"contorno\":[");
            for (int k = 0; k < s.fallbackBoundary.Count; k++) { if (k > 0) j.Append(','); j.Append(V2(s.fallbackBoundary[k])); }
            j.Append("]}");
        }
        j.Append("]}");
    }

    static void Walls(StringBuilder j, IReadOnlyList<BistroBuilderWallRecord> walls)
    {
        j.Append('[');
        for (int i = 0; i < walls.Count; i++)
        {
            var w = walls[i]; if (i > 0) j.Append(',');
            j.Append("{\"id\":").Append(Q(w.wallId.Value)).Append(",\"inicio\":").Append(V2(w.axisStart)).Append(",\"fin\":").Append(V2(w.axisEnd))
             .Append(",\"alto\":").Append(F(w.height)).Append(",\"grosor\":").Append(F(w.thickness)).Append(",\"base\":").Append(F(w.baseElevation))
             .Append(",\"plano\":").Append(Q(w.buildPlaneId)).Append(",\"tipo\":").Append(Q(w.wallDefinitionId)).Append('}');
        }
        j.Append(']');
    }

    static string PathOf(Transform t) { var names = new List<string>(); for (; t != null; t = t.parent) names.Add(t.name); names.Reverse(); return string.Join("/", names); }
    static string F(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "null" : v.ToString("0.####", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
    static string V2(Vector2 v) => "[" + F(v.x) + "," + F(v.y) + "]";
    static string Q(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (char c in s) { if (c == '"' || c == '\\') sb.Append('\\').Append(c); else if (c < ' ') sb.Append(' '); else sb.Append(c); }
        return sb.Append('"').ToString();
    }
}
