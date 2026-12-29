using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NAVIGATION_CROWD.md - casos espaciales obligatorios:
/// 1) Ocupacion sentada: al sentarse, la ocupacion espacial del grupo pasa a sus sillas
///    (BistroBuilderSeatCirculationEnvelope). El cuerpo de circulacion del grupo deja de
///    existir hasta que se levanta; si no, queda un obstaculo fantasma en el pasillo al que
///    los camareros ceden el paso indefinidamente (prueba 20261119v: 43 s cediendo a
///    customer-group:1 ya sentado).
/// 2) Colas de servicio: un punto de trabajo de un solo puesto (el pase) se sirve en orden.
///    Solo la cabeza de la cola se dirige al punto; el resto espera en huecos laterales
///    que no invaden el carril de la cabeza ni el volumen BBSIS del pase.
/// </summary>
public sealed partial class BistroBuilderNavigationService
{
    private const float ServiceQueueStaleSeconds = 5f;

    private readonly HashSet<string> seatedOccupants =
        new HashSet<string>(StringComparer.Ordinal);

    private readonly Dictionary<string, List<string>> serviceQueues =
        new Dictionary<string, List<string>>(StringComparer.Ordinal);

    // Cuerpo de cada comensal sentado (en su silla): nadie puede elegir un punto de trabajo encima.
    private const float SeatedBodyRadius = 0.22f;
    private readonly Dictionary<string, List<Vector3>> seatedBodies =
        new Dictionary<string, List<Vector3>>(StringComparer.Ordinal);

    // Un agente parado (sin viaje activo: sirviendo, recogiendo, esperando) es un obstaculo fijo:
    // nadie puede acercarse a menos de la suma de radios. Antes el solver local repartia la
    // maniobra 50/50 como si el otro tambien fuera a apartarse, y uno atravesaba al otro.
    private const float StandingSpeed = 0.12f;

    public bool IsAgentSeated(string ownerId)
    {
        return !string.IsNullOrWhiteSpace(ownerId) && seatedOccupants.Contains(ownerId);
    }

    /// <summary>
    /// Marca un agente como sentado (su ocupacion la representan las sillas) o de pie.
    /// Mientras esta sentado, UpdateAgentPresence no registra su cuerpo de circulacion.
    /// </summary>
    public void SetAgentSeated(string ownerId, bool seated, IReadOnlyList<Vector3> seatPoints = null)
    {
        if (string.IsNullOrWhiteSpace(ownerId)) return;
        if (seated && seatPoints != null && seatPoints.Count > 0)
        {
            if (!seatedBodies.TryGetValue(ownerId, out List<Vector3> bodies))
            {
                bodies = new List<Vector3>(seatPoints.Count);
                seatedBodies[ownerId] = bodies;
            }
            bodies.Clear();
            for (int i = 0; i < seatPoints.Count; i++) bodies.Add(seatPoints[i]);
        }
        else if (!seated)
        {
            seatedBodies.Remove(ownerId);
        }
        if (seated)
        {
            if (!seatedOccupants.Add(ownerId)) return;
            presences.Remove(ownerId);
            RemoveAgentPresenceV1(ownerId);
            ReleaseDestination(ownerId);
            Debug.Log("[NAV] " + ownerId + " sentado: su ocupacion pasa a las sillas.");
        }
        else if (seatedOccupants.Remove(ownerId))
        {
            Debug.Log("[NAV] " + ownerId + " se levanta: vuelve a ocupar circulacion.");
        }
    }

