using System;
using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>
    /// Hace los gestos del marmiton: reproduce la animacion y mueve a la vez los objetos (platos, esponja, puerta y cesta).
    ///
    ///   gestos.ColocarAnte(mueble);                         // lo pone en el sitio exacto (o lee DondePonerse y llevalo andando)
    ///   gestos.Hacer(GestoMarmiton.AbrirLavavajillas, mueble);
    ///
    /// Los platos que coloca se quedan en la cesta o en la pila (hijos de esa pieza) hasta llamar a RetirarPlatos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarmitonGestos : MonoBehaviour
    {
        private const string PlatoDejado = "PlatoDejado";

        [SerializeField] private Animator animator;
        [SerializeField] private MarmitonDatosGestos datos;
        [SerializeField] private GameObject platoPrefab;
        [SerializeField] private GameObject esponjaPrefab;
        [SerializeField, Range(0f, 0.5f)] private float mezcla = 0.15f;

        /// <summary>Se avisa al terminar un gesto (los que no son en bucle).</summary>
        public event Action<GestoMarmiton> Terminado;

        private readonly Dictionary<string, Transform> _propios = new Dictionary<string, Transform>();
        private readonly Dictionary<string, Quaternion> _base = new Dictionary<string, Quaternion>();
        private MarmitonDatosGestos.Gesto _gesto;
        private GestoMarmiton _cual;
        private MuebleMarmiton _mueble;

        public bool Ocupado => _gesto != null;

        /// <summary>Pasa de reposo a andar y al reves. El ritmo adapta la zancada a la velocidad real.</summary>
        public void Andar(bool anda, float ritmo = 1f)
        {
            if (_gesto != null) return;
            animator.speed = anda ? ritmo : 1f;
            if (_andando == anda) return;
            _andando = anda;
            animator.CrossFadeInFixedTime(anda ? "Andar" : "Reposo", 0.2f);
        }

        private bool _andando;

        public GestoMarmiton Actual => _cual;

        /// <summary>Donde tienen que estar los pies del marmiton (y hacia donde mira) para hacer el gesto en ese mueble.</summary>
        public Pose DondePonerse(GestoMarmiton gesto, MuebleMarmiton mueble)
        {
            MarmitonDatosGestos.Pieza p = datos.Buscar(gesto)?.Buscar(mueble.NombrePieza);
            if (p == null) throw new ArgumentException($"El gesto {gesto} no se hace en {mueble.NombrePieza}.");
            p.Evaluar(0f, out Vector3 pos, out Quaternion rot);
            Quaternion giro = mueble.transform.rotation * Quaternion.Inverse(rot);
            return new Pose(mueble.transform.position - giro * pos, giro);
        }

        public void ColocarAnte(GestoMarmiton gesto, MuebleMarmiton mueble)
        {
            Pose p = DondePonerse(gesto, mueble);
            transform.SetPositionAndRotation(p.position, p.rotation);
        }

        /// <summary>Empieza el gesto. LavarPlatos sigue en bucle hasta Parar(). Devuelve false si no se puede.</summary>
        public bool Hacer(GestoMarmiton gesto, MuebleMarmiton mueble)
        {
            MarmitonDatosGestos.Gesto g = datos != null ? datos.Buscar(gesto) : null;
            if (g == null || mueble == null || g.Buscar(mueble.NombrePieza) == null)
            {
                Debug.LogWarning($"MarmitonGestos: no se puede hacer {gesto} en {(mueble != null ? mueble.name : "ningun mueble")}.", this);
                return false;
            }
            Limpiar();
            _andando = false;
            animator.speed = 1f;
            _gesto = g;
            _cual = gesto;
            _mueble = mueble;
            foreach (MarmitonDatosGestos.Pieza p in g.piezas)
            {
                if (mueble.Pieza(p.nombre) != null) continue;
                // Al cerrar, los platos son los que ya estan en la cesta; al lavar, los de la pila.
                if (gesto == GestoMarmiton.CerrarLavavajillas || p.nombre.StartsWith("pila", StringComparison.Ordinal)) continue;
                GameObject prefab = p.nombre == "esponja" ? esponjaPrefab : platoPrefab;
                if (prefab == null) continue;
                GameObject o = Instantiate(prefab, transform);
                o.name = p.nombre;
                _propios[p.nombre] = o.transform;
                _base[p.nombre] = o.transform.localRotation;
            }
            Mover(0f);
            animator.CrossFadeInFixedTime(gesto.ToString(), mezcla, 0, 0f);
            if (gesto == GestoMarmiton.PlatosAlFregadero && mueble.Efecto != null) mueble.Efecto.Llenar(true);
            if (gesto == GestoMarmiton.LavarPlatos && mueble.Efecto != null)
            {
                mueble.Efecto.Asignar(_propios["plato"], _propios["esponja"]);
                mueble.Efecto.Empezar();
            }
            return true;
        }

        /// <summary>Corta el gesto (es como se termina LavarPlatos) y vuelve a la postura de reposo.</summary>
        public void Parar()
        {
            if (_gesto == null) return;
            GestoMarmiton g = _cual;
            Limpiar();
            animator.CrossFadeInFixedTime("Reposo", mezcla);
            Terminado?.Invoke(g);
        }

        public static void RetirarPlatos(MuebleMarmiton mueble)
        {
            foreach (Transform t in mueble.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name == PlatoDejado) Destroy(t.gameObject);
            if (mueble.Efecto != null) mueble.Efecto.Llenar(false);
        }

        private void LateUpdate()
        {
            if (_gesto == null) return;
            // El mueble puede desaparecer a mitad de un gesto (al cargar una partida).
            if (_mueble == null) { Limpiar(); return; }
            // El tiempo sale siempre del Animator: asi los objetos no se separan de las manos aunque cambie la velocidad,
            // haya pausas o el bucle lleve minutos.
            if (!TiempoAnimacion(out float normal)) return;
            bool bucle = _cual == GestoMarmiton.LavarPlatos;
            float t = bucle ? Mathf.Repeat(normal, 1f) : Mathf.Clamp01(normal);
            Mover(t * (_gesto.fotogramas - 1));
            if (!bucle && normal >= 1f) Acabar();
        }

        private bool TiempoAnimacion(out float normal)
        {
            AnimatorStateInfo e = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            normal = e.normalizedTime;
            return e.IsName(_cual.ToString());
        }

        private void Mover(float fotograma)
        {
            foreach (MarmitonDatosGestos.Pieza p in _gesto.piezas)
            {
                if (p.nombre == _mueble.NombrePieza) continue;      // el mueble no se mueve
                p.Evaluar(fotograma, out Vector3 pos, out Quaternion rot);
                if (_propios.TryGetValue(p.nombre, out Transform o))
                    o.SetPositionAndRotation(transform.TransformPoint(pos), transform.rotation * rot * _base[p.nombre]);
                else
                    _mueble.MoverPieza(p.nombre, transform.TransformPoint(pos), transform.rotation * rot);
            }
        }

        private void Acabar()
        {
            GestoMarmiton g = _cual;
            Transform destino = g == GestoMarmiton.ColocarPlatos ? _mueble.Pieza("cesta") : g == GestoMarmiton.PlatosAlFregadero ? _mueble.transform : null;
            if (destino != null)
            {
                foreach (Transform o in _propios.Values)
                {
                    o.name = PlatoDejado;
                    o.SetParent(destino, true);
                }
                _propios.Clear();
            }
            Limpiar();
            animator.CrossFadeInFixedTime("Reposo", mezcla);
            Terminado?.Invoke(g);
        }

        private void Limpiar()
        {
            if (_mueble != null && _mueble.Efecto != null) _mueble.Efecto.Parar();
            foreach (Transform o in _propios.Values)
                if (o != null) Destroy(o.gameObject);
            _propios.Clear();
            _base.Clear();
            _gesto = null;
            _mueble = null;
        }

        private void OnDisable() => Limpiar();
    }
}
