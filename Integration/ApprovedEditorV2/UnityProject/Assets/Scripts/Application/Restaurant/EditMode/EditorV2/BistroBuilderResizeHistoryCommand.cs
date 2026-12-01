using UnityEngine;

/// <summary>One atomic resize includes its table and existing chairs. Destination
/// SCALE is applied before BBSIS evaluates it; rejection restores every participant.</summary>
public sealed class BistroBuilderResizeHistoryCommand : IRestaurantEditHistoryCommand
{
    private readonly RestaurantAreaMember member;
    private readonly RestaurantPlacementStateSnapshot before, after;
    private readonly BistroBuilderResizeParticipant[] seats;
    private readonly RestaurantPlacementValidationService validation;
    public RestaurantPlaceableObject Placeable { get; }
    public long PaidCents { get; }
    public RestaurantEditHistoryCommandType CommandType => RestaurantEditHistoryCommandType.Move;
    public string Description => "Redimensionar " + (Placeable != null ? Placeable.DisplayName : "mesa");
    public Object PrimaryTarget => member;
    public bool IsValid
    {
        get
        {
            if (Placeable == null || member == null || !member.gameObject.activeInHierarchy) return false;
            foreach (var seat in seats) if (seat.Member == null || !seat.Member.gameObject.activeInHierarchy) return false;
            return true;
        }
    }
    public BistroBuilderResizeHistoryCommand(RestaurantPlaceableObject placeable,
        RestaurantPlacementCommittedChange change, RestaurantPlacementValidationService validator, long paidCents,
        BistroBuilderResizeParticipant[] participants = null)
    {
        Placeable = placeable; PaidCents = paidCents; member = change.Member;
        before = change.Before; after = change.After; validation = validator;
        seats = participants ?? System.Array.Empty<BistroBuilderResizeParticipant>();
    }
    public bool TryUndo(out RestaurantEditHistoryCommandResult result) => Apply(false, out result);
    public bool TryRedo(out RestaurantEditHistoryCommandResult result) => Apply(true, out result);
    public void ReleaseResources() { }
    private bool Apply(bool redo, out RestaurantEditHistoryCommandResult result)
    {
        if (!IsValid || validation == null)
        {
            result = RestaurantEditHistoryCommandResult.Failure(RestaurantEditHistoryCommandFailureReason.TargetUnavailable,
                member, member, default, "La mesa o una de sus sillas no está disponible."); return false;
        }
        var current = RestaurantPlacementStateSnapshot.Capture(member);
        var chairStates = new RestaurantPlacementStateSnapshot[seats.Length];
        for (int i = 0; i < seats.Length; i++) chairStates[i] = RestaurantPlacementStateSnapshot.Capture(seats[i].Member);
        (redo ? after : before).Restore(member);
        for (int i = 0; i < seats.Length; i++) (redo ? seats[i].After : seats[i].Before).Restore(seats[i].Member);
        var topology = Object.FindFirstObjectByType<RestaurantSeatingTopologyService>(); topology?.RebuildImmediately();
        var evaluated = validation.ValidatePlacement(member, member.transform.position, member.transform.rotation);
        bool valid = evaluated.IsValid;
        foreach (var seat in seats)
            if (valid) { evaluated = validation.ValidatePlacement(seat.Member, seat.Member.transform.position, seat.Member.transform.rotation); valid = evaluated.IsValid; }
        if (!valid)
        {
            current.Restore(member);
            for (int i = 0; i < seats.Length; i++) chairStates[i].Restore(seats[i].Member);
            topology?.RebuildImmediately();
            result = RestaurantEditHistoryCommandResult.Failure(RestaurantEditHistoryCommandFailureReason.DestinationInvalid,
                member, member, evaluated, "La mesa o sus sillas no caben en el destino."); return false;
        }
        result = RestaurantEditHistoryCommandResult.Success(member, member, redo ? "Redimensionado rehecho." : "Redimensionado deshecho."); return true;
    }
}
