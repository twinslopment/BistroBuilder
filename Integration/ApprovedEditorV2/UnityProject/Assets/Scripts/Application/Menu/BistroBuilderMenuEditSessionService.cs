using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sesión transaccional runtime para editar la carta del restaurante activo.
///
/// Todas las operaciones modifican un borrador aislado. El estado operativo
/// solo cambia al confirmar, mediante un único TryReplaceAll y una única
/// revisión observable. El commit usa control de concurrencia optimista para
/// impedir que una UI obsoleta sobrescriba cambios externos o una carga.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Menu/Menu Edit Session Service")]
public sealed partial class BistroBuilderMenuEditSessionService : MonoBehaviour
{
    public const string RuntimeRevision = "MENU-2.1B";

    [Header("Dependencias")]

    [SerializeField]
    private BistroBuilderRestaurantMenuService menuService;

    [SerializeField]
    private BistroBuilderRestaurantMenuCollectionService collectionService;

    [SerializeField]
    private BistroBuilderDishCatalogService catalogService;

    [SerializeField]
    private BistroBuilderDishCategoryCatalogService categoryCatalogService;

    [SerializeField]
    private BistroBuilderDishRecipeAuthoringService authoringService;

    [SerializeField]
    private BistroBuilderMenuCommercialPolicy commercialPolicy;

    [Header("Depuración")]

    [SerializeField]
    private bool logChanges = true;

    private readonly List<BistroBuilderMenuItemRuntimeState> draftItems =
        new List<BistroBuilderMenuItemRuntimeState>(32);

    private readonly Dictionary<string, BistroBuilderMenuItemRuntimeState>
        draftByDishId =
            new Dictionary<string, BistroBuilderMenuItemRuntimeState>(
                StringComparer.Ordinal
            );

    private readonly List<BistroBuilderDishDefinition> definitionBuffer =
        new List<BistroBuilderDishDefinition>(32);

    private readonly List<BistroBuilderMenuItemRuntimeState>
        categoryOrderBuffer =
            new List<BistroBuilderMenuItemRuntimeState>(16);

    private string sessionRestaurantId = string.Empty;
    private int baseRestaurantRevision;
    private int baseMenuRevision;
    private int draftChangeCount;
    private bool sessionOpen;
    private bool dirty;
    private BistroBuilderMenuEditSessionState state =
        BistroBuilderMenuEditSessionState.Closed;

    public event Action<BistroBuilderMenuEditSessionChangedEvent>
        SessionChanged;

    public BistroBuilderRestaurantMenuService MenuService => menuService;

    public BistroBuilderRestaurantMenuCollectionService CollectionService =>
        collectionService;

    public BistroBuilderDishCatalogService CatalogService => catalogService;

    public BistroBuilderDishCategoryCatalogService CategoryCatalogService =>
        categoryCatalogService;

    public BistroBuilderDishRecipeAuthoringService AuthoringService =>
        authoringService;

    public BistroBuilderMenuCommercialPolicy CommercialPolicy =>
        commercialPolicy;

    public bool HasOpenSession => sessionOpen;

    public bool HasPendingChanges => sessionOpen && dirty;

    public string SessionRestaurantId => sessionRestaurantId;

    public int BaseRestaurantRevision => baseRestaurantRevision;

    public int BaseMenuRevision => baseMenuRevision;

    public int DraftChangeCount => draftChangeCount;

    public int DraftItemCount => draftItems.Count;

    public BistroBuilderMenuEditSessionState State => state;

    private void Awake()
    {
        ResolveDependencies();

        if (!ValidateConfiguration(out string error))
        {
            Debug.LogError(error, this);
        }
    }

