using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Mallas de navegacion (NavMesh) construidas en tiempo de juego a partir de la MISMA geometria
/// que usa la busqueda por rejilla: suelo, muros, huellas de muebles (staticShapes, con la
/// reduccion de sillas aparcadas) y zonas permitidas de cada tipo de agente.
///
/// Escala: hay una malla por (tipo de agente, clase de radio). Camareros, clientes, cocineros o
/// carritos con otro tamano o con otras zonas permitidas tienen la suya, de modo que sus caminos
/// tambien salen de la malla y no caen a la rejilla. Cada malla se construye una vez por cambio de
/// topologia (carga y Modo Edicion) y se reutiliza para cualquier numero de personajes: el coste
/// por camino no crece con la plantilla ni con los clientes.
///
/// Cada tramo devuelto se sigue validando con SegmentAllowedForNavMesh; si no pasa, TryBuildRoute
/// cae a la rejilla como siempre. Motivo: sin malla, cada camino costaba 50-120 ms (20261122a).
/// </summary>
public sealed partial class BistroBuilderNavigationService
{
    private const int NotWalkableArea = 1;
    private const float RadiusBucket = 0.04f;
    private const float AreaCell = 0.25f;

    private sealed class RuntimeNavMeshLayer
    {
        public BistroBuilderNavigationAgentMask agent;
        public float radius;
        public int agentTypeId = -1;
        public NavMeshDataInstance instance;
        public NavMeshData data;
        public bool built;
    }

    private readonly Dictionary<long, RuntimeNavMeshLayer> navMeshLayers = new Dictionary<long, RuntimeNavMeshLayer>();
    private readonly List<NavMeshBuildSource> navMeshBaseSources = new List<NavMeshBuildSource>(128);
    private readonly List<NavMeshBuildSource> navMeshLayerSources = new List<NavMeshBuildSource>(1024);
    private readonly List<NavMeshBuildSource> navMeshCollected = new List<NavMeshBuildSource>(512);
    private readonly List<NavMeshBuildMarkup> navMeshNoMarkups = new List<NavMeshBuildMarkup>();
    private Bounds navMeshBounds;
    private float navMeshFloorY;
    private bool navMeshHasFloor;

    public int RuntimeNavMeshLayerCount => navMeshLayers.Count;

    /// <summary>Recoge suelo y muros y reconstruye todas las mallas ya conocidas.</summary>
    private void RebuildRuntimeNavMesh()
    {
        var clock = Stopwatch.StartNew();
        CollectNavMeshBaseSources(out int floors, out int walls);
        int rebuilt = 0;
        foreach (KeyValuePair<long, RuntimeNavMeshLayer> pair in navMeshLayers)
        {
            ReleaseLayer(pair.Value);
            if (navMeshHasFloor && BuildLayer(pair.Value)) rebuilt++;
        }
        // La malla de camareros con el radio por defecto se prepara siempre por adelantado.
        if (navMeshHasFloor && TryGetRuntimeNavMeshFilter(BistroBuilderNavigationAgentMask.Waiter, defaultAgentRadius, out _) && rebuilt == 0)
            rebuilt = 1;
        clock.Stop();
        UnityEngine.Debug.Log(navMeshHasFloor
            ? "[NAV] Mallas de navegacion listas en " + clock.ElapsedMilliseconds + " ms: " + navMeshLayers.Count +
              " tipo(s) de agente, " + floors + " suelo(s), " + walls + " muro(s)/mueble(s) alto(s), " +
              staticShapes.Count + " huella(s) de mobiliario."
            : "[NAV] Sin suelo con collider: no se crean mallas de navegacion; se usa la rejilla.");
    }

