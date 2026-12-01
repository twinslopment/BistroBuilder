using System.Collections.Generic;
using UnityEngine;

public sealed partial class BistroBuilderEditorV2ResizeService
{
    private sealed class SurplusChair
    {
        public RestaurantSeat Seat;
        public Vector3 Position;
        public Quaternion Rotation;
    }
    private readonly List<SurplusChair> pendingChairs = new List<SurplusChair>();
    private readonly List<RestaurantSeat> pendingSeats = new List<RestaurantSeat>();
    private RestaurantPlaceableObject pendingTable;
    private Vector3 pendingTablePosition, pendingTableDimensions;
    private Quaternion pendingTableRotation;
    public bool SurplusNoticeVisible { get; private set; }
    public int RequestedCapacity { get; private set; }
    public IReadOnlyList<RestaurantSeat> HighlightedSeats => IsActive && linkedSeats != null
        ? linkedSeats.SurplusSeats : pendingSeats;
    public string SurplusNoticeText => "Para reducir esta mesa a " + RequestedCapacity +
        " plazas, debes reubicar o vender " + pendingSeats.Count +
        (pendingSeats.Count == 1 ? " silla resaltada." : " sillas resaltadas.");

    private void ShowSurplusNotice(RestaurantPlaceableObject table, List<RestaurantSeat> affected, int capacity)
    {
        ClearSurplusNotice(); pendingTable = table; RequestedCapacity = capacity;
        pendingTablePosition = table.transform.position; pendingTableRotation = table.transform.rotation;
        pendingTableDimensions = Dimensions(table);
        foreach (var seat in affected)
        {
            if (seat == null) continue;
            pendingChairs.Add(new SurplusChair { Seat = seat, Position = seat.transform.position, Rotation = seat.transform.rotation });
            pendingSeats.Add(seat);
        }
        SurplusNoticeVisible = pendingSeats.Count > 0;
        Message = SurplusNoticeText; feedbackUntil = Time.unscaledTime + 5;
    }
    public void DismissSurplusNotice() => SurplusNoticeVisible = false;
    public void ClearSurplusNotice()
    {
        pendingTable = null; pendingChairs.Clear(); pendingSeats.Clear();
        RequestedCapacity = 0; SurplusNoticeVisible = false;
    }
    private void RefreshSurplusNotice()
    {
        if (pendingChairs.Count == 0) return;
        if (pendingTable == null || mode == null || !mode.IsEditModeActive)
        { ClearSurplusNotice(); return; }
        // A placement preview is reversible: only clear guidance once the
        // player's relocation/sale has finished, not when picking a chair up.
        if (placement != null && placement.HasActiveTransaction) return;
        if (Vector3.Distance(pendingTable.transform.position, pendingTablePosition) > .001f ||
            Quaternion.Angle(pendingTable.transform.rotation, pendingTableRotation) > .1f ||
            (Dimensions(pendingTable) - pendingTableDimensions).sqrMagnitude > .001f)
        { ClearSurplusNotice(); return; }
        for (int i = pendingChairs.Count - 1; i >= 0; i--)
        {
            var state = pendingChairs[i];
            if (state.Seat != null && state.Seat.isActiveAndEnabled &&
                Vector3.Distance(state.Seat.transform.position, state.Position) < .015f &&
                Quaternion.Angle(state.Seat.transform.rotation, state.Rotation) < 2) continue;
            pendingSeats.RemoveAt(i); pendingChairs.RemoveAt(i);
        }
        if (pendingChairs.Count == 0) ClearSurplusNotice();
    }
}
