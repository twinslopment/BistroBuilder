using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>Personaje y ritmo de trabajo del marmiton. Se carga desde Resources al empezar el servicio.</summary>
    [CreateAssetMenu(menuName = "Bistro Builder/Kitchen/Marmiton", fileName = "MarmitonPerfil")]
    public sealed class MarmitonPerfil : ScriptableObject
    {
        public const string Ruta = "BistroBuilder/Kitchen/MarmitonPerfil";

        [SerializeField] private GameObject personaje;
        [SerializeField, Min(0.2f)] private float velocidad = 1.2f;
        [Tooltip("Metros por segundo a los que avanza la animacion de andar sin acelerar")]
        [SerializeField, Min(0.2f)] private float velocidadAnimacion = 1.2f;
        [SerializeField, Min(0.1f)] private float radio = 0.25f;
        [Tooltip("Segundos frotando platos por cada mesa, en el fregadero")]
        [SerializeField, Min(1f)] private float segundosFregando = 9.6f;

        public GameObject Personaje => personaje;
        public float Velocidad => velocidad;
        public float Ritmo => velocidad / velocidadAnimacion;
        public float Radio => radio;
        public float SegundosFregando => segundosFregando;

#if UNITY_EDITOR
        public void Configurar(GameObject prefab, float velocidadDeLaAnimacion)
        {
            personaje = prefab;
            velocidadAnimacion = velocidadDeLaAnimacion;
        }
#endif
    }
}
