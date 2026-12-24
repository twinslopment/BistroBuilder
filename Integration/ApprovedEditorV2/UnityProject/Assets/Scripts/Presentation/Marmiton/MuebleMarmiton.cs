using System;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>Mueble en el que trabaja el marmiton (lavavajillas o fregadero) y sus piezas moviles.</summary>
    [DisallowMultipleComponent]
    public sealed class MuebleMarmiton : MonoBehaviour, IBistroBuilderFrontAccess
    {
        [Serializable]
        private struct Movil
        {
            public string nombre;
            public Transform pieza;
            [Tooltip("Giro con el que viene la pieza del FBX, respecto al mueble")] public Quaternion giroBase;
        }

        [Tooltip("\"lavavajillas\" o \"fregadero\"")] [SerializeField] private string nombrePieza = "lavavajillas";
        [SerializeField] private Movil[] moviles = Array.Empty<Movil>();
        [SerializeField] private EfectoLavado efecto;

        public string NombrePieza => nombrePieza;
        public bool EsLavavajillas => nombrePieza == "lavavajillas";
        /// <summary>Lo que ocupa el marmiton delante, con la puerta del lavavajillas abierta.</summary>
        public float FrontAccessMeters => EsLavavajillas ? 0.9f : 0.5f;
        public EfectoLavado Efecto => efecto;

        public Transform Pieza(string nombre)
        {
            if (nombre == nombrePieza) return transform;
            foreach (Movil m in moviles)
                if (m.nombre == nombre) return m.pieza;
            return null;
        }

        public void MoverPieza(string nombre, Vector3 posicion, Quaternion giro)
        {
            foreach (Movil m in moviles)
                if (m.nombre == nombre) m.pieza.SetPositionAndRotation(posicion, giro * m.giroBase);
        }

#if UNITY_EDITOR
        public void Configurar(string nombre, (string nombre, Transform pieza)[] piezas, EfectoLavado efectoLavado)
        {
            nombrePieza = nombre;
            efecto = efectoLavado;
            moviles = new Movil[piezas.Length];
            for (int i = 0; i < piezas.Length; i++)
                moviles[i] = new Movil { nombre = piezas[i].nombre, pieza = piezas[i].pieza, giroBase = Quaternion.Inverse(transform.rotation) * piezas[i].pieza.rotation };
        }
#endif
    }
}
