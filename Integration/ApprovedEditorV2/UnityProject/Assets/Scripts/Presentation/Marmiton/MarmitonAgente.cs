using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>Un marmiton trabajando: espera cerca de su puesto, va cuando hay platos y hace los gestos.</summary>
    [DisallowMultipleComponent]
    public sealed class MarmitonAgente : MonoBehaviour
    {
        private const float GiroPorSegundo = 260f;
        private const float EsperaMaxima = 3f;
        private const int IntentosDeLlegar = 3;

        private readonly List<Vector3> _ruta = new List<Vector3>();
        private MarmitonPresencia _grupo;
        private MarmitonGestos _gestos;
        private MuebleMarmiton _espera;
        private string _id;
        private bool _tanda;

        public bool Trabajando => _tanda;
        public MuebleMarmiton Mueble { get; private set; }
        public MarmitonGestos Gestos => _gestos;

        public void Empezar(MarmitonPresencia grupo, string empleado)
        {
            _grupo = grupo;
            _id = "marmiton:" + empleado;
            _gestos = GetComponent<MarmitonGestos>();
            _espera = grupo.PuestoDeReferencia;
            Pose p = SitioDeEspera(_espera);
            transform.SetPositionAndRotation(p.position, p.rotation);
            StartCoroutine(Jornada());
        }

        private void Update()
        {
            if (_grupo != null && _grupo.Navegacion != null)
                _grupo.Navegacion.UpdateAgentPresence(_id, BistroBuilderNavigationAgentMask.Staff, transform.position, _grupo.Perfil.Radio);
        }

        private void OnDisable()
        {
            if (_grupo == null) return;
            if (_grupo.Navegacion != null) _grupo.Navegacion.RemoveAgentPresence(_id);
            _grupo.Soltar(this);
            if (_tanda) _grupo.Lavado.ReturnBatch();
            _tanda = false;
        }

        private IEnumerator Jornada()
        {
            while (true)
            {
                MuebleMarmiton m = _grupo.Puesto(this);
                if (m != null && _grupo.Lavado.TryTakeBatch())
                {
                    _tanda = true;
                    _grupo.Ocupar(m, this);
                    Mueble = m;
                    yield return m.EsLavavajillas ? Lavavajillas(m) : Fregadero(m);
                    bool hecho = m != null;
                    if (hecho) MarmitonGestos.RetirarPlatos(m);
                    Mueble = null;
                    _tanda = false;
                    if (hecho) _grupo.Lavado.CompleteBatch(); else _grupo.Lavado.ReturnBatch();
                    // Si hay mas platos sigue en el puesto; si no, se aparta para dejar el paso libre.
                    if (_grupo.Lavado.Pending == 0) { _espera = m; yield return IrAEsperar(); }
                    _grupo.Soltar(this);
                    continue;
                }
                MuebleMarmiton cerca = m != null ? m : _grupo.PuestoDeReferencia;
                if (cerca != null && cerca != _espera)
                {
                    _espera = cerca;
                    yield return IrAEsperar();
                }
                yield return new WaitForSeconds(0.25f);
            }
        }

        private IEnumerator Lavavajillas(MuebleMarmiton m)
        {
            yield return Ir(_gestos.DondePonerse(GestoMarmiton.AbrirLavavajillas, m));
            foreach (GestoMarmiton g in new[] { GestoMarmiton.AbrirLavavajillas, GestoMarmiton.ColocarPlatos, GestoMarmiton.CerrarLavavajillas })
            {
                if (m == null || !_gestos.Hacer(g, m)) yield break;
                while (_gestos.Ocupado) yield return null;
            }
        }

        private IEnumerator Fregadero(MuebleMarmiton m)
        {
            yield return Ir(_gestos.DondePonerse(GestoMarmiton.PlatosAlFregadero, m));
            if (m == null || !_gestos.Hacer(GestoMarmiton.PlatosAlFregadero, m)) yield break;
            while (_gestos.Ocupado) yield return null;
            if (m == null || !_gestos.Hacer(GestoMarmiton.LavarPlatos, m)) yield break;
            float hasta = Time.time + _grupo.Perfil.SegundosFregando;
            while (_gestos.Ocupado && Time.time < hasta) yield return null;
            _gestos.Parar();
        }

        private IEnumerator IrAEsperar()
        {
            if (_espera != null) yield return Ir(SitioDeEspera(_espera));
        }

        /// <summary>Un hueco libre al lado o detras del puesto; si no lo hay, el propio puesto.</summary>
        private Pose SitioDeEspera(MuebleMarmiton m)
        {
            if (m == null) return new Pose(transform.position, transform.rotation);
            Pose p = _gestos.DondePonerse(m.EsLavavajillas ? GestoMarmiton.AbrirLavavajillas : GestoMarmiton.PlatosAlFregadero, m);
            BistroBuilderNavigationService nav = _grupo.Navegacion;
            if (nav == null) return p;
            Vector3 lado = p.rotation * Vector3.right, atras = p.rotation * Vector3.back;
            foreach (Vector3 d in new[] { lado * 0.9f, -lado * 0.9f, lado * 0.7f + atras * 0.5f, atras * 0.5f - lado * 0.7f, atras * 0.8f, lado * 1.4f, -lado * 1.4f })
            {
                Vector3 q = p.position + d;
                if (!nav.IsFreeWaiterStart(q, _grupo.Perfil.Radio)) continue;
                if (nav.TryBuildRoute(_id + ":probe", BistroBuilderNavigationAgentMask.Staff, q, p.position, _grupo.Perfil.Radio, _ruta, out float metros, out _) && metros < 2.5f)
                    return new Pose(q, p.rotation);
            }
            return p;
        }

        private IEnumerator Ir(Pose destino)
        {
            for (int intento = 0; intento < IntentosDeLlegar; intento++)
            {
                if (Distancia(destino.position) < 0.03f) break;
                BistroBuilderNavigationService nav = _grupo.Navegacion;
                bool hayRuta = nav != null && nav.TryBuildRoute(_id, BistroBuilderNavigationAgentMask.Staff, transform.position, destino.position,
                    _grupo.Perfil.Radio, _ruta, out _, out _) && _ruta.Count > 0;
                if (!hayRuta) _ruta.Clear();
                // La ruta acaba lo mas cerca posible del mueble; el ultimo paso es al sitio exacto del gesto.
                _ruta.Add(destino.position);
                float parado = 0f;
                int i = 0;
                while (i < _ruta.Count && parado < EsperaMaxima)
                {
                    Vector3 punto = _ruta[i];
                    punto.y = destino.position.y;
                    Vector3 falta = punto - transform.position;
                    falta.y = 0f;
                    if (falta.magnitude < 0.03f) { i++; continue; }
                    Quaternion mira = Quaternion.LookRotation(falta);
                    if (falta.magnitude > 0.15f) transform.rotation = Quaternion.RotateTowards(transform.rotation, mira, GiroPorSegundo * Time.deltaTime);
                    // Primero se gira y luego anda: no se desplaza de lado.
                    bool encarado = falta.magnitude <= 0.15f || Quaternion.Angle(transform.rotation, mira) < 60f;
                    Vector3 paso = Vector3.MoveTowards(transform.position, new Vector3(punto.x, transform.position.y, punto.z), _grupo.Perfil.Velocidad * Time.deltaTime);
                    if (encarado && (nav == null || intento == IntentosDeLlegar - 1 || nav.CanAdvance(_id, BistroBuilderNavigationAgentMask.Staff, paso, _grupo.Perfil.Radio)))
                    {
                        transform.position = paso;
                        parado = 0f;
                        _gestos.Andar(true, _grupo.Perfil.Ritmo);
                    }
                    else
                    {
                        if (encarado) parado += Time.deltaTime;
                        _gestos.Andar(false);
                    }
                    yield return null;
                }
                if (i >= _ruta.Count) break;
            }
            _gestos.Andar(false);
            Vector3 desde = transform.position;
            float faltaba = Distancia(destino.position);
            for (float t = 0f; t < 1f || Quaternion.Angle(transform.rotation, destino.rotation) > 0.5f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime * 5f);
                if (faltaba < 0.2f) transform.position = Vector3.Lerp(desde, new Vector3(destino.position.x, desde.y, destino.position.z), t);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, destino.rotation, GiroPorSegundo * Time.deltaTime);
                yield return null;
            }
            transform.SetPositionAndRotation(new Vector3(destino.position.x, desde.y, destino.position.z), destino.rotation);
        }

        private float Distancia(Vector3 p) => Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(p.x, p.z));
    }
}
