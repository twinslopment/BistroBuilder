using System.Collections;
using System.Linq;
using System.IO;
using BistroBuilder.ConstructionAuthoring;
using BistroBuilder.CameraSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckPerimeterJoinsFromIvory()
    {
        report.phase = "Attaching a wall and room to the actual restaurant perimeter";
        if (!PressInterface("EditWalls")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var tool = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        var runtime = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
        if (!ManagementCheck(tool != null && runtime?.Session?.PremisesBoundaryWalls.Count == 4,
            "Construir uses the real four walls of the restaurant")) yield break;

        var session = runtime.Session;
        var camera = tool.InteractionCamera;
        var furniture = FindFirstObjectByType<RestaurantPlaceableRegistry>().RegisteredPlaceables
            .Where(item => item != null)
            .SelectMany(item => item.GetComponentsInChildren<Renderer>())
            .Where(renderer => renderer.enabled)
            .Select(renderer => renderer.bounds).ToArray();

        BistroBuilderWallRecord facade = null;
        Vector2 inner = default, near = default, far = default, wallStart = default, wallTarget = default;
        foreach (var side in session.PremisesBoundaryWalls)
        {
            Vector2 tangent = (side.axisEnd - side.axisStart).normalized;
            Vector2 inward = new Vector2(-tangent.y, tangent.x);
            for (float along = 1.5f; along + 7f < side.Length; along += .5f)
            {
                Vector2 a = side.axisStart + tangent * along;
                Vector2 b = a + tangent * 3f + inward * 2.75f;
                Vector2 join = a + tangent * 5.5f;
                var openingSpans = session.PremisesBoundaryOpenings.Where(opening => opening.hostWallId == side.wallId);
                if (openingSpans.Any(opening => new[] { along, along + 3f, along + 5.5f }
                    .Any(distance => Mathf.Abs(distance - opening.axisPosition01 * side.Length) < opening.width * .5f + .3f)))
                    continue;
                if (!Available(a + inward * .15f, b) ||
                    !Available(join + inward * .15f, join + inward * 2.5f)) continue;
                facade = side;
                inner = inward;
                near = a + inward * .15f;
                far = b;
                wallStart = join + inward * 2.5f;
                wallTarget = join + inward * .15f;
                break;
            }
            if (facade != null) break;
        }
        if (!ManagementCheck(facade != null, "A visible solid stretch of the facade can be reached with the mouse")) yield break;

        var originalIds = session.Draft.walls.Select(wall => wall.wallId).ToHashSet();
        var originalShell = GameObject.Find("Wall_" + facade.wallId.Value).GetComponent<MeshFilter>().sharedMesh.vertices;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            if (!PressInterface("Tool_wall-interior")) yield break;
            yield return Drag(wallStart, wallTarget);
            yield return WaitForConstruction();
            var single = session.Draft.walls.FirstOrDefault(wall => !originalIds.Contains(wall.wallId));
            if (!ManagementCheck(single != null && session.Draft.walls.Count == originalIds.Count + 1 &&
                Mathf.Abs(Distance(single.axisEnd)) < .001f && Flush(single, DraftMesh(single)) &&
                HasStructuralCurve(single, DraftMesh(single)),
                "A wall drawn towards the facade has a curved structural return in its draft mesh")) yield break;
            var finishes = BistroBuilderSurfaceLibrary.Load();
            var sage = finishes.Find("finish.wall.sage_panels");
            if (!ManagementCheck(FinishMeetsFacade(single, "wall", sage.material, .004f),
                "Both faces of the draft partition inherit the sage finish and its floor-relative texture phase")) yield break;
            yield return Capture("pared-unida-perimetro.png");
            if (finished || !PressInterface("Tool_room")) yield break;
            yield return Drag(near, far);
            if (!ManagementCheck(tool.IsRoomPurposePending, "A room uses the normal confirmation dialog")) yield break;
            yield return WaitForControl("RoomPurposeKeep");
            if (!PressInterface("RoomPurposeKeep")) yield break;

            if (!ManagementCheck(tool.ConstructionEffects.DemoPoses.Count == 3,
                "The construction effect raises the three new walls and skips the shared facade")) yield break;
            yield return WaitForConstruction();
            var roomWalls = session.Draft.walls.Where(wall =>
                wall.wallId != single.wallId && !originalIds.Contains(wall.wallId)).ToArray();
            var branches = roomWalls.Where(wall => Mathf.Abs(Distance(wall.axisStart)) < .001f ||
                Mathf.Abs(Distance(wall.axisEnd)) < .001f).ToArray();
            if (!ManagementCheck(roomWalls.Length == 3 && branches.Length == 2 &&
                branches.All(wall => Flush(wall, DraftMesh(wall)) && HasStructuralCurve(wall, DraftMesh(wall))) &&
                session.RoomProjections.Any(room => room.area > 6 && room.area < 10),
                "A room reuses the facade and both perpendicular walls meet it flush")) yield break;
            if (!ManagementCheck(branches.All(wall => FinishMeetsFacade(wall, "wall", sage.material, .004f)),
                "Both wall returns of the attached room inherit the facade coating")) yield break;
            var closure = roomWalls.SingleOrDefault(wall => !branches.Contains(wall));
            if (!ManagementCheck(closure != null && HasInheritedFinish(closure, "wall", sage.material),
                "The connected wall opposite the facade inherits the same cladding")) yield break;
            yield return Capture("habitacion-unida-perimetro.png");
            if (finished) yield break;

            if (!ManagementCheck(tool.TryUndo(out _) && session.Draft.walls.Count == originalIds.Count + 1 &&
                tool.TryRedo(out _) && branches.All(wall => Flush(wall, DraftMesh(wall))),
                "Undo and Redo remove and restore the attached room with the same joints")) yield break;

            tool.SetMode(BistroBuilderConstructionRuntimeMode.Select);
            yield return CaptureJoint("zoom-estructura-sin-acabados.png", single, bare: true);
            if (finished) yield break;

            var oak = finishes.Find("finish.skirting.oak");
            if (!ManagementCheck(tool.TryPreviewWorkshopSurface("skirting", oak.id, out string finishError) &&
                FinishMeetsFacade(single, "skirting", oak.material, .008f),
                "A perimeter skirting sample previews on the facade and attached tabique: " + finishError)) yield break;
            if (!ManagementCheck(tool.TryApplyWorkshopSurface("skirting", oak.id, out finishError) &&
                FinishMeetsFacade(single, "skirting", oak.material, .008f),
                "The draft inherits the chosen oak skirting: " + finishError)) yield break;
            var lime = finishes.Find("finish.wall.limewash");
            var graphite = finishes.Find("finish.skirting.graphite");
            if (!ManagementCheck(tool.TryApplyWorkshopSurface("wall", lime.id, out finishError) &&
                tool.TryApplyWorkshopSurface("skirting", graphite.id, out finishError) &&
                FinishMeetsFacade(single, "wall", lime.material, .004f) &&
                FinishMeetsFacade(single, "skirting", graphite.material, .008f) &&
                HasStructuralCurve(single, DraftMesh(single)),
                "A second pair of finishes follows the same structural curve: " + finishError)) yield break;
            yield return CaptureLiveJoint(single);
            if (finished) yield break;
            yield return CaptureJoint("zoom-cal-y-grafito.png", single);
            if (finished) yield break;
            if (!ManagementCheck(tool.TryApplyWorkshopSurface("wall", sage.id, out finishError) &&
                tool.TryApplyWorkshopSurface("skirting", oak.id, out finishError),
                "Reapplying the original finishes leaves the structural curve in place: " + finishError)) yield break;
            var attached = new[] { single }.Concat(branches).ToArray();
            var draftVertices = attached.ToDictionary(wall => wall.wallId, wall => DraftMesh(wall).vertices);
            yield return WaitForControl("ApplyDraft");
            if (!PressInterface("ApplyDraft")) yield break;
            yield return new WaitForSecondsRealtime(.45f);
            var store = FindFirstObjectByType<BistroBuilderEditDocumentRuntimeService>();
            if (!ManagementCheck(store.GetCommittedSnapshot().walls.Count == originalIds.Count + 4 &&
                attached.All(wall => CommittedMesh(wall)?.vertices.SequenceEqual(draftVertices[wall.wallId]) == true) &&
                CommittedMesh(facade)?.vertices.SequenceEqual(originalShell) == true,
                "Apply publishes the same meshes and keeps the facade mesh and its openings intact")) yield break;
            if (!ManagementCheck(attached.All(wall =>
                FinishMeetsFacade(wall, "wall", sage.material, .004f) &&
                FinishMeetsFacade(wall, "skirting", oak.material, .008f)),
                "Applied partitions keep the continuous wall finish and skirting")) yield break;
            if (!ManagementCheck(HasInheritedFinish(closure, "wall", sage.material) &&
                HasInheritedFinish(closure, "skirting", oak.material),
                "The applied room keeps the same cladding and skirting on its connected closing wall")) yield break;
            yield return Capture("uniones-aplicadas.png");
            if (finished) yield break;
            yield return CaptureJoint("zoom-revestimiento-y-zocalo.png", single);
            if (finished) yield break;

            var editMode = FindFirstObjectByType<RestaurantEditModeService>();
            if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var exitReason),
                "The applied construction exits the editor: " + exitReason)) yield break;
            var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
            const int slot = 944;
            if (!ManagementCheck(saves.TrySaveSlot(slot, "Uniones al perímetro", out string error),
                "SaveGame accepts the attached room and wall: " + error)) yield break;
            while (saves.IsBusy) yield return null;
            if (!ManagementCheck(saves.LastResult?.Succeeded == true, "The construction save completes")) yield break;
            if (editMode.IsEditModeActive && !ManagementCheck(editMode.TryExitEditMode(false, out var resumeReason),
                "The resumed editor closes before Load: " + resumeReason)) yield break;
            if (!ManagementCheck(saves.TryLoadSlot(slot, out error), "The game reloads the construction: " + error)) yield break;
            while (saves.IsBusy) yield return null;
            if (!ManagementCheck(saves.LastResult?.Succeeded == true &&
                HasInheritedFinish(closure, "wall", sage.material) && HasInheritedFinish(closure, "skirting", oak.material) &&
                attached.All(wall => CommittedMesh(wall)?.vertices.SequenceEqual(draftVertices[wall.wallId]) == true &&
                    HasStructuralCurve(wall, CommittedMesh(wall)) &&
                    FinishMeetsFacade(wall, "wall", sage.material, .004f) &&
                    FinishMeetsFacade(wall, "skirting", oak.material, .008f)),
                "Reload restores the facade joints and both inherited materials")) yield break;
        }
        finally { InputSystem.RemoveDevice(mouse); }

        bool Available(Vector2 a, Vector2 b)
        {
            Vector2 min = Vector2.Min(a, b) - Vector2.one * .21f;
            Vector2 max = Vector2.Max(a, b) + Vector2.one * .21f;
            var area = new Bounds();
            area.SetMinMax(new Vector3(min.x, 0, min.y), new Vector3(max.x, 2.5f, max.y));
            return !furniture.Any(bounds => bounds.Intersects(area)) &&
                new[] { a, b }.All(point => camera.pixelRect.Contains(ScreenPoint(point)) &&
                    !BistroBuilderRuntimePointerUiGuard.IsPointerBlocked(ScreenPoint(point)));
        }

        float Distance(Vector2 point) => Vector2.Dot(point - facade.axisStart, inner);

        bool Flush(BistroBuilderWallRecord wall, Mesh mesh)
        {
            if (mesh == null) return false;
            Vector2 axis = (wall.axisEnd - wall.axisStart).normalized;
            Vector2 side = new Vector2(-axis.y, axis.x);
            float nearest = mesh.vertices.Min(point => Distance(wall.axisStart + axis * point.x + side * point.z));
            return Mathf.Abs(nearest - facade.thickness * .5f) < .001f;
        }

        bool HasStructuralCurve(BistroBuilderWallRecord wall, Mesh mesh) => mesh != null &&
            mesh.vertices.Any(point => Mathf.Abs(point.z) > wall.thickness * .5f + .07f) &&
            mesh.normals.Any(normal => Mathf.Abs(normal.y) < .001f &&
                Mathf.Abs(normal.x) > .3f && Mathf.Abs(normal.z) > .3f);

        bool HasInheritedFinish(BistroBuilderWallRecord wall, string role, Material material)
        {
            string name = "SurfaceFinish_" + role + "_finish_premises" +
                BistroBuilderPerimeterFinishProjection.WallSuffix(wall.wallId);
            return FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Any(renderer =>
                renderer.enabled && renderer.name == name && renderer.sharedMaterial == material &&
                renderer.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount > 0);
        }

        bool FinishMeetsFacade(BistroBuilderWallRecord wall, string role, Material material, float coat)
        {
            string name = "SurfaceFinish_" + role + "_finish_premises" +
                BistroBuilderPerimeterFinishProjection.WallSuffix(wall.wallId);
            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var projected = renderers.FirstOrDefault(renderer => renderer.enabled &&
                renderer.name == name && renderer.sharedMaterial == material);
            var mesh = projected?.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return false;

            var vertices = mesh.vertices;
            var uv = mesh.uv;
            int samples = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 world = projected.transform.TransformPoint(vertices[i]);
                if (Mathf.Abs(Distance(new Vector2(world.x, world.z)) - facade.thickness * .5f - coat) > .001f ||
                    world.y < facade.baseElevation + .025f) continue;
                if (role == "skirting" && world.y > facade.baseElevation + .141f) return false;
                if (Mathf.Abs(uv[i].y - (world.y - facade.baseElevation)) < .001f) samples++;
            }
            return samples >= 4;
        }

        IEnumerator CaptureLiveJoint(BistroBuilderWallRecord wall)
        {
            var controller = FindFirstObjectByType<BistroBuilderProfessionalCameraController>();
            var pipeline = UniversalRenderPipeline.asset;
            if (!ManagementCheck(controller != null && controller.ControlledCamera == camera &&
                camera == Camera.main && camera.targetTexture == null && camera.allowMSAA &&
                pipeline != null && pipeline.msaaSampleCount > 1,
                "The playable camera draws the wall directly to the screen with geometry anti-aliasing")) yield break;

            var original = controller.TargetState;
            var data = camera.GetUniversalAdditionalCameraData();
            var aa = data.antialiasing;
            int samples = pipeline.msaaSampleCount;
            Vector2 join = Mathf.Abs(Distance(wall.axisStart)) < .001f ? wall.axisStart : wall.axisEnd;
            Vector2 tangent = (facade.axisEnd - facade.axisStart).normalized;
            Vector3 intoRoom = new Vector3(inner.x, 0, inner.y);
            Vector3 alongWall = new Vector3(tangent.x, 0, tangent.y);
            Vector3 focus = new Vector3(join.x, facade.baseElevation + 1.17f, join.y) + intoRoom * .62f + alongWall * .36f;
            Vector3 view = -intoRoom * 3.35f - alongWall * 2.55f;
            float yaw = Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg;
            try
            {
                controller.SetTargetState(new BistroBuilderCameraNavigationState(focus, yaw, 28f, 4.3f), true);
                for (int i = 0; i < 10; i++) yield return null;
                yield return Capture("muro-en-juego.png");
                if (finished) yield break;

                pipeline.msaaSampleCount = 1;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                for (int i = 0; i < 10; i++) yield return null;
                yield return Capture("muro-en-juego-smaa.png");
            }
            finally
            {
                pipeline.msaaSampleCount = samples;
                data.antialiasing = aa;
                controller.SetTargetState(original, true);
            }
        }

        IEnumerator CaptureJoint(string name, BistroBuilderWallRecord wall, bool bare = false)
        {
            yield return new WaitForEndOfFrame();
            const int width = 1920, height = 1080;
            var shot = new GameObject("Perimeter close-up").AddComponent<Camera>();
            var finishes = bare ? FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(renderer => renderer.enabled && renderer.name.StartsWith("SurfaceFinish_", System.StringComparison.Ordinal)).ToArray()
                : System.Array.Empty<MeshRenderer>();
            try
            {
                foreach (var renderer in finishes) renderer.enabled = false;
                shot.CopyFrom(camera);
                shot.enabled = false;
                shot.rect = new Rect(0f, 0f, 1f, 1f);
                shot.aspect = width / (float)height;
                shot.orthographic = false;
                shot.fieldOfView = 38f;
                Vector2 end = Mathf.Abs(Distance(wall.axisStart)) < .001f ? wall.axisStart : wall.axisEnd;
                Vector2 tangent = (facade.axisEnd - facade.axisStart).normalized;
                Vector3 toInterior = new Vector3(inner.x, 0, inner.y);
                Vector3 alongWall = new Vector3(tangent.x, 0, tangent.y);
                Vector3 focus = new Vector3(end.x, facade.baseElevation + 1.17f, end.y) +
                    toInterior * .62f + alongWall * .26f;
                Vector3 eye = focus + toInterior * 3.35f + alongWall * 2.55f + Vector3.up * 1.05f;
                shot.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                SaveDetailedCloseUp(shot, camera, width, height, name);
            }
            finally
            {
                foreach (var renderer in finishes) renderer.enabled = true;
                Destroy(shot.gameObject);
            }
            yield return null;
        }

        Mesh DraftMesh(BistroBuilderWallRecord wall) =>
            GameObject.Find("DraftWall3D_" + wall.wallId.Value)?.GetComponent<MeshFilter>()?.sharedMesh;

        Mesh CommittedMesh(BistroBuilderWallRecord wall) =>
            GameObject.Find("Wall_" + wall.wallId.Value)?.GetComponent<MeshFilter>()?.sharedMesh;

        Vector2 ScreenPoint(Vector2 point) => camera.WorldToScreenPoint(new Vector3(point.x, 0, point.y));

        IEnumerator Drag(Vector2 start, Vector2 end)
        {
            mouse.MakeCurrent();
            Vector2 a = ScreenPoint(start), b = ScreenPoint(end);
            Queue(a, false);
            yield return null;
            Queue(a, true);
            yield return null;
            for (int step = 1; step <= 8; step++)
            {
                Queue(Vector2.Lerp(a, b, step / 8f), true);
                yield return null;
            }
            Queue(b, false);
            yield return null;
        }

        void Queue(Vector2 point, bool down) => InputSystem.QueueStateEvent(mouse,
            new MouseState { position = point, buttons = (ushort)(down ? 1 : 0) });

        IEnumerator WaitForControl(string name)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < deadline && FindButton(name)?.IsInteractable() != true)
                yield return null;
        }

        IEnumerator WaitForConstruction()
        {
            while (tool.ConstructionEffects.IsPlaying) yield return null;
            yield return new WaitForSecondsRealtime(.22f);
        }
    }
}
