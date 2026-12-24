using System;
using UnityEngine;

namespace BistroBuilder.Marmiton
{
    public enum GestoMarmiton
    {
        AbrirLavavajillas,
        ColocarPlatos,
        CerrarLavavajillas,
        PlatosAlFregadero,
        LavarPlatos
    }

    /// <summary>
    /// Recorrido de los objetos de cada gesto (platos, esponja, puerta, cesta), fotograma a fotograma y respecto a los pies
    /// del marmiton. Sale de BB Anim Studio: los objetos van exactamente donde estan las manos.
    /// </summary>
    public sealed class MarmitonDatosGestos : ScriptableObject
    {
        public const float FotogramasPorSegundo = 30f;

        [Serializable]
        public sealed class Pieza
        {
            public string nombre;
            public bool fijo;
            [Tooltip("Por fotograma: posicion (x, y, z) y giro (x, y, z, w)")] public float[] v;

            public void Evaluar(float fotograma, out Vector3 posicion, out Quaternion giro)
            {
                int n = v.Length / 7;
                float f = Mathf.Clamp(fotograma, 0f, n - 1);
                int a = Mathf.FloorToInt(f), b = Mathf.Min(a + 1, n - 1);
                float t = f - a;
                posicion = Vector3.Lerp(P(a), P(b), t);
                giro = Quaternion.Slerp(Q(a), Q(b), t);
            }

            private Vector3 P(int i) => new Vector3(v[i * 7], v[i * 7 + 1], v[i * 7 + 2]);
            private Quaternion Q(int i) => new Quaternion(v[i * 7 + 3], v[i * 7 + 4], v[i * 7 + 5], v[i * 7 + 6]);
        }

        [Serializable]
        public sealed class Gesto
        {
            public string gesto;
            public int fotogramas;
            public Pieza[] piezas;

            public float Duracion => (fotogramas - 1) / FotogramasPorSegundo;

            public Pieza Buscar(string nombre)
            {
                foreach (Pieza p in piezas)
                    if (p.nombre == nombre) return p;
                return null;
            }
        }

        public Gesto[] gestos;

        public Gesto Buscar(GestoMarmiton g)
        {
            string n = g.ToString();
            foreach (Gesto x in gestos)
                if (x.gesto == n) return x;
            return null;
        }
    }
}
