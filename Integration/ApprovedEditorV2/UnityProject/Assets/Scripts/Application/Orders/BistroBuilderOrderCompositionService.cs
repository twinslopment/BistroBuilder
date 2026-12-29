using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Construye una petición canónica de comanda a partir de un perfil de datos.
///
/// No crea ni modifica comandas. Su salida se entrega a
/// BistroBuilderCanonicalOrderService, que conserva la autoridad transaccional.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Orders/Order Composition Service")]
public sealed class BistroBuilderOrderCompositionService : MonoBehaviour
{
    public const string RuntimeRevision = "367F";

    [Header("Dependencias")]

    [SerializeField]
    private BistroBuilderRestaurantMenuService menuService;

    [SerializeField]
    private BistroBuilderMenuOfferService offerService;

    [SerializeField]
    private BistroBuilderMenuSelectionService selectionService;

    [SerializeField]
    private BistroBuilderOrderCompositionProfile compositionProfile;

    [Header("Depuración")]

    [SerializeField]
    private bool logComposition;

    private readonly List<BistroBuilderMenuOfferItemSnapshot> offerBuffer =
        new List<BistroBuilderMenuOfferItemSnapshot>(32);

    // Cada comensal pide su comida en los pases de la carta y, aparte, su bebida: una bebida no puede
    // ocupar el plato de un pase (antes dos clientes de cuatro se quedaban sin comer en el segundo pase).
    private readonly List<BistroBuilderMenuOfferItemSnapshot> foodOfferBuffer =
        new List<BistroBuilderMenuOfferItemSnapshot>();
    private readonly List<BistroBuilderMenuOfferItemSnapshot> drinkOfferBuffer =
        new List<BistroBuilderMenuOfferItemSnapshot>();
    private readonly List<BistroBuilderMenuOfferItemSnapshot> individualFood =
        new List<BistroBuilderMenuOfferItemSnapshot>();
    private readonly List<BistroBuilderMenuOfferItemSnapshot> groupFood =
        new List<BistroBuilderMenuOfferItemSnapshot>();
    private readonly Dictionary<string, long> remainingSharedPortions =
        new Dictionary<string, long>(StringComparer.Ordinal);

    private readonly List<string> orderableDishIds =
        new List<string>(32);

    private readonly List<string> normalizedCustomerIds =
        new List<string>(16);

    private readonly HashSet<string> uniqueCustomerIds =
        new HashSet<string>(StringComparer.Ordinal);

    private readonly HashSet<string> coveredCustomerIds =
        new HashSet<string>(StringComparer.Ordinal);

    private readonly List<string> consumerBuffer =
        new List<string>(32);

    // (29/12) La comanda se compone con lo que queda de verdad en la despensa para TODO el grupo. Si la composición de
    // la carta no cabe, se renuncia al plato compartido, luego a los platos para varios y por último se reparte lo que
    // más queda. Solo si ni así come todo el mundo se da la comanda por imposible.
    private enum StockPlan { FullMenu, WithoutSharedCourse, IndividualDishesOnly, MostAvailableFirst }

    private readonly BistroBuilderOrderStockLedger ledger = new BistroBuilderOrderStockLedger();
    private readonly Dictionary<string, long> initialSharedPortions = new Dictionary<string, long>(StringComparer.Ordinal);
    private readonly HashSet<string> excludedDishIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<BistroBuilderMenuOfferItemSnapshot> soldOutBuffer = new List<BistroBuilderMenuOfferItemSnapshot>();
    private StockPlan plan;
    private bool ranOut;

    /// <summary>La última comanda no se pudo componer porque no queda comida para todos los comensales.</summary>
    public bool LastFailureWasOutOfStock { get; private set; }

    public BistroBuilderRestaurantMenuService MenuService => menuService;
    public BistroBuilderMenuOfferService OfferService => offerService;
    public BistroBuilderMenuSelectionService SelectionService =>
        selectionService;
    public BistroBuilderOrderCompositionProfile CompositionProfile =>
        compositionProfile;

    private void Awake()
    {
        ResolveDependencies();

        if (!ValidateConfiguration(out string error))
        {
            Debug.LogError(error, this);
        }
    }

