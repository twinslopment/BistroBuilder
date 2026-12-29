using System;
using System.Collections.Generic;

/// <summary>
/// Cuenta provisional de la despensa mientras se compone una comanda.
///
/// La disponibilidad de la carta dice si queda AL MENOS una ración de cada plato. Una mesa pide varias a la vez y los
/// platos comparten ingredientes, así que cada línea se descuenta aquí con la misma regla que usará después la reserva
/// de inventario. No reserva nada: solo impide componer una comanda que el almacén rechazaría entera.
/// </summary>
public sealed class BistroBuilderOrderStockLedger
{
    private readonly Dictionary<string, long> remaining = new Dictionary<string, long>(StringComparer.Ordinal);
    private readonly Dictionary<string, List<BistroBuilderInventoryQuantityLine>> perPortion =
        new Dictionary<string, List<BistroBuilderInventoryQuantityLine>>(StringComparer.Ordinal);

    private BistroBuilderRecipeCatalogService recipes;
    private BistroBuilderInventoryService inventory;

    /// <summary>Falso si no hay recetario o almacén que consultar (autotests aislados): entonces no limita nada.</summary>
    public bool IsActive { get; private set; }

    public void Begin(BistroBuilderRecipeCatalogService recipeCatalog, BistroBuilderInventoryService inventoryService)
    {
        recipes = recipeCatalog;
        inventory = inventoryService;
        IsActive = recipes != null && inventory != null && inventory.IsInitialized;
        remaining.Clear();
        perPortion.Clear();
    }

    /// <summary>Vuelve a las existencias reales para probar otra composición.</summary>
    public void Rewind() => remaining.Clear();

    /// <summary>Raciones que aún se pueden servir de un plato con lo que queda sin comprometer.</summary>
    public long PortionsLeft(string dishId)
    {
        if (!IsActive) return long.MaxValue;
        List<BistroBuilderInventoryQuantityLine> need = Need(dishId);
        if (need == null) return 0L;

        long portions = long.MaxValue;
        for (int i = 0; i < need.Count; i++)
            portions = Math.Min(portions, Left(need[i].IngredientId) / need[i].CanonicalMilliUnits);
        return portions;
    }

    public void Take(string dishId, int portions) => Add(dishId, -portions);

    public void Return(string dishId, int portions) => Add(dishId, portions);

    private void Add(string dishId, int portions)
    {
        List<BistroBuilderInventoryQuantityLine> need = IsActive ? Need(dishId) : null;
        if (need == null) return;
        for (int i = 0; i < need.Count; i++)
            remaining[need[i].IngredientId] = Left(need[i].IngredientId) + need[i].CanonicalMilliUnits * portions;
    }

    private long Left(string ingredientId)
    {
        if (remaining.TryGetValue(ingredientId, out long left)) return left;
        left = inventory.TryGetStockSnapshot(ingredientId, out BistroBuilderInventoryStockSnapshot stock)
            ? stock.AvailableCanonicalMilliUnits : 0L;
        remaining[ingredientId] = left;
        return left;
    }

    private List<BistroBuilderInventoryQuantityLine> Need(string dishId)
    {
        if (perPortion.TryGetValue(dishId, out List<BistroBuilderInventoryQuantityLine> need)) return need;
        if (!recipes.TryGetRecipeByDishId(dishId, out BistroBuilderRecipeDefinition recipe) ||
            !BistroBuilderOrderInventoryLifecycleService.TryBuildReservationLines(recipe, 1, out need, out _))
            need = null;
        perPortion[dishId] = need;
        return need;
    }
}
