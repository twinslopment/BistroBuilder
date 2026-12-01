using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fila reutilizable de un plato en la lista 2.1E. Solo presenta una
/// fotografía inmutable y comunica la selección al panel.
/// </summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderMenuEditorDishRowView : MonoBehaviour
{
    internal static readonly string[] ColumnLabels =
        { "PLATO", "PRECIO", "ESTADO", "SERVICIOS", "PREP.", "MARGEN" };
    private static readonly float[] ColumnEdges =
        { 0f, 0.37f, 0.50f, 0.65f, 0.80f, 0.90f, 1f };

    private Button button;
    private Image background;
    private Text nameText;
    private Text categoryText;
    private Text priceText;
    private Text marginText;
    private Text servicesText;
    private Text stateText;
    private Text badgesText;
    private Text preparationText;
    private Image photo;
    private AspectRatioFitter photoRatio;
    private Image photoPlaceholder;
    private Image selectionMark;
    private BistroBuilderDishImageCatalog imageCatalog;
    private Action<string> selectionCallback;
    private string dishId = string.Empty;

    public string DishId => dishId;

    public void Initialize()
    {
        if (button != null)
        {
            return;
        }

        RectTransform root = transform as RectTransform;
        background = root.GetComponent<Image>();

        if (background == null)
        {
            background = BistroBuilderMenuEditorUiFactory.AddImage(
                root,
                BistroBuilderMenuEditorUiFactory.SurfaceRaised
            );
        }

        button = gameObject.GetComponent<Button>();

        if (button == null)
        {
            button = gameObject.AddComponent<Button>();
        }

        button.targetGraphic = background;
        button.onClick.AddListener(HandleClicked);
        BistroBuilderMenuEditorUiFactory.SetLayoutHeight(this, 74f);
        imageCatalog = BistroBuilderDishImageCatalog.LoadDefault();
        background.sprite = null;
        background.type = Image.Type.Simple;
        BistroBuilderUiThemeStyles.Tag(background, BistroBuilderUiStyleRole.LightSurface, preserveColor: true);
        RectTransform divider = BistroBuilderMenuVisualStyle.Rect("RowDivider", transform);
        BistroBuilderMenuVisualStyle.Place(divider, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f);
        Image dividerImage = BistroBuilderMenuEditorUiFactory.AddImage(divider, new Color32(151, 112, 76, 54));
        dividerImage.raycastTarget = false;

        RectTransform photoFrame = BistroBuilderMenuVisualStyle.Rect("PhotoClip", transform);
        BistroBuilderMenuVisualStyle.Place(photoFrame, 0f, 0.5f, 0f, 0.5f, 25f, -28f, 117f, 28f);
        Image photoSurface = BistroBuilderMenuEditorUiFactory.AddImage(photoFrame, new Color32(224, 196, 159, 135));
        photoSurface.sprite = BistroBuilderUiArt.Ivory;
        photoSurface.type = Image.Type.Sliced;
        photoSurface.raycastTarget = false;
        photoFrame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        photo = BistroBuilderMenuVisualStyle.Rect("DishPhoto", photoFrame).gameObject.AddComponent<Image>();
        photoRatio = photo.gameObject.AddComponent<AspectRatioFitter>();
        photoRatio.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        photo.raycastTarget = false;
        photoPlaceholder = BistroBuilderUiArt.CreateIcon(photoFrame, "chef", BistroBuilderMenuVisualStyle.Bronze, 32f);
        BistroBuilderMenuVisualStyle.Place(photoPlaceholder.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, -16f, -16f, 16f, 16f);
        selectionMark = BistroBuilderMenuVisualStyle.Rect("Selection", transform).gameObject.AddComponent<Image>();
        BistroBuilderMenuVisualStyle.Place(selectionMark.rectTransform, 0f, 0f, 0f, 1f, 0f, 7f, 4f, -7f);
        selectionMark.color = BistroBuilderMenuVisualStyle.Bronze;
        selectionMark.raycastTarget = false;

        nameText = CreateColumnText("Name", 0, 22, true);
        BistroBuilderMenuVisualStyle.Place(nameText.rectTransform, 0f, 0.33f, ColumnEdges[1], 1f, 132f, 0f, -5f, -4f);
        categoryText = CreateColumnText("Category", 0, 17, false);
        BistroBuilderMenuVisualStyle.Place(categoryText.rectTransform, 0f, 0f, ColumnEdges[1], 0.34f, 132f, 2f, -35f, 0f);
        categoryText.color = BistroBuilderMenuVisualStyle.MutedInk;
        priceText = CreateColumnText("Price", 1, 19, false);
        preparationText = CreateColumnText("Preparation", 4, 17, false);
        servicesText = CreateColumnText("Services", 3, 17, false);
        stateText = CreateColumnText("State", 2, 17, false);
        marginText = CreateColumnText("Margin", 5, 17, false);
        badgesText = CreateColumnText("Badges", 0, 16, false);
        badgesText.alignment = TextAnchor.MiddleRight;
        BistroBuilderMenuVisualStyle.Place(badgesText.rectTransform, ColumnEdges[1], 0f, ColumnEdges[1], 0.33f, -34f, 3f, -5f, 0f);
        button.colors = BistroBuilderUiTokens.ButtonColors(Color.white, new Color(0.99f, 0.98f, 0.95f), new Color(0.94f, 0.91f, 0.86f));
        button.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
    }

    public void Bind(
        BistroBuilderMenuEditorDishSnapshot snapshot,
        bool selected,
        Action<string> onSelected
    )
    {
        Initialize();
        selectionCallback = onSelected;
        dishId = snapshot != null ? snapshot.DishId : string.Empty;
        bool valid = snapshot != null;
        button.interactable = valid;

        if (!valid)
        {
            nameText.text = string.Empty;
            categoryText.text = string.Empty;
            priceText.text = string.Empty;
            marginText.text = string.Empty;
            servicesText.text = string.Empty;
            stateText.text = string.Empty;
            badgesText.text = string.Empty;
            preparationText.text = string.Empty;
            photo.gameObject.SetActive(false);
            photoPlaceholder.gameObject.SetActive(true);
            selectionMark.gameObject.SetActive(false);
            return;
        }

        background.color = selected ? new Color32(231, 193, 135, 209) : new Color32(255, 250, 239, 44);
        selectionMark.gameObject.SetActive(selected);
        Sprite canonicalPhoto = imageCatalog != null ? imageCatalog.GetImageOrNull(dishId) : null;
        photo.sprite = canonicalPhoto;
        if (canonicalPhoto != null && canonicalPhoto.rect.height > 0f)
            photoRatio.aspectRatio = canonicalPhoto.rect.width / canonicalPhoto.rect.height;
        photo.gameObject.SetActive(canonicalPhoto != null);
        photoPlaceholder.gameObject.SetActive(canonicalPhoto == null);

        nameText.text = snapshot.DisplayName;
        categoryText.text = snapshot.CategoryName;
        priceText.text = BistroBuilderMenuEditorUtility.FormatMoney(
            snapshot.CurrentPriceCents
        );
        marginText.text = snapshot.HasValidEconomics
            ? (snapshot.GrossMarginBasisPoints / 100f).ToString("0.0") + "%"
            : "—";
        preparationText.text = BistroBuilderMenuEditorUtility.FormatPreparationDuration(snapshot.PreparationSeconds);
        BistroBuilderUiTheme theme = BistroBuilderMenuVisualStyle.Theme;
        marginText.color = theme == null || !snapshot.HasValidEconomics ? BistroBuilderMenuVisualStyle.MutedInk : snapshot.GrossMarginCents < 0
            ? theme.CriticalOnLight : snapshot.MarginBand == BistroBuilderRecipeMarginBand.Low
                ? theme.AttentionOnLight : theme.SuccessOnLight;
        servicesText.text = BistroBuilderMenuEditorUtility.GetServicesLabel(
            snapshot.AvailableServices
        );
        stateText.text = ResolveStateLabel(snapshot);
        stateText.color = theme == null ? BistroBuilderMenuVisualStyle.Ink : snapshot.IsOrderable
            ? theme.SuccessOnLight
            : snapshot.Included
                ? theme.AttentionOnLight
                : BistroBuilderMenuVisualStyle.MutedInk;
        badgesText.text =
            (snapshot.SignatureDish ? "★" : string.Empty) +
            (snapshot.IsModified ? " •" : string.Empty);
        badgesText.color = snapshot.SignatureDish
            ? BistroBuilderMenuVisualStyle.Bronze
            : BistroBuilderMenuVisualStyle.MutedInk;
    }

    private Text CreateColumnText(
        string name,
        int column,
        int fontSize,
        bool bold
    )
    {
        Text text = BistroBuilderMenuEditorUiFactory.CreateText(
            name,
            transform,
            string.Empty,
            fontSize,
            TextAnchor.MiddleLeft,
            BistroBuilderMenuEditorUiFactory.TextPrimary,
            bold ? FontStyle.Bold : FontStyle.Normal
        );
        BistroBuilderMenuVisualStyle.Text(text, fontSize, bold, BistroBuilderMenuVisualStyle.Ink);
        PlaceColumn(text, column);
        return text;
    }

    internal static void PlaceColumn(Text text, int column)
    {
        text.alignment = column == 1 || column == 5 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        BistroBuilderMenuVisualStyle.Place(text.rectTransform, ColumnEdges[column], 0f, ColumnEdges[column + 1], 1f,
            column == 0 ? 70f : 7f, 4f, -10f, -4f);
    }

    private void HandleClicked()
    {
        if (!string.IsNullOrEmpty(dishId))
        {
            selectionCallback?.Invoke(dishId);
        }
    }

    private static string ResolveStateLabel(
        BistroBuilderMenuEditorDishSnapshot snapshot
    )
    {
        if (!snapshot.Included)
        {
            return "Fuera de carta";
        }

        if (snapshot.IsOrderable)
        {
            return snapshot.IsLowStock
                ? "Últimas raciones"
                : "Disponible";
        }

        switch (snapshot.PrimaryRejectionReason)
        {
            case BistroBuilderMenuOfferRejectionReason.Locked:
                return "Bloqueado";
            case BistroBuilderMenuOfferRejectionReason.Disabled:
                return "Desactivado";
            case BistroBuilderMenuOfferRejectionReason.ManuallySoldOut:
                return "Agotado manual";
            case BistroBuilderMenuOfferRejectionReason
                .UnavailableForMealService:
                return "Fuera de servicio";
            case BistroBuilderMenuOfferRejectionReason
                .UnsupportedServiceMode:
                return "No compatible";
            case BistroBuilderMenuOfferRejectionReason.OutOfStock:
                return "Sin stock";
            case BistroBuilderMenuOfferRejectionReason.InvalidRecipe:
                return "Receta inválida";
            case BistroBuilderMenuOfferRejectionReason.InvalidPrice:
                return "Precio inválido";
            default:
                return "No disponible";
        }
    }

    private static Color ResolveMarginColor(
        BistroBuilderMenuEditorDishSnapshot snapshot
    )
    {
        if (!snapshot.HasValidEconomics)
        {
            return BistroBuilderMenuEditorUiFactory.TextSecondary;
        }

        switch (snapshot.MarginBand)
        {
            case BistroBuilderRecipeMarginBand.Loss:
                return BistroBuilderMenuEditorUiFactory.Negative;
            case BistroBuilderRecipeMarginBand.Low:
                return BistroBuilderMenuEditorUiFactory.Warning;
            case BistroBuilderRecipeMarginBand.Correct:
                return BistroBuilderMenuEditorUiFactory.TextPrimary;
            default:
                return BistroBuilderMenuEditorUiFactory.Positive;
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClicked);
        }
    }
}
