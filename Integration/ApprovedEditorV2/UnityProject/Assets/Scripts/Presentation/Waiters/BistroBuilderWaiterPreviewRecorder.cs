using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// SOLO BUILD DE PRUEBA. Graba por si sola un video de cerca de un camarero: en cuanto uno llega
/// al pase a recoger, una camara aparte lo sigue por su lado izquierdo (el de la bandeja) durante
/// RecordSeconds y guarda los fotogramas JPG concatenados en VideoCamarero.mjpeg (persistentDataPath).
/// Mientras graba, el tiempo del juego avanza a 30 fps fijos (Time.captureFramerate), asi que el
/// video sale fluido aunque el ordenador vaya lento. No toca la camara del jugador.
/// </summary>
public sealed class BistroBuilderWaiterPreviewRecorder : MonoBehaviour
{
    // (17/12) "-grabarLimpiar": graba al camarero que limpia una mesa (paño y platos que se desvanecen) en vez del pase
    private static readonly bool RecordCleaning = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-grabarLimpiar") >= 0;
    // (23/12) "-grabarGestos": un trozo de cada gesto del servicio (carta, nota, recoger, servir, jarra, botella, cuenta, cobro, limpiar)
    private static readonly bool RecordGestures = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-grabarGestos") >= 0;
    // (23/12) "-grabarSuave": 30 imágenes por segundo exactas; la partida va más lenta de lo real mientras graba, el vídeo no
    private static readonly bool RecordSmooth = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-grabarSuave") >= 0;
    private readonly System.Collections.Generic.Dictionary<BistroBuilderWaiterGesture, int> recorded = new System.Collections.Generic.Dictionary<BistroBuilderWaiterGesture, int>();
    private static float RecordSeconds => RecordCleaning ? 9f : 45f;
    private const int Fps = 30;
    private const float RealSeconds = 24f;
    private StreamWriter times;
    private const int Width = 1280;
    private const int Height = 720;

    private Waiter target;
    private Camera recordCamera;
    private RenderTexture texture;
    private Texture2D readback;
    private FileStream stream;
    private int frames;
    private bool done;
    private float nextSearch;
    private Vector3 followVelocity;
    private Vector3 lookPoint;

    private void Update()
    {
        if (done || target != null || BistroBuilderWaiterClock.Now < nextSearch) return;
        nextSearch = BistroBuilderWaiterClock.Now + (RecordGestures ? 0f : 0.5f);
        if (FollowId > 0)
        {
            if (Time.timeSinceLevelLoad < 12f) return;
            foreach (var w in FindObjectsByType<Waiter>(FindObjectsSortMode.None))
                if (w.WaiterId == FollowId) { followFacing = w.transform.forward; StartRecording(w, false); if (stream != null) StartCoroutine(Follow()); return; }
            return;
        }
        if (RecordGestures) { SearchGesture(); return; }
        foreach (var waiter in FindObjectsByType<Waiter>(FindObjectsSortMode.None))
        {
            if (waiter == null || !waiter.isActiveAndEnabled) continue;
            if (waiter.CurrentState != (RecordCleaning ? WaiterState.CleaningTable : WaiterState.WaitingForDish)) continue;
            StartRecording(waiter);
            break;
        }
    }

