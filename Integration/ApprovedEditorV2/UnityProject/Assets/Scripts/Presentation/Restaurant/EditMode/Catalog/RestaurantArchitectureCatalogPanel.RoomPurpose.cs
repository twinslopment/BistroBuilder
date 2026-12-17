using BistroBuilder.ConstructionAuthoring;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static BistroBuilderWorkshopUI;

public sealed partial class RestaurantArchitectureCatalogPanel
{
    private RectTransform purposeDialog;
    private TMP_Text purposeSummary, purposeError, purposeKeepLabel;

    private void RefreshRoomPurposeDialog()
    {
        bool show = tool != null && tool.IsRoomPurposePending && mode != null && mode.IsEditModeActive;
        if (purposeDialog != null && purposeDialog.gameObject.activeSelf != show)
        {
            purposeError.text = string.Empty;
            purposeDialog.gameObject.SetActive(show);
        }
        if (!show) return;
        if (purposeDialog == null) BuildRoomPurposeDialog();
        if (purposeDialog == null) return;
        purposeSummary.text = "Habitación cerrada · " + tool.PendingRoomArea.ToString("0.##") + " m²";
        if (tool.RoomPurposeCount > 1)
            purposeSummary.text += " · " + tool.RoomPurposeIndex + " de " + tool.RoomPurposeCount;
        string current = tool.DefaultRoomPurposeLabel;
        purposeKeepLabel.text = string.IsNullOrEmpty(current) ? "Dejar sin asignar" : "Conservar " + current;
    }

    private void BuildRoomPurposeDialog()
    {
        var parent = GetComponentInParent<Canvas>(true);
        if (parent == null) return;
        purposeDialog = Node("RoomPurposeModal", parent.rootCanvas.transform);
        Fill(purposeDialog);
        var layer = purposeDialog.gameObject.AddComponent<Canvas>();
        layer.overrideSorting = true;
        layer.sortingOrder = 260;
        purposeDialog.gameObject.AddComponent<GraphicRaycaster>();
        purposeDialog.gameObject.AddComponent<Image>().color = new Color(.13f, .095f, .06f, .50f);
        var panel = Node("RoomPurposeCard", purposeDialog);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        panel.sizeDelta = new Vector2(560, 371);
        panel.gameObject.AddComponent<BistroBuilderEditChromeSurface>();
        panel.gameObject.AddComponent<Image>();
        BistroBuilderEditorialInspectorGraphic.DecorateInspector(panel);
        var heading = Text("RoomPurposeTitle", panel, "Tipo de habitación", 34, true);
        At(heading.rectTransform, 26, 22, 508, 43);
        purposeSummary = Text("RoomPurposeSummary", panel, "", 15);
        At(purposeSummary.rectTransform, 28, 69, 504, 24);
        purposeSummary.color = Muted;

        string[] ids = { BistroBuilderRoomUses.Kitchen, BistroBuilderRoomUses.Men, BistroBuilderRoomUses.Women };
        string[] names = { "Cocina", "Baño Hombres", "Baño Mujeres" };
        for (int index = 0; index < ids.Length; index++)
        {
            string id = ids[index];
            var choice = Button("RoomPurpose_" + id, panel, names[index], () => ChooseRoomPurpose(id));
            At((RectTransform)choice.transform, 28, 105 + index * 54, 504, 45);
        }
        purposeError = Text("RoomPurposeError", panel, "", 14);
        At(purposeError.rectTransform, 28, 266, 504, 48);
        purposeError.color = new Color32(130, 48, 32, 255);
        var keep = Button("RoomPurposeKeep", panel, "", () => ChooseRoomPurpose(null));
        At((RectTransform)keep.transform, 28, 319, 245, 33);
        purposeKeepLabel = keep.GetComponentInChildren<TMP_Text>();
        var cancel = Button("RoomPurposeCancel", panel, "Cancelar trazado", () =>
        {
            purposeError.text = string.Empty;
            tool.CancelRoomPurpose();
        });
        At((RectTransform)cancel.transform, 287, 319, 245, 33);
    }

    private void ChooseRoomPurpose(string id)
    {
        if (tool.TryChooseRoomPurpose(id, out string error)) purposeError.text = string.Empty;
        else purposeError.text = error;
    }
}
