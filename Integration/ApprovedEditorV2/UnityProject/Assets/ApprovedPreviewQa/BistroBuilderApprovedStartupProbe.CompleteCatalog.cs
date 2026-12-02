using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private IEnumerator CheckSupplierCoverage()
    {
        const string vinegar = "ingredient_vinagre_vino";
        const long packMicrounits = 40000000L;
        report.phase = "checking purchase coverage for the recipes in Carta";
        var catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var progression = FindFirstObjectByType<BistroBuilderSupplierProgressionService>();
        var market = FindFirstObjectByType<BistroBuilderSupplierMarketService>();
        var commercial = FindFirstObjectByType<BistroBuilderSupplierCommercialIntelligenceService>();
        var purchase = FindFirstObjectByType<BistroBuilderSupplierPurchaseOrderService>();
        var logistics = FindFirstObjectByType<BistroBuilderSupplierLogisticsService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var suppliers = Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierPurchaseOrderService.SupplierAuthoringResourcePath);
        var ingredients = Resources.Load<BistroBuilderIngredientAuthoringDatabase>(BistroBuilderSupplierPurchaseOrderService.IngredientAuthoringResourcePath);
        if (!ManagementCheck(catalog && recipes && inventory && progression && market && commercial && purchase &&
            logistics && calendar && suppliers && ingredients && calendar.DayIndex == 1,
            "Supplier and recipe services are ready on day one after the normal Ivory start")) yield break;

        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dish in catalog.Catalog.Definitions)
        {
            if (!recipes.TryGetRecipeByDishId(dish.DishId, out var recipe))
            { Finish(false, "Missing recipe for " + dish.DishId); yield break; }
            foreach (var line in recipe.Ingredients) required.Add(line.Ingredient.IngredientId);
        }
        if (!ManagementCheck(catalog.Catalog.Definitions.Count == 57 && required.Count == 83 &&
            recipes.TryGetRecipeByDishId("gazpacho_andaluz", out var gazpacho) &&
            gazpacho.Ingredients.Any(line => line.Ingredient.IngredientId == vinegar),
            "The 57 dishes use 83 distinct ingredients, including wine vinegar in gazpacho")) yield break;

        if (!inventory.TryGetStockSnapshot(vinegar, out var before))
        { Finish(false, "Missing initial wine vinegar stock snapshot"); yield break; }
        if (!PressInterface("BBNav_Proveedores")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var supplierView = FindFirstObjectByType<BistroBuilderProveedoresView>();
        if (!ManagementCheck(supplierView && supplierView.IsOpen, "Proveedores opens from the normal game bar")) yield break;
        if (!ManagementCheck(required.All(id => ingredients.TryGetIngredient(id, out var item) &&
            item.displayImage != null && item.displayImage.texture.width == 512 && item.displayImage.texture.height == 512) &&
            ingredients.Ingredients.Count(item => item.displayImage != null) == 84,
            "All 83 recipe ingredients have 512px sprites and 84 commercial records have photos")) yield break;

        var logos = suppliers.Suppliers.Where(s => s.isActive).Select(s => s.logo).ToArray();
        if (!ManagementCheck(logos.Length == 30 && logos.Distinct().Count() == 30 &&
            logos.All(logo => logo != null && logo.texture.width == 256 && logo.texture.height == 256),
            "All 30 suppliers resolve their own logo in the Windows player")) yield break;
        yield return Capture("proveedores-con-logos.png");
        if (finished) yield break;

        supplierView.ShowIngredient(vinegar);
        yield return new WaitForSecondsRealtime(.3f);
        var vinegarCards = supplierView.GetComponentsInChildren<Button>()
            .Count(button => button.name.StartsWith("Oferta ", StringComparison.Ordinal));
        var expressOffer = supplierView.GetComponentsInChildren<Button>()
            .FirstOrDefault(button => button.name.StartsWith("Oferta offer_supplier_hosteleria_express_", StringComparison.Ordinal));
        if (!ManagementCheck(vinegarCards == 2 && expressOffer != null &&
            ManagementButton(supplierView, "Más ofertas") == null &&
            supplierView.GetComponentsInChildren<TMP_Text>().Any(label => label.name == "Selección de catálogo" && label.text == "Vinagre de vino"),
            "The two supplier cards share one ingredient heading and hide unused pagination")) yield break;
        bool CheckOfferLogo(string supplierId)
        {
            var row = supplierView.GetComponentsInChildren<Button>().FirstOrDefault(button =>
                button.name.StartsWith("Oferta offer_" + supplierId + "_", StringComparison.Ordinal));
            var logo = row?.GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == "Marca del proveedor");
            var name = row?.GetComponentsInChildren<TMP_Text>().FirstOrDefault(label => label.name == "Nombre de la oferta");
            return logo != null && name != null && suppliers.TryGetSupplier(supplierId, out var supplier) &&
                name.text == supplier.displayName && logo.sprite == supplier.logo &&
                logo.rectTransform.anchoredPosition.x + logo.rectTransform.rect.width < name.rectTransform.anchoredPosition.x;
        }
        if (!ManagementCheck(CheckOfferLogo("supplier_mercado_central") && CheckOfferLogo("supplier_hosteleria_express"),
            "The two offer cards place the right supplier logo beside each name")) yield break;
        if (!ManagementPress(supplierView, expressOffer.name)) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(supplierView.SelectedOfferId.StartsWith("offer_supplier_hosteleria_express_", StringComparison.Ordinal) &&
            supplierView.GetComponentsInChildren<TMP_Text>().Any(label => label.name == "Proveedor" && label.text == "Hostelería Express"),
            "Selecting a supplier card updates the product details")) yield break;

        ManagementInput(supplierView, "Buscar producto o formato").text = "Hostelería Express";
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(supplierView.GetComponentsInChildren<Button>()
            .Count(button => button.name.StartsWith("Oferta ", StringComparison.Ordinal)) == 1,
            "The offer list still searches by supplier")) yield break;
        ManagementInput(supplierView, "Buscar producto o formato").text = "ZZZ sin coincidencias";
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(supplierView.GetComponentsInChildren<TMP_Text>()
            .Any(label => label.name == "Estado vacío" && label.text == "No hay ofertas con estos filtros"),
            "An unmatched search displays a clear empty state")) yield break;
        supplierView.ShowIngredient(vinegar);
        yield return new WaitForSecondsRealtime(.3f);
        var photo = supplierView.GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == "Foto del ingrediente");
        var purchaseButton = ManagementButton(supplierView, "Añadir al borrador");
        if (!ManagementCheck(photo != null && ingredients.TryGetIngredient(vinegar, out var vinegarVisual) &&
            photo.sprite == vinegarVisual.displayImage && purchaseButton != null && purchaseButton.IsInteractable() &&
            photo.rectTransform.rect.width >= purchaseButton.GetComponent<RectTransform>().rect.width * .55f,
            "The main card shows the large ingredient image alongside an available purchase action")) yield break;
        yield return Capture("vinagre-catalogo.png");
        if (finished || !ManagementPress(supplierView, "Ampliar foto del ingrediente")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        var zoom = supplierView.GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == "Foto ampliada del ingrediente");
        if (!ManagementCheck(supplierView.HasModal && zoom != null && zoom.sprite == photo.sprite &&
            zoom.rectTransform.rect.width >= photo.rectTransform.rect.width * 2f,
            "Clicking the photo opens a full preview of the same sprite")) yield break;
        yield return Capture("vinagre-foto-ampliada.png");
        if (finished || !ManagementPress(supplierView, "Cerrar diálogo") ||
            !ManagementPress(supplierView, "Condiciones del producto")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementCheck(supplierView.HasModal && supplierView.GetComponentsInChildren<TMP_Text>()
            .Any(label => label.text == "Condiciones de compra"), "Commercial terms remain available from the redesigned card")) yield break;
        if (!ManagementPress(supplierView, "Cerrar diálogo")) yield break;

        report.phase = "previewing a newly pictured ingredient and buying from the redesigned card";
        const string oliveOil = "ingredient_aceite_oliva";
        supplierView.ShowIngredient(oliveOil);
        yield return new WaitForSecondsRealtime(.3f);
        var oilPhoto = supplierView.GetComponentsInChildren<Image>().FirstOrDefault(image => image.name == "Foto del ingrediente");
        if (!ManagementCheck(oilPhoto != null && ingredients.TryGetIngredient(oliveOil, out var oilVisual) &&
            oilPhoto.sprite == oilVisual.displayImage, "Changing the selected ingredient changes the main photograph")) yield break;
        var format = supplierView.GetComponentsInChildren<TMP_Text>().FirstOrDefault(label => label.name == "Formato de compra");
        if (!ManagementCheck(format != null && !format.isTextTruncated,
            "The complete oil package size fits next to the photo")) yield break;
        string firstOilOffer = supplierView.SelectedOfferId;
        if (!ManagementPress(supplierView, "Más ofertas")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(supplierView.SelectedOfferId != firstOilOffer &&
            supplierView.GetComponentsInChildren<TMP_Text>().Any(label => label.name == "Página de ofertas" && label.text.StartsWith("Página 2 de ", StringComparison.Ordinal)),
            "A multi-page result selects the first visible card when paging forward") ||
            !ManagementPress(supplierView, "Ofertas anteriores")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ManagementCheck(supplierView.SelectedOfferId == firstOilOffer,
            "Paging back restores the first offer and its product details")) yield break;
        if (!ManagementPress(supplierView, "Comparar precio ingrediente")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementCheck(supplierView.HasModal, "The redesigned card still opens the ingredient comparison") ||
            !ManagementPress(supplierView, "Cerrar diálogo")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        yield return Capture("aceite-catalogo.png");
        if (finished || !ManagementPress(supplierView, "Todos los proveedores")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var catalogCards = supplierView.GetComponentsInChildren<Button>()
            .Where(button => button.name.StartsWith("Oferta ", StringComparison.Ordinal)).ToArray();
        if (!ManagementCheck(catalogCards.Length == 3 && catalogCards.All(card =>
            card.GetComponentsInChildren<Image>().Any(image => image.name == "Marca del proveedor" && image.sprite != null) &&
            card.GetComponentsInChildren<TMP_Text>().Any(label => label.name == "Proveedor de la oferta" && !label.isTextTruncated)),
            "The full catalog shows a logo and a readable supplier name in each visible offer")) yield break;
        supplierView.ShowIngredient(vinegar);
        yield return new WaitForSecondsRealtime(.3f);
        if (!ManagementPress(supplierView, "Aumentar paquetes")) yield break;
        yield return new WaitForSecondsRealtime(.2f);
        if (!ManagementPress(supplierView, "Añadir al borrador")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        string uiDraft = supplierView.SelectedOrderId;
        if (!ManagementCheck(purchase.TryGetOrder(uiDraft, out var created) && created.IsEditable &&
            created.draftLines.Any(line => line.supplierOfferId == supplierView.SelectedOfferId && line.packageCount == 2),
            "The enlarged card adds the selected two packages to a real purchase draft")) yield break;
        if (!purchase.TryCancelOrder(uiDraft, "QA de la nueva ficha", out _, out var cancelError))
        { Finish(false, cancelError); yield break; }
        supplierView.Close();

        string error = string.Empty;
        var orders = new List<string>();
        int deliveryDay = calendar.DayIndex;
        foreach (string supplierId in new[] { "supplier_mercado_central", "supplier_hosteleria_express" })
        {
            var supplier = suppliers.Suppliers.Single(item => item.SupplierId == supplierId);
            var purchasable = supplier.baseOffers.Where(offer => offer.isActive &&
                BistroBuilderSupplierPurchaseOrderEngine.TryFindActivePackage(ingredients, offer.ingredientId,
                    offer.packageFormatId, out _, out var package) && package.netQuantityMicrounits > 0 &&
                commercial.TryGetCommercialQuote(offer.SupplierOfferId, out var price) && price.availableForNewOrders).ToArray();
            var missing = required.Except(purchasable.Select(offer => offer.ingredientId)).OrderBy(id => id).ToArray();
            if (!ManagementCheck(progression.IsSupplierUnlocked(supplierId) && missing.Length == 0,
                supplierId + " sells every recipe ingredient on day one. Missing: " + string.Join(", ", missing))) yield break;

            report.phase = "placing a wine vinegar order with " + supplierId;
            var vinegarOffer = purchasable.Single(offer => offer.ingredientId == vinegar);
            var oilOffer = purchasable.Single(offer => offer.packageFormatId == "package_ingredient_aceite_oliva_bottle_1l");
            if (!commercial.TryGetCommercialQuote(oilOffer.SupplierOfferId, out var oilQuote) ||
                !purchase.TryCreateDraft(supplierId, out var draft, out error))
            { Finish(false, "Cannot open a supplier order. " + error); yield break; }
            int oilPacks = (int)Math.Max(1L, (supplier.minimumOrderValueCents + oilQuote.effectivePriceCents - 1) / oilQuote.effectivePriceCents);
            if (!purchase.TrySetDraftLine(draft.purchaseOrderId, vinegarOffer.SupplierOfferId, 1, out _, out error) ||
                !purchase.TrySetDraftLine(draft.purchaseOrderId, oilOffer.SupplierOfferId, oilPacks, out _, out error) ||
                !purchase.TryConfirmOrder(draft.purchaseOrderId, out _, out error) ||
                !purchase.TryGetOrder(draft.purchaseOrderId, out var confirmed) ||
                !logistics.TryPlanConfirmedOrders(out _, out error) ||
                !logistics.TryGetPlanByOrder(draft.purchaseOrderId, out var plan))
            { Finish(false, "Cannot confirm or plan the wine vinegar order. " + error); yield break; }
            if (!ManagementCheck(confirmed.confirmedLines.Single(line => line.ingredientId == vinegar)
                .totalNetQuantityMicrounits == packMicrounits, supplierId + " confirms one 8-unit pack of wine vinegar")) yield break;
            orders.Add(draft.purchaseOrderId);
            deliveryDay = Math.Max(deliveryDay, plan.plannedDeliveryGameDay);
        }

        report.phase = "receiving wine vinegar into the normal inventory";
        var date = new DateTime(calendar.CalendarYear, calendar.CalendarMonth, calendar.CalendarDay)
            .AddDays(deliveryDay + 2 - calendar.DayIndex);
        if (!calendar.TrySetCalendar(deliveryDay + 2, date.Year, date.Month, date.Day) ||
            !market.TryAdvanceToGameDay(deliveryDay + 2, out error) ||
            !logistics.TryAdvanceToGameDay(deliveryDay + 2, out error))
        { Finish(false, "Cannot advance to the scheduled deliveries. " + error); yield break; }
        bool delivered = false;
        float deliveryDeadline = Time.realtimeSinceStartup + 105f;
        while (!delivered && Time.realtimeSinceStartup < deliveryDeadline)
        {
            delivered = orders.All(id => purchase.TryGetOrder(id, out var order) &&
                order.status == BistroBuilderPurchaseOrderStatus.Delivered);
            if (!delivered) yield return new WaitForSecondsRealtime(.2f);
        }
        if (!ManagementCheck(delivered && inventory.TryGetStockSnapshot(vinegar, out var after) &&
            after.OnHandCanonicalMilliUnits - before.OnHandCanonicalMilliUnits == orders.Count * packMicrounits / 1000L,
            "Both normal deliveries add exactly 16 cooking units of wine vinegar to inventory")) yield break;
    }

    private IEnumerator CheckCompleteCatalog(string fixtureSlot)
    {
        const int fixtureNumber = 905;
        const int resultSlot = 904;
        var additions = new[]
        {
            "anchoas", "atun_encebollado", "cazon_en_adobo", "chistorra", "cocido_madrileno",
            "croquetas_cocido", "croquetas_queso_azul", "ensaladilla_rusa", "gazpacho_andaluz", "huevos_rotos",
            "jamon_iberico", "lentejas_estofadas", "marmitako", "mejillones_vapor", "mejillones_vinagreta",
            "merluza_romana", "merluza_salsa_verde", "patatas_bravas", "pimientos_padron", "pote_asturiano",
            "pulpo_a_la_gallega", "tabla_embutidos_ibericos", "torrijas", "zamburinas_plancha"
        };
        var updated = new (string Id, string Recipe, string Ingredient, int Price)[]
        {
            ("dish_aceitunas_alinadas", "recipe_aceitunas_alinadas", "ingredient_ajo", 450),
            ("dish_fabada_asturiana", "recipe_fabada_asturiana", "ingredient_morcilla", 1550),
            ("dish_tarta_queso", "recipe_tarta_queso", "ingredient_fresa", 650)
        };
        var independent = new[]
        {
            "dish_agua_mineral", "dish_copa_vino", "dish_refresco", "dish_merluza_plancha", "dish_pincho_tortilla"
        };
        var saves = FindFirstObjectByType<BistroBuilderSaveGameService>();
        var calendar = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        var service = FindFirstObjectByType<RestaurantServiceStateService>();
        var closing = FindFirstObjectByType<BistroBuilderEndOfDayService>();
        var endScreen = FindFirstObjectByType<BistroBuilderEndOfDayPlayerScreen>();
        var menu = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
        var editor = FindFirstObjectByType<BistroBuilderMenuEditorService>();
        var catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        var photos = BistroBuilderDishImageCatalog.LoadDefault();
        var market = FindFirstObjectByType<BistroBuilderSupplierMarketService>();
        var commercial = FindFirstObjectByType<BistroBuilderSupplierCommercialIntelligenceService>();
        var supply = Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        var recipes = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
        var inventory = FindFirstObjectByType<BistroBuilderInventoryService>();
        var offer = FindFirstObjectByType<BistroBuilderMenuOfferService>();
        var schedule = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
        var finance = FindFirstObjectByType<BistroBuilderFinanceService>();
        var spawner = FindFirstObjectByType<CustomerGroupSpawner>();
        var orders = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var kitchen = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
        if (!ManagementCheck(saves && calendar && service && closing && endScreen && menu && editor && catalog &&
            photos && market && commercial && supply && recipes && inventory && offer && schedule && finance && spawner && orders && kitchen,
            "The real catalog, kitchen, supply and persistence authorities are present")) yield break;

        report.phase = "auditing the complete catalog, recipes and image keys in a new restaurant";
        var definitions = catalog.Catalog.Definitions;
        var itemsById = definitions.ToDictionary(dish => dish.DishId, StringComparer.Ordinal);
        var recipeIds = new HashSet<string>(StringComparer.Ordinal);
        if (!ManagementCheck(definitions.Count == 57 && menu.ItemCount == 57 && recipes.CanonicalRecipeCount == 57 &&
            definitions.Select(dish => BistroBuilderMenuIdUtility.NormalizeStableId(dish.DisplayName)).Distinct().Count() == 57 &&
            definitions.All(dish => recipes.TryGetRecipeByDishId(dish.DishId, out var recipe) &&
                recipe.RecipeId == dish.RecipeId && recipeIds.Add(recipe.RecipeId) && recipe.YieldPortions == 1 && recipe.TryValidate(out _)) &&
            recipes.IngredientCount == 85,
            "Fresh Carta has 57 entries with unique IDs, normalized names and one valid recipe per entry")) yield break;
        if (!ManagementCheck(photos.Entries.Select(entry => entry.DishId).Distinct().Count() == photos.Entries.Count &&
            definitions.Where(dish => !independent.Contains(dish.DishId)).Count(dish => photos.TryGetImage(dish.DishId, out _)) == 52 &&
            additions.All(itemsById.ContainsKey) && independent.All(itemsById.ContainsKey),
            "All 52 master dishes resolve a photo and the five independent items have distinct IDs")) yield break;
        if (!ManagementCheck(BistroBuilderCookingUnits.BaseAmount("ingredient_zamburina") == 150 &&
            BistroBuilderCookingUnits.BaseAmount("ingredient_chistorra") == 125 &&
            BistroBuilderCookingUnits.BaseAmount("ingredient_fresa") == 50 &&
            BistroBuilderCookingUnits.BaseAmount("ingredient_calamar") == 150 &&
            BistroBuilderCookingUnits.BaseAmount("ingredient_vinagre_vino_blanco") == 5,
            "The master cooking units load for the new and previously added ingredients")) yield break;
        foreach (var dish in updated)
        {
            if (!ManagementCheck(!itemsById.ContainsKey(dish.Id.Substring("dish_".Length)) &&
                itemsById.TryGetValue(dish.Id, out var definition) && definition.BasePriceCents == dish.Price &&
                recipes.TryGetRecipeByDishId(dish.Id, out var recipe) && recipe.RecipeId == dish.Recipe &&
                recipe.Ingredients.Any(ingredient => ingredient.Ingredient.IngredientId == dish.Ingredient),
                $"{dish.Id}: one updated dish with its original dish and recipe IDs")) yield break;
        }

        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        var snapshots = new List<BistroBuilderMenuEditorDishSnapshot>();
        if (!editor.TryBuildSnapshot(snapshots, out _, out string error)) { Finish(false, error); yield break; }
        foreach (string id in additions.Concat(updated.Select(dish => dish.Id)))
        {
            var dish = snapshots.SingleOrDefault(item => item.DishId == id);
            if (!ManagementCheck(dish != null && dish.Included && dish.HasValidEconomics && dish.CostPerPortionCents > 0 &&
                dish.GrossMarginCents > 0 && dish.PreparationSeconds > 0,
                $"Carta · {id} appears once with recipe cost, price and preparation time")) yield break;
        }
        yield return Capture("carta-completa.png");
        FindFirstObjectByType<BistroBuilderCartaView>().RequestClose();

        report.phase = "verifying new offers and loading the previous 33-entry restaurant";
        string storage = Path.Combine(output, "F", Guid.NewGuid().ToString("N"));
        BistroBuilderSupplierIntegratedSaveState previousSupply;
        try
        {
            string slot = Path.Combine(storage, $"slot_{fixtureNumber:D3}");
            foreach (string source in Directory.EnumerateFiles(fixtureSlot, "*", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(slot, Path.GetRelativePath(fixtureSlot, source));
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(source, destination);
            }
            string section = Directory.EnumerateFiles(slot, "supplier.integrated.runtime.json", SearchOption.AllDirectories).Single();
            previousSupply = JsonUtility.FromJson<BistroBuilderSupplierIntegratedSaveState>(File.ReadAllText(section));
        }
        catch (Exception exception)
        {
            Finish(false, "Could not copy the prior 33-entry restaurant. " + exception.Message);
            yield break;
        }
        var oldQuotes = previousSupply.market.offerStates.ToDictionary(state => state.supplierOfferId);
        var addedOffers = market.CreateSnapshot().offerStates.Where(state => !oldQuotes.ContainsKey(state.supplierOfferId)).ToArray();
        if (!ManagementCheck(supply.Suppliers.Count == 30 && market.OfferCount == 371 &&
            addedOffers.Length == 62 && addedOffers.GroupBy(state => state.ingredientId).Count() == 31 &&
            addedOffers.GroupBy(state => state.ingredientId).All(group => group.Select(state => state.supplierId)
                .OrderBy(id => id).SequenceEqual(new[] { "supplier_hosteleria_express", "supplier_mercado_central" })) &&
            addedOffers.All(state => commercial.TryGetCommercialQuote(state.supplierOfferId, out var quote) &&
                quote.availableForNewOrders && quote.effectivePriceCents > 0),
            "The 31 added ingredients each have real purchase quotes from both starting suppliers")) yield break;

        float deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        if (!saves.TrySetStorage(new BistroBuilderFileSaveStorage(storage, new BistroBuilderJsonSaveSerializer(), 2, true),
                out error) || !saves.TryLoadSlot(fixtureNumber, out error)) { Finish(false, error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        var restored = market.CreateSnapshot().offerStates.ToDictionary(state => state.supplierOfferId);
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true && calendar.DayIndex == 5 && service.IsClosed &&
            menu.ItemCount == 33 && closing.TryGetSummary(5, out var lastDay) && lastDay.revenueCents == 14780 &&
            updated.All(dish => menu.TryGetItemSnapshot(dish.Id, out _)) && additions.All(id => !menu.TryGetItemSnapshot(id, out _)) &&
            restored.Count == 371 && oldQuotes.All(quote => restored.TryGetValue(quote.Key, out var state) &&
                JsonUtility.ToJson(state) == JsonUtility.ToJson(quote.Value)),
            "Existing saves keep their original 33-entry Carta, three stable dish IDs, closing and old supplier quotes")) yield break;
        endScreen.Hide();
        var oldMenu = new List<BistroBuilderMenuItemRuntimeState>();
        if (!menu.TryGetSnapshot(oldMenu, out error)) { Finish(false, error); yield break; }

        report.phase = "publishing the missing 24 entries into the existing Carta";
        if (!PressInterface("BBNav_Carta")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Platos")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        foreach (string id in additions)
        {
            var added = editor.TryAddDish(id);
            if (!added.Succeeded) { Finish(false, added.Message); yield break; }
        }
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("Guardar cambios")) yield break;
        yield return new WaitForSecondsRealtime(.35f);
        var newMenu = new List<BistroBuilderMenuItemRuntimeState>();
        if (!menu.TryGetSnapshot(newMenu, out error)) { Finish(false, error); yield break; }
        if (!ManagementCheck(newMenu.Select(item => item.DishId).Distinct().Count() == 57 &&
            additions.All(id => newMenu.Count(item => item.DishId == id) == 1) &&
            oldMenu.All(old => newMenu.Any(item => item.DishId == old.DishId && item.CurrentPriceCents == old.CurrentPriceCents)),
            "Adding the 24 dishes through Carta yields 57 unique entries and preserves the existing restaurant prices")) yield break;
        var carta = FindFirstObjectByType<BistroBuilderCartaView>();
        var search = carta.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "Buscar plato");
        search.text = "zamburiñas";
        search.onEndEdit.Invoke(search.text);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Capture("carta-zamburinas.png");
        carta.RequestClose();
        yield return null;

        report.phase = "serving the updated dishes and an added dish with existing stock";
        var meal = offer.CurrentMealService;
        var crew = new List<string>();
        schedule.CopyScheduledEmployeeIds(5, meal, crew);
        if (!closing.TryAdvanceToNextDay(out error)) { Finish(false, error); yield break; }
        foreach (string employee in crew)
            if (!schedule.TrySetScheduled(employee, 6, meal, true, out error)) { Finish(false, error); yield break; }
        var samples = new (string Id, string Station)[]
        {
            ("merluza_romana", "station.fryer"),
            ("dish_aceitunas_alinadas", "station.cold"),
            ("dish_fabada_asturiana", "station.range")
        };
        if (!EnableOnlyCycleDish(menu, samples[0].Id, out error)) { Finish(false, error); yield break; }
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.3f);
        if (!PressInterface("OpenRestaurantService")) yield break;
        if (!ManagementCheck(calendar.DayIndex == 6 && service.AcceptsNewCustomers, "The saved restaurant opens its next normal service")) yield break;
        spawner.StopForRuntimeLoad();
        var buffer = new List<BistroBuilderCanonicalOrder>();
        orders.CopyOrderSnapshotsTo(buffer);
        var knownOrders = new HashSet<string>(buffer.Select(order => order.OrderId));
        long revenue = 0;
        foreach (var sample in samples)
        {
            report.phase = $"serving {sample.Id}";
            if (!EnableOnlyCycleDish(menu, sample.Id, out error) ||
                !recipes.TryGetRecipeByDishId(sample.Id, out var recipe) ||
                !offer.TryEvaluateDish(sample.Id, meal, BistroBuilderServiceMode.TableService, out var available, out error))
            { Finish(false, error); yield break; }
            if (!ManagementCheck(available.IsOrderable, $"{sample.Id} is orderable")) yield break;
            var stock = new Dictionary<string, long>();
            if (!TryMeasureCycleStock(inventory, recipe, stock, out error) ||
                !spawner.TrySpawnExternalTableServiceGroup(1, out var group, out error)) { Finish(false, error); yield break; }
            var stations = new HashSet<string>();
            string groupId = BistroBuilderServiceOrderIdentityUtility.BuildGroupReference(group.GroupId);
            BistroBuilderFinanceTransactionRecord sale = null;
            BistroBuilderCanonicalOrder order = null;
            deadline = Time.realtimeSinceStartup + 105f;
            void RecordActiveStations()
            {
                if (kitchen.TryBuildSnapshot(out var state, out _))
                    foreach (var work in state.stations.SelectMany(station => station.tasks))
                        if (work.active && work.dishId == sample.Id) stations.Add(work.stationId);
            }
            kitchen.Changed += RecordActiveStations;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    orders.CopyOrderSnapshotsTo(buffer);
                    order = buffer.LastOrDefault(item => item.CustomerGroupReferenceId == groupId && !knownOrders.Contains(item.OrderId));
                    if (order != null && finance.TryGetTransactionByOperationId("sale_table_" + order.OrderId, out sale)) break;
                    yield return new WaitForSecondsRealtime(.2f);
                }
            }
            finally
            {
                kitchen.Changed -= RecordActiveStations;
            }
            if (!ManagementCheck(sale?.dayIndex == 6 && order.State == BistroBuilderCanonicalOrderState.Completed &&
                order.Lines.Count > 0 && order.Lines.All(line => line.DishId == sample.Id && line.PortionCount == 1 &&
                    line.State == BistroBuilderCanonicalOrderLineState.Consumed) &&
                stations.SetEquals(new[] { sample.Station, "station.plating" }) && sale.amountCents > 0,
                $"{sample.Id} is cooked, plated, served and charged ({sale?.amountCents} cents). Stations: {string.Join(", ", stations)}")) yield break;
            foreach (var ingredient in recipe.Ingredients)
            {
                if (!ingredient.TryGetCanonicalMilliUnits(out long quantity, out error)) { Finish(false, error); yield break; }
                stock[ingredient.Ingredient.IngredientId] -= quantity * order.Lines.Count;
            }
            if (!ManagementCheck(stock.All(entry => inventory.TryGetStockSnapshot(entry.Key, out var remaining) &&
                remaining.OnHandCanonicalMilliUnits == entry.Value), $"Exact recipe stock consumed for {sample.Id}")) yield break;
            knownOrders.Add(order.OrderId);
            revenue += sale.amountCents;
            Debug.Log($"BB_CARTA57|PAID|{sample.Id}|{sale.amountCents}");
        }

        report.phase = "closing and restoring the complete Carta";
        if (!PressInterface("RestaurantServiceMenu")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!PressInterface("OpenRestaurantServiceClosure")) yield break;
        yield return new WaitForSecondsRealtime(.30f);
        if (!PressInterface("INICIAR CIERRE")) yield break;
        deadline = Time.realtimeSinceStartup + 45f;
        while (closing.Phase != BistroBuilderEndOfDayPhase.SummaryReady && Time.realtimeSinceStartup < deadline) yield return null;
        if (!ManagementCheck(closing.TryGetSummary(6, out var summary) && summary.revenueCents == revenue &&
            summary.paidOrderCount == samples.Length && summary.abandonedGroupCount == 0,
            $"The next service reconciles {samples.Length} bills and {revenue} cents")) yield break;
        long balance = finance.CurrentBalanceCents;
        int ledgerEntries = finance.TransactionCount;
        if (!saves.TrySaveSlot(resultSlot, "Catálogo completo", out error)) { Finish(false, error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        if (saves.LastResult?.Succeeded != true || !saves.TryLoadSlot(resultSlot, out error))
        { Finish(false, "Could not save and load the complete Carta. " + error); yield break; }
        deadline = Time.realtimeSinceStartup + 35f;
        while (saves.IsBusy && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        if (!menu.TryGetSnapshot(newMenu, out error)) { Finish(false, error); yield break; }
        if (!ManagementCheck(!saves.IsBusy && saves.LastResult?.Succeeded == true && calendar.DayIndex == 6 &&
            newMenu.Select(item => item.DishId).Distinct().Count() == 57 && finance.CurrentBalanceCents == balance &&
            finance.TransactionCount == ledgerEntries && closing.TryGetSummary(6, out var restoredSummary) &&
            JsonUtility.ToJson(restoredSummary) == JsonUtility.ToJson(summary),
            "Reload retains the expanded Carta exactly once per dish and preserves cash and the closing")) yield break;
    }
}
