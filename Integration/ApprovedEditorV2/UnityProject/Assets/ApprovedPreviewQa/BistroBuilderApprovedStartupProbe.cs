using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Linq;
using BistroBuilder.UI.Iconography;
using BistroBuilder.CameraSystem;

// The actual menu must appear before this opt-in test can click anything.
// No calls create a game, dismiss the opening, or enter edit mode directly.
public sealed partial class BistroBuilderApprovedStartupProbe:MonoBehaviour
{
    readonly Report report=new();string output;bool finished;float deadline;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {
        if(!Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-approved-startup-qa"))return;
        new GameObject("Approved startup QA").AddComponent<BistroBuilderApprovedStartupProbe>();
    }
    void Awake()
    {
        // This opt-in harness owns a separate preview profile. Start its
        // visual matrix at the approved 100 percent baseline.
        BistroBuilderHudAppearance.SetTextScale(1);
        // Hidden QA players still exercise real keyboard paths; focus changes
        // on the desktop must not reset or discard the queued test events.
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--bb-qa-output");
        output=i>=0?args[i+1]:Path.Combine(Application.persistentDataPath,"StartupQA");Directory.CreateDirectory(output);
        var saves=FindFirstObjectByType<BistroBuilderSaveGameService>();
        var storage=new BistroBuilderFileSaveStorage(Path.Combine(output,"Saves",Guid.NewGuid().ToString("N")),
            new BistroBuilderJsonSaveSerializer(),2,true);
        if(saves==null){Finish(false,"Missing the QA save service");return;}
        if(!saves.TrySetStorage(storage,out var error)){Finish(false,error);return;}
        deadline=Time.realtimeSinceStartup+900;Application.logMessageReceived+=Log;StartCoroutine(Run());
    }
    void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)report.errors.Add(message);}
    void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Timeout: "+report.phase);}

    private static bool HasOfficialBrand(string name)
    {
        var brand = GameObject.Find(name);
        var mark = brand?.transform.Find("House")?.GetComponent<Image>();
        return mark != null && mark.enabled && mark.preserveAspect && mark.sprite != null &&
            mark.sprite.texture == BistroBuilderBrandLockup.House &&
            brand.transform.Find("Bistro")?.GetComponent<TMP_Text>()?.text == "BISTRO" &&
            brand.transform.Find("Builder")?.GetComponent<TMP_Text>()?.text == "BUILDER";
    }

    IEnumerator CheckDiningCameraFromIvory(BistroBuilderNewGameOpeningService opening)
    {
        report.phase = "checking the side camera and entrance in the initial Editor V2";
        var context = FindFirstObjectByType<BistroBuilderCameraInspectionService>();
        var controller = context?.Controller;
        var camera = controller?.ControlledCamera;
        if (!ManagementCheck(camera != null && !camera.orthographic &&
                controller.ContextAllowsNavigation && context.CurrentMode == BistroBuilderCameraContextMode.Edit,
                "The Ivory flow enters Editor V2 with the perspective camera and manual editing navigation"))
            yield break;

        var editPose = camera.transform.position;
        var editRotation = camera.transform.rotation;
        var editState = controller.CurrentState;
        var lateral = -controller.NavigationBounds.transform.right;
        var heading = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        if (!ManagementCheck(Vector3.Dot(lateral, heading) > .999f && MainDoorIsOnLeft(camera),
                "The side view shows the complete entrance on the left of the Editor viewport"))
            yield break;

        controller.SetTargetState(new BistroBuilderCameraNavigationState(
            editState.FocusPoint, editState.Yaw + 15f, editState.Pitch, editState.Distance), true);
        if (!PressInterface("EditorialReturnToGame")) yield break;
        float transitionDeadline = Time.realtimeSinceStartup + 10f;
        while (opening.IsInitialEditModeActive && Time.realtimeSinceStartup < transitionDeadline)
            yield return null;

        if (!ManagementCheck(!opening.IsInitialEditModeActive &&
                context.CurrentMode == BistroBuilderCameraContextMode.Service &&
                !controller.ContextAllowsNavigation &&
                Vector3.Distance(camera.transform.position, editPose) < .05f &&
                Quaternion.Angle(camera.transform.rotation, editRotation) < .2f,
                "Validation from Editor V2 restores the side framing and locks free camera movement in service"))
            yield break;

        report.phase = "opening the restaurant from the normal HUD";
        var clock = FindFirstObjectByType<GameClock>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        if (!ManagementCheck(clock != null && service != null, "The normal restaurant and clock are available"))
            yield break;
        float hudDeadline = Time.realtimeSinceStartup + 12f;
        while ((opening.IsSaveBusy || FindButton("RestaurantServiceMenu")?.IsInteractable() != true) &&
            Time.realtimeSinceStartup < hudDeadline)
            yield return null;
        var activityClose = FindButton("Ocultar Actividad");
        if (activityClose != null && !Click(activityClose, out var activityError))
        {
            Finish(false, activityError);
            yield break;
        }
        yield return new WaitForSecondsRealtime(.35f);
        if (!ManagementCheck(HasOfficialBrand("ServiceOfficialBrand"),
                "The normal HUD displays the official Ivory house and fork")) yield break;

        clock.TryRestoreState(12, 45, 1f, true, 0f, true);
        if (!HireKitchenPorter()) yield break;
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        yield return new WaitForSecondsRealtime(1.0f);
        if (!ManagementCheck(service.AcceptsNewCustomers, "The authentic service control opens the dining room"))
            yield break;

        float customerDeadline = Time.realtimeSinceStartup + 15f;
        while (FindFirstObjectByType<CustomerGroup>() == null && Time.realtimeSinceStartup < customerDeadline)
            yield return null;
        if (!ManagementCheck(Vector3.Distance(camera.transform.position, editPose) < .05f &&
                Quaternion.Angle(camera.transform.rotation, editRotation) < .2f &&
                MainDoorIsOnLeft(camera),
                "The camera remains fixed with the entrance on the left during service"))
            yield break;
        yield return Capture("camara-servicio-1280.png");
        if (finished) yield break;
        Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.85f);
        if (!ManagementCheck(MainDoorIsOnLeft(camera), "The complete entrance stays on the left at 1920 × 1080"))
            yield break;
        yield return Capture("camara-servicio-1920.png");
    }

    static bool MainDoorIsOnLeft(Camera camera)
    {
        var shell = FindFirstObjectByType<BistroBuilderPremisesShellSettings>();
        var walls = new List<BistroBuilderWallRecord>();
        var openings = new List<BistroBuilderOpeningRecord>();
        if (shell == null || !shell.TryWrite(walls, openings)) return false;
        var door = openings.Find(opening => opening.openingType == "door");
        var wall = door == null ? null : walls.Find(candidate => candidate.wallId == door.hostWallId);
        if (wall == null) return false;

        var center = Vector2.Lerp(wall.axisStart, wall.axisEnd, door.axisPosition01);
        var halfWidth = (wall.axisEnd - wall.axisStart).normalized * (door.width * .5f);
        float bottom = wall.baseElevation + door.bottomElevation;
        foreach (var edge in new[] { center - halfWidth, center + halfWidth })
        foreach (float height in new[] { bottom, bottom + door.height })
        {
            var pixel = camera.WorldToViewportPoint(new Vector3(edge.x, height, edge.y));
            if (pixel.z <= 0f || pixel.x <= .015f || pixel.x >= .49f ||
                pixel.y <= .015f || pixel.y >= .985f)
                return false;
        }
        return true;
    }

    IEnumerator Run()
    {
        bool normalHudOnly = Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-normal-hud-qa");
        bool personalOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-personal-qa-only");
        bool interfaceOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-interface-qa-only");
        bool dishPhotoOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-dish-photo-qa-only");
        bool effectsOnly = Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-editor-effects-qa");
        bool neighborhoodOnly=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-neighborhood-qa");
        report.phase="waiting for the real default menu";
        GameObject menu=null;
        while(menu==null){menu=GameObject.Find("NewGameIvoryCanvas");yield return null;}
        // Raycast assertions drive the real controls without accepting incidental
        // input from the desktop while the review build is running.
        if (EventSystem.current != null)
            foreach (var module in EventSystem.current.GetComponents<BaseInputModule>()) module.enabled = false;
        report.menuReadyRuntimeMs=Mathf.RoundToInt(Time.realtimeSinceStartup*1000);report.menuReadyUtc=DateTime.UtcNow.ToString("O");
        for(int index=0;index<3;index++)
        {
            var choice=FindButton("Choice"+index);if(choice==null){Finish(false,"Missing actual preparation choice "+index);yield break;}
            var title=choice.transform.Find("Title")?.GetComponent<TMP_Text>();report.choices.Add(title!=null?title.text:"");
        }
        report.checks.Add("Default entry displays the approved three-choice Ivory menu before any input");
        Screen.SetResolution(1600,900,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("inicio-1280.png");if(finished)yield break;
        Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("inicio-1920.png");if(finished)yield break;
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-ivory-qa"))
        {
            var title = menu.GetComponentsInChildren<TMP_Text>().SingleOrDefault(label => label.name == "NewGameTitle");
            var logo = menu.GetComponentsInChildren<BistroBuilderIvoryBrandMotion>().SingleOrDefault();
            if (title == null || logo == null || title.rectTransform.position.y >= logo.transform.position.y ||
                title.font != BistroBuilderEditorV2ApprovedTypography.Heading)
            { Finish(false, "Ivory logo hierarchy or Recoleta title missing"); yield break; }
            if (!Click(FindButton("Back"), out string ivoryError))
            { Finish(false, ivoryError); yield break; }
            yield return null;
            var newGame = FindButton("NewGame");
            if (newGame == null || newGame.GetComponentInChildren<TMP_Text>().font != BistroBuilderEditorV2ApprovedTypography.Heading)
            { Finish(false, "Ivory home did not show its Recoleta New Game action"); yield break; }
            yield return Capture("ivory-menu-principal.png"); if (finished) yield break;
            var fork = menu.GetComponentsInChildren<RawImage>().SingleOrDefault(image => image.name == "ForkLight");
            if (fork == null || fork.texture == null)
            { Finish(false, "Ivory fork lighting resource missing"); yield break; }
            if (!BistroBuilderOptionsScreen.ReducedMotion)
            {
                float deadline = Time.realtimeSinceStartup + 6;
                bool sawTurn = false;
                while (Time.realtimeSinceStartup < deadline && fork.color.a < .85f)
                {
                    float angle = fork.transform.parent.localEulerAngles.y;
                    sawTurn |= angle > 25 && angle < 335;
                    yield return null;
                }
                if (!sawTurn || fork.color.a < .85f)
                { Finish(false, "Ivory house turn or fork light did not play"); yield break; }
                yield return Capture("ivory-tenedor-iluminado.png"); if (finished) yield break;
            }
            if (!Click(newGame, out ivoryError))
            { Finish(false, ivoryError); yield break; }
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            for (int i = 0; i < 3; i++)
            {
                if (!Click(FindButton("Choice" + i), out ivoryError))
                { Finish(false, ivoryError); yield break; }
                var selected = Enumerable.Range(0, 3).Where(index =>
                    FindButton("Choice" + index).transform.Find("Selected").gameObject.activeSelf).ToArray();
                var preparation = FindButton("Choice" + i);
                if (selected.Length != 1 || selected[0] != i || preparation.transform.Find("Selected/Cutlery") == null ||
                    preparation.transform.Find("PremisesPreview").GetComponent<RawImage>().texture == null)
                { Finish(false, "Ivory did not select exactly one prepared local with art and cutlery"); yield break; }
            }
            report.checks.Add("Ivory: logo above Recoleta title, home and return, house turn, fork light, three photos and one cutlery marker");
        }

        if (LocalizationRoute)
        {
            yield return CheckTranslatedIvory(menu);
            if (finished) yield break;
        }
        report.phase="choosing the actual Finishing Touches profile";
        if(!Click(FindButton("Choice2"),out string error)||!Click(FindButton("CreateRestaurant"),out error)){Finish(false,error);yield break;}
        var opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
        while(opening==null||opening.Phase==BistroBuilderNewGamePhase.StartMenu){yield return null;opening=FindFirstObjectByType<BistroBuilderNewGameOpeningService>();}
        while(opening.IsSaveBusy||!opening.IsInitialEditModeActive)yield return null;
        report.phase="capturing the approved restaurant and Editor V2";
        yield return new WaitForSecondsRealtime(.7f);
        report.checks.Add("Actual Choice2 and CreateRestaurant buttons accepted by EventSystem raycast");
        report.checks.Add("The normal opening flow enters its approved initial Editor V2, without review flags");
        var initialDocument = FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>()?.GetCommittedSnapshot();
        var initialFinishes = new[] { (role: "floor", finish: "limestone_oat"), (role: "wall", finish: "sage_panels") };
        foreach (var (role, finish) in initialFinishes)
        {
            string patchId = role + "_finish_premises";
            var surface = initialDocument?.surfaces.Find(patch => patch.surfacePatchId.Value == patchId);
            var visual = GameObject.Find("SurfaceFinish_" + patchId)?.GetComponent<MeshRenderer>();
            if (surface?.finishDefinitionId != "finish." + role + "." + finish ||
                visual?.sharedMaterial?.name != "finish_" + role + "_" + finish)
            { Finish(false, "New restaurant did not commit and render " + finish); yield break; }
        }
        if (FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Any(item =>
            item.InstanceId == "roomkit-arctic-bar-main" || item.InstanceId.StartsWith("roomkit-bar-stool-", StringComparison.Ordinal)))
        { Finish(false, "The starter bar or a matching stool remained in the new restaurant"); yield break; }
        report.checks.Add("New restaurant commits and renders oat limestone and sage wainscoting, with no starter bar or stools");
        report.premisesProfile=opening.PremisesProfile.ToString();
        if (!ManagementCheck(HasOfficialBrand("EditorOfficialBrand"),
                "Editor V2 displays the official Ivory house and fork")) yield break;
        report.meshRenderers=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;
        yield return Capture("restaurante-editor-1920.png");if(finished)yield break;
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);
        yield return Capture("restaurante-editor-1280.png");if(finished)yield break;
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-ivory-qa"))
        {
            yield return CheckGraphiteHeader();
            if (finished) yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-ivory-footer-qa"))
        {
            yield return CheckIvoryFooter();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-catalog-scroll-qa"))
        {
            yield return CheckCatalogScroll();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-catalog-tickets-qa"))
        {
            yield return CheckCatalogTickets();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-dining-tables-qa"))
        {
            yield return CheckDiningTables();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-kitchen-deliveries-qa"))
        {
            yield return CheckKitchenDeliveries();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (MarmitonRoute)
        {
            yield return CheckKitchenDeliveries();
            if (!finished) yield return CheckMarmiton();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-dining-collection-qa"))
        {
            yield return CheckDiningCollection();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-catalog-photo-qa"))
        {
            yield return CheckCatalogStudio();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-dining-camera-qa"))
        {
            yield return CheckDiningCameraFromIvory(opening);
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-surface-finishes-qa" ||
            a == "--bb-reference-finishes-qa" || a == "--bb-sage-finishes-qa" || a == "--bb-slate-finishes-qa" ||
            a == "--bb-oak-finishes-qa" || a == "--bb-lime-finishes-qa"))
        {
            yield return CheckSurfaceFinishesFromIvory();
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-bathroom-qa"))
        {
            yield return CheckBathroomFromIvory();
            if(!finished)Finish(report.errors.Count==0,string.Join("\n",report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-perimeter-joins-qa"))
        {
            yield return CheckPerimeterJoinsFromIvory();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (effectsOnly)
        {
            yield return CheckEditorEffectsFromIvory();
            if (finished) yield break;
        }
        string batteryCase = BatteryCase();
        if (batteryCase == "editor-herramientas")
        {
            yield return CheckReadableEditor();
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (LocalizationRoute)
        {
            yield return CheckTranslatedEditor();
            if (finished) yield break;
        }
        else if (normalHudOnly && batteryCase.Length == 0)
        {
            yield return CheckEditorWindowWorkArea(); if (finished) yield break;
            if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-editor-polish-qa"))
            {
                yield return CheckEditorPolish(); if (finished) yield break;
            }
        }
        else if(interfaceOnly){yield return CheckInterfacePanels();if(finished)yield break;}
        else if(neighborhoodOnly){yield return CheckEditorNeighborhood();if(finished)yield break;}
        else if(!normalHudOnly&&!personalOnly&&!dishPhotoOnly&&!effectsOnly){yield return CheckReadableEditor();if(finished)yield break;}
        report.phase="entering the normal presentation through the approved editor controls";
        if(normalHudOnly||interfaceOnly||dishPhotoOnly||neighborhoodOnly||effectsOnly)
        {
            var action=FindButton("EditorialReturnToGame");
            if(!ManagementCheck(action?.GetComponentInChildren<TMP_Text>()?.text=="Validar y continuar",
                "Interface: the initial Editor names the approved validation action"))yield break;
            if(!PressInterface("EditorialReturnToGame"))yield break;
        }
        else
        {
            if(!Click(FindButton("EditOptions"),out error)){Finish(false,error);yield break;}
            yield return new WaitForEndOfFrame();
            if(!Click(FindButton("InitialContinue"),out error)){Finish(false,error);yield break;}
        }
        float transitionDeadline=Time.realtimeSinceStartup+8;
        while(opening.IsInitialEditModeActive&&Time.realtimeSinceStartup<transitionDeadline)yield return null;
        if(opening.IsInitialEditModeActive)
        {yield return Capture("initial-validation-blocked.png");Finish(false,"Initial validation kept the editor open: "+opening.Briefing);yield break;}
        yield return new WaitForSecondsRealtime(1.2f);
        var shell=FindFirstObjectByType<BistroBuilderUiShell>();
        var header=shell.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r=>r.name==BistroBuilderUiShell.TopBarName);
        if(header==null||!header.gameObject.activeInHierarchy){Finish(false,"Normal V21 header is not visible");yield break;}
        // Exercise the actual decorator after normal mode is visible. A build
        // that only hides duplicate icons for its first frame must fail here.
        BBIconographyRuntime.DecorateAll();yield return new WaitForSecondsRealtime(1.2f);
        if(!CheckHeader(header,out error)){Finish(false,error);yield break;}
        header.gameObject.SetActive(false);yield return null;header.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(.35f);
        if(!CheckHeader(header,out error)){Finish(false,"Same-resolution header re-enable: "+error);yield break;}
        report.checks.Add("Normal header remains exclusively V21 after repeated legacy iconography updates");
        yield return Capture("barra-normal-1280.png");if(finished)yield break;
        if (!HireKitchenPorter()) yield break;
        if (batteryCase.Length != 0)
        {
            yield return RunBatteryCase(batteryCase, header);
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (LocalizationRoute)
        {
            yield return CheckTranslatedManagement(header);
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-management-polish-qa"))
        {
            yield return CheckManagementPolish();
            if (finished) yield break;
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("--bb-management-staff-qa") && !args.Contains("--bb-management-options-qa"))
                yield return CheckReputacion(header);
            if (!finished) Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-editor-polish-qa"))
        {
            Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if(neighborhoodOnly)
        {
            yield return CheckNeighborhood();
            if(!finished)Finish(report.errors.Count==0,string.Join("\n",report.errors));
            yield break;
        }
        if (effectsOnly)
        {
            Finish(report.errors.Count == 0, string.Join("; ", report.errors));
            yield break;
        }
        if(dishPhotoOnly)
        {
            string[] args=Environment.GetCommandLineArgs();
            int completeCatalogIndex=Array.IndexOf(args,"--bb-complete-catalog-slot");
            int secondBatchIndex=Array.IndexOf(args,"--bb-second-dish-batch-slot");
            int legacyIndex=Array.IndexOf(args,"--bb-cycle-legacy-slot");
            if(Array.IndexOf(args,"--bb-supplier-coverage-qa")>=0)
                yield return CheckSupplierCoverage();
            else if(completeCatalogIndex>=0 && completeCatalogIndex+1<args.Length)
                yield return CheckCompleteCatalog(args[completeCatalogIndex+1]);
            else if(secondBatchIndex>=0 && secondBatchIndex+1<args.Length)
                yield return CheckSecondDishBatch(args[secondBatchIndex+1]);
            else if(legacyIndex>=0 && legacyIndex+1<args.Length)
                yield return CheckCycleLegacySave(args[legacyIndex+1]);
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-three-day-cycle-qa"))
                yield return CheckThreeDayCycle();
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-service-pressure-qa"))
                yield return CheckServicePressure();
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-five-dishes-qa"))
                yield return CheckFiveDishesService();
            else
            {
                yield return CheckDishPhoto();
                if(!finished)yield return CheckCartaAndOpening();
            }
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(interfaceOnly)
        {
            yield return CheckInterfaceReturn();if(finished)yield break;
            yield return CheckInterfaceManagement(header);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(personalOnly)
        {
            report.phase="validating Candidatos from the normal Personal entry";
            yield return CheckPersonal(header,candidatesOnly:true);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-editor-reference-qa-only")){Finish(report.errors.Count==0,string.Join("; ",report.errors));yield break;}
        if(!normalHudOnly && !CheckFreshReservationTopology())yield break;
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-management-qa-only"))
        {
            yield return CheckManagement(header);
            if(!finished)yield return CheckMenuPressure(header);
            if(!finished)Finish(report.errors.Count==0,string.Join("; ",report.errors));
            yield break;
        }
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--bb-hud-qa"))
        {
            report.phase="validating actual animated HUD controls and canonical data";
            yield return BistroBuilderAnimatedHudQa.Run(report.checks,report.errors,output);
            if(report.errors.Count>0){Finish(false,string.Join("; ",report.errors));yield break;}
            if (normalHudOnly)
            {
                Finish(true, string.Empty);
                yield break;
            }
        }
        if (Array.Exists(Environment.GetCommandLineArgs(), a => a == "--bb-personal-qa"))
        {
            report.phase = "opening Personal from the normal header";
            yield return CheckPersonal(header);
            if (finished) yield break;
        }
        report.phase="checking approved Carta from the real header";
        yield return CheckCarta(header);
        if (finished) yield break;
        report.phase="checking approved Economía from the real header";
        yield return CheckEconomia(header);
        if (finished) yield break;
        report.phase="checking approved Marketing from the real header";
        yield return CheckMarketing(header);
        if (finished) yield break;
        report.phase="checking approved Reputación from the real header";
        yield return CheckReputacion(header);
        if (finished) yield break;
        report.phase="checking approved Opciones from the real header";
        yield return CheckOpciones(header);
        if (finished) yield break;
        report.phase="checking approved Actividad from the real header";
        yield return CheckActividad(header);
        if (finished) yield break;
        report.phase="checking approved Inventario, Proveedores and Reservas with canonical transactions";
        yield return CheckManagement(header);
        if (finished) yield break;
        yield return CheckMenuPressure(header);
        if (finished) yield break;
        yield return CheckReadability(header);
        if (finished) yield break;
        Finish(report.errors.Count==0,string.Join("; ",report.errors));
    }
    bool CheckHeader(RectTransform header,out string error)
    {
        error="";
        if(header.GetComponentsInChildren<BBIconButton>(true).Any(b=>b.enabled&&b.gameObject.activeInHierarchy)||
            header.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="BB_Icon21B"&&t.gameObject.activeInHierarchy))
        {error="Legacy 21B icon or presenter remains in V21 header";return false;}
        int count=0;int expected=Screen.width<=1450?37:42;float maxOffset=0,minGap=float.MaxValue;
        foreach(var button in header.GetComponentsInChildren<Button>())
        {
            if(!button.name.StartsWith("BBNav_",StringComparison.Ordinal))continue;
            count++;var icon=button.transform.Find("V21IconSlot/NavIcon")?.GetComponent<Image>();var texture=icon?.sprite?.texture;
            if(texture==null||texture.width!=expected||texture.mipmapCount!=1||texture.filterMode!=FilterMode.Point)
            {error="Icon is not the native sharp sprite: "+button.name;return false;}
            if(texture.format!=TextureFormat.RGBA32&&texture.format!=TextureFormat.ARGB32&&texture.format!=TextureFormat.BGRA32)
            {error="Icon texture is compressed: "+texture.format;return false;}
            var label=button.transform.Find("V21Label") as RectTransform;
            var ic=new Vector3[4];var lc=new Vector3[4];var bc=new Vector3[4];
            icon.rectTransform.GetWorldCorners(ic);label.GetWorldCorners(lc);((RectTransform)button.transform).GetWorldCorners(bc);
            float dx=Mathf.Abs((ic[0].x+ic[2].x-lc[0].x-lc[2].x)*.5f),gap=ic[0].y-lc[1].y;
            maxOffset=Mathf.Max(maxOffset,dx);minGap=Mathf.Min(minGap,gap);
            if(dx>1||gap<3||gap>12||ic[0].x<bc[0].x||ic[2].x>bc[2].x||ic[2].y>bc[2].y||lc[0].y<bc[0].y)
            {error=button.name+": icon/text geometry dx="+dx+", gap="+gap;return false;}
            if(Mathf.Abs(ic[2].x-ic[0].x-expected)>1||Mathf.Abs(ic[2].y-ic[0].y-expected)>1)
            {error="Icon is not rendered at its native physical size: "+button.name;return false;}
        }
        if(count!=10){error="Expected exactly ten V21 buttons, got "+count;return false;}
        report.checks.Add(Screen.width+": ten centered V21 icons, max horizontal offset "+maxOffset.ToString("0.00")+"px, min text gap "+minGap.ToString("0.00")+"px, native-size uncompressed sprites");return true;
    }
    Button FindButton(string name){var matches=FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(b=>b.name==name).ToArray();return matches.FirstOrDefault(b=>VisibleForAudit(b.transform))??matches.FirstOrDefault();}
    bool Click(Selectable button,out string error)
    {
        if(button!=null){BistroBuilderPagedViewport.Reveal(button.transform);Canvas.ForceUpdateCanvases();}
        error="";if(button==null||!button.IsActive()||!button.IsInteractable()){error="Actual button unavailable: "+button?.name;return false;}
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var canvas=button.GetComponentInParent<Canvas>();
        var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,rect.TransformPoint(rect.rect.center));
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject){error="Raycast blocked: "+button.name+" · "+(hits.Count==0?"no target":hits[0].gameObject.name)+" · point="+point+" · viewport="+Screen.width+"x"+Screen.height+" · rect="+rect.rect+" · scale="+rect.lossyScale+" · hit image="+(button.GetComponent<Graphic>() is Graphic hitImage ? $"depth={hitImage.depth} cull={hitImage.canvasRenderer.cull} target={hitImage.raycastTarget} inside={RectTransformUtility.RectangleContainsScreenPoint(hitImage.rectTransform, point)}" : "missing");return false;}
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);return true;
    }
    IEnumerator Capture(string name,int topRows=0)
    {
        for(int attempt=0;attempt<8;attempt++)
        {
            yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();bool visible=false;
            if(texture!=null){var pixels=texture.GetPixels32();for(int i=0;i<pixels.Length;i+=137)if(pixels[i].r>35||pixels[i].g>35||pixels[i].b>35){visible=true;break;}}
            if(visible)
            {
                // Audit the same completed frame that is saved. Before
                // LateUpdate, a freshly rebuilt page still contains its
                // outgoing controls and produces false clipping findings.
                AuditReadability(name);
                if(topRows>0)
                {
                    var strip=new Texture2D(texture.width,topRows,TextureFormat.RGB24,false);
                    strip.SetPixels(texture.GetPixels(0,texture.height-topRows,texture.width,topRows));strip.Apply();
                    File.WriteAllBytes(Path.Combine(output,name),strip.EncodeToPNG());Destroy(strip);
                }
                else File.WriteAllBytes(Path.Combine(output,name),texture.EncodeToPNG());
                Destroy(texture);report.frames.Add(name);yield break;
            }
            if(texture!=null)Destroy(texture);yield return new WaitForSecondsRealtime(.25f);
        }
        Finish(false,"No visible frame: "+name);
    }
    void Finish(bool success,string error)
    {
        if(finished)return;WriteReadabilityAudit();finished=true;report.success=success;report.error=error;Application.logMessageReceived-=Log;
        File.WriteAllText(Path.Combine(output,"startup-report.json"),JsonUtility.ToJson(report,true));
        if(!success){StartCoroutine(CaptureFailure());return;}RestoreMenuPressurePreferences();Application.Quit(0);
    }
    IEnumerator CaptureFailure(){yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();if(texture!=null){File.WriteAllBytes(Path.Combine(output,"fallo-actual.png"),texture.EncodeToPNG());Destroy(texture);}RestoreMenuPressurePreferences();Application.Quit(1);}
    [Serializable]sealed class Report{public bool success;public string error,phase,menuReadyUtc,premisesProfile,dishId;public int menuReadyRuntimeMs,meshRenderers,catalogDishes;public List<string> choices=new(),checks=new(),frames=new(),errors=new();}
}
