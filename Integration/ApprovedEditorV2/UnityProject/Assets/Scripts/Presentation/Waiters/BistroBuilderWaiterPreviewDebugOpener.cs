using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>PREVIEW-ONLY debug helper. Injected at runtime (no scene edits) so this build can be
/// opened manually with a key press while the real "open service" UI flow is still in progress.
/// Has no effect outside this review build; safe to delete once that flow ships.</summary>
public static class BistroBuilderWaiterPreviewDebugBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // This helper belongs to the waiter review, not the approved visual review.
        if (Application.productName == "BistroBuilderEditorEditorialPreview" || Application.productName == "BistroBuilderStressQA") return;
        // Ni en la build del suelo Caliza perla: alli hay que poder crear partida con el servicio cerrado.
        if (Application.productName == "BistroBuilderSueloCaliza") return;
        // 20261119w: sin bypass. La cola del pase (Navigation) debe bastar por si sola.
        BistroBuilderWaiterServicePresentation.PreviewAllowPassWithoutLease = false;
        BistroBuilderPerfProbe.Enabled = true;
        // En la prueba, dos de los cuatro son camareras (2 y 4). "-camareras:1,2,3,4" elige otras; "-camareras:0", ninguna.
        string ids = "2,4";
        foreach (string arg in System.Environment.GetCommandLineArgs()) if (arg.StartsWith("-camareras:")) ids = arg.Substring(11);
        var women = new HashSet<string>(ids.Split(','));
        BistroBuilderWaiterServicePresentation.IsWaitress = id => women.Contains(id.ToString());
        var go = new GameObject("BB_PreviewDebugOpener");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<BistroBuilderWaiterPreviewDebugOpener>();
        go.AddComponent<BistroBuilderWaiterPreviewRecorder>();
        if (BistroBuilderCrowdProbe.Requested) go.AddComponent<BistroBuilderCrowdProbe>();
        if (BistroBuilderWaiterClipProbe.Requested) go.AddComponent<BistroBuilderWaiterClipProbe>();
    }
}

public sealed class BistroBuilderWaiterPreviewDebugOpener : MonoBehaviour
{
    private RestaurantServiceStateService service;
    private string status = string.Empty;
    private GameObject testServiceTable;
    private float nextAutoKitchenDumpAt;
    private float nextForceCookQueueAt;
    private readonly Dictionary<int, Vector3> lastWaiterPositions = new Dictionary<int, Vector3>();

    // ===================== PRUEBA "UN CAMARERO, UNA MESA" (solo build de revision) =====================
    // Al arrancar se abre el servicio solo, se deja de servicio a un unico camarero, llega un unico
    // grupo (el mayor que quepa en una mesa, hasta 4) para que la comanda tenga varias lineas y el
    // camarero tenga que dar varios viajes, y todo lo relevante se escribe en
    // %USERPROFILE%\AppData\LocalLow\BistroBuilder\BistroBuilderWaiterPreview\PruebaCamareroSolo.log
    private const float AutoOpenAfterSeconds = 4f;
    private bool soloServiceOpened;
    private bool soloSpawnStopped;
    private int soloGroupSize = 4;
    private Waiter soloWaiter;
    // Prueba por defecto: los 4 camareros y 3 mesas. "-solo" en la linea de comandos repite la de un camarero.
    private static readonly bool SoloMode = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-solo") >= 0;
    private static readonly int[] MultiGroupSizes = { 4, 2, 3 };
    private int expectedGroups = 1, groupsSpawned, tablesCleaned;
    private readonly Dictionary<int, string> lastSnapshotKeys = new Dictionary<int, string>();
    private System.IO.StreamWriter trace;
    private float nextTraceSnapshotAt;
    private string lastSnapshotKey = string.Empty;
    private int servedLines, failedPickups, pickupsStarted, rescues, noRoutes, passBypasses, forcedServes, contactFallbacks, queueWaits;
    private float nextHudCheckAt;
    private float nextOpenAttemptAt;
    private BistroBuilderNewGameOpeningPlayerScreen startMenu;
    private int startMenuHides;
    private string lastHudClosedText;

    private static readonly string[] TraceKeywords =
    {
        "Camarero", "camarero", "Ronda", "ronda", "Grupo", "Mesa ", "Comanda", "sirve", "servida",
        "PRUEBA", "[COLA]", "[NAV]", "[VIDEO]", "[PIEL]", "[MESA]", "[COSTE]", "[COSTE CPU]", "No se pudo", "sin ruta", "atrapado", "Punto de servicio", "Hora del juego",
        "Estado del servicio", "Tarea", "Cliente"
    };