    // "-seguir:4": sigue a ese camarero toda la partida, sin cortes salvo los ratos parado
    private static readonly int FollowId = ReadFollow();
    private static int ReadFollow() { foreach (string a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("-seguir:") && int.TryParse(a.Substring(8), out int id)) return id; return 0; }
    private Vector3 followFacing, lookVelocity; private float followFar = 1f, stillSince = -1f; private bool resumed = true;
    private IEnumerator Follow()
    {
        var wait = new WaitForEndOfFrame(); var presenter = target.GetComponent<BistroBuilderWaiterServicePresentation>(); var view = target.GetComponent<WaiterMovementView>();
        while (stream != null && target != null)
        {
            yield return wait;
            bool gesture = presenter.IsBusy && presenter.Props != null && presenter.Props.HasVisualContact, walk = view != null && view.IsMoving;
            float now = BistroBuilderWaiterClock.Now;
            if (gesture || walk) stillSince = -1f; else if (stillSince < 0f) stillSince = now;
            if (stillSince >= 0f && now - stillSince > 1.1f) { resumed = true; continue; }
            WriteFrame(now, (gesture ? presenter.Props.Gesture.ToString() : walk ? "Andar" : "Espera") + " " + target.WaiterId);
        }
    }
    private void FollowCamera()
    {
        Transform t = target.transform; float dt = 1f / Fps; var view = target.GetComponent<WaiterMovementView>(); bool walk = view != null && view.IsMoving && view.ServiceApproachDistance > 1.2f;
        followFacing = Vector3.Slerp(followFacing, Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized, 1f - Mathf.Exp(-dt * 2.2f)); followFacing.y = 0f; followFacing.Normalize();
        followFar = Mathf.MoveTowards(followFar, walk ? 1f : 0f, dt * .9f); float far = Mathf.SmoothStep(0f, 1f, followFar);
        Vector3 right = Vector3.Cross(Vector3.up, followFacing), chest = t.position + Vector3.up * 1.12f;
        Vector3 desired = chest + right * Mathf.Lerp(1.42f, 1.75f, far) + followFacing * Mathf.Lerp(1.45f, 2.2f, far) + Vector3.up * Mathf.Lerp(.62f, .40f, far), look = chest + followFacing * .22f * (1f - far) - Vector3.up * Mathf.Lerp(.14f, .22f, far);
        foreach (var hit in Physics.RaycastAll(chest, desired - chest, Vector3.Distance(chest, desired) + .25f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider.bounds.size.y > 2.1f && !hit.collider.transform.IsChildOf(t)) { float d = Mathf.Max(.7f, hit.distance - .3f); if (d < Vector3.Distance(chest, desired)) desired = chest + (desired - chest).normalized * d; }   // no se mete detrás de una pared
        if (resumed) { resumed = false; recordCamera.transform.position = desired; lookPoint = look; followVelocity = lookVelocity = Vector3.zero; }
        recordCamera.transform.position = Vector3.SmoothDamp(recordCamera.transform.position, desired, ref followVelocity, .32f, 9f, dt);
        lookPoint = Vector3.SmoothDamp(lookPoint, look, ref lookVelocity, .16f, 9f, dt);
        recordCamera.transform.rotation = Quaternion.LookRotation(lookPoint - recordCamera.transform.position, Vector3.up);
    }

    private int walksRecorded, idlesRecorded;
    private bool following;
    // "-grabarCamarera": solo las graba a ellas
    private static readonly bool OnlyWaitress = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-grabarCamarera") >= 0;
    private static bool Wanted(BistroBuilderWaiterServicePresentation p) => !OnlyWaitress || (BistroBuilderWaiterServicePresentation.IsWaitress != null && BistroBuilderWaiterServicePresentation.IsWaitress(p.GetComponent<Waiter>().WaiterId));
    private void SearchGesture()
    {
        if (walksRecorded < 3 || idlesRecorded < 2)
            foreach (var presenter in FindObjectsByType<BistroBuilderWaiterServicePresentation>(FindObjectsSortMode.None))
            {
                var view = presenter.GetComponent<WaiterMovementView>();
                if (view == null || !Wanted(presenter) || presenter.IsBusy || Time.timeSinceLevelLoad < 12f) continue;
                bool walk = view.IsMoving;
                if (walk ? walksRecorded >= 3 : idlesRecorded >= 2 || walksRecorded == 0) continue;
                if (walk) walksRecorded++; else idlesRecorded++;
                target = presenter.GetComponent<Waiter>();
                if (stream == null) StartRecording(target, false); else PlaceCamera(true);
                StartCoroutine(CaptureLocomotion(walk ? "Andar" : "Espera"));
                return;
            }
        foreach (var presenter in FindObjectsByType<BistroBuilderWaiterServicePresentation>(FindObjectsSortMode.None))
        {
            var props = presenter.Props;
            if (!Wanted(presenter) || !presenter.IsBusy || props == null || !props.HasVisualContact || props.GestureProgress > .12f) continue;
            recorded.TryGetValue(props.Gesture, out int times);
            if (times >= (props.Gesture == BistroBuilderWaiterGesture.Serve || props.Gesture == BistroBuilderWaiterGesture.Pickup ? 3 : 2)) continue;
            recorded[props.Gesture] = times + 1;
            target = presenter.GetComponent<Waiter>();
            if (stream == null) StartRecording(target);
            else { PlaceCamera(true); StartCoroutine(Capture()); }
            return;
        }
    }

    private IEnumerator CaptureLocomotion(string label)
    {
        following = true;
        var wait = new WaitForEndOfFrame(); float until = BistroBuilderWaiterClock.Now + 5f;
        while (stream != null && target != null && BistroBuilderWaiterClock.Now < until)
        {
            yield return wait;
            WriteFrame(BistroBuilderWaiterClock.Now, label + " " + target.WaiterId);
        }
        target = null; following = false;
    }

    private void StartRecording(Waiter waiter, bool capture = true)
    {
        try
        {
            target = waiter;
            string path = Path.Combine(Application.persistentDataPath, "VideoCamarero.mjpeg");
            stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 20);
            texture = new RenderTexture(Width, Height, 24);
            readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var go = new GameObject("BB_VideoCamera");
            DontDestroyOnLoad(go);
            recordCamera = go.AddComponent<Camera>();
            Camera main = Camera.main;
            if (main != null) recordCamera.CopyFrom(main);
            recordCamera.targetTexture = texture;
            recordCamera.fieldOfView = 42f;
            recordCamera.nearClipPlane = 0.05f;
            recordCamera.depth = (main != null ? main.depth : 0f) - 1f;
            PlaceCamera(true);
            // Al limpiar se graba a tiempo real (los gestos se miden en tiempo real); cada fotograma lleva su instante en el .txt
            if (RecordSmooth || (!RecordCleaning && !RecordGestures)) Time.captureFramerate = Fps;
            if (RecordCleaning || RecordGestures || FollowId > 0) times = new StreamWriter(Path.ChangeExtension(path, ".txt"), false);
            Debug.Log("[VIDEO] Grabando de cerca al camarero " + waiter.WaiterId + " durante " + RecordSeconds + " s.");
            if (capture) StartCoroutine(Capture());
        }
        catch (System.Exception error)
        {
            Debug.LogWarning("[VIDEO] No se pudo empezar a grabar: " + error.Message);
            Stop();
        }
    }