    public bool ValidateConfiguration(out string error) => CheckConfiguration(true, out error);

    private bool CheckConfiguration(bool full, out string error)
    {
        ResolveDependencies();

        if (menuService == null)
        {
            error = "Falta BistroBuilderRestaurantMenuService en el compositor.";
            return false;
        }

        if ((full || offerService == null) && !menuService.ValidateConfiguration(out error))
        {
            return false;
        }

        if (offerService != null &&
            !ReferenceEquals(offerService.MenuService, menuService))
        {
            error = "El compositor no comparte la oferta canónica.";
            return false;
        }

        if (selectionService != null)
        {
            if (full && !selectionService.ValidateConfiguration(out error))
            {
                return false;
            }

            if (offerService == null ||
                !ReferenceEquals(
                    selectionService.OfferService,
                    offerService
                ))
            {
                error = "El compositor no comparte la selección 2.1D.";
                return false;
            }
        }

        if (!full && offerService != null && !offerService.EnsureReady(out error)) return false;
        if (compositionProfile == null)
        {
            error = "Falta el perfil de composición de comandas 367F.";
            return false;
        }

        return compositionProfile.TryValidate(out error);
    }

    public bool TryBuildCreationRequest(
        string externalReferenceId,
        string tableReferenceId,
        string customerGroupReferenceId,
        IList<string> customerIds,
        BistroBuilderMealServiceAvailability mealService,
        out BistroBuilderCanonicalOrderCreationRequest request,
        out string error
    )
    {
        request = null;
        LastFailureWasOutOfStock = false;
        ranOut = false;

        if (!CheckConfiguration(false, out error))
        {
            return false;
        }

        if (!BistroBuilderMenuIdUtility.IsValidServiceMask(
                mealService,
                false
            ) ||
            mealService == BistroBuilderMealServiceAvailability.All)
        {
            error = "El compositor necesita un servicio de comida concreto.";
            return false;
        }

        if (!TryNormalizeCustomers(customerIds, out error))
        {
            return false;
        }

        if (!TryBuildOrderableDishList(mealService, out error))
        {
            LastFailureWasOutOfStock = ranOut;
            return false;
        }

        var availability = selectionService != null && offerService != null ? offerService.AvailabilityService : null;
        ledger.Begin(availability != null ? availability.RecipeCatalogService : null,
            availability != null ? availability.InventoryService : null);
        initialSharedPortions.Clear();
        foreach (var pair in remainingSharedPortions) initialSharedPortions.Add(pair.Key, pair.Value);

        StockPlan last = ledger.IsActive ? StockPlan.MostAvailableFirst : StockPlan.FullMenu;
        for (plan = StockPlan.FullMenu; plan <= last; plan++)
        {
            ranOut = false;
            ledger.Rewind();
            remainingSharedPortions.Clear();
            foreach (var pair in initialSharedPortions) remainingSharedPortions.Add(pair.Key, pair.Value);
            if (TryCompose(externalReferenceId, tableReferenceId, customerGroupReferenceId, mealService, out request, out error))
                return true;
            if (!ranOut) return false;
        }

        LastFailureWasOutOfStock = true;
        return false;
    }