    private void OnEnable()
    {
        try
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, "PruebaCamareroSolo.log");
            trace = new System.IO.StreamWriter(path, false, new UTF8Encoding(false)) { AutoFlush = true };
            Trace("=== Prueba: un camarero, una mesa, varios viajes === " + System.DateTime.Now);
        }
        catch (System.Exception e) { Debug.LogWarning("No se pudo crear el log de la prueba: " + e.Message); }
        Application.logMessageReceived += OnLogMessage;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= OnLogMessage;
        if (trace == null) return;
        Trace(Summary());
        trace.Dispose();
        trace = null;
    }

    private string Summary()
    {
        return "=== RESUMEN: recogidas iniciadas=" + pickupsStarted + " fallidas=" + failedPickups +
            " lineas servidas=" + servedLines + " recogidas sin reserva de pase=" + passBypasses +
            " rescates=" + rescues + " sin ruta=" + noRoutes + " servidas sin animacion=" + forcedServes +
            " avisos de contacto en mesa=" + contactFallbacks + " esperas en cola de pase=" + queueWaits +
            " fps medios=" + (perfTotalSeconds > 0f ? (perfTotalFrames / perfTotalSeconds).ToString("0.0") : "?") +
            " tirones=" + perfTotalSpikes + " ===";
    }

    private void Trace(string line)
    {
        if (trace == null) return;
        try { trace.WriteLine("[" + Time.realtimeSinceStartup.ToString("0000.0") + "s] " + line); }
        catch { }
    }

    private void OnLogMessage(string message, string stack, LogType type)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (message.StartsWith("[DIAGNOSTICO") || message.StartsWith("The character with Unicode")) return;
        if (message.Contains("sirve la l")) servedLines++;
        if (message.StartsWith("No se pudo retirar")) failedPickups++;
        if (message.Contains(" recoge la ronda ")) pickupsStarted++;
        if (message.Contains("atrapado en")) rescues++;
        if (message.Contains(": sin ruta desde")) noRoutes++;
        if (message.StartsWith("[PRUEBA PASE]")) passBypasses++;
        if (message.StartsWith("[COLA]") && message.Contains("espera turno")) queueWaits++;
        if (message.StartsWith("[PRUEBA SERVIR]")) forcedServes++;
        if (message.StartsWith("Contacto de servicio")) contactFallbacks++;
        // Prueba automatica: en cuanto el camarero deja la mesa limpia, el ciclo completo ha terminado.
        if (message.StartsWith("Generado grupo ")) groupsSpawned++;
        if (message.Contains("ha terminado de limpiar la mesa") && ++tablesCleaned >= expectedGroups && quitAt < 0f)
            quitAt = Time.unscaledTime + 4f;

        bool relevant = type != LogType.Log;
        if (!relevant)
            foreach (string keyword in TraceKeywords)
                if (message.Contains(keyword)) { relevant = true; break; }
        if (!relevant) return;
        Trace((type == LogType.Log ? string.Empty : type.ToString().ToUpperInvariant() + ": ") + message);
        if ((type == LogType.Exception || type == LogType.Error) && !string.IsNullOrEmpty(stack))
            Trace("    en " + stack.Split('\n')[0]);
    }

    private float quitAt = -1f;
    private static float MaxTestSeconds => BistroBuilderCrowdProbe.Requested ? 540f : 600f;

    // Cierra el juego solo al acabar la prueba (o si se atasca 8 minutos), para que los logs queden completos
    // sin que nadie tenga que intervenir.
    private void TickAutoQuit()
    {
        if (Application.isEditor) return;
        if (quitAt < 0f && Time.unscaledTime > MaxTestSeconds)
        {
            Trace("AVISO: la prueba no termino en " + MaxTestSeconds + " s; se cierra igualmente para revisar el log.");
            quitAt = Time.unscaledTime;
        }
        if (quitAt >= 0f && Time.unscaledTime >= quitAt)
        {
            quitAt = float.MaxValue;
            Trace("Prueba completada: se cierra el juego automaticamente.");
            Application.Quit();
        }
    }

    private void TickSoloTest()
    {
        TickAutoQuit();
        if (service == null) return;
        SkipStartMenu();
        if (!soloServiceOpened && Time.unscaledTime >= AutoOpenAfterSeconds && Time.unscaledTime >= nextOpenAttemptAt &&
            !BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking)
        {
            nextOpenAttemptAt = Time.unscaledTime + 2f;
            if (service.CurrentState == RestaurantServiceState.Open)
            {
                // Ya estaba abierto (por ejemplo, desde la propia interfaz): solo se prepara la prueba.
                ConfigureSoloCustomers();
                soloServiceOpened = true;
                ForceSoloWaiter();
                Trace("El servicio ya estaba abierto: se aplica la prueba sobre el servicio en curso.");
            }
            else if (service.CurrentState == RestaurantServiceState.Closed)
                TryOpenSoloService();
            else
                Trace("Esperando para abrir: el servicio esta en estado " + service.CurrentState + ".");
        }

        TickCrowd();
        if (soloServiceOpened && !soloSpawnStopped && crowd.Count == 0 && groupsSpawned >= expectedGroups)
        {
            var spawner = Object.FindFirstObjectByType<CustomerGroupSpawner>();
            if (spawner != null) spawner.StopForRuntimeLoad();
            soloSpawnStopped = true;
            Trace(groupsSpawned + " grupo(s) generado(s): se cancelan el resto de llegadas.");
        }

        TraceSoloSnapshot();
        TraceClosedLabels();
    }

    // La build de prueba no pasa por el menu de "Nueva partida": ese menu exige el restaurante cerrado
    // y bloqueaba la pantalla mientras el servicio de prueba ya estaba abierto detras.
    private void SkipStartMenu()
    {
        if (!BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking) return;
        if (startMenu == null) startMenu = Object.FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(FindObjectsInactive.Include);
        if (startMenu == null) return;
        startMenu.Hide();
        startMenuHides++;
        if (startMenuHides <= 3)
            Trace("Menu de inicio ocultado: la build de prueba entra directamente al restaurante.");
    }

    // Registra cualquier texto visible del HUD que diga "cerrado", junto al estado real del servicio.
    private void TraceClosedLabels()
    {
        if (Time.unscaledTime < nextHudCheckAt) return;
        nextHudCheckAt = Time.unscaledTime + 10f;
        var found = new StringBuilder();
        foreach (var label in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
        {
            if (label == null || !label.isActiveAndEnabled || string.IsNullOrEmpty(label.text)) continue;
            if (label.text.IndexOf("errad", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            var group = label.GetComponentInParent<CanvasGroup>();
            found.Append(" '").Append(label.text.Replace('\n', ' ')).Append("' en ")
                .Append(label.transform.parent != null ? label.transform.parent.name + "/" : string.Empty).Append(label.name)
                .Append(group != null && group.alpha < 0.01f ? " (oculto)" : string.Empty).Append(';');
        }
        string text = found.ToString();
        if (text == lastHudClosedText) return;
        lastHudClosedText = text;
        Trace("HUD con servicio real=" + service.CurrentState + ": " +
            (text.Length == 0 ? "ningun texto visible dice 'cerrado'." : "textos que dicen 'cerrado':" + text));
    }

    private bool TryOpenSoloService()
    {
        ConfigureSoloCustomers();
        // Solo en esta build de prueba: la cocina de la escena no lleva equipo comprado y, desde la 0.28.5x, sin él no se abre.
        service.BindInstalledKitchen(null);
        bool opened = service.TryOpenService(out string openError);
        if (opened)
        {
            soloServiceOpened = true;
            ForceSoloWaiter();
        }
        Trace(opened ? "Servicio abierto en modo prueba." : "No se pudo abrir el servicio (estado " + service.CurrentState + "): " + openError);
        return opened;
    }

    private void ConfigureSoloCustomers()
    {
        var spawner = Object.FindFirstObjectByType<CustomerGroupSpawner>();
        if (spawner == null) { Trace("AVISO: no hay CustomerGroupSpawner en la escena."); return; }
        int largest = 0;
        foreach (var table in Object.FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None))
            largest = Mathf.Max(largest, table.Capacity);
        soloGroupSize = Mathf.Clamp(largest, 1, 4);
        var sizes = new List<int>();
        var modes = new List<BistroBuilderServiceMode>();
        if (SoloMode) sizes.Add(soloGroupSize);
        else foreach (int size in MultiGroupSizes) sizes.Add(Mathf.Clamp(size, 1, Mathf.Max(1, largest)));
        foreach (int unused in sizes) modes.Add(BistroBuilderServiceMode.TableService);
        if (BistroBuilderCrowdProbe.Requested)
        {   // local lleno: un grupo por mesa hasta juntar los clientes pedidos; los que no quepan, en segunda tanda
            var seats = new List<int>(); foreach (var table in Object.FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None)) if (table.UsableCapacity > 0) seats.Add(Mathf.Min(6, table.UsableCapacity));
            seats.Sort((a, b) => b.CompareTo(a)); sizes.Clear(); modes.Clear(); int left = BistroBuilderCrowdProbe.Diners;
            for (int i = 0; left > 0 && seats.Count > 0; i++) { int n = Mathf.Min(left, seats[i % seats.Count]); sizes.Add(n); left -= n; }
            Trace("Local lleno: mesas " + string.Join("/", seats) + ", grupos " + string.Join("/", sizes) + ".");
            for (int i = 3; i < sizes.Count; i++) crowd.Enqueue(sizes[i]);
            int total = sizes.Count; if (sizes.Count > 3) sizes.RemoveRange(3, sizes.Count - 3); foreach (int unused in sizes) modes.Add(BistroBuilderServiceMode.TableService);
            spawner.TryConfigureDiagnosticGroupSizes(sizes, out _); spawner.TryConfigureDiagnosticServiceModes(modes, out _); expectedGroups = total; return;
        }
        expectedGroups = sizes.Count;
        spawner.TryConfigureDiagnosticGroupSizes(sizes, out string sizeError);
        spawner.TryConfigureDiagnosticServiceModes(modes, out string modeError);
        Trace("Clientes: " + sizes.Count + " grupo(s) de " + string.Join("/", sizes) + " persona(s), servicio en mesa " +
            "(mesa mas grande: " + largest + " plazas). " + sizeError + " " + modeError);
    }

    private readonly Queue<int> crowd = new Queue<int>(); private float nextCrowdAt; private bool crowdStaff;
    private void TickCrowd()
    {
        if (!BistroBuilderCrowdProbe.Requested || !soloServiceOpened) return;
        if (!crowdStaff)
        {
            crowdStaff = true; var tasks = Object.FindFirstObjectByType<WaiterTaskCoordinator>(); string error = "sin coordinador";
            bool ok = tasks != null && tasks.TryEnsureShiftCapacity(BistroBuilderCrowdProbe.Waiters, out error); Trace("Turno de " + BistroBuilderCrowdProbe.Waiters + " camareros: " + (ok ? "listo" : error)); ForceAllWaitersEligible();
        }
        if (crowd.Count == 0 || Time.time < nextCrowdAt) return;
        nextCrowdAt = Time.time + 3f; var spawner = Object.FindFirstObjectByType<CustomerGroupSpawner>();
        string why = "sin generador";
        if (spawner != null && spawner.TrySpawnExternalTableServiceGroup(crowd.Peek(), out _, out why)) crowd.Dequeue(); else Trace("Grupo en espera: " + why);
    }

    private void ForceSoloWaiter()
    {
        var waiters = Object.FindObjectsByType<Waiter>(FindObjectsSortMode.None);
        if (waiters.Length == 0) { Trace("AVISO: no hay camareros en la escena."); return; }
        if (!SoloMode)
        {
            ForceAllWaitersEligible();
            var ids = new List<string>();
            foreach (var w in waiters) ids.Add(w.WaiterId + "@" + w.transform.position.ToString("F1"));
            Trace("Prueba: " + waiters.Length + " camareros de servicio (" + string.Join(", ", ids) + ").");
            return;
        }
        System.Array.Sort(waiters, (a, b) => a.WaiterId.CompareTo(b.WaiterId));
        if (soloWaiter == null)
            foreach (var w in waiters)
                if (Mathf.Abs(w.transform.position.y) < 0.1f) { soloWaiter = w; break; }
        if (soloWaiter == null) soloWaiter = waiters[0];

        foreach (var w in waiters)
        {
            if (w == soloWaiter)
            {
                if (!w.IsStaffServiceEligible) w.TrySetStaffServiceEligibility(true);
                continue;
            }
            if (w.IsStaffServiceEligible) w.TrySetStaffServiceEligibility(false);
            w.gameObject.SetActive(false);
        }
        status = "Prueba: solo el camarero " + soloWaiter.WaiterId + " de servicio.";
        Trace(status + " Los demas camareros se retiran de la sala.");
    }

    private void TraceSoloSnapshot()
    {
        if (Time.unscaledTime < nextTraceSnapshotAt) return;
        nextTraceSnapshotAt = Time.unscaledTime + 1f;
        if (SoloMode) { TraceWaiterSnapshot(soloWaiter); return; }
        foreach (var w in Object.FindObjectsByType<Waiter>(FindObjectsSortMode.None)) TraceWaiterSnapshot(w);
    }

    private void TraceWaiterSnapshot(Waiter soloWaiter)
    {
        if (soloWaiter == null) return;
        var movement = soloWaiter.GetComponent<WaiterMovementView>();
        var presenter = soloWaiter.GetComponent<BistroBuilderWaiterServicePresentation>();
        int carried = presenter != null && presenter.Props != null ? presenter.Props.CarriedCount : -1;
        string destination = movement != null && movement.CurrentDestination != null ? movement.CurrentDestination.name : "ninguno";
        Vector3 p = soloWaiter.transform.position;
        string key = soloWaiter.CurrentState + "|" + destination + "|" + carried + "|" +
            Mathf.RoundToInt(p.x * 2f) + "," + Mathf.RoundToInt(p.z * 2f);
        if (lastSnapshotKeys.TryGetValue(soloWaiter.WaiterId, out string previousKey) && previousKey == key) return;
        lastSnapshotKeys[soloWaiter.WaiterId] = key;
        Trace("  > camarero " + soloWaiter.WaiterId + " estado=" + soloWaiter.CurrentState + " pos=" + p.ToString("F2") +
            " destino=" + destination + " platosEnBandeja=" + carried +
            (movement != null && movement.IsMoving ? " (andando)" : string.Empty));
    }

    // Medicion de fluidez (build de prueba): fps reales, peor frame, tirones y, si el driver lo
    // permite, cuanto tarda la CPU (hilo principal) frente a la GPU en cada frame.
    private float perfWindowStart;
    private int perfFrames, perfSpikes, perfTotalFrames, perfTotalSpikes;
    private float perfWorst, perfTotalSeconds;
    private double perfCpu, perfRender, perfGpu;
    private int perfTimingSamples;
    private readonly FrameTiming[] perfTimings = new FrameTiming[1];

    private void TrackPerformance()
    {
        float dt = Time.unscaledDeltaTime;
        if (!soloServiceOpened) return;
        perfFrames++;
        perfWorst = Mathf.Max(perfWorst, dt);
        if (dt > 0.15f)
        {
            perfSpikes++;
            Trace("[TIRON] frame de " + (dt * 1000f).ToString("0") + " ms");
        }
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, perfTimings) > 0 && perfTimings[0].cpuMainThreadFrameTime > 0)
        {
            perfCpu += perfTimings[0].cpuMainThreadFrameTime;
            perfRender += perfTimings[0].cpuRenderThreadFrameTime;
            perfGpu += perfTimings[0].gpuFrameTime;
            perfTimingSamples++;
        }
        if (perfWindowStart <= 0f) perfWindowStart = Time.unscaledTime;
        float span = Time.unscaledTime - perfWindowStart;
        if (span < 5f) return;
        string timing = perfTimingSamples > 0
            ? " | cpu hilo principal " + (perfCpu / perfTimingSamples).ToString("0.0") + " ms, hilo de render " +
              (perfRender / perfTimingSamples).ToString("0.0") + " ms, gpu " + (perfGpu / perfTimingSamples).ToString("0.0") + " ms"
            : " | (el driver no da tiempos de cpu/gpu)";
        Trace("[FPS] " + (perfFrames / span).ToString("0.0") + " fps, peor frame " + (perfWorst * 1000f).ToString("0") +
            " ms, tirones>150ms=" + perfSpikes + timing + " | pantalla " + Screen.width + "x" + Screen.height +
            " calidad=" + QualitySettings.names[QualitySettings.GetQualityLevel()]);
        Trace("[COSTE CPU] " + BistroBuilderPerfProbe.DrainReport(perfFrames));
        perfTotalFrames += perfFrames; perfTotalSpikes += perfSpikes; perfTotalSeconds += span;
        perfWindowStart = Time.unscaledTime;
        perfFrames = 0; perfSpikes = 0; perfWorst = 0f;
        perfCpu = 0; perfRender = 0; perfGpu = 0; perfTimingSamples = 0;
    }

    private void Update()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try { UpdateHarness(); }
        finally { BistroBuilderPerfProbe.End("Arnes de prueba", __perf); }
    }

    private void UpdateHarness()
    {
        TrackPerformance();
        if (service == null) service = Object.FindFirstObjectByType<RestaurantServiceStateService>();
        if (testServiceTable == null) TryCreateTestServiceTable();
        TickSoloTest();

        // DIAGNOSTICO TEMPORAL (navegacion): un camarero aparece a veces tumbado justo en el
        // borde de una pared de la terraza. El volcado cada 5s puede no coincidir con el
        // instante exacto, asi que esto comprueba TODOS los frames si algun camarero se ha
        // movido de golpe una distancia enorme (empujón/teletransporte) o ha caido de golpe
        // en altura, y vuelca el contexto completo justo en ese instante.
        DetectWaiterTeleportsOrFalls();

        // PREVIEW-ONLY: vuelca el estado de la cocina cada 5s sin necesidad de pulsar ninguna tecla,
        // para poder diagnosticar por que ninguna linea llega a "lista para recoger" sin depender de
        // acertar el momento exacto de pulsar P.
        // SOLO PRUEBAS (preview): la cocina avanzada se queda bloqueada hoy sin empezar a
        // cocinar nada (bug real en investigacion aparte). Mientras tanto, forzamos cada 1s
        // que los platos en cola empiecen a procesarse de verdad (con su tiempo de cocinado
        // normal) para poder ver y ajustar las animaciones de recogida/servicio de los
        // camareros. Quitar esta llamada en cuanto la cocina real funcione sola.
        if (Time.unscaledTime >= nextForceCookQueueAt)
        {
            nextForceCookQueueAt = Time.unscaledTime + 1f;
            var advancedKitchen = Object.FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
            if (advancedKitchen != null)
            {
                int started = advancedKitchen.DebugForceStartQueuedWorkForTesting();
                if (started > 0)
                    Debug.Log("[PRUEBA COCINA] Forzados a empezar " + started + " plato(s) en cola.");
            }
        }

        if (Time.unscaledTime >= nextAutoKitchenDumpAt)
        {
            nextAutoKitchenDumpAt = Time.unscaledTime + 5f;
            DumpKitchenStatus();
            // Traza silenciosa (no toca "status"/la UI) para poder ver, a posteriori en el log,
            // por donde ha pasado cada camarero justo antes de un comportamiento extrano (p.ej.
            // aparecer fuera del edificio), sin depender de acertar el momento de pulsar P.
            Debug.Log(BuildWaiterStatusText());
        }

        if (Keyboard.current == null) return;

        if (service != null && Keyboard.current.oKey.wasPressedThisFrame)
        {
            bool opened = soloServiceOpened || TryOpenSoloService();
            if (opened)
            {
                status = "Servicio ABIERTO. " + status;
            }
            else
            {
                status = "No se pudo abrir (estado actual: " + service.CurrentState + ").";
            }
        }

        if (Keyboard.current.pKey.wasPressedThisFrame)
        {
            DumpWaiterStatus();
        }

        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            ForceSoloWaiter();
        }
    }

    // PREVIEW-ONLY: pide colocar, solo para estas pruebas, un mueble visible en el punto
    // donde la cocina (KitchenSystem.PickupPoint / BB_ServiceSurface) ya proyecta los platos y
    // bebidas de las lineas de comanda listas. Esa logica (BistroBuilderWaiterServiceVisualProjection)
    // ya existe y ya funciona; lo unico que faltaba era geometria visible bajo esos items, que hasta
    // ahora aparecian flotando sobre un punto vacio. No se toca el asset de escena: se instancia en
    // runtime, igual que el resto de ayudas de esta build de revision.
    private void TryCreateTestServiceTable()
    {
        var kitchen = Object.FindFirstObjectByType<KitchenSystem>();
        if (kitchen == null || kitchen.PickupPoint == null) return;
        if (!BistroBuilderWaiterServiceProps.TryResolveSurface(kitchen.gameObject, out Transform surface)) return;

        // Punto donde se coloca el camarero (WalkingToKitchen va al suelo bajo PickupPoint).
        Vector3 standPoint = kitchen.PickupPoint.position;
        float groundY = 0f;
        bool foundGround = false;
        foreach (RaycastHit hit in Physics.RaycastAll(standPoint + Vector3.up * 2f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
            if (!foundGround || hit.point.y < groundY) { groundY = hit.point.y; foundGround = true; }
        if (!foundGround) groundY = standPoint.y - 1f;

        // Geometria pensada para WaiterMovementView.MoveToSurfaceContact: el borde delantero del
        // pase queda a (radio de circulacion 0.28 + 0.125) del punto donde esta el camarero, y el
        // plato a 15 cm de ese borde; asi el punto de acercamiento calculado coincide con el sitio
        // donde ya esta el camarero y el plato queda dentro de su alcance (< 0.67 m).
        const float clearance = 0.405f;
        const float width = 1.6f, depth = 0.64f, topThickness = 0.06f, plateInset = 0.15f;
        float topY = Mathf.Max(groundY + 0.75f, surface.position.y);
        float frontZ = standPoint.z + clearance;
        float centerZ = frontZ + depth * 0.5f;

        testServiceTable = new GameObject("BB_TEST_MesaDePase");
        testServiceTable.transform.position = new Vector3(standPoint.x, groundY, centerZ);

        Material woodMaterial = BuildFallbackMaterial(new Color(0.42f, 0.28f, 0.16f));
        float legHeight = Mathf.Max(0.05f, topY - topThickness - groundY);
        GameObject support = CreateBox("Soporte", testServiceTable.transform,
            new Vector3(0f, legHeight * 0.5f, 0f), new Vector3(width - 0.1f, legHeight, depth - 0.1f), woodMaterial);
        GameObject top = CreateBox("Tablero", testServiceTable.transform,
            new Vector3(0f, legHeight + topThickness * 0.5f, 0f), new Vector3(width, topThickness, depth), woodMaterial);

        // Que Navigation la rodee como a cualquier mueble alto: sin esto los camareros cruzaban por dentro de la mesa de pase.
        var block = new GameObject("BB_NavPase"); block.transform.SetParent(testServiceTable.transform, false); block.transform.localPosition = new Vector3(0f, .65f, 0f);
        block.AddComponent<BoxCollider>().size = new Vector3(width, 1.3f, depth);
        Physics.SyncTransforms();
        FindFirstObjectByType<BistroBuilderNavigationService>()?.RebuildNavigationTopology();

        // La superficie de transferencia (donde aparece el plato) pasa a apoyarse en el tablero,
        // cerca del borde que mira al camarero. Asi el mueble de referencia del gesto es esta mesa.
        surface.SetParent(top.transform, true);
        surface.position = new Vector3(standPoint.x, topY, frontZ + plateInset);

        status = "Mesa de pase de PRUEBA: camarero en " + standPoint + " (suelo y=" + groundY.ToString("0.00") +
            "), plato en " + surface.position + ", borde delantero z=" + frontZ.ToString("0.00") + ".";
        Debug.Log("[DIAGNOSTICO CAMAREROS] " + status);
        Trace(status);
    }

    // Caja con la malla escalada (transform a escala 1) para que los hijos, como la superficie
    // de transferencia y los platos, no hereden una escala deformada.
    private static GameObject CreateBox(string name, Transform parent, Vector3 localCenter, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localCenter;
        box.transform.localRotation = Quaternion.identity;
        box.transform.localScale = Vector3.one;
        var filter = box.GetComponent<MeshFilter>();
        Mesh mesh = Object.Instantiate(filter.sharedMesh);
        Vector3[] vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = Vector3.Scale(vertices[i], size);
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        var collider = box.GetComponent<BoxCollider>();
        if (collider != null) collider.size = size;
        if (material != null) box.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static Material BuildFallbackMaterial(Color color)
    {
        string[] candidateShaders = {
            "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit",
            "HDRP/Lit", "Standard", "Sprites/Default"
        };
        foreach (string shaderName in candidateShaders)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) continue;
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            return material;
        }
        return null;
    }

    // PREVIEW-ONLY: el turno/plantilla real (4D) decide que camareros estan
    // "de servicio" en cada sesion. Esta tecla los ficha a todos a la fuerza
    // solo para poder revisar el movimiento de los 4 sin montar esa pantalla.
    private void ForceAllWaitersEligible()
    {
        var waiters = Object.FindObjectsByType<Waiter>(FindObjectsSortMode.None);
        int changed = 0;
        foreach (var w in waiters)
        {
            if (!w.IsStaffServiceEligible && w.TrySetStaffServiceEligibility(true)) changed++;
        }
        status = "Fichados a la fuerza: " + changed + "/" + waiters.Length + " camarero(s).";
        Debug.Log("[DIAGNOSTICO CAMAREROS] " + status);
    }

    private void DumpKitchenStatus()
    {
        var kitchens = Object.FindObjectsByType<KitchenSystem>(FindObjectsSortMode.None);
        var sb = new StringBuilder();
        sb.AppendLine("[DIAGNOSTICO COCINA] " + kitchens.Length + " cocina(s) encontrada(s):");
        foreach (var k in kitchens)
        {
            sb.AppendLine(
                $"  Cocina {k.KitchenId}: activa={k.isActiveAndEnabled} estado={k.CurrentState} " +
                $"pendientes={k.PendingOrderCount} lineaActiva={k.ActiveOrderLineId} " +
                $"restante={k.ActiveRemainingPreparationSeconds:0.00}s pickupPoint={(k.PickupPoint != null)}");
        }
        var advanced = Object.FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        if (advanced != null)
        {
            sb.AppendLine("  CocinaAvanzada: " + advanced.DebugDumpStations());
        }
        Debug.Log(sb.ToString());
    }

    private static string BuildWaiterStatusText()
    {
        var waiters = Object.FindObjectsByType<Waiter>(FindObjectsSortMode.None);
        var navService = Object.FindFirstObjectByType<BistroBuilderNavigationService>();
        var sb = new StringBuilder();
        sb.AppendLine("[DIAGNOSTICO CAMAREROS] " + waiters.Length + " encontrado(s):");
        foreach (var w in waiters)
        {
            var movementView = w.GetComponent<WaiterMovementView>();
            sb.AppendLine(
                $"  Camarero {w.WaiterId}: activo={w.gameObject.activeInHierarchy} " +
                $"estado={w.CurrentState} elegible={w.IsStaffServiceEligible} " +
                $"disponible={w.IsAvailable} mesaAsignada={(w.AssignedTable != null ? w.AssignedTable.TableId.ToString() : "ninguna")} " +
                $"pos={w.transform.position} " +
                $"moviendose={(movementView != null ? movementView.IsMoving.ToString() : "?")} " +
                $"destino={(movementView != null && movementView.CurrentDestination != null ? (movementView.CurrentDestination.name + "@" + movementView.CurrentDestination.position) : "ninguno")}");

            // DIAGNOSTICO TEMPORAL (navegacion): un camarero aparece a veces fuera del
            // edificio atravesando una pared; esto vuelca la traza real del sistema de
            // navegacion (Bloque 17) para ese camarero: en que estado esta, si esta
            // "bloqueado"/"esperando", cuanto lleva sin progresar y su ultima decision.
            if (navService != null &&
                navService.TryGetNavigationTrace("waiter:" + w.WaiterId, out var trace) &&
                trace != null)
            {
                sb.AppendLine(
                    $"    nav: estado={trace.state} esperando={trace.waitingReason} " +
                    $"recuperacion={trace.recoveryStage} bloqueadoPor={trace.blockerId} " +
                    $"cediendoA={trace.yieldingTo} progreso={trace.routeProgressMeters:0.00}/{trace.routeLengthMeters:0.00}m " +
                    $"segSinProgreso={trace.secondsWithoutProgress:0.00} replanificaciones={trace.replanCount} " +
                    $"recuperaciones={trace.recoveryCount} ultimaDecision={trace.lastDecision}");
            }
        }
        var coordinator = Object.FindFirstObjectByType<WaiterTaskCoordinator>();
        sb.AppendLine("WaiterTaskCoordinator encontrado=" + (coordinator != null) +
            (coordinator != null ? (" activo=" + coordinator.isActiveAndEnabled) : ""));
        return sb.ToString();
    }

    private void DetectWaiterTeleportsOrFalls()
    {
        var waiters = Object.FindObjectsByType<Waiter>(FindObjectsSortMode.None);
        foreach (var w in waiters)
        {
            Vector3 pos = w.transform.position;
            if (lastWaiterPositions.TryGetValue(w.WaiterId, out Vector3 last))
            {
                float horizontalJump = Vector2.Distance(
                    new Vector2(pos.x, pos.z), new Vector2(last.x, last.z));
                float verticalDrop = last.y - pos.y;
                if (horizontalJump > 1.5f || verticalDrop > 0.5f)
                {
                    var navService = Object.FindFirstObjectByType<BistroBuilderNavigationService>();
                    string navInfo = "sinDatosNav";
                    if (navService != null &&
                        navService.TryGetNavigationTrace("waiter:" + w.WaiterId, out var trace) &&
                        trace != null)
                    {
                        navInfo = $"estado={trace.state} esperando={trace.waitingReason} " +
                            $"recuperacion={trace.recoveryStage} bloqueadoPor={trace.blockerId} " +
                            $"ultimaDecision={trace.lastDecision}";
                    }
                    Debug.LogWarning(
                        "[DIAGNOSTICO CAMAREROS] SALTO/CAIDA BRUSCA camarero " + w.WaiterId +
                        " de " + last + " a " + pos +
                        " (horizontal=" + horizontalJump.ToString("0.00") +
                        "m vertical=" + verticalDrop.ToString("0.00") + "m) estadoCamarero=" +
                        w.CurrentState + " nav: " + navInfo);
                }
            }
            lastWaiterPositions[w.WaiterId] = pos;
        }
    }

    private void DumpWaiterStatus()
    {
        Debug.Log(BuildWaiterStatusText());
        status = "Diagnostico volcado al log (ver consola/Player.log).";
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(10, 80, 620, 24), "[PRUEBA] O = abrir servicio | P = volcar estado | L = fichar a todos a la fuerza.");
        if (!string.IsNullOrEmpty(status)) GUI.Label(new Rect(10, 102, 620, 24), status);
    }
}
