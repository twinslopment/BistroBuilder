using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Autoridad del lavado de vajilla: cada mesa que limpia un camarero deja una tanda de platos para el marmitón.
/// No decide quién trabaja (Staff Schedule), dónde se lava (equipo instalado) ni cómo se ve (Presentation).
/// Las tandas son trabajo visual en curso: no bloquean mesas ni el cierre y no se guardan en la partida.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Kitchen/Kitchen Porter Service")]
public sealed class BistroBuilderKitchenPorterService : MonoBehaviour
{
    private RestaurantServiceStateService serviceState;
    private BistroBuilderStaffScheduleService schedule;
    private BistroBuilderCanonicalOrderIntegrationService orders;

    public event Action PendingChanged;
    public event Action RuntimeReset;

    /// <summary>Tandas de platos que nadie ha empezado a lavar.</summary>
    public int Pending { get; private set; }
    public int Washing { get; private set; }
    public int Completed { get; private set; }
    public bool IsServiceRunning => serviceState != null &&
        serviceState.CurrentState is RestaurantServiceState.Open or RestaurantServiceState.Closing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (FindFirstObjectByType<BistroBuilderKitchenPorterService>() != null) return;
        var state = FindFirstObjectByType<RestaurantServiceStateService>();
        if (state == null || FindFirstObjectByType<BistroBuilderStaffScheduleService>() == null) return;
        state.gameObject.AddComponent<BistroBuilderKitchenPorterService>();
    }

    private void Awake()
    {
        serviceState = FindFirstObjectByType<RestaurantServiceStateService>();
        schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        orders = FindFirstObjectByType<BistroBuilderCanonicalOrderIntegrationService>();
    }

    private void OnEnable() => TableCleaningServiceFlow.TableCleaned += OnTableCleaned;
    private void OnDisable() => TableCleaningServiceFlow.TableCleaned -= OnTableCleaned;

    private void Update()
    {
        if (!BistroBuilderActiveServiceRuntimeLoadScope.IsRestoring || Pending + Washing == 0) return;
        Pending = Washing = 0;
        RuntimeReset?.Invoke();
        PendingChanged?.Invoke();
    }

    private void OnTableCleaned(RestaurantTable table)
    {
        if (table == null || !IsServiceRunning) return;
        Pending++;
        PendingChanged?.Invoke();
    }

    /// <summary>EmployeeId de los marmitones asignados al turno actual.</summary>
    public void CopyPortersOnDuty(List<string> destination)
    {
        destination.Clear();
        if (schedule != null && orders != null)
            schedule.CopyScheduledForAdapter(schedule.CurrentDayIndex, orders.CurrentMealService,
                BistroBuilderStaffOperationalAdapterIds.KitchenPorterAgent, destination);
    }

    public bool TryTakeBatch()
    {
        if (Pending == 0) return false;
        Pending--;
        Washing++;
        return true;
    }

    public void CompleteBatch()
    {
        if (Washing == 0) return;
        Washing--;
        Completed++;
        PendingChanged?.Invoke();
    }

    /// <summary>Devuelve a la cola una tanda que no se pudo terminar.</summary>
    public void ReturnBatch()
    {
        if (Washing == 0) return;
        Washing--;
        Pending++;
        PendingChanged?.Invoke();
    }

    public void ClearPending()
    {
        if (Pending == 0) return;
        Pending = 0;
        PendingChanged?.Invoke();
    }
}
