using System;
using UnityEngine;

namespace BistroBuilder.Cocinero
{
    /// <summary>Personaje, objetos y ritmo de trabajo del cocinero. Se carga desde Resources al empezar el servicio.</summary>
    [CreateAssetMenu(menuName = "Bistro Builder/Kitchen/Cocinero", fileName = "CocineroPerfil")]
    public sealed class CocineroPerfil : ScriptableObject
    {
        public const string Ruta = "BistroBuilder/Kitchen/CocineroPerfil";

        [Serializable]
        public struct Objeto
        {
            public string nombre;
            public GameObject prefab;
        }

        [SerializeField] private GameObject personaje;
        [SerializeField] private CocineroDatos datos;
        [SerializeField] private Objeto[] objetos = Array.Empty<Objeto>();
        [SerializeField] private Material vapor;
        [SerializeField] private Material llama;
        [Tooltip("Los gestos se midieron con unos fogones un 3,5 % mas pequenos que los del catalogo")]
        [SerializeField, Min(0.5f)] private float escala = 1.0347f;
        [SerializeField, Min(0.2f)] private float velocidad = 0.95f;
        [Tooltip("Metros por segundo a los que avanza la animacion de andar sin acelerar")]
        [SerializeField, Min(0.2f)] private float velocidadAnimacion = 0.564f;
        [SerializeField, Min(0.1f)] private float radio = 0.25f;

        public GameObject Personaje => personaje;
        public CocineroDatos Datos => datos;
        public Material Vapor => vapor;
        public Material Llama => llama;
        public float Escala => escala;
        public float Velocidad => velocidad;
        public float Ritmo => velocidad / velocidadAnimacion;
        public float Radio => radio;

        public GameObject Prefab(string nombre)
        {
            foreach (Objeto o in objetos)
                if (o.nombre == nombre) return o.prefab;
            return null;
        }

#if UNITY_EDITOR
        public void Configurar(GameObject prefab, CocineroDatos recorridos, Objeto[] piezas, Material humo, Material fuego)
        {
            personaje = prefab;
            datos = recorridos;
            objetos = piezas;
            vapor = humo;
            llama = fuego;
        }
#endif
    }
}
