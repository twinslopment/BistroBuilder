using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Carta o porta-cuentas que el camarero deja en una mesa. Solo es visual: se asienta plano dentro de la mesa,
/// en un hueco libre de platos, y se desvanece cuando la mesa cambia de fase (pedido tomado o cuenta pagada).</summary>
public sealed class BistroBuilderTableServiceProp : MonoBehaviour
{
    private RestaurantTable table;
    private bool bill;
    private bool leaving;

    public void Settle(RestaurantTable owner, Renderer furniture, float surfaceY, bool isBill, Vector3? exact = null)
    {
        table = owner; bill = isBill;
        foreach (var other in FindObjectsByType<BistroBuilderTableServiceProp>(FindObjectsSortMode.None))
            if (other != this && other.table == owner && !other.leaving) other.Leave();
        StartCoroutine(SettleRoutine(furniture, surfaceY, exact));
    }

    private IEnumerator SettleRoutine(Renderer furniture, float surfaceY, Vector3? exact)
    {
        Vector3 fromPosition = transform.position; Quaternion fromRotation = transform.rotation;
        // Plano: el eje del objeto que ya mira más hacia arriba se pone vertical.
        Vector3 best = Vector3.up; float dot = -2f;
        foreach (var axis in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        { float d = Vector3.Dot(fromRotation * axis, Vector3.up); if (d > dot) { dot = d; best = axis; } }
        Quaternion toRotation = Quaternion.FromToRotation(fromRotation * best, Vector3.up) * fromRotation;
        transform.rotation = toRotation;
        Bounds own = OwnBounds();
        transform.rotation = fromRotation;
        Vector3 to = fromPosition; to.y = surfaceY + own.extents.y + .001f;
        if (exact.HasValue) { to.x = exact.Value.x; to.z = exact.Value.z; }
        else if (furniture != null) to = FreeSpot(table, to, own.extents, furniture.bounds);
        float seconds = exact.HasValue ? .16f : .45f;   // la mano ya lo deja en su sitio: solo apoya el canto
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / seconds);
            float s = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, to, s), Quaternion.Slerp(fromRotation, toRotation, s));
            yield return null;
        }
    }

    private Bounds OwnBounds()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.one * .1f);
        Bounds b = renderers[0].bounds; for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    /// <summary>Hueco libre de platos y vasos más cercano al deseado, entero dentro del tablero.</summary>
    public static Vector3 FreeSpot(RestaurantTable table, Vector3 wanted, Vector3 half, Bounds top)
    {
        var items = BistroBuilderTableItemsFade.ItemsOn(table);
        Vector3 min = top.min + half + Vector3.one * .02f, max = top.max - half - Vector3.one * .02f;
        Vector3 clamped = wanted;
        clamped.x = min.x <= max.x ? Mathf.Clamp(wanted.x, min.x, max.x) : top.center.x;
        clamped.z = min.z <= max.z ? Mathf.Clamp(wanted.z, min.z, max.z) : top.center.z;
        Vector3 selected = clamped; float best = float.PositiveInfinity;
        for (float x = min.x; x <= max.x + .001f; x += .03f)
            for (float z = min.z; z <= max.z + .001f; z += .03f)
            {
                float cost = (new Vector2(x, z) - new Vector2(clamped.x, clamped.z)).magnitude;
                foreach (var item in items)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(item.transform.position.x - x) - half.x), dz = Mathf.Max(0f, Mathf.Abs(item.transform.position.z - z) - half.z);
                    float overlap = item.Radius + .008f - new Vector2(dx, dz).magnitude;
                    if (overlap > 0f) cost += 1f + overlap * 40f;
                }
                if (cost < best) { best = cost; selected = new Vector3(x, wanted.y, z); }
            }
        return selected;
    }

    private void Update()
    {
        if (leaving) return;
        if (table == null) { Destroy(gameObject); return; }
        TableState state = table.CurrentState;
        bool stay = bill ? state == TableState.WaitingForBill || state == TableState.Paying
                         : state == TableState.WaitingForWaiter || state == TableState.TakingOrder;
        if (!stay) Leave();
    }

    private void Leave()
    {
        leaving = true;
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return BistroBuilderTableItemsFade.FadeObjects(new List<GameObject> { gameObject }, .5f);
        Destroy(gameObject);
    }
}
