using System.Collections.Generic;
using BistroBuilder.Marmiton;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>
    /// Sitio de trabajo sobre un mueble de la cocina. Su origen es donde pone los pies el cocinero y mira al mueble; los
    /// objetos (tabla, cuchillo, sarten, olla...) viven aqui y solo se mueven mientras alguien los usa.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CocineroPuesto : MonoBehaviour
    {
        private sealed class Objeto
        {
            public Transform t;
            public Vector3 reposoP, desdeP;
            public Quaternion reposoQ, desdeQ;
        }

        private readonly Dictionary<string, Objeto> _objetos = new Dictionary<string, Objeto>();
        private readonly List<string> _movidos = new List<string>();
        private ParticleSystem _fuego, _vapor;
        private GameObject _comida;
        private CocineroDatos.Gesto _gesto;
        private float _mezcla, _desdeCuando, _ocultarComida = float.PositiveInfinity;
        private bool _volviendo;

        public TipoPuesto Tipo { get; private set; }
        public RestaurantPlaceableObject Mueble { get; private set; }
        public Pose Sitio => new Pose(transform.position, transform.rotation);
        /// <summary>Un paso atras: por ahi se entra y se sale sin cruzar el mueble.</summary>
        public Vector3 Salida => transform.position - transform.forward * 0.3f;

        private static string Referencia(TipoPuesto tipo) => tipo switch
        {
            TipoPuesto.Corte => "Cortar",
            TipoPuesto.Emplatado => "EmplatarEspatula",
            TipoPuesto.Sarten => "Cocinar",
            _ => "RemoverOlla"
        };

        /// <summary>Donde van los pies para trabajar en ese mueble, corridos "desplaza" metros hacia la derecha del cocinero.</summary>
        public static Pose Calcular(CocineroPerfil perfil, TipoPuesto tipo, RestaurantPlaceableObject mueble, float desplaza)
        {
            CocineroDatos.Gesto g = perfil.Datos.Buscar(Referencia(tipo));
            RestaurantPlacementShape s = mueble.GetComponent<RestaurantPlacementFootprint>().BuildCurrentShape();
            Vector3 frente = s.ForwardAxis;
            Quaternion mira = Quaternion.LookRotation(-frente, Vector3.up);
            Vector3 derecha = mira * Vector3.right;
            Vector3 p = s.Center + frente * (s.HalfDepth + g.frente * perfil.Escala) + derecha * (desplaza - g.lado * perfil.Escala);
            p.y = mueble.transform.position.y;
            return new Pose(p, mira);
        }

        public static CocineroPuesto Crear(CocineroPerfil perfil, TipoPuesto tipo, RestaurantPlaceableObject mueble, float desplaza, Transform padre)
        {
            Pose p = Calcular(perfil, tipo, mueble, desplaza);
            var o = new GameObject("Puesto_" + tipo);
            o.transform.SetParent(padre, false);
            o.transform.SetPositionAndRotation(p.position, p.rotation);
            o.transform.localScale = Vector3.one * perfil.Escala;
            var puesto = o.AddComponent<CocineroPuesto>();
            puesto.Tipo = tipo;
            puesto.Mueble = mueble;
            puesto.Montar(perfil);
            return puesto;
        }

        private void Montar(CocineroPerfil perfil)
        {
            string mio = Tipo.ToString().ToLowerInvariant();
            foreach (CocineroDatos.Gesto g in perfil.Datos.gestos)
            {
                if (g.puesto != mio) continue;
                foreach (MarmitonDatosGestos.Pieza p in g.piezas)
                {
                    if (_objetos.ContainsKey(p.nombre)) continue;
                    GameObject prefab = perfil.Prefab(p.nombre);
                    if (prefab == null) continue;
                    GameObject o = Instantiate(prefab, transform);
                    o.name = p.nombre;
                    p.Evaluar(0f, out Vector3 pos, out Quaternion giro);
                    if (p.nombre == "cuchillo")
                    {
                        // Tumbado en la mesa, a la derecha de la tabla, con la punta hacia delante.
                        pos = new Vector3(0.225f, g.alto + 0.01f, 0.50f);
                        Vector3 punta = new Vector3(0.12f, 0f, 1f).normalized;
                        giro = Quaternion.LookRotation(Vector3.up, Vector3.Cross(punta, Vector3.up));
                    }
                    else if (p.nombre == "cucharon") pos += new Vector3(-0.01f, -0.03f, 0f);
                    o.transform.localPosition = pos;
                    o.transform.localRotation = giro;
                    _objetos[p.nombre] = new Objeto { t = o.transform, reposoP = pos, reposoQ = giro };
                }
            }
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("picado", System.StringComparison.Ordinal)) t.gameObject.SetActive(Tipo == TipoPuesto.Corte);
                if (t.name == "comida") _comida = t.gameObject;
            }
            if (Tipo == TipoPuesto.Emplatado) _comida = _objetos["pieza"].t.gameObject;
            if (_comida != null) _comida.SetActive(false);
            if (Tipo != TipoPuesto.Sarten && Tipo != TipoPuesto.Olla) return;

            Transform recipiente = _objetos[Tipo == TipoPuesto.Olla ? "olla" : "sarten"].t;
            Vector3 centro = transform.InverseTransformPoint(CentroDelRecipiente(recipiente));
            _fuego = CocineroEfectos.Fuego(transform, new Vector3(centro.x, 0.868f, centro.z), perfil.Llama);
            _vapor = CocineroEfectos.Vapor(transform, new Vector3(centro.x, Tipo == TipoPuesto.Olla ? 1.08f : 0.95f, centro.z), perfil.Vapor, Tipo == TipoPuesto.Olla);
            // La olla de caldo esta siempre a fuego lento.
            if (Tipo == TipoPuesto.Olla) { Fuego(true); Vapor(true); }
        }

        private static Vector3 CentroDelRecipiente(Transform r)
        {
            // La comida y el caldo estan centrados en el recipiente; la caja de la sarten incluye el mango.
            foreach (Renderer x in r.GetComponentsInChildren<Renderer>(true))
                if (x.name == "comida" || x.name == "caldo") return x.transform.TransformPoint(x.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            return r.position;
        }

        public void Fuego(bool si) => Encender(_fuego, si);
        public void Vapor(bool si) => Encender(_vapor, si);

        private static void Encender(ParticleSystem p, bool si)
        {
            if (p == null) return;
            if (si && !p.isEmitting) p.Play();
            else if (!si) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public void Comida(bool si)
        {
            _ocultarComida = float.PositiveInfinity;
            if (_comida != null) _comida.SetActive(si);
        }

        /// <summary>El plato servido se queda un momento en la mesa y se lo llevan.</summary>
        public void RetirarComidaEn(float segundos) => _ocultarComida = Time.time + segundos;

        /// <summary>Los objetos pasan de donde estan a la mano sin saltos.</summary>
        public void Empezar(CocineroDatos.Gesto gesto, float mezcla)
        {
            _gesto = gesto;
            _volviendo = false;
            _movidos.Clear();
            foreach (MarmitonDatosGestos.Pieza p in gesto.piezas)
                if (!p.fijo) _movidos.Add(p.nombre);
            Anotar(mezcla);
        }

        /// <summary>El cocinero deja lo que tiene en la mano en su sitio.</summary>
        public void Soltar(float mezcla)
        {
            if (_gesto == null) return;
            _gesto = null;
            _volviendo = true;
            Anotar(mezcla);
        }

        private void Anotar(float mezcla)
        {
            _mezcla = Mathf.Max(0.01f, mezcla);
            _desdeCuando = Time.time;
            foreach (string n in _movidos)
            {
                Objeto o = _objetos[n];
                o.desdeP = o.t.localPosition;
                o.desdeQ = o.t.localRotation;
            }
        }

        private float Peso => Mathf.SmoothStep(0f, 1f, (Time.time - _desdeCuando) / _mezcla);

        public void Mover(float fotograma)
        {
            if (_gesto == null) return;
            float w = Peso;
            foreach (MarmitonDatosGestos.Pieza p in _gesto.piezas)
            {
                if (p.fijo || !_objetos.TryGetValue(p.nombre, out Objeto o)) continue;
                p.Evaluar(fotograma, out Vector3 pos, out Quaternion giro);
                o.t.localPosition = Vector3.Lerp(o.desdeP, pos, w);
                o.t.localRotation = Quaternion.Slerp(o.desdeQ, giro, w);
            }
        }

        private void LateUpdate()
        {
            if (Time.time >= _ocultarComida) Comida(false);
            if (!_volviendo) return;
            float w = Peso;
            foreach (string n in _movidos)
            {
                // La comida emplatada se queda en el plato.
                if (n == "pieza") continue;
                Objeto o = _objetos[n];
                o.t.localPosition = Vector3.Lerp(o.desdeP, o.reposoP, w);
                o.t.localRotation = Quaternion.Slerp(o.desdeQ, o.reposoQ, w);
            }
            if (w >= 1f) _volviendo = false;
        }
    }
}
