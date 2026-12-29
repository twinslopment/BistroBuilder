using System.Collections;
using UnityEngine;

/// <summary>
/// Gestiona la limpieza física de una mesa asignada a un camarero.
///
/// El flujo es:
/// - El camarero llega a la mesa sucia.
/// - Comienza la limpieza.
/// - Espera el tiempo configurado.
/// - Finaliza su tarea y queda disponible.
/// - La mesa vuelve a estar libre.
///
/// El camarero se libera antes de cambiar la mesa a Free para evitar
/// que un nuevo grupo reciba la mesa cuando todavía no hay camarero
/// disponible para atenderlo.
/// </summary>
public sealed class TableCleaningServiceFlow : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField]
    private Waiter waiter;

    [SerializeField]
    private WaiterMovementView waiterMovementView;

    [Header("Duraciones provisionales")]
    [SerializeField, Min(0.1f)]
    private float cleaningDuration = 3f;

    [Header("Limpieza visible (17/12)")]
    [Tooltip("Progreso del gesto LimpiarMesa (0-1) en que empieza la segunda pasada del paño.")]
    [SerializeField, Range(0f, 1f)]
    private float secondPassStart = 0.5f;

    [Tooltip("Segundos que tardan los platos y bebidas de la mesa en desvanecerse durante la segunda pasada.")]
    [SerializeField, Min(0.1f)]
    private float fadeDuration = 0.8f;

    private Coroutine activeRoutine;

    /// <summary>
    /// Un camarero ha terminado de recoger y limpiar una mesa. No se emite al
    /// cargar una partida ni al liberar mesas por otras vías.
    /// </summary>
    public static event System.Action<RestaurantTable> TableCleaned;

    private void OnEnable()
    {
        if (waiterMovementView != null)
        {
            waiterMovementView.DestinationReached +=
                HandleDestinationReached;
        }
    }

    private void OnDisable()
    {
        if (waiterMovementView != null)
        {
            waiterMovementView.DestinationReached -=
                HandleDestinationReached;
        }

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
    }

    private void Start()
    {
        ValidateConfiguration();
    }

    /// <summary>
    /// Detiene una limpieza transitoria antes de aplicar el estado cargado.
    /// El estado de la mesa y del camarero se restauran desde service.runtime.
    /// </summary>
    public void ResetForRuntimeLoad()
    {
        if (activeRoutine == null)
        {
            return;
        }

        StopCoroutine(activeRoutine);
        activeRoutine = null;
    }

    /// <summary>
    /// Detecta que el camarero ha llegado a su destino.
    /// Solo comienza la limpieza si estaba desplazándose
    /// específicamente hacia una mesa sucia.
    /// </summary>
    private void HandleDestinationReached(
        WaiterMovementView movementView
    )
    {
        if (waiter == null || activeRoutine != null)
            return;

        if (waiter.CurrentState !=
            WaiterState.WalkingToCleanTable)
        {
            return;
        }

        activeRoutine =
            StartCoroutine(CleanTableRoutine());
    }

    /// <summary>
    /// Ejecuta el tiempo de limpieza y devuelve la mesa
    /// al circuito normal de asignación.
    /// </summary>
    private IEnumerator CleanTableRoutine()
    {
        RestaurantTable table =
            waiter.AssignedTable;

        if (table == null)
        {
            Debug.LogError(
                $"El camarero {waiter.WaiterId} no tiene " +
                "una mesa asignada para limpiar.",
                waiter
            );

            activeRoutine = null;
            yield break;
        }

        if (table.CurrentState != TableState.Dirty)
        {
            Debug.LogError(
                $"La mesa {table.TableId} no está sucia.",
                table
            );

            activeRoutine = null;
            yield break;
        }

        if (table.AssignedCustomerGroup != null)
        {
            Debug.LogError(
                $"La mesa {table.TableId} todavía tiene " +
                "un grupo asignado.",
                table
            );

            activeRoutine = null;
            yield break;
        }

        waiter.SetState(
            WaiterState.CleaningTable
        );

        Debug.Log(
            $"Camarero {waiter.WaiterId} comienza a limpiar " +
            $"la mesa {table.TableId}.",
            this
        );

        // (17/12) El camarero pasa el paño (gesto LimpiarMesa: dos idas y vueltas). En la segunda pasada los platos y
        // bebidas que quedaron en la mesa se desvanecen (solo esos objetos, con fundido de opacidad), sin recogerlos.
        var items = BistroBuilderTableItemsFade.ItemsOn(table);
        var presenter = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
        bool animated = presenter != null && presenter.IsConfigured;
        Coroutine fade = StartCoroutine(FadeOnSecondPass(presenter, animated, items));
        var wipe = new BistroBuilderWaiterGestureResult();
        yield return BistroBuilderWaiterServicePresentation.Perform(
            waiter, BistroBuilderWaiterGesture.ClearTable, table.gameObject, cleaningDuration, wipe);
        if (animated && !wipe.Completed)
        {
            // Si el gesto no se pudo reproducir, la mesa se limpia igualmente en el tiempo de siempre.
            Debug.LogWarning($"Camarero {waiter.WaiterId}: no se pudo reproducir LimpiarMesa ({wipe.Error}); limpieza sin gesto.", this);
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeOnSecondPass(presenter, false, items));
            yield return new WaitForSeconds(cleaningDuration);
        }
        if (fade != null) StopCoroutine(fade);
        for (int i = 0; i < items.Count; i++)
            if (items[i] != null) items[i].gameObject.SetActive(false);

        // Comprobamos que la tarea no haya cambiado mientras
        // transcurría el tiempo de limpieza.
        if (waiter.AssignedTable != table)
        {
            Debug.LogWarning(
                "La asignación del camarero cambió " +
                "durante la limpieza.",
                this
            );

            activeRoutine = null;
            yield break;
        }

        if (table.CurrentState != TableState.Dirty)
        {
            Debug.LogWarning(
                $"La mesa {table.TableId} dejó de estar sucia " +
                "antes de terminar la limpieza.",
                this
            );

            activeRoutine = null;
            yield break;
        }

        Debug.Log(
            $"Camarero {waiter.WaiterId} ha terminado de limpiar " +
            $"la mesa {table.TableId}.",
            this
        );

        // La limpieza ya ha terminado antes de provocar nuevos eventos.
        activeRoutine = null;

        // Primero liberamos al camarero. De esta manera, cuando la mesa
        // pase a Free y sea asignada a otro grupo, el camarero ya estará
        // disponible para atenderla.
        waiter.ClearAssignment();

        // Este cambio activa TableAssignmentSystem. Si hay grupos esperando,
        // uno de ellos podrá recibir inmediatamente la mesa.
        table.SetState(
            TableState.Free
        );
        TableCleaned?.Invoke(table);
    }

    /// <summary>
    /// Espera a la segunda pasada del paño y desvanece los platos y bebidas de la mesa.
    /// </summary>
    private IEnumerator FadeOnSecondPass(BistroBuilderWaiterServicePresentation presenter, bool animated,
        System.Collections.Generic.List<BistroBuilderWaiterServiceItemVisual> items)
    {
        if (items.Count == 0) yield break;
        if (animated)
        {
            float limit = Time.time + 20f;
            while (Time.time < limit)
            {
                var props = presenter.Props;
                if (props != null && props.HasVisualContact && props.Gesture == BistroBuilderWaiterGesture.ClearTable &&
                    props.GestureProgress >= secondPassStart)
                    break;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(cleaningDuration * secondPassStart);
        }
        yield return BistroBuilderTableItemsFade.FadeOut(items, fadeDuration);
    }

    /// <summary>
    /// Comprueba que el componente dispone de las referencias necesarias.
    /// </summary>
    private void ValidateConfiguration()
    {
        if (waiter == null)
        {
            Debug.LogError(
                "TableCleaningServiceFlow necesita una referencia " +
                "a Waiter.",
                this
            );
        }

        if (waiterMovementView == null)
        {
            Debug.LogError(
                "TableCleaningServiceFlow necesita una referencia " +
                "a WaiterMovementView.",
                this
            );
        }
    }
}