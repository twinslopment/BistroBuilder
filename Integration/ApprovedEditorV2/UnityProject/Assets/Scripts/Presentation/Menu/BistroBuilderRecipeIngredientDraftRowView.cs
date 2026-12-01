using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fila reutilizable del editor runtime de recetas 2.1G2.
/// </summary>
public sealed class BistroBuilderRecipeIngredientDraftRowView : MonoBehaviour
{
    private Button ingredientButton;
    private InputField amountInput;
    private Button removeButton;
    private BistroBuilderIngredientOptionSnapshot ingredient;
    private BistroBuilderMeasurementUnit unit;
    private double originalAmount;
    private string shownAmount;
    private Action<BistroBuilderRecipeIngredientDraftRowView> selectRequested;
    private Action<BistroBuilderRecipeIngredientDraftRowView> removeRequested;

    public string IngredientId => ingredient.IngredientId;

    public BistroBuilderMeasurementUnit Unit => unit;

    public void Initialize(
        Action<BistroBuilderRecipeIngredientDraftRowView> onSelect,
        Action<BistroBuilderRecipeIngredientDraftRowView> onRemove
    )
    {
        selectRequested = onSelect;
        removeRequested = onRemove;

        RectTransform root = transform as RectTransform;
        HorizontalLayoutGroup layout =
            gameObject.GetComponent<HorizontalLayoutGroup>();

        if (layout == null)
        {
            layout = gameObject.AddComponent<HorizontalLayoutGroup>();
        }

        layout.spacing = 6f;
        layout.padding = new RectOffset(4, 4, 3, 3);
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;

        ingredientButton = BistroBuilderMenuEditorUiFactory.CreateButton(
            "Ingredient",
            root,
            "Seleccionar ingrediente",
            () => selectRequested?.Invoke(this),
            BistroBuilderMenuEditorUiFactory.SurfaceRaised,
            13
        );
        BistroBuilderMenuEditorUiFactory.SetLayoutWidth(
            ingredientButton,
            230f
        );

        amountInput = BistroBuilderMenuEditorUiFactory.CreateInputField(
            "Amount",
            root,
            "Unidades",
            null,
            null
        );
        amountInput.contentType = InputField.ContentType.Standard;
        amountInput.characterValidation =
            InputField.CharacterValidation.None;
        BistroBuilderMenuEditorUiFactory.SetLayoutWidth(amountInput, 100f);

        removeButton = BistroBuilderMenuEditorUiFactory.CreateButton(
            "Remove",
            root,
            "Quitar",
            () => removeRequested?.Invoke(this),
            new Color(0.34f, 0.18f, 0.16f, 1f),
            12
        );
        BistroBuilderMenuEditorUiFactory.SetLayoutWidth(removeButton, 78f);
        BistroBuilderMenuEditorUiFactory.SetLayoutHeight(this, 44f);
    }

    public void SetData(
        BistroBuilderIngredientOptionSnapshot option,
        double amount,
        BistroBuilderMeasurementUnit selectedUnit
    )
    {
        ingredient = option;
        unit = BistroBuilderMeasurementUtility.AreCompatible(
            option.BaseUnit,
            selectedUnit
        )
            ? selectedUnit
            : option.BaseUnit;
        originalAmount = amount;
        shownAmount = BistroBuilderMeasurementUtility.TryConvertToCanonicalMilliUnits(amount, unit, out long canonical, out _)
            ? BistroBuilderCookingUnits.FromCanonicalMilli(option.IngredientId, canonical)
                .ToString("0.###", CultureInfo.GetCultureInfo("es-ES"))
            : "";
        amountInput.SetTextWithoutNotify(shownAmount);
        RefreshLabels();
    }

    public void SetIngredient(BistroBuilderIngredientOptionSnapshot option)
    {
        if (ingredient.IngredientId != option.IngredientId)
            SetData(option, BistroBuilderCookingUnits.BaseAmount(option.IngredientId), option.BaseUnit);
    }

    public bool TryBuildDraft(
        out BistroBuilderRecipeIngredientDraft draft,
        out string error
    )
    {
        draft = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(ingredient.IngredientId))
        {
            error = "Selecciona un ingrediente en todas las líneas.";
            return false;
        }

        string normalized = amountInput.text != null
            ? amountInput.text.Trim().Replace(',', '.')
            : string.Empty;

        if (amountInput.text == shownAmount && originalAmount > 0)
        {
            draft = new BistroBuilderRecipeIngredientDraft(ingredient.IngredientId, originalAmount, unit);
            return true;
        }
        if (!decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                out decimal units) || units <= 0 ||
            !BistroBuilderCookingUnits.TryToCanonicalMilli(ingredient.IngredientId, units, out long canonical))
        {
            error = "Introduce una cantidad válida de unidades de " + ingredient.DisplayName + ".";
            return false;
        }
        draft = new BistroBuilderRecipeIngredientDraft(ingredient.IngredientId,
            canonical / 1000d, ingredient.BaseUnit);
        return true;
    }

    private void RefreshLabels()
    {
        SetButtonLabel(
            ingredientButton,
            string.IsNullOrWhiteSpace(ingredient.DisplayName)
                ? "Seleccionar ingrediente"
                : ingredient.DisplayName
        );
    }

    private static void SetButtonLabel(Button button, string value)
    {
        if (button == null)
        {
            return;
        }

        Text text = button.GetComponentInChildren<Text>();

        if (text != null)
        {
            text.text = value ?? string.Empty;
        }
    }
}