    /// <summary>Filtro de consulta de la malla para este agente y radio; la crea si no existe.</summary>
    private bool TryGetRuntimeNavMeshFilter(BistroBuilderNavigationAgentMask agent, float radius, out NavMeshQueryFilter filter)
    {
        filter = default;
        if (!navMeshHasFloor) return false;
        float bucketRadius = Mathf.Ceil(Mathf.Max(0.05f, radius) / RadiusBucket) * RadiusBucket;
        long key = ((long)(int)agent << 20) | (long)Mathf.RoundToInt(bucketRadius / RadiusBucket);
        if (!navMeshLayers.TryGetValue(key, out RuntimeNavMeshLayer layer))
        {
            layer = new RuntimeNavMeshLayer { agent = agent, radius = bucketRadius };
            navMeshLayers[key] = layer;
            var clock = Stopwatch.StartNew();
            // Los muros pueden haberse vuelto a publicar desde la ultima reconstruccion: sus mallas viejas ya no existen.
            CollectNavMeshBaseSources(out _, out _);
            BuildLayer(layer);
            clock.Stop();
            UnityEngine.Debug.Log("[NAV] Malla para " + agent + " (radio " + bucketRadius.ToString("0.00") + " m) " +
                (layer.built ? "creada en " + clock.ElapsedMilliseconds + " ms." : "no se pudo crear; usara la rejilla."));
        }
        if (!layer.built) return false;
        filter = new NavMeshQueryFilter { agentTypeID = layer.agentTypeId, areaMask = navMeshAreaMask };
        return true;
    }

    private void CollectNavMeshBaseSources(out int floors, out int walls)
    {
        floors = 0; walls = 0;
        navMeshBaseSources.Clear();
        navMeshCollected.Clear();
        navMeshHasFloor = false;
        navMeshFloorY = float.PositiveInfinity;
        try
        {
            NavMeshBuilder.CollectSources(null, ~(1 << 5), NavMeshCollectGeometry.PhysicsColliders, 0,
                navMeshNoMarkups, navMeshCollected);
        }
        catch (System.Exception error)
        {
            UnityEngine.Debug.LogWarning("[NAV] No se pudo leer la geometria para la malla: " + error.Message);
            return;
        }
        for (int i = 0; i < navMeshCollected.Count; i++)
        {
            NavMeshBuildSource source = navMeshCollected[i];
            Collider collider = source.component as Collider;
            if (collider == null || collider.isTrigger || IsMovingOrAgent(collider)) continue;
            Bounds b = collider.bounds;
            if (b.size.y <= 0.3f && (b.size.x >= 1f || b.size.z >= 1f))
            {
                source.area = 0;
                navMeshBaseSources.Add(source);
                if (!navMeshHasFloor) { navMeshBounds = b; navMeshHasFloor = true; } else navMeshBounds.Encapsulate(b);
                navMeshFloorY = Mathf.Min(navMeshFloorY, b.max.y);
                floors++;
            }
            else if (b.size.y >= 1.2f && collider.GetComponentInParent<BistroBuilderNavigableDoor>() == null)
            {
                // Muros y muebles altos; el resto del mobiliario entra por su huella.
                source.area = NotWalkableArea;
                navMeshBaseSources.Add(source);
                walls++;
            }
        }
    }

