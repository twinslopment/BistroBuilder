using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>
    /// Agua y jabon del gesto "Marmiton_LavarPlatos". Crea por codigo la espuma que deja la esponja en el plato, las pompas
    /// y las gotas, y mueve el agua de la pila y el chorro. No necesita prefabs ni VFX Graph; funciona en URP.
    ///
    /// Uso: ponlo en el fregadero, asigna las referencias y llama a Empezar() al entrar en el clip y a Parar() al salir.
    /// Plato y Esponja son los objetos que el marmiton lleva en las manos.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EfectoLavado : MonoBehaviour
    {
        [Header("Objetos del gesto")]
        [SerializeField] private Transform plato;
        [SerializeField] private Transform esponja;

        [Header("Piezas del fregadero")]
        [Tooltip("fregadero_agua")] [SerializeField] private Renderer agua;
        [Tooltip("fregadero_espuma")] [SerializeField] private Transform espumaFlotante;
        [Tooltip("fregadero_chorro")] [SerializeField] private GameObject chorro;
        [Tooltip("jabon_esponja, hijo de la esponja")] [SerializeField] private GameObject jabonEsponja;

        [Header("Materiales (URP/Particles/Unlit, transparente)")]
        [SerializeField] private Material materialEspuma;
        [SerializeField] private Material materialPompa;

        [Header("Cantidad")]
        [Tooltip("Copos de espuma por cada metro que recorre la esponja")] [SerializeField, Range(0f, 400f)] private float espumaPorMetro = 150f;
        [SerializeField, Range(0f, 20f)] private float pompasPorSegundo = 5f;
        [SerializeField, Range(0f, 20f)] private float gotasPorSegundo = 6f;
        [SerializeField] private bool empezarSolo;
        [Tooltip("La pila solo tiene agua mientras se friega")] [SerializeField] private bool aguaSoloAlFregar;

    #if UNITY_EDITOR
        public void Configurar(Renderer aguaPila, Transform espuma, GameObject chorroGrifo, Material matEspuma, Material matPompa, bool soloAlFregar = false)
        {
            aguaSoloAlFregar = soloAlFregar;
            agua = aguaPila;
            espumaFlotante = espuma;
            chorro = chorroGrifo;
            materialEspuma = matEspuma;
            materialPompa = matPompa;
        }
    #endif

        private ParticleSystem _espuma, _pompas, _gotas;
        private Vector3 _espumaBase;
        private bool _activo;

        public bool Activo => _activo;

        private void Awake()
        {
            if (espumaFlotante != null) _espumaBase = transform.InverseTransformPoint(espumaFlotante.position);
            MostrarExtras(false);
            Llenar(false);
        }

        /// <summary>Pone o quita el agua de la pila. No hace nada en los fregaderos que siempre la tienen.</summary>
        public void Llenar(bool llena)
        {
            bool ver = llena || !aguaSoloAlFregar;
            if (agua != null) agua.enabled = ver;
            if (espumaFlotante != null && espumaFlotante.TryGetComponent(out Renderer r)) r.enabled = ver;
        }

        private void Start()
        {
            if (empezarSolo) Empezar();
        }

        private void OnDisable() => Parar();

        /// <summary>Cambia el plato y la esponja (si se crean al empezar el gesto).</summary>
        public void Asignar(Transform nuevoPlato, Transform nuevaEsponja)
        {
            if (nuevoPlato == plato && nuevaEsponja == esponja) return;
            plato = nuevoPlato;
            esponja = nuevaEsponja;
            Destruir(ref _espuma);
            Destruir(ref _pompas);
            Destruir(ref _gotas);
        }

        public void Empezar()
        {
            if (_activo) return;
            if (plato == null || esponja == null)
            {
                Debug.LogWarning("EfectoLavado: faltan el plato o la esponja.", this);
                return;
            }
            if (_espuma == null) Crear();
            _activo = true;
            MostrarExtras(true);
            _espuma.Play();
            _pompas.Play();
            _gotas.Play();
        }

        public void Parar()
        {
            if (!_activo) return;
            _activo = false;
            MostrarExtras(false);
            // Lo que ya ha salido termina su vida: la espuma no desaparece de golpe.
            if (_espuma != null) _espuma.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_pompas != null) _pompas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_gotas != null) _gotas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            if (espumaFlotante == null) return;
            float t = Time.time;
            // En ejes del mueble: las piezas del FBX vienen con escala 100 y en local se iba 30 cm.
            espumaFlotante.position = transform.TransformPoint(_espumaBase + new Vector3(Mathf.Sin(t * 0.6f) * 0.003f, Mathf.Sin(t * 1.7f) * 0.0012f, Mathf.Cos(t * 0.5f) * 0.003f));
        }

        private void MostrarExtras(bool ver)
        {
            if (chorro != null) chorro.SetActive(ver);
            if (jabonEsponja != null) jabonEsponja.SetActive(ver);
        }

        private void Crear()
        {
            // Espuma: sale de la esponja segun lo que se mueve y se queda pegada al plato.
            _espuma = Nuevo("Espuma", esponja, materialEspuma, 260);
            var m = _espuma.main;
            m.simulationSpace = ParticleSystemSimulationSpace.Custom;
            m.customSimulationSpace = plato;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.017f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var e = _espuma.emission;
            e.rateOverTime = 0f;
            e.rateOverDistance = espumaPorMetro;
            Caja(_espuma, new Vector3(0.10f, 0.07f, 0.004f));
            Tamano(_espuma, new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(0.6f, 0.85f), new Keyframe(1f, 0f));

            // Pompas: pocas, suben despacio y se balancean.
            _pompas = Nuevo("Pompas", esponja, materialPompa != null ? materialPompa : materialEspuma, 40);
            m = _pompas.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
            e = _pompas.emission;
            e.rateOverTime = pompasPorSegundo;
            Caja(_pompas, new Vector3(0.12f, 0.09f, 0.01f));
            var v = _pompas.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            v.y = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            v.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            var r = _pompas.noise;
            r.enabled = true;
            r.strength = 0.04f;
            r.frequency = 1.2f;
            Tamano(_pompas, new Keyframe(0f, 0.2f), new Keyframe(0.2f, 1f), new Keyframe(0.97f, 1f), new Keyframe(1f, 0f));

            // Gotas de agua con jabon que caen del plato a la pila.
            _gotas = Nuevo("Gotas", plato, materialEspuma, 40);
            m = _gotas.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = 0.2f;                       // del plato al agua hay unos 20 cm
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.006f);
            m.gravityModifier = 1f;
            e = _gotas.emission;
            e.rateOverTime = gotasPorSegundo;
            var s = _gotas.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Circle;
            s.radius = 0.12f;
            s.radiusThickness = 0f;
        }

        private static ParticleSystem Nuevo(string nombre, Transform padre, Material material, int maximo)
        {
            var go = new GameObject("EfectoLavado_" + nombre);
            go.SetActive(false);                          // sin esto arranca solo antes de configurarlo
            go.transform.SetParent(padre, false);
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.playOnAwake = false;
            m.loop = true;
            m.maxParticles = maximo;
            m.scalingMode = ParticleSystemScalingMode.Shape;   // los FBX pueden venir con escala
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = material;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            go.SetActive(true);
            return ps;
        }

        private static void Caja(ParticleSystem ps, Vector3 tamano)
        {
            var s = ps.shape;
            s.enabled = true;
            s.shapeType = ParticleSystemShapeType.Box;
            s.scale = tamano;
        }

        private static void Tamano(ParticleSystem ps, params Keyframe[] claves)
        {
            var t = ps.sizeOverLifetime;
            t.enabled = true;
            t.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(claves));
        }

        private static void Destruir(ref ParticleSystem ps)
        {
            if (ps != null) Destroy(ps.gameObject);
            ps = null;
        }
    }
}
