using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Meal = BistroBuilderMealServiceAvailability;

public sealed partial class BistroBuilderPersonalView
{
    private void DrawSchedule()
    {
        Label(body, "Título", "Horarios", 266, 13, 730, 49, 31, Ivory, bold: true);
        string error = "Horarios no está disponible.";
        if (schedule == null || !schedule.ValidateConfiguration(out error))
        {
            Label(body, "Error", error,
                276, 80, 970, 50, 20, Ivory);
            return;
        }

        int horizon = schedule.PlanningHorizonDays;
        day = Mathf.Clamp(day, observedDay, observedDay + horizon - 1);
        int first = observedDay + ((day - observedDay) / 7) * 7;
        int shown = Mathf.Min(7, observedDay + horizon - first);
        if (!schedule.TryBuildSnapshot(day, meal, out var plan, out error))
        {
            Label(body, "Error", error, 276, 80, 970, 50, 20, Ivory);
            return;
        }

        var week = Frame("Planificador semanal", 259, 77, 1002, 230, "Días " + first + "–" + (first + shown - 1));
        Badge(week, observedEditable ? "Edición disponible" : "Solo consulta · Servicio activo",
            observedEditable ? 819 : 732, 13, observedEditable ? 166 : 253, 32,
            observedEditable ? Green : GoldInk, 17);
        if (horizon > 7)
        {
            Button(week, "Semana anterior", "‹", 385, 13, 44, 32, () =>
            {
                day = first - 7;
                Invalidate();
            }, enabled: first > observedDay);
            Button(week, "Semana siguiente", "›", 436, 13, 44, 32, () =>
            {
                day = first + 7;
                Invalidate();
            }, enabled: first + shown < observedDay + horizon);
        }

        var calendar = Box(week, "Calendario marfil", 2, 57, 998, 166, 13, Cream, Paper, Ivory);
        Label(calendar, "Servicio", "SERVICIO", 17, 4, 70, 38, 12, Edge);
        float cellWidth = 890f / shown;
        for (int index = 0; index < shown; index++)
        {
            int target = first + index;
            float x = 93 + index * cellWidth;
            Label(calendar, "Día " + target, (target == observedDay ? "Hoy  ·  " : "") + "Día " + target,
                x + 3, 3, cellWidth - 10, 42, 17, Ink, bold: true);
            WeekCell(calendar, target, Meal.Lunch, x, 51, cellWidth - 5);
            WeekCell(calendar, target, Meal.Dinner, x, 105, cellWidth - 5);
        }
        Label(calendar, "Comida", "Comida", 17, 51, 71, 48, 17, Ink);
        Label(calendar, "Cena", "Cena", 17, 105, 71, 48, 17, Ink);

        var assignment = Frame("Asignación", 259, 324, 624, 213,
            observedEditable ? "Personal asignado al turno" : "Consulta del turno",
            MealLabel(meal) + "  ·  Día " + day);
        Button(assignment, "Copiar turno anterior", "Copiar turno anterior", 259, 15, 153, 32, () =>
            Confirm("Copiar turno anterior", "Se sustituirán las asignaciones del turno con los empleados disponibles del día anterior.",
                "Copiar asignación", () => Report(schedule.TryCopyPreviousDay(day, meal, out var copyError),
                    copyError, "Turno anterior copiado.")), enabled: observedEditable && day > 1, textSize: 15);
        Button(assignment, "Rellenar automáticamente", "Rellenar automáticamente", 419, 15, 192, 32, () =>
            Report(schedule.TryAutoFill(day, meal, out var autoError), autoError, "Previsión del turno actualizada."),
            ButtonStyle.Gold, observedEditable, 15);

        var paper = Box(assignment, "Asignaciones marfil", 2, 59, 620, 147, 12, Cream, Paper, Ivory);
        string[] groups = { "Camareros", "Cocineros", "Marmitones" };
        const float column = 201;
        for (int group = 0; group < groups.Length; group++)
            Label(paper, groups[group], groups[group], 14 + column * group, 3, 186, 32, 18, Ink, bold: true);
        var viewport = Place(paper, "Lista de asignaciones", 12, 36, 596, 106);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var listed = new int[groups.Length];
        var employees = Place(viewport, "Empleados", 0, 0, 596, 106);
        scroll.content = employees;
        foreach (var employee in plan.employees)
        {
            int group = employee.isKitchenPorter ? 2 : employee.isCook ? 1 : 0;
            int index = listed[group]++;
            var entry = Button(employees, "Asignar " + employee.displayName, "", column * group, index * 26, 193, 25, () =>
                Report(schedule.TryToggleEmployee(employee.employeeId, day, meal, out var assignError),
                    assignError, "Asignación actualizada."),
                ButtonStyle.Paper, observedEditable && (employee.available || employee.scheduled));
            Color color = employee.available ? Ink : Edge;
            Label(entry, "Casilla", employee.scheduled ? "✓" : "□", 2, 0, 18, 25, 16, color, TextAlignmentOptions.Center);
            Label(entry, "Empleado", employee.displayName, 21, 0, employee.available ? 118 : 104, 25, 15, color);
            Label(entry, "Salario", employee.available ? Money(employee.salaryCentsPerService) : "No disponible",
                employee.available ? 139 : 125, 0, employee.available ? 50 : 64, 25, employee.available ? 14 : 11, color,
                TextAlignmentOptions.MidlineRight, true);
        }
        employees.sizeDelta = new Vector2(employees.sizeDelta.x, Mathf.Max(106, Mathf.Max(listed) * 26) * sy);
        string[] vacancies = { "Sin camareros contratados", "Sin cocineros contratados", "Sin marmitón contratado" };
        for (int group = 0; group < vacancies.Length; group++)
            if (listed[group] == 0)
                Label(employees, "Vacante " + groups[group], vacancies[group], 3 + column * group, 0, 192, 27, 15, Edge);

        var coverage = plan.coverage;
        var forecast = Frame("Previsión del turno", 899, 324, 362, 213);
        Badge(forecast, coverage.isSufficient ? "Cubierto" : "Falta personal", 226, 10, 121, 31,
            coverage.isSufficient ? Green : GoldInk);
        var result = Box(forecast, "Previsión marfil", 2, 47, 358, 159, 12, Cream, Paper, Ivory);
        CoverageLine(result, 6, "Camareros", coverage.scheduledWaiters, coverage.minimumRecommendedWaiters);
        CoverageLine(result, 35, "Cocineros", coverage.scheduledCooks, coverage.minimumRecommendedCooks);
        CoverageLine(result, 64, "Marmitones", coverage.scheduledKitchenPorters, coverage.minimumRecommendedKitchenPorters);
        Label(result, "Coste", "Coste laboral previsto", 13, 94, 201, 30, 16, Ink);
        Label(result, "Importe", Money(coverage.projectedSalaryCents), 221, 89, 123, 39, 28, Ink,
            TextAlignmentOptions.MidlineRight, true);
        var note = Label(result, "Ayuda", "Para abrir hacen falta al menos un camarero, un cocinero y un marmitón.",
            13, 121, 332, 36, 14, Edge);
        note.textWrappingMode = TextWrappingModes.Normal;
    }

