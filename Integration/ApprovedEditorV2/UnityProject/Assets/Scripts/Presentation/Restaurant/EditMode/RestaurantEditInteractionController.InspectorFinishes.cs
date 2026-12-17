using BistroBuilder.FurnitureFinishes;
using UnityEngine;

public sealed partial class RestaurantEditInteractionController
{
    private FurnitureFinishConfiguration inspectorFinish;
    public FurnitureFinishConfiguration GetInspectorFinish(RestaurantPlaceableItemDefinition item, RestaurantPlaceableObject instance = null)
    {
        var target = ResolveInspectorInstance(item, instance);
        return target != null ? BistroBuilderFurnitureFinishEditing.Read(target) :
            inspectorDefinition == item && inspectorFinish != null ? inspectorFinish.Clone() : FurnitureFinishConfiguration.Default(item?.FinishProfile);
    }
    public bool TrySetInspectorFinish(RestaurantPlaceableItemDefinition item, RestaurantPlaceableObject instance, FurnitureFinishConfiguration state)
    {
        if (item?.HasFixedOriginalAppearance == true)
            return InspectorRejected("Este artículo conserva su acabado original.");
        if (item == null || state == null || !state.Validate(item.FinishProfile, out string error))
            return InspectorRejected("Acabado incompatible con este mueble.");
        state = state.Normalized(item.FinishProfile);
        var target = ResolveInspectorInstance(item, instance);
        if (target == null)
        {
            if (HasActivePlacement) return InspectorRejected("Termina la colocación activa antes de configurar otro artículo.");
            PrepareInspectorDefinition(item); inspectorFinish = state.Clone();
            return InspectorAccepted("Acabado preparado para la colocación.");
        }
        bool provisional = creationService != null && creationService.ActiveProvisionalPlaceable == target;
        if (!provisional && (selectedMember != target.GetComponent<RestaurantAreaMember>() ||
            FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>()?.SelectionCount != 1))
            return InspectorRejected("Selecciona un único mueble para cambiar su acabado.");
        return BistroBuilderFurnitureFinishEditing.TryApply(target, state, !provisional, out error)
            ? InspectorAccepted(provisional ? "Acabado provisional. Coloca el mueble para confirmar." : "Acabado aplicado.") : InspectorRejected(error);
    }
}
