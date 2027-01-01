using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Materializa un proxy visual ligero por miembro lógico de CustomerGroup.
/// No crea nuevos clientes de simulación: solo hace visibles/clicables los ya existentes.
/// </summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderAdvancedCustomerMemberVisualGroup : MonoBehaviour
{
    private const string VisualPrefix = "BB_CustomerMemberVisual_";
    [SerializeField] private CustomerGroup customerGroup;
    [SerializeField] private MeshRenderer groupPlaceholderRenderer;
    [SerializeField, Min(0.15f)] private float memberSpacing = 0.42f;
    [SerializeField] private Vector3 memberScale = new Vector3(0.30f, 0.72f, 0.30f);

    private static readonly int BaseColorPropertyId =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorPropertyId =
        Shader.PropertyToID("_Color");

    private static readonly Color[] PresentationPalette =
    {
        new Color32(111, 128, 92, 255),
        new Color32(151, 115, 83, 255),
        new Color32(92, 119, 128, 255),
        new Color32(136, 106, 122, 255),
        new Color32(119, 112, 91, 255)
    };
    [SerializeField] private BistroBuilderCustomerHumanoidProfile humanoidProfile;

    private readonly List<GameObject> visuals = new List<GameObject>(8);
    // Asiento visual de cada miembro mientras el grupo ocupa su mesa (solo presentacion).
    private readonly List<RestaurantSeat> tableSeats = new List<RestaurantSeat>(8);
    private RestaurantTable seatsResolvedFor;
    private RestaurantSeatRegistry seatRegistry;
    private const float SeatedScaleFactor = 0.62f;
    private const float SeatBlendRate = 7f;
    private int builtForSize;
    private readonly BistroBuilderGuestFile file = new BistroBuilderGuestFile();   // andan en fila, no en corro

    public int VisualCount => visuals.Count;
    public CustomerGroup CustomerGroup => customerGroup;
    public BistroBuilderCustomerHumanoidProfile HumanoidProfile => humanoidProfile;

#if UNITY_EDITOR
    public void ConfigureHumanoidForEditor(BistroBuilderCustomerHumanoidProfile profile)
    { humanoidProfile = profile; builtForSize = 0; }
#endif

    private void Awake() => CacheReferences();

    private void Start()
    {
        if (Application.isPlaying) EnsureVisuals();
    }

    private void LateUpdate()
    {
        if (Application.isPlaying && customerGroup != null &&
            builtForSize != customerGroup.GroupSize)
            EnsureVisuals();
        if (Application.isPlaying) UpdateSeatedPresentation();
    }

    private static bool IsAtTable(CustomerGroupState state)
    {
        switch (state)
        {
            case CustomerGroupState.Seated:
            case CustomerGroupState.WaitingForWaiter:
            case CustomerGroupState.Ordering:
            case CustomerGroupState.WaitingForFood:
            case CustomerGroupState.Eating:
            case CustomerGroupState.WaitingForBill:
            case CustomerGroupState.Paying:
                return true;
            default:
                return false;
        }
    }

    // Cada cliente se sienta en la silla de su mesa (por orden de plaza) en vez de quedarse en corro
    // en el centro. El grupo logico no se mueve: solo sus representaciones.
    private void UpdateSeatedPresentation()
    {
        if (customerGroup == null || visuals.Count == 0) return;
        bool seated = customerGroup.HasAssignedTable && IsAtTable(customerGroup.CurrentState);
        if (seated && seatsResolvedFor != customerGroup.AssignedTable) ResolveTableSeats(customerGroup.AssignedTable);
        if (!seated) seatsResolvedFor = null;

        // Hasta que le toca entrar está en la calle: no se le ve encima del grupo que cruza la puerta.
        bool outside = customerGroup.CurrentState == CustomerGroupState.Entering;
        foreach (GameObject visual in visuals) if (visual != null && visual.activeSelf == outside) visual.SetActive(!outside);
        if (outside) return;

        float blend = 1f - Mathf.Exp(-SeatBlendRate * Time.deltaTime);
        for (int i = 0; i < visuals.Count; i++)
        {
            GameObject visual = visuals[i];
            if (visual == null || visual.TryGetComponent<BistroBuilderCustomerBarSeatPresenter>(out _)) continue;
            Transform member = visual.transform;
            RestaurantSeat seat = seated && i < tableSeats.Count ? tableSeats[i] : null;
            Vector3 targetScale = memberScale;
            Vector3 targetLocal = CalculateLocalPosition(i + 1, visuals.Count);
            if (seat != null && seat.SeatPoint != null)
            {
                targetScale.y = memberScale.y * SeatedScaleFactor;
                float parentScaleY = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
                // La capsula primitiva mide 2 unidades: su mitad, ya escalada, apoya sobre el asiento.
                Vector3 world = seat.SeatPoint.position + Vector3.up * (targetScale.y * parentScaleY);
                targetLocal = transform.InverseTransformPoint(world);
            }
            // Avoid waking physics and dirtying the hierarchy for every
            // stationary member of the queue or already seated party.
            var position = member.localPosition;
            var scale = member.localScale;
            if (seat == null)
            {
                Vector3 ring = transform.TransformPoint(targetLocal), at = file.Place(customerGroup, i, member.position, ring, true);
                // De pie en el suelo, esté a la altura que esté el punto del grupo (unos salían hundidos y otros flotando en la entrada).
                at.y = Mathf.Lerp(member.position.y, GroundUnder(i, at, ring.y) + targetScale.y * Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y)), blend); member.position = at;
                if (scale != targetScale) member.localScale = Vector3.Lerp(scale, targetScale, blend);
                continue;
            }
            file.Sit(customerGroup, i, member.position);
            if (position != targetLocal) member.localPosition = Vector3.Lerp(position, targetLocal, blend);
            if (scale != targetScale) member.localScale = Vector3.Lerp(scale, targetScale, blend);
        }
    }

    private readonly List<Vector4> ground = new List<Vector4>(8);
    private static readonly RaycastHit[] groundHits = new RaycastHit[16];
    private float GroundUnder(int index, Vector3 at, float fallback)
    {
        while (ground.Count <= index) ground.Add(new Vector4(float.PositiveInfinity, 0f, 0f, fallback));
        Vector4 known = ground[index];
        if (Mathf.Abs(known.x - at.x) + Mathf.Abs(known.z - at.z) < 0.4f) return known.w;
        float lowest = fallback; bool found = false;
        int hits = Physics.RaycastNonAlloc(new Vector3(at.x, fallback + 1.5f, at.z), Vector3.down, groundHits, 5f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
            if (groundHits[i].normal.y > 0.7f && (!found || groundHits[i].point.y < lowest)) { lowest = groundHits[i].point.y; found = true; }
        ground[index] = new Vector4(at.x, 0f, at.z, lowest);
        return lowest;
    }

    private void ResolveTableSeats(RestaurantTable table)
    {
        tableSeats.Clear();
        seatsResolvedFor = table;
        if (table == null) return;
        if (seatRegistry == null) seatRegistry = FindFirstObjectByType<RestaurantSeatRegistry>();
        if (seatRegistry == null) return;
        foreach (RestaurantSeat seat in seatRegistry.RegisteredSeats)
            if (seat != null && seat.IsAssociated && seat.AssociatedTable != null && seat.AssociatedTable.Table == table)
                tableSeats.Add(seat);
        tableSeats.Sort((a, b) => a.AssociatedSlotIndex.CompareTo(b.AssociatedSlotIndex));
    }
    public bool ValidateConfiguration(out string error)
    {
        CacheReferences();
        if (customerGroup == null)
        {
            error = "10G necesita CustomerGroup en el prefab de clientes.";
            return false;
        }
        if (groupPlaceholderRenderer == null)
        {
            error = "10G necesita el renderer visual del CustomerGroup.";
            return false;
        }
        if (humanoidProfile != null && !humanoidProfile.ValidateConfiguration(out error)) return false;
        error = string.Empty;
        return true;
    }

    public bool EnsureVisuals()
    {
        CacheReferences();
        if (customerGroup == null || customerGroup.GroupSize < 1) return false;
        if (humanoidProfile != null && !humanoidProfile.ValidateConfiguration(out _)) return false;
        if (builtForSize == customerGroup.GroupSize && visuals.Count == builtForSize)
            return true;

        ClearVisuals();
        Material sharedMaterial = groupPlaceholderRenderer != null
            ? groupPlaceholderRenderer.sharedMaterial : null;
        for (int index = 1; index <= customerGroup.GroupSize; index++)
            visuals.Add(CreateMemberVisual(index, customerGroup.GroupSize, sharedMaterial));
        if (visuals.Exists(visual => visual == null)) { ClearVisuals(); return false; }
        builtForSize = customerGroup.GroupSize;
        if (groupPlaceholderRenderer != null) groupPlaceholderRenderer.enabled = false;
        return visuals.Count == customerGroup.GroupSize;
    }

    public BistroBuilderAdvancedCustomerMemberHitTarget GetHitTarget(int memberIndex)
    {
        if (memberIndex < 1 || memberIndex > visuals.Count) return null;
        GameObject visual = visuals[memberIndex - 1];
        return visual != null
            ? visual.GetComponent<BistroBuilderAdvancedCustomerMemberHitTarget>() : null;
    }
    private GameObject CreateMemberVisual(
        int memberIndex,
        int groupSize,
        Material sharedMaterial)
    {
        if (humanoidProfile != null && humanoidProfile.ValidateConfiguration(out _))
            return CreateHumanoidMember(memberIndex, groupSize);
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = VisualPrefix + memberIndex.ToString("D2");
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = CalculateLocalPosition(memberIndex, groupSize);
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = memberScale;
        visual.layer = gameObject.layer;

        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            if (sharedMaterial != null)
                renderer.sharedMaterial = sharedMaterial;

            MaterialPropertyBlock block =
                new MaterialPropertyBlock();

            Color presentationColor =
                PresentationPalette[
                    Mathf.Abs(
                        memberIndex +
                        (customerGroup != null
                            ? customerGroup.GroupId
                            : 0)) %
                    PresentationPalette.Length];

            block.SetColor(
                BaseColorPropertyId,
                presentationColor);

            block.SetColor(
                ColorPropertyId,
                presentationColor);

            renderer.SetPropertyBlock(block);
        }
        Collider collider = visual.GetComponent<Collider>();
        if (collider != null) collider.isTrigger = true;
        var target = visual.AddComponent<BistroBuilderAdvancedCustomerMemberHitTarget>();
        target.Bind(customerGroup, memberIndex);
        return visual;
    }

    private GameObject CreateHumanoidMember(int memberIndex, int groupSize)
    {
        GameObject visual = new GameObject(VisualPrefix + memberIndex.ToString("D2"));
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = CalculateLocalPosition(memberIndex, groupSize);
        visual.layer = gameObject.layer;
        GameObject model = Instantiate(humanoidProfile.ModelPrefab, visual.transform, false);
        model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * humanoidProfile.ModelScale;
        foreach (Collider sourceCollider in model.GetComponentsInChildren<Collider>(true)) sourceCollider.enabled = false;
        var hitCollider = visual.AddComponent<CapsuleCollider>();
        hitCollider.isTrigger = true; hitCollider.height = 1.8f; hitCollider.radius = 0.25f;
        hitCollider.center = Vector3.up * 0.9f;
        var target = visual.AddComponent<BistroBuilderAdvancedCustomerMemberHitTarget>();
        target.Bind(customerGroup, memberIndex);
        if (!visual.AddComponent<BistroBuilderCustomerBarSeatPresenter>().ConfigureRuntime(customerGroup, memberIndex, humanoidProfile))
        { Destroy(visual); return null; }
        return visual;
    }

    private Vector3 CalculateLocalPosition(int memberIndex, int groupSize)
    {
        if (groupSize <= 1) return Vector3.zero;
        float angle = (memberIndex - 1) * Mathf.PI * 2f / groupSize;
        float radius = groupSize <= 3 ? memberSpacing * 0.65f : memberSpacing;
        return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }

    private void ClearVisuals()
    {
        for (int i = visuals.Count - 1; i >= 0; i--)
            if (visuals[i] != null) Destroy(visuals[i]);
        visuals.Clear();
        builtForSize = 0;
    }
    private void OnDisable()
    {
        if (groupPlaceholderRenderer != null && !Application.isPlaying)
            groupPlaceholderRenderer.enabled = true;
    }

    private void CacheReferences()
    {
        if (customerGroup == null) customerGroup = GetComponent<CustomerGroup>();
        if (groupPlaceholderRenderer == null)
            groupPlaceholderRenderer = GetComponent<MeshRenderer>();
    }

#if UNITY_EDITOR
    private void Reset() => CacheReferences();
    private void OnValidate()
    {
        CacheReferences();
        memberSpacing = Mathf.Max(0.15f, memberSpacing);
        memberScale.x = Mathf.Max(0.1f, memberScale.x);
        memberScale.y = Mathf.Max(0.1f, memberScale.y);
        memberScale.z = Mathf.Max(0.1f, memberScale.z);
    }
#endif
}
