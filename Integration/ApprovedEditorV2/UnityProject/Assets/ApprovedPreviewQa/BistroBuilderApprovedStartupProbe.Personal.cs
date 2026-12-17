using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Meal = BistroBuilderMealServiceAvailability;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckPersonal(RectTransform header, bool candidatesOnly = false)
    {
        var personal = header.Find("BBNav_Personal")?.GetComponent<Button>();
        if (!Click(personal, out var error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.4f);
        var view = FindFirstObjectByType<BistroBuilderPersonalView>();
        if (view == null || view.GetComponentsInChildren<TMP_Text>()
                .All(t => t.font == null || t.font.name != "Personal Roboto Condensed"))
        { Finish(false, "Personal or Roboto Condensed missing in the normal entry"); yield break; }

        Button ButtonAt(string name) => view.GetComponentsInChildren<Button>()
            .FirstOrDefault(button => button.name == name);
        bool Press(string name)
        {
            if (Click(ButtonAt(name), out string reason)) return true;
            Finish(false, reason + " (" + name + ")");
            return false;
        }

        var staff = FindFirstObjectByType<BistroBuilderStaffPlayerFacade>();
        var market = FindFirstObjectByType<BistroBuilderStaffRecruitmentService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffSchedulePlayerFacade>();
        var turns = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        if (staff == null || schedule == null || turns == null)
        { Finish(false, "Missing canonical staff or schedule authority"); yield break; }
        if (!staff.TryBuildSnapshot(out var before, out error))
        { Finish(false, error); yield break; }
        var names = market?.RecruitmentProfile;
        var expansion = Resources.Load<Texture2D>("BistroBuilder/UI/Personal/retratos-personal-ampliacion");
        if (names == null || names.FirstNames.Count != 80 || names.LastNames.Count != 80 ||
            expansion == null || expansion.width != 1536 || expansion.height != 1024)
        { Finish(false, "The Personal portrait atlas or expanded recruitment pools are missing"); yield break; }
        bool UsesNewPortrait() => view.GetComponentsInChildren<RawImage>()
            .Any(image => image.name == "Ilustración" && image.texture == expansion);
        bool UniqueMarketPortraits(int count)
        {
            var portraits = view.GetComponentsInChildren<Button>()
                .Where(button => button.name.StartsWith("Fila ", StringComparison.Ordinal))
                .SelectMany(button => button.GetComponentsInChildren<RawImage>())
                .Where(image => image.name == "Ilustración")
                .Select(image => (image.texture, image.uvRect)).ToArray();
            return portraits.Length == count && portraits.Distinct().Count() == count;
        }
        if (!Press("Contratar")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        bool displayedNewPortrait = UsesNewPortrait();
        if (!UniqueMarketPortraits(before.candidates.Count))
        { Finish(false, "The initial candidate market contains repeated or missing portraits"); yield break; }
        var candidate = before.candidates.FirstOrDefault(c => c.roleId == "cook") ?? before.candidates.FirstOrDefault();
        if (candidate == null) { Finish(false, "No real candidates available"); yield break; }
        if (candidate.roleId == "cook")
        {
            var kitchenFilter = view.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.StartsWith("Filtro Cocina"));
            if (!Click(kitchenFilter, out error)) { Finish(false, error); yield break; }
            yield return new WaitForSecondsRealtime(.15f);
        }
        var rowPortrait = ButtonAt("Fila " + candidate.fullName)?.GetComponentsInChildren<RawImage>()
            .FirstOrDefault(image => image.name == "Ilustración");
        if (!Press("Fila " + candidate.fullName)) yield break;
        yield return Capture("personal-ficha-candidato-1280.png");
        var cardPortrait = ButtonAt("Contratar candidato")?.transform.parent.GetComponentsInChildren<RawImage>()
            .FirstOrDefault(image => image.name == "Ilustración");
        if (rowPortrait == null || cardPortrait == null ||
            rowPortrait.texture != cardPortrait.texture || rowPortrait.uvRect != cardPortrait.uvRect)
        { Finish(false, "The candidate avatar changed between the list and profile"); yield break; }
        if (!Press("Contratar candidato")) yield break;
        yield return Capture("personal-confirmar-contratacion-1280.png");
        if (!Press("Cancelar")) yield break;
        yield return new WaitForEndOfFrame();
        if (!staff.TryBuildSnapshot(out var canceled, out error) || canceled.candidates.Count != before.candidates.Count)
        { Finish(false, "Canceling hire changed the market: " + error); yield break; }
        if (!Press("Contratar candidato")) yield break;
        yield return new WaitForEndOfFrame();
        if (!Press("Confirmar")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!staff.TryBuildSnapshot(out var after, out error) ||
            after.candidates.Any(c => c.candidateId == candidate.candidateId) ||
            after.employees.Count != before.employees.Count + 1)
        { Finish(false, "Hiring did not update the canonical roster and market: " + error); yield break; }
        var hired = after.employees.SingleOrDefault(e => before.employees.All(old => old.employeeId != e.employeeId));
        if (hired == null) { Finish(false, "The new employee did not receive a unique identity"); yield break; }

        if (candidate.roleId == "cook")
        {
            if (!Press("Filtro Todos")) yield break;
            yield return new WaitForSecondsRealtime(.2f);
        }
        if (!Press("Renovar mercado")) yield break;
        yield return new WaitForEndOfFrame();
        if (!Press("Confirmar")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!staff.TryBuildSnapshot(out var refreshed, out error) || refreshed.marketCanRefresh ||
            refreshed.marketRevision <= after.marketRevision || ButtonAt("Renovar mercado")?.IsInteractable() != false ||
            staff.TryRefreshCandidates(out _))
        { Finish(false, "The initial market did not allow exactly one voluntary daily refresh: " + error); yield break; }
        if (!displayedNewPortrait && !UsesNewPortrait())
        { Finish(false, "Neither actual candidate list displayed any portrait from the new atlas"); yield break; }
        if (!UniqueMarketPortraits(refreshed.candidates.Count))
        { Finish(false, "The refreshed candidate market contains repeated or missing portraits"); yield break; }
        report.checks.Add("Personal: expansion atlas in actual candidates, same portrait in row and profile, 80 given names and 80 surnames");
        report.checks.Add("Personal: all candidates in each active batch have distinct portraits");
        report.checks.Add("Initial candidates allow one voluntary daily refresh, checked in the UI and market authority");
        if (candidatesOnly)
        {
            foreach (int width in new[] { 1280, 1920 })
            {
                Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.7f);
                if (!CheckHeader(header, out error) ||
                    FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible != true)
                { Finish(false, "V21/E5.5 while Candidatos is open: " + error); yield break; }
                yield return Capture("personal-candidatos-" + width + ".png");
            }
            yield break;
        }

        var rosterBefore = turns.CreateSnapshot();
        if (!Press("Horarios")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!Press("Rellenar automáticamente")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!schedule.TryBuildSnapshot(schedule.CurrentDayIndex, Meal.Lunch, out var plan, out error) ||
            (candidate.roleId == "cook" && (plan.coverage.scheduledCooks < 1 ||
                !plan.employees.Any(e => e.isCook && e.scheduled && e.displayName == candidate.fullName))))
        { Finish(false, "Mixed schedule or cook missing from canonical forecast: " + error); yield break; }
        var saved = turns.CreateSnapshot();
        if (!turns.TryRestoreSnapshot(rosterBefore, out error) || !turns.TryRestoreSnapshot(saved, out error) ||
            turns.ShiftCount != saved.shifts.Count)
        { Finish(false, "Schedule snapshot round-trip: " + error); yield break; }
        report.checks.Add("Personal V21 entry; Roboto Condensed; hire cancel and commit; real roster and mixed schedule snapshot round-trip");

        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        if (service == null || !service.TryRestoreState(RestaurantServiceState.Preparing, false))
        { Finish(false, "Unable to exercise the service lock"); yield break; }
        yield return new WaitForSecondsRealtime(.2f);
        bool readOnly = ButtonAt("Rellenar automáticamente")?.IsInteractable() == false &&
            !schedule.TryAutoFill(schedule.CurrentDayIndex, Meal.Lunch, out _) && turns.Revision == saved.revision;
        if (readOnly) yield return Capture("personal-horarios-servicio-activo-1280.png");
        service.TryRestoreState(RestaurantServiceState.Closed, false);
        if (!readOnly) { Finish(false, "The active-service schedule was editable"); yield break; }
        report.checks.Add("Active-service lock checked in the real UI and planning authority");

        foreach (int width in new[] { 1280, 1920 })
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.7f);
            foreach (string tab in new[] { "Plantilla", "Candidatos", "Horarios" })
            {
                if (!Press(tab)) yield break;
                yield return new WaitForSecondsRealtime(.24f);
                if (!CheckHeader(header, out error)) { Finish(false, error); yield break; }
                var footer = GameObject.Find(BistroBuilderUiShell.BottomBarName);
                if (footer == null || !footer.activeInHierarchy ||
                    FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible != true)
                { Finish(false, "E5.5 missing while Personal is visible"); yield break; }
                yield return Capture("personal-" + tab.ToLowerInvariant() + "-" + width + ".png");
            }
        }
        report.checks.Add("All three Personal tabs and both normal bars captured at 1280×720 and 1920×1080");
        var hud = FindFirstObjectByType<BistroBuilderAnimatedHud>();
        var serviceMenu = GameObject.Find("AnimatedOperations/RestaurantServiceMenu")?.GetComponent<Button>();
        if (!Click(serviceMenu, out error) || !hud.IsServiceMenuOpen || !Click(serviceMenu, out error) || hud.IsServiceMenuOpen)
        { Finish(false, "E5.5 service menu is unreachable in Personal: " + error); yield break; }
        report.checks.Add("E5.5 service menu remains interactive inside Personal");

        var save = FindFirstObjectByType<BistroBuilderSaveGameService>();
        const int slot = 909;
        if (save == null || !save.TrySaveSlot(slot, "Personal QA", out error))
        { Finish(false, "SaveGame could not start: " + error); yield break; }
        while (save.IsBusy) yield return null;
        if (save.LastResult?.Succeeded != true || !turns.TryRestoreSnapshot(rosterBefore, out error) ||
            !staff.TryDismissEmployee(hired.employeeId, out _, out error) ||
            !save.TryLoadSlot(slot, out error))
        { Finish(false, "SaveGame round-trip rejected: " + (save.LastResult?.Message ?? error)); yield break; }
        while (save.IsBusy) yield return null;
        if (save.LastResult?.Succeeded != true || turns.ShiftCount != saved.shifts.Count ||
            !staff.TryBuildSnapshot(out var restored, out error) ||
            !restored.employees.Any(e => e.employeeId == hired.employeeId &&
                e.employmentStatus == BistroBuilderEmploymentStatus.Active))
        { Finish(false, "SaveGame did not restore Personal: " + (save.LastResult?.Message ?? error)); yield break; }
        report.checks.Add("Universal SaveGame restores the hired employee and staff.schedule");
    }
}
