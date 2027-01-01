using UnityEngine;

/// <summary>
/// Ritmo de una visita completa a velocidad x1 (1 segundo real = 1 minuto de juego). Única fuente de estos tiempos: los
/// sistemas de servicio los adoptan al arrancar la partida y prevalecen sobre los valores provisionales de la escena.
/// Objetivo: unos 55 s una persona, 75 s dos y 90 s cuatro, con cerca de la mitad del tiempo comiendo.
/// </summary>
public static class BistroBuilderServiceTempo
{
    // Cocina: un minuto de receta es un segundo real.
    public const float KitchenSecondsPerRecipeSecond = 1f / 60f;
    public const float MinimumPreparationSeconds = 1.5f;
    public const float MaximumPreparationSeconds = 20f;

    // Lo que un comensal entiende como espera normal además de la cocción: cola, recogida y paseo del camarero.
    public const float ExpectedServiceAllowanceSeconds = 25f;

    // Camareros.
    public const int PlatesPerTrip = 4;
    public const float WholeTableHoldSeconds = 8f;
    public const float MenuReadingSeconds = .8f;
    private const float SoloOrderSeconds = 5.5f;
    private const float ExtraOrderSecondsPerCompanion = 2f;
    public const int MaximumOrderGestures = 4;

    // Barra.
    public const float BarConsumptionSeconds = 18f;

    // Llegadas: las mesas se ocupan más tiempo, así que los grupos llegan más espaciados.
    public const float BaseArrivalSpacingSeconds = 8f;
    public const float MinimumArrivalSpacingSeconds = 2.5f;
    public const float MaximumArrivalSpacingSeconds = 18f;

    private const float SoloMealSeconds = 28f;
    private const float ExtraMealSecondsPerCompanion = 3.5f;
    private const int MaximumCompanions = 7;
    private const float DinerOffsetSeconds = .8f;
    private const float ExtraMealSharePerCourse = .35f;

    /// <summary>Segundos que tarda un comensal en comer un pase. Cuanto más elaborado el plato y mayor el grupo, más sobremesa.</summary>
    /// <param name="courseWeight">Peso de este pase dentro de lo que ha pedido el comensal.</param>
    /// <param name="totalWeight">Suma de los pesos de todos sus pases.</param>
    public static float EatingSeconds(int partySize, int dinerIndex, int recipeSeconds, float courseWeight, float totalWeight, int courseCount)
    {
        float meal = SoloMealSeconds + ExtraMealSecondsPerCompanion * Mathf.Clamp(partySize - 1, 0, MaximumCompanions);
        float dish = Mathf.Lerp(.9f, 1.1f, Mathf.InverseLerp(120f, 900f, recipeSeconds));
        float share = courseCount > 1 && totalWeight > 0f
            ? Mathf.Clamp01(courseWeight / totalWeight) * (1f + ExtraMealSharePerCourse * (courseCount - 1))
            : 1f;
        return Mathf.Max(4f, meal * dish * share + DinerOffsetSeconds * Mathf.Clamp(dinerIndex, 0, MaximumCompanions));
    }

    public static float CourseWeight(BistroBuilderDishCourse course)
    {
        switch (course)
        {
            case BistroBuilderDishCourse.Welcome: return .3f;
            case BistroBuilderDishCourse.Starter: return .6f;
            case BistroBuilderDishCourse.Dessert: return .5f;
            case BistroBuilderDishCourse.Beverage: return .3f;
            default: return 1f;
        }
    }

    /// <summary>Espera de comida que el comensal considera normal para una receta, en segundos reales a x1.</summary>
    public static float ExpectedFoodSeconds(float recipeSeconds) =>
        Mathf.Clamp(recipeSeconds * KitchenSecondsPerRecipeSecond, MinimumPreparationSeconds, MaximumPreparationSeconds) +
        ExpectedServiceAllowanceSeconds;

    /// <summary>Mirar la carta y pedir cuando el camarero no tiene gestos propios que marquen el tiempo.</summary>
    public static float OrderSeconds(int partySize) =>
        SoloOrderSeconds + ExtraOrderSecondsPerCompanion * (OrderGestures(partySize) - 1);

    public static int OrderGestures(int partySize) => Mathf.Clamp(partySize, 1, MaximumOrderGestures);
}
