using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BistroBuilder.CameraSystem;
using BistroBuilder.Marmiton;
using UnityEngine;
using UnityEngine.UI;

namespace BistroBuilder.Cocinero
{
    /// <summary>
    /// Demostracion de la cocina: arranca con una cocina construida y amueblada, el personal contratado y el servicio
    /// abierto, y deja mirar de cerca al cocinero y al marmiton. Solo se activa si junto al ejecutable esta DEMO_COCINA.txt
    /// (o con --bb-demo-cocina) y usa su propia carpeta de partidas: no toca las del juego.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class CocinaDemostracion : MonoBehaviour
    {
        public const string Marca = "DEMO_COCINA.txt";
        private const float Ancho = 5.4f, Fondo = 4.2f;

        private Vector3 _centro, _u, _v;
        private float _giro;
        private string _paso = "";
        private RestaurantEditInteractionController _edicion;
        private RestaurantPlaceableCreationService _compra;
        private RestaurantPlaceableCatalogDefinition _catalogo;
        private MethodInfo _confirmar;

        private static bool Pedida => Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-cocina") >= 0 ||
            File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", Marca));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Instalar()
        {
            if (Application.isEditor || !Pedida || FindFirstObjectByType<BistroBuilderNewGameOpeningService>() == null) return;
            new GameObject("BB_CocinaDemostracion").AddComponent<CocinaDemostracion>();
        }

        private void Awake()
        {
            var partidas = FindFirstObjectByType<BistroBuilderSaveGameService>();
            string carpeta = Path.Combine(Application.persistentDataPath, "DemoCocina", "Partidas");
            if (partidas == null || !partidas.TrySetStorage(new BistroBuilderFileSaveStorage(carpeta, new BistroBuilderJsonSaveSerializer(), 2, true), out string error))
            {
                Debug.LogError("DEMO COCINA: no se puede separar la carpeta de partidas; no se arranca para no tocar las del juego.");
                return;
            }
            CrearPantalla();
            StartCoroutine(Arrancar());
        }

        private IEnumerator Arrancar()
        {
            IEnumerator pasos = Preparar();
            var pila = new Stack<IEnumerator>();
            pila.Push(pasos);
            while (pila.Count > 0)
            {
                object actual;
                try
                {
                    if (!pila.Peek().MoveNext()) { pila.Pop(); continue; }
                    actual = pila.Peek().Current;
                }
                catch (Exception e) { Fallo(_paso + ": " + e); yield break; }
                if (_fallo) yield break;
                if (actual is IEnumerator dentro) { pila.Push(dentro); continue; }
                yield return actual;
            }
        }

        private bool _fallo;

        private bool Fallo(string porque)
        {
            _fallo = true;
            Debug.LogError("DEMO COCINA: " + porque);
            Aviso("No se ha podido preparar la demostración.\n" + porque);
            return false;
        }

        private static Button Boton(string nombre) =>
            FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b => b.name == nombre);

        private static IEnumerator Esperar(Func<bool> listo, float segundos)
        {
            float hasta = Time.realtimeSinceStartup + segundos;
            while (!listo() && Time.realtimeSinceStartup < hasta) yield return null;
        }

