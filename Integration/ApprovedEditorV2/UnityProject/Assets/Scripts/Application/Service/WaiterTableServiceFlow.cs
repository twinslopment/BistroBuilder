using System.Collections;
using UnityEngine;

public sealed class WaiterTableServiceFlow : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField]
    private Waiter waiter;

    [SerializeField]
    private WaiterMovementView waiterMovementView;

    [SerializeField]
    private OrderSystem orderSystem;

    [Header("Duraciones provisionales")]
    [SerializeField, Min(0.1f)]
    private float takingOrderDuration = 3f;

    // Un grupo al que no se consigue tomar nota no puede retener al camarero para siempre.
    private const int MaximumOrderAttempts = 3;

    private Coroutine activeServiceRoutine;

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

        if (activeServiceRoutine != null)
        {
            StopCoroutine(activeServiceRoutine);
            activeServiceRoutine = null;
        }
    }

    private void Start()
    {
        ValidateConfiguration();
    }

    /// <summary>
    /// Detiene la toma de comanda transitoria antes de aplicar un estado
    /// cargado. La comanda y los estados autoritativos se reconstruyen
    /// después desde service.runtime.
    /// </summary>
    public void ResetForRuntimeLoad()
    {
        if (activeServiceRoutine == null)
        {
            return;
        }

        StopCoroutine(activeServiceRoutine);
        activeServiceRoutine = null;
    }

    private void HandleDestinationReached(
        WaiterMovementView movementView
    )
    {
        if (waiter == null)
            return;

        if (waiter.CurrentState != WaiterState.WalkingToTable)
            return;

        if (activeServiceRoutine != null)
            return;

        activeServiceRoutine =
            StartCoroutine(WaitForCustomersAndTakeOrderRoutine());
    }

    private IEnumerator WaitForCustomersAndTakeOrderRoutine()
    {
        RestaurantTable table = waiter.AssignedTable;

        if (table == null)
        {
            Debug.LogError(
                $"El camarero {waiter.WaiterId} no tiene mesa asignada.",
                waiter
            );

            activeServiceRoutine = null;
            yield break;
        }

        CustomerGroup customerGroup = table.AssignedCustomerGroup;

        if (customerGroup == null)
        {
            Debug.LogError(
                $"La mesa {table.TableId} no tiene grupo asignado.",
                table
            );

            activeServiceRoutine = null;
            yield break;
        }

        Debug.Log(
            $"Camarero {waiter.WaiterId} espera a que el grupo " +
            $"{customerGroup.GroupId} esté preparado.",
            this
        );

        yield return new WaitUntil(() =>
            customerGroup.CurrentState ==
            CustomerGroupState.WaitingForWaiter
        );

        if (waiter.AssignedTable != table ||
            table.AssignedCustomerGroup != customerGroup)
        {
            Debug.LogWarning(
                "La asignación cambió mientras el camarero esperaba.",
                this
            );

            activeServiceRoutine = null;
            yield break;
        }

        waiter.SetState(WaiterState.TakingOrder);
        table.SetState(TableState.TakingOrder);
        customerGroup.SetState(CustomerGroupState.Ordering);

        // (23/12) Gestos reales: entrega la carta y, sin soltar el movimiento, toma nota con la tablet. La carta se retira
        // sola al terminar el pedido (BistroBuilderTableServiceProp). Sin personaje animado se conserva la espera de siempre.
        var presentation = waiter.GetComponent<BistroBuilderWaiterServicePresentation>();
        if (presentation != null && presentation.IsConfigured)
        {
            var deliverMenu = new BistroBuilderWaiterGestureResult();
            yield return BistroBuilderWaiterServicePresentation.Perform(waiter, BistroBuilderWaiterGesture.DeliverMenu, table.gameObject, 0.1f, deliverMenu);
            if (!deliverMenu.Completed) Debug.LogWarning("Camarero " + waiter.WaiterId + ": no pudo entregar la carta (" + deliverMenu.Error + ").", this);
        }
        // El grupo echa un vistazo a la carta y después pide cada comensal: cuantos más son, más tarda la mesa.
        var takeOrder = new BistroBuilderWaiterGestureResult();
        bool hasGestures = presentation != null && presentation.IsConfigured;
        int orderGestures = hasGestures ? BistroBuilderServiceTempo.OrderGestures(customerGroup.GroupSize) : 1;
        float orderSeconds = hasGestures ? takingOrderDuration : BistroBuilderServiceTempo.OrderSeconds(customerGroup.GroupSize);
        for (int diner = 0; diner < orderGestures; diner++)
        {
            yield return new WaitForSeconds(BistroBuilderServiceTempo.MenuReadingSeconds);
            if (waiter.AssignedTable != table || table.AssignedCustomerGroup != customerGroup) break;
            takeOrder = new BistroBuilderWaiterGestureResult();
            yield return BistroBuilderWaiterServicePresentation.Perform(waiter, BistroBuilderWaiterGesture.TakeOrder, table.gameObject, orderSeconds, takeOrder);
            if (!takeOrder.Completed) break;
        }
        if (!takeOrder.Completed)
        {
            Debug.LogWarning("Camarero " + waiter.WaiterId + ": no pudo reproducir TomarNota (" + takeOrder.Error + ").", this);
            yield return new WaitForSeconds(takingOrderDuration);
        }
        if (waiter.AssignedTable != table || table.AssignedCustomerGroup != customerGroup)
        {
            Debug.LogWarning("La asignación cambió mientras se tomaba nota.", this);
            activeServiceRoutine = null;
            yield break;
        }

        RestaurantOrder order =
            orderSystem.CreateOrder(table, waiter);

        if (order == null && orderSystem.LastOrderRanOutOfStock)
        {
            LetGroupLeave(table, customerGroup, waiter, true);
            activeServiceRoutine = null;
            yield break;
        }

        if (order == null)
        {
            Debug.LogError(
                $"No se pudo crear la comanda de la mesa {table.TableId}.",
                this
            );

            RecoverFailedOrderTaking(
                table,
                customerGroup,
                waiter
            );

            activeServiceRoutine = null;
            yield break;
        }

        if (RecoverIfCancelledOnCreation(order))
        {
            activeServiceRoutine = null;
            yield break;
        }

        bool sentToKitchen =
            order.TrySetState(OrderState.SentToKitchen);

        if (!sentToKitchen)
        {
            Debug.LogError(
                $"La comanda {order.OrderId} no pudo enviarse a cocina. " +
                order.LastTransitionError,
                this
            );

            if (orderSystem.CancelOrder(order))
            {
                RecoverFailedOrderTaking(
                    table,
                    customerGroup,
                    waiter
                );
            }
            else
            {
                Debug.LogError(
                    "La comanda fallida tampoco pudo cancelarse. " +
                    "Se mantiene el estado actual para evitar ocultar " +
                    "una divergencia.",
                    this
                );
            }

            activeServiceRoutine = null;
            yield break;
        }

        table.SetState(TableState.WaitingForFood);
        customerGroup.SetState(CustomerGroupState.WaitingForFood);

        Debug.Log(
            $"Comanda {order.OrderId} enviada a cocina para la mesa " +
            $"{table.TableId}.",
            this
        );

        waiter.ClearAssignment();

        activeServiceRoutine = null;
    }

    // Inventory can cancel synchronously inside OrderCreated if another
    // table reserved the last portion. Never dispatch or cancel that order again.
    private bool RecoverIfCancelledOnCreation(RestaurantOrder order)
    {
        if (order.CurrentState != OrderState.Cancelled) return false;
        RecoverFailedOrderTaking(order.Table, order.CustomerGroup, order.AssignedWaiter);
        return true;
    }

    /// <summary>
    /// Devuelve mesa, grupo y camarero a un estado operativo coherente cuando
    /// la creación o el envío de una comanda fallan.
    ///
    /// Antes de 367C el flujo podía quedar bloqueado en TakingOrder.
    /// </summary>
    private void RecoverFailedOrderTaking(
        RestaurantTable table,
        CustomerGroup customerGroup,
        Waiter waiter
    )
    {
        if (customerGroup != null && customerGroup.RegisterFailedOrderAttempt() >= MaximumOrderAttempts)
        {
            LetGroupLeave(table, customerGroup, waiter, false);
            return;
        }

        if (table != null &&
            table.AssignedCustomerGroup == customerGroup)
        {
            table.SetState(TableState.WaitingForWaiter);
        }

        if (customerGroup != null &&
            customerGroup.AssignedTable == table)
        {
            customerGroup.SetState(
                CustomerGroupState.WaitingForWaiter
            );
        }

        if (waiter != null &&
            waiter.AssignedTable == table)
        {
            waiter.ClearAssignment();
        }
    }

    /// <summary>
    /// El grupo se levanta sin haber pedido. La mesa no se ha usado, así que queda libre al momento y no hay nada que
    /// recoger ni que fregar.
    /// </summary>
    private void LetGroupLeave(RestaurantTable table, CustomerGroup customerGroup, Waiter servingWaiter, bool outOfStock)
    {
        if (servingWaiter != null && servingWaiter.AssignedTable == table) servingWaiter.ClearAssignment();
        if (customerGroup == null || customerGroup.AssignedTable != table) return;

        Debug.Log("Grupo " + customerGroup.GroupId + ": se marcha de la mesa " + table.TableId +
            (outOfStock ? " porque no queda comida para todos." : " porque no se le ha podido tomar nota."), this);
        orderSystem.ReportGroupLeftWithoutOrder(customerGroup, table, outOfStock);
        var bar = FindFirstObjectByType<BistroBuilderBarServiceSystem>();
        if (bar != null) bar.TrySettleTransferredCharges(customerGroup, out _);

        customerGroup.SetState(CustomerGroupState.Leaving);
        customerGroup.ClearAssignedTable();
        table.SetState(TableState.Free);
    }

    private void ValidateConfiguration()
    {
        if (waiter == null)
        {
            Debug.LogError(
                "WaiterTableServiceFlow necesita una referencia a Waiter.",
                this
            );
        }

        if (waiterMovementView == null)
        {
            Debug.LogError(
                "WaiterTableServiceFlow necesita una referencia " +
                "a WaiterMovementView.",
                this
            );
        }

        if (orderSystem == null)
        {
            Debug.LogError(
                "WaiterTableServiceFlow necesita una referencia a OrderSystem.",
                this
            );
        }
        else if (!orderSystem.ValidateConfiguration(
                     out string orderSystemError
                 ))
        {
            Debug.LogError(
                "OrderSystem no está preparado para tomar pedidos. " +
                orderSystemError,
                this
            );
        }
    }
}