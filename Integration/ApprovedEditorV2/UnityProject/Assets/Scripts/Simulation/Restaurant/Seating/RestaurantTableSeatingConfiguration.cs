using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Aplica plazas fijas o adaptativas según la definición de construcción de la mesa.
///
/// Genera plazas matemáticas y no necesita hijos manuales por asiento.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu(
    "Bistro Builder/Restaurant/Table Seating Configuration"
)]
public sealed class RestaurantTableSeatingConfiguration :
    MonoBehaviour
{
    [SerializeField]
    private RestaurantTable table;

    [SerializeField]
    private RestaurantPlacementFootprint placementFootprint;

    [SerializeField]
    private RestaurantTableSeatingConfigurationDefinition definition;

    [SerializeField]
    private Transform seatingCenter;

    public RestaurantTable Table => table;

    public RestaurantPlacementFootprint PlacementFootprint =>
        placementFootprint;

    public RestaurantTableSeatingConfigurationDefinition Definition =>
        definition;

    [SerializeField] private RestaurantTableResizeDefinition resizeDefinition;
    public RestaurantTableResizeDefinition ResizeDefinition => resizeDefinition;
    public bool IsAdaptive => resizeDefinition != null;
    public RestaurantTableResizeLayout CurrentLayout
    {
        get
        {
            if (resizeDefinition == null) return default;
            ResolveWorldDimensionsAtPose(transform.position, transform.rotation, out float width, out float depth);
            return resizeDefinition.ResolveLayout(width, depth, definition);
        }
    }

    public int MaximumCustomers => IsAdaptive ? CurrentLayout.Capacity : FixedMaximumCustomers;
    private int FixedMaximumCustomers =>
        definition != null
            ? definition.MaximumCustomers
            : 0;

    /// <summary>Read-only capacity of a persisted candidate scale. Used before
    /// instances exist during load validation; it never modifies the prefab.</summary>
    public int MaximumCustomersAtLocalScale(Vector3 candidateLocalScale)
    {
        if (!IsAdaptive) return MaximumCustomers;
        ResolveWorldDimensionsAtPose(transform.position, transform.rotation, out float width, out float depth);
        Vector3 current = transform.localScale;
        if (Mathf.Abs(current.x) < .000001f || Mathf.Abs(current.z) < .000001f) return 0;
        return resizeDefinition.ResolveLayout(width * Mathf.Abs(candidateLocalScale.x / current.x),
            depth * Mathf.Abs(candidateLocalScale.z / current.z), definition).Capacity;
    }
    private RestaurantSeatRegistry adaptiveSeatRegistry;
    public int UsableSeats
    {
        get
        {
            if (adaptiveSeatRegistry == null) adaptiveSeatRegistry = FindFirstObjectByType<RestaurantSeatRegistry>();
            if (adaptiveSeatRegistry == null) return 0;
            int count = 0;
            foreach (var seat in adaptiveSeatRegistry.RegisteredSeats)
                if (seat != null && seat.isActiveAndEnabled && seat.IsAssociated && seat.AssociatedTable == this) count++;
            return Mathf.Min(MaximumCustomers, count);
        }
    }

    private void Awake()
    {
        CacheReferencesIfNeeded();
    }

    public bool ValidateConfiguration(out string error)
    {
        error = string.Empty;

        if (table == null)
        {
            error = name + " necesita RestaurantTable.";
            return false;
        }

        if (placementFootprint == null)
        {
            error =
                name +
                " necesita RestaurantPlacementFootprint.";

            return false;
        }

        if (definition == null)
        {
            error =
                name +
                " necesita una definición de plazas.";

            return false;
        }

        ResolveWorldDimensionsAtPose(
            transform.position,
            transform.rotation,
            out float width,
            out float depth
        );

        if (!IsAdaptive && !definition.ValidateConfiguration(
                width,
                depth,
                out error
            ))
        {
            return false;
        }

        if (IsAdaptive && (CurrentLayout.Capacity <= 0 || !resizeDefinition.ValidateDimensions(
            Vector3.Scale(resizeDefinition.ReferenceBounds.size, new Vector3(
                transform.lossyScale.x / resizeDefinition.ReferenceScale.x,
                transform.lossyScale.y / resizeDefinition.ReferenceScale.y,
                transform.lossyScale.z / resizeDefinition.ReferenceScale.z)) * 100f, out error)))
        { if (string.IsNullOrEmpty(error)) error = "La mesa no tiene espacio para comensales."; return false; }

        if (table.Capacity !=
            MaximumCustomers)
        {
            error =
                name +
                " tiene Capacity=" +
                table.Capacity +
                ", pero su configuración admite " +
                MaximumCustomers +
                ".";

            return false;
        }

        return true;
    }

    /// <summary>
    /// Escribe las plazas de la pose actual en una lista reutilizable.
    /// </summary>
    public int WriteCurrentSlots(
        List<RestaurantTableSeatSlot> results
    )
    {
        return WriteSlotsAtPose(
            transform.position,
            transform.rotation,
            results
        );
    }

    /// <summary>
    /// Escribe plazas para una pose candidata de la mesa.
    /// </summary>
    public int WriteSlotsAtPose(
        Vector3 candidateRootPosition,
        Quaternion candidateRootRotation,
        List<RestaurantTableSeatSlot> results
    )
    {
        if (results == null)
        {
            return 0;
        }

        results.Clear();

        if (definition == null ||
            placementFootprint == null)
        {
            return 0;
        }

        RestaurantPlacementShape shape =
            BuildSeatingShapeAtPose(
                candidateRootPosition,
                candidateRootRotation
            );

        Vector3 center =
            ResolveCenterAtPose(
                candidateRootPosition,
                candidateRootRotation,
                shape.Center
            );

        if (definition.Shape ==
            RestaurantTableSeatingShape.Round)
        {
            WriteRoundSlots(
                shape,
                center,
                results
            );

            return results.Count;
        }

        if (definition.Shape !=
            RestaurantTableSeatingShape.Rectangular)
        {
            return 0;
        }

        int nextSlotIndex = 0;

        nextSlotIndex =
            WriteRectangularSideSlots(
                shape,
                center,
                RestaurantTableSeatSide.PositiveZ,
                IsAdaptive ? CurrentLayout.AlongX : definition.PositiveZSeats,
                nextSlotIndex,
                results
            );

        nextSlotIndex =
            WriteRectangularSideSlots(
                shape,
                center,
                RestaurantTableSeatSide.NegativeZ,
                IsAdaptive ? CurrentLayout.AlongX : definition.NegativeZSeats,
                nextSlotIndex,
                results
            );

        nextSlotIndex =
            WriteRectangularSideSlots(
                shape,
                center,
                RestaurantTableSeatSide.PositiveX,
                IsAdaptive ? CurrentLayout.AlongZ : definition.PositiveXSeats,
                nextSlotIndex,
                results
            );

        WriteRectangularSideSlots(
            shape,
            center,
            RestaurantTableSeatSide.NegativeX,
            IsAdaptive ? CurrentLayout.AlongZ : definition.NegativeXSeats,
            nextSlotIndex,
            results
        );

        return results.Count;
    }

    /// <summary>
    /// Evalúa una silla candidata contra una plaza concreta.
    /// </summary>
    public bool TryEvaluateSeatAgainstSlot(
        RestaurantSeat seat,
        Vector3 candidateSeatRootPosition,
        Quaternion candidateSeatRootRotation,
        RestaurantTableSeatSlot slot,
        out RestaurantSeatSlotMatch match
    )
    {
        match = RestaurantSeatSlotMatch.Invalid();

        if (seat == null ||
            seat.UseProfile == null)
        {
            return false;
        }

        Vector3 associationPosition =
            seat.CalculateAssociationPositionAtPose(
                candidateSeatRootPosition,
                candidateSeatRootRotation
            );

        Vector3 difference =
            associationPosition -
            slot.AssociationPosition;

        float verticalDifference =
            Mathf.Abs(difference.y);

        difference.y = 0f;

        float positionDistance =
            difference.magnitude;

        Vector3 facingDirection =
            seat.CalculateFacingDirectionAtPose(
                candidateSeatRootRotation
            );

        float facingAngle =
            Vector3.Angle(
                facingDirection,
                slot.FacingDirection
            );

        RestaurantSeatUseProfileDefinition profile =
            seat.UseProfile;

        bool isValid =
            positionDistance <=
                profile.SlotPositionTolerance &&
            facingAngle <=
                profile.MaximumFacingAngle &&
            verticalDifference <=
                profile.MaximumVerticalDifference;

        float score =
            positionDistance * 10f +
            facingAngle /
            Mathf.Max(1f, profile.MaximumFacingAngle) +
            verticalDifference * 10f;

        match =
            new RestaurantSeatSlotMatch(
                isValid,
                this,
                slot,
                positionDistance,
                facingAngle,
                verticalDifference,
                score
            );

        return isValid;
    }

    /// <summary>
    /// Calcula la distancia horizontal entre un punto y el perímetro
    /// funcional de la mesa. Un valor negativo indica que el punto
    /// está dentro del tablero.
    /// </summary>
    public bool TryCalculatePerimeterGapAtPose(
        Vector3 candidateRootPosition,
        Quaternion candidateRootRotation,
        Vector3 worldPoint,
        out float gap
    )
    {
        gap = float.PositiveInfinity;

        if (definition == null ||
            placementFootprint == null)
        {
            return false;
        }

        RestaurantPlacementShape shape =
            BuildSeatingShapeAtPose(
                candidateRootPosition,
                candidateRootRotation
            );

        Vector3 center =
            ResolveCenterAtPose(
                candidateRootPosition,
                candidateRootRotation,
                shape.Center
            );

        Vector3 offset = worldPoint - center;
        offset.y = 0f;

        if (definition.Shape ==
            RestaurantTableSeatingShape.Round)
        {
            float radius =
                Mathf.Max(
                    shape.HalfWidth,
                    shape.HalfDepth
                );

            gap = offset.magnitude - radius;
            return true;
        }

        if (definition.Shape !=
            RestaurantTableSeatingShape.Rectangular)
        {
            return false;
        }

        float localX =
            Vector3.Dot(
                offset,
                shape.RightAxis
            );

        float localZ =
            Vector3.Dot(
                offset,
                shape.ForwardAxis
            );

        float outsideX =
            Mathf.Abs(localX) -
            shape.HalfWidth;

        float outsideZ =
            Mathf.Abs(localZ) -
            shape.HalfDepth;

        if (outsideX <= 0f &&
            outsideZ <= 0f)
        {
            gap =
                -Mathf.Min(
                    -outsideX,
                    -outsideZ
                );

            return true;
        }

        gap =
            Mathf.Sqrt(
                Mathf.Max(0f, outsideX) *
                Mathf.Max(0f, outsideX) +
                Mathf.Max(0f, outsideZ) *
                Mathf.Max(0f, outsideZ)
            );

        return true;
    }

    public void ResolveWorldDimensionsAtPose(
        Vector3 candidateRootPosition,
        Quaternion candidateRootRotation,
        out float width,
        out float depth
    )
    {
        if (definition == null ||
            placementFootprint == null)
        {
            width = 0f;
            depth = 0f;
            return;
        }

        RestaurantPlacementShape shape =
            BuildSeatingShapeAtPose(
                candidateRootPosition,
                candidateRootRotation
            );

        width = shape.HalfWidth * 2f;
        depth = shape.HalfDepth * 2f;
    }

    private RestaurantPlacementShape BuildSeatingShapeAtPose(
        Vector3 candidateRootPosition,
        Quaternion candidateRootRotation
    )
    {
        if (definition.UsePlacementFootprintDimensions)
        {
            return placementFootprint.BuildShapeAtPose(
                candidateRootPosition,
                candidateRootRotation
            );
        }

        Vector3 scale = transform.lossyScale;

        float width =
            definition.Shape ==
                RestaurantTableSeatingShape.Round
                ? definition.ManualRoundDiameter *
                  Mathf.Max(
                      Mathf.Abs(scale.x),
                      Mathf.Abs(scale.z)
                  )
                : definition.ManualWidth *
                  Mathf.Abs(scale.x);

        float depth =
            definition.Shape ==
                RestaurantTableSeatingShape.Round
                ? width
                : definition.ManualDepth *
                  Mathf.Abs(scale.z);

        return new RestaurantPlacementShape(
            candidateRootPosition,
            candidateRootRotation * Vector3.right,
            candidateRootRotation * Vector3.forward,
            new Vector2(
                Mathf.Max(0.05f, width * 0.5f),
                Mathf.Max(0.05f, depth * 0.5f)
            ),
            0f
        );
    }

    private void WriteRoundSlots(
        RestaurantPlacementShape shape,
        Vector3 center,
        List<RestaurantTableSeatSlot> results
    )
    {
        int capacity =
            MaximumCustomers;

        float radius =
            Mathf.Max(
                shape.HalfWidth,
                shape.HalfDepth
            );

        float slotRadius =
            radius +
            definition.ParkedGapFromTableEdge;

        float angleStep =
            360f /
            capacity;

        for (int index = 0;
             index < capacity;
             index++)
        {
            float angle =
                definition.FirstRoundSeatAngleDegrees +
                angleStep *
                index;

            Vector3 radialDirection =
                Quaternion.AngleAxis(
                    angle,
                    Vector3.up
                ) *
                shape.ForwardAxis;

            radialDirection.y = 0f;
            radialDirection.Normalize();

            results.Add(
                new RestaurantTableSeatSlot(
                    index,
                    RestaurantTableSeatSide.Radial,
                    center +
                    radialDirection *
                    slotRadius,
                    -radialDirection
                )
            );
        }
    }

    private int WriteRectangularSideSlots(
        RestaurantPlacementShape shape,
        Vector3 center,
        RestaurantTableSeatSide side,
        int seatCount,
        int firstSlotIndex,
        List<RestaurantTableSeatSlot> results
    )
    {
        if (seatCount <= 0)
        {
            return firstSlotIndex;
        }

        Vector3 sideNormal;
        Vector3 distributionAxis;
        float halfSideDepth;
        float sideLength;

        switch (side)
        {
            case RestaurantTableSeatSide.PositiveZ:
                sideNormal = shape.ForwardAxis;
                distributionAxis = shape.RightAxis;
                halfSideDepth = shape.HalfDepth;
                sideLength = shape.HalfWidth * 2f;
                break;

            case RestaurantTableSeatSide.NegativeZ:
                sideNormal = -shape.ForwardAxis;
                distributionAxis = shape.RightAxis;
                halfSideDepth = shape.HalfDepth;
                sideLength = shape.HalfWidth * 2f;
                break;

            case RestaurantTableSeatSide.PositiveX:
                sideNormal = shape.RightAxis;
                distributionAxis = shape.ForwardAxis;
                halfSideDepth = shape.HalfWidth;
                sideLength = shape.HalfDepth * 2f;
                break;

            default:
                sideNormal = -shape.RightAxis;
                distributionAxis = shape.ForwardAxis;
                halfSideDepth = shape.HalfWidth;
                sideLength = shape.HalfDepth * 2f;
                break;
        }

        float usableLength =
            Mathf.Max(
                0f,
                sideLength -
                definition.SideEndInset * 2f
            );

        float segmentLength =
            usableLength /
            seatCount;

        Vector3 sideCenter =
            center +
            sideNormal *
            (
                halfSideDepth +
                definition.ParkedGapFromTableEdge
            );

        for (int index = 0;
             index < seatCount;
             index++)
        {
            float offset =
                -usableLength * 0.5f +
                segmentLength *
                (
                    index +
                    0.5f
                );

            results.Add(
                new RestaurantTableSeatSlot(
                    firstSlotIndex + index,
                    side,
                    sideCenter +
                    distributionAxis *
                    offset,
                    -sideNormal
                )
            );
        }

        return firstSlotIndex + seatCount;
    }

    private Vector3 ResolveCenterAtPose(
        Vector3 candidateRootPosition,
        Quaternion candidateRootRotation,
        Vector3 fallbackCenter
    )
    {
        if (seatingCenter == null)
        {
            return fallbackCenter;
        }

        Vector3 localCenter =
            transform.InverseTransformPoint(
                seatingCenter.position
            );

        Vector3 scale = transform.lossyScale;

        Vector3 scaledLocalCenter =
            new Vector3(
                localCenter.x * scale.x,
                localCenter.y * scale.y,
                localCenter.z * scale.z
            );

        return candidateRootPosition +
               candidateRootRotation *
               scaledLocalCenter;
    }

    private void CacheReferencesIfNeeded()
    {
        if (table == null)
        {
            TryGetComponent(out table);
        }

        if (placementFootprint == null)
        {
            TryGetComponent(out placementFootprint);
        }
    }

#if UNITY_EDITOR
    private void Reset()
    {
        CacheReferencesIfNeeded();
    }

    private void OnValidate()
    {
        CacheReferencesIfNeeded();
    }

    private void OnDrawGizmosSelected()
    {
        List<RestaurantTableSeatSlot> slots =
            new List<RestaurantTableSeatSlot>(16);

        WriteCurrentSlots(slots);

        for (int index = 0;
             index < slots.Count;
             index++)
        {
            RestaurantTableSeatSlot slot = slots[index];

            Gizmos.DrawWireSphere(
                slot.AssociationPosition,
                0.05f
            );

            Gizmos.DrawLine(
                slot.AssociationPosition,
                slot.AssociationPosition +
                slot.FacingDirection *
                0.30f
            );
        }
    }
#endif
}