        private IEnumerator Preparar()
        {
            _paso = "Nueva partida";
            yield return Esperar(() => Boton("Choice2") != null && Boton("CreateRestaurant") != null, 40f);
            var apertura = FindFirstObjectByType<BistroBuilderNewGameOpeningService>();
            if (Boton("Choice2") == null) { Fallo("no aparece el menú de nueva partida."); yield break; }
            Boton("Choice2").onClick.Invoke();
            yield return null;
            Boton("CreateRestaurant").onClick.Invoke();
            yield return Esperar(() => apertura.IsInitialEditModeActive && !apertura.IsSaveBusy, 60f);
            if (!apertura.IsInitialEditModeActive) { Fallo("no se abre el modo edición."); yield break; }
            yield return new WaitForSecondsRealtime(0.8f);

            _paso = "Obra de la cocina";
            yield return Construir();
            if (_fallo) yield break;
            _paso = "Muebles";
            yield return Amueblar();
            if (_fallo) yield break;

            _paso = "Personal";
            var reforma = FindFirstObjectByType<BistroBuilderEditorV2RenovationSession>();
            if (!reforma.TryApplyChanges(out string error)) { Fallo("la reforma no se aplica: " + error); yield break; }
            yield return null;
            var personal = FindFirstObjectByType<BistroBuilderStaffService>();
            var horarios = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
            var comandas = FindFirstObjectByType<BistroBuilderCanonicalOrderIntegrationService>();
            string marmiton = Contratar(personal, BistroBuilderStaffRoleIds.KitchenPorter, "Iris", "Vega", 7000);
            string cocinero = Contratar(personal, "cook", "Mateo", "Ruiz", 9000);
            var turno = new List<string> { marmiton, cocinero };
            // Con sala suficiente las mesas se recogen pronto y no faltan platos que lavar.
            foreach ((string nombre, string apellido) in new[] { ("Alba", "Soler"), ("Hugo", "Marín"), ("Nora", "Gil"), ("Leo", "Prats") })
                turno.Add(Contratar(personal, "waiter", nombre, apellido, 8200));
            if (_fallo) yield break;
            yield return Esperar(() => !apertura.IsSaveBusy, 30f);
            if (Boton("EditorialReturnToGame") != null) Boton("EditorialReturnToGame").onClick.Invoke();
            yield return Esperar(() => !apertura.IsInitialEditModeActive, 6f);
            if (apertura.IsInitialEditModeActive && !apertura.TryCompleteInitialDesign(out error)) { Fallo("el local no se valida: " + error); yield break; }
            yield return Esperar(() => !apertura.IsSaveBusy && !apertura.IsInitialEditModeActive, 40f);
            yield return new WaitForSecondsRealtime(0.5f);

            _paso = "Apertura";
            var reloj = FindFirstObjectByType<GameClock>();
            reloj.TryRestoreState(12, 30, 1f, true, 0f, true);
            foreach (string id in turno)
                if (!horarios.TrySetScheduled(id, horarios.CurrentDayIndex, comandas.CurrentMealService, true, out error)) Debug.LogWarning("DEMO COCINA: turno: " + error);
            LlenarDespensa();
            yield return ProbarComandas();
            if (!apertura.TryOpenFromManagement(out error)) { Fallo("no se puede abrir: " + error); yield break; }
            yield return new WaitForSecondsRealtime(0.8f);
            foreach (string cerrar in new[] { "Ocultar Actividad" })
                if (Boton(cerrar) != null) Boton(cerrar).onClick.Invoke();
            _mesas = FindFirstObjectByType<RestaurantTableRegistry>();
            Ensuciar();
            Ensuciar();
            Mirar(Vista.Cocina, true);
            yield return new WaitForSecondsRealtime(0.4f);
            QuitarCortina();
            Debug.Log("DEMO COCINA: lista en " + Time.realtimeSinceStartup.ToString("0.0") + " s");
            yield return Capturas();
        }

        /// <summary>La despensa de una partida nueva da para muy pocos platos: aqui se empieza con genero de sobra y mas carta.</summary>
        private void LlenarDespensa()
        {
            var inventario = FindFirstObjectByType<BistroBuilderInventoryService>();
            var genero = new List<BistroBuilderInventoryStockSnapshot>();
            inventario.CopyStockSnapshotsTo(genero);
            int puestos = 0;
            foreach (BistroBuilderInventoryStockSnapshot g in genero)
                if (inventario.TryAddStock("demo_cocina_" + g.IngredientId, "demo_cocina", g.IngredientId, 40000000L,
                        BistroBuilderInventoryTransactionType.InitialStock, "Demostración de cocina", out string error)) puestos++;
                else Debug.LogWarning("DEMO COCINA: despensa: " + g.IngredientId + ": " + error);
            var oferta = new List<BistroBuilderMenuOfferItemSnapshot>();
            FindFirstObjectByType<BistroBuilderMenuOfferService>().TryGetCurrentOffer(BistroBuilderServiceMode.TableService, false, oferta, out _);
            Debug.Log($"DEMO COCINA: despensa con {puestos} de {genero.Count} ingredientes; se pueden pedir {oferta.Count} platos: " + string.Join(", ", oferta.Select(o => o.DishId)));
        }

        private string Contratar(BistroBuilderStaffService personal, string rol, string nombre, string apellido, long sueldo)
        {
            if (personal.TryCreateEmployee(new BistroBuilderEmployeeCreateRequest
                {
                    firstName = nombre, lastName = apellido, roleId = rol, salaryCentsPerService = sueldo, hiredDayIndex = 1,
                    initialExperiencePoints = 100, availability = BistroBuilderEmployeeAvailability.Available,
                    initialSkills = new BistroBuilderEmployeeSkillSet { speed = 60, attentiveness = 60, organization = 60, hospitality = 60 },
                    responsibilities = new BistroBuilderEmployeeResponsibilitySettings()
                }, out BistroBuilderEmployeeRecord e, out string error)) return e.employeeId;
            Fallo("no se contrata a " + nombre + ": " + error);
            return "";
        }

