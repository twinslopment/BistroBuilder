using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class BistroBuilderCookingUnitsSelfTest
{
    public static void Run()
    {
        const string fish = "ingredient_merluza";
        const string olives = "ingredient_aceitunas_alinadas";
        string data = "Assets/Data/BistroBuilder/";
        var ingredients = AssetDatabase.LoadAssetAtPath<BistroBuilderIngredientCatalog>(
            data + "Ingredients/BistroBuilderIngredientCatalog.asset");
        var recipes = AssetDatabase.LoadAssetAtPath<BistroBuilderRecipeCatalog>(
            data + "Recipes/BistroBuilderRecipeCatalog.asset");
        Require(ingredients != null && ingredients.TryRebuildIndex(out _), "Catálogo de ingredientes");
        Require(recipes != null && recipes.TryRebuildIndex(out _), "Catálogo de recetas");
        Require(ingredients.TryGetDefinition(fish, out var fishDefinition), "Merluza canónica");
        Require(ingredients.TryGetDefinition(olives, out var oliveDefinition) &&
            oliveDefinition.DisplayName == "Aceitunas verdes" && oliveDefinition.Category == BistroBuilderIngredientCategory.Produce,
            "Aceitunas en bruto conservan su identidad de inventario");
        Require(recipes.TryGetByDishId("dish_aceitunas_alinadas", out var recipe) &&
            recipe.YieldPortions == 1 && recipe.Ingredients.Count == 4 &&
            recipe.Ingredients.All(line => BistroBuilderCookingUnits.IsBasicIngredient(line.Ingredient.IngredientId)),
            "El plato de aceitunas se elabora con cuatro ingredientes básicos");
        Require(BistroBuilderCookingUnits.TryFormatRecipeAmount(recipe.Ingredients[0], out string oliveUnits) &&
            oliveUnits == "2 ud.", "La ficha muestra dos unidades de aceitunas");
        Require(BistroBuilderRecipeEconomics.TryBuildSnapshot(recipe.Dish, recipe, out _, out _),
            "Los costes de los cuatro ingredientes siguen siendo calculables");
        Require(BistroBuilderInventarioView.Parse("1", fish, false, out long amount, out _) &&
            amount == 150000 && BistroBuilderInventarioView.Quantity(amount, fish) == "1 ud.",
            "La misma unidad modifica y muestra el inventario");
        Require(!BistroBuilderInventarioView.Parse("-2", fish, false, out _, out _) &&
            !BistroBuilderInventarioView.Parse("0", fish, false, out _, out _) &&
            BistroBuilderInventarioView.Parse("0", fish, true, out long zero, out _) && zero == 0,
            "Se conservan las validaciones de mínimo de stock y corrección");
        var supplierData = Resources.Load<BistroBuilderIngredientAuthoringDatabase>(
            BistroBuilderSupplierCommercialIntelligenceService.IngredientAuthoringResourcePath);
        Require(supplierData != null && supplierData.TryGetIngredient(fish, out var supplierFish) &&
            supplierFish.commercialPackages.Any(p =>
                BistroBuilderCookingUnits.FromCanonicalMicro(fish, p.netQuantityMicrounits) == 20m),
            "La caja de merluza repone las mismas veinte unidades de cocina");

        var root = new GameObject("Cooking unit row", typeof(RectTransform));
        try
        {
            var row = root.AddComponent<BistroBuilderRecipeIngredientDraftRowView>();
            row.Initialize(null, null);
            row.SetData(new BistroBuilderIngredientOptionSnapshot(fish, fishDefinition.DisplayName,
                fishDefinition.BaseUnit), 0.15, BistroBuilderMeasurementUnit.Kilogram);
            var field = root.GetComponentInChildren<InputField>();
            Require(field.text == "1" && row.TryBuildDraft(out var original, out _) &&
                original.Amount == 0.15 && original.Unit == BistroBuilderMeasurementUnit.Kilogram,
                "Una receta anterior se muestra en unidades y conserva su cantidad al abrirla");
            field.text = "2";
            Require(row.TryBuildDraft(out var edited, out _) && edited.Amount == 300 &&
                edited.Unit == fishDefinition.BaseUnit, "La receta guarda dos unidades de merluza");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("BB_COOKING_UNITS_PASS|CATALOG|INVENTORY|SUPPLIERS|COSTS|LEGACY|BASIC_INGREDIENTS");
    }

    private static void Require(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }
}