    /// <summary>
    /// Un punto de trabajo (junto a una mesa o mueble) esta libre si nadie esta de pie ahi
    /// ni se dirige ahi. Las reservas BBSIS de destino se sueltan al llegar, asi que sin esta
    /// consulta dos camareros acababan uno encima del otro sirviendo a comensales contiguos.
    /// </summary>
    public bool IsStandPointFree(string ownerId, Vector3 point, float radius, bool ignoreSeated = false)
    {
        float r = Mathf.Max(0.12f, radius);
        foreach (KeyValuePair<string, AgentPresence> pair in presences)
        {
            if (pair.Value == null || string.Equals(pair.Key, ownerId, StringComparison.Ordinal)) continue;
            float min = r + pair.Value.radius + 0.10f;
            if (HorizontalDistanceSquared(point, pair.Value.position) < min * min) return false;
        }
        foreach (KeyValuePair<string, NavigationTripRuntime> pair in v1Trips)
        {
            if (pair.Value == null || pair.Value.request == null ||
                string.Equals(pair.Key, ownerId, StringComparison.Ordinal)) continue;
            float min = 2f * r + 0.10f;
            if (HorizontalDistanceSquared(point, pair.Value.request.destination) < min * min) return false;
        }
        if (ignoreSeated) return true;
        float seatedMin = r + SeatedBodyRadius;
        foreach (KeyValuePair<string, List<Vector3>> pair in seatedBodies)
        {
            List<Vector3> bodies = pair.Value;
            for (int i = 0; i < bodies.Count; i++)
                if (HorizontalDistanceSquared(point, bodies[i]) < seatedMin * seatedMin) return false;
        }
        return true;
    }

    /// <summary>Holgura (m) hasta el comensal sentado mas cercano; negativa si se solapan.</summary>
    public float SeatedClearance(Vector3 point, float radius)
    {
        float best = float.PositiveInfinity;
        float min = Mathf.Max(0.12f, radius) + SeatedBodyRadius;
        foreach (KeyValuePair<string, List<Vector3>> pair in seatedBodies)
        {
            List<Vector3> bodies = pair.Value;
            for (int i = 0; i < bodies.Count; i++)
                best = Mathf.Min(best, Mathf.Sqrt(HorizontalDistanceSquared(point, bodies[i])) - min);
        }
        return best;
    }

    /// <summary>
    /// True si el paso propuesto acerca a este agente a otro que esta parado (sin viaje) mas alla
    /// de la suma de radios. Alejarse o deslizarse alrededor siempre esta permitido.
    /// </summary>
    private bool IsBlockedByStandingAgent(string ownerId, Vector3 proposed, float radius)
    {
        if (string.IsNullOrWhiteSpace(ownerId) ||
            !presences.TryGetValue(ownerId, out AgentPresence self) || self == null)
            return false;
        float now = Time.unscaledTime;
        foreach (KeyValuePair<string, AgentPresence> pair in presences)
        {
            AgentPresence other = pair.Value;
            if (other == null || string.Equals(pair.Key, ownerId, StringComparison.Ordinal)) continue;
            if (now - other.seenAt > 0.5f || v1Trips.ContainsKey(pair.Key)) continue;
            if (v1Kinematics.TryGetValue(pair.Key, out PresenceKinematics motion) && motion != null &&
                motion.velocity.sqrMagnitude > StandingSpeed * StandingSpeed) continue;
            float min = radius + other.radius;
            float next = HorizontalDistanceSquared(proposed, other.position);
            if (next >= min * min) continue;
            if (next < HorizontalDistanceSquared(self.position, other.position) - 0.000001f) return true;
        }
        return false;
    }

