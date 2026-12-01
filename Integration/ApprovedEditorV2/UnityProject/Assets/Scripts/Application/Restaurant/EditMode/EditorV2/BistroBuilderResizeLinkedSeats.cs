using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Pose-only participation of existing chairs in a table resize.
/// SeatingTopology remains the only authority for calculated associations.</summary>
public sealed class BistroBuilderResizeLinkedSeats
{
    private sealed class SeatState
    {
        public RestaurantSeat Seat;
        public RestaurantAreaMember Member;
        public RestaurantPlacementStateSnapshot Before;
        public RestaurantTableSeatSide Side;
        public int Order;
    }
    private readonly List<SeatState> seats = new List<SeatState>();
    private readonly List<RestaurantTableSeatSlot> slots = new List<RestaurantTableSeatSlot>();
    private readonly List<RestaurantTableSeatSlot> candidates = new List<RestaurantTableSeatSlot>();
    private readonly List<SeatState> sideSeats = new List<SeatState>();
    private readonly RestaurantTableSeatingConfiguration table;
    private readonly RestaurantSeatingTopologyService topology;
    private readonly List<RestaurantSeat> surplus = new List<RestaurantSeat>();
    public IReadOnlyList<RestaurantSeat> SurplusSeats => surplus;
    public int Count => seats.Count;

    public BistroBuilderResizeLinkedSeats(RestaurantPlaceableObject target)
    {
        table = target.GetComponent<RestaurantTableSeatingConfiguration>();
        topology = UnityEngine.Object.FindFirstObjectByType<RestaurantSeatingTopologyService>();
        var registry = UnityEngine.Object.FindFirstObjectByType<RestaurantSeatRegistry>();
        table.WriteCurrentSlots(slots);
        if (registry == null) return;
        foreach (var seat in registry.RegisteredSeats)
        {
            if (seat == null || seat.AssociatedTable != table || !seat.TryGetComponent<RestaurantAreaMember>(out var member)) continue;
            int index = slots.FindIndex(s => s.SlotIndex == seat.AssociatedSlotIndex);
            if (index < 0) continue;
            seats.Add(new SeatState { Seat = seat, Member = member, Before = RestaurantPlacementStateSnapshot.Capture(member),
                Side = slots[index].Side, Order = index });
        }
        seats.Sort((a,b) => a.Order.CompareTo(b.Order));
    }

    public bool TryPreview(out string error)
    {
        error = ""; surplus.Clear();
        table.WriteCurrentSlots(slots);
        foreach (RestaurantTableSeatSide side in Enum.GetValues(typeof(RestaurantTableSeatSide)))
        {
            candidates.Clear(); sideSeats.Clear();
            foreach (var slot in slots) if (slot.Side == side) candidates.Add(slot);
            foreach (var seat in seats) if (seat.Side == side) sideSeats.Add(seat);
            if (sideSeats.Count <= candidates.Count) continue;
            // Keep a balanced sample of the original ordered chairs on each
            // side. All excess sides contribute; never report just the first.
            var retained = new HashSet<int>();
            for (int i = 0; i < candidates.Count; i++)
                retained.Add(Mathf.FloorToInt((i + .5f) * sideSeats.Count / candidates.Count));
            for (int i = 0; i < sideSeats.Count; i++)
                if (!retained.Contains(i)) surplus.Add(sideSeats[i].Seat);
        }
        if (surplus.Count > 0)
        {
            Restore();
            error = "Reubica o vende " + surplus.Count + (surplus.Count == 1 ? " silla resaltada" : " sillas resaltadas") + " para reducir la mesa.";
            return false;
        }
        foreach (RestaurantTableSeatSide side in Enum.GetValues(typeof(RestaurantTableSeatSide)))
        {
            candidates.Clear(); sideSeats.Clear();
            foreach (var slot in slots) if (slot.Side == side) candidates.Add(slot);
            foreach (var seat in seats) if (seat.Side == side) sideSeats.Add(seat);
            for (int i = 0; i < sideSeats.Count; i++)
            {
                var state = sideSeats[i];
                if (state.Seat == null || !state.Seat.isActiveAndEnabled) { error = "Una silla de la mesa ya no está disponible."; return false; }
                bool negative = side == RestaurantTableSeatSide.NegativeZ || side == RestaurantTableSeatSide.NegativeX;
                int index = Mathf.Clamp(Mathf.FloorToInt((i + .5f) * candidates.Count / sideSeats.Count - (negative ? .0001f : 0)), 0, candidates.Count - 1);
                var slot = candidates[index]; state.Before.GetWorldPose(out Vector3 originalPosition, out _);
                var rotation = state.Seat.CalculateRootRotationForFacingDirection(slot.FacingDirection);
                Vector3 association = state.Seat.CalculateAssociationPositionAtPose(originalPosition, rotation);
                Vector3 offset = slot.AssociationPosition - association; offset.y = 0;
                state.Seat.transform.SetPositionAndRotation(originalPosition + offset, rotation);
            }
        }
        Physics.SyncTransforms(); topology?.RebuildImmediately(); return true;
    }

    public bool Validate(RestaurantPlacementValidationService validation, out string error)
    {
        error = "";
        if (validation == null) { error = "La validación espacial no está disponible."; return false; }
        foreach (var state in seats)
        {
            if (state.Member == null || !validation.ValidatePlacement(state.Member, state.Member.transform.position, state.Member.transform.rotation).IsValid)
            { error = "Una silla no tiene espacio suficiente. Ajusta la mesa o despeja su entorno."; return false; }
        }
        return true;
    }

    public void Restore()
    {
        foreach (var state in seats) if (state.Member != null) state.Before.Restore(state.Member);
        topology?.RebuildImmediately();
    }
    public BistroBuilderResizeParticipant[] CaptureCommitted()
    {
        var result = new BistroBuilderResizeParticipant[seats.Count];
        for (int i = 0; i < seats.Count; i++) result[i] = new BistroBuilderResizeParticipant(seats[i].Member, seats[i].Before, RestaurantPlacementStateSnapshot.Capture(seats[i].Member));
        return result;
    }
}

public readonly struct BistroBuilderResizeParticipant
{
    public readonly RestaurantAreaMember Member;
    public readonly RestaurantPlacementStateSnapshot Before, After;
    public BistroBuilderResizeParticipant(RestaurantAreaMember member, RestaurantPlacementStateSnapshot before, RestaurantPlacementStateSnapshot after)
    { Member = member; Before = before; After = after; }
}
