using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private enum FinishShot { Brick, Sage, Slate, Oak, Lime }

    IEnumerator CheckSurfaceFinishesFromIvory()
    {
        report.phase = "previewing the new finishes through Superficies";
        if (!PressInterface("EditSurfaces")) yield break;

        Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        yield return new WaitForSecondsRealtime(.8f);
        var panel = FindFirstObjectByType<RestaurantArchitectureCatalogPanel>();
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var history = FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var library = BistroBuilderSurfaceLibrary.Load();
        var scroll = panel?.PanelRoot?.Find("WorkshopScroll")?.GetComponent<ScrollRect>();
        if (!ManagementCheck(panel != null && panel.IsSurfaces && scroll != null &&
            tool != null && runtime != null && finance != null && history != null && library != null,
            "The normal Superficies button opens the live material editor")) yield break;

        if (!ManagementCheck(RenderSettings.customReflectionTexture is Cubemap reflection && reflection.name == "daylight_reflection" &&
            FindObjectsByType<Light>(FindObjectsSortMode.None).Any(light => light.type == LightType.Directional && light.isActiveAndEnabled && light.intensity > 0),
            "The local environment uses the balanced HDR reflection and active daylight")) yield break;

        bool reference = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--bb-reference-finishes-qa") >= 0;
        bool sage = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--bb-sage-finishes-qa") >= 0;
        bool slate = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--bb-slate-finishes-qa") >= 0;
        bool oak = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--bb-oak-finishes-qa") >= 0;
        bool lime = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--bb-lime-finishes-qa") >= 0;
        var shot = oak ? FinishShot.Oak : lime ? FinishShot.Lime : slate ? FinishShot.Slate : sage ? FinishShot.Sage : FinishShot.Brick;
        bool hasSkirting = sage || slate || oak;
        string skirtingId = oak ? "finish.skirting.cream_flutes"
            : slate ? "finish.skirting.warm_ivory_flat" : "finish.skirting.sage_low";
        float skirtingHeight = oak ? .07f : slate ? .115f : .055f;
        var pairs = oak
            ? new[] { ("honey_oak_planks", "cream_flutes", "01-roble-y-acanalado-en-el-editor.png") }
            : lime
            ? new[] { ("light_limestone_slab", "white_lime_screed", "01-cal-blanca-y-caliza-en-el-editor.png") }
            : slate
            ? new[] { ("anthracite_slate", "warm_ivory_plaster", "01-marfil-y-pizarra-en-el-editor.png") }
            : sage
            ? new[] { ("square_terracotta", "sage_plaster", "01-salvia-y-barro-en-el-editor.png") }
            : reference
            ? new[] { ("polished_concrete", "painted_white_brick", "01-acabados-en-el-editor.png") }
            : new[]
        {
            ("herringbone", "lime_panels", "01-roble-y-cal.png"),
            ("encaustic", "green_glaze", "02-hidraulico-y-azulejo.png"),
            ("terrazzo", "fluted_walnut", "03-terrazo-y-nogal.png"),
            ("terracotta", "exposed_brick", "04-terracota-y-ladrillo.png"),
            ("limestone", "olive_stucco", "05-caliza-y-estuco.png")
        };
        long funds = finance.CurrentBalanceCents;
        foreach (var (floor, wall, frame) in pairs)
        {
            string floorId = "finish.floor." + floor, wallId = "finish.wall." + wall;
            yield return Choose(0, floorId);
            if (finished || !Prepare("floor", floorId)) yield break;
            yield return Choose(1, wallId);
            if (finished) yield break;
            if (!hasSkirting && !lime) yield return Capture(frame);
            if (finished || !Prepare("wall", wallId)) yield break;
        }

        if (hasSkirting)
        {
            yield return Choose(3, skirtingId);
            if (finished || !Prepare("skirting", skirtingId)) yield break;
            if (!ManagementCheck(HasSkirting(runtime.Session.Draft),
                $"The draft preserves the authored {skirtingHeight * 100:0.#} cm skirting height")) yield break;
            yield return Capture(pairs[0].Item3);
        }

        if (lime)
        {
            if (!ManagementCheck(!runtime.Session.Draft.surfaces.Any(patch => patch.surfaceRole == "skirting"),
                "Lime runs down to the stone floor as in the reference")) yield break;
            yield return Capture(pairs[0].Item3);
        }
        if (reference || hasSkirting || lime)
        {
            if (oak && !ManagementCheck(HasFlutedMesh(), "The cream flutes have actual geometry and oblique normals")) yield break;
            yield return CaptureReferenceFinishes(tool.InteractionCamera, runtime.Session.PremisesBoundaryWalls.ToArray(),
                runtime.Session.PremisesBoundaryOpenings.ToArray(), shot);
            if (finished) yield break;
        }
        else
        {
            // The extra plain lime wall is the counterpart to the exposed-brick accent.
            yield return Choose(1, "finish.wall.limewash");
            if (finished) yield break;
            yield return Capture("06-cal-clara-artesanal.png");
            if (finished) yield break;
            tool.ClearWorkshopSurfacePreview();
        }

        var lastFloor = "finish.floor." + pairs.Last().Item1;
        var lastWall = "finish.wall." + pairs.Last().Item2;
        string lastChange = hasSkirting ? skirtingId : lastWall;
        if (!ManagementCheck(history.TryUndo(out _) &&
            !runtime.Session.Draft.surfaces.Any(p => p.finishDefinitionId == lastChange),
            "Global Undo restores the previous finish state")) yield break;
        if (!ManagementCheck(history.TryRedo(out _) &&
            runtime.Session.Draft.surfaces.Any(p => p.finishDefinitionId == lastChange),
            "Global Redo restores the last selected finish")) yield break;

        report.phase = "applying, saving and reloading the new finishes";
        var renovation = FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
        if (!ManagementCheck(tool.TryGetWorkshopDraftCost(out long price, out string error) && price > 0,
            "Finance quotes the real measurements of the selected finishes: " + error)) yield break;
        if (!ManagementCheck(renovation.TryApplyChanges(out error),
            "Aplicar cambios publishes the finished floor and walls: " + error)) yield break;
        if (!ManagementCheck(funds - finance.CurrentBalanceCents == price,
            "Apply charges exactly the quoted amount")) yield break;

        var editMode = FindFirstObjectByType<RestaurantEditModeService>();
        if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var exitReason),
            "The applied renovation exits the editor: " + exitReason)) yield break;
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        int slot = oak ? 951 : lime ? 952 : slate ? 950 : sage ? 949 : reference ? 948 : 936;
        if (!ManagementCheck(saves.TrySaveSlot(slot, "Acabados del bistró", out error),
            "The normal SaveGame service accepts the new finish IDs: " + error)) yield break;
        while (saves.IsBusy) yield return null;
        if (!ManagementCheck(saves.LastResult?.Succeeded == true, "The isolated test slot saves successfully")) yield break;
        if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var resumeReason),
            "The resumed editor closes before Load: " + resumeReason)) yield break;
        if (!ManagementCheck(saves.TryLoadSlot(slot, out error), "The game reloads the same slot: " + error)) yield break;
        while (saves.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(.4f);
        var document = FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>().GetCommittedSnapshot();
        var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        string[] installedFinishes = hasSkirting ? new[] { lastFloor, lastWall, skirtingId } : new[] { lastFloor, lastWall };
        if (!ManagementCheck(saves.LastResult?.Succeeded == true &&
            installedFinishes.All(id => document.surfaces.Any(p => p.finishDefinitionId == id) &&
                renderers.Any(r => r.name.StartsWith("SurfaceFinish_") && r.sharedMaterial == library.Find(id).material)),
            "Load restores the exact finish IDs and their materials")) yield break;
        if (hasSkirting && !ManagementCheck(HasSkirting(document) &&
            renderers.Any(renderer => renderer.name == "SurfaceFinish_skirting_finish_premises" &&
                Mathf.Abs(renderer.bounds.size.y - skirtingHeight) < .001f),
            "Load restores the skirting finish and its actual mesh height")) yield break;
        if (oak && !ManagementCheck(HasFlutedMesh(), "Load restores the geometric cream wall profile")) yield break;
        yield return Capture(hasSkirting || reference || lime ? "03-acabados-tras-cargar.png" : "07-acabados-tras-cargar.png");

        bool HasFlutedMesh() => FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
            .Any(filter => filter.name == "SurfaceFinish_wall_finish_premises" && filter.sharedMesh != null &&
                filter.sharedMesh.normals.Any(normal => Mathf.Abs(normal.x) > .09f && Mathf.Abs(normal.z) > .09f));

        bool HasSkirting(BistroBuilderEditDocument state) =>
            state.surfaces.Any(patch => patch.finishDefinitionId == skirtingId &&
                Mathf.Abs(patch.SkirtingHeight - skirtingHeight) < .001f);

        bool Prepare(string role, string id)
        {
            bool accepted = tool.TryApplyWorkshopSurface(role, id, out var error);
            return ManagementCheck(accepted && runtime.Session.Draft.surfaces.Any(p => p.finishDefinitionId == id) &&
                finance.CurrentBalanceCents == funds, "Preparing a finish updates only the draft: " + id + " " + error);
        }

        IEnumerator Choose(int role, string finishId)
        {
            panel.SelectSurfaceRole(role);
            yield return new WaitForSecondsRealtime(.35f);
            var finish = library.Find(finishId);
            if (!ManagementCheck(finish != null && finish.swatch != null &&
                finish.material != null && finish.material.GetTexture("_BumpMap") != null,
                "The finish publishes a swatch, real material and normal map: " + finishId)) yield break;
            if (slate && role == 0 && !ManagementCheck(finish.material.GetTexture("_MetallicGlossMap") != null &&
                finish.material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), "Slate publishes its mineral smoothness map")) yield break;
            for (int attempts = 0; FindButton("Finish_" + finishId) == null && attempts < 5; attempts++)
            {
                yield return ClickWhenSettled("FinishPageNext");
                if (finished) yield break;
                yield return new WaitForSecondsRealtime(.18f);
            }
            yield return ClickWhenSettled("Finish_" + finishId);
            if (finished) yield break;
            yield return new WaitForSecondsRealtime(.25f);
            var preview = GameObject.Find("WorkshopSurfacePreview");
            ManagementCheck(preview != null && preview.GetComponentsInChildren<MeshRenderer>()
                .Any(r => r.sharedMaterial == finish.material) && finance.CurrentBalanceCents == funds,
                "The real catalog card previews the selected material without charging: " + finishId);
        }

        IEnumerator ClickWhenSettled(string buttonName)
        {
            string error = "Missing control: " + buttonName;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                yield return new WaitForEndOfFrame();
                var button = FindButton(buttonName);
                if (button != null)
                {
                    Canvas.ForceUpdateCanvases();
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, button.transform);
                    float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
                    if (overflow > 0)
                    {
                        const float margin = 4;
                        float offset = bounds.min.y < scroll.viewport.rect.yMin + margin ? bounds.min.y - scroll.viewport.rect.yMin - margin :
                            bounds.max.y > scroll.viewport.rect.yMax - margin ? bounds.max.y - scroll.viewport.rect.yMax + margin : 0;
                        scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - offset / overflow);
                        Canvas.ForceUpdateCanvases();
                    }
                    if (Click(button, out error))
                    {
                        report.checks.Add("Native surface control accepted its pointer click: " + buttonName);
                        yield break;
                    }
                }
                yield return new WaitForSecondsRealtime(.10f);
            }
            Finish(false, error);
        }
    }

    private IEnumerator CaptureReferenceFinishes(Camera source, BistroBuilderWallRecord[] walls,
        BistroBuilderOpeningRecord[] openings, FinishShot shot)
    {
        if (!ManagementCheck(source != null, "A game camera is available for the material detail")) yield break;

        var furniture = FindFirstObjectByType<RestaurantPlaceableRegistry>().RegisteredPlaceables
            .Where(item => item != null)
            .SelectMany(item => item.GetComponentsInChildren<Renderer>())
            .Where(renderer => renderer.enabled)
            .Select(renderer => renderer.bounds).ToArray();

        var sun = RenderSettings.sun ?? FindObjectsByType<Light>(FindObjectsSortMode.None)
            .Where(light => light.type == LightType.Directional && light.isActiveAndEnabled && light.intensity > 0)
            .OrderByDescending(light => light.intensity).FirstOrDefault();
        if (!ManagementCheck(sun != null, "Daylight is active in the actual game")) yield break;
        Vector3 towardSun = -sun.transform.forward;
        bool slate = shot == FinishShot.Slate;
        bool oak = shot == FinishShot.Oak;
        bool lime = shot == FinishShot.Lime;
        Vector3 eye = Vector3.zero, focus = Vector3.zero;
        float bestScore = float.NegativeInfinity;
        int bestWall = 0, bestFloor = 0;
        foreach (var wall in walls)
        {
            Vector2 tangent = (wall.axisEnd - wall.axisStart).normalized;
            Vector3 along = new Vector3(tangent.x, 0, tangent.y);
            Vector3 inward = new Vector3(-tangent.y, 0, tangent.x);
            float incidence = Vector3.Dot(inward, towardSun);
            if (incidence <= .12f) continue;
            for (float distance = 1.15f; distance < wall.Length - 1.15f; distance += .22f)
            {
                if (openings.Any(opening => opening.hostWallId == wall.wallId &&
                    Mathf.Abs(opening.axisPosition01 * wall.Length - distance) < opening.width * .5f + .70f))
                    continue;

                Vector2 axis = wall.axisStart + tangent * distance;
                Vector3 wallBase = new Vector3(axis.x, wall.baseElevation, axis.y) + inward * (wall.thickness * .5f);
                Vector3 spread = new Vector3(Mathf.Abs(along.x), 0, Mathf.Abs(along.z)) * 1.64f +
                    new Vector3(Mathf.Abs(inward.x), 0, Mathf.Abs(inward.z)) * 1.85f + Vector3.up * 1.05f;
                var clearArea = new Bounds(wallBase + inward * .925f + Vector3.up * .52f, spread);
                if (furniture.Any(bounds => bounds.Intersects(clearArea))) continue;

                int litWall = 0, litFloor = 0;
                foreach (float offset in new[] { -.60f, 0f, .60f })
                {
                    Vector3 middle = wallBase + along * offset;
                    foreach (float heightAlongWall in new[] { .04f, .26f, .53f })
                        if (Sunlit(middle + inward * .022f + Vector3.up * heightAlongWall)) litWall++;
                    foreach (float depth in new[] { .06f, .42f, .90f })
                        if (Sunlit(middle + inward * depth + Vector3.up * .024f)) litFloor++;
                }
                float alignment = slate || oak || lime ? Mathf.Abs(tangent.x) * 5 : 0f;
                float score = Mathf.Min(litWall, litFloor) * 25 + litWall + litFloor + incidence + alignment;
                if (score <= bestScore) continue;
                bestScore = score;
                bestWall = litWall;
                bestFloor = litFloor;
                focus = wallBase + Vector3.up * (oak ? .244f : lime ? .092f : slate ? .133f : .062f);
                eye = oak ? wallBase + Vector3.up * .40f + inward * 1.32f
                    : lime ? wallBase + Vector3.up * .49f + inward * 1.32f - along * .58f
                    : slate ? wallBase + Vector3.up * .42f + inward * 1.34f
                    : wallBase + Vector3.up * .60f + inward * 1.66f - along * .028f;
            }
        }
        if (!ManagementCheck(eye != focus && bestWall >= 8 && bestFloor >= 8,
            $"Direct game sun reaches {bestWall}/9 wall and {bestFloor}/9 floor samples in the close-up"))
            yield break;

        bool Sunlit(Vector3 sample) => !Physics.Raycast(sample, towardSun, 120f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        yield return new WaitForEndOfFrame();
        int width = slate || oak || lime ? 1792 : 1728;
        int height = slate || oak || lime ? 1344 : 1296;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var detail = new GameObject("Camera_ReferenceFinishes").AddComponent<Camera>();
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            detail.CopyFrom(source);
            detail.enabled = false;
            detail.targetTexture = target;
            detail.rect = new Rect(0, 0, 1, 1);
            detail.aspect = width / (float)height;
            detail.orthographic = false;
            detail.nearClipPlane = .05f;
            detail.fieldOfView = slate || oak || lime ? 49f : 36f;
            detail.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            var sourceSettings = source.GetUniversalAdditionalCameraData();
            var detailSettings = detail.GetUniversalAdditionalCameraData();
            detailSettings.renderPostProcessing = sourceSettings.renderPostProcessing;
            detailSettings.renderShadows = sourceSettings.renderShadows;
            detailSettings.volumeLayerMask = sourceSettings.volumeLayerMask;
            detail.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            string filename = shot switch
            {
                FinishShot.Oak => "02-zoom-roble-y-acanalado-al-sol.png",
                FinishShot.Lime => "02-zoom-cal-blanca-y-caliza-al-sol.png",
                FinishShot.Slate => "02-zoom-marfil-y-pizarra-al-sol.png",
                FinishShot.Sage => "02-zoom-salvia-y-barro-al-sol.png",
                _ => "02-zoom-ladrillo-y-hormigon.png"
            };
            File.WriteAllBytes(Path.Combine(output, filename), pixels.EncodeToPNG());
            report.frames.Add(filename);
        }
        finally
        {
            detail.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
            Destroy(detail.gameObject);
        }
    }
}
