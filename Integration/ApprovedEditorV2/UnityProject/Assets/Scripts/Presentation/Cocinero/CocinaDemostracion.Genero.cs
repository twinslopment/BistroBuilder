using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BistroBuilder.Cocinero
{
    // Despensa casi vacia a proposito: para ver que hace la sala cuando se acaba el genero.
    public sealed partial class CocinaDemostracion
    {
        private bool _pocoGenero;
        private int _correccion;
        private TMP_Text _modoGenero, _perdidos;
        private int _sinComer;

        private string ModoGenero => _pocoGenero ? "Despensa casi vacía  ·  pulsa para llenarla" : "Despensa llena  ·  pulsa para dejarla casi vacía";

        private void PonerBotonGenero()
        {
            _panel.sizeDelta = new Vector2(520, 290);
            RectTransform b = Caja("CambiarGenero", _panel, Vector2.zero, Vector2.zero, Boton0);
            Poner(b, 18, 190, 484, 34);
            _modoGenero = Texto("Nombre", b, ModoGenero, 14, Marfil, false);
            _modoGenero.rectTransform.anchorMin = Vector2.zero;
            _modoGenero.rectTransform.anchorMax = Vector2.one;
            _modoGenero.rectTransform.offsetMin = _modoGenero.rectTransform.offsetMax = Vector2.zero;
            _modoGenero.alignment = TextAlignmentOptions.Center;
            b.gameObject.AddComponent<Button>().onClick.AddListener(() => PonerGenero(!_pocoGenero));
            Poner((_perdidos = Texto("Perdidos", _panel, "Grupos que se han ido sin comer: 0", 14, Marfil, false)).rectTransform, 18, 232, 484, 22);
            Poner((RectTransform)_panel.Find("Ayuda"), 18, 260, 484, 22);
            FindFirstObjectByType<OrderSystem>().GroupLeftWithoutOrder += (g, m, sinGenero) =>
            {
                _sinComer++;
                if (_perdidos != null) _perdidos.text = "Grupos que se han ido sin comer: " + _sinComer;
                StartCoroutine(FotoSalida(_sinComer, m));
                Debug.Log($"DEMO COCINA: se va sin pedir el grupo {g.GroupId} ({g.GroupSize}) de la mesa {m.TableId}; sin genero: {sinGenero}; intentos: {g.FailedOrderAttempts}");
            };
            FindFirstObjectByType<BistroBuilderCustomerExperienceTrackingService>().AdvancedVisitOutcomeCompleted += v =>
                Debug.Log($"DEMO COCINA: visita del grupo {v.groupId}: satisfaccion {v.overallSatisfactionBasisPoints / 100f:0} %, paga {v.paidAmountCents / 100f:0.00}");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-poco-genero") >= 0) PonerGenero(true);
            StartCoroutine(ProbarAviso());
        }

        private static string Carta()
        {
            var oferta = new List<BistroBuilderMenuOfferItemSnapshot>();
            FindFirstObjectByType<BistroBuilderMenuOfferService>().TryGetCurrentOffer(BistroBuilderServiceMode.TableService, true, oferta, out string error);
            return string.Join(", ", oferta.GroupBy(o => o.IsOrderable + "/" + o.Availability.State).Select(g => g.Key + " " + g.Count())) + " pedibles: " + string.Join(" ", oferta.Where(o => o.IsOrderable).Take(6).Select(o => o.DishId + "x" + o.Availability.AvailablePortions)) + error;
        }

        /// <summary>Solo en la comprobacion automatica: el aviso de despensa vacia, cerrarlo, reponer y que vuelva a salir.</summary>
        private IEnumerator ProbarAviso()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--bb-demo-capturas");
            if (i < 0 || Array.IndexOf(args, "--bb-demo-poco-genero") < 0) yield break;
            BistroBuilderActividadView vista = null;
            BistroBuilderPantryWatch vigia = null;
            void Decir(string que) => Debug.Log($"PRUEBA AVISO: {que}: vacia {vigia.IsEmpty}, aviso {vista.IsPantryWarningVisible}, criticos {vista.PendingCriticalCount}, carta {Carta()}");
            IEnumerator Foto(string nombre)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                yield return new WaitForEndOfFrame();
                Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(args[i + 1], nombre + ".jpg"), t.EncodeToJPG(90));
                Destroy(t);
            }
            yield return Esperar(() => (vista = FindFirstObjectByType<BistroBuilderActividadView>()) != null && (vigia = FindFirstObjectByType<BistroBuilderPantryWatch>()) != null, 20f);
            Decir("al empezar");
            yield return Esperar(() => vista.IsPantryWarningVisible, 70f);
            if (!vista.IsPantryWarningVisible) { Decir("NO SALE"); yield break; }
            Decir("agotada");
            yield return Foto("aviso_1");
            Boton("Ver proveedores").onClick.Invoke();
            yield return Foto("aviso_2_proveedores");
            Decir("en Proveedores");
            var marco = FindFirstObjectByType<BistroBuilderUiShell>();
            marco.SendMessage("NavigateApprovedActivity");
            yield return Foto("aviso_3_con_actividad");
            Decir("de vuelta");
            Boton("Cerrar aviso").onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            Decir("cerrado a mano");
            PonerGenero(false);
            yield return new WaitForSecondsRealtime(1.5f);
            Decir("repuesta");
            foreach (string id in MayorRacion().Keys.ToArray()) Dejar(id, 0L);
            yield return new WaitForSecondsRealtime(1.5f);
            Decir("vaciada otra vez");
            PonerGenero(false);
            yield return new WaitForSecondsRealtime(1.5f);
            Decir("repuesta sin cerrar el aviso");
        }

        private void PonerGenero(bool poco)
        {
            _pocoGenero = poco;
            Dictionary<string, long> racion = MayorRacion();
            // Con poco genero queda lo justo para tres raciones de los tres platos mas sencillos, y nada de lo demas.
            HashSet<string> quedan = poco ? Sencillos(3) : null;
            foreach (KeyValuePair<string, long> r in racion) Dejar(r.Key, !poco ? 40000000L : quedan.Contains(r.Key) ? r.Value * 3 : 0L);
            if (_modoGenero != null) _modoGenero.text = ModoGenero;
            Debug.Log("DEMO COCINA: " + ModoGenero);
        }

        /// <summary>De cada ingrediente de la carta, lo que gasta la racion que mas lleva.</summary>
        private static Dictionary<string, long> MayorRacion()
        {
            var racion = new Dictionary<string, long>();
            var carta = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
            var recetas = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
            var platos = new List<BistroBuilderMenuItemRuntimeState>();
            carta.TryGetSnapshot(platos, out _);
            foreach (BistroBuilderMenuItemRuntimeState p in platos.Where(x => x.Enabled))
                if (recetas.TryGetRecipeByDishId(p.DishId, out BistroBuilderRecipeDefinition receta) &&
                    BistroBuilderOrderInventoryLifecycleService.TryBuildReservationLines(receta, 1, out var lineas, out _))
                    foreach (var l in lineas)
                        racion[l.IngredientId] = Math.Max(l.CanonicalMilliUnits, racion.TryGetValue(l.IngredientId, out long v) ? v : 0L);
            return racion;
        }

        private static HashSet<string> Sencillos(int cuantos)
        {
            var recetas = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
            var carta = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
            var oferta = new List<BistroBuilderMenuOfferItemSnapshot>();
            FindFirstObjectByType<BistroBuilderMenuOfferService>().TryGetCurrentOffer(BistroBuilderServiceMode.TableService, false, oferta, out _);
            var platos = new List<BistroBuilderRecipeDefinition>();
            foreach (BistroBuilderMenuOfferItemSnapshot o in oferta)
                if (o.Course == BistroBuilderDishCourse.Main && carta.CatalogService.TryGetDefinition(o.DishId, out var d) && !d.Shareable && recetas.TryGetRecipeByDishId(o.DishId, out var r))
                    platos.Add(r);
            return new HashSet<string>(platos.OrderBy(r => r.Ingredients.Count).Take(cuantos).SelectMany(r => r.Ingredients).Select(i => i.Ingredient.IngredientId));
        }

        /// <summary>Solo en la comprobacion automatica: foto de la sala y de Actividad cuando un grupo se marcha.</summary>
        private IEnumerator FotoSalida(int numero, RestaurantTable mesa)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--bb-demo-capturas");
            if (i < 0 || numero > 4) yield break;
            Mirar(Vista.Sala, true);
            var actividad = FindFirstObjectByType<BistroBuilderUiShell>();
            actividad.SendMessage("NavigateApprovedActivity");
            foreach (float espera in new[] { 0.6f, 1.6f })
            {
                yield return new WaitForSecondsRealtime(espera);
                Mirar(Vista.Sala, true);
                yield return null;
                yield return new WaitForEndOfFrame();
                Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(args[i + 1], $"ido{numero}_{espera}.jpg"), t.EncodeToJPG(85));
                Destroy(t);
            }
            actividad.SendMessage("NavigateApprovedActivity");
            var cierre = FindFirstObjectByType<BistroBuilderEndOfDayService>();
            Debug.Log($"DEMO COCINA: mesa {mesa.TableId} {mesa.CurrentState}, grupos perdidos en el cierre: " +
                typeof(BistroBuilderEndOfDayService).GetField("abandonedCount", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(cierre));
        }

        private void Dejar(string ingrediente, long libre)
        {
            var inventario = FindFirstObjectByType<BistroBuilderInventoryService>();
            if (!inventario.TryGetStockSnapshot(ingrediente, out BistroBuilderInventoryStockSnapshot s)) return;
            if (!inventario.TryCorrectOnHand("demo_genero_" + ++_correccion, "demo_cocina", ingrediente, s.ReservedCanonicalMilliUnits + libre, "Demostración de cocina", out string error))
                Debug.LogWarning("DEMO COCINA: despensa: " + ingrediente + ": " + error);
        }

        // ---------------------------------------------------------------- comprobacion de las comandas (--bb-demo-comandas)

        /// <summary>Compone comandas con despensas al azar y comprueba que siempre caben y que solo se renuncia cuando no hay para todos.</summary>
        private IEnumerator ProbarComandas()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-comandas") < 0) yield break;
            var composicion = FindFirstObjectByType<BistroBuilderOrderCompositionService>();
            var recetas = FindFirstObjectByType<BistroBuilderRecipeCatalogService>();
            var inventario = FindFirstObjectByType<BistroBuilderInventoryService>();
            var carta = FindFirstObjectByType<BistroBuilderRestaurantMenuService>();
            var servicio = FindFirstObjectByType<BistroBuilderCanonicalOrderIntegrationService>().CurrentMealService;
            var azar = new System.Random(7);
            Dictionary<string, long> racion = MayorRacion();
            var oferta = new List<BistroBuilderMenuOfferItemSnapshot>();
            var cuenta = new BistroBuilderOrderStockLedger();
            int bien = 0, sinGenero = 0, noCabe = 0, sinPlato = 0, rendidas = 0, otras = 0, sinEntrante = 0;
            for (int vuelta = 0; vuelta < 150; vuelta++)
            {
                int tope = 1 + vuelta % 9;
                foreach (KeyValuePair<string, long> r in racion) Dejar(r.Key, r.Value * azar.Next(0, tope + 1) + azar.Next(0, 2) * (r.Value / 3));
                yield return null;
                composicion.OfferService.TryGetOffer(servicio, BistroBuilderServiceMode.TableService, false, oferta, out _);
                string[] comidas = oferta.Where(o => o.CategoryId != BistroBuilderDishCategoryIdUtility.Beverage &&
                    carta.CatalogService.TryGetDefinition(o.DishId, out var d) && !d.Shareable).Select(o => o.DishId).ToArray();
                for (int gente = 1; gente <= 8; gente++)
                {
                    string[] ids = Enumerable.Range(1, gente).Select(i => $"customer_{vuelta}_{gente}_{i}").ToArray();
                    bool ok = composicion.TryBuildCreationRequest($"prueba_{vuelta}_{gente}", "table_1", $"group_{vuelta}_{gente}", ids, servicio, out var pedido, out string error);
                    cuenta.Begin(recetas, inventario);
                    if (!ok)
                    {
                        if (!composicion.LastFailureWasOutOfStock) { otras++; Debug.LogWarning("PRUEBA COMANDAS: " + error); }
                        else if (Cabe(cuenta, comidas, 0, gente)) { rendidas++; Debug.LogWarning($"PRUEBA COMANDAS: vuelta {vuelta}, {gente}: habia forma de servirlos"); }
                        else sinGenero++;
                        continue;
                    }
                    bool cabe = true;
                    foreach (var linea in pedido.lines)
                    {
                        carta.CatalogService.TryGetDefinition(linea.dishId, out var plato);
                        int raciones = plato.Shareable ? linea.consumerCustomerIds.Count : 1;
                        cabe &= cuenta.PortionsLeft(linea.dishId) >= raciones;
                        cuenta.Take(linea.dishId, raciones);
                    }
                    int pasePropio = pedido.lines.Max(l => l.courseIndex);
                    bool todos = ids.All(id => pedido.lines.Any(l => l.consumerCustomerIds.Contains(id) && l.courseIndex == pasePropio &&
                        carta.CatalogService.TryGetDefinition(l.dishId, out var d) && d.CategoryId != BistroBuilderDishCategoryIdUtility.Beverage));
                    if (!cabe) noCabe++;
                    else if (!todos) { sinPlato++; Debug.LogWarning("PRUEBA COMANDAS: alguien sin plato: " + string.Join(", ", pedido.lines.Select(l => l.courseIndex + ":" + l.dishId + "x" + l.consumerCustomerIds.Count))); }
                    else { bien++; if (pedido.lines.All(l => l.courseIndex == pasePropio)) sinEntrante++; }
                }
            }
            Debug.Log($"PRUEBA COMANDAS: bien {bien} (sin entrante {sinEntrante}), sin genero de verdad {sinGenero}, no cabe {noCabe}, alguien sin plato {sinPlato}, rendidas pudiendo {rendidas}, otros fallos {otras}");
            PonerGenero(false);
        }

        private static bool Cabe(BistroBuilderOrderStockLedger cuenta, string[] platos, int desde, int gente)
        {
            if (gente == 0) return true;
            for (int i = desde; i < platos.Length; i++)
            {
                if (cuenta.PortionsLeft(platos[i]) < 1) continue;
                cuenta.Take(platos[i], 1);
                bool cabe = Cabe(cuenta, platos, i, gente - 1);
                cuenta.Return(platos[i], 1);
                if (cabe) return true;
            }
            return false;
        }
    }
}
