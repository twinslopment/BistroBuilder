using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Instala o repara el primer catÃƒÆ’Ã‚Â¡logo runtime de artÃƒÆ’Ã‚Â­culos.
///
/// Automatiza:
/// - CreaciÃƒÆ’Ã‚Â³n y actualizaciÃƒÆ’Ã‚Â³n del asset de catÃƒÆ’Ã‚Â¡logo.
/// - Registro de todas las definiciones de artÃƒÆ’Ã‚Â­culos existentes.
/// - InstalaciÃƒÆ’Ã‚Â³n del servicio en GameSystems.
/// - CreaciÃƒÆ’Ã‚Â³n del Canvas y panel de catÃƒÆ’Ã‚Â¡logo.
/// - CreaciÃƒÆ’Ã‚Â³n de plantillas de categorÃƒÆ’Ã‚Â­as y artÃƒÆ’Ã‚Â­culos.
/// - ConexiÃƒÆ’Ã‚Â³n de referencias.
///
/// La operaciÃƒÆ’Ã‚Â³n es idempotente y solo administra objetos con nombres
/// reservados por Bistro Builder.
/// </summary>
public static class BistroBuilderPlaceableCatalogInstaller
{
    private const string MenuPath =
        "Tools/Bistro Builder/Catalog/" +
        "Install or Repair Runtime Catalog";

    private const string CatalogAssetPath =
        "Assets/Data/Restaurant/EditMode/Catalog/" +
        "RestaurantPlaceableCatalog_Main.asset";

    private const string CanvasObjectName =
        "Canvas_BistroBuilder_EditMode";

    private const string ControllerObjectName =
        "EditModePlaceableCatalog";

    private const string ContentObjectName =
        "CatalogContent";

    private static readonly Color Charcoal =
        new Color32(29, 34, 32, 247);

    private static readonly Color CharcoalLight =
        new Color32(45, 51, 48, 255);

    private static readonly Color Green =
        new Color32(75, 103, 85, 255);

    private static readonly Color Gold =
        new Color32(183, 155, 91, 255);

    private static readonly Color Beige =
        new Color32(232, 226, 211, 255);

    private static readonly Color MutedText =
        new Color32(185, 189, 180, 255);

