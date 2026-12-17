using BistroBuilder.FurnitureFinishes;
using UnityEngine;

/// <summary>Finish requests stay in Edit/Structure. The existing Placement history
/// orders them globally; the visual binding owns the actual renderer state.</summary>
public static class BistroBuilderFurnitureFinishEditing
{
    public static FurnitureFinishConfiguration Read(RestaurantPlaceableObject target)
    {
        var binding = target != null ? target.GetComponent<FurnitureFinishRuntimeBinding>() : null;
        return binding != null && binding.ConfigurationProfile != null ? binding.CaptureConfiguration()
            : FurnitureFinishConfiguration.Default(target != null ? target.ItemDefinition?.FinishProfile : null);
    }

    public static bool TryApply(RestaurantPlaceableObject target, FurnitureFinishConfiguration state, bool recordHistory, out string error)
    {
        error = "";
        var mode = Object.FindFirstObjectByType<RestaurantEditModeService>();
        var profile = target != null ? target.ItemDefinition?.FinishProfile : null;
        if (target?.ItemDefinition?.HasFixedOriginalAppearance == true)
        { error = "Este artículo conserva su acabado original."; return false; }
        if (target == null || profile == null || mode == null || !mode.IsEditModeActive ||
            !target.TryGetComponent<RestaurantEditableObject>(out var editable) || !editable.EditingEnabled)
        { error = "Selecciona un mueble editable para cambiar su acabado."; return false; }
        var placement = Object.FindFirstObjectByType<RestaurantPlacementTransactionService>();
        var resizing = Object.FindFirstObjectByType<BistroBuilderEditorV2ResizeService>();
        if (recordHistory && (placement != null && placement.HasActiveTransaction || resizing != null && resizing.IsActive))
        { error = "Termina o cancela la operación actual antes de cambiar el acabado."; return false; }
        var binding = target.GetComponent<FurnitureFinishRuntimeBinding>();
        if (binding == null) binding = target.gameObject.AddComponent<FurnitureFinishRuntimeBinding>();
        var before = Read(target);
        if (state == null || !state.Validate(profile, out error)) return false;
        state = state.Normalized(profile);
        if (before.Key == state.Key) return true;
        var history = Object.FindFirstObjectByType<RestaurantPlacementHistoryService>();
        if (recordHistory && history == null) { error = "El historial no está disponible."; return false; }
        if (!binding.ApplyConfiguration(profile, state, out error)) return false;
        if (recordHistory && !history.TryRecordExecutedCommand(new BistroBuilderFurnitureFinishHistoryCommand(target, before, state)))
        { binding.ApplyConfiguration(profile, before, out _); error = "No se pudo registrar el acabado; se ha restaurado el anterior."; return false; }
        return true;
    }
}

public sealed class BistroBuilderFurnitureFinishHistoryCommand : IRestaurantEditHistoryCommand
{
    readonly RestaurantPlaceableObject target;
    readonly FurnitureFinishConfiguration before, after;
    public BistroBuilderFurnitureFinishHistoryCommand(RestaurantPlaceableObject item, FurnitureFinishConfiguration previous, FurnitureFinishConfiguration next)
    { target = item; before = previous.Clone(); after = next.Clone(); }
    public RestaurantEditHistoryCommandType CommandType => RestaurantEditHistoryCommandType.Configure;
    public string Description => "Cambiar acabado de " + (target != null ? target.DisplayName : "mueble");
    public Object PrimaryTarget => target;
    public bool IsValid => target != null && target.gameObject.activeInHierarchy && before.Key != after.Key;
    public void ReleaseResources() { }
    public bool TryUndo(out RestaurantEditHistoryCommandResult result) => Apply(before, out result);
    public bool TryRedo(out RestaurantEditHistoryCommandResult result) => Apply(after, out result);
    bool Apply(FurnitureFinishConfiguration state, out RestaurantEditHistoryCommandResult result)
    {
        var binding = target != null ? target.GetComponent<FurnitureFinishRuntimeBinding>() : null;
        string error = "El mueble no está disponible.";
        var member = target != null ? target.GetComponent<RestaurantAreaMember>() : null;
        if (!IsValid || binding == null || !binding.ApplyConfiguration(target.ItemDefinition.FinishProfile, state, out error))
        { result = RestaurantEditHistoryCommandResult.Failure(RestaurantEditHistoryCommandFailureReason.ApplyFailed, target, member, default, error); return false; }
        result = RestaurantEditHistoryCommandResult.Success(target, member, "Acabado actualizado."); return true;
    }
}