    private RectTransform Frame(string name, float x, float y, float w, float h, string subtitle = "", string title = null)
    {
        var frame = Box(body, name, x, y, w, h, 16, Stone, Coal, Edge);
        Label(frame, "Cabecera", title ?? name, 17, 4, subtitle.Length == 0 ? w - 145 : w - 33,
            subtitle.Length == 0 ? 41 : 30, 21, Ivory, bold: true);
        if (subtitle.Length != 0) Label(frame, "Subtítulo", subtitle, 17, 29, w - 32, 20, 15, Ivory);
        return frame;
    }

    private void WeekCell(RectTransform calendar, int target, Meal service, float x, float y, float w)
    {
        bool exists = schedule.TryCoverage(target, service, out var coverage, out _);
        int count = exists ? coverage.scheduledWaiters + coverage.scheduledCooks + coverage.scheduledKitchenPorters : 0;
        bool covered = exists && coverage.isSufficient;
        bool selected = target == day && service == meal;
        var cell = Button(calendar, "Turno " + target + " " + MealLabel(service), "", x, y, w, 48, () =>
        {
            day = target;
            meal = service;
            feedback = "";
            Invalidate();
        }, selected ? ButtonStyle.Gold : ButtonStyle.Paper);
        if (covered && !selected)
            cell.GetComponent<BistroBuilderPersonalSurface>().SetColors(new Color32(233, 239, 217, 255),
                new Color32(212, 225, 184, 255), 6 * unit, new Color32(166, 181, 130, 255), unit);
        string status = !exists ? "Sin datos" : covered ? "Cubierto" : count == 0 ? "Sin asignar" : "Falta personal";
        Color tone = covered ? new Color32(60, 85, 33, 255) : Ink;
        Label(cell, "Estado", status, 7, 2, w - 14, 21, 15, tone);
        Label(cell, "Personal", count + " pers.", 7, 23, w - 14, 23, 17, tone, bold: true);
    }

    private void CoverageLine(RectTransform parent, int y, string role, int count, int minimum)
    {
        var line = Box(parent, role, 13, y, 331, 26, 4, Cream, Paper, new Color32(196, 172, 138, 255));
        Label(line, "Puesto", role, 9, 0, 237, 26, 16, Ink);
        Label(line, "Cobertura", count + " / " + minimum, 247, 0, 74, 26, 16,
            count >= minimum ? Green : GoldInk, TextAlignmentOptions.MidlineRight);
    }

    private static string MealLabel(Meal value) => value == Meal.Dinner ? "Cena" : "Comida";

    private void Icon(RectTransform parent, string glyph, float x, float y, float width, Color color)
    {
        var icon = Place(parent, "Icono " + glyph, x, y, width, width).gameObject.AddComponent<BistroBuilderPersonalIcon>();
        icon.Glyph = glyph;
        icon.color = color;
        icon.raycastTarget = false;
    }
}
