using System;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>Reproduce los gestos del cocinero y mueve a la vez los objetos del puesto.</summary>
    [DisallowMultipleComponent]
    public sealed class CocineroGestos : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        private CocineroDatos.Gesto _gesto;
        private CocineroPuesto _puesto;
        private Func<int, bool> _seguir;
        private int _vuelta;
        private bool _andando;

        public bool Ocupado => _gesto != null;
        public string Actual => _gesto != null ? _gesto.gesto : string.Empty;
        public CocineroPuesto Puesto => _puesto;

        public void Andar(bool anda, float ritmo = 1f)
        {
            if (_gesto != null) return;
            animator.speed = anda ? ritmo : 1f;
            if (_andando == anda) return;
            _andando = anda;
            animator.CrossFadeInFixedTime(anda ? "Andar" : "Reposo", 0.2f);
        }

        /// <summary>
        /// Empieza un gesto. Se repite mientras "seguir" (con las vueltas ya hechas) diga que si; sin el, se hace una vez.
        /// El siguiente gesto empieza donde acaba este, sin volver a la postura de reposo.
        /// </summary>
        public bool Hacer(CocineroDatos.Gesto gesto, CocineroPuesto puesto, float mezcla, Func<int, bool> seguir = null)
        {
            if (gesto == null || puesto == null) return false;
            _gesto = gesto;
            _puesto = puesto;
            _seguir = seguir;
            _vuelta = 0;
            _andando = false;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(gesto.gesto, mezcla, 0, 0f);
            puesto.Empezar(gesto, mezcla);
            return true;
        }

        /// <summary>Vuelve a la postura de reposo y deja los objetos en su sitio.</summary>
        public void Descansar(float mezcla = 0.35f)
        {
            _gesto = null;
            if (_puesto != null) _puesto.Soltar(mezcla);
            _puesto = null;
            _andando = false;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime("Reposo", mezcla);
        }

        private void LateUpdate()
        {
            if (_gesto == null) return;
            // El mueble puede desaparecer a mitad de un gesto (al cargar una partida o al editar).
            if (_puesto == null) { Descansar(0.2f); return; }
            // El tiempo sale siempre del Animator: asi los objetos no se separan de las manos aunque haya pausas.
            AnimatorStateInfo e = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            if (!e.IsName(_gesto.gesto)) return;
            float t = e.normalizedTime;
            int hechas = Mathf.FloorToInt(t);
            if (hechas > _vuelta)
            {
                _vuelta = hechas;
                if (_seguir == null || !_seguir(hechas))
                {
                    _puesto.Mover(_gesto.fotogramas - 1);
                    _gesto = null;
                    return;
                }
            }
            _puesto.Mover(Mathf.Repeat(t, 1f) * (_gesto.fotogramas - 1));
        }

        private void OnDisable()
        {
            if (_puesto != null) _puesto.Soltar(0.1f);
            _gesto = null;
            _puesto = null;
        }
    }
}
