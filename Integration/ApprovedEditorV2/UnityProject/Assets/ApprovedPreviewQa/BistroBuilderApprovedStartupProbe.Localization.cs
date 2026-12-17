using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private static bool LocalizationRoute => Environment.GetCommandLineArgs().Contains("--bb-localization-qa");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureLocalizationQa()
    {
        if (!LocalizationRoute) return;
        var args = Environment.GetCommandLineArgs();
        int language = Array.IndexOf(args, "--bb-language");
        if (language >= 0 && language + 1 < args.Length &&
            int.TryParse(args[language + 1], out int index) && index >= 1 && index <= 3)
            BistroBuilderInterfaceLanguage.UseSessionLanguage(index);
    }

    private IEnumerator CheckTranslatedIvory(GameObject menu)
    {
        report.phase = "localized Ivory";
        int language = BistroBuilderInterfaceLanguage.Selected;
        if (!ManagementCheck(language >= 1 && language <= 3, "The preview launched in the requested language")) yield break;
        if (!ExpectLocalized(menu, "Nueva partida", "New game", "Nouvelle partie", "Neues Spiel") ||
            !ExpectLocalized(menu, "Nombre del restaurante", "Restaurant name", "Nom du restaurant", "Name des Restaurants") ||
            !ExpectLocalized(menu, "Desde cero", "From scratch", "À partir de zéro", "Von Grund auf") ||
            !ExpectLocalized(menu, "Lo esencial", "The essentials", "L’essentiel", "Grundausstattung") ||
            !ExpectLocalized(menu, "Últimos retoques", "Finishing touches", "Dernières retouches", "Letzter Feinschliff") ||
            !ExpectLocalized(menu, "Crear restaurante", "Create restaurant", "Créer le restaurant", "Restaurant erstellen")) yield break;

        if (!PressInterface("Back")) yield break;
        yield return new WaitForSecondsRealtime(.26f);
        if (!ExpectLocalized(menu, "Continuar partida", "Continue game", "Continuer la partie", "Spiel fortsetzen")) yield break;
        yield return Capture("ivory-inicio.png");
        if (finished || !PressInterface("NewGame")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        var name = menu.GetComponentInChildren<TMP_InputField>();
        if (!ManagementCheck(name != null, "Ivory preserves its restaurant-name input")) yield break;
        name.text = "Mesa";
        yield return new WaitForSecondsRealtime(.18f);
        string shown = RenderedText(name.textComponent).TrimEnd('\u200b', '\u200d', '\ufeff');
        if (!ManagementCheck(name.text == "Mesa" && shown == "Mesa", "Typed names are kept verbatim")) yield break;
    }

    private IEnumerator CheckTranslatedEditor()
    {
        report.phase = "localized Edit mode and catalogue";
        var root = GameObject.Find("EditorEditorialReference");
        if (!ExpectLocalized(root, "Modo Edición", "Edit mode", "Mode Édition", "Baumodus") ||
            !ExpectLocalized(root, "Validar y continuar", "Validate and continue", "Valider et continuer", "Prüfen und fortfahren")) yield break;
        var gallery = FindFirstObjectByType<BistroBuilderGalleryViva>();
        var plan = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if (!ManagementCheck(gallery != null && plan != null, "The original native furniture catalogue is active")) yield break;
        var heading = FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).FirstOrDefault(t =>
            t.text == "Catálogo" && VisibleForAudit(t.transform));
        if (!ManagementCheck(heading != null && RenderedText(heading) ==
            Pick("Catalogue","Catalogue","Katalog"), "Catalogue heading is rendered in the selected language")) yield break;
        string search = Pick("pedestal table", "pied sculpté", "mittelfuß");
        gallery.SearchField.text = search;
        if (!ManagementCheck(plan.GalleryResults.Any(item => item.DisplayName == "Ornate Wooden Pedesta"),
                "Search finds the same furniture asset through its translated name")) yield break;
        yield return new WaitForSecondsRealtime(.32f);
        if (!ExpectLocalized(null, "Ornate Wooden Pedesta", "Ornate wooden pedestal table",
            "Table en bois à pied sculpté", "Verzierter Holztisch mit Mittelfuß")) yield break;
        if (!ExpectLocalized(null, "Sillas", "Chairs", "Chaises", "Stühle") ||
            !ExpectLocalized(root, "HERRAMIENTAS\nDE EDICIÓN", "EDITING\nTOOLS", "OUTILS\nD’ÉDITION", "BAUWERKZEUGE") ||
            !ExpectLocalized(root, "GESTIÓN\nDISEÑO\nCREACIÓN",
                "MANAGEMENT\nDESIGN\nCREATION", "GESTION\nCONCEPTION\nCRÉATION", "VERWALTUNG\nGESTALTUNG\nKREATION") ||
            !ManagementCheck(root.GetComponentsInChildren<TMP_Text>().Any(label =>
                label.name == "Builder" && RenderedText(label) == "BUILDER"), "The Bistro Builder logo keeps its original lettering")) yield break;
        yield return Capture("catalogo.png");
        if (finished) yield break;
        gallery.SearchField.text = string.Empty;
    }

    private IEnumerator CheckTranslatedManagement(RectTransform header)
    {
        report.phase = "localized management screens";
        var shell = FindFirstObjectByType<BistroBuilderUiShell>();
        var business = FindFirstObjectByType<BistroBuilderGeneralGameStateService>();
        if (!ManagementCheck(business != null && business.RestaurantName == "Mesa" &&
                FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(label =>
                    label.name == "RestaurantIdentity" && RenderedText(label) == "Mesa"),
                "The saved restaurant identity is carried from Ivory to the HUD without translation")) yield break;

        var activity = shell.GetComponent<BistroBuilderActividadView>();
        if (activity?.IsPanelVisible != true &&
            !Click(header.Find("BBNav_Actividad")?.GetComponent<Button>(), out string activityIssue))
        { Finish(false, activityIssue); yield break; }
        yield return new WaitForSecondsRealtime(.35f);
        activity = shell.GetComponent<BistroBuilderActividadView>();
        if (!ManagementCheck(activity != null && activity.IsPanelVisible, "Activity opens") ||
            !ExpectLocalized(activity.gameObject, "Actividad", "Activity", "Activité", "Aktivität")) yield break;
        yield return Capture("gestion-actividad.png");
        if (finished) yield break;

        var checks = new[]
        {
            (nav:"Inventario", title:"Almacén del restaurante", en:"Restaurant stockroom", fr:"Réserve du restaurant", de:"Restaurantlager"),
            (nav:"Carta", title:"Cartas y reglas de activación", en:"Menus and activation rules", fr:"Cartes et règles d’activation", de:"Speisekarten und Aktivierungsregeln"),
            (nav:"Marketing", title:"Catálogo de campañas", en:"Campaign catalogue", fr:"Catalogue des campagnes", de:"Kampagnenkatalog"),
            (nav:"Personal", title:"Plantilla", en:"Staff roster", fr:"Équipe", de:"Belegschaft"),
            (nav:"Proveedores", title:"Proveedores", en:"Suppliers", fr:"Fournisseurs", de:"Lieferanten"),
            (nav:"Reservas", title:"Agenda y gestión", en:"Reservation calendar", fr:"Agenda des réservations", de:"Reservierungskalender"),
            (nav:"Economia", title:"Resumen económico", en:"Financial overview", fr:"Vue d’ensemble financière", de:"Finanzübersicht"),
            (nav:"Reputacion", title:"Valoración y opiniones", en:"Rating and reviews", fr:"Note et avis", de:"Bewertung und Rezensionen")
        };
        foreach (var item in checks)
        {
            report.phase = "localized " + item.nav;
            if (!Click(header.Find("BBNav_" + item.nav)?.GetComponent<Button>(), out string error))
            { Finish(false, item.nav + " · " + error); yield break; }
            yield return new WaitForSecondsRealtime(.42f);
            if (!ExpectLocalized(null, item.title, item.en, item.fr, item.de)) yield break;
            if (item.nav == "Inventario")
            {
                var store = FindFirstObjectByType<BistroBuilderInventarioView>();
                var search = store.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "Buscar ingrediente");
                search.text = Pick("wheat flour","farine de blé","weizenmehl");
                search.DeactivateInputField();
                yield return new WaitForSecondsRealtime(.35f);
                if (!ExpectLocalized(store.gameObject, "Harina de trigo", "Wheat flour", "Farine de blé", "Weizenmehl")) yield break;
            }
            if (item.nav == "Marketing" &&
                (!ExpectLocalized(null, "Campañas del restaurante", "Restaurant campaigns", "Campagnes du restaurant", "Kampagnen des Restaurants") ||
                 !ExpectLocalized(null, "Ficha de campaña", "Campaign details", "Fiche de campagne", "Kampagnendetails") ||
                 !ExpectLocalized(null, "Reparto de flyers en el barrio", "Neighbourhood leaflet drop", "Distribution de prospectus dans le quartier", "Flyerverteilung im Viertel") ||
                 !ExpectLocalized(null, "Todas las familias", "All campaign types", "Tous les types de campagne", "Alle Kampagnentypen"))) yield break;
            if (item.nav == "Carta")
            {
                if (!PressInterface("Nueva regla")) yield break;
                yield return new WaitForSecondsRealtime(.25f);
                if (!ExpectLocalized(null, "Evento requerido", "Required event", "Événement requis", "Erforderliches Ereignis")) yield break;
                if (!PressInterface("Cerrar diálogo")) yield break;
                yield return new WaitForSecondsRealtime(.2f);
            }
            yield return Capture("gestion-" + item.nav.ToLowerInvariant() + ".png");
            if (finished) yield break;
        }

        if (!Click(header.Find("BBNav_Opciones")?.GetComponent<Button>(), out string issue))
        { Finish(false, issue); yield break; }
        yield return new WaitForSecondsRealtime(.24f);
        if (!PressInterface("OptionsCategory7")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        if (!ExpectLocalized(null, "Idioma de la interfaz", "Interface language", "Langue de l’interface", "Sprache der Oberfläche") ||
            !ExpectLocalized(null, "Textos del juego", "Game text", "Textes du jeu", "Spieltexte")) yield break;
        foreach (string languageName in new[] { "Español", "English", "Français", "Deutsch" })
            if (!ExpectLocalized(null, languageName, languageName, languageName, languageName)) yield break;
        yield return Capture("opciones.png");

        string counter = BistroBuilderInterfaceLanguage.Text("Página 3 de 12");
        string price = BistroBuilderFinanceUiFormat.Money(123456);
        if (!ManagementCheck(counter == Pick("Page 3 of 12","Page 3 sur 12","Seite 3 von 12") &&
                price.EndsWith("€", StringComparison.Ordinal) &&
                decimal.TryParse(price.TrimEnd('€').Trim(), NumberStyles.Number, BistroBuilderInterfaceLanguage.Culture,
                    out decimal amount) && amount == 1234.56m,
                "Page counters and currency retain both numbers and the translated format")) yield break;
    }

    private static string Pick(string en, string fr, string de) =>
        BistroBuilderInterfaceLanguage.Selected == 1 ? en : BistroBuilderInterfaceLanguage.Selected == 2 ? fr : de;

    private bool ExpectLocalized(GameObject scope, string source, string en, string fr, string de)
    {
        string expected = Pick(en, fr, de);
        var candidates = scope == null ? FindObjectsByType<TMP_Text>(FindObjectsSortMode.None) : scope.GetComponentsInChildren<TMP_Text>();
        var labels = candidates.Where(label => label.text == source || label.text == expected).ToArray();
        return ManagementCheck(labels.Any(label => RenderedText(label) == expected),
            source + " → " + expected +
            (labels.Length > 0 ? " · " + string.Join(" / ", labels.Select(RenderedText).Distinct()) : " · no active text"));
    }

    private static string RenderedText(TMP_Text label) => label.GetParsedText().Trim();
}

