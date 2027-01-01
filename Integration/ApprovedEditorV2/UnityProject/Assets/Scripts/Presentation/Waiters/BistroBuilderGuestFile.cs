using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un grupo de clientes anda en fila detrás del primero, pisando por donde ha pasado él, en vez de en corro (que ocupaba el pasillo entero
/// y se metía dentro de los demás). Parado, vuelve al corro. Solo decide dónde se ve a cada uno: el grupo sigue siendo el mismo.
/// </summary>
public sealed class BistroBuilderGuestFile
{
    private const float Gap = .62f, Pace = 2.7f;
    private readonly List<Vector3> trail = new List<Vector3>(); private readonly List<Vector3> at = new List<Vector3>(); private readonly List<int> frame = new List<int>(); private readonly List<float> held = new List<float>();
    private CustomerMovementView view; private float stoppedAt = -1f; private bool walking;

    /// <summary>Sitio (en planta) del miembro i en este fotograma. ring: su sitio en el corro. Hay que llamarlo para todos, en orden, una vez por fotograma.</summary>
    public Vector3 Place(CustomerGroup group, int i, Vector3 now, Vector3 ring, bool visible)
    {
        now.y = ring.y = 0f; Vector3 lead = group.transform.position; lead.y = 0f; float dt = Time.deltaTime;
        Keep(i, now); Vector3 me = at[i];
        if (i == 0)
        {
            if (view == null) view = group.GetComponent<CustomerMovementView>();
            bool moving = view != null && view.IsMoving;
            if (moving) { if (!walking) { walking = true; trail.Clear(); trail.Add(lead); } stoppedAt = -1f; }
            else if (walking) { if (stoppedAt < 0f) stoppedAt = Time.time; if (Time.time - stoppedAt > .25f) { walking = false; trail.Clear(); } }
            if (walking && (trail.Count == 0 || (trail[trail.Count - 1] - lead).sqrMagnitude > .0025f)) { trail.Add(lead); if (trail.Count > 220) trail.RemoveRange(0, 60); }
        }
        Vector3 wanted;
        if (!walking) wanted = BistroBuilderCrowd.MakeRoom(group.GetInstanceID(), me, ring, lead);
        else if (i == 0) wanted = lead;
        else if (!Behind(lead, i * Gap, out wanted)) wanted = Hold(group, i, me, lead);
        Vector3 to = wanted - me; float far = to.magnitude, pace = Mathf.Min(Pace, .6f + far * 4f);
        Vector3 step = far <= pace * dt ? wanted : me + to / far * (pace * dt);
        // El de atrás tampoco se mete en quien se cruza con la fila: le deja pasar (haciéndole sitio) y luego alcanza a los suyos.
        while (held.Count <= i) held.Add(0f);
        if (walking && i > 0 && held[i] < 1.6f && BistroBuilderCrowd.Bumps(group.GetInstanceID(), me, step))
        {
            held[i] += dt; Vector3 clear = BistroBuilderCrowd.MakeRoom(group.GetInstanceID(), me, me, lead); step = Vector3.MoveTowards(me, clear, 1.2f * dt);
        }
        else held[i] = Mathf.Max(0f, held[i] - dt * .5f);
        me = step;
        at[i] = me;
        if (visible)
        {
            var body = BistroBuilderCrowd.Report(group, i == 0 && walking ? 0 : i, i == 0 && walking ? lead : me, .22f); body.party = group.GetInstanceID(); body.guest = true; body.rank = 3; body.movable = false;
            if (i > 0 || !walking) { body.steers = false; body.going = walking && far > .05f; body.wish = body.going ? to / Mathf.Max(far, .001f) : Vector3.zero; body.path = null; }
        }
        return me;
    }
    /// <summary>Todavía no le toca salir: espera donde está, pero sin quedarse encima del que ya anda.</summary>
    private Vector3 Hold(CustomerGroup group, int i, Vector3 me, Vector3 lead)
    {
        for (int k = 0; k < i && k < at.Count; k++) { Vector3 d = me - (k == 0 ? lead : at[k]); float far = d.magnitude; if (far < .44f && far > .01f) me += d / far * Mathf.Min(.44f - far, .04f); }
        return me;
    }
    // Cada uno guarda su sitio en la sala: el objeto cuelga del grupo y se movería con él.
    private void Keep(int i, Vector3 now)
    {
        while (at.Count <= i) { at.Add(now); frame.Add(-9); }
        if (Time.frameCount - frame[i] > 2) at[i] = now; frame[i] = Time.frameCount;
    }
    private bool Behind(Vector3 lead, float metres, out Vector3 p)
    {
        p = lead; Vector3 a = lead;
        for (int i = trail.Count - 1; i >= 0; i--) { float l = (trail[i] - a).magnitude; if (l >= metres) { p = Vector3.Lerp(a, trail[i], metres / l); return true; } metres -= l; a = trail[i]; }
        return false;
    }
    public void Sit(CustomerGroup group, int i, Vector3 now) { now.y = 0f; Keep(i, now); at[i] = now; walking = false; trail.Clear(); BistroBuilderCrowd.Forget(group, i); }
}
