using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckManagementPolish()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Contains("--bb-management-staff-qa")) { yield return CheckCookRecruitment(); yield break; }
        if (args.Contains("--bb-management-options-qa")) { yield return CheckLanguageAndQuit(); yield break; }
        if (args.Contains("--bb-management-reputation-qa")) yield break;
        yield return CheckManagementDropdowns();
        if (finished) yield break;
        yield return CheckCookRecruitment();
        if (finished) yield break;
        yield return CheckLanguageAndQuit();
    }

    private IEnumerator CheckManagementDropdowns()
    {
        report.phase = "Desplegables de Marketing";
        if (!PressInterface("BBNav_Marketing")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        yield return CheckLists("Familia de campaña", "Disponibilidad");
        if (finished) yield break;
        // Reset the two filters before exercising the targets.
        yield return ChooseOption("Familia de campaña", 0);
        if (finished) yield break;
        yield return ChooseOption("Disponibilidad", 0);
        if (finished) yield break;
        var marketing = FindFirstObjectByType<BistroBuilderMarketingView>();
        var menuCampaign = marketing.Snapshot.campaigns.FirstOrDefault(c =>
            c.targetKind != BistroBuilderMarketingTargetKind.Dish && c.targetKind != BistroBuilderMarketingTargetKind.None);
        foreach (var campaign in new[] {"Plato de la semana", "Nuevo plato en carta", menuCampaign?.displayName}
                     .Where(value => value != null))
        {
            var search = marketing.GetComponentsInChildren<TMP_InputField>().Single(field => field.name == "Buscar campaña");
            search.text = campaign;
            search.DeactivateInputField();
            yield return new WaitForSecondsRealtime(.3f);
            if (!ManagementCheck(marketing.Snapshot.campaigns.Any(c => c.displayName == campaign &&
                c.campaignId == marketing.SelectedCampaignId), "Marketing muestra la campaña «" + campaign + "»")) yield break;
            string character = campaign == "Plato de la semana" ? "plato-estrella" :
                campaign == "Nuevo plato en carta" ? "nuevo-plato" : "objetivo-carta";
            yield return CheckList("Objetivo de campaña", "marketing-" + character + ".png");
            if (finished) yield break;
            var target = FindManagementList("Objetivo de campaña");
            if (target.options.Count > 5)
            {
                yield return ChooseOption("Objetivo de campaña", target.options.Count - 1);
                if (finished) yield break;
            }
        }
        if (!ManagementCheck(marketing.IsOpen, "Esc conserva Marketing después de cerrar un objetivo")) yield break;

        report.phase = "Desplegables de Carta";
        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Nueva regla")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        yield return CheckLists("Tipo de regla", "Destino de regla", "Servicios de regla");
        if (finished) yield break;
        yield return CheckList("Evento requerido", "carta-evento-requerido.png");
        if (finished) yield break;
        yield return CheckList("Promoción requerida", "carta-promocion-requerida.png");
        if (finished || !PressInterface("Cerrar diálogo")) yield break;
        if (!PressInterface("Comprobar programación")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        yield return CheckList("Servicio de previsión");
        if (finished || !PressInterface("Cerrar previsión") || !PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        yield return CheckLists("Carta seleccionada", "Estado en carta", "Ordenar platos");
        if (finished) yield break;
        if (FindManagementList("Categoría de platos") != null)
            yield return CheckList("Categoría de platos");
        if (finished) yield break;

        report.phase = "Desplegables de Reservas";
        if (!PressInterface("BBNav_Reservas")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        yield return CheckLists("Estado de reserva", "Franja de llegada", "Día de la agenda");
        if (finished || !PressInterface("Nueva reserva")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        yield return CheckList("Día de la reserva");
        if (finished) yield break;
        var reservations = FindFirstObjectByType<BistroBuilderReservasView>();
        reservations.Close();
        yield return null;

        report.phase = "Desplegables y fichas de Inventario";
        if (!PressInterface("BBNav_Inventario")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        yield return CheckLists("Estado de existencias", "Orden de ingredientes");
        if (finished) yield break;
        yield return ChooseOption("Estado de existencias", 0);
        if (finished || !PressInterface("Corregir existencias")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        yield return CheckLists("Dirección", "Motivo de corrección");
        if (finished || !PressInterface("Cerrar diálogo") || !PressInterface("Movimientos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        yield return CheckList("Tipo de movimiento");
        if (finished) yield break;
        yield return ChooseOption("Tipo de movimiento", 0);
        if (finished) yield break;
        var inventory = FindFirstObjectByType<BistroBuilderInventarioView>();
        var movement = inventory.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.StartsWith("Movimiento "));
        if (!Click(movement, out string error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementCheck(inventory.GetComponentsInChildren<TMP_Text>().All(label =>
                !label.text.Contains("opening_stock") && !label.text.Contains("Operación:")),
                "Movimientos presenta los nombres y los motivos sin identificadores internos")) yield break;
        yield return Capture("inventario-movimiento.png");
        if (!PressInterface("Ver ingrediente")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!ManagementCheck(inventory.Section == 0 && inventory.GetComponentsInChildren<Image>().Any(image =>
                image.name == "Foto del ingrediente" && image.sprite != null),
                "Ver ingrediente muestra la ficha de existencias con su foto")) yield break;
        yield return Capture("inventario-foto-ingrediente.png");

        report.phase = "Desplegables de Proveedores";
        if (!PressInterface("BBNav_Proveedores")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        yield return CheckLists("Acceso", "Orden comercial");
        if (finished || !PressInterface("Catálogo")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        yield return CheckList("Proveedor del catálogo");
        if (finished || !PressInterface("Pedidos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        yield return CheckList("Estado del pedido");
        if (finished) yield break;

        report.phase = "Desplegables de Economía";
        if (!PressInterface("BBNav_Economia")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("Economía Caja")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        yield return CheckLists("Sentido", "Categoría", "Periodo caja");
        if (finished) yield break;
        // A grouped interval belongs to an established restaurant, not day one.
        var finance = FindFirstObjectByType<BistroBuilderEconomiaView>();
        var game = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        int originalDay = game.DayIndex;
        bool SetDay(int day) => game.TryRestoreState(game.GameId, game.RestaurantName, game.CreatedUtc,
            day, game.CalendarYear, game.CalendarMonth, game.CalendarDay, game.ProgressionStageId,
            game.ProgressionLevel, false);
        if (!ManagementCheck(SetDay(7), "El escenario de Economía tiene siete jornadas disponibles")) yield break;
        try
        {
            typeof(BistroBuilderEconomiaView).GetMethod("ShowInterval", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(finance, new object[] {1, 7});
            yield return new WaitForSecondsRealtime(.2f);
            yield return CheckList("Jornada del intervalo");
            if (finished) yield break;
            PressInterface("Cerrar diálogo");
        }
        finally { SetDay(originalDay); }
    }

    private IEnumerator CheckLists(params string[] names)
    {
        foreach (var name in names)
        {
            yield return CheckList(name);
            if (finished) yield break;
        }
    }

    private static BistroBuilderManagementDropdown FindManagementList(string name) =>
        FindObjectsByType<BistroBuilderManagementDropdown>(FindObjectsSortMode.None)
            .FirstOrDefault(dropdown => dropdown.name == name && dropdown.IsActive());

    private IEnumerator CheckList(string name, string capture = null)
    {
        var list = FindManagementList(name);
        string error = "";
        if (list == null || !Click(list, out error))
        {
            Finish(false, name + " · " + (list == null ? "selector no disponible" : error));
            yield break;
        }
        yield return new WaitForSecondsRealtime(.2f);
        var popup = GameObject.Find("Dropdown List");
        var options = popup != null ? popup.GetComponentsInChildren<Toggle>() : Array.Empty<Toggle>();
        var first = options.FirstOrDefault();
        var paper = popup != null ? popup.GetComponent<Image>() : null;
        var overlay = popup != null ? popup.GetComponent<Canvas>() : null;
        var blocker = GameObject.Find("Fuera del desplegable")?.GetComponent<Image>();
        var caption = list.captionText;
        var chevron = list.transform.Find("chevron") as RectTransform;
        var captionBounds = new Vector3[4];
        var arrowBounds = new Vector3[4];
        caption.rectTransform.GetWorldCorners(captionBounds);
        if (chevron != null) chevron.GetWorldCorners(arrowBounds);
        if (!ManagementCheck(list.IsExpanded && options.Length == list.options.Count && first != null &&
                overlay != null && overlay.overrideSorting && overlay.sortingOrder > list.GetComponentInParent<Canvas>().sortingOrder &&
                chevron != null && arrowBounds[0].x > captionBounds[2].x &&
                paper != null && paper.color.a == 1 && popup.GetComponent<CanvasGroup>().alpha == 1 &&
                blocker != null && blocker.color.a == 0 && popup.GetComponent<ScrollRect>().enabled &&
                CanClickByRaycast(first),
                name + " · fondo opaco, separación de la flecha y lista seleccionable")) yield break;

        if (capture != null) yield return Capture(capture);
        int value = list.value;
        yield return SendManagementEscape();
        if (!ManagementCheck(list != null && list.gameObject.activeInHierarchy && !list.IsExpanded && list.value == value,
            name + " · Esc cierra únicamente el desplegable")) yield break;

        int next = list.options.Count > 1 ? (value == 0 ? 1 : 0) : 0;
        yield return ChooseOption(name, next);
    }

    private IEnumerator ChooseOption(string name, int next)
    {
        var list = FindManagementList(name);
        if (!Click(list, out string error)) { Finish(false, name + " · " + error); yield break; }
        yield return new WaitForSecondsRealtime(.15f);
        var popup = GameObject.Find("Dropdown List");
        var option = popup?.GetComponentsInChildren<Toggle>().ElementAtOrDefault(next);
        if (option != null && !CanClickByRaycast(option) && popup.GetComponent<ScrollRect>() is ScrollRect scroll)
        {
            // Exercise the wheel at the end of long lists and above a preselected option.
            ExecuteEvents.Execute(scroll.gameObject, new PointerEventData(EventSystem.current)
            {
                scrollDelta = new Vector2(0, next >= 5 ? -list.options.Count : list.options.Count)
            }, ExecuteEvents.scrollHandler);
            yield return null;
        }
        if (!Click(option, out error)) { Finish(false, name + " · " + error); yield break; }
        if (!ManagementCheck(list.value == next, name + " · cambia el valor mediante clic")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
    }

    private static bool CanClickByRaycast(Selectable item)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)item.transform;
        var canvas = item.GetComponentInParent<Canvas>().rootCanvas;
        var screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) {position = screen}, hits);
        return hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == item.gameObject;
    }

    private static IEnumerator SendManagementEscape()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.1f);
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    private IEnumerator CheckCookRecruitment()
    {
        report.phase = "Contratación de Cocina";
        if (!PressInterface("BBNav_Personal")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Contratar")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var service = FindFirstObjectByType<BistroBuilderStaffRecruitmentService>();
        var original = service.CreateMarketSnapshot();
        var legacy = original.DeepClone();
        legacy.balancedRolePool = false;
        legacy.candidates.RemoveAll(c => c.roleId == "cook");
        if (!ManagementCheck(service.TryRestoreMarketSnapshot(legacy, out var error),
                "La partida anterior recupera el mercado de candidatos " + error)) yield break;
        var migrated = service.CreateMarketSnapshot();
        if (!ManagementCheck(legacy.candidates.All(c => migrated.candidates.Any(n => n.candidateId == c.candidateId)) &&
                migrated.candidates.Count(c => c.roleId == "cook") >= 2,
                "Un mercado anterior conserva sus candidatos y añade al menos dos de Cocina")) yield break;
        if (!ManagementCheck(service.TryRestoreMarketSnapshot(original, out error),
                "Mercado de la nueva partida disponible " + error)) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var cookCount = original.candidates.Count(c => c.roleId == "cook");
        if (!ManagementCheck(cookCount >= 2, "La partida nueva tiene varios candidatos de Cocina")) yield break;
        if (!PressInterface("Filtro Cocina (" + cookCount + ")")) yield break;
        yield return new WaitForSecondsRealtime(.28f);
        yield return Capture("personal-candidatos-cocina.png");
        var cook = original.candidates.First(c => c.roleId == "cook");
        if (!PressInterface("Fila " + (cook.firstName + " " + cook.lastName).Trim())) yield break;
        yield return new WaitForSecondsRealtime(.24f);
        if (!PressInterface("Contratar candidato")) yield break;
        yield return new WaitForSecondsRealtime(.24f);
        if (!PressInterface("Confirmar")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var facade = FindFirstObjectByType<BistroBuilderStaffPlayerFacade>();
        if (!ManagementCheck(facade.TryBuildSnapshot(out var staff, out error) &&
                !staff.candidates.Any(c => c.candidateId == cook.candidateId) &&
                staff.employees.Any(e => e.roleId == "cook" && e.fullName == (cook.firstName + " " + cook.lastName).Trim()),
                "Un candidato de Cocina pasa a Plantilla al confirmar su contratación")) yield break;
    }

    private IEnumerator CheckLanguageAndQuit()
    {
        report.phase = "Idioma y confirmación de salida";
        int initialLanguage = BistroBuilderInterfaceLanguage.Selected;
        if (!PressInterface("BBNav_Opciones")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("OptionsCategory7")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        string[] labels = { "Idioma de la interfaz", "Interface language", "Langue de l’interface", "Sprache der Oberfläche" };
        try
        {
            foreach (int i in new[] {1, 2, 3, 0})
            {
                if (!PressInterface("OptionsLanguage" + i)) yield break;
                yield return new WaitForSecondsRealtime(.18f);
                if (!ManagementCheck(BistroBuilderInterfaceLanguage.Selected == i && FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                    .Any(text => text.name == "Cabecera" && text.text == labels[i]), "Idioma " + labels[i] + " aplicado en caliente")) yield break;
            }
            yield return Capture("opciones-idioma.png");
            if (!PressInterface("Salir del juego")) yield break;
            yield return new WaitForSecondsRealtime(.2f);
            if (!ManagementCheck(GameObject.Find("¿Quieres realmente salir del juego?") != null &&
                    FindButton("Guardar antes de salir") == null,
                    "Opciones pide confirmación de salida desde Idioma después de un guardado reciente")) yield break;
            if (!PressInterface("Seguir jugando")) yield break;
            var options = FindFirstObjectByType<BistroBuilderOptionsScreen>();
            var lastSaved = typeof(BistroBuilderOptionsScreen).GetField("lastSavedAt", BindingFlags.Instance | BindingFlags.NonPublic);
            lastSaved.SetValue(options, Time.realtimeSinceStartupAsDouble - 301);
            if (!PressInterface("Salir del juego")) yield break;
            yield return new WaitForSecondsRealtime(.2f);
            if (!ManagementCheck(FindButton("Guardar antes de salir") != null &&
                    FindButton("Confirmar salida")?.GetComponentInChildren<TMP_Text>().text == "Salir sin guardar",
                    "Tras cinco minutos, la salida avisa de la pérdida y ofrece guardar o salir sin guardar")) yield break;
            yield return Capture("opciones-confirmar-salida.png");
            if (!PressInterface("Guardar antes de salir")) yield break;
            yield return new WaitForSecondsRealtime(.3f);
            if (!ManagementCheck(FindButton("Crear nuevo guardado") != null,
                    "Guardar desde la confirmación abre el selector real de partidas")) yield break;
            PressInterface("Volver de ranuras");
        }
        finally { BistroBuilderInterfaceLanguage.Choose(initialLanguage); }
    }
}
