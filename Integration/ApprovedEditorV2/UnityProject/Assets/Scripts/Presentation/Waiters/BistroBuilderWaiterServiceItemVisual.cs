using UnityEngine;

public enum BistroBuilderDrinkVisualKind { None, Water, Wine, Soda }

/// <summary>A disposable projection of an existing order line, never an inventory or custody authority.</summary>
public sealed class BistroBuilderWaiterServiceItemVisual : MonoBehaviour
{
    public string CanonicalOrderId;
    public string LineId;
    public RestaurantTable Table;
    public BistroBuilderBarServiceSpot BarSpot;
    public RestaurantOrder Order;
    public Transform Source;
    public Transform TableSupport;
    public int CarrierId;
    public bool IsDrink;
    public bool InInteraction;
    public BistroBuilderDrinkVisualKind DrinkKind;

    // Medidas de los modelos reales (m): plato de Ø27 x 4,3 cm; vaso de Ø8 x 11,3 cm; copa de Ø9,5 x 21 cm.
    public const float PlateRadius = .135f, PlateHeight = .0433f, GlassRadius = .04f, GlassHeight = .1126f, WineRadius = .0476f, WineHeight = .21f;
    public float Radius => !IsDrink ? PlateRadius : DrinkKind == BistroBuilderDrinkVisualKind.Wine ? WineRadius : GlassRadius;
    public float Height => !IsDrink ? PlateHeight : DrinkKind == BistroBuilderDrinkVisualKind.Wine ? WineHeight : GlassHeight;

    private Transform liquid;
    private float level = 1f;
    private float eaten, eatenGoal, drunk; private int stage; private bool consumptionKnown;
    private const float FastestMeal = 5f, FastestDrink = 6f;   // segundos: nadie vacía el plato o el vaso de golpe
    private float waitingSince = -1f;
    /// <summary>Agua y vino llegan vacíos y se sirven en la mesa con la jarra o la botella.</summary>
    public bool NeedsPour => IsDrink && level <= 0f && (DrinkKind == BistroBuilderDrinkVisualKind.Water || DrinkKind == BistroBuilderDrinkVisualKind.Wine);

    public static BistroBuilderWaiterServiceItemVisual Create(BistroBuilderWaiterServiceProfile profile, Transform support, string dishId, bool drink, bool poured)
    {
        var kind = !drink ? BistroBuilderDrinkVisualKind.None :
            dishId != null && dishId.IndexOf("vino", System.StringComparison.OrdinalIgnoreCase) >= 0 ? BistroBuilderDrinkVisualKind.Wine :
            dishId != null && dishId.IndexOf("agua", System.StringComparison.OrdinalIgnoreCase) >= 0 ? BistroBuilderDrinkVisualKind.Water : BistroBuilderDrinkVisualKind.Soda;
        GameObject prefab = !drink ? profile.platePrefab : kind == BistroBuilderDrinkVisualKind.Wine && profile.wineGlassPrefab != null ? profile.wineGlassPrefab : profile.drinkPrefab;
        var visual = Instantiate(prefab, support);
        BistroBuilderWaiterServiceProps.PreservePropSize(visual.transform);
        var item = visual.AddComponent<BistroBuilderWaiterServiceItemVisual>();
        item.IsDrink = drink; item.DrinkKind = kind;
        item.liquid = visual.transform.Find("Liquid");
        if (item.liquid != null)
        {
            Color color = kind == BistroBuilderDrinkVisualKind.Wine ? new Color(.30f, .015f, .05f, 1f) :
                kind == BistroBuilderDrinkVisualKind.Soda ? new Color(.20f, .07f, .02f, 1f) : new Color(.72f, .86f, .92f, .38f);
            foreach (var r in item.liquid.GetComponentsInChildren<Renderer>(true)) { r.material.SetColor("_BaseColor", color); if (kind != BistroBuilderDrinkVisualKind.Water) r.material.SetFloat("_Smoothness", .3f); }
        }
        item.SetLevel(poured || kind == BistroBuilderDrinkVisualKind.Soda ? 1f : 0f);
        return item;
    }