    private bool TryCompose(
        string externalReferenceId,
        string tableReferenceId,
        string customerGroupReferenceId,
        BistroBuilderMealServiceAvailability mealService,
        out BistroBuilderCanonicalOrderCreationRequest request,
        out string error)
    {
        request = null;
        error = string.Empty;
        BistroBuilderCanonicalOrderCreationRequest candidate =
            new BistroBuilderCanonicalOrderCreationRequest
            {
                externalReferenceId = externalReferenceId,
                tableReferenceId = tableReferenceId,
                customerGroupReferenceId = customerGroupReferenceId,
                mealService = mealService,
                serviceMode = BistroBuilderServiceMode.TableService
            };

        coveredCustomerIds.Clear();
        IReadOnlyList<BistroBuilderCourseCompositionRule> rules =
            compositionProfile.Rules;

        for (int ruleIndex = 0; ruleIndex < rules.Count; ruleIndex++)
        {
            BistroBuilderCourseCompositionRule rule = rules[ruleIndex];

            if (rule == null || !rule.Enabled)
            {
                continue;
            }

            switch (rule.CompositionMode)
            {
                case BistroBuilderOrderLineCompositionMode
                    .SharedAllCustomers:
                    if (selectionService != null && foodOfferBuffer.Count > 0 && groupFood.Count == 0 || plan != StockPlan.FullMenu)
                        break;
                    consumerBuffer.Clear();
                    consumerBuffer.AddRange(normalizedCustomerIds);
                    if (!TryAddLine(
                            candidate,
                            rule,
                            0,
                            consumerBuffer,
                            out error
                        ))
                    {
                        // Sin género para el plato del centro, la mesa sigue pidiendo sus platos.
                        if (ranOut) break;
                        return false;
                    }

                    break;

                case BistroBuilderOrderLineCompositionMode
                    .IndividualPerCustomer:
                    int startIndex = candidate.lines.Count;
                    for (int customerIndex = 0;
                         customerIndex < normalizedCustomerIds.Count;
                         customerIndex++)
                    {
                        consumerBuffer.Clear();
                        consumerBuffer.Add(
                            normalizedCustomerIds[customerIndex]
                        );
                        if (!TryAddLine(
                                candidate,
                                rule,
                                customerIndex,
                                consumerBuffer,
                                out error, true
                            ))
                        {
                            return false;
                        }
                    }

                    if (!TryGroupSharedSelections(candidate, rule, startIndex, out error))
                        return false;
                    break;

                case BistroBuilderOrderLineCompositionMode.SharedGroups:
                    if (selectionService != null && foodOfferBuffer.Count > 0 && groupFood.Count == 0 || plan != StockPlan.FullMenu)
                        break;
                    int groupSize = Math.Max(2, rule.SharedGroupSize);

                    int groupOrdinal = 0;

                    for (int start = 0;
                         start < normalizedCustomerIds.Count;
                         start += groupSize)
                    {
                        consumerBuffer.Clear();
                        int end = Math.Min(
                            normalizedCustomerIds.Count,
                            start + groupSize
                        );

                        for (int customerIndex = start;
                             customerIndex < end;
                             customerIndex++)
                        {
                            consumerBuffer.Add(
                                normalizedCustomerIds[customerIndex]
                            );
                        }

                        if (!TryAddLine(
                                candidate,
                                rule,
                                groupOrdinal,
                                consumerBuffer,
                                out error
                            ))
                        {
                            if (ranOut) break;
                            return false;
                        }

                        groupOrdinal++;
                    }
                    break;

                default:
                    error = "El perfil contiene un modo de composición desconocido.";
                    return false;
            }

            if (candidate.lines.Count >
                BistroBuilderCourseAndSharingPolicy.MaximumLinesPerOrder)
            {
                error = "La composición supera el máximo de líneas por comanda.";
                return false;
            }
        }

        if (candidate.lines.Count > 0 && drinkOfferBuffer.Count > 0 && foodOfferBuffer.Count > 0 &&
            selectionService != null)
        {
            // Bebida individual para cada comensal, servida con el primer pase.
            int firstCourse = int.MaxValue;
            for (int lineIndex = 0; lineIndex < candidate.lines.Count; lineIndex++)
                firstCourse = Math.Min(firstCourse, candidate.lines[lineIndex].courseIndex);
            for (int customerIndex = 0; customerIndex < normalizedCustomerIds.Count; customerIndex++)
            {
                consumerBuffer.Clear();
                consumerBuffer.Add(normalizedCustomerIds[customerIndex]);
                if (!TryAddLine(candidate, firstCourse, 0, customerIndex, consumerBuffer, drinkOfferBuffer, out error))
                {
                    // Una bebida agotada no deja a nadie sin comer: ese comensal no la pide.
                    if (ranOut) break;
                    return false;
                }
            }
            if (candidate.lines.Count > BistroBuilderCourseAndSharingPolicy.MaximumLinesPerOrder)
            {
                error = "La composición supera el máximo de líneas por comanda.";
                return false;
            }
        }

        if (candidate.lines.Count == 0)
        {
            error = "El perfil no generó ninguna línea de comanda.";
            return false;
        }

        if (coveredCustomerIds.Count != normalizedCustomerIds.Count)
        {
            error = "La composición no cubre a todos los clientes del grupo.";
            return false;
        }

        request = candidate;
        error = string.Empty;

        if (logComposition)
        {
            Debug.Log(
                "367F compuso " + request.lines.Count +
                " línea(s) para " + normalizedCustomerIds.Count +
                " cliente(s) y " + CountDistinctCourses(request.lines) +
                " pase(s).",
                this
            );
        }

        return true;
    }

