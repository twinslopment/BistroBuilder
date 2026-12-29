using UnityEngine;

namespace BistroBuilder.Marmiton
{
    /// <summary>Comprueba que alguien cabe de pie delante de un mueble: en la misma sala y sin otro mueble encima.</summary>
    public static class SitioPersonal
    {
        private const float Cuerpo = 0.12f;

        public static bool Libre(Vector3 pies, Transform mueble, RestaurantAreaRegistry zonas, RestaurantPlaceableRegistry muebles)
        {
            if (zonas != null && zonas.TryFindAreaContainingPosition(mueble.position, out RestaurantArea suya, false) &&
                (!zonas.TryFindAreaContainingPosition(pies, out RestaurantArea zona, false) || zona != suya)) return false;
            if (muebles == null) return true;
            foreach (RestaurantPlaceableObject o in muebles.RegisteredPlaceables)
            {
                if (o == null || !o.isActiveAndEnabled || mueble.IsChildOf(o.transform) || !o.TryGetComponent(out RestaurantPlacementFootprint huella) ||
                    !huella.BlocksOtherPlacements || (o.ItemDefinition != null && o.ItemDefinition.WallMountBottomMeters > 1f)) continue;
                RestaurantPlacementShape s = huella.BuildCurrentShape();
                Vector3 d = pies - s.Center;
                if (Mathf.Abs(Vector3.Dot(d, s.RightAxis)) < s.HalfWidth + Cuerpo && Mathf.Abs(Vector3.Dot(d, s.ForwardAxis)) < s.HalfDepth + Cuerpo) return false;
            }
            return true;
        }
    }
}
