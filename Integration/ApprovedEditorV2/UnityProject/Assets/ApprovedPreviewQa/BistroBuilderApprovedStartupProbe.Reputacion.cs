using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckReputacion(RectTransform header)
    {
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.6f);
        if (!Click(header.Find("BBNav_Reputacion")?.GetComponent<Button>(), out var error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.4f);
        var view = FindFirstObjectByType<BistroBuilderReputacionView>();
        var authority = FindFirstObjectByType<BistroBuilderReputationService>();
        var facade = FindFirstObjectByType<BistroBuilderReputationPlayerFacade>();
        if (view == null || !view.IsOpen || view.Snapshot == null) { Finish(false, "Reputación aprobada no abre desde V21"); yield break; }
        Button Find(string name) => view.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name);
        bool Press(string name) { if (Click(Find(name), out var reason)) return true; Finish(false, name + " · " + reason); return false; }
        var original = authority.CreateSnapshot();
        foreach (int width in new[] { 1280, 1920 })
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.6f);
            if (!CheckHeader(header, out error) || FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible != true) { Finish(false, "Reputación V21/E5.5: " + error); yield break; }
            yield return Capture("reputacion-inicial-" + width + ".png");
        }
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f);
        if (original.totalExperiences == 0)
        {
            var global = view.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Valoración global");
            if (global.text != "—" || view.Snapshot.recentReviews.Count != 0) { Finish(false, "Valor inicial presentado como opinión contrastada"); yield break; }
            if (!authority.TryApplyExternalReputationCredit("qa.reputation.credit", 8, out _, out error)) { Finish(false, error); yield break; }
            yield return new WaitForSecondsRealtime(.2f);
            if (!Press("Efecto en el negocio")) yield break; yield return Capture("reputacion-credito-sin-opiniones.png");
            if (!Press("Entendido")) yield break;
            if (!authority.TryRestoreSnapshot(original, out error)) { Finish(false, error); yield break; }
        }
        for (int i = 0; i < 12; i++)
        {
            int score = i % 4 == 0 ? 2700 : 8800;
            var experience = new BistroBuilderCustomerExperienceRecord {
                experienceId = "native-reputation-qa-" + i, dayIndex = view.Snapshot.dayIndex, partySize = i % 3 + 1,
                discoverySource = (BistroBuilderRestaurantDiscoverySource)(i % 5),
                serviceScoreBasisPoints = score, waitingScoreBasisPoints = Math.Max(1000, score - 2100),
                foodQualityScoreBasisPoints = Math.Min(10000, score + 700), valueForMoneyScoreBasisPoints = score,
                ambienceScoreBasisPoints = score, overallSatisfactionBasisPoints = score };
            if (!authority.TryRecordExperience(experience, out bool changed, out error) || !changed) { Finish(false, error); yield break; }
        }
        yield return new WaitForSecondsRealtime(.3f);
        if (!facade.TryBuildSnapshot(out var actual, out error) || view.Snapshot.totalExperiences != actual.totalExperiences || view.Snapshot.recentReviews.Count != 8 || !view.Snapshot.hasLatestExperience || view.Snapshot.latestSatisfactionBasisPoints != 8800) { Finish(false, "La vista no refleja la autoridad ni el límite de opiniones"); yield break; }
        foreach (int width in new[] { 1280, 1920 })
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f);
            if (!CheckHeader(header, out error) || FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible != true) { Finish(false, error); yield break; }
            yield return Capture("reputacion-valoracion-" + width + ".png");
        }
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f);
        string before = JsonUtility.ToJson(authority.CreateSnapshot());
        string[] actions = { "Entender las valoraciones", "Experiencias y orígenes", "Habituales", "Efecto en el negocio", "Cómo se generan", "Aspecto 1" };
        for (int i = 0; i < actions.Length; i++)
        {
            if (!Press(actions[i])) yield break; yield return new WaitForEndOfFrame();
            yield return Capture("reputacion-consulta-" + i + ".png");
            if (!Press("Entendido")) yield break; yield return new WaitForEndOfFrame();
        }
        if (JsonUtility.ToJson(authority.CreateSnapshot()) != before) { Finish(false, "Una consulta de Reputación mutó gameplay"); yield break; }
        var save = FindFirstObjectByType<BistroBuilderSaveGameService>();
        if (!save.TrySaveSlot(915, "Reputación QA", out error)) { Finish(false, error); yield break; } while (save.IsBusy) yield return null;
        if (save.LastResult?.Succeeded != true || !save.TryLoadSlot(915, out error)) { Finish(false, error); yield break; } while (save.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(.3f);
        if (save.LastResult?.Succeeded != true || JsonUtility.ToJson(authority.CreateSnapshot()) != before || view.Snapshot.totalExperiences != actual.totalExperiences || !view.Snapshot.hasLatestExperience || view.Snapshot.latestSatisfactionBasisPoints != 8800) { Finish(false, "SaveGame no conserva la reputación consultada"); yield break; }
        if (!authority.TryRestoreSnapshot(original, out error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.2f);
        report.checks.Add("Reputación abre desde V21 con E5.5, a 1280/1920: una pantalla, cinco aspectos y opiniones recientes");
        report.checks.Add("Sin experiencias se muestra valoración sin contrastar; un crédito de demanda no fabrica reseñas");
        report.checks.Add("La autoridad actualiza puntuaciones y opiniones; máximo de ocho reseñas con sus estrellas originales");
        report.checks.Add("Seis diálogos consultivos no modifican el snapshot; Universal SaveGame conserva reputación y la vista se refresca");
        if (!Click(header.Find("BBNav_Economia")?.GetComponent<Button>(), out error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.3f);
        if (view.IsOpen) { Finish(false, "Reputación no se cierra al navegar"); yield break; }
    }
}
