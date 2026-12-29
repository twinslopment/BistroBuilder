using System;
using BistroBuilder.Marmiton;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>Lo que el cocinero hace en un sitio de la cocina: cortar y emplatar en la mesa de trabajo; sarten y olla en los fogones.</summary>
    public enum TipoPuesto { Corte, Emplatado, Sarten, Olla }

    /// <summary>
    /// Recorrido de los objetos de cada gesto (sarten, cuchillo, olla...) respecto a los pies del cocinero. Sale de
    /// BB Anim Studio: los objetos van exactamente donde estan las manos.
    /// </summary>
    public sealed class CocineroDatos : ScriptableObject
    {
        [Serializable]
        public sealed class Gesto
        {
            public string gesto;
            public int fotogramas;
            public string puesto;
            [Tooltip("Del cocinero al centro del mueble, hacia su derecha")] public float lado;
            [Tooltip("De los pies al frente del mueble")] public float frente;
            public float alto;
            public MarmitonDatosGestos.Pieza[] piezas;
        }

        public Gesto[] gestos;

        public Gesto Buscar(string nombre)
        {
            foreach (Gesto g in gestos)
                if (g.gesto == nombre) return g;
            return null;
        }
    }
}
