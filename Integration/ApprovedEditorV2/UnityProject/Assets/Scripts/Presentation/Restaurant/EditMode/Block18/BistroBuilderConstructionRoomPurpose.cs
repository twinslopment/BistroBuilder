using System;
using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public sealed partial class BistroBuilderConstructionAuthoringRuntimeTool
{
    private delegate bool ApplyEnclosure(IReadOnlyList<BistroBuilderFunctionalZoneRecord> zones, out string error);

    private sealed class Enclosure
    {
        public BistroBuilderEditSession Session;
        public long Revision;
        public List<BistroBuilderEnclosedFaceCandidate> Rooms;
        public ApplyEnclosure Apply;
        public string DefaultZone;
        public readonly List<BistroBuilderFunctionalZoneRecord> Zones = new List<BistroBuilderFunctionalZoneRecord>();
        public int Current;
    }

    private Enclosure enclosure;
    public bool IsRoomPurposePending => enclosure != null;
    public int RoomPurposeIndex => enclosure == null ? 0 : enclosure.Current + 1;
    public int RoomPurposeCount => enclosure == null ? 0 : enclosure.Rooms.Count;
    public float PendingRoomArea => enclosure == null ? 0 : enclosure.Rooms[enclosure.Current].area;
    public string DefaultRoomPurposeLabel => enclosure == null ? string.Empty : BistroBuilderRoomUses.Label(enclosure.DefaultZone);

    private bool AskRoomPurpose(BistroBuilderAtomicEditCommand trial, string defaultZone, ApplyEnclosure apply)
    {
        if (mode != BistroBuilderConstructionRuntimeMode.Room && mode != BistroBuilderConstructionRuntimeMode.WallModule &&
            mode != BistroBuilderConstructionRuntimeMode.Wall) return false;
        if (FindFirstObjectByType<RestaurantArchitectureCatalogPanel>() == null) return false;
        var session = coordinator.Session;
        var rooms = session.PreviewEnclosedRooms(trial);
        if (rooms.Count == 0) return false;
        enclosure = new Enclosure
        {
            Session = session,
            Revision = session.DraftRevision,
            Rooms = rooms,
            DefaultZone = defaultZone,
            Apply = apply
        };
        constructionPointerDown = false;
        ShowPendingRoomBounds();
        return true;
    }

    private void ShowPendingRoomBounds()
    {
        var boundary = enclosure.Rooms[enclosure.Current].boundary;
        ClearPreviewLines();
        HideSnapMarker();
        EnsurePreviewLineCount(boundary.Count);
        for (int i = 0; i < boundary.Count; i++)
            SetLine(previewLines[i], boundary[i], boundary[(i + 1) % boundary.Count], SelectionColor, .04f);
    }

    public void CancelRoomPurpose() => CancelGesture("Trazado cancelado.");

    public bool TryChooseRoomPurpose(string zoneId, out string error)
    {
        error = string.Empty;
        var pending = enclosure;
        if (pending == null) { error = "No hay una habitación pendiente."; return false; }
        if (coordinator.Session != pending.Session || pending.Session.DraftRevision != pending.Revision)
        {
            CancelRoomPurpose();
            error = "El trazado ha cambiado. Vuelve a cerrar la habitación.";
            return false;
        }
        zoneId = string.IsNullOrEmpty(zoneId) ? pending.DefaultZone : zoneId;
        var boundary = pending.Rooms[pending.Current].boundary;
        BistroBuilderFunctionalZoneRecord zone = null;
        if (!string.IsNullOrEmpty(zoneId))
        {
            if (!definitions.ContainsZone(zoneId)) { error = "El tipo de espacio no está disponible."; return false; }
            if (!BistroBuilderRoomUses.CheckMinimum(zoneId, boundary, out error) ||
                !CheckCurrentFurniture(zoneId, boundary, out error)) return false;
            zone = new BistroBuilderFunctionalZoneRecord
            {
                zoneId = BistroBuilderEditId.NewId(), zoneDefinitionId = zoneId, bindToRoom = true
            };
            zone.explicitRegion.AddRange(boundary);
            pending.Zones.Add(zone);
        }
        if (pending.Current + 1 < pending.Rooms.Count)
        {
            pending.Current++;
            ShowPendingRoomBounds();
            return true;
        }
        if (!pending.Apply(pending.Zones, out error))
        {
            if (zone != null) pending.Zones.Remove(zone);
            return false;
        }
        enclosure = null;
        return true;
    }

    private bool CheckCurrentFurniture(string zoneId, IReadOnlyList<Vector2> boundary, out string error)
    {
        var use = BistroBuilderRoomUses.FromZone(zoneId);
        error = string.Empty;
        if (!BistroBuilderRoomUses.IsSpecialized(use)) return true;
        foreach (var item in FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None))
        {
            if (item.gameObject.scene != gameObject.scene || !item.isActiveAndEnabled || item.ItemDefinition == null) continue;
            item.TryGetComponent(out RestaurantPlacementFootprint footprint);
            var pose = footprint == null ? (RestaurantPlacementShape?)null : footprint.BuildCurrentShape();
            if (!BistroBuilderRoomUses.Overlaps(boundary, item.transform.position, pose, out bool contained)) continue;
            if (contained && (item.ItemDefinition.AllowedRoomUses & use) != 0) continue;
            error = "Reubica o vende «" + item.ItemDefinition.DisplayName + "» antes de asignar " +
                BistroBuilderRoomUses.Label(zoneId) + " a este espacio.";
            return false;
        }
        return true;
    }

    public string WorkshopRoomZone(BistroBuilderEditId id)
    {
        if (!id.IsValid || coordinator == null || !coordinator.HasSession) return string.Empty;
        var session = coordinator.Session;
        foreach (var room in session.RoomProjections)
            if (room.room.roomId == id)
                return BistroBuilderRoomUses.ZoneForRoom(session.Draft, room)?.zoneDefinitionId ?? string.Empty;
        return string.Empty;
    }
}
