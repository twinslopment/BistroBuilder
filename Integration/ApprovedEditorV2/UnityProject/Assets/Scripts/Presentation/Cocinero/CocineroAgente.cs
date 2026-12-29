using System;
using System.Collections;
using BistroBuilder.Marmiton;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>
    /// Un cocinero trabajando. Hace lo que piden las comandas que tiene asignadas; entre una y otra adelanta faena
    /// (corta verdura, remueve el caldo).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CocineroAgente : MonoBehaviour
    {
        private CocineroPresencia _grupo;
        private CocineroGestos _gestos;
        private CaminoPersonal _camino;
        private CocineroPuesto _en;
        private string _id;
        private int _faena;

        public string Empleado { get; private set; }
        public CocineroPuesto Puesto { get; private set; }
        public CocineroGestos Gestos => _gestos;
        /// <summary>Plato de la comanda que esta haciendo; vacio si adelanta faena.</summary>
        public string Tarea { get; private set; } = string.Empty;
        public string Actividad { get; private set; } = "Preparado";

        public void Empezar(CocineroPresencia grupo, string empleado)
        {
            _grupo = grupo;
            Empleado = empleado;
            _id = "cocinero:" + empleado;
            _gestos = GetComponent<CocineroGestos>();
            transform.localScale = Vector3.one * grupo.Perfil.Escala;
            _camino = new CaminoPersonal(transform, _id, () => _grupo.Navegacion, grupo.Perfil.Radio, grupo.Perfil.Velocidad, grupo.Perfil.Ritmo, _gestos.Andar);
            CocineroPuesto primero = grupo.Reservar(TipoPuesto.Corte, this) ?? grupo.Reservar(TipoPuesto.Olla, this);
            if (primero != null)
            {
                _en = primero;
                transform.SetPositionAndRotation(primero.Sitio.position, primero.Sitio.rotation);
            }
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
        }

        private IEnumerator Jornada()
        {
            yield return new WaitForSeconds(0.5f);
            while (true)
            {
                if (_grupo.TomarTarea(this, out CocineroPresencia.Tarea tarea))
                {
                    CocineroPuesto p = _grupo.Reservar(tarea.puesto, this);
                    if (p != null)
                    {
                        Tarea = tarea.plato;
                        yield return Trabajar(p, () => _grupo.SigueActiva(tarea));
                        // Lo que sale de la sarten se emplata en el momento, aunque la comanda ya vaya por delante.
                        CocineroPuesto mesa = tarea.puesto == TipoPuesto.Sarten ? _grupo.Reservar(TipoPuesto.Emplatado, this) : null;
                        if (mesa != null)
                        {
                            _grupo.DarPorEmplatada(tarea);
                            yield return Trabajar(mesa, null);
                        }
                        Tarea = string.Empty;
                    }
                    continue;
                }
                if (!_grupo.EnServicio) { Actividad = "Preparado"; yield return new WaitForSeconds(0.3f); continue; }
                // Faena entre comandas: se deja en cuanto entra una.
                TipoPuesto toca = _faena++ % 2 == 0 ? TipoPuesto.Corte : TipoPuesto.Olla;
                CocineroPuesto libre = _grupo.Reservar(toca, this);
                if (libre != null) yield return Trabajar(libre, null);
                Actividad = "Pendiente de las comandas";
                float hasta = Time.time + 2f;
                while (Time.time < hasta && !_grupo.HayTarea(this)) yield return null;
            }
        }

        /// <param name="activa">Si la comanda sigue en ese paso; null cuando es faena.</param>
        private IEnumerator Trabajar(CocineroPuesto p, Func<bool> activa)
        {
            if (_en != p)
            {
                Actividad = "Va " + (p.Tipo is TipoPuesto.Corte or TipoPuesto.Emplatado ? "a la mesa de trabajo" : "a los fogones");
                Vector3? salida = _en != null ? _en.Salida : (Vector3?)null;
                _en = p;
                yield return _camino.Ir(p.Sitio, salida, p.Salida);
            }
            if (p == null) yield break;
            Puesto = p;
            bool Mas(int hechas, int minimo, int maximo) => hechas < minimo ||
                (hechas < maximo && (activa != null ? activa() : !_grupo.HayTarea(this)));
            switch (p.Tipo)
            {
                case TipoPuesto.Corte:
                    Actividad = "Corta verdura";
                    yield return Gesto("Cortar", p, 0.35f, v => Mas(v, 1, 4));
                    break;
                case TipoPuesto.Olla:
                    Actividad = "Remueve el caldo";
                    yield return Gesto("RemoverOlla", p, 0.35f, v => Mas(v, 2, 6));
                    break;
                case TipoPuesto.Emplatado:
                    Actividad = "Emplata";
                    p.Comida(true);
                    yield return Gesto("EmplatarEspatula", p, 0.25f);
                    if (p != null) p.RetirarComidaEn(3f);
                    break;
                default:
                    yield return Saltear(p, v => Mas(v, 4, 10));
                    break;
            }
            _gestos.Descansar();
            Puesto = null;
            yield return new WaitForSeconds(0.35f);
        }

        private IEnumerator Saltear(CocineroPuesto p, Func<int, bool> mas)
        {
            Actividad = "Enciende el fuego";
            yield return Gesto("EncenderFuego", p, 0.25f);
            if (p == null) yield break;
            p.Fuego(true);
            p.Comida(true);
            Actividad = "Saltea en la sartén";
            yield return Gesto("CogerSarten", p, 0.25f);
            if (p == null) yield break;
            p.Vapor(true);
            yield return Gesto("Cocinar", p, 0.12f, mas);
            yield return Gesto("DejarSarten", p, 0.12f);
            Actividad = "Sazona";
            yield return Gesto("Sazonar", p, 0.25f);
            Actividad = "Apaga el fuego";
            yield return Gesto("ApagarFuego", p, 0.25f);
            if (p == null) yield break;
            p.Fuego(false);
            p.Vapor(false);
            p.RetirarComidaEn(1f);
        }

        private IEnumerator Gesto(string nombre, CocineroPuesto p, float mezcla, Func<int, bool> seguir = null)
        {
            if (p == null || !_gestos.Hacer(_grupo.Perfil.Datos.Buscar(nombre), p, mezcla, seguir)) yield break;
            while (_gestos.Ocupado) yield return null;
        }
    }
}
