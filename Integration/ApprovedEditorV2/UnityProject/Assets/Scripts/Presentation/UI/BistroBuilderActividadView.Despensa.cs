using TMPro;
using UnityEngine;

// Aviso de despensa vacía: sobre la sala, bajo el selector de modo, hasta que se cierra o se repone.
public sealed partial class BistroBuilderActividadView
{
    private BistroBuilderPantryWatch pantry;
    private RectTransform pantryCard;
    private CanvasGroup pantryGroup;
    private string pantryKey;
    private int pantryDismissed;

    public bool IsPantryWarningVisible => pantryCard != null && pantryCard.gameObject.activeInHierarchy;

    private void UpdatePantryWarning(bool play)
    {
        // Vive junto al registro de Actividad, que no siempre está en el mismo objeto que la interfaz.
        if (pantry == null && (feed == null || !feed.TryGetComponent(out pantry))) return;
        bool visible = play && pantry.IsEmpty && pantry.WarningNumber != pantryDismissed && !shell.HasManagementScreenOpen && modal == null;
        if (!visible)
        {
            if (pantryCard != null && pantryCard.gameObject.activeSelf) pantryCard.gameObject.SetActive(false);
            return;
        }

        string key = Screen.width + ":" + Screen.height + ":" + canvas.scaleFactor + ":" + BistroBuilderHudAppearance.HeaderHeight;
        if (pantryCard == null || key != pantryKey) { pantryKey = key; Layout(); DrawPantryWarning(); }
        if (!pantryCard.gameObject.activeSelf)
        {
            pantryCard.gameObject.SetActive(true);
            pantryGroup.alpha = BistroBuilderOptionsScreen.ReducedMotion ? 1f : 0f;
        }
        if (pantryGroup.alpha < 1f) pantryGroup.alpha = Mathf.MoveTowards(pantryGroup.alpha, 1f, Time.unscaledDeltaTime * 5f);
    }

    private void DrawPantryWarning()
    {
        bool wasVisible = pantryCard != null && pantryCard.gameObject.activeSelf;
        if (pantryCard != null) { pantryCard.gameObject.SetActive(false); Destroy(pantryCard.gameObject); }
        // Entre los paneles de Actividad y de mesa, que pueden estar abiertos a la vez.
        float w = Mathf.Min(540, Screen.width - 2 * (LeftWidth + Margin + 14)), h = Wide ? 152 : 140;
        var amber = new Color32(239, 183, 89, 255);
        pantryCard = Box(surface, "Aviso despensa vacía", (Screen.width - w) / 2, BistroBuilderHudAppearance.HeaderHeight + 66, w, h, 13, Stone, Coal, amber);
        pantryCard.GetComponent<BistroBuilderPersonalSurface>().raycastTarget = true;
        pantryGroup = pantryCard.gameObject.AddComponent<CanvasGroup>();
        pantryGroup.alpha = wasVisible || BistroBuilderOptionsScreen.ReducedMotion ? 1f : 0f;
        var sign = Box(pantryCard, "Señal", 18, 18, 46, 46, 23, GoldTop, GoldBottom, amber);
        Label(sign, "Exclamación", "!", 0, 0, 46, 46, 30, Ink, TextAlignmentOptions.Center, true);
        Label(pantryCard, "Título", "Despensa vacía", 80, 12, w - 130, 34, Wide ? 26 : 23, Ivory, overrideFont: BistroBuilderTypography.Title);
        var text = Label(pantryCard, "Explicación", "No queda género para ningún plato.\nLos clientes se irán sin comer.", 80, 46, w - 100, 46, Wide ? 17 : 15, Ivory);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.alignment = TextAlignmentOptions.TopLeft;
        Button(pantryCard, "Cerrar aviso", "×", w - 40, 12, 28, 28, () => pantryDismissed = pantry.WarningNumber, textSize: 20);
        Button(pantryCard, "Ver proveedores", "Ver proveedores", 80, h - 50, 190, 36, () => shell.OpenApprovedSuppliers(), ButtonStyle.Gold, textSize: 17);
    }
}