    private bool BuildLayer(RuntimeNavMeshLayer layer)
    {
        layer.built = false;
        try
        {
            NavMeshBuildSettings settings;
            if (layer.agentTypeId < 0)
            {
                settings = NavMesh.CreateSettings();
                layer.agentTypeId = settings.agentTypeID;
            }
            else settings = NavMesh.GetSettingsByID(layer.agentTypeId);

            // El borde de la malla queda donde la validacion deja de aceptar un punto:
            // radio del agente + holgura estatica, con 2 cm de margen.
            settings.agentRadius = layer.radius + staticClearance + 0.02f;
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.2f;
            settings.agentSlope = 30f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = Mathf.Max(0.05f, settings.agentRadius / 3f);
            settings.minRegionArea = 0.5f;

            navMeshLayerSources.Clear();
            navMeshLayerSources.AddRange(navMeshBaseSources);
            AddFootprintSources();
            AddForbiddenAreaSources(layer.agent);

            Bounds build = navMeshBounds;
            build.Expand(new Vector3(1f, 0f, 1f));
            build.SetMinMax(new Vector3(build.min.x, navMeshFloorY - 0.5f, build.min.z),
                            new Vector3(build.max.x, navMeshFloorY + 2.5f, build.max.z));
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, navMeshLayerSources, build, Vector3.zero, Quaternion.identity);
            if (data == null) return false;
            layer.data = data;
            layer.instance = NavMesh.AddNavMeshData(data);
            layer.built = layer.instance.valid;
            return layer.built;
        }
        catch (System.Exception error)
        {
            UnityEngine.Debug.LogWarning("[NAV] Fallo al crear la malla de " + layer.agent + ": " + error.Message);
            ReleaseLayer(layer);
            return false;
        }
    }

    private void AddFootprintSources()
    {
        for (int i = 0; i < staticShapes.Count; i++)
        {
            RestaurantPlacementShape shape = staticShapes[i];
            Vector3 forward = shape.ForwardAxis; forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            Vector3 center = shape.Center; center.y = navMeshFloorY + 0.95f;
            navMeshLayerSources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(shape.HalfWidth * 2f, 2.0f, shape.HalfDepth * 2f),
                transform = Matrix4x4.TRS(center, Quaternion.LookRotation(forward.normalized, Vector3.up), Vector3.one),
                area = NotWalkableArea
            });
        }
    }

    /// <summary>
    /// Zonas donde este tipo de agente no puede estar (p. ej. clientes en cocina): se rasterizan
    /// en franjas de 25 cm con el mismo predicado que la rejilla (IsInsideAllowedArea).
    /// </summary>
    private void AddForbiddenAreaSources(BistroBuilderNavigationAgentMask agent)
    {
        if (areas.Count == 0) return;
        Bounds b = navMeshBounds;
        float y = navMeshFloorY + 0.95f;
        for (float z = b.min.z + AreaCell * 0.5f; z < b.max.z; z += AreaCell)
        {
            float runStart = float.NaN;
            for (float x = b.min.x + AreaCell * 0.5f; x < b.max.x + AreaCell; x += AreaCell)
            {
                bool blocked = x < b.max.x && !IsInsideAllowedArea(new Vector3(x, navMeshFloorY, z), agent);
                if (blocked && float.IsNaN(runStart)) runStart = x - AreaCell * 0.5f;
                else if (!blocked && !float.IsNaN(runStart))
                {
                    float runEnd = x - AreaCell * 0.5f;
                    navMeshLayerSources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        size = new Vector3(runEnd - runStart, 2.0f, AreaCell),
                        transform = Matrix4x4.Translate(new Vector3((runStart + runEnd) * 0.5f, y, z)),
                        area = NotWalkableArea
                    });
                    runStart = float.NaN;
                }
            }
        }
    }

    private static bool IsMovingOrAgent(Collider collider)
    {
        if (collider.attachedRigidbody != null && !collider.attachedRigidbody.isKinematic) return true;
        return collider.GetComponentInParent<Waiter>() != null ||
               collider.GetComponentInParent<CustomerGroup>() != null ||
               collider.GetComponentInParent<CustomerMovementView>() != null ||
               collider.GetComponentInParent<BistroBuilderWaiterServiceItemVisual>() != null ||
               collider.GetComponentInParent<Animator>() != null;
    }

    private static void ReleaseLayer(RuntimeNavMeshLayer layer)
    {
        if (layer.instance.valid) NavMesh.RemoveNavMeshData(layer.instance);
        layer.instance = default;
        if (layer.data != null) Destroy(layer.data);
        layer.data = null;
        layer.built = false;
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<long, RuntimeNavMeshLayer> pair in navMeshLayers)
        {
            ReleaseLayer(pair.Value);
            if (pair.Value.agentTypeId >= 0) NavMesh.RemoveSettings(pair.Value.agentTypeId);
        }
        navMeshLayers.Clear();
    }
}