    private bool TryGroupSharedSelections(
        BistroBuilderCanonicalOrderCreationRequest request,
        BistroBuilderCourseCompositionRule rule,
        int startIndex,
        out string error)
    {
        error = string.Empty;
        if (remainingSharedPortions.Count == 0) return true;

        var selectedGroups = request.lines.Skip(startIndex)
            .Where(line => remainingSharedPortions.ContainsKey(line.dishId))
            .GroupBy(line => line.dishId)
            .ToArray();
        if (selectedGroups.Length == 0) return true;

        for (int i = request.lines.Count - 1; i >= startIndex; i--)
            if (remainingSharedPortions.ContainsKey(request.lines[i].dishId))
                request.lines.RemoveAt(i);

        // Las raciones elegidas de una en una vuelven a la cuenta y se descuentan al formar los grupos.
        foreach (var group in selectedGroups) ledger.Return(group.Key, group.Count());

        foreach (var group in selectedGroups)
        {
            if (!menuService.CatalogService.TryGetDefinition(group.Key, out var dish))
            {
                error = "No se pudo leer la ficha del plato compartido.";
                return false;
            }

            var consumers = group.Select(line => line.primaryCustomerId).ToList();
            int portions = (int)Math.Min(consumers.Count, remainingSharedPortions[group.Key]);
            while (portions >= dish.MinimumConsumers &&
                portions / PreparationCount(portions, dish.MaximumConsumers) < dish.MinimumConsumers)
                portions--;

            int assigned = 0;
            if (portions >= dish.MinimumConsumers)
            {
                int preparations = PreparationCount(portions, dish.MaximumConsumers);
                for (int i = 0; i < preparations; i++)
                {
                    int size = portions / preparations + (i < portions % preparations ? 1 : 0);
                    request.lines.Add(new BistroBuilderCanonicalOrderLineRequest(
                        dish.DishId, consumers[assigned], consumers.GetRange(assigned, size), rule.CourseIndex));
                    assigned += size;
                }
                remainingSharedPortions[group.Key] -= portions;
                ledger.Take(group.Key, portions);
            }

            for (int i = assigned; i < consumers.Count; i++)
            {
                consumerBuffer.Clear();
                consumerBuffer.Add(consumers[i]);
                if (!TryAddLine(request, rule.CourseIndex, rule.MenuDisplayOffset,
                    normalizedCustomerIds.IndexOf(consumers[i]), consumerBuffer, individualFood, out error))
                    return false;
            }
        }
        return true;
    }

    private static int PreparationCount(int portions, int maximum) =>
        (int)(((long)portions + maximum - 1) / maximum);

    private bool TryAddLine(
        BistroBuilderCanonicalOrderCreationRequest request,
        BistroBuilderCourseCompositionRule rule,
        int selectionOrdinal,
        List<string> consumers,
        out string error,
        bool collectIndividualChoices = false
    )
    {
        var candidates = foodOfferBuffer.Count == 0 ? offerBuffer :
            collectIndividualChoices ? (normalizedCustomerIds.Count > 1 && plan != StockPlan.IndividualDishesOnly ? foodOfferBuffer : individualFood) : groupFood;
        return TryAddLine(request, rule.CourseIndex, rule.MenuDisplayOffset, selectionOrdinal, consumers,
            candidates, out error);
    }

