using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>One ingredient unit used by recipes, stock and supplier formats.</summary>
public static class BistroBuilderCookingUnits
{
    [Serializable]
    private sealed class Profile
    {
        public string ingredientId;
        public int baseAmount;
        public bool prepared;
        public string aliasOf;
    }

    [Serializable]
    private sealed class Settings
    {
        public Profile[] ingredients = Array.Empty<Profile>();
    }

    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");
    private static Dictionary<string, Profile> profiles;
    public const string Symbol = "ud.";

    private static Profile FindProfile(string ingredientId)
    {
        if (profiles == null)
        {
            profiles = new Dictionary<string, Profile>(StringComparer.Ordinal);
            var asset = Resources.Load<TextAsset>("BistroBuilder/Inventory/CookingUnits");
            var settings = asset == null ? null : JsonUtility.FromJson<Settings>(asset.text);
            if (settings?.ingredients != null)
                foreach (var profile in settings.ingredients)
                    if (profile != null && !string.IsNullOrEmpty(profile.ingredientId))
                        profiles[profile.ingredientId] = profile;
        }
        return ingredientId != null && profiles.TryGetValue(ingredientId, out var result) ? result : null;
    }

    public static string ResolveIngredientId(string ingredientId)
    {
        string alias = FindProfile(ingredientId)?.aliasOf;
        return string.IsNullOrEmpty(alias) ? ingredientId : alias;
    }

    public static bool IsPrepared(string ingredientId) => FindProfile(ingredientId)?.prepared == true;

    public static bool IsBasicIngredient(string ingredientId) =>
        !IsPrepared(ingredientId) && ResolveIngredientId(ingredientId) == ingredientId;

    public static int BaseAmount(string ingredientId)
    {
        return Math.Max(1, FindProfile(ingredientId)?.baseAmount ?? 1);
    }

    public static decimal FromCanonicalMilli(string ingredientId, long amount) =>
        amount / (1000m * BaseAmount(ingredientId));

    public static decimal FromCanonicalMicro(string ingredientId, long amount) =>
        amount / (1000000m * BaseAmount(ingredientId));

    public static string Format(decimal count) => count.ToString("0.###", Spanish) + " " + Symbol;

    public static string FormatCanonicalMilli(string ingredientId, long amount) =>
        Format(FromCanonicalMilli(ingredientId, amount));

    public static bool TryFormatRecipeAmount(BistroBuilderRecipeIngredientAmount line, out string text)
    {
        if (line != null && line.TryGetCanonicalMilliUnits(out long amount, out _))
        {
            text = FormatCanonicalMilli(line.Ingredient.IngredientId, amount);
            return true;
        }
        text = "—";
        return false;
    }

    public static bool TryToCanonicalMilli(string ingredientId, decimal units, out long amount)
    {
        amount = 0;
        decimal scale = 1000m * BaseAmount(ingredientId);
        if (units < 0 || units > BistroBuilderMeasurementUtility.MaximumCanonicalMilliUnits / scale)
            return false;
        amount = (long)decimal.Round(units * scale, MidpointRounding.AwayFromZero);
        return units == 0 || amount > 0;
    }
}