    [MenuItem(MenuPath, false, 200)]
    private static void InstallOrRepair()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Bistro Builder",
                "Sal de Play antes de instalar el catÃƒÆ’Ã‚Â¡logo.",
                "Aceptar"
            );

            return;
        }

        GameObject gameSystems =
            GameObject.Find("GameSystems");

        if (gameSystems == null)
        {
            EditorUtility.DisplayDialog(
                "Bistro Builder",
                "No se encontrÃƒÆ’Ã‚Â³ GameSystems en la escena activa.",
                "Aceptar"
            );

            return;
        }

        RestaurantEditModeService editModeService =
            gameSystems.GetComponent<
                RestaurantEditModeService
            >();

        RestaurantEditInteractionController interactionController =
            gameSystems.GetComponent<
                RestaurantEditInteractionController
            >();

        if (editModeService == null ||
            interactionController == null)
        {
            EditorUtility.DisplayDialog(
                "Bistro Builder",
                "GameSystems no contiene RestaurantEditModeService " +
                "y RestaurantEditInteractionController.",
                "Aceptar"
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup =
            Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Instalar catÃƒÆ’Ã‚Â¡logo de artÃƒÆ’Ã‚Â­culos"
        );

        try
        {
            RestaurantPlaceableCatalogDefinition catalogDefinition =
                CreateOrUpdateCatalogAsset(
                    out int itemCount
                );

            RestaurantPlaceableCatalogService catalogService =
                EnsureComponent<
                    RestaurantPlaceableCatalogService
                >(gameSystems);

            AssignObjectReference(
                catalogService,
                "catalogDefinition",
                catalogDefinition
            );

            Canvas canvas =
                EnsureCatalogCanvas();

            EnsureEventSystem();

            RestaurantPlaceableCatalogPanel panel =
                EnsureCatalogPanel(
                    canvas.transform
                );

            WirePanelReferences(
                panel,
                editModeService,
                interactionController,
                catalogService
            );

            EditorUtility.SetDirty(gameSystems);
            EditorUtility.SetDirty(canvas.gameObject);
            EditorUtility.SetDirty(panel.gameObject);

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene()
            );

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveOpenScenes();

            Undo.CollapseUndoOperations(
                undoGroup
            );

            Debug.Log(
                "CatÃƒÆ’Ã‚Â¡logo runtime instalado. ArtÃƒÆ’Ã‚Â­culos: " +
                itemCount +
                ". Servicio: GameSystems. UI: " +
                CanvasObjectName +
                "."
            );

            EditorUtility.DisplayDialog(
                "Bistro Builder",
                "CatÃƒÆ’Ã‚Â¡logo instalado correctamente.\n\n" +
                "ArtÃƒÆ’Ã‚Â­culos registrados: " + itemCount + "\n" +
                "Servicio: GameSystems\n" +
                "UI: " + CanvasObjectName + "\n\n" +
                "En Play, pulsa F2 para mostrarlo.",
                "Aceptar"
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            EditorUtility.DisplayDialog(
                "Bistro Builder",
                "La instalaciÃƒÆ’Ã‚Â³n no pudo completarse.\n\n" +
                "Consulta el primer error rojo de Console.",
                "Aceptar"
            );
        }
    }

    private static RestaurantPlaceableCatalogDefinition
        CreateOrUpdateCatalogAsset(
            out int itemCount
        )
    {
        EnsureAssetFolderExists(
            Path.GetDirectoryName(CatalogAssetPath)
        );

        RestaurantPlaceableCatalogDefinition catalog =
            AssetDatabase.LoadAssetAtPath<
                RestaurantPlaceableCatalogDefinition
            >(CatalogAssetPath);

        if (catalog == null)
        {
            catalog =
                ScriptableObject.CreateInstance<
                    RestaurantPlaceableCatalogDefinition
                >();

            AssetDatabase.CreateAsset(
                catalog,
                CatalogAssetPath
            );
        }

        string[] itemGuids =
            AssetDatabase.FindAssets(
                "t:RestaurantPlaceableItemDefinition"
            );

        List<RestaurantPlaceableItemDefinition> definitions =
            new List<RestaurantPlaceableItemDefinition>(
                itemGuids.Length
            );

        foreach (string itemGuid in itemGuids)
        {
            string itemPath =
                AssetDatabase.GUIDToAssetPath(
                    itemGuid
                );

            RestaurantPlaceableItemDefinition definition =
                AssetDatabase.LoadAssetAtPath<
                    RestaurantPlaceableItemDefinition
                >(itemPath);

            if (definition != null)
            {
                definitions.Add(definition);
            }
        }

        definitions.Sort(
            CompareDefinitions
        );

        SerializedObject serializedCatalog =
            new SerializedObject(catalog);

        SerializedProperty itemsProperty =
            serializedCatalog.FindProperty("items");

        itemsProperty.arraySize =
            definitions.Count;

        for (int index = 0;
             index < definitions.Count;
             index++)
        {
            itemsProperty
                .GetArrayElementAtIndex(index)
                .objectReferenceValue =
                    definitions[index];
        }

        serializedCatalog.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(catalog);

        itemCount =
            definitions.Count;

        return catalog;
    }

    private static Canvas EnsureCatalogCanvas()
    {
        GameObject canvasObject =
            GameObject.Find(CanvasObjectName);

        if (canvasObject == null)
        {
            canvasObject =
                new GameObject(
                    CanvasObjectName,
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster)
                );

            Undo.RegisterCreatedObjectUndo(
                canvasObject,
                "Crear Canvas de catÃƒÆ’Ã‚Â¡logo"
            );
        }

        Canvas canvas =
            EnsureComponent<Canvas>(
                canvasObject
            );

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder =
            80;

        CanvasScaler scaler =
            EnsureComponent<CanvasScaler>(
                canvasObject
            );

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight =
            0.5f;

        EnsureComponent<GraphicRaycaster>(
            canvasObject
        );

        return canvas;
    }

    private static void EnsureEventSystem()
    {
        EventSystem existingEventSystem =
            UnityEngine.Object.FindFirstObjectByType<
                EventSystem
            >(
                FindObjectsInactive.Include
            );

        if (existingEventSystem != null)
        {
            if (existingEventSystem.GetComponent<
                    InputSystemUIInputModule
                >() == null)
            {
                EnsureComponent<
                    InputSystemUIInputModule
                >(existingEventSystem.gameObject);
            }

            return;
        }

        GameObject eventSystemObject =
            new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule)
            );

        Undo.RegisterCreatedObjectUndo(
            eventSystemObject,
            "Crear EventSystem"
        );
    }

    private static RestaurantPlaceableCatalogPanel
        EnsureCatalogPanel(
            Transform canvasTransform
        )
    {
        Transform existingController =
            canvasTransform.Find(
                ControllerObjectName
            );

        GameObject controllerObject;

        if (existingController == null)
        {
            controllerObject =
                CreateUIObject(
                    ControllerObjectName,
                    canvasTransform
                );

            StretchFull(
                controllerObject.GetComponent<RectTransform>()
            );
        }
        else
        {
            controllerObject =
                existingController.gameObject;
        }

        RestaurantPlaceableCatalogPanel panel =
            EnsureComponent<
                RestaurantPlaceableCatalogPanel
            >(controllerObject);

        Transform existingContent =
            controllerObject.transform.Find(
                ContentObjectName
            );

        GameObject contentObject;

        if (existingContent == null)
        {
            contentObject =
                BuildCatalogContent(
                    controllerObject.transform
                );
        }
        else
        {
            contentObject =
                existingContent.gameObject;
        }

        RectTransform categoryContainer =
            FindRequiredRectTransform(
                contentObject.transform,
                "CategoryBar"
            );

        RectTransform itemContainer =
            FindRequiredRectTransform(
                contentObject.transform,
                "ItemsScroll/Viewport/Items"
            );

        RestaurantPlaceableCatalogCategoryView categoryTemplate =
            FindRequiredComponent<
                RestaurantPlaceableCatalogCategoryView
            >(
                controllerObject.transform,
                "Templates/CategoryTemplate"
            );

        RestaurantPlaceableCatalogItemView itemTemplate =
            FindRequiredComponent<
                RestaurantPlaceableCatalogItemView
            >(
                controllerObject.transform,
                "Templates/ItemTemplate"
            );

        Text titleText =
            FindRequiredComponent<Text>(
                contentObject.transform,
                "Header/Title"
            );

        Text statusText =
            FindRequiredComponent<Text>(
                contentObject.transform,
                "Header/Status"
            );

        AssignObjectReference(
            panel,
            "contentRoot",
            contentObject
        );

        AssignObjectReference(
            panel,
            "categoryContainer",
            categoryContainer
        );

        AssignObjectReference(
            panel,
            "itemContainer",
            itemContainer
        );

        AssignObjectReference(
            panel,
            "categoryTemplate",
            categoryTemplate
        );

        AssignObjectReference(
            panel,
            "itemTemplate",
            itemTemplate
        );

        AssignObjectReference(
            panel,
            "titleText",
            titleText
        );

        AssignObjectReference(
            panel,
            "statusText",
            statusText
        );

        contentObject.SetActive(false);

        return panel;
    }

    private static GameObject BuildCatalogContent(
        Transform controllerTransform
    )
    {
        Font font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        GameObject content =
            CreateUIObject(
                ContentObjectName,
                controllerTransform
            );

        RectTransform contentRect =
            content.GetComponent<RectTransform>();

        contentRect.anchorMin =
            new Vector2(0f, 0f);

        contentRect.anchorMax =
            new Vector2(1f, 0f);

        contentRect.pivot =
            new Vector2(0.5f, 0f);

        contentRect.offsetMin =
            new Vector2(18f, 18f);

        contentRect.offsetMax =
            new Vector2(-18f, 278f);

        Image background =
            Undo.AddComponent<Image>(
                content
            );

        background.color =
            Charcoal;

        Shadow shadow =
            Undo.AddComponent<Shadow>(
                content
            );

        shadow.effectColor =
            new Color(0f, 0f, 0f, 0.55f);

        shadow.effectDistance =
            new Vector2(0f, -4f);

        GameObject accent =
            CreateUIObject(
                "Accent",
                content.transform
            );

        RectTransform accentRect =
            accent.GetComponent<RectTransform>();

        accentRect.anchorMin =
            new Vector2(0f, 1f);

        accentRect.anchorMax =
            new Vector2(1f, 1f);

        accentRect.pivot =
            new Vector2(0.5f, 1f);

        accentRect.offsetMin =
            new Vector2(0f, -3f);

        accentRect.offsetMax =
            Vector2.zero;

        Image accentImage =
            Undo.AddComponent<Image>(
                accent
            );

        accentImage.color =
            Gold;

        GameObject header =
            CreateUIObject(
                "Header",
                content.transform
            );

        RectTransform headerRect =
            header.GetComponent<RectTransform>();

        headerRect.anchorMin =
            new Vector2(0f, 1f);

        headerRect.anchorMax =
            new Vector2(1f, 1f);

        headerRect.pivot =
            new Vector2(0.5f, 1f);

        headerRect.offsetMin =
            new Vector2(20f, -50f);

        headerRect.offsetMax =
            new Vector2(-20f, -10f);

        Text title =
            CreateText(
                "Title",
                header.transform,
                font,
                22,
                FontStyle.Bold,
                Beige,
                TextAnchor.MiddleLeft
            );

        RectTransform titleRect =
            title.rectTransform;

        titleRect.anchorMin =
            new Vector2(0f, 0f);

        titleRect.anchorMax =
            new Vector2(0.45f, 1f);

        titleRect.offsetMin =
            Vector2.zero;

        titleRect.offsetMax =
            Vector2.zero;

        Text status =
            CreateText(
                "Status",
                header.transform,
                font,
                15,
                FontStyle.Normal,
                MutedText,
                TextAnchor.MiddleRight
            );

        RectTransform statusRect =
            status.rectTransform;

        statusRect.anchorMin =
            new Vector2(0.45f, 0f);

        statusRect.anchorMax =
            new Vector2(1f, 1f);

        statusRect.offsetMin =
            Vector2.zero;

        statusRect.offsetMax =
            Vector2.zero;

        GameObject categoryBar =
            CreateUIObject(
                "CategoryBar",
                content.transform
            );

        RectTransform categoryRect =
            categoryBar.GetComponent<RectTransform>();

        categoryRect.anchorMin =
            new Vector2(0f, 1f);

        categoryRect.anchorMax =
            new Vector2(1f, 1f);

        categoryRect.pivot =
            new Vector2(0.5f, 1f);

        categoryRect.offsetMin =
            new Vector2(20f, -90f);

        categoryRect.offsetMax =
            new Vector2(-20f, -54f);

        HorizontalLayoutGroup categoryLayout =
            Undo.AddComponent<
                HorizontalLayoutGroup
            >(
                categoryBar
            );

        categoryLayout.spacing =
            8f;

        categoryLayout.childAlignment =
            TextAnchor.MiddleLeft;

        categoryLayout.childControlWidth =
            false;

        categoryLayout.childControlHeight =
            true;

        categoryLayout.childForceExpandWidth =
            false;

        categoryLayout.childForceExpandHeight =
            true;

        GameObject scroll =
            CreateUIObject(
                "ItemsScroll",
                content.transform
            );

        RectTransform scrollRectTransform =
            scroll.GetComponent<RectTransform>();

        scrollRectTransform.anchorMin =
            new Vector2(0f, 0f);

        scrollRectTransform.anchorMax =
            new Vector2(1f, 1f);

        scrollRectTransform.offsetMin =
            new Vector2(20f, 18f);

        scrollRectTransform.offsetMax =
            new Vector2(-20f, -98f);

        ScrollRect scrollRect =
            Undo.AddComponent<ScrollRect>(
                scroll
            );

        scrollRect.horizontal =
            false;

        scrollRect.vertical =
            true;

        scrollRect.movementType =
            ScrollRect.MovementType.Clamped;

        scrollRect.inertia =
            true;

        scrollRect.decelerationRate =
            BistroBuilderUiTokens.ScrollDecelerationRate;

        scrollRect.scrollSensitivity =
            0f;

        GameObject viewport =
            CreateUIObject(
                "Viewport",
                scroll.transform
            );

        StretchFull(
            viewport.GetComponent<RectTransform>()
        );

        Image viewportImage =
            Undo.AddComponent<Image>(
                viewport
            );

        viewportImage.color =
            new Color(1f, 1f, 1f, 0.01f);

        Mask mask =
            Undo.AddComponent<Mask>(
                viewport
            );

        mask.showMaskGraphic =
            false;

        GameObject items =
            CreateUIObject(
                "Items",
                viewport.transform
            );

        RectTransform itemsRect =
            items.GetComponent<RectTransform>();

        itemsRect.anchorMin =
            new Vector2(0f, 1f);

        itemsRect.anchorMax =
            new Vector2(1f, 1f);

        itemsRect.pivot =
            new Vector2(0.5f, 1f);

        itemsRect.anchoredPosition =
            Vector2.zero;

        itemsRect.sizeDelta =
            new Vector2(0f, 0f);

        GridLayoutGroup itemsLayout =
            Undo.AddComponent<GridLayoutGroup>(
                items
            );

        itemsLayout.cellSize =
            new Vector2(190f, 142f);

        itemsLayout.spacing =
            new Vector2(12f, 12f);

        itemsLayout.padding =
            new RectOffset(0, 12, 0, 12);

        itemsLayout.childAlignment =
            TextAnchor.UpperLeft;

        itemsLayout.startCorner =
            GridLayoutGroup.Corner.UpperLeft;

        itemsLayout.startAxis =
            GridLayoutGroup.Axis.Horizontal;

        itemsLayout.constraint =
            GridLayoutGroup.Constraint.Flexible;

        ContentSizeFitter contentSizeFitter =
            Undo.AddComponent<ContentSizeFitter>(
                items
            );

        contentSizeFitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        contentSizeFitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport =
            viewport.GetComponent<RectTransform>();

        scrollRect.content =
            itemsRect;

        Undo.AddComponent<BistroBuilderUiScrollRegion>(
            scroll
        );

        GameObject templates =
            CreateUIObject(
                "Templates",
                controllerTransform
            );

        templates.SetActive(false);

        BuildCategoryTemplate(
            templates.transform,
            font
        );

        BuildItemTemplate(
            templates.transform,
            font
        );

        return content;
    }

    private static void BuildCategoryTemplate(
        Transform templatesRoot,
        Font font
    )
    {
        GameObject template =
            CreateUIObject(
                "CategoryTemplate",
                templatesRoot
            );

        RectTransform rect =
            template.GetComponent<RectTransform>();

        rect.sizeDelta =
            new Vector2(122f, 32f);

        Image background =
            Undo.AddComponent<Image>(
                template
            );

        background.color =
            CharcoalLight;

        Button button =
            Undo.AddComponent<Button>(
                template
            );

        ConfigureButtonColors(
            button,
            CharcoalLight,
            Green
        );

        LayoutElement layout =
            Undo.AddComponent<LayoutElement>(
                template
            );

        layout.preferredWidth =
            122f;

        layout.minWidth =
            92f;

        Text label =
            CreateText(
                "Label",
                template.transform,
                font,
                14,
                FontStyle.Bold,
                Beige,
                TextAnchor.MiddleCenter
            );

        StretchFull(
            label.rectTransform
        );

        RestaurantPlaceableCatalogCategoryView view =
            Undo.AddComponent<
                RestaurantPlaceableCatalogCategoryView
            >(
                template
            );

        AssignObjectReference(
            view,
            "button",
            button
        );

        AssignObjectReference(
            view,
            "backgroundImage",
            background
        );

        AssignObjectReference(
            view,
            "labelText",
            label
        );
    }

    private static void BuildItemTemplate(
        Transform templatesRoot,
        Font font
    )
    {
        GameObject template =
            CreateUIObject(
                "ItemTemplate",
                templatesRoot
            );

        RectTransform rect =
            template.GetComponent<RectTransform>();

        rect.sizeDelta =
            new Vector2(190f, 142f);

        Image background =
            Undo.AddComponent<Image>(
                template
            );

        background.color =
            CharcoalLight;

        Button button =
            Undo.AddComponent<Button>(
                template
            );

        ConfigureButtonColors(
            button,
            CharcoalLight,
            Green
        );

        LayoutElement layout =
            Undo.AddComponent<LayoutElement>(
                template
            );

        layout.preferredWidth =
            190f;

        layout.minWidth =
            190f;

        layout.preferredHeight =
            142f;

        GameObject iconRoot =
            CreateUIObject(
                "IconRoot",
                template.transform
            );

        RectTransform iconRootRect =
            iconRoot.GetComponent<RectTransform>();

        iconRootRect.anchorMin =
            new Vector2(0f, 1f);

        iconRootRect.anchorMax =
            new Vector2(0f, 1f);

        iconRootRect.pivot =
            new Vector2(0f, 1f);

        iconRootRect.anchoredPosition =
            new Vector2(12f, -12f);

        iconRootRect.sizeDelta =
            new Vector2(48f, 48f);

        Image iconBackground =
            Undo.AddComponent<Image>(
                iconRoot
            );

        iconBackground.color =
            Green;

        GameObject iconObject =
            CreateUIObject(
                "Icon",
                iconRoot.transform
            );

        Image icon =
            Undo.AddComponent<Image>(
                iconObject
            );

        StretchFull(
            icon.rectTransform,
            5f
        );

        icon.preserveAspect =
            true;

        Text iconFallback =
            CreateText(
                "Fallback",
                iconRoot.transform,
                font,
                22,
                FontStyle.Bold,
                Beige,
                TextAnchor.MiddleCenter
            );

        StretchFull(
            iconFallback.rectTransform
        );

        Text name =
            CreateText(
                "Name",
                template.transform,
                font,
                16,
                FontStyle.Bold,
                Beige,
                TextAnchor.UpperLeft
            );

        RectTransform nameRect =
            name.rectTransform;

        nameRect.anchorMin =
            new Vector2(0f, 1f);

        nameRect.anchorMax =
            new Vector2(1f, 1f);

        nameRect.pivot =
            new Vector2(0f, 1f);

        nameRect.offsetMin =
            new Vector2(70f, -48f);

        nameRect.offsetMax =
            new Vector2(-10f, -10f);

        name.horizontalOverflow =
            HorizontalWrapMode.Wrap;

        name.verticalOverflow =
            VerticalWrapMode.Truncate;

        Text description =
            CreateText(
                "Description",
                template.transform,
                font,
                13,
                FontStyle.Normal,
                MutedText,
                TextAnchor.UpperLeft
            );

        RectTransform descriptionRect =
            description.rectTransform;

        descriptionRect.anchorMin =
            new Vector2(0f, 0f);

        descriptionRect.anchorMax =
            new Vector2(1f, 1f);

        descriptionRect.offsetMin =
            new Vector2(12f, 34f);

        descriptionRect.offsetMax =
            new Vector2(-12f, -68f);

        description.horizontalOverflow =
            HorizontalWrapMode.Wrap;

        description.verticalOverflow =
            VerticalWrapMode.Truncate;

        Text price =
            CreateText(
                "Price",
                template.transform,
                font,
                14,
                FontStyle.Bold,
                Gold,
                TextAnchor.MiddleRight
            );

        RectTransform priceRect =
            price.rectTransform;

        priceRect.anchorMin =
            new Vector2(0f, 0f);

        priceRect.anchorMax =
            new Vector2(1f, 0f);

        priceRect.pivot =
            new Vector2(0.5f, 0f);

        priceRect.offsetMin =
            new Vector2(12f, 8f);

        priceRect.offsetMax =
            new Vector2(-12f, 32f);

        RestaurantPlaceableCatalogItemView view =
            Undo.AddComponent<
                RestaurantPlaceableCatalogItemView
            >(
                template
            );

        AssignObjectReference(
            view,
            "button",
            button
        );

        AssignObjectReference(
            view,
            "iconImage",
            icon
        );

        AssignObjectReference(
            view,
            "iconFallbackText",
            iconFallback
        );

        AssignObjectReference(
            view,
            "nameText",
            name
        );

        AssignObjectReference(
            view,
            "descriptionText",
            description
        );

        AssignObjectReference(
            view,
            "priceText",
            price
        );
    }

    private static void WirePanelReferences(
        RestaurantPlaceableCatalogPanel panel,
        RestaurantEditModeService editModeService,
        RestaurantEditInteractionController interactionController,
        RestaurantPlaceableCatalogService catalogService
    )
    {
        AssignObjectReference(
            panel,
            "editModeService",
            editModeService
        );

        AssignObjectReference(
            panel,
            "interactionController",
            interactionController
        );

        AssignObjectReference(
            panel,
            "catalogService",
            catalogService
        );
    }

    private static T EnsureComponent<T>(
        GameObject gameObject
    )
        where T : Component
    {
        T component =
            gameObject.GetComponent<T>();

        if (component != null)
        {
            return component;
        }

        return Undo.AddComponent<T>(
            gameObject
        );
    }

    private static GameObject CreateUIObject(
        string objectName,
        Transform parent
    )
    {
        GameObject gameObject =
            new GameObject(
                objectName,
                typeof(RectTransform)
            );

        Undo.RegisterCreatedObjectUndo(
            gameObject,
            "Crear " + objectName
        );

        gameObject.transform.SetParent(
            parent,
            false
        );

        return gameObject;
    }

    private static Text CreateText(
        string objectName,
        Transform parent,
        Font font,
        int fontSize,
        FontStyle fontStyle,
        Color color,
        TextAnchor alignment
    )
    {
        GameObject gameObject =
            CreateUIObject(
                objectName,
                parent
            );

        Text text =
            Undo.AddComponent<Text>(
                gameObject
            );

        text.font =
            font;

        text.fontSize =
            fontSize;

        text.fontStyle =
            fontStyle;

        text.color =
            color;

        text.alignment =
            alignment;

        text.raycastTarget =
            false;

        return text;
    }

    private static void ConfigureButtonColors(
        Button button,
        Color normalColor,
        Color highlightedColor
    )
    {
        ColorBlock colors =
            button.colors;

        colors.normalColor =
            normalColor;

        colors.highlightedColor =
            highlightedColor;

        colors.pressedColor =
            Gold;

        colors.selectedColor =
            highlightedColor;

        colors.disabledColor =
            new Color(
                normalColor.r,
                normalColor.g,
                normalColor.b,
                0.45f
            );

        colors.colorMultiplier =
            1f;

        colors.fadeDuration =
            0.08f;

        button.colors =
            colors;
    }

    private static RectTransform FindRequiredRectTransform(
        Transform root,
        string relativePath
    )
    {
        Transform found =
            root.Find(relativePath);

        if (found == null)
        {
            throw new InvalidOperationException(
                "No se encontrÃƒÆ’Ã‚Â³ " +
                relativePath +
                " dentro del catÃƒÆ’Ã‚Â¡logo generado."
            );
        }

        return found.GetComponent<RectTransform>();
    }

    private static T FindRequiredComponent<T>(
        Transform root,
        string relativePath
    )
        where T : Component
    {
        Transform found =
            root.Find(relativePath);

        if (found == null)
        {
            throw new InvalidOperationException(
                "No se encontrÃƒÆ’Ã‚Â³ " +
                relativePath +
                " dentro del catÃƒÆ’Ã‚Â¡logo generado."
            );
        }

        T component =
            found.GetComponent<T>();

        if (component == null)
        {
            throw new InvalidOperationException(
                relativePath +
                " no contiene " +
                typeof(T).Name +
                "."
            );
        }

        return component;
    }

    private static void AssignObjectReference(
        UnityEngine.Object target,
        string propertyName,
        UnityEngine.Object value
    )
    {
        SerializedObject serializedObject =
            new SerializedObject(target);

        SerializedProperty property =
            serializedObject.FindProperty(
                propertyName
            );

        if (property == null)
        {
            throw new InvalidOperationException(
                target.name +
                " no contiene la propiedad serializada " +
                propertyName +
                "."
            );
        }

        property.objectReferenceValue =
            value;

        serializedObject.ApplyModifiedProperties();
    }

    private static void StretchFull(
        RectTransform rectTransform,
        float inset = 0f
    )
    {
        rectTransform.anchorMin =
            Vector2.zero;

        rectTransform.anchorMax =
            Vector2.one;

        rectTransform.offsetMin =
            new Vector2(inset, inset);

        rectTransform.offsetMax =
            new Vector2(-inset, -inset);
    }

    private static void EnsureAssetFolderExists(
        string folderPath
    )
    {
        if (string.IsNullOrWhiteSpace(folderPath) ||
            AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }

        string normalizedPath =
            folderPath.Replace("\\", "/");

        string[] segments =
            normalizedPath.Split('/');

        string currentPath =
            segments[0];

        for (int index = 1;
             index < segments.Length;
             index++)
        {
            string nextPath =
                currentPath +
                "/" +
                segments[index];

            if (!AssetDatabase.IsValidFolder(nextPath))
            {
                AssetDatabase.CreateFolder(
                    currentPath,
                    segments[index]
                );
            }

            currentPath =
                nextPath;
        }
    }

    private static int CompareDefinitions(
        RestaurantPlaceableItemDefinition first,
        RestaurantPlaceableItemDefinition second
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

        int categoryComparison =
            first.Category.CompareTo(
                second.Category
            );

        if (categoryComparison != 0)
        {
            return categoryComparison;
        }

        return string.Compare(
            first.DisplayName,
            second.DisplayName,
            StringComparison.CurrentCultureIgnoreCase
        );
    }
}