    private bool TryAddLine(
        BistroBuilderCanonicalOrderCreationRequest request,
        int courseIndex,
        int menuDisplayOffset,
        int selectionOrdinal,
        List<string> consumers,
        List<BistroBuilderMenuOfferItemSnapshot> candidates,
        out string error
    )
    {
        string primaryCustomerId =
            consumers != null && consumers.Count > 0
                ? consumers[0]
                : string.Empty;
        string dishId;

        if (ledger.IsActive && !TryExcludeSoldOut(candidates))
        {
            ranOut = true;
            error = "No queda género suficiente para servir a todo el grupo.";
            return false;
        }

        if (selectionService != null)
        {
            string selectionReferenceId =
                BistroBuilderOrderIdUtility.IsValid(primaryCustomerId)
                    ? primaryCustomerId
                    : request.customerGroupReferenceId;
            BistroBuilderMenuSelectionContext context =
                new BistroBuilderMenuSelectionContext(
                    request.mealService,
                    BistroBuilderServiceMode.TableService,
                    selectionReferenceId,
                    courseIndex,
                    selectionOrdinal,
                    menuDisplayOffset + selectionOrdinal
                );

            if (!selectionService.TrySelectFromCandidates(
                    context,
                    candidates,
                    ledger.IsActive && excludedDishIds.Count > 0 ? excludedDishIds : null,
                    out BistroBuilderMenuSelectionResult selection,
                    out error
                ))
            {
                return false;
            }

            dishId = selection.DishId;
        }
        else
        {
            int dishIndex = PositiveModulo(
                menuDisplayOffset + selectionOrdinal,
                orderableDishIds.Count
            );
            dishId = orderableDishIds[dishIndex];
        }

        request.lines.Add(
            new BistroBuilderCanonicalOrderLineRequest(
                dishId,
                primaryCustomerId,
                consumers,
                courseIndex
            )
        );
        ledger.Take(dishId, 1);

        for (int index = 0; index < consumers.Count; index++)
        {
            coveredCustomerIds.Add(consumers[index]);
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Aparta los platos que ya no caben en lo que queda. Falso si no cabe ninguno. En el último intento deja solo el
    /// plato del que quedan más raciones, para no gastar en uno el ingrediente que necesita otro comensal.
    /// </summary>
    private bool TryExcludeSoldOut(List<BistroBuilderMenuOfferItemSnapshot> candidates)
    {
        excludedDishIds.Clear();
        string best = null;
        long most = 0L;
        for (int index = 0; index < candidates.Count; index++)
        {
            string id = candidates[index].DishId;
            long left = candidates[index].IsOrderable ? ledger.PortionsLeft(id) : 0L;
            if (left < 1L) excludedDishIds.Add(id);
            else if (left > most) { most = left; best = id; }
        }
        if (best == null) return false;
        if (plan == StockPlan.MostAvailableFirst)
            for (int index = 0; index < candidates.Count; index++)
                if (candidates[index].DishId != best) excludedDishIds.Add(candidates[index].DishId);
        return true;
    }

    private bool TryNormalizeCustomers(
        IList<string> source,
        out string error
    )
    {
        normalizedCustomerIds.Clear();
        uniqueCustomerIds.Clear();

        if (source == null || source.Count == 0)
        {
            error = "El compositor necesita al menos un CustomerId.";
            return false;
        }

        for (int index = 0; index < source.Count; index++)
        {
            string customerId = BistroBuilderOrderIdUtility.Normalize(
                source[index]
            );

            if (!BistroBuilderOrderIdUtility.IsValid(customerId))
            {
                error = "El compositor recibió un CustomerId inválido.";
                return false;
            }

            if (!uniqueCustomerIds.Add(customerId))
            {
                error = "El compositor recibió un CustomerId duplicado.";
                return false;
            }

            normalizedCustomerIds.Add(customerId);
        }

        normalizedCustomerIds.Sort(StringComparer.Ordinal);
        error = string.Empty;
        return true;
    }

    private bool TryBuildOrderableDishList(
        BistroBuilderMealServiceAvailability mealService,
        out string error
    )
    {
        offerBuffer.Clear();
        foodOfferBuffer.Clear();
        drinkOfferBuffer.Clear();
        individualFood.Clear();
        groupFood.Clear();
        remainingSharedPortions.Clear();
        orderableDishIds.Clear();

        if (offerService != null)
        {
            if (!offerService.TryGetOffer(
                    mealService,
                    BistroBuilderServiceMode.TableService,
                    false,
                    offerBuffer,
                    out error
                ))
            {
                return false;
            }

            for (int index = 0; index < offerBuffer.Count; index++)
            {
                BistroBuilderMenuOfferItemSnapshot item = offerBuffer[index];

                if (item.IsOrderable)
                {
                    if (!menuService.CatalogService.TryGetDefinition(item.DishId, out var dish))
                        continue;
                    if (dish.Shareable && (item.Availability.AvailablePortions < dish.MinimumConsumers || selectionService == null))
                        continue;
                    orderableDishIds.Add(item.DishId);
                    if (item.CategoryId == BistroBuilderDishCategoryIdUtility.Beverage)
                        drinkOfferBuffer.Add(item);
                    else
                    {
                        foodOfferBuffer.Add(item);
                        if (dish.Shareable)
                            remainingSharedPortions.Add(item.DishId, item.Availability.AvailablePortions);
                        else
                        {
                            individualFood.Add(item);
                            if (dish.Course != BistroBuilderDishCourse.Dessert) groupFood.Add(item);
                        }
                    }
                }
            }
        }
        else
        {
            // Compatibilidad de los autotests aislados 367F. La escena
            // instalada por 2.1C siempre recibe offerService y el validador lo
            // exige; esta rama solo evalúa el estado persistente de carta y no
            // depende del inventario runtime de la escena.
            List<BistroBuilderMenuItemRuntimeState> legacyItems =
                new List<BistroBuilderMenuItemRuntimeState>();

            if (!menuService.TryGetSnapshot(legacyItems, out error))
            {
                return false;
            }

            for (int index = 0; index < legacyItems.Count; index++)
            {
                BistroBuilderMenuItemRuntimeState item = legacyItems[index];

                if (item != null &&
                    menuService.IsDishEligibleByMenuState(
                        item.DishId,
                        mealService,
                        out _
                    ) &&
                    menuService.CatalogService.TryGetDefinition(
                        item.DishId,
                        out BistroBuilderDishDefinition definition
                    ) && !definition.Shareable &&
                    definition.IsAvailableForServiceMode(
                        BistroBuilderServiceMode.TableService
                    ))
                {
                    orderableDishIds.Add(item.DishId);
                }
            }
        }

        // Quedan bebidas pero la comida se ha agotado: con eso no se atiende una mesa. Una carta solo de bebidas sí vale.
        if (offerService != null && selectionService != null && foodOfferBuffer.Count == 0 && orderableDishIds.Count > 0 &&
            offerService.TryGetOffer(mealService, BistroBuilderServiceMode.TableService, true, soldOutBuffer, out _))
        {
            for (int index = 0; index < soldOutBuffer.Count && !ranOut; index++)
                ranOut = soldOutBuffer[index].CategoryId != BistroBuilderDishCategoryIdUtility.Beverage &&
                    soldOutBuffer[index].Availability.State is BistroBuilderDishAvailabilityState.OutOfStock or
                        BistroBuilderDishAvailabilityState.LowStock;
            if (ranOut)
            {
                error = "Solo quedan bebidas: no hay comida para la mesa.";
                return false;
            }
        }

        if (orderableDishIds.Count == 0)
        {
            ranOut = true;
            error = "No existen platos pedibles para componer la comanda " +
                    "de mesa.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static int CountDistinctCourses(
        IList<BistroBuilderCanonicalOrderLineRequest> lines
    )
    {
        HashSet<int> courses = new HashSet<int>();

        for (int index = 0; index < lines.Count; index++)
        {
            courses.Add(lines[index].courseIndex);
        }

        return courses.Count;
    }

    private static int PositiveModulo(int value, int modulus)
    {
        if (modulus <= 0)
        {
            return 0;
        }

        int result = value % modulus;
        return result < 0 ? result + modulus : result;
    }

    private void ResolveDependencies()
    {
        if (menuService == null)
        {
            TryGetComponent(out menuService);
        }

        if (offerService == null)
        {
            TryGetComponent(out offerService);
        }

        if (selectionService == null)
        {
            TryGetComponent(out selectionService);
        }
    }

#if UNITY_EDITOR
    private void Reset()
    {
        ResolveDependencies();
    }
#endif
}
