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
    private const float RecordSeconds = 45f;
    private const int Fps = 30;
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
        if (done || target != null || Time.unscaledTime < nextSearch) return;
        nextSearch = Time.unscaledTime + 0.5f;
        foreach (var waiter in FindObjectsByType<Waiter>(FindObjectsSortMode.None))
        {
            if (waiter == null || !waiter.isActiveAndEnabled) continue;
            if (waiter.CurrentState != WaiterState.WaitingForDish) continue;
            StartRecording(waiter);
            break;
        }
    }

    private void StartRecording(Waiter waiter)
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
            recordCamera.fieldOfView = 40f;
            recordCamera.nearClipPlane = 0.05f;
            recordCamera.depth = (main != null ? main.depth : 0f) - 1f;
            PlaceCamera(true);
            Time.captureFramerate = Fps;
            Debug.Log("[VIDEO] Grabando de cerca al camarero " + waiter.WaiterId + " durante " + RecordSeconds + " s.");
            StartCoroutine(Capture());
        }
        catch (System.Exception error)
        {
            Debug.LogWarning("[VIDEO] No se pudo empezar a grabar: " + error.Message);
            Stop();
        }
    }

    private void LateUpdate()
    {
        if (recordCamera != null && target != null) PlaceCamera(false);
    }

    /// <summary>Lado izquierdo-delantero del camarero, a la altura del pecho, con seguimiento suave.</summary>
    private void PlaceCamera(bool snap)
    {
        Transform t = target.transform;
        Vector3 forward = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 chest = t.position + Vector3.up * 1.15f;
        Vector3 desired = chest - right * 1.9f + forward * 1.1f + Vector3.up * 0.35f;
        if (snap)
        {
            recordCamera.transform.position = desired;
            lookPoint = chest;
        }
        else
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
        while (frames < total && target != null && stream != null)
        {
            yield return wait;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            readback.Apply(false);
            RenderTexture.active = previous;
            byte[] jpg = readback.EncodeToJPG(88);
            stream.Write(jpg, 0, jpg.Length);
            frames++;
        }
        Stop();
    }

    private void Stop()
    {
        if (done) return;
        done = true;
        Time.captureFramerate = 0;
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