    private int passSlot = -1;
    // Hueco propio en el pase para que platos y vasos no salgan unos dentro de otros: platos en fila cada 38 cm y vasos entre ellos.
    private static readonly float[] PlateSpots = { 0f, .38f, -.38f, .76f, -.76f }, DrinkSpots = { .19f, -.19f, .57f, -.57f, .19f, -.19f, .57f, -.57f };
    private const int DrinkFrontRow = 4;   // las siguientes van detrás, 20 cm más adentro

    /// <summary>Posición (local al apoyo del pase) de este plato o vaso mientras espera a que lo recojan.</summary>
    public Vector3 PassOffset(Transform support)
    {
        float[] spots = IsDrink ? DrinkSpots : PlateSpots;
        if (passSlot < 0)
        {
            var used = new int[spots.Length];
            foreach (var other in FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (other != this && other.IsDrink == IsDrink && other.passSlot >= 0 && other.transform.parent == support) used[other.passSlot]++;
            passSlot = 0;
            for (int i = 1; i < used.Length; i++) if (used[i] < used[passSlot]) passSlot = i;
        }
        Vector3 along = Mathf.Abs(support.right.x) >= Mathf.Abs(support.right.z) ? Vector3.right : Vector3.forward;
        Vector3 offset = along * spots[passSlot];
        if (IsDrink && passSlot >= DrinkFrontRow)
        {
            var kitchen = FindFirstObjectByType<KitchenSystem>();
            Vector3 inward = kitchen != null && kitchen.PickupPoint != null ? support.position - kitchen.PickupPoint.position : Vector3.zero;
            inward -= along * Vector3.Dot(inward, along); inward.y = 0f;
            offset += (inward.sqrMagnitude > .0001f ? inward.normalized : Vector3.Cross(Vector3.up, along) * -1f) * .2f;
        }
        return support.InverseTransformVector(offset);
    }

    public void LeavePass() { passSlot = -1; }

    public void SetLevel(float value)
    {
        level = Mathf.Clamp01(value);
        ShowLevel();
    }

    private void ShowLevel()
    {
        if (liquid == null) return;
        float shown = level * (1f - .94f * drunk);   // siempre queda un culín
        liquid.gameObject.SetActive(shown > .01f);
        liquid.localScale = new Vector3(1f, Mathf.Max(.02f, shown), 1f);
    }

    /// <summary>Cuánto lleva comido o bebido el comensal (0-1). La primera vez se pone tal cual (partida cargada); después baja poco a poco.</summary>
    public void SetConsumption(float value)
    {
        eatenGoal = Mathf.Max(eatenGoal, Mathf.Clamp01(value));
        if (consumptionKnown) return;
        consumptionKnown = true; if (eatenGoal < .99f) return;
        eaten = eatenGoal; if (level > 0f) drunk = 1f; ShowConsumption();
    }

    private void ShowConsumption()
    {
        if (IsDrink) { ShowLevel(); return; }
        int wanted = BistroBuilderEatenFood.StageFor(eaten);
        if (wanted > stage && BistroBuilderEatenFood.Show(transform, wanted)) stage = wanted;
    }

    private void Update()
    {
        if (CarrierId == 0 && !InInteraction && eatenGoal > 0f)
        {
            float before = IsDrink ? drunk : eaten;
            if (!IsDrink) eaten = Mathf.MoveTowards(eaten, eatenGoal, Time.deltaTime / FastestMeal);
            else if (level > .99f) drunk = Mathf.MoveTowards(drunk, eatenGoal, Time.deltaTime / FastestDrink);
            if (before != (IsDrink ? drunk : eaten)) ShowConsumption();
        }
        // Si nadie llega a servirla (ronda interrumpida, camarero sin ruta), la bebida no se queda vacía delante del cliente.
        if (!NeedsPour || CarrierId != 0 || TableSupport == null) { waitingSince = -1f; return; }
        if (waitingSince < 0f) waitingSince = Time.time;
        else if (Time.time - waitingSince > 25f) SetLevel(1f);
    }
}