    /// <summary>Entra (o sigue) en la cola. Devuelve la posicion: 0 = cabeza.</summary>
    public int JoinServiceQueue(string queueId, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(queueId) || string.IsNullOrWhiteSpace(ownerId)) return 0;
        if (!serviceQueues.TryGetValue(queueId, out List<string> queue))
        {
            queue = new List<string>(4);
            serviceQueues[queueId] = queue;
        }
        PruneServiceQueue(queue);
        int index = queue.IndexOf(ownerId);
        if (index >= 0) return index;
        queue.Add(ownerId);
        index = queue.Count - 1;
        if (index > 0)
            Debug.Log("[COLA] " + ownerId + " espera turno en " + queueId + " (puesto " + index + ", cabeza " + queue[0] + ").");
        return index;
    }

    /// <summary>Posicion actual en la cola, o -1 si no esta.</summary>
    public int GetServiceQueueIndex(string queueId, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(queueId) || string.IsNullOrWhiteSpace(ownerId) ||
            !serviceQueues.TryGetValue(queueId, out List<string> queue))
            return -1;
        PruneServiceQueue(queue);
        return queue.IndexOf(ownerId);
    }

    public void LeaveServiceQueue(string queueId, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(queueId) || string.IsNullOrWhiteSpace(ownerId) ||
            !serviceQueues.TryGetValue(queueId, out List<string> queue))
            return;
        int index = queue.IndexOf(ownerId);
        if (index < 0) return;
        queue.RemoveAt(index);
        if (index == 0 && queue.Count > 0)
            Debug.Log("[COLA] " + ownerId + " libera " + queueId + "; turno para " + queue[0] + ".");
    }

    private void LeaveAllServiceQueues(string ownerId)
    {
        if (string.IsNullOrWhiteSpace(ownerId)) return;
        foreach (KeyValuePair<string, List<string>> pair in serviceQueues)
        {
            int index = pair.Value.IndexOf(ownerId);
            if (index < 0) continue;
            pair.Value.RemoveAt(index);
            if (index == 0 && pair.Value.Count > 0)
                Debug.Log("[COLA] " + ownerId + " sale de " + pair.Key + "; turno para " + pair.Value[0] + ".");
        }
    }

    /// <summary>
    /// Un miembro que deja de reportar presencia (desactivado, destruido) no puede
    /// bloquear la cola: se retira tras ServiceQueueStaleSeconds.
    /// </summary>
    private void PruneServiceQueue(List<string> queue)
    {
        // Si el juego entero se ha quedado congelado un momento, nadie ha podido dar señales: no se echa a nadie de la cola.
        if (Time.unscaledDeltaTime > .3f) return;
        float now = Time.unscaledTime;
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            string member = queue[i];
            if (presences.TryGetValue(member, out AgentPresence presence) && presence != null &&
                now - presence.seenAt <= ServiceQueueStaleSeconds)
                continue;
            queue.RemoveAt(i);
            Debug.LogWarning("[COLA] " + member + " retirado de la cola: sin presencia registrada (o sin actualizar en " +
                ServiceQueueStaleSeconds + " s).");
        }
    }

    /// <summary>
    /// Hueco de espera para quien no es cabeza. Los huecos flanquean el carril de la cabeza
    /// (a izquierda y derecha, alejandose del punto de trabajo) y se descartan los que la
    /// geometria estatica o las zonas de acceso no permiten.
    /// </summary>
    public bool TryResolveServiceQueueSlot(
        string queueId,
        string ownerId,
        Vector3 workPoint,
        Vector3 awayFromWork,
        BistroBuilderNavigationAgentMask agent,
        float radius,
        out Vector3 slot)
    {
        slot = workPoint;
        int index = GetServiceQueueIndex(queueId, ownerId);
        if (index <= 0) return false;

        awayFromWork.y = 0f;
        if (awayFromWork.sqrMagnitude < 0.0001f) awayFromWork = Vector3.back;
        awayFromWork.Normalize();
        Vector3 lateral = Vector3.Cross(Vector3.up, awayFromWork);
        float r = Mathf.Max(0.12f, radius);

        int valid = 0;
        for (int ring = 0; ring < 4; ring++)
        {
            for (int side = 0; side < 2; side++)
            {
                Vector3 candidate = workPoint +
                    awayFromWork * (1.2f + ring * 0.8f) +
                    lateral * (side == 0 ? 1.1f : -1.1f);
                candidate.y = workPoint.y;
                if (!IsPointTraversable(candidate, r, agent, ownerId, workPoint, workPoint, false))
                    continue;
                valid++;
                if (valid != index) continue;
                slot = candidate;
                return true;
            }
        }

        // Sin huecos laterales validos: fila detras del carril, mas lejos que la cabeza.
        slot = workPoint + awayFromWork * (1.6f + index * 0.8f);
        slot.y = workPoint.y;
        return true;
    }
}