        private RestaurantTableRegistry _mesas;
        private float _quieto;

        /// <summary>Deja una mesa libre por recoger: el camarero la limpia y el marmiton lava esos platos, como en el juego.</summary>
        private void Ensuciar()
        {
            RestaurantTable mesa = _mesas != null ? _mesas.RegisteredTables.FirstOrDefault(m => m != null && m.CurrentState == TableState.Free && m.AssignedCustomerGroup == null) : null;
            if (mesa != null) mesa.SetState(TableState.Dirty);
        }

        private CustomerGroupSpawner _llegadas;
        private GameClock _reloj;
        private float _otroGrupo;
        private bool _estorbos;

        /// <summary>El dia normal trae pocos clientes: aqui siguen llegando para que no falten comandas, y no se hace de noche.</summary>
        private void SeguirAbierto()
        {
            if (_llegadas == null) _llegadas = FindFirstObjectByType<CustomerGroupSpawner>();
            if (_reloj == null) _reloj = FindFirstObjectByType<GameClock>();
            if (_reloj.Hour >= 21 && _lavado.IsServiceRunning) _reloj.TryRestoreState(13, 0, _reloj.SpeedMultiplier, _reloj.IsPaused, 0f, true);
            if (!_llegadas.HasCompletedSpawnSchedule || Time.time < _otroGrupo) return;
            _otroGrupo = Time.time + 30f;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-estorbos") >= 0 && !_estorbos)
            {
                // Tres personas plantadas en la entrada todo el servicio: los demas tienen que poder pasar.
                _estorbos = true;
                for (int i = 0; i < 3; i++)
                    if (_llegadas.TrySpawnExternalTableServiceGroup(1, out CustomerGroup g, out _))
                        typeof(CustomerGroup).GetField("requestedServiceMode", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, BistroBuilderServiceMode.BarService);
                return;
            }
            if (_mesas.RegisteredTables.Count(m => m != null && m.CurrentState == TableState.Free && m.AssignedCustomerGroup == null) < 3) return;
            for (int i = Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-llegadas") >= 0 ? 3 : 1; i > 0; i--)
                if (!_llegadas.TrySpawnExternalTableServiceGroup(UnityEngine.Random.Range(1, 5), out _, out string error)) Debug.Log("DEMO COCINA: no llega otro grupo: " + error);
        }

        /// <summary>Mientras los clientes aun comen no hay platos: si el marmiton lleva un rato parado, se ensucia otra mesa.</summary>
        private void DarFaena()
        {
            bool ocupado = _lavado.Pending + _lavado.Washing > 0 || !_lavado.IsServiceRunning;
            if (ocupado || _quieto <= 0f) _quieto = Time.time + 14f;
            if (ocupado || Time.time < _quieto) return;
            _quieto = 0f;
            Ensuciar();
        }

        // ---------------------------------------------------------------- obra

        private Vector3 En(float u, float v) => _centro + _u * u + _v * v;

        private static Vector3 AlEje(Vector3 d) => Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));

        private IEnumerator Construir()
        {
            var obra = FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
            var sesion = FindFirstObjectByType<BistroBuilderEditRuntimeCoordinator>();
            var muebles = FindFirstObjectByType<RestaurantPlaceableRegistry>();
            BistroBuilderProfessionalCameraController camara = FindFirstObjectByType<BistroBuilderCameraInspectionService>().Controller;
            // La cocina se orienta para verla desde la camara del restaurante.
            _v = AlEje(Vector3.ProjectOnPlane(camara.ControlledCamera.transform.forward, Vector3.up));
            _u = Vector3.Cross(Vector3.up, _v);
            _giro = Quaternion.LookRotation(_v).eulerAngles.y;
            if (Boton("EditWalls") != null) Boton("EditWalls").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);

            Bounds[] ocupado = muebles.RegisteredPlaceables.Where(o => o).SelectMany(o => o.GetComponentsInChildren<MeshRenderer>()).Select(r => r.bounds).ToArray();
            GameObject puerta = GameObject.Find("RestaurantEntrancePoint");
            var pase = FindFirstObjectByType<KitchenSystem>();
            Vector3 entrada = puerta != null ? puerta.transform.position : Vector3.zero;
            Debug.Log($"DEMO COCINA: entrada {entrada}, pase {(pase != null && pase.PickupPoint != null ? pase.PickupPoint.position.ToString() : "-")}, u {_u}, v {_v}, mesas " +
                string.Join(" ", FindObjectsByType<RestaurantTable>(FindObjectsSortMode.None).Select(t => t.transform.position.ToString("F1"))));
            Vector3 semi = Abs(_u) * (Ancho * 0.5f) + Abs(_v) * (Fondo * 0.5f);
            var sitios = new List<(float nota, Vector3 centro)>();
            for (float x = -16f; x <= 16f; x += 0.5f)
            for (float z = -16f; z <= 16f; z += 0.5f)
            {
                var c = new Vector3(x, 0f, z);
                var caja = new Bounds(c + Vector3.up, semi * 2f + new Vector3(0.9f, 3f, 0.9f));
                if (ocupado.Any(b => b.Intersects(caja)) || caja.Contains(entrada + Vector3.up)) continue;
                float nota = Vector3.Distance(c, entrada);
                if (pase != null && pase.PickupPoint != null)
                {
                    Vector3 p = pase.PickupPoint.position;
                    if (caja.Contains(new Vector3(p.x, 1f, p.z))) continue;
                    // Cuanto mas cerca del pase, mejor: por ahi recogen los platos los camareros.
                    nota -= 1.5f * Vector3.Distance(c, new Vector3(p.x, 0, p.z));
                }
                sitios.Add((nota, c));
            }
            string error = "";
            bool hecha = false;
            foreach ((float _, Vector3 c) in sitios.OrderByDescending(s => s.nota))
            {
                Vector2 a = Plano(c - semi), b = Plano(c + semi);
                if (!obra.TryPreviewRoomAtPlanPoints(a, b, BistroBuilderRoomUses.Kitchen, out error)) continue;
                _centro = c;
                Privado(obra, "ConfirmTwoClick", b);
                if (obra.IsRoomPurposePending && !obra.TryChooseRoomPurpose(BistroBuilderRoomUses.Kitchen, out error)) { obra.CancelRoomPurpose(); continue; }
                hecha = sesion.Session.RoomProjections.Any(r => BistroBuilderRoomUses.ZoneForRoom(sesion.Session.Draft, r)?.zoneDefinitionId == BistroBuilderRoomUses.Kitchen);
                if (hecha) break;
            }
            if (!hecha) { Fallo("no hay sitio para la cocina (" + sitios.Count + " probados). " + error); yield break; }
            Debug.Log("DEMO COCINA: cocina en " + _centro);
            yield return Esperar(() => !obra.ConstructionEffects.IsPlaying, 6f);

            int huecos = sesion.Session.Draft.openings.Count;
            foreach (float u in new[] { 1.75f, 1.4f, -1.75f })
            {
                obra.SetMode(BistroBuilderConstructionRuntimeMode.Door);
                Privado(obra, "PlaceOpening", Plano(En(u, -Fondo * 0.5f)));
                if (sesion.Session.Draft.openings.Count > huecos) break;
            }
            if (sesion.Session.Draft.openings.Count == huecos) Debug.LogWarning("DEMO COCINA: no se ha podido poner la puerta.");
            obra.SetMode(BistroBuilderConstructionRuntimeMode.Furniture);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        private static Vector2 Plano(Vector3 p) => new Vector2(p.x, p.z);
        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        private static void Privado(object o, string metodo, params object[] datos)
        {
            MethodInfo m = o.GetType().GetMethod(metodo, BindingFlags.Instance | BindingFlags.NonPublic);
            if (m == null) throw new MissingMethodException(o.GetType().Name, metodo);
            m.Invoke(o, datos);
        }

        private IEnumerator Amueblar()
        {
            _edicion = FindFirstObjectByType<RestaurantEditInteractionController>();
            _compra = FindFirstObjectByType<RestaurantPlaceableCreationService>();
            _catalogo = Resources.FindObjectsOfTypeAll<RestaurantPlaceableCatalogDefinition>().FirstOrDefault(c => c.TryGetItem("bb_kitchen_mesa_trabajo_01", out _));
            _confirmar = typeof(RestaurantEditInteractionController).GetMethod("CommitActivePlacement", BindingFlags.Instance | BindingFlags.NonPublic);
            if (_catalogo == null || _confirmar == null) { Fallo("no está el catálogo de cocina."); yield break; }
            if (Boton("EditBuild") != null) Boton("EditBuild").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.4f);
            _edicion.SetWorldInputSuppressed(true);
            foreach ((string id, float u, float v, Vector3 frente) in new[]
            {
                ("bb_kitchen_mesa_trabajo_01", 0.1f, -0.5f, _v),
                // En la pared de la derecha la sarten queda del lado de la camara y la olla no la tapa.
                ("bb_kitchenequipment_1c05567d4dbd4ec3991f58326e6f0310", 2.05f, 0.85f, -_u),
                ("bb_kitchenequipment_d741de3aee924562a2198358397f159d", -0.35f, 1.42f, -_v),
                ("bb_kitchen_lavavajillas_01", -2.2f, 0.2f, _u),
                ("bb_kitchen_fregadero_01", -2.2f, 1.35f, _u),
                ("bb_dining_cubobasura", 0.6f, 1.85f, -_v)
            })
            {
                if (!_catalogo.TryGetItem(id, out RestaurantPlaceableItemDefinition item)) { Fallo("no está en el catálogo: " + id); yield break; }
                if (!Colocar(item, En(u, v), Quaternion.LookRotation(frente), out string porque)) { Fallo(item.DisplayName + ": " + porque); yield break; }
                yield return null;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--bb-demo-barra") >= 0) yield return PonerBarra();
            _edicion.ClearSelection();
            _edicion.SetWorldInputSuppressed(false);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        /// <summary>Con barra la carta ofrece bebidas y cada comensal pide plato y bebida: es la comanda larga para medir tiempos.</summary>
        private IEnumerator PonerBarra()
        {
            const string id = "bb_roomkit_arctic_curve_four_seats";
            var catalogo = Resources.FindObjectsOfTypeAll<RestaurantPlaceableCatalogDefinition>().FirstOrDefault(c => c.TryGetItem(id, out _));
            if (catalogo == null) { Fallo("no está en el catálogo: " + id); yield break; }
            catalogo.TryGetItem(id, out RestaurantPlaceableItemDefinition barra);
            string porque = "";
            for (float z = 3f; z >= -7f; z -= 1.5f)
            for (float x = -8f; x <= 10f; x += 1.5f)
            {
                if (Colocar(barra, new Vector3(x, 0f, z), Quaternion.identity, out porque)) { Debug.Log($"DEMO COCINA: barra en {x}, {z}"); yield break; }
                yield return null;
            }
            Fallo("barra: " + porque);
        }

        private bool Colocar(RestaurantPlaceableItemDefinition item, Vector3 sitio, Quaternion giro, out string porque)
        {
            porque = "";
            _edicion.ClearSelection();
            if (!_edicion.TryBeginPlaceableCreation(item)) { porque = "no se puede comprar"; return false; }
            var reglas = FindFirstObjectByType<BistroBuilderRoomUsePlacementRule>();
            if (item.RequiresWallSupport && reglas != null &&
                reglas.TryPickWallFixture(item, new Ray(sitio + Vector3.up * 1.1f, giro * Vector3.back), 3f, out Pose pared))
            {
                sitio = pared.position;
                giro = pared.rotation;
            }
            // Primero el sitio exacto y despues alrededor, de cinco en cinco centimetros.
            for (int anillo = 0; anillo <= 10; anillo++)
            for (int a = -anillo; a <= anillo; a++)
            for (int b = -anillo; b <= anillo; b++)
            {
                if (Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)) != anillo) continue;
                Vector3 p = sitio + _u * (a * 0.05f) + _v * (b * 0.05f);
                if (!_edicion.TryPreviewActivePlacementAtWorldPose(p, giro, out var veredicto, out _) || !veredicto.IsValid)
                {
                    if (anillo == 0) porque = veredicto.UserMessage;
                    continue;
                }
                _confirmar.Invoke(_edicion, null);
                if (_compra.HasActiveCreation) { porque = _edicion.PlacementRejectionMessage; _edicion.CancelActivePlacement(); return false; }
                if (anillo > 0) Debug.Log($"DEMO COCINA: {item.DisplayName} se corre {a * 5}, {b * 5} cm ({porque})");
                return true;
            }
            _edicion.CancelActivePlacement();
            return false;
        }
    }
}
