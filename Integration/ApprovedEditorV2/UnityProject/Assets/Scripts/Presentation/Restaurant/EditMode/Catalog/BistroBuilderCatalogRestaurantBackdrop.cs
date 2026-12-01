using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared restaurant photograph beneath every furnishing cutout.
/// The crop covers the native image window without stretching the restaurant or changing the product.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(RawImage))]
public sealed class BistroBuilderCatalogRestaurantBackdrop : MonoBehaviour
{
    public const string ResourcePath = "BistroBuilder/UI/GalleryViva/RestaurantEditorialBackdropR1";
    private static Texture2D background;
    private static Material inspectorBackdrop;
    private static bool loaded;
    private RawImage image;
    private Vector2 lastSize;
    private bool foreground;
    public static Texture2D Background
    {
        get
        {
            if (!loaded)
            {
                loaded = true;
                background = Resources.Load<Texture2D>(ResourcePath);
                if (background == null) Debug.LogError("Missing catalogue restaurant background: " + ResourcePath);
            }
            return background;
        }
    }

    public static void Create(Transform parent, bool showForeground = false)
    {
        var rect = BistroBuilderGalleryViva.Node("RestaurantBackdrop", parent, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var backdrop = rect.gameObject.AddComponent<BistroBuilderCatalogRestaurantBackdrop>();
        backdrop.foreground = showForeground;
        if (showForeground) backdrop.RefreshFraming();
    }

    private void OnEnable()
    {
        image = GetComponent<RawImage>();
        image.texture = Background;
        image.raycastTarget = false;
        image.color = Color.white;
        RefreshFraming();
    }

    private void RefreshFraming()
    {
        if (image == null) return;
        if (foreground)
        {
            if (inspectorBackdrop == null)
            {
                var shader = Resources.Load<Shader>("BistroBuilder/UI/EditorEditorial/EditorialBlur");
                if (shader != null)
                {
                    inspectorBackdrop = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    inspectorBackdrop.SetFloat("_Inspector", 1);
                }
            }
            if (inspectorBackdrop != null) image.material = inspectorBackdrop;
        }
        lastSize = Vector2.zero;
        Fit();
    }
    private void LateUpdate() => Fit();
    private void Fit()
    {
        if (image == null || image.texture == null) return;
        var size = image.rectTransform.rect.size;
        if (size.x <= 0 || size.y <= 0 || size == lastSize) return;
        lastSize = size;
        float aspect = size.x / size.y;
        float photoAspect = image.texture.width / (float)image.texture.height;
        if (photoAspect > aspect)
        {
            float width = aspect / photoAspect;
            image.uvRect = new Rect((1-width)*.5f, 0, width, 1);
        }
        else
        {
            float height = photoAspect / aspect;
            // The inspector's wider crop keeps the foreground floor under the product.
            float bottom = foreground ? Mathf.Clamp(.62f - height * .5f, 0, 1 - height) : 1 - height;
            image.uvRect = new Rect(0, bottom, 1, height);
        }
    }
}
