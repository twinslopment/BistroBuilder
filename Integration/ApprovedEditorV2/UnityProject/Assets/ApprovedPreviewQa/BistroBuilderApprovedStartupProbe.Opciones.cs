using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckOpciones(RectTransform header)
    {
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.6f);
        if (!Click(header.Find("BBNav_Opciones")?.GetComponent<Button>(), out var error)) { Finish(false, error); yield break; }
        yield return new WaitForSecondsRealtime(.3f);
        var options = FindFirstObjectByType<BistroBuilderUiShell>().GetComponent<BistroBuilderOptionsScreen>();
        var view = FindFirstObjectByType<BistroBuilderOpcionesView>(); var clock = FindFirstObjectByType<GameClock>(); var save = FindFirstObjectByType<BistroBuilderSaveGameService>();
        if (view == null || options == null || !options.IsOpen || options.Page != 0) { Finish(false, "Opciones aprobadas no abren en Partida desde V21"); yield break; }
        Button Find(string name) => view.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == name);
        bool Press(string name)
        {
            var button=Find(name); Canvas.ForceUpdateCanvases();
            var scroll=button!=null?button.GetComponentInParent<ScrollRect>():null;
            if(scroll!=null&&scroll.content!=null&&scroll.viewport!=null)
            {
                var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                float low=float.MaxValue,high=float.MinValue;
                foreach(var corner in corners){float y=scroll.viewport.InverseTransformPoint(corner).y;low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
                float offset=low<scroll.viewport.rect.yMin+3?scroll.viewport.rect.yMin+3-low:high>scroll.viewport.rect.yMax-3?scroll.viewport.rect.yMax-3-high:0;
                scroll.content.anchoredPosition+=new Vector2(0,offset);Canvas.ForceUpdateCanvases();
            }
            if(Click(button,out var reason))return true;
            Finish(false,name+" · "+reason);return false;
        }
        options.SetToggle("Autosave", false); options.SetToggle("PauseOptions", true); options.SetToggle("ReducedMotion", false); options.SetVolume(1);
        foreach (int width in new[] { 1280, 1920 })
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.6f);
            for (int page = 0; page < 9; page++)
            {
                if (!Press("OptionsCategory" + page)) yield break; yield return new WaitForSecondsRealtime(.12f);
                if (options.Page != page || !CheckHeader(header, out error) || FindFirstObjectByType<BistroBuilderAnimatedHud>()?.IsVisible != true) { Finish(false, "Opciones V21/E5.5: " + error); yield break; }
                yield return Capture("opciones-" + page + "-" + width + ".png");
            }
        }
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f);
        if (!Press("OptionsCategory1")) yield break; yield return new WaitForEndOfFrame();
        var slider = view.GetComponentsInChildren<Slider>().Single(); slider.value = 0; yield return new WaitForEndOfFrame();
        if (AudioListener.volume != 0) { Finish(false, "Volumen cero no silencia el AudioListener"); yield break; }
        slider.value = .38f; yield return new WaitForEndOfFrame();
        if (Mathf.Abs(AudioListener.volume - .38f) > .001f || Mathf.Abs(PlayerPrefs.GetFloat("BB.Options.Volume") - .38f) > .001f) { Finish(false, "Volumen maestro no aplicado/persistido"); yield break; }
        if (!Press("OptionsCategory2")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("FPS 2")) yield break; yield return new WaitForEndOfFrame();
        if (Application.targetFrameRate != 120 || options.RequestedFps != 120) { Finish(false, "FPS no aplica el límite solicitado"); yield break; }
        if (!Press("Ajuste VSync")) yield break; yield return new WaitForEndOfFrame();
        if (QualitySettings.vSyncCount != PlayerPrefs.GetInt("BB.Options.VSync")) { Finish(false, "VSync no se aplica"); yield break; }
        if (!Press("Pantalla 0")) yield break; yield return new WaitForSecondsRealtime(.8f);
        if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow) { Finish(false, "Pantalla completa no es sin bordes"); yield break; }
        if (!Press("Pantalla 1")) yield break; yield return new WaitForSecondsRealtime(.6f);
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.6f);
        if (!Press("OptionsCategory3")) yield break; yield return new WaitForEndOfFrame();
        clock.SetPaused(true); if (!Press("Velocidad 2")) yield break; yield return new WaitForEndOfFrame();
        if (clock.SpeedMultiplier != 3 || !clock.IsPaused || !clock.IsRuntimeSuspended) { Finish(false, "Elegir velocidad altera la pausa o ignora el reloj canónico"); yield break; }
        var external = clock.AcquireSimulationLock("Options QA external"); options.Close(); yield return new WaitForEndOfFrame();
        if (options.IsOpen || !clock.IsRuntimeSuspended || !clock.IsPaused) { external.Dispose(); Finish(false, "Cerrar Opciones libera una pausa ajena"); yield break; }
        external.Dispose(); clock.SetPaused(false);
        if (!Click(header.Find("BBNav_Opciones")?.GetComponent<Button>(), out error)) { Finish(false, error); yield break; } yield return new WaitForSecondsRealtime(.2f);
        if (options.Page != 0) { Finish(false, "Reabrir no devuelve a Partida"); yield break; }
        if (!Press("OptionsCategory4")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("Ajuste ReducedMotion")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("OptionsCategory6")) yield break; yield return new WaitForEndOfFrame();
        if (!BistroBuilderOptionsScreen.ReducedMotion || !Find("Ajuste ReducedMotion").GetComponentsInChildren<TMP_Text>().Any(t => t.text == "Activado")) { Finish(false, "Interfaz y Accesibilidad duplican movimiento reducido"); yield break; }
        BistroBuilderOptionsFocusOutline.KeyboardNavigation = true; EventSystem.current.SetSelectedGameObject(Find("OptionsCategory7").gameObject); yield return new WaitForEndOfFrame();
        if (!Find("OptionsCategory7").GetComponentsInChildren<Transform>().Any(t => t.name == "Foco de teclado" && t.gameObject.activeSelf)) { Finish(false, "Foco azul no visible"); yield break; }
        ExecuteEvents.Execute(Find("OptionsCategory7").gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler); yield return new WaitForEndOfFrame();
        if (options.Page != 7 || view.GetComponentsInChildren<TMP_Dropdown>().Length != 0) { Finish(false, "Idioma no es informativo o Submit no funciona"); yield break; }
        if (!Press("OptionsCategory8")) yield break; yield return new WaitForEndOfFrame();
        if (!view.GetComponentsInChildren<TMP_Text>().Any(t => t.name == "Versión instalada" && t.text.Contains(Application.version))) { Finish(false, "Créditos no muestra Application.version"); yield break; }
        if (!Press("Licencia 1")) yield break; yield return new WaitForEndOfFrame(); yield return Capture("opciones-licencia.png");
        if (!view.GetComponentsInChildren<TMP_Text>().Any(t => t.name == "Licencia" && t.text.Contains("SIL OPEN FONT LICENSE"))) { Finish(false, "Licencia offline ausente"); yield break; }
        if (!Press("Volver a Créditos")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("OptionsCategory0")) yield break; yield return new WaitForSecondsRealtime(.2f);
        if (!Press("Guardar partida")) yield break; yield return new WaitForSecondsRealtime(.3f);
        if (view.GetComponentsInChildren<Button>().Any(b => b.name == "Sobrescribir 999")) { Finish(false, "Autoguardado expuesto como ranura manual"); yield break; }
        yield return Capture("opciones-guardar-ranuras.png");
        int free = options.FirstFreeSlot(); clock.SetSpeedMultiplier(2);
        if (!Press("Crear nuevo guardado")) yield break;
        options.Close(); if (!options.IsOpen) { Finish(false, "Cerrar permitió salir durante la operación"); yield break; }
        if (!Click(header.Find("BBNav_Personal")?.GetComponent<Button>(), out error)) { Finish(false, error); yield break; }
        if (!options.IsOpen) { Finish(false, "V21 abandonó una operación ocupada"); yield break; }
        while (options.IsBusy) yield return null; yield return new WaitForSecondsRealtime(.25f);
        if (save.LastResult?.Succeeded != true || save.LastResult.SlotIndex != free) { Finish(false, "Guardado manual no completado"); yield break; }
        yield return Capture("opciones-guardado-completado.png"); if (!Press("Aceptar resultado")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("Guardar partida")) yield break; yield return new WaitForSecondsRealtime(.3f);
        if (!Press("Sobrescribir " + free)) yield break; yield return new WaitForEndOfFrame(); yield return Capture("opciones-confirmacion-sobrescribir.png");
        string beforeGeneration = save.LastResult.GenerationId;
        if (!Press("Volver confirmación")) yield break; yield return new WaitForSecondsRealtime(.2f);
        if (save.LastResult.GenerationId != beforeGeneration) { Finish(false, "Cancelar sobrescritura guardó de todas formas"); yield break; }
        if (!Press("Sobrescribir " + free)) yield break; yield return new WaitForEndOfFrame(); var confirm = Find("Confirmar partida");
        if (!Press("Confirmar partida")) yield break; while (options.IsBusy) yield return null; yield return new WaitForSecondsRealtime(.2f);
        string afterGeneration = save.LastResult.GenerationId; confirm.onClick.Invoke(); yield return new WaitForEndOfFrame();
        if (options.IsBusy || afterGeneration == beforeGeneration || save.LastResult.GenerationId != afterGeneration) { Finish(false, "Confirmación repetida sobrescribe dos veces"); yield break; }
        if (!Press("Aceptar resultado")) yield break; yield return new WaitForEndOfFrame(); clock.SetSpeedMultiplier(3);
        if (!Press("Cargar partida")) yield break; yield return new WaitForSecondsRealtime(.3f);
        if (!Press("Cargar " + free)) yield break; yield return new WaitForEndOfFrame(); yield return Capture("opciones-confirmacion-cargar.png");
        if (!Press("Volver confirmación")) yield break; yield return new WaitForSecondsRealtime(.2f);
        if (clock.SpeedMultiplier != 3) { Finish(false, "Cancelar carga altera la partida"); yield break; }
        if (!Press("Cargar " + free)) yield break; yield return new WaitForEndOfFrame(); if (!Press("Confirmar partida")) yield break;
        while (options.IsBusy) yield return null; yield return new WaitForSecondsRealtime(.3f);
        if (save.LastResult?.Succeeded != true || clock.SpeedMultiplier != 2 || Mathf.Abs(AudioListener.volume - .38f) > .001f || options.RequestedFps != 120) { Finish(false, "La carga no recupera velocidad o pisa preferencias de equipo"); yield break; }
        if (!Press("Continuar tras carga")) yield break; yield return new WaitForEndOfFrame();
        if (!Click(header.Find("BBNav_Opciones")?.GetComponent<Button>(), out error)) { Finish(false, error); yield break; } yield return new WaitForSecondsRealtime(.2f);
        var missing = new BistroBuilderSaveSlotSummary(998, "Ranura retirada durante la selección", "outdated", "", "", "", 0, false);
        options.RequestExisting(missing, false); yield return new WaitForEndOfFrame(); if (!Press("Confirmar partida")) yield break; while (options.IsBusy) yield return null; yield return new WaitForEndOfFrame();
        if (!view.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains("La ranura ha cambiado")) || clock.SpeedMultiplier != 2) { Finish(false, "Destino desaparecido no se rechaza sin mutar la partida"); yield break; }
        yield return Capture("opciones-ranura-no-disponible.png"); if (!Press("Volver del error")) yield break; yield return new WaitForEndOfFrame();
        options.SetToggle("Autosave", true); var timer = typeof(BistroBuilderOptionsScreen).GetField("nextAutosave", BindingFlags.NonPublic | BindingFlags.Instance);
        timer.SetValue(options, Time.unscaledTime - 1); var prior = save.LastResult; yield return null; yield return null;
        if (save.LastResult != prior || options.IsBusy) { Finish(false, "Autoguardado se ejecutó con Opciones abierto"); yield break; }
        options.Close(); timer.SetValue(options, Time.unscaledTime - 1); yield return null; yield return null; while (save.IsBusy) yield return null;
        if (save.LastResult?.Succeeded != true || save.LastResult.SlotIndex != 999) { Finish(false, "Autoguardado no utiliza exclusivamente 999"); yield break; }
        options.Open(); float metadataDeadline=Time.realtimeSinceStartup+4; while(Find("Ver autoguardado")==null&&Time.realtimeSinceStartup<metadataDeadline)yield return null; yield return new WaitForEndOfFrame(); Canvas.ForceUpdateCanvases(); if (!Press("Ver autoguardado")) yield break; yield return new WaitForSecondsRealtime(.25f);
        float autoListDeadline=Time.realtimeSinceStartup+5;
        while(Find("Cargar 999")==null&&Time.realtimeSinceStartup<autoListDeadline)yield return null;
        if (Find("Cargar 999")==null || view.GetComponentsInChildren<Button>().Any(b => b.name.StartsWith("Cargar ") && int.TryParse(b.name.Substring(7), out int slotIndex) && slotIndex != 999)) { Finish(false, "Consulta de autoguardado mezcla ranuras manuales o no muestra la 999"); yield break; }
        yield return Capture("opciones-autoguardado.png"); if (!Press("Volver de ranuras")) yield break; yield return new WaitForEndOfFrame();
        if (!Press("Abrir menú de pausa")) yield break; yield return new WaitForEndOfFrame(); yield return Capture("opciones-menu-pausa.png");
        if (!Press("Salir desde pausa")) yield break; yield return new WaitForEndOfFrame(); yield return Capture("opciones-confirmacion-salida.png"); if (!Press("Seguir jugando")) yield break;
        options.SetToggle("Autosave", false); options.SetToggle("ReducedMotion", false); options.SetVolume(1); options.SetFps(60); options.Close(); clock.SetSpeedMultiplier(1); clock.SetPaused(false);
        report.checks.Add("Opciones desde V21: nueve categorías a 1280/1920, E5.5 visible, menú de pausa sin escena ficticia y salida confirmada");
        report.checks.Add("Volumen maestro y preferencias reales; ventana/completa sin bordes, VSync y FPS solicitados; licencia offline y versión instalada");
        report.checks.Add("Reloj canónico: velocidad conserva pausas, bloqueo externo sobrevive al cierre, ReducedMotion compartido y foco/Submit operativos");
        report.checks.Add("SaveGame manual: ranura nueva, sobrescritura y carga confirmadas, doble confirmación idempotente y cierre/navegación bloqueados durante operaciones");
        report.checks.Add("Carga recupera velocidad sin pisar preferencias; ranura retirada se rechaza; autoguardado real solo en 999 con Opciones cerrado");
        // Read-only scene render for the following HTML design. This does not integrate Activity.
        Screen.SetResolution(1920, 1080, FullScreenMode.Windowed); yield return new WaitForSecondsRealtime(.5f);
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None); var enabled = canvases.Select(c => c.enabled).ToArray();
        for (int i = 0; i < canvases.Length; i++) canvases[i].enabled = false;
        yield return new WaitForEndOfFrame(); yield return Capture("actividad-escena-base-1920.png");
        for (int i = 0; i < canvases.Length; i++) if (canvases[i] != null) canvases[i].enabled = enabled[i];
    }
}
