using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using Object = UnityEngine.Object;

/// <summary>Editor V2 chrome integration smoke test in the real restaurant scene.</summary>
[InitializeOnLoad]
public static class BistroBuilderEditorV2ApprovedChromeRuntimeSelfTest
{
    private const string Stage = "BB.EditorV2ApprovedChrome.Stage";
    private const string Result = "BB.EditorV2ApprovedChrome.Result";
    private const string Report = "EditorV2_ApprovedChrome_Report.txt";

    static BistroBuilderEditorV2ApprovedChromeRuntimeSelfTest()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static void RunFromCommandLine() => Run(true);

    private static void Run(bool batch)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("El editor ya está ejecutando Play Mode.");
        File.WriteAllText(Path.GetFullPath(Report), "UI chrome smoke: starting\n");
        SessionState.SetBool(Result, false);
        SessionState.SetString(Stage, batch ? "start_cli" : "start_menu");
        EditorSceneManager.OpenScene(
            "Assets/Scenes/Prototype_Restaurant.unity",
            OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeChanged(PlayModeStateChange next)
    {
        string stage = SessionState.GetString(Stage, "");
        if (stage.Length == 0)
            return;

        if (next == PlayModeStateChange.EnteredPlayMode)
            new GameObject("__BB_UIChromeV2_Smoke")
                .AddComponent<BistroBuilderEditorV2ApprovedChromeSmokeDriver>();

        if (next == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseString(Stage);
            if (stage.EndsWith("_cli", StringComparison.Ordinal))
                EditorApplication.Exit(
                    SessionState.GetBool(Result, false) ? 0 : 1);
        }
    }

    public static void Finish(bool pass, string details)
    {
        File.WriteAllText(Path.GetFullPath(Report),
            "UI Chrome PlayMode: " + (pass ? "PASS\n" : "FAIL\n") +
            details + "\n");
        SessionState.SetBool(Result, pass);
        string stage = SessionState.GetString(Stage, "start_menu");
        SessionState.SetString(Stage,
            stage.EndsWith("_cli", StringComparison.Ordinal)
                ? "end_cli" : "end_menu");
        if (pass) Debug.Log("[UI Chrome V2] PASS " + details);
        else Debug.LogError("[UI Chrome V2] FAIL " + details);
        EditorApplication.ExitPlaymode();
    }
}

public sealed class BistroBuilderEditorV2ApprovedChromeSmokeDriver : MonoBehaviour
{
    private IEnumerator Start()
    {
        // The approved launcher leaves the start menu in front until its
        // real Workshop/K2 preview startup completes.
        for (int i = 0; i < 240; i++)
            yield return null;

        try
        {
            var opening = Object.FindFirstObjectByType<BistroBuilderNewGameOpeningPlayerScreen>(
                FindObjectsInactive.Include);
            Require(opening != null && !opening.IsVisible,
                "El arranque de la revisión aprobada ha retirado el menú inicial");
            string result = Verify();
            BistroBuilderEditorV2ApprovedChromeRuntimeSelfTest.Finish(true, result);
        }
        catch (Exception ex)
        {
            BistroBuilderEditorV2ApprovedChromeRuntimeSelfTest.Finish(
                false, ex.ToString());
        }
    }