    public bool ValidateConfiguration(out string error)
    {
        ResolveDependencies();

        if (menuService == null)
        {
            error = "Falta BistroBuilderRestaurantMenuService.";
            return false;
        }

        if (collectionService == null)
        {
            error = "Falta BistroBuilderRestaurantMenuCollectionService.";
            return false;
        }

        if (catalogService == null)
        {
            error = "Falta BistroBuilderDishCatalogService.";
            return false;
        }

        if (categoryCatalogService == null)
        {
            error = "Falta BistroBuilderDishCategoryCatalogService.";
            return false;
        }

        if (commercialPolicy == null)
        {
            error = "Falta BistroBuilderMenuCommercialPolicy.";
            return false;
        }

        if (!commercialPolicy.TryValidate(out error) ||
            !catalogService.ValidateConfiguration(out error) ||
            !categoryCatalogService.ValidateConfiguration(out error) ||
            !menuService.ValidateConfiguration(out error) ||
            !collectionService.ValidateConfiguration(out error))
        {
            return false;
        }

        if (collectionService.MenuService != menuService ||
            collectionService.CatalogService != catalogService)
        {
            error = "La sesión no comparte los servicios canónicos de 2.1A.";
            return false;
        }

        if (menuService.CatalogService != catalogService)
        {
            error = "La carta activa no comparte el catálogo canónico.";
            return false;
        }

        if (menuService.CommercialPolicy != null &&
            menuService.CommercialPolicy != commercialPolicy)
        {
            error = "La sesión y la carta activa usan políticas distintas.";
            return false;
        }

        CopyDefinitionsForDraft(definitionBuffer);

        for (int index = 0; index < definitionBuffer.Count; index++)
        {
            BistroBuilderDishDefinition definition = definitionBuffer[index];

            if (definition == null ||
                !categoryCatalogService.TryGetDefinition(
                    definition.CategoryId,
                    out _
                ))
            {
                error = "La definición " +
                        (definition != null
                            ? definition.DishId
                            : "<nula>") +
                        " no tiene una categoría canónica registrada.";
                return false;
            }
        }

        if (sessionOpen && !TryValidateDraft(out error))
        {
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Abre una copia aislada de la carta activa. Solo puede existir una
    /// sesión para evitar dos borradores locales competidores.
    /// </summary>
    public bool TryBeginActiveSession(out string error)
    {
        if (sessionOpen)
        {
            error = "Ya existe una sesión de edición abierta.";
            return false;
        }

        if (!ValidateConfiguration(out error))
        {
            return false;
        }

        string activeRestaurantId = collectionService.ActiveRestaurantId;

        if (!collectionService.TryGetRestaurantSnapshot(
                activeRestaurantId,
                out BistroBuilderRestaurantMenuRuntimeState snapshot,
                out error
            ))
        {
            return false;
        }

        return InitializeDraft(snapshot, string.Empty, out error);
    }

    private bool InitializeDraft(BistroBuilderRestaurantMenuRuntimeState snapshot, string menuId, out string error)
    {
        sessionMenuId = menuId;
        draftItems.Clear();
        draftByDishId.Clear();

        for (int index = 0; index < snapshot.Items.Count; index++)
        {
            BistroBuilderMenuItemRuntimeState item = snapshot.Items[index];

            if (item == null)
            {
                error = "La carta activa contiene una entrada nula.";
                ResetSessionStorage();
                return false;
            }

            BistroBuilderMenuItemRuntimeState clone = item.Clone();
            draftItems.Add(clone);

            if (draftByDishId.ContainsKey(clone.DishId))
            {
                error = "La carta activa contiene el DishId duplicado " +
                        clone.DishId + ".";
                ResetSessionStorage();
                return false;
            }

            draftByDishId.Add(clone.DishId, clone);
        }

        NormalizeDisplayOrder(draftItems);
        sessionRestaurantId = snapshot.RestaurantId;
        baseRestaurantRevision = snapshot.Revision;
        baseMenuRevision = menuService.Revision;
        draftChangeCount = 0;
        dirty = false;
        sessionOpen = true;
        state = BistroBuilderMenuEditSessionState.OpenClean;

        if (!TryValidateDraft(out error))
        {
            ResetSessionStorage();
            return false;
        }

        Publish(
            BistroBuilderMenuDraftChangeType.SessionOpened,
            string.Empty
        );
        error = string.Empty;
        return true;
    }

    public bool TryGetDraftItemSnapshot(
        string dishId,
        out BistroBuilderMenuItemRuntimeState snapshot
    )
    {
        snapshot = null;

        if (!sessionOpen)
        {
            return false;
        }

        string normalized =
            BistroBuilderMenuIdUtility.NormalizeStableId(dishId);

        if (!draftByDishId.TryGetValue(
                normalized,
                out BistroBuilderMenuItemRuntimeState item
            ))
        {
            return false;
        }

        snapshot = item.Clone();
        return true;
    }

    public bool TryGetDraftItem(
        string dishId,
        out BistroBuilderMenuItemRuntimeState snapshot
    )
    {
        return TryGetDraftItemSnapshot(dishId, out snapshot);
    }

    /// <summary>
    /// Añade al borrador una definición runtime todavía no publicada en el
    /// catálogo operativo. Es el punto de entrada seguro para platos nuevos
    /// creados por 2.1G1/2.
    /// </summary>
    public BistroBuilderMenuMutationResult TryAddDishDefinition(
        BistroBuilderDishDefinition definition
    )
    {
        if (!EnsureSession(out BistroBuilderMenuMutationResult failure))
        {
            return failure;
        }

        string definitionError = string.Empty;

        if (definition == null ||
            !definition.TryValidate(out definitionError))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason
                    .DishDefinitionNotFound,
                string.IsNullOrWhiteSpace(definitionError)
                    ? "La definición runtime es nula o inválida."
                    : definitionError
            );
        }

        if (draftByDishId.ContainsKey(definition.DishId))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.DishAlreadyExists,
                "El plato ya está incluido en el borrador."
            );
        }

        if (!categoryCatalogService.TryGetDefinition(
                definition.CategoryId,
                out _
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidCategory,
                "La categoría del plato nuevo no está registrada."
            );
        }

        if (!BistroBuilderMenuPolicyEvaluator.CanAddDish(
                draftItems.Count,
                commercialPolicy,
                out string policyError
            ) ||
            !BistroBuilderMenuPolicyEvaluator.TryValidatePrice(
                definition.BasePriceCents,
                commercialPolicy,
                out policyError
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                policyError
            );
        }

        BistroBuilderMenuItemRuntimeState item =
            BistroBuilderMenuItemRuntimeState.FromDefinition(
                definition,
                draftItems.Count,
                true,
                true
            );
        draftItems.Add(item);
        draftByDishId.Add(item.DishId, item);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.DishAuthoringChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Plato nuevo añadido al borrador."
        );
    }

    /// <summary>
    /// Actualiza precio, dificultad y tiempo en una única mutación de
    /// borrador para que la autoría de plato no publique estados parciales.
    /// </summary>
    public BistroBuilderMenuMutationResult TrySetCommercialAndPreparation(
        string dishId,
        int priceCents,
        int difficulty,
        int preparationSeconds
    )
    {
        if (!TryResolveDraftItem(
                dishId,
                out BistroBuilderMenuItemRuntimeState item,
                out BistroBuilderMenuMutationResult failure
            ))
        {
            return failure;
        }

        if (!BistroBuilderMenuPolicyEvaluator.TryValidatePrice(
                priceCents,
                commercialPolicy,
                out string error
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidPrice,
                error
            );
        }

        if (difficulty <
                BistroBuilderDishDefinition.MinimumPreparationDifficulty ||
            difficulty >
                BistroBuilderDishDefinition.MaximumPreparationDifficulty ||
            preparationSeconds <
                BistroBuilderDishDefinition.MinimumPreparationSeconds ||
            preparationSeconds >
                BistroBuilderDishDefinition.MaximumPreparationSeconds)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidState,
                "La dificultad o el tiempo de preparación quedan fuera " +
                "del rango permitido."
            );
        }

        if (item.CurrentPriceCents == priceCents &&
            item.PreparationDifficulty == difficulty &&
            item.BasePreparationSeconds == preparationSeconds)
        {
            return NoChange(
                "El plato ya usa esos valores comerciales y de preparación."
            );
        }

        int previousPrice = item.CurrentPriceCents;
        int previousDifficulty = item.PreparationDifficulty;
        int previousSeconds = item.BasePreparationSeconds;
        item.SetPriceCents(priceCents);
        item.SetPreparationSettings(difficulty, preparationSeconds);

        if (!TryValidateDraft(out error))
        {
            item.SetPriceCents(previousPrice);
            item.SetPreparationSettings(
                previousDifficulty,
                previousSeconds
            );
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                error
            );
        }

        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.DishAuthoringChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Datos comerciales y de preparación actualizados."
        );
    }

    public bool TryGetDraftSnapshot(
        List<BistroBuilderMenuItemRuntimeState> destination,
        out string error
    )
    {
        if (destination == null)
        {
            error = "El destino del borrador es nulo.";
            return false;
        }

        if (!sessionOpen)
        {
            error = "No existe una sesión de edición abierta.";
            return false;
        }

        destination.Clear();

        for (int index = 0; index < draftItems.Count; index++)
        {
            destination.Add(draftItems[index].Clone());
        }

        destination.Sort(CompareItems);
        error = string.Empty;
        return true;
    }

    public BistroBuilderMenuMutationResult TryAddDish(string dishId)
    {
        if (!EnsureSession(out BistroBuilderMenuMutationResult failure))
        {
            return failure;
        }

        string normalized =
            BistroBuilderMenuIdUtility.NormalizeStableId(dishId);

        if (!BistroBuilderMenuIdUtility.IsValidStableId(normalized))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidDishId,
                "El DishId indicado no es válido."
            );
        }

        if (draftByDishId.ContainsKey(normalized))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.DishAlreadyExists,
                "El plato ya está incluido en el borrador."
            );
        }

        if (!BistroBuilderMenuPolicyEvaluator.CanAddDish(
                draftItems.Count,
                commercialPolicy,
                out string policyError
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                policyError
            );
        }

        if (!TryResolveDefinition(
                normalized,
                out BistroBuilderDishDefinition definition
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.DishDefinitionNotFound,
                "No existe una definición canónica para " + normalized + "."
            );
        }

        if (!categoryCatalogService.TryGetDefinition(
                definition.CategoryId,
                out _
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidCategory,
                "La categoría de " + normalized + " no está registrada."
            );
        }

        BistroBuilderMenuItemRuntimeState item =
            BistroBuilderMenuItemRuntimeState.FromDefinition(
                definition,
                draftItems.Count,
                true,
                true
            );

        draftItems.Add(item);
        draftByDishId.Add(item.DishId, item);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.DishAdded,
            item.DishId
        );

        return BistroBuilderMenuMutationResult.Success(
            "Plato añadido al borrador."
        );
    }

    public BistroBuilderMenuMutationResult TryRemoveDish(string dishId)
    {
        if (!TryResolveDraftItem(
                dishId,
                out BistroBuilderMenuItemRuntimeState item,
                out BistroBuilderMenuMutationResult failure
            ))
        {
            return failure;
        }

        draftItems.Remove(item);
        draftByDishId.Remove(item.DishId);
        NormalizeDisplayOrder(draftItems);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.DishRemoved,
            item.DishId
        );

        return BistroBuilderMenuMutationResult.Success(
            "Plato retirado del borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetEnabled(
        string dishId,
        bool value
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.Enabled == value)
        {
            return NoChange("El estado activo ya tenía ese valor.");
        }

        if (!BistroBuilderMenuPolicyEvaluator
                .CanApplySignatureDependentState(
                    item,
                    value,
                    item.Unlocked,
                    item.AvailableServices,
                    commercialPolicy,
                    out string policyError
                ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                policyError
            );
        }

        item.SetEnabled(value);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.EnabledChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Estado activo actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetUnlocked(
        string dishId,
        bool value
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.Unlocked == value)
        {
            return NoChange("El desbloqueo ya tenía ese valor.");
        }

        if (!BistroBuilderMenuPolicyEvaluator
                .CanApplySignatureDependentState(
                    item,
                    item.Enabled,
                    value,
                    item.AvailableServices,
                    commercialPolicy,
                    out string policyError
                ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                policyError
            );
        }

        item.SetUnlocked(value);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.UnlockChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Desbloqueo actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetPriceCents(
        string dishId,
        int priceCents
    )
    {
        if (!BistroBuilderMenuPolicyEvaluator.TryValidatePrice(
                priceCents,
                commercialPolicy,
                out string priceError
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidPrice,
                priceError
            );
        }

        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.CurrentPriceCents == priceCents)
        {
            return NoChange("El plato ya tenía ese precio.");
        }

        item.SetPriceCents(priceCents);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.PriceChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Precio actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetPreparationDifficulty(
        string dishId,
        int difficulty
    )
    {
        if (difficulty <
                BistroBuilderDishDefinition.MinimumPreparationDifficulty ||
            difficulty >
                BistroBuilderDishDefinition.MaximumPreparationDifficulty)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidState,
                "La dificultad debe estar entre " +
                BistroBuilderDishDefinition.MinimumPreparationDifficulty +
                " y " +
                BistroBuilderDishDefinition.MaximumPreparationDifficulty +
                "."
            );
        }

        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (!TryResolveDefinition(
                item.DishId,
                out BistroBuilderDishDefinition definition
            ) || definition == null)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason
                    .DishDefinitionNotFound,
                "No existe una definición canónica para " +
                item.DishId + "."
            );
        }

        int currentDifficulty =
            item.ResolvePreparationDifficulty(definition);
        int currentSeconds =
            item.ResolveBasePreparationSeconds(definition);

        if (currentDifficulty == difficulty)
        {
            return NoChange("El plato ya tenía esa dificultad.");
        }

        item.SetPreparationSettings(difficulty, currentSeconds);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType
                .PreparationDifficultyChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Dificultad actualizada en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetBasePreparationSeconds(
        string dishId,
        int preparationSeconds
    )
    {
        if (preparationSeconds <
                BistroBuilderDishDefinition.MinimumPreparationSeconds ||
            preparationSeconds >
                BistroBuilderDishDefinition.MaximumPreparationSeconds)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidState,
                "El tiempo de preparación queda fuera del rango permitido."
            );
        }

        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (!TryResolveDefinition(
                item.DishId,
                out BistroBuilderDishDefinition definition
            ) || definition == null)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason
                    .DishDefinitionNotFound,
                "No existe una definición canónica para " +
                item.DishId + "."
            );
        }

        int currentDifficulty =
            item.ResolvePreparationDifficulty(definition);
        int currentSeconds =
            item.ResolveBasePreparationSeconds(definition);

        if (currentSeconds == preparationSeconds)
        {
            return NoChange("El plato ya tenía ese tiempo de preparación.");
        }

        item.SetPreparationSettings(
            currentDifficulty,
            preparationSeconds
        );
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.PreparationTimeChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Tiempo de preparación actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetAvailability(
        string dishId,
        BistroBuilderMealServiceAvailability availability
    )
    {
        if (!BistroBuilderMenuIdUtility.IsValidServiceMask(
                availability,
                true
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidAvailability,
                "La máscara de servicios contiene valores desconocidos."
            );
        }

        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.AvailableServices == availability)
        {
            return NoChange("El plato ya tenía esa disponibilidad.");
        }

        if (!BistroBuilderMenuPolicyEvaluator
                .CanApplySignatureDependentState(
                    item,
                    item.Enabled,
                    item.Unlocked,
                    availability,
                    commercialPolicy,
                    out string policyError
                ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                policyError
            );
        }

        item.SetAvailableServices(availability);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.AvailabilityChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Servicios actualizados en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetManuallySoldOut(
        string dishId,
        bool value
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.ManuallySoldOut == value)
        {
            return NoChange("El agotado manual ya tenía ese valor.");
        }

        item.SetManuallySoldOut(value);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.SoldOutChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Agotado manual actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TrySetSignatureDish(
        string dishId,
        bool value
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (item.SignatureDish == value)
        {
            return NoChange("El estado de plato firma ya tenía ese valor.");
        }

        if (!BistroBuilderMenuPolicyEvaluator.CanSetSignatureDish(
                draftItems,
                item,
                value,
                commercialPolicy,
                out BistroBuilderMenuMutationFailureReason failureReason,
                out string policyError
            ))
        {
            return Fail(
                failureReason,
                policyError
            );
        }

        item.SetSignatureDish(value);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.SignatureChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Plato firma actualizado en el borrador."
        );
    }

    public BistroBuilderMenuMutationResult TryMoveDish(
        string dishId,
        int targetIndex
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (draftItems.Count <= 1)
        {
            return NoChange("La carta solo contiene un plato.");
        }

        int currentIndex = draftItems.IndexOf(item);
        int clampedTarget = Mathf.Clamp(
            targetIndex,
            0,
            draftItems.Count - 1
        );

        if (currentIndex == clampedTarget)
        {
            return NoChange("El plato ya ocupa esa posición.");
        }

        draftItems.RemoveAt(currentIndex);
        draftItems.Insert(clampedTarget, item);
        ReindexDisplayOrderPreservingCurrentOrder(draftItems);
        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.OrderChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Orden actualizado en el borrador."
        );
    }

    /// <summary>
    /// Restaura de forma atómica los valores editables publicados por la
    /// definición canónica. Conserva el desbloqueo y la posición actual,
    /// porque pertenecen respectivamente a progresión y organización del
    /// restaurante, no a los valores por defecto del plato.
    /// </summary>
    public BistroBuilderMenuMutationResult TryRestoreDishDefaults(
        string dishId
    )
    {
        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (!TryResolveDefinition(
                item.DishId,
                out BistroBuilderDishDefinition definition
            ) ||
            definition == null)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason
                    .DishDefinitionNotFound,
                "No existe una definición canónica para " +
                item.DishId + "."
            );
        }

        if (!BistroBuilderMenuPolicyEvaluator.TryValidatePrice(
                definition.BasePriceCents,
                commercialPolicy,
                out string priceError
            ))
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidPrice,
                priceError
            );
        }

        bool changed =
            item.CurrentPriceCents != definition.BasePriceCents ||
            !item.Enabled ||
            item.ManuallySoldOut ||
            item.SignatureDish ||
            item.AvailableServices != definition.DefaultAvailability ||
            item.ResolvePreparationDifficulty(definition) !=
                definition.Complexity ||
            item.ResolveBasePreparationSeconds(definition) !=
                definition.BasePreparationSeconds;

        if (!changed)
        {
            return NoChange(
                "El plato ya usa sus valores editables predeterminados."
            );
        }

        int previousPrice = item.CurrentPriceCents;
        bool previousEnabled = item.Enabled;
        bool previousSoldOut = item.ManuallySoldOut;
        bool previousSignature = item.SignatureDish;
        BistroBuilderMealServiceAvailability previousAvailability =
            item.AvailableServices;
        int previousDifficulty = item.PreparationDifficulty;
        int previousPreparationSeconds = item.BasePreparationSeconds;

        item.SetPriceCents(definition.BasePriceCents);
        item.SetEnabled(true);
        item.SetManuallySoldOut(false);
        item.SetSignatureDish(false);
        item.SetAvailableServices(definition.DefaultAvailability);
        item.SetPreparationSettings(
            definition.Complexity,
            definition.BasePreparationSeconds
        );

        if (!TryValidateDraft(out string validationError))
        {
            item.SetPriceCents(previousPrice);
            item.SetEnabled(previousEnabled);
            item.SetManuallySoldOut(previousSoldOut);
            item.SetSignatureDish(previousSignature);
            item.SetAvailableServices(previousAvailability);
            item.SetPreparationSettings(
                previousDifficulty,
                previousPreparationSeconds
            );
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                validationError
            );
        }

        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.DefaultsRestored,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Valores predeterminados restaurados en el borrador."
        );
    }

    /// <summary>
    /// Desplaza un plato dentro de su categoría visible sin alterar el orden
    /// relativo de otras categorías. Intercambia órdenes globales ya
    /// existentes, por lo que nunca crea posiciones duplicadas.
    /// </summary>
    public BistroBuilderMenuMutationResult TryMoveDishWithinCategory(
        string dishId,
        int direction
    )
    {
        if (direction != -1 && direction != 1)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason.InvalidState,
                "La dirección debe ser -1 o 1."
            );
        }

        if (!TryResolveDraftItem(dishId, out var item, out var failure))
        {
            return failure;
        }

        if (!TryResolveDefinition(
                item.DishId,
                out BistroBuilderDishDefinition definition
            ) ||
            definition == null)
        {
            return Fail(
                BistroBuilderMenuMutationFailureReason
                    .DishDefinitionNotFound,
                "No existe una definición canónica para " +
                item.DishId + "."
            );
        }

        categoryOrderBuffer.Clear();

        for (int index = 0; index < draftItems.Count; index++)
        {
            BistroBuilderMenuItemRuntimeState candidate = draftItems[index];

            if (candidate != null &&
                TryResolveDefinition(
                    candidate.DishId,
                    out BistroBuilderDishDefinition candidateDefinition
                ) &&
                candidateDefinition != null &&
                string.Equals(
                    candidateDefinition.CategoryId,
                    definition.CategoryId,
                    StringComparison.Ordinal
                ))
            {
                categoryOrderBuffer.Add(candidate);
            }
        }

        categoryOrderBuffer.Sort(CompareItems);
        int currentIndex = categoryOrderBuffer.IndexOf(item);
        int targetIndex = currentIndex + direction;

        if (currentIndex < 0 ||
            targetIndex < 0 ||
            targetIndex >= categoryOrderBuffer.Count)
        {
            return NoChange(
                direction < 0
                    ? "El plato ya es el primero de su categoría."
                    : "El plato ya es el último de su categoría."
            );
        }

        BistroBuilderMenuItemRuntimeState other =
            categoryOrderBuffer[targetIndex];
        int currentOrder = item.DisplayOrder;
        int otherOrder = other.DisplayOrder;
        item.SetDisplayOrder(otherOrder);
        other.SetDisplayOrder(currentOrder);
        draftItems.Sort(CompareItems);

        if (!TryValidateDraft(out string validationError))
        {
            item.SetDisplayOrder(currentOrder);
            other.SetDisplayOrder(otherOrder);
            draftItems.Sort(CompareItems);
            return Fail(
                BistroBuilderMenuMutationFailureReason.PolicyViolation,
                validationError
            );
        }

        CompleteDraftChange(
            BistroBuilderMenuDraftChangeType.CategoryOrderChanged,
            item.DishId
        );
        return BistroBuilderMenuMutationResult.Success(
            "Orden dentro de la categoría actualizado."
        );
    }

    /// <summary>
    /// Aplica el borrador de forma atómica. Un cambio externo en la carta o
    /// en el restaurante activo convierte la sesión en conflicto y no altera
    /// el estado operativo.
    /// </summary>
    public bool TryCommit(
        out BistroBuilderMenuEditCommitResult result,
        out string error
    )
    {
        result = default(BistroBuilderMenuEditCommitResult);

        if (!sessionOpen)
        {
            error = "No existe una sesión de edición abierta.";
            return false;
        }

        if (!ValidateConfiguration(out error))
        {
            return false;
        }

        if (dirty && !CanEdit)
        {
            error = "La carta se puede editar cuando el restaurante esté cerrado.";
            return false;
        }
        if (!string.IsNullOrEmpty(sessionMenuId)) return TryCommitNamed(out result, out error);

        if (!string.Equals(
                collectionService.ActiveRestaurantId,
                sessionRestaurantId,
                StringComparison.Ordinal
            ))
        {
            return FailConflict(
                "El restaurante activo cambió mientras se editaba la carta.",
                out result,
                out error
            );
        }

        if (!collectionService.TryGetRestaurantSnapshot(
                sessionRestaurantId,
                out BistroBuilderRestaurantMenuRuntimeState current,
                out error
            ))
        {
            return false;
        }

        if (current.Revision != baseRestaurantRevision ||
            menuService.Revision != baseMenuRevision)
        {
            return FailConflict(
                "La carta cambió fuera de la sesión y el borrador está obsoleto.",
                out result,
                out error
            );
        }

        if (!TryValidateDraft(out error))
        {
            return false;
        }

        int previousRevision = current.Revision;
        int appliedChanges = draftChangeCount;

        if (!dirty)
        {
            result = new BistroBuilderMenuEditCommitResult(
                true,
                false,
                sessionRestaurantId,
                previousRevision,
                previousRevision,
                0,
                "La sesión no contenía cambios."
            );
            CloseSession(
                BistroBuilderMenuEditSessionState.Committed,
                BistroBuilderMenuDraftChangeType.SessionCommitted
            );
            error = string.Empty;
            return true;
        }

        if (!collectionService.TryReplaceActiveRestaurantItems(
                draftItems,
                baseRestaurantRevision,
                baseMenuRevision,
                true,
                out int replacedPreviousRevision,
                out int appliedRestaurantRevision,
                out error
            ))
        {
            return false;
        }

        result = new BistroBuilderMenuEditCommitResult(
            true,
            true,
            sessionRestaurantId,
            replacedPreviousRevision,
            appliedRestaurantRevision,
            appliedChanges,
            "La carta se aplicó de forma atómica."
        );

        CloseSession(
            BistroBuilderMenuEditSessionState.Committed,
            BistroBuilderMenuDraftChangeType.SessionCommitted
        );
        error = string.Empty;
        return true;
    }

    public bool TryDiscard(out string error)
    {
        if (!sessionOpen)
        {
            error = "No existe una sesión de edición abierta.";
            return false;
        }

        CloseSession(
            BistroBuilderMenuEditSessionState.Discarded,
            BistroBuilderMenuDraftChangeType.SessionDiscarded
        );
        error = string.Empty;
        return true;
    }

    private bool TryValidateDraft(out string error)
    {
        if (!BistroBuilderMenuPolicyEvaluator.TryValidateMenu(
                draftItems,
                commercialPolicy,
                out error
            ))
        {
            return false;
        }

        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

        for (int index = 0; index < draftItems.Count; index++)
        {
            BistroBuilderMenuItemRuntimeState item = draftItems[index];

            if (!item.TryValidateStructure(out error))
            {
                return false;
            }

            if (!ids.Add(item.DishId))
            {
                error = "El borrador contiene el DishId duplicado " +
                        item.DishId + ".";
                return false;
            }

            if (!TryResolveDefinition(
                    item.DishId,
                    out BistroBuilderDishDefinition definition
                ) ||
                definition == null)
            {
                error = "El borrador referencia un plato inexistente: " +
                        item.DishId + ".";
                return false;
            }

            if (!categoryCatalogService.TryGetDefinition(
                    definition.CategoryId,
                    out _
                ))
            {
                error = "El plato " + item.DishId +
                        " referencia una categoría no registrada.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private bool EnsureSession(
        out BistroBuilderMenuMutationResult failure
    )
    {
        if (sessionOpen && CanEdit)
        {
            failure = default(BistroBuilderMenuMutationResult);
            return true;
        }

        failure = Fail(
            BistroBuilderMenuMutationFailureReason.NoActiveEditSession,
            sessionOpen ? "La carta se puede editar cuando el restaurante esté cerrado." : "No existe una sesión de edición abierta."
        );
        return false;
    }

    private bool TryResolveDraftItem(
        string dishId,
        out BistroBuilderMenuItemRuntimeState item,
        out BistroBuilderMenuMutationResult failure
    )
    {
        item = null;

        if (!EnsureSession(out failure))
        {
            return false;
        }

        string normalized =
            BistroBuilderMenuIdUtility.NormalizeStableId(dishId);

        if (!BistroBuilderMenuIdUtility.IsValidStableId(normalized))
        {
            failure = Fail(
                BistroBuilderMenuMutationFailureReason.InvalidDishId,
                "El DishId indicado no es válido."
            );
            return false;
        }

        if (!draftByDishId.TryGetValue(normalized, out item))
        {
            failure = Fail(
                BistroBuilderMenuMutationFailureReason.DishNotInMenu,
                "El plato no está incluido en el borrador."
            );
            return false;
        }

        failure = default(BistroBuilderMenuMutationResult);
        return true;
    }

    private void CompleteDraftChange(
        BistroBuilderMenuDraftChangeType changeType,
        string dishId
    )
    {
        dirty = true;
        draftChangeCount++;
        state = BistroBuilderMenuEditSessionState.OpenDirty;
        Publish(changeType, dishId);
    }

    private bool FailConflict(
        string message,
        out BistroBuilderMenuEditCommitResult result,
        out string error
    )
    {
        state = BistroBuilderMenuEditSessionState.Conflict;
        Publish(
            BistroBuilderMenuDraftChangeType.SessionConflict,
            string.Empty
        );
        result = new BistroBuilderMenuEditCommitResult(
            false,
            dirty,
            sessionRestaurantId,
            baseRestaurantRevision,
            baseRestaurantRevision,
            0,
            message
        );
        error = message;
        return false;
    }

    private void CloseSession(
        BistroBuilderMenuEditSessionState terminalState,
        BistroBuilderMenuDraftChangeType changeType
    )
    {
        state = terminalState;
        sessionOpen = false;
        dirty = false;
        Publish(changeType, string.Empty);
        draftItems.Clear();
        draftByDishId.Clear();
        sessionRestaurantId = string.Empty;
        sessionMenuId = string.Empty;
        baseRestaurantRevision = 0;
        baseMenuRevision = 0;
        draftChangeCount = 0;
    }

    private void ResetSessionStorage()
    {
        sessionOpen = false;
        dirty = false;
        draftItems.Clear();
        draftByDishId.Clear();
        sessionRestaurantId = string.Empty;
        sessionMenuId = string.Empty;
        baseRestaurantRevision = 0;
        baseMenuRevision = 0;
        draftChangeCount = 0;
        state = BistroBuilderMenuEditSessionState.Closed;
    }

    private void Publish(
        BistroBuilderMenuDraftChangeType changeType,
        string dishId
    )
    {
        BistroBuilderMenuEditSessionChangedEvent change =
            new BistroBuilderMenuEditSessionChangedEvent(
                sessionRestaurantId,
                changeType,
                dishId,
                baseRestaurantRevision,
                draftChangeCount,
                state
            );

        SessionChanged?.Invoke(change);

        if (logChanges)
        {
            Debug.Log(
                "Edición de carta " + changeType +
                " para " +
                (string.IsNullOrWhiteSpace(sessionRestaurantId)
                    ? "<sin restaurante>"
                    : sessionRestaurantId) +
                ". Cambios: " + draftChangeCount + ".",
                this
            );
        }
    }

    private void ResolveDependencies()
    {
        if (menuService == null)
        {
            TryGetComponent(out menuService);
        }

        if (collectionService == null)
        {
            TryGetComponent(out collectionService);
        }

        if (catalogService == null)
        {
            TryGetComponent(out catalogService);
        }

        if (categoryCatalogService == null)
        {
            TryGetComponent(out categoryCatalogService);
        }

        if (authoringService == null)
        {
            TryGetComponent(out authoringService);
        }
    }

    private bool TryResolveDefinition(
        string dishId,
        out BistroBuilderDishDefinition definition
    )
    {
        definition = null;

        if (authoringService != null &&
            authoringService.TryResolveDraftDefinition(
                dishId,
                out definition
            ))
        {
            return definition != null;
        }

        return catalogService != null &&
               catalogService.TryGetDefinition(dishId, out definition);
    }

    private void CopyDefinitionsForDraft(
        List<BistroBuilderDishDefinition> destination
    )
    {
        if (authoringService != null &&
            authoringService.HasOpenSession)
        {
            authoringService.CopyDraftDefinitionsTo(destination);
            return;
        }

        catalogService.CopyDefinitionsTo(destination);
    }

    private static void NormalizeDisplayOrder(
        List<BistroBuilderMenuItemRuntimeState> target
    )
    {
        target.Sort(CompareItems);
        ReindexDisplayOrderPreservingCurrentOrder(target);
    }

    private static void ReindexDisplayOrderPreservingCurrentOrder(
        List<BistroBuilderMenuItemRuntimeState> target
    )
    {
        for (int index = 0; index < target.Count; index++)
        {
            BistroBuilderMenuItemRuntimeState item = target[index];

            if (item != null)
            {
                item.SetDisplayOrder(index);
            }
        }
    }

    private static int CompareItems(
        BistroBuilderMenuItemRuntimeState first,
        BistroBuilderMenuItemRuntimeState second
    )
    {
        if (ReferenceEquals(first, second))
        {
            return 0;
        }

        if (first == null)
        {
            return 1;
        }

        if (second == null)
        {
            return -1;
        }

        int order = first.DisplayOrder.CompareTo(second.DisplayOrder);
        return order != 0
            ? order
            : string.Compare(
                first.DishId,
                second.DishId,
                StringComparison.Ordinal
            );
    }

    private static BistroBuilderMenuMutationResult Fail(
        BistroBuilderMenuMutationFailureReason reason,
        string message
    )
    {
        return BistroBuilderMenuMutationResult.Failure(reason, message);
    }

    private static BistroBuilderMenuMutationResult NoChange(string message)
    {
        return Fail(
            BistroBuilderMenuMutationFailureReason.NoChange,
            message
        );
    }

#if UNITY_EDITOR
    private void Reset()
    {
        ResolveDependencies();
    }
#endif
}