    private void LateUpdate()
    {
        if (recordCamera == null || target == null) return;
        if (FollowId > 0) { FollowCamera(); return; }
        if (following)
        {
            recordCamera.transform.position = target.transform.position + new Vector3(2.3f, 1.35f, 1.5f);
            recordCamera.transform.LookAt(target.transform.position + Vector3.up * .95f);
        }
        else PlaceCamera(false);
    }

    /// <summary>Lado izquierdo-delantero del camarero, a la altura del pecho, con seguimiento suave.</summary>
    private void PlaceCamera(bool snap)
    {
        Transform t = target.transform;
        Vector3 forward = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 chest = t.position + Vector3.up * 1.15f;
        Vector3 desired = RecordGestures ? chest + right * 1.45f + forward * 1.50f + Vector3.up * 0.50f : RecordCleaning ? chest - right * 2.1f - forward * 0.2f + Vector3.up * 0.45f
                                         : chest - right * 1.9f + forward * 1.1f + Vector3.up * 0.35f;
        if (snap)
        {
            recordCamera.transform.position = desired;
            lookPoint = RecordGestures ? chest + forward * .32f - Vector3.up * .16f : chest;
        }
        else if (!RecordGestures)
        {
            recordCamera.transform.position = Vector3.SmoothDamp(recordCamera.transform.position, desired, ref followVelocity, 0.35f, 8f, 1f / Fps);
            lookPoint = Vector3.Lerp(lookPoint, chest, 0.25f);
        }
        recordCamera.transform.rotation = Quaternion.LookRotation(lookPoint - recordCamera.transform.position, Vector3.up);
    }

    private IEnumerator Capture()
    {
        int total = Mathf.RoundToInt(RecordSeconds * Fps);
        var wait = new WaitForEndOfFrame();
        var presenter = target.GetComponent<BistroBuilderWaiterServicePresentation>();
        string label = presenter != null && presenter.Props != null ? presenter.Props.Gesture.ToString() : "-";
        if (RecordGestures)
        {
            float until = -1f;
            while (stream != null && target != null && (until < 0f || BistroBuilderWaiterClock.Now < until))
            {
                yield return wait;
                if (until < 0f && (!presenter.IsBusy || presenter.Props.Gesture.ToString() != label)) until = BistroBuilderWaiterClock.Now + .6f;
                WriteFrame(BistroBuilderWaiterClock.Now, label + " " + target.WaiterId);
            }
            target = null;
            yield break;
        }
        float started = BistroBuilderWaiterClock.Now;
        while ((RecordCleaning ? BistroBuilderWaiterClock.Now - started < RealSeconds : frames < total) && target != null && stream != null)
        {
            yield return wait;
            WriteFrame(BistroBuilderWaiterClock.Now - started, string.Empty);
        }
        Stop();
    }

    private void WriteFrame(float time, string label)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = texture;
        readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
        readback.Apply(false);
        RenderTexture.active = previous;
        byte[] jpg = readback.EncodeToJPG(88);
        stream.Write(jpg, 0, jpg.Length);
        times?.WriteLine((time.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + label).TrimEnd());
        frames++;
    }

    private void Stop()
    {
        if (done) return;
        done = true;
        Time.captureFramerate = 0;
        times?.Dispose(); times = null;
        if (stream != null)
        {
            stream.Flush();
            stream.Dispose();
            stream = null;
            Debug.Log("[VIDEO] Terminado: " + frames + " fotogramas (" + (frames / (float)Fps).ToString("0.0") + " s).");
        }
        if (recordCamera != null) Destroy(recordCamera.gameObject);
        if (texture != null) texture.Release();
    }

    private void OnDisable()
    {
        Stop();
    }
}
