using System;
using System.Collections.Generic;
using BistroBuilder.Marmiton;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>
    /// Pone en la cocina a los cocineros del turno, prepara sus puestos en la mesa de trabajo y los fogones y les pasa lo
    /// que la cocina les ha asignado. Solo se ve: los tiempos y la calidad los sigue llevando BistroBuilderAdvancedKitchenService.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CocineroPresencia : MonoBehaviour
    {
        public struct Tarea
        {
            public string clave, linea, plato;
            public TipoPuesto puesto;
        }

        private const float Intervalo = 0.4f;

        private readonly Dictionary<string, CocineroAgente> _agentes = new Dictionary<string, CocineroAgente>();
        private readonly Dictionary<RestaurantPlaceableObject, CocineroAgente> _ocupados = new Dictionary<RestaurantPlaceableObject, CocineroAgente>();
        private readonly List<CocineroPuesto> _puestos = new List<CocineroPuesto>();
        private readonly List<RestaurantPlaceableObject> _instalados = new List<RestaurantPlaceableObject>();
        private readonly List<string> _turno = new List<string>();
        private readonly List<string> _sobran = new List<string>();
        private readonly List<(string cocinero, long orden, Tarea tarea)> _activas = new List<(string, long, Tarea)>();
        private readonly HashSet<string> _hechas = new HashSet<string>(StringComparer.Ordinal);
        private RestaurantServiceStateService _servicio;
        private RestaurantEditModeService _edicion;
        private BistroBuilderAdvancedKitchenService _cocina;
        private BistroBuilderStaffScheduleService _horarios;
        private BistroBuilderCanonicalOrderIntegrationService _comandas;
        private RestaurantAreaRegistry _zonas;
        private RestaurantPlaceableRegistry _muebles;
        private int _revision = int.MinValue;
        private float _siguiente;

        public CocineroPerfil Perfil { get; private set; }
        public BistroBuilderNavigationService Navegacion { get; private set; }
        public IReadOnlyCollection<CocineroAgente> Agentes => _agentes.Values;
        public IReadOnlyList<CocineroPuesto> Puestos => _puestos;
        public bool EnServicio => _servicio != null && _servicio.CurrentState is RestaurantServiceState.Open or RestaurantServiceState.Closing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Instalar()
        {
            if (FindFirstObjectByType<CocineroPresencia>() != null || FindFirstObjectByType<RestaurantServiceStateService>() == null) return;
            new GameObject("BB_Cocineros").AddComponent<CocineroPresencia>();
        }

        private void Awake()
        {
            Perfil = Resources.Load<CocineroPerfil>(CocineroPerfil.Ruta);
            _servicio = FindFirstObjectByType<RestaurantServiceStateService>();
            _edicion = FindFirstObjectByType<RestaurantEditModeService>();
            _cocina = FindFirstObjectByType<BistroBuilderAdvancedKitchenService>();
            _horarios = FindFirstObjectByType<BistroBuilderStaffScheduleService>();
            _comandas = FindFirstObjectByType<BistroBuilderCanonicalOrderIntegrationService>();
            _zonas = FindFirstObjectByType<RestaurantAreaRegistry>();
            _muebles = FindFirstObjectByType<RestaurantPlaceableRegistry>();
            Navegacion = FindFirstObjectByType<BistroBuilderNavigationService>();
            if (Perfil != null && Perfil.Personaje != null && _cocina != null && _horarios != null && _comandas != null) return;
            Debug.LogError("No se pueden mostrar los cocineros: falta el perfil en Resources/" + CocineroPerfil.Ruta + " o algun servicio de cocina.", this);
            enabled = false;
        }

        private void Update()
        {
            if (Time.unscaledTime < _siguiente) return;
            _siguiente = Time.unscaledTime + Intervalo;
            if (BistroBuilderActiveServiceRuntimeLoadScope.IsRestoring || (_edicion != null && _edicion.IsEditModeActive))
            {
                Recoger();
                return;
            }

            _turno.Clear();
            if (EnServicio)
                _horarios.CopyScheduledForAdapter(_horarios.CurrentDayIndex, _comandas.CurrentMealService, BistroBuilderStaffOperationalAdapterIds.CookAgent, _turno);
            LeerComandas();

            _sobran.Clear();
            foreach (KeyValuePair<string, CocineroAgente> a in _agentes)
                if (a.Value == null || (!_turno.Contains(a.Key) && !a.Value.Gestos.Ocupado)) _sobran.Add(a.Key);
            foreach (string id in _sobran) Retirar(id);
            if (_turno.Count == 0)
            {
                if (_agentes.Count == 0) Recoger();
                return;
            }
            MontarPuestos();
            if (_puestos.Count == 0) return;
            foreach (string id in _turno)
                if (!_agentes.ContainsKey(id)) Entrar(id);
        }

        // ---------------------------------------------------------------- comandas

        private void LeerComandas()
        {
            _activas.Clear();
            if (!EnServicio) { _hechas.Clear(); return; }
            if (!_cocina.TryBuildSnapshot(out BistroBuilderAdvancedKitchenSnapshot foto, out _)) return;
            foreach (BistroBuilderKitchenStationSnapshot e in foto.stations)
            {
                TipoPuesto? puesto = PuestoPara(e.kind);
                if (puesto == null) continue;
                foreach (BistroBuilderKitchenTaskSnapshot t in e.tasks)
                    if (t.active)
                        _activas.Add((t.cookEmployeeId, t.sequence, new Tarea { clave = t.lineId + ":" + t.stageIndex, linea = t.lineId, plato = t.dishId, puesto = puesto.Value }));
            }
        }

        private static TipoPuesto? PuestoPara(BistroBuilderKitchenStationKind clase) => clase switch
        {
            BistroBuilderKitchenStationKind.ColdPrep or BistroBuilderKitchenStationKind.Pastry => TipoPuesto.Corte,
            BistroBuilderKitchenStationKind.Plating => TipoPuesto.Emplatado,
            BistroBuilderKitchenStationKind.Range or BistroBuilderKitchenStationKind.Grill => TipoPuesto.Sarten,
            BistroBuilderKitchenStationKind.Oven or BistroBuilderKitchenStationKind.Fryer => TipoPuesto.Olla,
            _ => null
        };

        private bool Buscar(CocineroAgente quien, out Tarea tarea)
        {
            tarea = default;
            long antes = long.MaxValue;
            foreach ((string cocinero, long orden, Tarea t) in _activas)
            {
                if (orden >= antes || _hechas.Contains(t.clave) || (t.puesto == TipoPuesto.Emplatado && _hechas.Contains(t.linea))) continue;
                if (!string.IsNullOrEmpty(cocinero) && cocinero != quien.Empleado && _agentes.ContainsKey(cocinero)) continue;
                if (!SePuedeReservar(t.puesto, quien)) continue;
                antes = orden;
                tarea = t;
            }
            return antes != long.MaxValue;
        }

        public bool HayTarea(CocineroAgente quien) => Buscar(quien, out _);

        public bool TomarTarea(CocineroAgente quien, out Tarea tarea)
        {
            if (!Buscar(quien, out tarea)) return false;
            _hechas.Add(tarea.clave);
            return true;
        }

        public void DarPorEmplatada(Tarea tarea) => _hechas.Add(tarea.linea);

        public bool SigueActiva(Tarea tarea)
        {
            foreach ((_, _, Tarea t) in _activas)
                if (t.clave == tarea.clave) return true;
            return false;
        }

        // ---------------------------------------------------------------- puestos

        /// <summary>Con dos cocineros, cada mueble es de uno: a medio metro se estorbarian.</summary>
        private bool Libre(CocineroPuesto p, CocineroAgente quien) => p != null && p.Mueble != null &&
            (!_ocupados.TryGetValue(p.Mueble, out CocineroAgente otro) || otro == null || otro == quien);

        private bool SePuedeReservar(TipoPuesto tipo, CocineroAgente quien) => _puestos.Exists(p => p.Tipo == tipo && Libre(p, quien));

        public CocineroPuesto Reservar(TipoPuesto tipo, CocineroAgente quien)
        {
            CocineroPuesto mejor = null;
            float cerca = float.PositiveInfinity;
            foreach (CocineroPuesto p in _puestos)
            {
                if (p == null || p.Tipo != tipo || !Libre(p, quien)) continue;
                float d = (p.transform.position - quien.transform.position).sqrMagnitude;
                if (d >= cerca) continue;
                cerca = d;
                mejor = p;
            }
            if (mejor == null) return null;
            Soltar(quien);
            _ocupados[mejor.Mueble] = quien;
            return mejor;
        }

        public void Soltar(CocineroAgente quien)
        {
            foreach (KeyValuePair<RestaurantPlaceableObject, CocineroAgente> p in new List<KeyValuePair<RestaurantPlaceableObject, CocineroAgente>>(_ocupados))
                if (p.Value == quien || p.Value == null) _ocupados.Remove(p.Key);
        }

        private void MontarPuestos()
        {
            int revision = Navegacion != null ? Navegacion.Revision : 0;
            if (_puestos.Count > 0 && revision == _revision && !_puestos.Exists(p => p == null || p.Mueble == null)) return;
            if (_puestos.Count > 0 && _agentes.Count > 0 && !_puestos.Exists(p => p == null || p.Mueble == null)) return;
            _revision = revision;
            Desmontar();
            BistroBuilderInstalledKitchenEquipment cocina = _servicio.InstalledKitchen;
            if (cocina == null) return;
            cocina.CopyInstalled(BistroBuilderKitchenEquipment.Workbench, _instalados);
            foreach (RestaurantPlaceableObject o in _instalados) PonerEnMesa(o);
            cocina.CopyInstalled(BistroBuilderKitchenEquipment.Range, _instalados);
            foreach (RestaurantPlaceableObject o in _instalados)
            {
                // La olla va en el fuego de la izquierda y la sarten en el de la derecha.
                Poner(TipoPuesto.Sarten, o, 0f);
                Poner(TipoPuesto.Olla, o, 0f);
            }
        }

        private bool Poner(TipoPuesto tipo, RestaurantPlaceableObject mueble, float desplaza)
        {
            if (!mueble.TryGetComponent(out RestaurantPlacementFootprint _)) return false;
            Pose p = CocineroPuesto.Calcular(Perfil, tipo, mueble, desplaza);
            if (!SitioPersonal.Libre(p.position, mueble.transform, _zonas, _muebles)) return false;
            _puestos.Add(CocineroPuesto.Crear(Perfil, tipo, mueble, desplaza, transform));
            return true;
        }

        /// <summary>
        /// En la mesa caben el corte (a su izquierda) y el emplatado (a su derecha), evitando lo que haya encima (freidora,
        /// cafetera...). Los tramos se miden a lo largo de la mesa, hacia la derecha del cocinero.
        /// </summary>
        private void PonerEnMesa(RestaurantPlaceableObject mesa)
        {
            if (!mesa.TryGetComponent(out RestaurantPlacementFootprint huella)) return;
            RestaurantPlacementShape s = huella.BuildCurrentShape();
            Vector3 derecha = Quaternion.LookRotation(-s.ForwardAxis, Vector3.up) * Vector3.right;
            var tramos = new List<Vector2>();
            foreach (RestaurantPlaceableObject o in _muebles.RegisteredPlaceables)
            {
                if (o == null || o == mesa || !o.isActiveAndEnabled || !o.TryGetComponent(out RestaurantPlacementFootprint h)) continue;
                RestaurantPlacementShape c = h.BuildCurrentShape();
                Vector3 d = c.Center - s.Center;
                if (Mathf.Abs(Vector3.Dot(d, s.RightAxis)) > s.HalfWidth || Mathf.Abs(Vector3.Dot(d, s.ForwardAxis)) > s.HalfDepth) continue;
                float x = Vector3.Dot(d, derecha), r = c.CalculateProjectionRadius(derecha);
                tramos.Add(new Vector2(x - r, x + r));
            }
            foreach ((TipoPuesto tipo, float desde, float hasta, float[] sitios) in new[]
            {
                (TipoPuesto.Corte, -0.16f, 0.32f, new[] { -0.5f, -0.3f, 0.45f, 0.1f }),
                (TipoPuesto.Emplatado, 0.02f, 0.64f, new[] { 0.1f, 0.2f, -0.8f, -0.4f })
            })
                foreach (float x in sitios)
                {
                    var t = new Vector2(x + desde, x + hasta);
                    if (t.x < -s.HalfWidth || t.y > s.HalfWidth || tramos.Exists(u => u.x < t.y && t.x < u.y) || !Poner(tipo, mesa, x)) continue;
                    tramos.Add(t);
                    break;
                }
        }

        private void Desmontar()
        {
            foreach (CocineroPuesto p in _puestos)
                if (p != null) Destroy(p.gameObject);
            _puestos.Clear();
            _ocupados.Clear();
        }

        // ---------------------------------------------------------------- personal

        private void Entrar(string id)
        {
            GameObject o = Instantiate(Perfil.Personaje, transform);
            o.name = "Cocinero_" + id;
            var a = o.AddComponent<CocineroAgente>();
            _agentes[id] = a;
            a.Empezar(this, id);
        }

        private void Retirar(string id)
        {
            if (!_agentes.TryGetValue(id, out CocineroAgente a)) return;
            _agentes.Remove(id);
            if (a != null) Destroy(a.gameObject);
        }

        private void Recoger()
        {
            foreach (CocineroAgente a in _agentes.Values)
                if (a != null) Destroy(a.gameObject);
            _agentes.Clear();
            if (_puestos.Count > 0) Desmontar();
            _hechas.Clear();
        }
    }
}
