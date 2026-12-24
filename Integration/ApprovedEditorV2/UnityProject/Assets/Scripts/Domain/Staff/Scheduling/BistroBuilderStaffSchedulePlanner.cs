using System;
using System.Collections.Generic;

/// <summary>
/// Operaciones de planificación compuestas sobre staff.schedule.
/// Trabaja siempre sobre clones y solo devuelve un snapshot completo válido.
/// </summary>
public static class BistroBuilderStaffSchedulePlanner
{
    public static bool TryReplaceServiceAssignments(
        BistroBuilderStaffScheduleSnapshot current,
        BistroBuilderStaffSnapshot staff,
        BistroBuilderStaffScheduleProfile profile,
        int dayIndex,
        BistroBuilderMealServiceAvailability mealService,
        IReadOnlyList<string> employeeIds,
        out BistroBuilderStaffScheduleSnapshot result,
        out string error)
    {
        result = null;
        error = string.Empty;
        if (employeeIds == null ||
            !BistroBuilderStaffScheduleEngine.TryValidateSnapshot(current, staff, out error) ||
            profile == null || !profile.TryValidate(out error) ||
            !profile.TryGetDefaultWindow(mealService, out _, out _))
        {
            if (string.IsNullOrWhiteSpace(error))
                error = "La sustitución de turnos contiene datos inválidos.";
            return false;
        }

        var normalizedIds = new List<string>(employeeIds.Count);
        var unique = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 0; index < employeeIds.Count; index++)
        {
            string id = BistroBuilderEmployeeIdUtility.Normalize(employeeIds[index]);
            if (!BistroBuilderEmployeeIdUtility.IsValid(id) || !unique.Add(id))
            {
                error = "La plantilla del servicio contiene EmployeeId inválido o duplicado.";
                return false;
            }
            normalizedIds.Add(id);
        }

        BistroBuilderStaffScheduleSnapshot candidate = current.DeepClone();
        for (int index = candidate.shifts.Count - 1; index >= 0; index--)
        {
            BistroBuilderStaffShiftRecord shift = candidate.shifts[index];
            if (shift != null && shift.dayIndex == dayIndex &&
                shift.mealService == mealService)
            {
                candidate.shifts.RemoveAt(index);
            }
        }

        for (int index = 0; index < normalizedIds.Count; index++)
        {
            if (!BistroBuilderStaffScheduleEngine.TrySetShift(
                    candidate,
                    staff,
                    profile,
                    normalizedIds[index],
                    dayIndex,
                    mealService,
                    true,
                    out candidate,
                    out error))
            {
                return false;
            }
        }

        // Si se quitó un plan pero no se añadió ningún turno, TrySetShift no
        // incrementó la revisión. Registrar una única revisión de la operación.
        if (normalizedIds.Count == 0)
        {
            try { candidate.revision = checked(current.revision + 1L); }
            catch (OverflowException)
            {
                error = "La revisión de staff.schedule no puede incrementarse.";
                return false;
            }
        }

        if (!BistroBuilderStaffScheduleEngine.TryValidateSnapshot(candidate, staff, out error))
            return false;

