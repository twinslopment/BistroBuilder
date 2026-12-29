using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>Lleva andando a un empleado de cocina hasta el sitio exacto de un gesto, con la navegacion comun del local.</summary>
    public sealed class CaminoPersonal
    {
        private const float GiroPorSegundo = 260f;
        private const float EsperaMaxima = 3f;
        private const int IntentosDeLlegar = 3;
        // Pegado al mueble ya no hay por donde rodear: el ultimo tramo no espera a que quede hueco.
        private const float TramoFinal = 0.45f;

        private readonly List<Vector3> _ruta = new List<Vector3>();
        private readonly Transform _quien;
        private readonly string _id;
        private readonly Func<BistroBuilderNavigationService> _navegacion;
        private readonly Action<bool, float> _andar;
        private readonly float _radio, _velocidad, _ritmo;

        public CaminoPersonal(Transform quien, string id, Func<BistroBuilderNavigationService> navegacion, float radio, float velocidad, float ritmo, Action<bool, float> andar)
        {
            _quien = quien;
            _id = id;
            _navegacion = navegacion;
            _radio = radio;
            _velocidad = velocidad;
            _ritmo = ritmo;
            _andar = andar;
        }

        /// <param name="salida">Punto por el que se aparta del mueble en el que esta (opcional).</param>
        /// <param name="entrada">Punto por el que se acerca al mueble de destino (opcional).</param>
        public IEnumerator Ir(Pose destino, Vector3? salida = null, Vector3? entrada = null)
        {
            for (int intento = 0; intento < IntentosDeLlegar; intento++)
            {
                if (Distancia(destino.position) < 0.03f) break;
                BistroBuilderNavigationService nav = _navegacion();
                Vector3 desdeRuta = salida ?? _quien.position, hastaRuta = entrada ?? destino.position;
                bool hayRuta = nav != null && nav.TryBuildRoute(_id, BistroBuilderNavigationAgentMask.Staff, desdeRuta, hastaRuta,
                    _radio, _ruta, out _, out _) && _ruta.Count > 0;
                if (!hayRuta) _ruta.Clear();
                if (salida.HasValue) _ruta.Insert(0, salida.Value);
                if (entrada.HasValue) _ruta.Add(entrada.Value);
                // La ruta acaba lo mas cerca posible del mueble; el ultimo paso es al sitio exacto del gesto.
                _ruta.Add(destino.position);
                salida = null;
                float parado = 0f;
                int i = 0;
                while (i < _ruta.Count && parado < EsperaMaxima)
                {
                    Vector3 punto = _ruta[i];
                    punto.y = destino.position.y;
                    Vector3 falta = punto - _quien.position;
                    falta.y = 0f;
                    // Las esquinas se redondean; solo el final tiene que ser exacto.
                    if (falta.magnitude < (i == _ruta.Count - 1 ? 0.03f : 0.08f)) { i++; continue; }
                    Quaternion mira = Quaternion.LookRotation(falta);
                    if (falta.magnitude > 0.15f) _quien.rotation = Quaternion.RotateTowards(_quien.rotation, mira, GiroPorSegundo * Time.deltaTime);
                    // Primero se gira y luego anda: no se desplaza de lado.
                    bool encarado = falta.magnitude <= 0.15f || Quaternion.Angle(_quien.rotation, mira) < 60f;
                    Vector3 paso = Vector3.MoveTowards(_quien.position, new Vector3(punto.x, _quien.position.y, punto.z), _velocidad * Time.deltaTime);
                    bool libre = nav == null || intento == IntentosDeLlegar - 1 || Distancia(destino.position) < TramoFinal ||
                        nav.CanAdvance(_id, BistroBuilderNavigationAgentMask.Staff, paso, _radio);
                    if (encarado && libre)
                    {
                        _quien.position = paso;
                        parado = 0f;
                        _andar(true, _ritmo);
                    }
                    else
                    {
                        if (encarado) parado += Time.deltaTime;
                        _andar(false, 1f);
                    }
                    yield return null;
                }
                if (i >= _ruta.Count) break;
            }
            _andar(false, 1f);
            Vector3 desde = _quien.position;
            float faltaba = Distancia(destino.position);
            for (float t = 0f; t < 1f || Quaternion.Angle(_quien.rotation, destino.rotation) > 0.5f;)
            {
                t = Mathf.Min(1f, t + Time.deltaTime * 5f);
                if (faltaba < 0.2f) _quien.position = Vector3.Lerp(desde, new Vector3(destino.position.x, desde.y, destino.position.z), t);
                _quien.rotation = Quaternion.RotateTowards(_quien.rotation, destino.rotation, GiroPorSegundo * Time.deltaTime);
                yield return null;
            }
            _quien.SetPositionAndRotation(new Vector3(destino.position.x, desde.y, destino.position.z), destino.rotation);
        }

        private float Distancia(Vector3 p) => Vector2.Distance(new Vector2(_quien.position.x, _quien.position.z), new Vector2(p.x, p.z));
    }
}
