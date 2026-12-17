using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controlador de presentación del catálogo de artículos colocables.
///
/// Responsabilidades:
/// - Mostrar el catálogo únicamente durante el modo edición.
/// - Crear categorías y tarjetas a partir de plantillas.
/// - Filtrar artículos por categoría.
/// - Solicitar al controlador de interacción el inicio de creación.
/// - Bloquear nuevas selecciones mientras existe una colocación activa.
///
/// No contiene reglas de validación espacial, economía ni ciclo de vida.
/// </summary>
[DisallowMultipleComponent]
public sealed partial class RestaurantPlaceableCatalogPanel :
    MonoBehaviour
{
    private const int AllCategoriesCode = -1;

    private static readonly RestaurantPlaceableItemCategory[] ApprovedCategoryOrder =
    {
        RestaurantPlaceableItemCategory.Furniture,
        RestaurantPlaceableItemCategory.Seating,
        RestaurantPlaceableItemCategory.KitchenEquipment,
        RestaurantPlaceableItemCategory.Decoration,
        RestaurantPlaceableItemCategory.Lighting
    };

    [Header("Dependencias")]

    [SerializeField]
    private RestaurantEditModeService
        editModeService;

    [SerializeField]
    private RestaurantEditInteractionController
        interactionController;

    [SerializeField]
    private RestaurantPlaceableCatalogService
        catalogService;

    [Header("Estructura visual")]

    [SerializeField]
    private GameObject contentRoot;

    [SerializeField]
    private RectTransform categoryContainer;

    [SerializeField]
    private RectTransform itemContainer;

    [SerializeField]
    private RestaurantPlaceableCatalogCategoryView
        categoryTemplate;

    [SerializeField]
    private RestaurantPlaceableCatalogItemView
        itemTemplate;

    [SerializeField]
    private Text titleText;

    [SerializeField]
    private Text statusText;

    private readonly List<RestaurantPlaceableCatalogCategoryView>
        categoryViews =
            new List<RestaurantPlaceableCatalogCategoryView>(12);

    private readonly List<RestaurantPlaceableCatalogItemView>
        itemViews =
            new List<RestaurantPlaceableCatalogItemView>(64);

    private readonly HashSet<RestaurantPlaceableItemCategory>
        availableCategories =
            new HashSet<RestaurantPlaceableItemCategory>();

    private int selectedCategoryCode =
        AllCategoriesCode;

    private bool initialized;
    private BistroBuilderUiShell uiShell;
    private BistroBuilderEditorV2GroupOperationService replacementOperations;
    private BistroBuilderEditorV2CatalogVirtualizedList virtualList;
    private readonly BistroBuilderEditorV2CatalogIndex catalogIndex =
        new BistroBuilderEditorV2CatalogIndex();
    private readonly List<RestaurantPlaceableItemDefinition> queryBuffer =
        new List<RestaurantPlaceableItemDefinition>(128);

    public BistroBuilderEditorV2CatalogVirtualizedList VirtualList => virtualList;

    private void RefreshCatalogIndex()
    {
        catalogIndex.Rebuild(catalogService != null
            ? catalogService.AvailableItems : null);
    }

    private void EnsureVirtualList()
    {
        if (virtualList == null)
            virtualList = GetComponent<BistroBuilderEditorV2CatalogVirtualizedList>();
        if (virtualList == null)
            virtualList = gameObject.AddComponent<BistroBuilderEditorV2CatalogVirtualizedList>();
        var viva = GetComponent<BistroBuilderGalleryViva>();
        viva?.EnsureBuilt();
        virtualList.Configure(viva != null && viva.IsReady ? viva.ItemContainer : itemContainer,
            viva != null && viva.IsReady ? viva.ItemTemplate : itemTemplate, HandleItemSelected);
    }

    public int ApplyB9Query(string search,
        RestaurantPlaceableEnvironmentScope scope,
        bool favoritesOnly, bool recentsOnly, HashSet<string> favorites,
        IList<string> recents, int sort, int minimumPrice = 0, int maximumPrice = int.MaxValue)
    {
        if (virtualList == null || !virtualList.IsReady) return 0;
        catalogIndex.Query(GetComponent<BistroBuilderGalleryViva>() != null && !RestaurantEditCatalogSections.IsArchitecture(CurrentSection) ? RestaurantEditCatalogSection.Build : CurrentSection, selectedCategoryCode, search, scope,
            favoritesOnly, recentsOnly, favorites, recents, sort, queryBuffer, minimumPrice, maximumPrice,
            excludeStructural: GetComponent<BistroBuilderGalleryViva>() != null && !RestaurantEditCatalogSections.IsArchitecture(CurrentSection),
            alternateSearchText: BistroBuilderInterfaceLanguage.Selected != 0 ? LocalizedSearchText : null);
        if (contextRoomId.IsValid)
        {
            var use = BistroBuilderRoomUses.FromZone(contextZoneId);
            queryBuffer.RemoveAll(item => (item.AllowedRoomUses & use) == 0);
        }
        if (!virtualList.ResultsMatch(queryBuffer))
            virtualList.SetResults(queryBuffer, false);
        return queryBuffer.Count;
    }


    private static string LocalizedSearchText(RestaurantPlaceableItemDefinition item) =>
        BistroBuilderInterfaceLanguage.Text(item.DisplayName) + " " +
        BistroBuilderInterfaceLanguage.Text(item.Description);

    public IReadOnlyList<RestaurantPlaceableItemDefinition> GalleryResults => queryBuffer;
    public void SelectGalleryCategory(int categoryCode) => HandleCategorySelected(categoryCode);

    public event Action<RestaurantPlaceableItemDefinition> ItemSelected;

    public bool TryGetGuiRect(out Rect guiRect)
    {
        guiRect = default;
        if (contentRoot == null || !contentRoot.activeInHierarchy) return false;
        RectTransform rectTransform = contentRoot.transform as RectTransform;
        if (rectTransform == null) return false;
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        Canvas canvas = contentRoot.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera : null;
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
        float xMin = Mathf.Min(bottomLeft.x, topRight.x);
        float xMax = Mathf.Max(bottomLeft.x, topRight.x);
        float top = Screen.height - Mathf.Max(bottomLeft.y, topRight.y);
        float bottom = Screen.height - Mathf.Min(bottomLeft.y, topRight.y);
        guiRect = Rect.MinMaxRect(xMin, top, xMax, bottom);
        return guiRect.width > 1f && guiRect.height > 1f;
    }

    private void Awake()
    {
        CacheDependenciesIfNeeded();
        if (GetComponent<BistroBuilderGalleryViva>() == null)
            gameObject.AddComponent<BistroBuilderGalleryViva>();

        if (GetComponent<RestaurantPlaceableCatalogApprovedSkin>() == null)
        {
            gameObject.AddComponent<RestaurantPlaceableCatalogApprovedSkin>();
        }

        if (GetComponent<RestaurantPlaceableCatalogPreviewSkin>() == null)
        {
            gameObject.AddComponent<RestaurantPlaceableCatalogPreviewSkin>();
        }

        if (GetComponent<RestaurantArchitectureCatalogPanel>() == null) gameObject.AddComponent<RestaurantArchitectureCatalogPanel>();

        if (GetComponent<RestaurantPlaceableInspectorPanel>() == null)
        {
            gameObject.AddComponent<RestaurantPlaceableInspectorPanel>();
        }

        if (GetComponent<BistroBuilderEditorV2SelectionInspector>() == null)
            gameObject.AddComponent<BistroBuilderEditorV2SelectionInspector>();
        if (GetComponent<BistroBuilderEditorV2GalleryShowcase>() == null)
            gameObject.AddComponent<BistroBuilderEditorV2GalleryShowcase>();
        if (GetComponent<BistroBuilderEditorV2PremiumLayout>() == null)
            gameObject.AddComponent<BistroBuilderEditorV2PremiumLayout>();
        if (GetComponent<BistroBuilderEditorV2FootprintHalo>() == null)
            gameObject.AddComponent<BistroBuilderEditorV2FootprintHalo>();
    }

    private void Start()
    {
        InitializeIfNeeded();
        RefreshVisibility();
    }

    private void OnEnable()
    {
        CacheDependenciesIfNeeded();
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void InitializeIfNeeded()
    {
        if (initialized)
        {
            return;
        }

        initialized =
            true;

        if (titleText != null)
        {
            titleText.text =
                "Catálogo de artículos";
        }

        if (categoryTemplate != null) categoryTemplate.gameObject.SetActive(false);
        if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);

        RefreshCatalogIndex();
        RebuildCatalogPresentation();
    }

    private void Subscribe()
    {
        if (editModeService != null)
        {
            editModeService.EditModeEntered +=
                HandleEditModeChanged;

            editModeService.EditModeExited +=
                HandleEditModeChanged;
        }

        if (interactionController != null)
        {
            interactionController.ActiveEditableObjectChanged +=
                HandleActiveEditableObjectChanged;

            interactionController.InteractionMessageChanged +=
                HandleInteractionMessageChanged;
        }

        if (catalogService != null)
        {
            catalogService.CatalogChanged +=
                HandleCatalogChanged;
        }
    }

    private void Unsubscribe()
    {
        if (editModeService != null)
        {
            editModeService.EditModeEntered -=
                HandleEditModeChanged;

            editModeService.EditModeExited -=
                HandleEditModeChanged;
        }

        if (interactionController != null)
        {
            interactionController.ActiveEditableObjectChanged -=
                HandleActiveEditableObjectChanged;

            interactionController.InteractionMessageChanged -=
                HandleInteractionMessageChanged;
        }

        if (catalogService != null)
        {
            catalogService.CatalogChanged -=
                HandleCatalogChanged;
        }
    }

    private void CacheDependenciesIfNeeded()
    {
        if (editModeService == null)
        {
            editModeService =
                FindFirstObjectByType<
                    RestaurantEditModeService
                >();
        }

        if (interactionController == null)
        {
            interactionController =
                FindFirstObjectByType<
                    RestaurantEditInteractionController
                >();
        }

        if (catalogService == null)
        {
            catalogService =
                FindFirstObjectByType<
                    RestaurantPlaceableCatalogService
                >();
        }

        if (uiShell == null)
        {
            uiShell = FindFirstObjectByType<BistroBuilderUiShell>(FindObjectsInactive.Include);
        }
    }

    private void HandleEditModeChanged()
    {
        RefreshVisibility();
        RefreshInteractivity();
    }

    private void HandleActiveEditableObjectChanged(
        RestaurantEditableObject editableObject
    )
    {
        RefreshInteractivity();
    }

    private void HandleInteractionMessageChanged(
        string message
    )
    {
        if (statusText == null ||
            string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        statusText.text =
            message;
    }

    private void HandleCatalogChanged()
    {
        virtualList?.InvalidateThumbnails();
        RefreshCatalogIndex();
        RebuildCatalogPresentation();
    }

    private void LateUpdate() => RefreshVisibility();

    private void RefreshVisibility()
    {
        if (uiShell == null)
            uiShell = FindFirstObjectByType<BistroBuilderUiShell>(FindObjectsInactive.Include);

        bool shouldBeVisible =
            editModeService != null &&
            editModeService.IsEditModeActive;
        shouldBeVisible &= uiShell == null || !uiShell.HasManagementScreenOpen;
        shouldBeVisible &= !RestaurantEditCatalogSections.IsArchitecture(CurrentSection);
        var construction = BistroBuilderConstructionPlayerPanel.Instance;
        if (construction != null)
        {
            var tool = construction.GetComponent<BistroBuilderConstructionAuthoringRuntimeTool>();
            shouldBeVisible &= tool != null && tool.Mode == BistroBuilderConstructionRuntimeMode.Furniture;
        }

        if (contentRoot != null)
        {
            if (contentRoot.activeSelf == shouldBeVisible) return;
            contentRoot.SetActive(
                shouldBeVisible
            );
        }

        if (shouldBeVisible &&
            statusText != null &&
            !interactionController.HasActivePlacement)
        {
            statusText.text =
                "Selecciona un artículo para colocarlo.";
        }
    }

    private void RebuildCatalogPresentation()
    {
        ClearGeneratedViews();

        if (catalogService == null ||
            categoryContainer == null ||
            itemContainer == null ||
            categoryTemplate == null ||
            itemTemplate == null)
        {
            if (statusText != null)
            {
                statusText.text =
                    "El catálogo no está configurado.";
            }

            return;
        }

        IReadOnlyList<RestaurantPlaceableItemDefinition> items =
            catalogService.AvailableItems;

        availableCategories.Clear();

        for (int index = 0;
             index < items.Count;
             index++)
        {
            RestaurantPlaceableItemDefinition item =
                items[index];

            if (item != null)
            {
                availableCategories.Add(
                    item.Category
                );
            }
        }

        if (CurrentSection != RestaurantEditCatalogSection.Build)
        {
            CreateSectionCategories(); RebuildItemViews(); RefreshInteractivity(); return;
        }

        CreateCategoryView(
            AllCategoriesCode,
            "Todos"
        );

        for (int index = 0;
             index < ApprovedCategoryOrder.Length;
             index++)
        {
            RestaurantPlaceableItemCategory category =
                ApprovedCategoryOrder[index];

            CreateCategoryView(
                (int)category,
                GetCategoryLabel(category)
            );
        }

        foreach (RestaurantPlaceableItemCategory category
                 in availableCategories)
        {
            if (Array.IndexOf(ApprovedCategoryOrder, category) >= 0 ||
                category == RestaurantPlaceableItemCategory.Structural)
            {
                continue;
            }

            CreateCategoryView(
                (int)category,
                GetCategoryLabel(category)
            );
        }

        RebuildItemViews();
        RefreshInteractivity();
    }

    private void RebuildItemViews()
    {
        // B9: el conjunto físico de tarjetas está limitado por viewport.
        // El filtro/búsqueda actúa sobre definiciones, no GameObjects.
        if (catalogService == null || itemContainer == null || itemTemplate == null)
            return;
        EnsureVirtualList();
        var skin = GetComponent<RestaurantPlaceableCatalogApprovedSkin>();
        var viva = GetComponent<BistroBuilderGalleryViva>();
        if (viva != null && viva.OwnsPresentation)
            viva.ApplyQuery();
        else if (skin != null)
            skin.ApplyVirtualCatalogFilters();
        else
            ApplyB9Query(string.Empty,
                RestaurantPlaceableEnvironmentScope.InteriorAndExterior,
                false, false, null, null, 0);
    }

    private void CreateCategoryView(
        int categoryCode,
        string label
    )
    {
        RestaurantPlaceableCatalogCategoryView view =
            Instantiate(
                categoryTemplate,
                categoryContainer
            );

        view.gameObject.name =
            categoryCode == AllCategoriesCode
                ? "Category_All"
                : "Category_" + categoryCode;

        view.gameObject.SetActive(true);

        view.Bind(
            categoryCode,
            label,
            categoryCode == selectedCategoryCode,
            HandleCategorySelected
        );

        categoryViews.Add(view);
    }

    private void HandleCategorySelected(
        int categoryCode
    )
    {
        if (interactionController != null &&
            interactionController.HasActivePlacement)
        {
            return;
        }

        selectedCategoryCode =
            categoryCode;

        for (int index = 0;
             index < categoryViews.Count;
             index++)
        {
            RestaurantPlaceableCatalogCategoryView view =
                categoryViews[index];

            if (view == null)
            {
                continue;
            }

            bool selected =
                view.gameObject.name ==
                (
                    categoryCode == AllCategoriesCode
                        ? "Category_All"
                        : "Category_" + categoryCode
                );

            view.SetSelected(selected);
        }

        RebuildItemViews();

        RestaurantPlaceableCatalogApprovedSkin approvedSkin =
            GetComponent<RestaurantPlaceableCatalogApprovedSkin>();
        if (approvedSkin != null && GetComponent<BistroBuilderGalleryViva>() == null)
        {
            approvedSkin.NotifyCategoryChanged(
                categoryCode == AllCategoriesCode
            );
        }

        if (statusText != null)
        {
            statusText.text =
                "Selecciona un artículo para colocarlo.";
        }
    }

    private void HandleItemSelected(
        RestaurantPlaceableItemDefinition definition
    )
    {
        if (definition == null)
        {
            return;
        }

        // An explicitly chosen catalog card can replace an unconfirmed purchase.
        // Leave an in-progress move of a placed object under the normal placement authority.
        if (interactionController != null && interactionController.HasActivePlacement)
        {
            if (!interactionController.CanChooseCatalogItem || interactionController.IsPlacingCatalogItem(definition) ||
                !interactionController.CancelActivePlacement()) return;
        }

        GetComponent<BistroBuilderGalleryViva>()?.Remember(definition);
        // A furniture selection turns the next catalog card into a
        // replacement candidate, never an accidental placement/commit.
        // The inspector quotes and explicitly confirms the operation.
        if (replacementOperations == null)
            replacementOperations = FindFirstObjectByType<
                BistroBuilderEditorV2GroupOperationService>(
                    FindObjectsInactive.Include);
        bool previewReplacement =
            editModeService != null && editModeService.IsEditModeActive &&
            (interactionController == null ||
             !interactionController.HasActivePlacement) &&
            replacementOperations != null &&
            replacementOperations.SelectedPlaceableCount > 0;

        ItemSelected?.Invoke(definition);

        if (previewReplacement)
        {
            if (statusText != null)
                statusText.text =
                    "Sustitución: revisa el coste y confirma en el panel derecho.";
            RefreshInteractivity();
            return;
        }

        if (interactionController == null)
        {
            return;
        }

        bool began =
            interactionController.TryBeginPlaceableCreation(
                definition
            );

        if (statusText != null)
        {
            statusText.text =
                began
                    ? "Colocando " +
                      definition.DisplayName +
                      ". Clic para confirmar; clic derecho para cancelar."
                    : statusText.text;
        }

        RefreshInteractivity();
    }

    private void RefreshInteractivity()
    {
        bool canSelect =
            editModeService != null &&
            editModeService.IsEditModeActive &&
            interactionController != null &&
            !interactionController.HasActivePlacement;

        for (int index = 0;
             index < categoryViews.Count;
             index++)
        {
            RestaurantPlaceableCatalogCategoryView view =
                categoryViews[index];

            if (view != null)
            {
                view.SetInteractable(
                    canSelect
                );
            }
        }

        bool canChooseItem = editModeService != null && editModeService.IsEditModeActive &&
            interactionController != null && interactionController.CanChooseCatalogItem;
        for (int index = 0;
             index < itemViews.Count;
             index++)
        {
            RestaurantPlaceableCatalogItemView view = itemViews[index];
            if (view != null) view.SetInteractable(canChooseItem);
        }
        virtualList?.SetInteractable(canChooseItem);
    }

    public int SelectedCategoryCode => selectedCategoryCode;

    public void SelectAllFromInterface()
    {
        HandleCategorySelected(AllCategoriesCode);
    }

    public void SelectCategoryFromInterface(
        RestaurantPlaceableItemCategory category
    )
    {
        HandleCategorySelected((int)category);
    }

    private bool MatchesSelectedCategory(
        RestaurantPlaceableItemDefinition item
    )
    {
        return RestaurantEditCatalogSections.Matches(CurrentSection, selectedCategoryCode, item);
    }

    private void ClearGeneratedViews()
    {
        ClearCategoryViews();
        ClearItemViews();
    }

    private void ClearCategoryViews()
    {
        for (int index = 0;
             index < categoryViews.Count;
             index++)
        {
            RestaurantPlaceableCatalogCategoryView view =
                categoryViews[index];

            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        categoryViews.Clear();
    }

    private void ClearItemViews()
    {
        if (virtualList != null && virtualList.IsReady)
        {
            virtualList.SetResults(null, false);
            itemViews.Clear();
            return;
        }
        for (int index = 0;
             index < itemViews.Count;
             index++)
        {
            RestaurantPlaceableCatalogItemView view =
                itemViews[index];

            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        itemViews.Clear();
    }

    private static string GetCategoryLabel(
        RestaurantPlaceableItemCategory category
    )
    {
        switch (category)
        {
            case RestaurantPlaceableItemCategory.Furniture:
                return "Mesas";

            case RestaurantPlaceableItemCategory.Seating:
                return "Sillas";

            case RestaurantPlaceableItemCategory.Lighting:
                return "Iluminación";

            case RestaurantPlaceableItemCategory.Decoration:
                return "Decoración";

            case RestaurantPlaceableItemCategory.KitchenEquipment:
                return "Cocina";

            case RestaurantPlaceableItemCategory.ServiceEquipment:
                return "Servicio";

            case RestaurantPlaceableItemCategory.Structural:
                return "Estructura";

            default:
                return "Otros";
        }
    }
}