        result = candidate;
        error = string.Empty;
        return true;
    }

    public static bool TryCopyServicePlan(
        BistroBuilderStaffScheduleSnapshot current,
        BistroBuilderStaffSnapshot staff,
        BistroBuilderStaffScheduleProfile profile,
        int sourceDay,
        BistroBuilderMealServiceAvailability sourceService,
        int targetDay,
        BistroBuilderMealServiceAvailability targetService,
        out BistroBuilderStaffScheduleSnapshot result,
        out string error)
    {
        var ids = new List<string>();
        BistroBuilderStaffScheduleEngine.CopyScheduledEmployeeIds(
            current, sourceDay, sourceService, ids);
        if (staff != null)
        {
            var available = new HashSet<string>(StringComparer.Ordinal);
            foreach (var employee in staff.employees)
                if (employee != null && employee.employmentStatus == BistroBuilderEmploymentStatus.Active &&
                    employee.availability == BistroBuilderEmployeeAvailability.Available)
                    available.Add(employee.employeeId);
            ids.RemoveAll(id => !available.Contains(id));
        }
        return TryReplaceServiceAssignments(
            current,
            staff,
            profile,
            targetDay,
            targetService,
            ids,
            out result,
            out error);
    }

    public static bool TryBuildMinimumWaiterPlan(
        BistroBuilderStaffScheduleSnapshot current,
        BistroBuilderStaffSnapshot staff,
        BistroBuilderStaffRoleCatalog roles,
        BistroBuilderStaffScheduleProfile profile,
        int dayIndex,
        BistroBuilderMealServiceAvailability mealService,
        out BistroBuilderStaffScheduleSnapshot result,
        out string error)
    {
        result = null;
        error = string.Empty;
        if (staff == null || roles == null || profile == null ||
            !profile.TryValidate(out error))
        {
            if (string.IsNullOrWhiteSpace(error)) error = "Faltan datos para autocompletar turnos.";
            return false;
        }

        var candidates = new List<BistroBuilderEmployeeRecord>();
        for (int index = 0; index < staff.employees.Count; index++)
        {
            BistroBuilderEmployeeRecord employee = staff.employees[index];
            if (employee == null ||
                employee.employmentStatus != BistroBuilderEmploymentStatus.Active ||
                employee.availability != BistroBuilderEmployeeAvailability.Available ||
                !roles.TryGetRole(employee.roleId, out BistroBuilderStaffRoleDefinition role) ||
                role == null ||
                !string.Equals(
                    role.operationalAdapterId,
                    BistroBuilderStaffOperationalAdapterIds.WaiterAgent,
                    StringComparison.Ordinal))
            {
                continue;
            }
            candidates.Add(employee.DeepClone());
        }

        candidates.Sort((left, right) =>
        {
            int bySalary = left.salaryCentsPerService.CompareTo(right.salaryCentsPerService);
            if (bySalary != 0) return bySalary;
            return string.Compare(left.employeeId, right.employeeId, StringComparison.Ordinal);
        });

        int count = Math.Min(profile.MinimumRecommendedWaiters, candidates.Count);
        var ids = new List<string>(count);
        for (int index = 0; index < count; index++) ids.Add(candidates[index].employeeId);

        if (ids.Count == 0)
        {
            error = "No hay camareros activos y disponibles para autocompletar el turno.";
            return false;
        }

        return TryReplaceServiceAssignments(
            current, staff, profile, dayIndex, mealService, ids, out result, out error);
    }

    public static bool TryCompleteMinimumPlan(
        BistroBuilderStaffScheduleSnapshot current, BistroBuilderStaffSnapshot staff,
        BistroBuilderStaffRoleCatalog roles, BistroBuilderStaffScheduleProfile profile,
        int day, BistroBuilderMealServiceAvailability meal,
        out BistroBuilderStaffScheduleSnapshot result, out string error)
    {
        result = null;
        if (!BistroBuilderStaffScheduleEngine.TryValidateSnapshot(current, staff, out error))
            return false;
        var existing = new List<string>();
        BistroBuilderStaffScheduleEngine.CopyScheduledEmployeeIds(current, day, meal, existing);
        var selected = new HashSet<string>(existing, StringComparer.Ordinal);
        var eligible = new List<BistroBuilderEmployeeRecord>();
        int waiters = 0, cooks = 0, porters = 0;
        foreach (var employee in staff.employees)
        {
            if (employee == null || employee.employmentStatus != BistroBuilderEmploymentStatus.Active ||
                employee.availability != BistroBuilderEmployeeAvailability.Available ||
                !roles.TryGetRole(employee.roleId, out var role) || role == null)
                continue;
            string adapter = role.operationalAdapterId;
            if (adapter != BistroBuilderStaffOperationalAdapterIds.WaiterAgent &&
                adapter != BistroBuilderStaffOperationalAdapterIds.CookAgent &&
                adapter != BistroBuilderStaffOperationalAdapterIds.KitchenPorterAgent) continue;
            if (selected.Contains(employee.employeeId))
            {
                if (adapter == BistroBuilderStaffOperationalAdapterIds.CookAgent) cooks++;
                else if (adapter == BistroBuilderStaffOperationalAdapterIds.KitchenPorterAgent) porters++;
                else waiters++;
            }
            else eligible.Add(employee);
        }

        eligible.Sort((a, b) =>
        {
            int cost = a.salaryCentsPerService.CompareTo(b.salaryCentsPerService);
            return cost != 0 ? cost : StringComparer.Ordinal.Compare(a.employeeId, b.employeeId);
        });
        result = current;
        foreach (var employee in eligible)
        {
            roles.TryGetRole(employee.roleId, out var role);
            bool cook = role.operationalAdapterId == BistroBuilderStaffOperationalAdapterIds.CookAgent;
            bool porter = role.operationalAdapterId == BistroBuilderStaffOperationalAdapterIds.KitchenPorterAgent;
            if (cook ? cooks >= profile.MinimumRecommendedCooks(meal) :
                porter ? porters >= profile.MinimumRecommendedKitchenPorters : waiters >= profile.MinimumRecommendedWaiters)
                continue;
            if (!BistroBuilderStaffScheduleEngine.TrySetShift(result, staff, profile, employee.employeeId,
                    day, meal, true, out var next, out error))
            {
                result = null;
                return false;
            }
            result = next;
            if (cook) cooks++;
            else if (porter) porters++;
            else waiters++;
        }
        return true;
    }
}
