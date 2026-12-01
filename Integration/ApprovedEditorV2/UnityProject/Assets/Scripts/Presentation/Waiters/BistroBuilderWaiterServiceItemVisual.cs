using UnityEngine;

/// <summary>A disposable projection of an existing order line, never an inventory or custody authority.</summary>
public sealed class BistroBuilderWaiterServiceItemVisual : MonoBehaviour
{
    public string CanonicalOrderId;
    public string LineId;
    public RestaurantTable Table;
    public BistroBuilderBarServiceSpot BarSpot;
    public RestaurantOrder Order;
    public Transform Source;
    public Transform TableSupport;
    public int CarrierId;
    public bool IsDrink;
    public bool InInteraction;
}