    private static string Verify()
    {
        var shell = Object.FindFirstObjectByType<BistroBuilderUiShell>(
            FindObjectsInactive.Include);
        var editMode = Object.FindFirstObjectByType<RestaurantEditModeService>(
            FindObjectsInactive.Include);
        var selection = Object.FindFirstObjectByType<
            BistroBuilderEditorV2SelectionCoordinator>(
                FindObjectsInactive.Include);
        if (shell == null || editMode == null || selection == null)
            throw new InvalidOperationException(
                "No se encuentran las autoridades o el UI shell.");

        if (!editMode.IsEditModeActive &&
            !editMode.TryEnterEditMode(out _, out string error))
            throw new InvalidOperationException(
                "No se pudo entrar en edición: " + error);

        // Mirror the shell's normal scheduled refresh after the mode change;
        // the old test never checked which canvas actually rendered in front.
        typeof(BistroBuilderUiShell)
            .GetMethod("RefreshReadModels", BindingFlags.NonPublic |
                BindingFlags.Instance)
            ?.Invoke(shell, null);

        // The live shell reconciles its chrome on its scheduled refresh.
        var root = Object.FindObjectsByType<RectTransform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        var top = root.FirstOrDefault(t =>
            t.name == BistroBuilderUiShell.EditModeTopBarName);
        var bottom = root.FirstOrDefault(t =>
            t.name == BistroBuilderUiShell.EditModeBottomBarName);
        if (top == null || bottom == null)
            throw new InvalidOperationException("No se construyeron las barras.");

        Require(top.gameObject.activeInHierarchy &&
                bottom.gameObject.activeInHierarchy,
            "Ambas barras V2 deben ser VISIBLES en edición, no solo existir");
        var legacy = Object.FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(c => c.name == "Canvas_BistroBuilder_EditMode");
        Require(legacy != null, "Canvas antiguo real de la escena");
        var topCanvas = top.GetComponent<Canvas>();
        var bottomCanvas = bottom.GetComponent<Canvas>();
        Require(topCanvas != null && topCanvas.overrideSorting &&
                topCanvas.sortingOrder > legacy.sortingOrder,
            "La barra superior V2 debe dibujarse delante del editor antiguo");
        Require(bottomCanvas != null && bottomCanvas.overrideSorting &&
                bottomCanvas.sortingOrder > legacy.sortingOrder,
            "La barra inferior V2 debe dibujarse delante del editor antiguo");
        Require(top.GetComponent<GraphicRaycaster>()?.isActiveAndEnabled == true &&
                bottom.GetComponent<GraphicRaycaster>()?.isActiveAndEnabled == true,
            "Los controles V2 visibles deben recibir los clics");
        // Sorting passes alone are insufficient if either Canvas has zero scale,
        // a non-rendering RectTransform or a collapsed player-space footprint.
        Require(top.rect.width > 900f && top.rect.height > 40f &&
                bottom.rect.width > 900f && bottom.rect.height > 60f,
            "V2 requiere rectángulos renderizables (no solo GameObjects activos): " +
            top.rect.size + " / " + bottom.rect.size);
        Require(Mathf.Abs(top.lossyScale.x) > .01f &&
                Mathf.Abs(bottom.lossyScale.x) > .01f,
            "V2 no puede heredar escala cero del antiguo Canvas");
        var oldSelector = root.FirstOrDefault(t =>
            t.name == BistroBuilderUiShell.ModeSelectorName);
        Require(oldSelector != null && !oldSelector.gameObject.activeInHierarchy,
            "El selector negro anterior NO debe mostrarse sobre Editor V2");

        Require(top.Find("OfficialLogo") != null, "Logo oficial");
        Require(top.Find("EditorV2ModeIdentity") != null, "Placa de edición");
        Require(top.Find("EditUndo") != null, "Deshacer");
        Require(top.Find("EditRedo") != null, "Rehacer");
        Button apply = RequireButton(top, "RenovationMenu/EditApply");
        Button discard = RequireButton(top, "RenovationMenu/EditDiscard");
        Require(bottom.Find("ModeTools/Buttons/EditSelect") != null,
            "Seleccionar");
        Require(bottom.Find("ModeTools/Buttons/EditBuild") != null,
            "Colocar");
        Require(bottom.Find("ModeTools/Buttons/EditWalls") != null,
            "Construir");
        Require(bottom.Find("ModeTools/Buttons/EditSurfaces") != null,
            "Superficies");
        Require(bottom.Find("EditSelectionTools/Buttons/EditDelete") != null,
            "Eliminar");
        Require(bottom.Find("EditViewTools/Buttons/EditGrid") != null,
            "Cuadrícula");
        var selectRect = bottom.Find("ModeTools/Buttons/EditSelect")
            as RectTransform;
        var selectCaption = selectRect != null ?
            selectRect.Find("Label")?.GetComponent<TMPro.TMP_Text>() : null;
        Canvas.ForceUpdateCanvases();
        Require(selectRect != null && selectRect.rect.width >= 124f &&
                selectRect.rect.height >= 54f &&
                selectCaption != null && selectCaption.fontSize >= 13f,
            "El selector cumple la composición aprobada 124 × 54, etiqueta 13.");

        var dialog = root.FirstOrDefault(t =>
            t.name == "BB_EditorV2_ConfirmReform");
        Require(dialog != null && !dialog.gameObject.activeSelf,
            "Confirmación cerrada inicialmente");
        var modalCanvas = dialog.GetComponent<Canvas>();
        Require(modalCanvas != null && modalCanvas.overrideSorting &&
            modalCanvas.sortingOrder > bottomCanvas.sortingOrder &&
            dialog.GetComponent<GraphicRaycaster>() != null,
            "Los diálogos V2 deben quedar sobre las dos barras");

        // Exercise the real routing through the active EventSystem. We never
        // invoke onClick directly or turn an inactive or blocked control on.
        var menu = top.Find("RenovationMenu");
        Require(!menu.gameObject.activeInHierarchy, "El menú de reforma inicia cerrado");
        Click(RequireButton(top, "EditOptions"));
        Require(menu.gameObject.activeInHierarchy, "Opciones abre el menú de reforma");
        Require(apply.gameObject.activeInHierarchy && discard.gameObject.activeInHierarchy,
            "Aplicar y Descartar están en el menú de reforma");
        Require(!apply.IsInteractable() && !discard.IsInteractable(),
            "Aplicar y Descartar quedan deshabilitados cuando no hay cambios");
        Require(!dialog.gameObject.activeSelf, "No hay confirmación destructiva sin cambios");
        Click(RequireButton(top, "EditOptions"));
        Require(!menu.gameObject.activeInHierarchy, "Opciones vuelve a cerrar el menú");

        var snap = RequireButton(bottom, "EditViewTools/Buttons/EditSnap");
        Require(!snap.IsInteractable(), "Snapping sin acción permanece deshabilitado");

        var catalog = Object.FindFirstObjectByType<
            RestaurantPlaceableCatalogPanel>(FindObjectsInactive.Include);
        Require(catalog != null, "Catálogo real disponible");
        Click(RequireButton(bottom, "ModeTools/Buttons/EditSurfaces"));
        Require(catalog.CurrentSection == RestaurantEditCatalogSection.Surfaces,
            "Superficies cambia el catálogo real");
        Click(RequireButton(bottom, "ModeTools/Buttons/EditBuild"));
        Require(catalog.CurrentSection == RestaurantEditCatalogSection.Build,
            "Colocar restaura el catálogo de muebles");

        return "PASS: barras activas y sobre Canvas de edición; Opciones abre y cierra " +
            "RenovationMenu; Aplicar/Descartar deshabilitados sin cambios; raycast real " +
            "hacia Opciones, Superficies y Colocar; categorías canónicas comprobadas. " +
            "Resolución observada: " + Screen.width + " × " + Screen.height + ".";
    }

