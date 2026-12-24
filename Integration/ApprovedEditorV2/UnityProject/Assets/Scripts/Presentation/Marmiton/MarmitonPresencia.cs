using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>
    /// Pone en la cocina a los marmitones del turno y les reparte puestos de lavado. Con lavavajillas y fregadero
    /// instalados a la vez se usa siempre el lavavajillas.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarmitonPresencia : MonoBehaviour
    {
        private const float Intervalo = 0.5f;
        private const float Cuerpo = 0.12f;

        private readonly Dictionary<string, MarmitonAgente> _agentes = new Dictionary<string, MarmitonAgente>();
        private readonly Dictionary<MuebleMarmiton, MarmitonAgente> _ocupados = new Dictionary<MuebleMarmiton, MarmitonAgente>();
        private readonly List<RestaurantPlaceableObject> _instalados = new List<RestaurantPlaceableObject>();
        private readonly List<MuebleMarmiton> _puestos = new List<MuebleMarmiton>();
        private readonly List<string> _turno = new List<string>();
        private readonly List<string> _sobran = new List<string>();
        private BistroBuilderKitchenPorterService _lavado;
        private RestaurantServiceStateService _servicio;
        private RestaurantEditModeService _edicion;
        private readonly Dictionary<MuebleMarmiton, bool> _libres = new Dictionary<MuebleMarmiton, bool>();
        private RestaurantAreaRegistry _zonas;
        private RestaurantPlaceableRegistry _muebles;
        private int _revision = -1;
        private float _siguiente;

        public MarmitonPerfil Perfil { get; private set; }
        public BistroBuilderNavigationService Navegacion { get; private set; }
        public BistroBuilderKitchenPorterService Lavado => _lavado;
        public IReadOnlyCollection<MarmitonAgente> Agentes => _agentes.Values;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Instalar()
        {
            if (FindFirstObjectByType<MarmitonPresencia>() != null || FindFirstObjectByType<RestaurantServiceStateService>() == null) return;
            new GameObject("BB_Marmitones").AddComponent<MarmitonPresencia>();
        }

        private void Awake()
        {
            Perfil = Resources.Load<MarmitonPerfil>(MarmitonPerfil.Ruta);
            _servicio = FindFirstObjectByType<RestaurantServiceStateService>();
            _edicion = FindFirstObjectByType<RestaurantEditModeService>();
            _zonas = FindFirstObjectByType<RestaurantAreaRegistry>();
            _muebles = FindFirstObjectByType<RestaurantPlaceableRegistry>();
            Navegacion = FindFirstObjectByType<BistroBuilderNavigationService>();
            if (Perfil != null && Perfil.Personaje != null) return;
            Debug.LogError("Falta el perfil del marmiton en Resources/" + MarmitonPerfil.Ruta + ".", this);
            enabled = false;
        }

        private void OnDisable()
        {
            if (_lavado != null) _lavado.RuntimeReset -= RetirarTodos;
        }

        private void Update()
        {
            if (Time.unscaledTime < _siguiente) return;
            _siguiente = Time.unscaledTime + Intervalo;
            if (_lavado == null)
            {
                _lavado = FindFirstObjectByType<BistroBuilderKitchenPorterService>();
                if (_lavado == null) return;
                _lavado.RuntimeReset += RetirarTodos;
            }
            if (BistroBuilderActiveServiceRuntimeLoadScope.IsRestoring || (_edicion != null && _edicion.IsEditModeActive))
            {
                RetirarTodos();
                return;
            }

            ActualizarPuestos();
            if (_lavado.IsServiceRunning)
            {
                _lavado.CopyPortersOnDuty(_turno);
                // Sin un puesto donde lavar (o sin nadie) las tandas no se acumulan.
                if (_puestos.Count == 0 || _turno.Count == 0) _lavado.ClearPending();
            }
            else
            {
                // Al cerrar terminan los platos que quedan y se van.
                if (_puestos.Count == 0) _lavado.ClearPending();
                if (_lavado.Pending + _lavado.Washing == 0) _turno.Clear();
            }

            _sobran.Clear();
            foreach (KeyValuePair<string, MarmitonAgente> a in _agentes)
                if (a.Value == null || (!_turno.Contains(a.Key) && !a.Value.Trabajando)) _sobran.Add(a.Key);
            foreach (string id in _sobran) Retirar(id);
            if (_puestos.Count == 0) return;
            foreach (string id in _turno)
                if (!_agentes.ContainsKey(id)) Entrar(id);
        }

        private void ActualizarPuestos()
        {
            _puestos.Clear();
            BistroBuilderInstalledKitchenEquipment cocina = _servicio.InstalledKitchen;
            if (cocina == null) return;
            cocina.CopyWashingStations(_instalados);
            foreach (RestaurantPlaceableObject o in _instalados)
            {
                var m = o.GetComponentInChildren<MuebleMarmiton>();
                if (m != null) _puestos.Add(m);
            }
            // Un puesto tapado por otro mueble solo se usa si no hay otro mejor.
            if (_puestos.Exists(SePuedeUsar)) _puestos.RemoveAll(m => !SePuedeUsar(m));
            if (_puestos.Exists(m => m.EsLavavajillas)) _puestos.RemoveAll(m => !m.EsLavavajillas);
        }

        private bool SePuedeUsar(MuebleMarmiton m)
        {
            int revision = Navegacion != null ? Navegacion.Revision : 0;
            if (revision != _revision)
            {
                _revision = revision;
                _libres.Clear();
            }
            if (_libres.TryGetValue(m, out bool libre)) return libre;
            libre = SitioLibre(m);
            _libres[m] = libre;
            return libre;
        }

        private bool SitioLibre(MuebleMarmiton m)
        {
            var gestos = Perfil.Personaje.GetComponent<MarmitonGestos>();
            Vector3 pies = gestos.DondePonerse(m.EsLavavajillas ? GestoMarmiton.AbrirLavavajillas : GestoMarmiton.PlatosAlFregadero, m).position;
            if (_zonas != null && _zonas.TryFindAreaContainingPosition(m.transform.position, out RestaurantArea suya, false) &&
                (!_zonas.TryFindAreaContainingPosition(pies, out RestaurantArea zona, false) || zona != suya)) return false;
            if (_muebles == null) return true;
            foreach (RestaurantPlaceableObject o in _muebles.RegisteredPlaceables)
            {
                if (o == null || !o.isActiveAndEnabled || m.transform.IsChildOf(o.transform) || !o.TryGetComponent(out RestaurantPlacementFootprint huella) ||
                    !huella.BlocksOtherPlacements || (o.ItemDefinition != null && o.ItemDefinition.WallMountBottomMeters > 1f)) continue;
                RestaurantPlacementShape s = huella.BuildCurrentShape();
                Vector3 d = pies - s.Center;
                if (Mathf.Abs(Vector3.Dot(d, s.RightAxis)) < s.HalfWidth + Cuerpo && Mathf.Abs(Vector3.Dot(d, s.ForwardAxis)) < s.HalfDepth + Cuerpo) return false;
            }
            return true;
        }

        /// <summary>El puesto preferente mas cercano que no usa otro companero.</summary>
        public MuebleMarmiton Puesto(MarmitonAgente quien)
        {
            MuebleMarmiton mejor = null;
            float cerca = float.PositiveInfinity;
            foreach (MuebleMarmiton m in _puestos)
            {
                if (m == null || (_ocupados.TryGetValue(m, out MarmitonAgente otro) && otro != null && otro != quien)) continue;
                float d = (m.transform.position - quien.transform.position).sqrMagnitude;
                if (d >= cerca) continue;
                cerca = d;
                mejor = m;
            }
            return mejor;
        }

        /// <summary>Un puesto cualquiera del turno, aunque lo este usando otro: sirve para esperar cerca.</summary>
        public MuebleMarmiton PuestoDeReferencia => _puestos.Count > 0 ? _puestos[0] : null;

        public void Ocupar(MuebleMarmiton m, MarmitonAgente quien) => _ocupados[m] = quien;

        public void Soltar(MarmitonAgente quien)
        {
            foreach (KeyValuePair<MuebleMarmiton, MarmitonAgente> p in new List<KeyValuePair<MuebleMarmiton, MarmitonAgente>>(_ocupados))
                if (p.Value == quien || p.Value == null) _ocupados.Remove(p.Key);
        }

        private void Entrar(string id)
        {
            GameObject o = Instantiate(Perfil.Personaje, transform);
            o.name = "Marmiton_" + id;
            var a = o.AddComponent<MarmitonAgente>();
            _agentes[id] = a;
            a.Empezar(this, id);
        }

        private void Retirar(string id)
        {
            if (!_agentes.TryGetValue(id, out MarmitonAgente a)) return;
            _agentes.Remove(id);
            if (a != null) Destroy(a.gameObject);
        }

        private void RetirarTodos()
        {
            if (_agentes.Count == 0) return;
            foreach (MarmitonAgente a in _agentes.Values)
                if (a != null) Destroy(a.gameObject);
            _agentes.Clear();
            _ocupados.Clear();
        }
    }
}
