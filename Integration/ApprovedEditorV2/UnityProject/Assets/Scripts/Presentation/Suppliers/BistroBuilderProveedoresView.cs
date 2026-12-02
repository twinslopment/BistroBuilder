using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BistroBuilderProveedoresView : BistroBuilderManagementView
{
    private BistroBuilderSupplierAuthoringDatabase suppliers;
    private BistroBuilderIngredientAuthoringDatabase ingredients;
    private BistroBuilderSupplierMarketService market;
    private BistroBuilderSupplierCommercialIntelligenceService commercial;
    private BistroBuilderSupplierPurchaseOrderService orders;
    private BistroBuilderSupplierProgressionService progression;
    private BistroBuilderSupplierSmartPurchaseService smart;
    private BistroBuilderInventoryWarehouseService warehouse;
    private BistroBuilderSupplierPurchaseOrderSettings settings;
    private BistroBuilderSmartPurchaseReport report;
    private readonly List<BistroBuilderPurchaseOrderRecord> orderRows=new();
    private readonly HashSet<string> compared=new();
    private string supplierId="",offerId="",orderId="",ingredientId="",query="";
    private int section,access,sort,statusFilter,quantity=1,orderPage,catalogPage;
    private bool allCatalog;
    private BistroBuilderSmartPurchaseStrategy strategy;
    private long reportRevision;
    private static readonly string[] Sections={"Proveedores","Catálogo","Compra inteligente","Pedidos"};
    public int Section=>section;
    public string SelectedSupplierId=>supplierId;
    public string SelectedOrderId=>orderId;
    public string SelectedOfferId=>offerId;
    public BistroBuilderSmartPurchaseReport SmartReport=>report;
    public bool ReportIsStale=>report!=null&&reportRevision!=Revision;
    protected override long Revision {get{unchecked{return (market?.MarketRevision??0)*397+(commercial?.CommercialRevision??0)*997+(orders?.OrdersRevision??0)*100003+(progression?.ProgressionRevision??0)*1999+(warehouse?.InventoryService?.RuntimeRevision??0)*1009+(warehouse?.PlanningService?.PolicyRevision??0)*1000033+(warehouse?.PlanningService?.RuntimeRevision??0)*1000037+(orders?.CurrentGameDay??0);}}}
    public void Configure(Action onClosed)
    {
        suppliers=Resources.Load<BistroBuilderSupplierAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.SupplierAuthoringResourcePath);
        ingredients=Resources.Load<BistroBuilderIngredientAuthoringDatabase>(BistroBuilderSupplierCommercialIntelligenceService.IngredientAuthoringResourcePath);
        settings=Resources.Load<BistroBuilderSupplierPurchaseOrderSettings>(BistroBuilderSupplierPurchaseOrderService.SettingsResourcePath);
        market=Find<BistroBuilderSupplierMarketService>();commercial=Find<BistroBuilderSupplierCommercialIntelligenceService>();orders=Find<BistroBuilderSupplierPurchaseOrderService>();
        progression=Find<BistroBuilderSupplierProgressionService>();smart=Find<BistroBuilderSupplierSmartPurchaseService>();warehouse=Find<BistroBuilderInventoryWarehouseService>();
        Initialize("Proveedores",onClosed);
    }
    public void SetSection(int value){Navigate(()=>{section=Mathf.Clamp(value,0,3);query="";});Invalidate();}
    public void ShowIngredient(string id){ingredientId=id;section=1;query="";offerId="";catalogPage=0;Invalidate();}
    public void ShowOrder(string id){orderId=id;section=3;Invalidate();}
    protected override void Draw()
    {
        Sidebar(Sections,section,SetSection,new[]{"supplier","inventory","rules","history"});Heading(Sections[section],section==0?"Buenos ingredientes empiezan por una buena relación.":section==1?"Compara formatos y prepara tus pedidos.":section==2?"Compara propuestas. Tú decides qué compras.":"De borrador a entrega, con todo a la vista.");
        if(suppliers==null||ingredients==null||orders==null||!orders.IsInitialized){Para(body,"Sin datos","No está disponible el sistema de proveedores.",280,120,920,100,24,Ivory);return;}
        orders.CopyOrders(orderRows);
        if(section==0)DrawSuppliers();else if(section==1)DrawCatalog();else if(section==2)DrawSmart();else DrawOrders();
    }
    private List<BistroBuilderSupplierAuthoringRecord> SupplierRows()=>suppliers.Suppliers.Where(s=>s!=null&&s.isActive&&(s.displayName+" "+Human(s.catalogFlags.ToString())).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0&&(access==0||(access==1?progression.IsSupplierUnlocked(s.SupplierId):!progression.IsSupplierUnlocked(s.SupplierId)))).OrderBy(s=>sort==1?s.defaultLeadTimeGameHours:sort==2?-s.reliabilityValue:0).ThenBy(s=>s.displayName).ToList();
    private BistroBuilderSupplierAuthoringRecord Supplier(string id)=>suppliers.TryGetSupplier(id,out var s)?s:null;
    private string SupplierName(string id)=>Supplier(id)?.displayName??id;
    private string AccessReason(string id){progression.TryGetSupplierAccess(id,out var a);return a==null?"Acceso sin resolver":a.isUnlocked?"Disponible":a.summary+"\n"+string.Join("\n",a.conditions.Where(c=>c!=null).Select(c=>c.reasonText));}
    private void DrawSuppliers()
    {
        var rows=SupplierRows();if(!rows.Any(s=>s.SupplierId==supplierId))supplierId=rows.FirstOrDefault()?.SupplierId??"";
        var sheet=Tray(body,"Proveedores del restaurante",260,82,632,442,"supplier");Input(sheet,"Buscar proveedor o tipo",query,12,12,299,s=>{query=s;Invalidate();});
        Dropdown(sheet,"Acceso",new[]{"Todos","Disponibles","Bloqueados"},access,321,12,143,i=>{access=i;Invalidate();});Dropdown(sheet,"Orden comercial",new[]{"Nombre","Plazo","Fiabilidad"},sort,473,12,144,i=>{sort=i;Invalidate();});
        var list=Scroll(sheet,"Lista de proveedores",2,58,625,290,Math.Max(290,rows.Count*87));
        for(int i=0;i<rows.Count;i++){var s=rows[i];bool unlocked=progression.IsSupplierUnlocked(s.SupplierId);var b=Button(list,"Proveedor "+s.SupplierId,"",0,i*87,617,86,()=>{supplierId=s.SupplierId;Invalidate();},supplierId==s.SupplierId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
        Logo(b,s,14,16,50);Label(b,"Nombre",s.displayName,78,7,351,28,22,Ink,bold:true);Label(b,"Condiciones",BistroBuilderSupplierPlayerUiFormat.Hours(s.defaultLeadTimeGameHours)+" · "+BistroBuilderSupplierPlayerUiFormat.Reliability(s.reliabilityTier),78,39,380,25,16,GoldInk);
        Pill(b,unlocked?"Disponible":"Bloqueado",468,12,136,unlocked);Check(b,"Comparar "+s.SupplierId,"Comparar",compared.Contains(s.SupplierId),465,47,139,()=>{if(!compared.Remove(s.SupplierId)&&compared.Count<3)compared.Add(s.SupplierId);Invalidate();});}
        if(rows.Count==0)Para(list,"Sin proveedores","No hay proveedores con estos filtros.",22,45,575,90,24,Ink);
        Label(sheet,"Contador",rows.Count+" proveedores",14,359,260,30,15,GoldInk);Button(sheet,"Comparar condiciones","Comparar ("+compared.Count+")",401,355,215,34,CompareSuppliers,ButtonStyle.Paper,compared.Count>=2,17);
        var detail=Tray(body,"Ficha del proveedor",906,82,354,442,"rules");var current=Supplier(supplierId);if(current==null){Para(detail,"Selecciona","Elige un proveedor para consultar sus condiciones.",20,40,310,100,23,Ink);return;}
        var content=Scroll(detail,"Condiciones comerciales",2,3,347,326,640);Logo(content,current,20,15,66);Para(content,"Nombre",current.displayName,102,15,220,72,25,Ink,true);
        Para(content,"Descripción",current.description,20,104,305,99,18);
        Para(content,"Condiciones",Terms(current),20,216,305,220,20,Ink);
        Para(content,"Acceso",AccessReason(current.SupplierId),20,454,305,150,18);
        Button(detail,"Abrir catálogo","Ver catálogo →",16,350,319,35,()=>{ingredientId="";offerId="";query="";section=1;Invalidate();},ButtonStyle.Gold,progression.IsSupplierUnlocked(supplierId));
    }
    private void Logo(RectTransform p,BistroBuilderSupplierAuthoringRecord supplier,float x,float y,float w)
    {if(supplier?.logo!=null){var r=Place(p,"Marca del proveedor",x,y,w,w).gameObject.AddComponent<Image>();r.sprite=supplier.logo;r.preserveAspect=true;r.raycastTarget=false;}else Icon(p,"supplier",x+7,y+7,w-14,GoldInk);}
    private static string Package(string id,long micro) =>
        "Paquete de "+BistroBuilderCookingUnits.Format(BistroBuilderCookingUnits.FromCanonicalMicro(id,micro));
    private static string PricePerCookingUnit(long cents,string id,long micro)
    {
        decimal units=BistroBuilderCookingUnits.FromCanonicalMicro(id,micro);
        return units>0?(cents/100m/units).ToString("0.00",CultureInfo.GetCultureInfo("es-ES"))+" € por unidad":"—";
    }
    private static string Human(string value)=>BistroBuilderSupplierPlayerUiFormat.HumanizeFlagsText(value);
    private string Overstock(string ingredientId,long microunits)=>BistroBuilderCookingUnits.Format(BistroBuilderCookingUnits.FromCanonicalMicro(ingredientId,microunits));
    private static string Terms(BistroBuilderSupplierAuthoringRecord s)=>"Fiabilidad: "+BistroBuilderSupplierPlayerUiFormat.Reliability(s.reliabilityTier)+"\nPlazo: "+BistroBuilderSupplierPlayerUiFormat.Hours(s.defaultLeadTimeGameHours)+"\nPedido mínimo: "+Money(s.minimumOrderValueCents)+"\nPortes: "+Money(s.shippingCostCents)+(s.freeShippingEnabled?"\nGratis desde "+Money(s.freeShippingThresholdCents):"")+"\n"+Human(s.catalogFlags.ToString());
    private void CompareSuppliers()
    {var card=Dialog("Comparar condiciones comerciales",950,450);var list=Scroll(card,"Comparativa comercial",17,54,916,375,470);float width=906f/compared.Count;int i=0;foreach(var id in compared){var s=Supplier(id);if(s==null)continue;var col=Box(list,"Condiciones "+id,i++*width,0,width-10,455,8,Cream,Paper,Brass);Para(col,"Nombre",s.displayName,15,10,width-40,80,24,Ink,true);Para(col,"Condiciones",Terms(s),15,105,width-40,310,20,Ink);} }
    private sealed class OfferRow
    {public BistroBuilderSupplierAuthoringRecord supplier;public BistroBuilderSupplierBaseOfferAuthoringRecord offer;public BistroBuilderIngredientAuthoringRecord ingredient;public BistroBuilderCommercialPackageAuthoringRecord package;public BistroBuilderSupplierCommercialQuote quote;}
    private List<OfferRow> Offers(bool allSuppliers=false)
    {
        var result=new List<OfferRow>();foreach(var s in suppliers.Suppliers)
        {if(s==null||!s.isActive||(!allSuppliers&&!allCatalog&&ingredientId==""&&supplierId!=""&&s.SupplierId!=supplierId))continue;
        foreach(var o in s.baseOffers??new())
        {if(o==null||!o.isActive||BistroBuilderCookingUnits.IsPrepared(o.ingredientId)||(!allSuppliers&&ingredientId!=""&&o.ingredientId!=ingredientId)||!ingredients.TryGetIngredient(o.ingredientId,out var ing)||ing==null||!ing.isActive)continue;
        var pack=ing.commercialPackages?.FirstOrDefault(p=>p!=null&&p.isActive&&p.PackageFormatId==o.packageFormatId);
        if(pack==null||!commercial.TryGetCommercialQuote(o.SupplierOfferId,out var q)||q==null)continue;
        if(!allSuppliers&&(ing.displayNameSnapshot+" "+s.displayName+" "+pack.displayName).IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
        result.Add(new(){supplier=s,offer=o,ingredient=ing,package=pack,quote=q});}}
        return result.OrderBy(o=>o.ingredient.displayNameSnapshot).ThenBy(o=>o.quote.effectivePriceCents).ThenBy(o=>o.offer.SupplierOfferId).ToList();
    }
    private void DrawCatalog()
    {
        const int offersPerPage = 3;
        if (supplierId == "")
            supplierId = suppliers.Suppliers.FirstOrDefault(s => s != null && s.isActive &&
                progression.IsSupplierUnlocked(s.SupplierId))?.SupplierId ?? "";

        var rows = Offers();
        int selected = rows.FindIndex(row => row.offer.SupplierOfferId == offerId);
        if (selected < 0 && rows.Count > 0)
        {
            SelectCatalogOffer(rows[0]);
            selected = 0;
        }
        else if (rows.Count == 0)
        {
            offerId = "";
            quantity = 1;
        }

        bool singleIngredient = ingredientId != "";
        var sheet = Tray(body, singleIngredient ? "Ofertas del ingrediente" : "Catálogo de ofertas", 260, 82, 632, 442, "inventory");
        Input(sheet, "Buscar producto o formato", query, 14, 12, 333, text => { query = text; catalogPage = 0; Invalidate(); });
        var suppliersForFilter = suppliers.Suppliers.Where(s => s != null && s.isActive).ToList();
        string[] supplierOptions = new[] { "Todos los proveedores" }.Concat(suppliersForFilter.Select(s => s.displayName)).ToArray();
        int filter = allCatalog || singleIngredient ? 0 : suppliersForFilter.FindIndex(s => s.SupplierId == supplierId) + 1;
        Dropdown(sheet, "Proveedor del catálogo", supplierOptions, filter, 360, 12, 256, index =>
        {
            allCatalog = index == 0;
            if (index > 0) supplierId = suppliersForFilter[index - 1].SupplierId;
            ingredientId = "";
            offerId = "";
            catalogPage = 0;
            Invalidate();
        });

        string subject = allCatalog ? "Todos los productos" : SupplierName(supplierId);
        if (singleIngredient && ingredients.TryGetIngredient(ingredientId, out var ingredient))
            subject = ingredient.displayNameSnapshot;
        Label(sheet, "Selección de catálogo", subject, 14, 53, 420, 36, 24, Ink, bold: true);
        string count = rows.Count == 1 ? "1 oferta" : $"{rows.Count} ofertas";
        Label(sheet, "Contador", count, 457, 54, 158, 34, 16, GoldInk, TextAlignmentOptions.MidlineRight);
        Box(sheet, "Separador de ofertas", 14, 92, 602, 1, 0, Brass, Brass);

        catalogPage = Math.Max(0, selected / offersPerPage);
        int pageCount = (rows.Count + offersPerPage - 1) / offersPerPage;
        var list = Place(sheet, "Ofertas comerciales", 14, 103, 602, 244);
        if (rows.Count == 0)
        {
            var empty = Box(list, "Sin ofertas", 0, 0, 602, 117, 8, Cream, Paper, Brass);
            Icon(empty, "search", 17, 18, 24, GoldInk);
            Label(empty, "Estado vacío", "No hay ofertas con estos filtros", 55, 11, 523, 36, 22, Ink, bold: true);
            Para(empty, "Ayuda", "Prueba otra búsqueda o cambia el proveedor.", 55, 52, 518, 37, 17);
        }
        else
        {
            float height = rows.Count <= 2 ? 104 : 73;
            int first = catalogPage * offersPerPage;
            int last = Math.Min(first + offersPerPage, rows.Count);
            for (int i = first; i < last; i++)
                DrawCatalogOffer(list, rows[i], singleIngredient, (i - first) * (height + 9), height);
        }

        if (pageCount > 1)
        {
            Button(sheet, "Ofertas anteriores", "‹", 14, 353, 35, 33,
                () => SelectCatalogOffer(rows[(catalogPage - 1) * offersPerPage]), ButtonStyle.Paper, catalogPage > 0, 21);
            Label(sheet, "Página de ofertas", $"Página {catalogPage + 1} de {pageCount}", 54, 353, 112, 33, 15, Ink, TextAlignmentOptions.Center);
            Button(sheet, "Más ofertas", "›", 171, 353, 35, 33,
                () => SelectCatalogOffer(rows[(catalogPage + 1) * offersPerPage]), ButtonStyle.Paper, catalogPage + 1 < pageCount, 21);
        }

        if (singleIngredient || !allCatalog)
            Button(sheet, "Todos los proveedores", "Ver catálogo completo →", 395, 353, 221, 33,
                () => { supplierId = ""; query = ""; CompareAllCatalog(); }, ButtonStyle.Paper, textSize: 16);

        var detail = Tray(body, "Ficha del producto", 906, 82, 354, 442, "inventory");
        if (selected < 0)
        {
            Para(detail, "Sin selección", "Elige una oferta para ver su ficha.", 16, 15, 320, 72, 20, Ink);
            return;
        }
        DrawProductCard(detail, rows[selected]);
    }

    private void SelectCatalogOffer(OfferRow row)
    {
        offerId = row.offer.SupplierOfferId;
        quantity = Math.Max(1, row.offer.minimumPackageCount);
        Invalidate();
    }

    private void DrawCatalogOffer(RectTransform list, OfferRow row, bool singleIngredient, float y, float height)
    {
        bool selected = row.offer.SupplierOfferId == offerId;
        var shadow = new Color(.26f, .17f, .10f, .12f);
        Box(list, "Sombra de la oferta", 1, y + 3, 600, height, 7, shadow, shadow);
        var card = Button(list, "Oferta " + row.offer.SupplierOfferId, "", 0, y, 602, height,
            () => SelectCatalogOffer(row), selected ? ButtonStyle.SelectedPaper : ButtonStyle.Paper);

        const float logoSize = 36;
        const float textX = 64;
        const float textWidth = 257;
        float top = (height - 57) / 2;
        float nameTop = singleIngredient ? top : (height - 67) / 2;
        Logo(card, row.supplier, 17, (height - logoSize) / 2, logoSize);
        string supplier = row.supplier.displayName;
        string pack = Package(row.offer.ingredientId, row.package.netQuantityMicrounits);
        var name = Label(card, "Nombre de la oferta", singleIngredient ? supplier : row.ingredient.displayNameSnapshot,
            textX, nameTop, textWidth, 29, 22, Ink, bold: true);
        name.enableAutoSizing = true;
        name.fontSizeMin = 17 * unit;
        name.fontSizeMax = 22 * unit;
        if (!singleIngredient)
        {
            var supplierName = Label(card, "Proveedor de la oferta", supplier, textX, nameTop + 29, textWidth, 20, 16, Ink);
            supplierName.enableAutoSizing = true;
            supplierName.fontSizeMin = 13 * unit;
            supplierName.fontSizeMax = 16 * unit;
        }
        float formatTop = singleIngredient ? top + 32 : nameTop + 48;
        var format = Label(card, "Formato de la oferta", pack,
            textX, formatTop, textWidth, singleIngredient ? 24 : 19, singleIngredient ? 16 : 14, GoldInk);
        format.enableAutoSizing = true;
        format.fontSizeMin = 13 * unit;
        format.fontSizeMax = (singleIngredient ? 16 : 14) * unit;

        Box(card, "Separador de precio", 332, 12, 1, height - 24, 0, Brass, Brass);
        Label(card, "Precio de la oferta", Money(row.quote.effectivePriceCents), 347, top, 111, 32, 24, Ink, bold: true);
        string priceNote = row.quote.hasActivePromotion
            ? "−" + (row.quote.discountBasisPoints / 100m).ToString("0.#", Spanish) + " %"
            : "Por paquete";
        Label(card, "Tipo de precio", priceNote, 347, top + 33, 111, 23, 15, GoldInk);

        bool unlocked = progression.IsSupplierUnlocked(row.supplier.SupplierId);
        string status = CatalogAvailability(row.quote.availability, unlocked);
        Pill(card, status, 469, (height - 24) / 2, 102, unlocked && row.quote.availability == BistroBuilderSupplierOfferAvailability.Disponible);
        Label(card, "Abrir ficha", "›", 578, (height - 28) / 2, 17, 28, 22, selected ? Ink : GoldInk, TextAlignmentOptions.Center);
    }

    private static string CatalogAvailability(BistroBuilderSupplierOfferAvailability availability, bool unlocked)
    {
        if (!unlocked) return "Bloqueado";
        return availability switch
        {
            BistroBuilderSupplierOfferAvailability.StockLimitado => "Stock limitado",
            BistroBuilderSupplierOfferAvailability.TemporalmenteAgotado => "Agotado",
            _ => "Disponible"
        };
    }

    private void DrawProductCard(RectTransform detail, OfferRow current)
    {
        const float photoSize = 190;
        const float detailsX = 217;
        const float detailsWidth = 120;
        var ingredient = current.ingredient;
        var offer = current.offer;
        var quote = current.quote;
        var title = Label(detail, "Ingrediente", ingredient.displayNameSnapshot, 15, 7, 322, 43, 26, Ink, bold: true);
        title.textWrappingMode = TextWrappingModes.Normal;

        var sprite = ingredient.displayImage;
        if (sprite != null)
        {
            var shadow = new Color(.26f, .17f, .10f, .14f);
            Box(detail, "Sombra de la fotografía", 16, 61, photoSize, photoSize, 7, shadow, shadow);
            var tile = Button(detail, "Ampliar foto del ingrediente", "", 14, 57, photoSize, photoSize,
                () => ShowIngredientPhoto(ingredient), ButtonStyle.Paper);
            PlaceIngredientPhoto(tile, "Foto del ingrediente", sprite, 3, 3, photoSize - 6);
            var badge = Box(tile, "Ampliación", photoSize - 88, photoSize - 35, 81, 28, 6, Stone, Coal, Edge);
            Icon(badge, "search", 7, 6, 16, Ivory);
            Label(badge, "Etiqueta", "Ver foto", 27, 0, 49, 28, 14, Ivory);
        }
        else
        {
            var tile = Box(detail, "Sin fotografía", 14, 57, photoSize, photoSize, 7, Paper, Cream, Brass);
            Icon(tile, "inventory", 69, 53, 52, GoldInk);
            Label(tile, "Marcador", "Sin fotografía", 10, 112, photoSize - 20, 32, 16, GoldInk, TextAlignmentOptions.Center);
        }

        var price = Box(detail, "Importe por paquete", detailsX, 57, detailsWidth, 67, 8, Cream, Paper, Brass);
        Label(price, "Precio", Money(quote.effectivePriceCents), 8, 2, 104, 35, 24, Ink, bold: true);
        Para(price, "Precio normalizado", PricePerCookingUnit(quote.effectivePriceCents, offer.ingredientId,
            current.package.netQuantityMicrounits), 8, 36, 104, 28, 14);
        var format = Label(detail, "Formato de compra", Package(offer.ingredientId, current.package.netQuantityMicrounits),
            detailsX, 127, detailsWidth, 25, 16, Ink, bold: true);
        format.enableAutoSizing = true;
        format.fontSizeMin = 12 * unit;
        format.fontSizeMax = 16 * unit;
        Para(detail, "Proveedor", current.supplier.displayName, detailsX, 152, detailsWidth, 37, 15, Ink);

        bool unlocked = progression.IsSupplierUnlocked(current.supplier.SupplierId);
        string status = CatalogAvailability(quote.availability, unlocked);
        Pill(detail, status, detailsX, 191, detailsWidth, unlocked && quote.availability == BistroBuilderSupplierOfferAvailability.Disponible);
        Button(detail, "Condiciones del producto", "Condiciones", detailsX, 221, detailsWidth, 26,
            () => ShowProductConditions(current, status), ButtonStyle.Paper, textSize: 15);

        Box(detail, "Separador de compra", 14, 255, 323, 1, 0, Brass, Brass);
        Button(detail, "Reducir paquetes", "−", 15, 266, 40, 32,
            () => { quantity = Math.Max(Math.Max(1, offer.minimumPackageCount), quantity - Math.Max(1, offer.orderIncrement)); Invalidate(); },
            ButtonStyle.Paper);
        Label(detail, "Paquetes", quantity == 1 ? "1 paquete" : $"{quantity} paquetes", 63, 266, 135, 32, 19, Ink, TextAlignmentOptions.Center);
        Button(detail, "Aumentar paquetes", "+", 204, 266, 40, 32, () =>
        {
            int min = Math.Max(1, offer.minimumPackageCount);
            int step = Math.Max(1, offer.orderIncrement);
            quantity = Math.Min(min + (9999 - min) / step * step, quantity + step);
            Invalidate();
        }, ButtonStyle.Paper);
        Button(detail, "Editar paquetes", "Editar", 255, 266, 81, 32, () => EditPackCount(current), ButtonStyle.Paper, textSize: 16);
        Button(detail, "Añadir al borrador", "Añadir al borrador →", 15, 307, 321, 35,
            () => AddOffer(current), ButtonStyle.Gold, quote.availableForNewOrders && unlocked);
        Button(detail, "Comparar precio ingrediente", "Comparar este ingrediente", 15, 350, 321, 35,
            () => CompareIngredient(current), ButtonStyle.Paper, textSize: 17);
    }

    private void PlaceIngredientPhoto(RectTransform parent, string name, Sprite sprite, float x, float y, float side)
    {
        var photo = Place(parent, name, x, y, side, side).gameObject.AddComponent<Image>();
        photo.sprite = sprite;
        photo.preserveAspect = true;
        photo.raycastTarget = false;
    }

    private void ShowIngredientPhoto(BistroBuilderIngredientAuthoringRecord ingredient)
    {
        var card = Dialog(ingredient.displayNameSnapshot, 490, 512);
        var frame = Box(card, "Marco de fotografía", 17, 52, 456, 448, 8, Cream, Paper, Brass);
        PlaceIngredientPhoto(frame, "Foto ampliada del ingrediente", ingredient.displayImage, 7, 3, 442);
    }

    private void ShowProductConditions(OfferRow current, string status)
    {
        var offer = current.offer;
        var quote = current.quote;
        var card = Dialog("Condiciones de compra", 744, quote.hasActivePromotion ? 407 : 350);
        Para(card, "Ingrediente", current.ingredient.displayNameSnapshot, 20, 52, 704, 40, 24, Ink, true);
        var purchase = Box(card, "Condiciones del paquete", 18, 102, 347, 226, 9, Cream, Paper, Brass);
        Label(purchase, "Cabecera", "Formato y disponibilidad", 14, 7, 319, 34, 20, Ink, bold: true);
        string pack = Package(offer.ingredientId, current.package.netQuantityMicrounits);
        Para(purchase, "Compra", $"{pack}\n{Money(quote.effectivePriceCents)} por paquete\n" +
            $"Mínimo {offer.minimumPackageCount} · incremento {offer.orderIncrement}\nDisponibilidad {status}",
            14, 42, 319, 143, 18, Ink);
        var supplier = Box(card, "Información del proveedor", 378, 102, 348, 226, 9, Cream, Paper, Brass);
        Para(supplier, "Proveedor", current.supplier.displayName, 14, 7, 320, 42, 20, Ink, true);
        Para(supplier, "Condiciones", Terms(current.supplier), 14, 50, 320, 161, 17, Ink);
        if (quote.hasActivePromotion)
            Para(card, "Promoción", $"Promoción hasta el día {quote.promotionEndGameDayExclusive - 1} · {quote.reasonText}",
                20, 336, 704, 56, 16, GoldInk);
    }
    private void CompareAllCatalog(){allCatalog=true;ingredientId="";section=1;catalogPage=0;Invalidate();}
    private void EditPackCount(OfferRow o)
    {var card=Dialog("Paquetes de compra",500,265);Para(card,"Regla","Mínimo "+o.offer.minimumPackageCount+" · incremento "+o.offer.orderIncrement,24,57,452,52,21,Ink);var input=Input(card,"Número de paquetes",quantity.ToString(),24,118,452);modalError=Label(card,"Validación","",24,160,452,34,16,GoldInk);Button(card,"Aplicar paquetes","Aplicar",266,208,210,35,()=>{if(!int.TryParse(input.text,out int n)||n<Math.Max(1,o.offer.minimumPackageCount)||n>9999||(n-Math.Max(1,o.offer.minimumPackageCount))%Math.Max(1,o.offer.orderIncrement)!=0){ModalFailure("La cantidad debe respetar el mínimo y el incremento.");return;}quantity=n;DismissModal();Invalidate();},ButtonStyle.Gold);}
    private void AddOffer(OfferRow o)
    {
        if(!progression.IsSupplierUnlocked(o.supplier.SupplierId)){message=AccessReason(o.supplier.SupplierId);Invalidate();return;}
        orders.CopyOrders(orderRows);var draft=orderRows.LastOrDefault(r=>r.supplierId==o.supplier.SupplierId&&r.IsEditable);
        string error="";if(draft==null&&!progression.TryCreatePlayerDraft(o.supplier.SupplierId,out draft,out error)){message=error;Invalidate();return;}
        if(!orders.TrySetDraftLine(draft.purchaseOrderId,o.offer.SupplierOfferId,quantity,out var result,out error)){message=error;Invalidate();return;}
        orderId=result.purchaseOrderId;message="Añadido al borrador "+result.displayCode+". Confirma la compra desde Pedidos.";Invalidate();
    }
    private void CompareIngredient(OfferRow current)
    {var rows=Offers(true).Where(o=>o.ingredient.IngredientId==current.ingredient.IngredientId&&o.ingredient.canonicalUnitSnapshot==current.ingredient.canonicalUnitSnapshot).OrderBy(o=>(decimal)o.quote.effectivePriceCents/Math.Max(1,o.package.netQuantityMicrounits)).ToList();
    var card=Dialog("Comparar el mismo ingrediente",870,440);var list=Scroll(card,"Precios comparables",18,55,834,357,Math.Max(357,rows.Count*93));
    for(int i=0;i<rows.Count;i++){var o=rows[i];var b=Button(list,"Precio "+o.offer.SupplierOfferId,"",0,i*93,824,90,()=>{supplierId=o.supplier.SupplierId;ingredientId=o.ingredient.IngredientId;offerId=o.offer.SupplierOfferId;quantity=Math.Max(1,o.offer.minimumPackageCount);DismissModal();Invalidate();},ButtonStyle.Paper);
    Label(b,"Proveedor",o.supplier.displayName,16,5,490,31,23,Ink,bold:true);Label(b,"Formato",Package(o.offer.ingredientId,o.package.netQuantityMicrounits)+" · "+Money(o.quote.effectivePriceCents),16,41,490,27,18,GoldInk);Para(b,"Normalizado",PricePerCookingUnit(o.quote.effectivePriceCents,o.offer.ingredientId,o.package.netQuantityMicrounits),521,12,285,64,21,Ink);}}
    public void RefreshAnalysis(){if(!smart.TryBuildRecommendations(out report,out var error)){message=error;report=null;}else{strategy=report.recommendedStrategy;reportRevision=Revision;message="Análisis actualizado con los datos actuales.";}Invalidate();}
    private void DrawSmart()
    {
        Button(body,"Actualizar análisis","Actualizar análisis",1027,22,184,33,RefreshAnalysis,ButtonStyle.Paper,textSize:17);
        var plan=report?.plans.FirstOrDefault(p=>p.strategy==strategy);var sheet=Tray(body,"Propuesta "+(strategy==BistroBuilderSmartPurchaseStrategy.Equilibrado?"equilibrada":strategy==BistroBuilderSmartPurchaseStrategy.Ahorrar?"de ahorro":"urgente"),260,82,694,442,"rules");
        TableHeader(sheet,new[]{"Ingrediente / proveedor","Compra propuesta","Riesgo","Subtotal"},new float[]{0,275,455,560},0,690);
        var recs=plan?.ingredients??new List<BistroBuilderSmartPurchaseIngredientRecommendation>();var list=Scroll(sheet,"Propuesta completa",2,32,687,319,Math.Max(319,recs.Count*79));
        for(int i=0;i<recs.Count;i++){var r=recs[i];var c=r.selected;var b=Button(list,"Recomendación "+r.ingredientId,"",0,i*79,679,78,()=>Recommendation(r),ButtonStyle.Paper);
        Label(b,"Ingrediente",r.ingredientDisplayName,12,5,257,31,21,Ink,bold:true);Label(b,"Proveedor",c?.supplierDisplayName??"Sin compra propuesta",12,41,257,24,14,GoldInk);
        Para(b,"Compra",c!=null?c.packageCount+" paquetes · "+BistroBuilderCookingUnits.Format(BistroBuilderCookingUnits.FromCanonicalMicro(c.ingredientId,c.purchasedMicrounits)):"Sin propuesta",286,11,168,57,17,Ink);Pill(b,BistroBuilderSupplierPlayerUiFormat.Risk(c?.stockoutRisk??r.currentRisk),465,24,90,false);Label(b,"Subtotal",c!=null?Money(c.lineSubtotalCents):"—",571,0,95,78,19,Ink);}
        if(recs.Count==0)Para(list,"Sin análisis",report==null?"Prepara una propuesta con el stock, consumo, pedidos y ofertas actuales.":"No hay ingredientes que requieran una compra.",30,58,620,130,25,Ink);
        Label(sheet,"Antigüedad",report==null?"Análisis pendiente":ReportIsStale?"Datos modificados · actualiza el análisis":"Análisis del día "+report.gameDay,14,359,420,30,15,GoldInk);
        Button(sheet,"Datos utilizados","Datos utilizados",527,357,147,31,ReportData,ButtonStyle.Paper,report!=null,15);
        var side=Tray(body,"Preparar compra",968,82,292,442,"rules");
        if(report==null){Para(side,"Preparar","El análisis compara tres estrategias sin comprar ni modificar el almacén.",18,30,252,130,23,Ink);return;}
        for(int i=0;i<report.plans.Count;i++){var p=report.plans[i];var b=Button(side,"Estrategia "+p.strategy,"",12,12+i*66,266,59,()=>{strategy=p.strategy;Invalidate();},p.strategy==strategy?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
        Label(b,"Nombre",p.strategy.ToString()+(p.strategy==report.recommendedStrategy?" · Sugerida":""),10,3,245,25,18,Ink,bold:true);Label(b,"Coste",Money(p.totalCents)+" · "+p.supplierCount+" proveedores",10,29,245,25,15,GoldInk);}
        if(plan==null)return;
        Para(side,"Desglose","Producto "+Money(plan.subtotalCents)+"\nPortes "+Money(plan.shippingCents),15,218,257,57,18);
        Label(side,"Total estimado","Total estimado",15,285,257,25,16,GoldInk);Label(side,"Total",Money(plan.totalCents),15,310,257,42,30,Ink);
        Button(side,"Revisar borradores","Revisar "+plan.supplierCount+" borradores",14,354,262,35,()=>ReviewPlan(plan),ButtonStyle.Gold,!ReportIsStale&&plan.ingredientsRecommended>0&&!plan.containsMinimumOrderGap,17);
    }
    private void ReportData(){if(report==null)return;var card=Dialog("Datos del análisis",770,440);var list=Scroll(card,"Fuentes y diagnósticos",20,57,730,358,560);Para(list,"Datos","Día "+report.gameDay+"\nInventario: "+(report.inventoryResolved?"Resuelto":"No resuelto")+"\nPrevisión de consumo: "+(report.forecastResolved?"Resuelta":"No resuelta")+"\nPolítica de stock: "+(report.policyResolved?"Resuelta":"No resuelta")+"\nIngredientes: "+report.ingredientFactsResolved+" / "+report.canonicalIngredientCount+"\nOfertas evaluadas: "+report.offersEvaluated+"\n\n"+report.recommendedReason+"\n"+string.Join("\n",report.diagnostics),15,5,690,540,21,Ink);}
    private void Recommendation(BistroBuilderSmartPurchaseIngredientRecommendation r)
    {var card=Dialog("Detalle de recomendación",830,460);var all=new List<BistroBuilderSmartPurchaseCandidate>();if(r.selected!=null)all.Add(r.selected);all.AddRange(r.alternatives??new());var list=Scroll(card,"Alternativas",20,57,790,376,Math.Max(376,110+all.Count*145));Para(list,"Datos",r.ingredientDisplayName+"\n"+string.Join(" · ",r.reasons??new()),12,0,755,100,22,Ink);for(int i=0;i<all.Count;i++){var c=all[i];Para(list,"Alternativa "+i,c.supplierDisplayName+" · "+c.packageCount+" paquetes · "+BistroBuilderCookingUnits.Format(BistroBuilderCookingUnits.FromCanonicalMicro(c.ingredientId,c.purchasedMicrounits))+" · "+Money(c.lineSubtotalCents)+"\nPlazo: "+BistroBuilderSupplierPlayerUiFormat.Hours(c.leadTimeGameHours)+" · Riesgo: "+BistroBuilderSupplierPlayerUiFormat.Risk(c.stockoutRisk)+"\nRiesgo de merma: "+(c.wasteRisk01*100).ToString("0.#")+" % · Exceso previsto: "+Overstock(r.ingredientId,c.projectedOverstockMicrounits)+"\n"+string.Join(" · ",c.reasons??new()),12,110+i*145,755,137,19,Ink);}}
    private void ReviewPlan(BistroBuilderSmartPurchasePlan plan)
    {if(ReportIsStale){message="Actualiza el análisis antes de preparar borradores.";Invalidate();return;}
    Confirm("Preparar borradores","Se crearán "+plan.supplierCount+" borradores por un total estimado de "+Money(plan.totalCents)+". No se compra ni se carga Caja hasta las fases correspondientes. Revisa y confirma cada pedido en Pedidos.","Crear borradores",()=>{if(ReportIsStale){ModalFailure("Los datos han cambiado. Actualiza el análisis.");return;}if(!smart.TryCreateDraftFromPlan(plan,out var created,out var error)){ModalFailure(error);return;}orderId=created.FirstOrDefault()??"";section=3;DismissModal();message="Borradores preparados. Revisa cada pedido antes de confirmar.";Invalidate();});}
    private bool CanCancel(BistroBuilderPurchaseOrderRecord o)=>o.status==BistroBuilderPurchaseOrderStatus.Draft||(o.status==BistroBuilderPurchaseOrderStatus.Confirmed&&settings.AllowCancelConfirmed)||(o.status==BistroBuilderPurchaseOrderStatus.PendingDelivery&&settings.AllowCancelPendingDelivery);
    private void DrawOrders()
    {
        var rows=orderRows.Where(o=>(o.displayCode+" "+SupplierName(o.supplierId)).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0&&(statusFilter==0||(int)o.status==statusFilter-1)).OrderByDescending(o=>o.lastModifiedGameDay).ThenByDescending(o=>o.displayCode).ToList();
        if(!rows.Any(o=>o.purchaseOrderId==orderId))orderId=rows.FirstOrDefault()?.purchaseOrderId??"";
        var sheet=Tray(body,"Pedidos del restaurante",260,82,467,442,"history");Input(sheet,"Buscar pedido o proveedor",query,12,12,266,s=>{query=s;Invalidate();});Dropdown(sheet,"Estado del pedido",new[]{"Todos","Borrador","Confirmado","Pendiente","En reparto","Entregado","Cancelado"},statusFilter,288,12,163,i=>{statusFilter=i;Invalidate();});
        orderPage=Math.Max(0,rows.FindIndex(o=>o.purchaseOrderId==orderId)/3);var visible=rows.Skip(orderPage*3).Take(3).ToList();
        var list=Scroll(sheet,"Lista de pedidos",2,58,460,289,Math.Max(289,visible.Count*90));
        for(int i=0;i<visible.Count;i++){var o=visible[i];var b=Button(list,"Pedido "+o.purchaseOrderId,"",0,i*90,452,89,()=>{orderId=o.purchaseOrderId;Invalidate();},orderId==o.purchaseOrderId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);Label(b,"Código",o.displayCode+" · "+SupplierName(o.supplierId),14,4,424,32,21,Ink,bold:true);Label(b,"Estado",BistroBuilderSupplierPlayerUiFormat.OrderStatus(o.status)+" · "+(o.IsEditable?o.draftLines.Count:o.confirmedLines.Count)+" líneas",14,40,271,29,17,GoldInk);Label(b,"Total",o.IsEditable?"Sin confirmar":Money(o.totalCents),289,40,149,29,18,Ink,TextAlignmentOptions.MidlineRight);}
        Label(sheet,"Historial completo",rows.Count+" pedidos · página "+(orderPage+1),14,357,310,31,15,GoldInk);
        Button(sheet,"Pedidos anteriores","‹",350,357,37,31,()=>{orderId=rows[(orderPage-1)*3].purchaseOrderId;Invalidate();},ButtonStyle.Paper,orderPage>0);
        Button(sheet,"Más pedidos","›",400,357,37,31,()=>{orderId=rows[(orderPage+1)*3].purchaseOrderId;Invalidate();},ButtonStyle.Paper,(orderPage+1)*3<rows.Count);
        if(rows.Count==0)Para(list,"Sin pedidos","Todavía no hay pedidos con estos filtros. Prepara un borrador desde Catálogo.",24,50,407,130,24,Ink);
        var detail=Tray(body,"Detalle del pedido",741,82,519,442,"rules");var current=rows.FirstOrDefault(o=>o.purchaseOrderId==orderId);if(current==null)return;
        BistroBuilderPurchaseOrderConfirmationPreview preview=null;string quoteError="";if(current.IsEditable)orders.TryBuildConfirmationPreview(current.purchaseOrderId,out preview,out quoteError);
        Para(detail,"Identidad",current.displayCode+" · "+SupplierName(current.supplierId),18,10,480,52,23,Ink,true);
        Label(detail,"Estado",BistroBuilderSupplierPlayerUiFormat.OrderStatus(current.status)+(current.plannedDeliveryGameDay>0?" · Entrega prevista: día "+current.plannedDeliveryGameDay:""),18,67,480,31,18,GoldInk);
        var lines=Scroll(detail,"Líneas del pedido",3,108,509,178,Math.Max(178,(current.IsEditable?current.draftLines.Count:current.confirmedLines.Count)*73));
        if(current.IsEditable)
        {for(int i=0;i<current.draftLines.Count;i++){var l=current.draftLines[i];var offer=Offers(true).FirstOrDefault(o=>o.offer.SupplierOfferId==l.supplierOfferId);int idx=i;var name=offer?.ingredient.displayNameSnapshot??l.supplierOfferId;Label(lines,"Línea "+i,name,12,i*73+2,333,29,19,Ink,bold:true);Label(lines,"Paquetes "+i,l.packageCount+" × "+(offer==null?"Formato no disponible":Package(offer.offer.ingredientId,offer.package.netQuantityMicrounits)),12,i*73+34,333,29,16,GoldInk);
        Button(lines,"Editar línea "+i,"Editar",350,i*73+18,68,31,()=>EditLine(current,l,offer),ButtonStyle.Paper,offer!=null,15);Button(lines,"Retirar línea "+i,"×",430,i*73+18,49,31,()=>Confirm("Retirar línea",name+" se retirará del borrador.","Retirar",()=>{if(!orders.TryRemoveDraftLine(current.purchaseOrderId,l.supplierOfferId,out _,out var error)){ModalFailure(error);return;}DismissModal();Invalidate();}),ButtonStyle.Paper,textSize:19);}}
        else for(int i=0;i<current.confirmedLines.Count;i++){var l=current.confirmedLines[i];Label(lines,"Línea "+i,l.ingredientDisplayName,12,i*73,475,29,20,Ink,bold:true);Label(lines,"Condiciones congeladas "+i,l.packageCount+" × "+Package(l.ingredientId,l.packageNetQuantityMicrounits)+" · "+Money(l.lineSubtotalCents),12,i*73+33,475,29,17,GoldInk);}
        long total=preview?.totalCents??current.totalCents;long shipping=preview?.shippingCostCents??current.shippingCostCents;
        Label(detail,"Importe","Producto "+Money(preview?.subtotalCents??current.subtotalCents)+" · Portes "+Money(shipping)+" · Total "+Money(total),18,294,480,31,20,Ink);
        string info=current.IsEditable?(preview?.canConfirm==true?"Cotización actual. El cargo se realiza al iniciar el reparto.":string.Join(" · ",preview?.blockers??new(){quoteError})):current.status==BistroBuilderPurchaseOrderStatus.InDelivery?"Cargo realizado. El stock entra al validar la recepción.":current.status==BistroBuilderPurchaseOrderStatus.Delivered?"Recepción validada. Consulta el inventario.":"Condiciones congeladas al confirmar. Se conserva el historial.";
        Label(detail,"Información",info,18,328,480,24,15,GoldInk);
        // Fixed footer below the independent line scroll.
        if(current.IsEditable)Button(detail,"Revisar pedido","Revisar compra",265,354,233,35,()=>ReviewOrder(current),ButtonStyle.Gold,preview!=null,18);
        else if(current.status==BistroBuilderPurchaseOrderStatus.Delivered)Button(detail,"Ver recepción","Ver en Inventario →",265,354,233,35,()=>OpenInventory(current.deliveryReceiptId),ButtonStyle.Gold,textSize:17);
        if(CanCancel(current))Button(detail,"Cancelar pedido","Cancelar pedido",18,354,227,35,()=>CancelOrder(current),ButtonStyle.Paper,textSize:17);
    }
    private void EditLine(BistroBuilderPurchaseOrderRecord o,BistroBuilderPurchaseOrderDraftLine l,OfferRow offer)
    {var card=Dialog("Editar línea del borrador",560,300);Para(card,"Ingrediente",offer.ingredient.displayNameSnapshot+"\nMínimo "+offer.offer.minimumPackageCount+" · incremento "+offer.offer.orderIncrement,24,57,512,77,21,Ink);var field=Input(card,"Paquetes de la línea",l.packageCount.ToString(),24,147,512);modalError=Label(card,"Validación","",24,187,512,35,16,GoldInk);Button(card,"Guardar línea","Guardar línea",285,244,251,35,()=>{if(!int.TryParse(field.text,out int n)){ModalFailure("Introduce un número entero de paquetes.");return;}if(!orders.TrySetDraftLine(o.purchaseOrderId,l.supplierOfferId,n,out _,out var error)){ModalFailure(error);return;}DismissModal();Invalidate();},ButtonStyle.Gold);}
    private void ReviewOrder(BistroBuilderPurchaseOrderRecord o)
    {
        // A visible row may precede the latest domain event by one frame.
        // Build the review and its revision from the same current record.
        if(!orders.TryGetOrder(o.purchaseOrderId,out var current)||!current.IsEditable){message="El pedido ya no es editable. Consulta su estado actual.";Invalidate();return;}
        o=current;
        if(!orders.TryBuildConfirmationPreview(o.purchaseOrderId,out var preview,out var error)||preview==null){message=error;Invalidate();return;}
        var card=Dialog("Confirmar pedido de compra",750,490);int generation=confirmationGeneration;string signature=JsonUtility.ToJson(preview);long revision=o.stateRevision;
        var list=Scroll(card,"Revisión de compra",20,56,710,316,Math.Max(316,165+preview.lines.Count*57+preview.blockers.Count*70));
        Para(list,"Proveedor",preview.displayCode+" · "+preview.supplierDisplayName+"\nTotal "+Money(preview.totalCents)+" (portes "+Money(preview.shippingCostCents)+")\nPlazo: "+BistroBuilderSupplierPlayerUiFormat.Hours(preview.quotedLeadTimeGameHours)+"\nConfirma un compromiso. Caja se carga al comenzar el reparto y el stock al recibir.",12,3,680,151,21,Ink);
        for(int i=0;i<preview.lines.Count;i++){var l=preview.lines[i];Label(list,"Línea revisada "+i,l.ingredientDisplayName+" · "+l.packageCount+" × "+Package(l.ingredientId,l.packageNetQuantityMicrounits)+" · "+Money(l.lineSubtotalCents),12,164+i*57,680,50,19,Ink);}
        for(int i=0;i<preview.blockers.Count;i++)Para(list,"Impedimento "+i,preview.blockers[i],12,165+preview.lines.Count*57+i*70,680,65,20,GoldInk);
        modalError=Label(card,"Validación","",20,384,710,40,17,GoldInk);Button(card,"Confirmar compra","Confirmar "+Money(preview.totalCents),400,438,330,35,()=>
        {if(generation!=confirmationGeneration)return;if(!orders.TryGetOrder(o.purchaseOrderId,out var live)||live.stateRevision!=revision||!orders.TryBuildConfirmationPreview(o.purchaseOrderId,out var now,out error)||JsonUtility.ToJson(now)!=signature){ModalFailure("El pedido o la cotización ha cambiado. Cierra y revisa la compra de nuevo.");return;}
        if(!progression.IsSupplierUnlocked(o.supplierId)){ModalFailure("El proveedor ya no está disponible.");return;}
        if(!orders.TryConfirmOrder(o.purchaseOrderId,out _,out error)){ModalFailure(error);return;}DismissModal();message="Pedido confirmado. Seguimiento logístico automático.";Invalidate();},ButtonStyle.Gold,preview.canConfirm);
    }
    private void CancelOrder(BistroBuilderPurchaseOrderRecord o)
    {Confirm("Cancelar pedido",o.displayCode+" · "+SupplierName(o.supplierId)+"\nEl pedido quedará cancelado y se conservará en el historial. No se genera una devolución ficticia.","Confirmar cancelación",()=>{if(!orders.TryCancelOrder(o.purchaseOrderId,"Cancelado por el jugador desde Proveedores.",out _,out var error)){ModalFailure(error);return;}DismissModal();message="Pedido cancelado.";Invalidate();});}
    private void OpenInventory(string receiptId){if(!TryCloseForNavigation())return;var shell=Find<BistroBuilderUiShell>();if(shell!=null&&shell.TryOpenNavigationFromInterface("Inventario",out _))Find<BistroBuilderInventarioView>()?.ShowReceipt(receiptId,out _);}
}