    private static Button RequireButton(Transform root, string path)
    {
        var button = root.Find(path)?.GetComponent<Button>();
        Require(button != null, "Falta el botón aprobado " + path);
        return button;
    }

    private static void Click(Button button)
    {
        Require(button.IsActive() && button.IsInteractable(),
            button.name + " debe estar disponible para recibir un clic");
        var eventSystem = EventSystem.current;
        Require(eventSystem != null, "EventSystem activo");
        Canvas.ForceUpdateCanvases();

        var rect = (RectTransform)button.transform;
        var canvas = button.GetComponentInParent<Canvas>();
        Require(canvas != null, button.name + " pertenece a un Canvas");
        Camera camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.rootCanvas.worldCamera;
        var pointer = new PointerEventData(eventSystem)
        {
            position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center)),
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        eventSystem.RaycastAll(pointer, hits);
        GameObject target = hits.Count != 0 ? hits[0].gameObject : null;
        var receiver = target != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) : null;
        Require(receiver == button.gameObject,
            "El centro de " + button.name + " recibe el clic; primer hit: " +
            (target != null ? target.name : "ninguno"));
        pointer.pointerCurrentRaycast = hits[0];
        Require(ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler),
            button.name + " recibió el evento de clic");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("QA: " + message);
    }
}
