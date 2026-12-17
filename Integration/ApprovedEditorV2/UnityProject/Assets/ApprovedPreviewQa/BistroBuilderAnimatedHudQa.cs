using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Opt-in acceptance on the actual player, after the real opening and editor flow.
public static class BistroBuilderAnimatedHudQa
{
    public static IEnumerator Run(List<string> checks,List<string> errors,string output)
    {
        var hud=UnityEngine.Object.FindFirstObjectByType<BistroBuilderAnimatedHud>();
        var clock=UnityEngine.Object.FindFirstObjectByType<GameClock>();
        var history=UnityEngine.Object.FindFirstObjectByType<BistroBuilderReputationService>();
        var tracking=UnityEngine.Object.FindFirstObjectByType<BistroBuilderCustomerExperienceTrackingService>();
        var climate=UnityEngine.Object.FindFirstObjectByType<BistroBuilderClimateService>();
        var game=UnityEngine.Object.FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        if(hud==null||clock==null||history==null||tracking==null||climate==null){errors.Add("HUD QA: missing actual authorities");yield break;}
        bool paused=clock.IsPaused;float speed=clock.SpeedMultiplier;
        var historyBefore=history.CreateSnapshot();var runtimeBefore=tracking.CreateRuntimeSnapshot();
        bool overrideBefore=climate.HasDebugOverride;var weatherBefore=climate.CurrentWeather;
        string nameBefore=game.RestaurantName;
        float textScaleBefore=BistroBuilderHudAppearance.TextScale;BistroBuilderHudAppearance.SetTextScale(1);
        try
        {
            yield return new WaitForSecondsRealtime(1);
            Check(hud.IsVisible&&hud.SpeedControlCount==5,"Five actual speed controls, visible only in normal mode",checks,errors);
            Check(!hud.HasClickGlow,"No speed glow at rest",checks,errors);
            foreach(string name in new[]{"Pause","Play","Speed1","Speed2","Speed3","Speed3"})
            {
                var button=FindButton(hud,name);
                if(!Click(button,out string error)){errors.Add(error);yield break;}
                yield return new WaitForSecondsRealtime(.18f);
                Check(hud.HasClickGlow,"Click-only local illumination: "+name,checks,errors);
                bool expected=name=="Pause"?clock.IsPaused:name=="Play"?!clock.IsPaused:!clock.IsPaused&&Mathf.Approximately(clock.SpeedMultiplier,name=="Speed1"?1:name=="Speed2"?2:3);
                Check(expected,"Actual GameClock command: "+name,checks,errors);
                yield return Capture(output,"velocidad-"+name+".png");
                yield return new WaitForSecondsRealtime(.50f);
                Check(!hud.HasClickGlow,"Illumination expires while selected: "+name,checks,errors);
                Check(hud.HasSpeedSelectionMarker&&hud.VisibleSpeedMarkerPart==(clock.IsEffectivelyPaused?0:Mathf.RoundToInt(clock.SpeedMultiplier)),
                    "Quiet persistent selection remains after the click flash: "+name,checks,errors);
                ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler);
                yield return new WaitForSecondsRealtime(.1f);
                Check(!hud.HasClickGlow,"Hover does not illuminate: "+name,checks,errors);
            }
            using(clock.AcquireSimulationLock("Animated HUD acceptance"))
            {
                yield return null;yield return null;
                Check(!FindButton(hud,"Play").IsInteractable(),"Runtime simulation lock disables speed interaction",checks,errors);
            }
            clock.SetPaused(true);
            var finalized=tracking.CreateRuntimeSnapshot();foreach(var visit in finalized.visits)visit.finalized=true;
            Check(tracking.TryRestoreRuntimeSnapshot(finalized,out _),"QA fixtures use canonical snapshot restore",checks,errors);
            Check(history.TryRestoreSnapshot(BistroBuilderReputationEngine.CreateInitialSnapshot(),out _),"Empty current service restored",checks,errors);
            yield return new WaitForSecondsRealtime(.6f);
            Check(!hud.SatisfactionPercent.HasValue,"No fabricated satisfaction before ratings",checks,errors);
            yield return Capture(output,"satisfaccion-sin-datos.png");
            foreach(int percent in new[]{0,50,100})
            {
                history.TryRestoreSnapshot(BistroBuilderReputationEngine.CreateInitialSnapshot(),out _);
                var record=new BistroBuilderCustomerExperienceRecord{experienceId="hud.acceptance."+percent,dayIndex=game.DayIndex,
                    partySize=1,overallSatisfactionBasisPoints=percent*100};
                Check(history.TryRecordExperience(record,out _,out _),"Canonical satisfaction evidence accepted: "+percent,checks,errors);
                yield return new WaitForSecondsRealtime(1.5f);
                Check(hud.SatisfactionPercent.HasValue&&Mathf.Abs(hud.SatisfactionPercent.Value-percent)<.01f&&Mathf.Abs(Mathf.DeltaAngle(hud.NeedleAngle,180-percent*1.8f))<2,
                    "Live needle reaches "+percent+"% from canonical data (including valid zero)",checks,errors);
                yield return Capture(output,"satisfaccion-"+percent+".png");
            }
            history.TryRestoreSnapshot(historyBefore,out _);tracking.TryRestoreRuntimeSnapshot(runtimeBefore,out _);
            yield return new WaitForSecondsRealtime(1.4f);
            var actual=BistroBuilderAnimatedHud.ReadSatisfaction(tracking,history,game.DayIndex);
            Check(hud.SatisfactionPercent==actual,"Restored game data drives the same read model",checks,errors);
            foreach(var preset in new[]{BistroBuilderWeatherDebugPreset.Clear,BistroBuilderWeatherDebugPreset.Cloudy,BistroBuilderWeatherDebugPreset.Rain,BistroBuilderWeatherDebugPreset.Snow})
            {
                climate.SetDebugOverride(preset);yield return new WaitForSecondsRealtime(1.4f);
                Check(hud.WeatherKind==(preset==BistroBuilderWeatherDebugPreset.Clear?0:preset==BistroBuilderWeatherDebugPreset.Cloudy?2:preset==BistroBuilderWeatherDebugPreset.Rain?3:4),
                    "Actual climate authority selects supplied icon: "+preset,checks,errors);
                yield return Capture(output,"clima-"+preset+".png");
            }
            climate.ClearDebugOverride();
            Check(game.TrySetRestaurantName("Casa de los Olivos del Mediterráneo"),"Canonical restaurant rename accepted",checks,errors);
            yield return new WaitForSecondsRealtime(.5f);
            Check(hud.DisplayedRestaurantName==game.RestaurantName,"Footer follows the saved identity, including long restaurant names",checks,errors);
            yield return Capture(output,"nombre-largo-1280.png");
            game.TrySetRestaurantName(nameBefore);yield return new WaitForSecondsRealtime(.5f);
            foreach(int width in new[]{1280,1920})
            {
                Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
                Check(hud.ValidateNativeArtwork(out string nativeError),width+": native RGBA pixels, no static resampling, pixel alignment and live speed labels "+nativeError,checks,errors);
                Check(hud.ValidateComposition(out string compositionError),width+": centered saved identity, balanced side groups, editorial signature and two station modules "+compositionError,checks,errors);
                var bar=GameObject.Find("AnimatedOperations").GetComponent<RectTransform>();
                var bounds=new Vector3[4];bar.GetWorldCorners(bounds);var owner=bar.GetComponentInParent<Canvas>();
                var cam=owner.renderMode==RenderMode.ScreenSpaceOverlay?null:owner.worldCamera;
                float left=RectTransformUtility.WorldToScreenPoint(cam,bounds[0]).x,right=RectTransformUtility.WorldToScreenPoint(cam,bounds[2]).x;
                Check(Mathf.Abs(left)<1&&Mathf.Abs(right-width)<1,width+": HUD spans the actual physical viewport",checks,errors);
                float barTop=RectTransformUtility.WorldToScreenPoint(cam,bounds[2]).y;
                var upper=UnityEngine.Object.FindFirstObjectByType<BistroBuilderUiShell>().GetComponentsInChildren<RectTransform>(true);
                foreach(var rect in upper)if(rect.name==BistroBuilderUiShell.TopBarName)
                {
                    var topBounds=new Vector3[4];rect.GetWorldCorners(topBounds);
                    float topHeight=RectTransformUtility.WorldToScreenPoint(cam,topBounds[2]).y-RectTransformUtility.WorldToScreenPoint(cam,topBounds[0]).y;
                    Check(Mathf.Abs(barTop-BistroBuilderHudAppearance.FooterHeight)<1&&Mathf.Abs(topHeight-BistroBuilderHudAppearance.HeaderHeight)<1,
                        width+": compact header/footer measured at their intended physical heights",checks,errors);
                    Check(rect.Find("WarmGraphiteSurface")!=null&&bar.Find("StationSceneFade")!=null,width+": original graphite header and graduated station footer",checks,errors);
                }
                foreach(string icon in new[]{"GoldCoins","SatisfactionGauge","WeatherIcon","CircularClock","SpeedControl"})
                {
                    var rect=GameObject.Find(icon).GetComponent<RectTransform>();var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    var low=RectTransformUtility.WorldToScreenPoint(cam,corners[0]);var high=RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
                    Check(low.y>=-.1f&&high.y<=barTop+.1f&&low.x>=-.1f&&high.x<=width+.1f,width+": supplied icon contained within bar: "+icon,checks,errors);
                }
                foreach(string name in new[]{"Pause","Speed1","Speed2","Speed3","Play"})
                {
                    bool hit=Click(FindButton(hud,name),out string clickError);
                    Check(hit,width+": real speed hotspot raycast "+name+(hit?"":" ("+clickError+")"),checks,errors);
                }
                yield return new WaitForSecondsRealtime(.8f);
                yield return Capture(output,"hud-normal-"+width+".png");
                Check(HasRenderedClockAndSpeedSymbols(bar, cam), width+": circular clock and transport symbols are visible in the rendered frame",checks,errors);
                Check(HeaderLabelsFit(upper),width+": all header labels render on one line at 100%",checks,errors);
                var serviceEntry=FindNamedButton("RestaurantServiceMenu");
                var feedback=serviceEntry.GetComponent<BistroBuilderHudButtonChrome>();
                ExecuteEvents.Execute(serviceEntry.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerEnterHandler);
                Check(feedback!=null&&feedback.IsHovered,width+": service chip responds visibly to hover",checks,errors);
                Check(Click(FindNamedButton("RestaurantServiceMenu"),out _),width+": real service menu entry raycast",checks,errors);
                yield return new WaitForSecondsRealtime(.15f);
                Check(hud.IsServiceMenuOpen,width+": service actions are accessible below the restaurant identity",checks,errors);
                yield return Capture(output,"menu-servicio-"+width+".png");
                ExecuteEvents.Execute(serviceEntry.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerExitHandler);
                var state=UnityEngine.Object.FindFirstObjectByType<RestaurantServiceStateService>();var previousState=state.CurrentState;
                var closureEntry=FindNamedButton("OpenRestaurantServiceClosure");
                bool offersOpening=FindNamedButton("OpenRestaurantService")!=null;
                Check(previousState==RestaurantServiceState.Open?!offersOpening:closureEntry!=null||offersOpening,
                    width+": service action follows the current phase",checks,errors);
                Check(Click(closureEntry!=null?closureEntry:FindNamedButton("CloseRestaurantServiceMenu"),out _),
                    width+": service menu navigation raycast",checks,errors);
                yield return new WaitForSecondsRealtime(.5f);
                var closure=UnityEngine.Object.FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
                Check(closure.IsOpen==(closureEntry!=null)&&state.CurrentState==previousState,
                    width+": service menu navigation leaves the service state intact",checks,errors);
                closure.Hide();yield return new WaitForSecondsRealtime(.6f);
                foreach(int percent in new[]{125,150})
                {
                    Check(Click(FindNamedButton("BBNav_Opciones"),out _),width+": options navigation for text sizing "+percent,checks,errors);
                    yield return new WaitForSecondsRealtime(.2f);
                    Check(Click(FindNamedButton("OptionsCategory4"),out _),width+": interface settings tab "+percent,checks,errors);
                    yield return new WaitForSecondsRealtime(.2f);
                    Check(Click(FindNamedButton("BarTextScale"+percent),out _),width+": actual text-size option "+percent+"%",checks,errors);
                    Click(FindNamedButton("OptionsClose"),out _);yield return new WaitForSecondsRealtime(.6f);
                    Check(Mathf.Abs(BistroBuilderHudAppearance.TextScale-percent/100f)<.001f&&hud.ValidateNativeArtwork(out _)&&hud.ValidateComposition(out _),
                        width+": enlarged text preserves native artwork and the balanced footer at "+percent+"%",checks,errors);
                    yield return Capture(output,"texto-"+percent+"-"+width+".png");
                    Check(HeaderLabelsFit(upper),width+": all header labels render on one line at "+percent+"%",checks,errors);
                }
                BistroBuilderHudAppearance.SetTextScale(1);yield return new WaitForSecondsRealtime(.5f);
            }
        }
        finally
        {
            history.TryRestoreSnapshot(historyBefore,out _);tracking.TryRestoreRuntimeSnapshot(runtimeBefore,out _);
            clock.SetSpeedMultiplier(speed);clock.SetPaused(paused);
            game.TrySetRestaurantName(nameBefore);
            BistroBuilderHudAppearance.SetTextScale(textScaleBefore);
            if(overrideBefore&&weatherBefore!=null)
                climate.SetDebugOverride(weatherBefore.isSnowing?BistroBuilderWeatherDebugPreset.Snow:weatherBefore.isRaining?BistroBuilderWeatherDebugPreset.Rain:
                    weatherBefore.cloudState==BistroBuilderCloudState.Cloudy?BistroBuilderWeatherDebugPreset.Cloudy:BistroBuilderWeatherDebugPreset.Clear,true,weatherBefore.temperatureC);
            else climate.ClearDebugOverride();
        }
    }

    static bool HasRenderedClockAndSpeedSymbols(RectTransform bar, Camera camera)
    {
        var clock = bar.Find("CircularClock") as RectTransform;
        var pause = bar.Find("SpeedControl/Pause/Symbol") as RectTransform;
        var play = bar.Find("SpeedControl/Play/Symbol") as RectTransform;
        if (clock == null || pause == null || play == null) return false;
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try { return HasInk(clock, true) && HasInk(pause, true) && HasInk(play, false); }
        finally { UnityEngine.Object.Destroy(frame); }

        bool HasInk(RectTransform rect, bool light)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var low = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var high = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            int x = Mathf.Clamp(Mathf.CeilToInt(low.x), 0, frame.width - 1);
            int y = Mathf.Clamp(Mathf.CeilToInt(low.y), 0, frame.height - 1);
            int w = Mathf.Min(Mathf.FloorToInt(high.x) - x, frame.width - x);
            int h = Mathf.Min(Mathf.FloorToInt(high.y) - y, frame.height - y);
            if (w < 1 || h < 1) return false;
            int ink = 0;
            foreach (var color in frame.GetPixels(x, y, w, h))
                if (light ? color.r > .45f && color.g > .30f : color.r < .40f) ink++;
            return ink >= 8;
        }
    }

    static bool HeaderLabelsFit(RectTransform[] headerObjects)
    {
        int count = 0;
        foreach (var rect in headerObjects)
        {
            if (rect == null || rect.name != "V21Label") continue;
            var label = rect.GetComponent<TMP_Text>();
            if (label == null || !label.isActiveAndEnabled || label.isTextOverflowing ||
                label.textInfo.lineCount != 1 || label.textInfo.characterCount != label.text.Length)
                return false;
            count++;
        }
        return count == 10;
    }
    static Button FindButton(BistroBuilderAnimatedHud hud,string name)
    {foreach(var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))if(button.name==name&&button.transform.parent.name=="SpeedControl")return button;return null;}
    static Button FindNamedButton(string name)
    {foreach(var button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))if(button.name==name)return button;return null;}
    static bool Click(Button button,out string error)
    {
        error="";if(button==null||!button.IsActive()||!button.IsInteractable()){error="HUD button unavailable: "+button?.name;return false;}
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var canvas=button.GetComponentInParent<Canvas>();
        var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject){error="HUD raycast blocked: "+button.name;return false;}
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);return true;
    }
    static void Check(bool pass,string message,List<string> checks,List<string> errors){if(pass)checks.Add("HUD: "+message);else errors.Add("HUD: "+message);}
    static IEnumerator Capture(string output,string name)
    {
        yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());
        if(name.StartsWith("hud-normal-",StringComparison.Ordinal))
        {
            int height=Mathf.RoundToInt(BistroBuilderHudAppearance.FooterHeight);var strip=new Texture2D(texture.width,height,TextureFormat.RGB24,false);
            strip.SetPixels(texture.GetPixels(0,0,texture.width,height));strip.Apply();
            File.WriteAllBytes(Path.Combine(output,"barra-inferior-"+texture.width+".png"),strip.EncodeToPNG());UnityEngine.Object.Destroy(strip);
        }
        UnityEngine.Object.Destroy(texture);
    }
}
