using System.Collections.Generic;
using UnityEngine;

/// <summary>Visual sockets and prop transfers. Canonical line states decide recovery, not these parent links.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(150)]
public sealed class BistroBuilderWaiterServiceProps : MonoBehaviour
{
    private BistroBuilderWaiterServiceProfile profile;
    private Animator animator;
    private Waiter waiter;
    private Transform leftHand;
    private Transform rightHand;
    private GameObject tray;
    private GameObject tablet;
    private GameObject terminal;
    private BistroBuilderWaiterServiceItemVisual currentItem;
    private readonly List<Transform> traySlots = new List<Transform>();
    private readonly List<BistroBuilderWaiterServiceItemVisual> carried = new List<BistroBuilderWaiterServiceItemVisual>();
    private BistroBuilderCharacterRigAdapter rig;
    private Vector3 sourcePoint;
    private Vector3 destinationPoint;
    private bool transferredToHand;
    private bool contactConfirmed;
    private BistroBuilderWaiterHandContact handContact;
    private BistroBuilderWaiterGesture activeGesture;
    private float gestureTime;
    private bool gestureActive;
    private Transform destinationSlot;
    private float contactSurfaceHeight;
    private Transform originalItemParent;
    private Vector3 originalItemPosition;
    private Quaternion originalItemRotation;
    private float maxCarryReachError;
    private Quaternion grabRotation = Quaternion.identity;
    private Transform gazeTarget;
    public float TabletPenetration => handContact != null && ((tablet != null && tablet.activeSelf) || (terminal != null && terminal.activeSelf)) ? handContact.TabletPenetration : 0f;
    public float TrayPenetration => handContact != null && HasTray ? handContact.TrayPenetration : 0f;
    public float ItemPenetration => handContact != null && currentItem != null ? handContact.ItemPenetration : 0f;
    public int HandSurfaceSamples => handContact != null ? handContact.SkinSampleCount : 0;
    public bool HasVisualContact => gestureActive;
    public float GestureProgress => gestureTime;
    public BistroBuilderWaiterGesture Gesture => activeGesture;
    public string ContactDiagnostic => handContact != null ? handContact.CollisionDetail : string.Empty;
    public float ContactReachError => handContact != null ? handContact.ReachError : 0f;
    public Vector3 ContactWristGoal => handContact != null ? handContact.WristGoal : Vector3.zero;
    public float GripSurfaceGap => handContact != null ? handContact.GripSurfaceGap : float.PositiveInfinity;
    public float LastIndexContactError { get; private set; } = float.PositiveInfinity;
    public float IndexContactWeight { get; private set; }

    public bool HasTray => tray != null && tray.activeSelf;
    public int CarriedCount { get { carried.RemoveAll(item => item == null); return carried.Count; } }
    public Transform Tray => tray != null ? tray.transform : null;
    public bool TabletVisible => tablet != null && tablet.activeSelf;
    public Transform Tablet => tablet != null ? tablet.transform : null;
    public BistroBuilderWaiterServiceItemVisual CurrentItem => currentItem;

    public void AttachRecovered(BistroBuilderWaiterServiceItemVisual item)
    {
        if (item == null || tray == null || traySlots.Count == 0) return;
        if (!carried.Contains(item) || !item.transform.IsChildOf(tray.transform))
        {
            Transform slot = FreeTraySlot(item);
            if (slot == null) return;
            item.transform.SetParent(slot, false);
            item.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PreservePropSize(item.transform);
            if (!carried.Contains(item)) carried.Add(item);
        }
        item.CarrierId = waiter.WaiterId;
        tray.SetActive(true);
    }

    public void ReleaseProjection(BistroBuilderWaiterServiceItemVisual item) { carried.Remove(item); }

    private Transform FreeTraySlot(BistroBuilderWaiterServiceItemVisual candidate = null)
    {
        Transform selected = null; float best = float.PositiveInfinity;
        foreach (Transform slot in traySlots)
        {
            if (slot.childCount > 0) continue;
            bool fits = true;
            foreach (var item in carried)
            {
                if (item == null || item == candidate) continue;
                Vector3 p = tray.transform.InverseTransformPoint(item.transform.position);
                float clearance = (candidate != null && candidate.IsDrink ? .0275f : .095f) + (item.IsDrink ? .0275f : .095f) + .008f;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(slot.localPosition.x, slot.localPosition.z)) < clearance) { fits = false; break; }
            }
            if (!fits) continue;
            // Use an accessible triangle: left/front, right/back, right/front. The far left/back
            // corner is outside this character's right-arm reach. Drinks start at right/front.
            bool rightSide = slot.localPosition.x >= .05f;
            bool front = slot.localPosition.z <= -.05f, back = slot.localPosition.z >= .05f;
            bool drink = candidate != null && candidate.IsDrink;
            float score = drink ? (rightSide && front ? 0f : rightSide && back ? 1f : rightSide ? 2f : 3f) :
                (!rightSide && front ? 0f : rightSide && back ? 1f : rightSide && front ? 2f : 3f);
            score += Mathf.Abs(slot.localPosition.x) * .01f + Mathf.Abs(slot.localPosition.z) * .001f;
            if (score < best) { selected = slot; best = score; }
        }
        return selected;
    }

    public void Configure(BistroBuilderWaiterServiceProfile source, Animator actor, Waiter owner)
    {
        profile = source; animator = actor; waiter = owner;
        if (animator == null || !animator.isHuman) return;
        // Pesos de piel corregidos (hombros/axilas/brazos) antes de que nada lea la malla.
        BistroBuilderSkinWeightOverride.Apply(animator.gameObject, "BistroBuilder/WaiterService/MeshyWaiter_SkinWeights");
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (leftHand == null || rightHand == null) return;
        if (tray == null)
        {
            tray = Instantiate(profile.trayPrefab, leftHand);
            tray.name = "ServiceTrayLeft";
            tray.transform.SetLocalPositionAndRotation(profile.trayLocalPosition, Quaternion.Euler(profile.trayLocalEuler));
            tray.SetActive(false);
            int capacity = Mathf.Max(1, waiter.FoodDeliveryCapacity);
            int columns = Mathf.CeilToInt(Mathf.Sqrt(capacity));
            int rows = Mathf.CeilToInt(capacity / (float)columns);
            var trayMesh = tray.GetComponentInChildren<MeshRenderer>();
            if (trayMesh != null)
                // Bandeja de servicio real: ~38 cm para 2x2 platos (antes 44 cm, parecia un tablero).
                trayMesh.transform.localScale = new Vector3(Mathf.Max(0.36f, columns * TraySlotSpacing + 0.02f), 0.018f, Mathf.Max(0.28f, rows * TraySlotSpacing + 0.02f));
            for (int i = 0; i < columns * rows; i++)
            {
                var slot = new GameObject("Load_" + i).transform;
                slot.SetParent(tray.transform, false);
                slot.localPosition = new Vector3((i % columns - (columns - 1) * 0.5f) * TraySlotSpacing, 0.014f, (i / columns - (rows - 1) * 0.5f) * TraySlotSpacing);
                traySlots.Add(slot);
            }
            for (int row = 0; row < rows - 1; row++)
            {
                var slot = new GameObject("GlassLoad_" + row).transform;
                slot.SetParent(tray.transform, false);
                slot.localPosition = new Vector3((columns - 1) * TraySlotSpacing * .5f, .014f, (row + .5f - (rows - 1) * .5f) * TraySlotSpacing);
                traySlots.Add(slot);
            }
            if (columns == 1 && rows == 1)
            {
                var slot = new GameObject("GlassLoad_0").transform; slot.SetParent(tray.transform, false);
                slot.localPosition = new Vector3(.10f, .014f, 0f); traySlots.Add(slot);
            }
        }
        if (tablet == null) tablet = Device(profile.tabletPrefab, "OrderTablet");
        if (terminal == null) terminal = Device(profile.terminalPrefab, "PaymentTerminal");
        rig = GetComponent<BistroBuilderCharacterRigAdapter>();
        if (rig == null) rig = gameObject.AddComponent<BistroBuilderCharacterRigAdapter>();
        handContact = new BistroBuilderWaiterHandContact();
        handContact.Configure(animator, profile);
    }

    private GameObject Device(GameObject prefab, string deviceName)
    {
        var device = Instantiate(prefab, leftHand);
        device.name = deviceName;
        device.transform.SetLocalPositionAndRotation(profile.tabletLocalPosition, Quaternion.Euler(profile.tabletLocalEuler));
        device.SetActive(false);
        return device;
    }

    public static bool TryResolveSurface(GameObject target, out Transform surface)
    {
        surface = null;
        if (target == null) return false;
        var descriptor = target.GetComponent<BistroBuilderAssetInteractionDescriptor>();
        if (descriptor != null)
            for (int i = 0; i < descriptor.Slots.Count; i++)
                if (descriptor.Slots[i].Family == BistroBuilderInteractionFamily.Transfer && descriptor.Slots[i].TransferTarget != null)
                { surface = descriptor.Slots[i].TransferTarget; return true; }
        var binding = target.GetComponent<BistroBuilderAnimationTargetBinding>();
        if (binding != null)
            for (int i = 0; i < binding.Slots.Count; i++)
                if (binding.Slots[i].Family == BistroBuilderInteractionFamily.Transfer && binding.Slots[i].RightHandTarget != null)
                { surface = binding.Slots[i].RightHandTarget; return true; }
        return false;
    }

    public void Prepare(BistroBuilderWaiterGesture gesture, GameObject target, RestaurantOrder order, string lineId)
    {
        currentItem = null; transferredToHand = false; contactConfirmed = false;
        activeGesture = gesture; gestureTime = 0f; gestureActive = true; destinationSlot = null;
        rig?.SetServiceContactOwnership(true);
        handContact?.BeginGesture();
        rig?.SetRightHandTarget(null, 0f);
        if (gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.CollectPayment)
        {
            if (tray != null) tray.SetActive(false);
            HideDevices();
            return;
        }
        HideDevices();
        if (tray != null && gesture != BistroBuilderWaiterGesture.TakeTray) tray.SetActive(true);
        if (gesture == BistroBuilderWaiterGesture.Pickup && order != null)
            currentItem = FindOrCreateItem(order, lineId, target);
        else if (gesture == BistroBuilderWaiterGesture.Serve)
            currentItem = FindItem(order, lineId);
        else if (gesture == BistroBuilderWaiterGesture.ClearTable)
        {
            var items = FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
            for (int i = 0; i < items.Length; i++)
                if (items[i].CarrierId == 0 && target != null && items[i].Table != null && items[i].Table.gameObject == target)
                { if (items[i].TableSupport != null && items[i].transform.IsChildOf(items[i].TableSupport)) { currentItem = items[i]; break; } }
        }
        else if (gesture == BistroBuilderWaiterGesture.Unload && carried.Count > 0) currentItem = carried[0];
        if (currentItem == null || rightHand == null) return;
        currentItem.InInteraction = true;
        originalItemParent = currentItem.transform.parent;
        originalItemPosition = currentItem.transform.localPosition;
        originalItemRotation = currentItem.transform.localRotation;
        sourcePoint = currentItem.transform.position;
        if (gesture == BistroBuilderWaiterGesture.Unload && TryGetServiceContact(gesture, target, order, lineId, out var dropPoint, out _))
            destinationPoint = dropPoint + Vector3.up * .006f;
        else if (gesture == BistroBuilderWaiterGesture.Serve && TryResolveSurface(target, out Transform tableSurface))
        {
            currentItem.TableSupport = tableSurface;
            destinationPoint = tableSurface.TransformPoint(TableOffset(currentItem));
        }
        else if (FreeTraySlot(currentItem) != null) { destinationSlot = FreeTraySlot(currentItem); destinationPoint = destinationSlot.position; }
        contactSurfaceHeight = Mathf.Min(sourcePoint.y, destinationPoint.y);
    }

    public bool TryGetServiceContact(BistroBuilderWaiterGesture gesture, GameObject target, RestaurantOrder order, string lineId, out Vector3 point, out Renderer furniture)
    {
        point = default; furniture = null;
        if (!TryResolveSurface(target, out var surface)) return false;
        furniture = target.GetComponent<Renderer>();
        // El mueble de referencia es el que sostiene fisicamente la superficie de transferencia.
        // Sin esto, en cocina se acababa usando GameSystems.GetComponentInChildren<Renderer>(),
        // es decir, una pared/suelo generado cualquiera, y el acercamiento final no encontraba
        // ningun punto valido junto al plato: la recogida fallaba siempre (18/11/2026).
        if (furniture == null) furniture = surface.GetComponentInParent<Renderer>();
        var kitchen = target.GetComponent<KitchenSystem>();
        if (furniture == null && kitchen != null && kitchen.PickupPoint != null) furniture = kitchen.PickupPoint.GetComponentInParent<Renderer>();
        if (furniture == null) furniture = target.GetComponentInChildren<Renderer>();
        point = surface.position;
        var item = gesture == BistroBuilderWaiterGesture.Pickup ? FindOrCreateItem(order, lineId, target) : FindItem(order, lineId);
        if (gesture == BistroBuilderWaiterGesture.ClearTable)
            foreach (var candidate in FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsSortMode.InstanceID))
                if (candidate.CarrierId == 0 && candidate.Table != null && candidate.Table.gameObject == target && candidate.TableSupport != null && candidate.transform.IsChildOf(candidate.TableSupport)) { item = candidate; break; }
        if (item != null)
        {
            if (gesture == BistroBuilderWaiterGesture.Serve) { item.TableSupport = surface; point = surface.TransformPoint(TableOffset(item)); }
            else point = item.transform.position;
        }
        else if (furniture != null)
        {
            Vector3 direction = transform.position - furniture.bounds.center; direction.y = 0f;
            if (direction.sqrMagnitude < .001f) direction = -transform.forward;
            direction.Normalize();
            point = SurfaceEdge(furniture.bounds, direction) - direction * .11f;
            point.y = surface.position.y;
        }
        return furniture != null;
    }

    public void UpdateGesture(BistroBuilderWaiterGesture gesture, float time)
    {
        gestureTime = time;
        if (gesture == BistroBuilderWaiterGesture.TakeTray) { if (tray != null) tray.SetActive(time > 0.24f); return; }
        if (gesture == BistroBuilderWaiterGesture.StowTray) { if (tray != null) tray.SetActive(time < 0.64f); return; }
        if (gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.PresentBill)
        {
            if (tablet != null) tablet.SetActive(time > 0.12f && time < 0.88f);
            if (gesture == BistroBuilderWaiterGesture.TakeOrder) UpdateIndexContact(tablet, time);
            return;
        }
        if (gesture == BistroBuilderWaiterGesture.CollectPayment)
        { if (terminal != null) terminal.SetActive(time > 0.12f && time < 0.88f); UpdateIndexContact(terminal, time); return; }
        // Hand/prop contacts are evaluated together in LateUpdate, after the native animation graph.
    }

    private void UpdateIndexContact(GameObject device, float time)
    {
        if (device == null || rightHand == null || rig == null) return;
        Transform screen = device.transform.Find("ScreenContact");
        if (screen == null) return;
        float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - 0.20f) / 0.12f)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - 0.72f) / 0.12f)));
        IndexContactWeight = weight;
        rig.SetLookTarget(device.transform, 0.22f * weight);
    }

    public void ConfirmContact(BistroBuilderWaiterGesture gesture, GameObject target, RestaurantOrder order, string lineId)
    {
        contactConfirmed = true;
        if (currentItem == null) return;
        if (gesture == BistroBuilderWaiterGesture.Unload)
        {
            if (TryResolveSurface(target, out var support)) currentItem.transform.SetParent(support, true);
            currentItem.transform.SetPositionAndRotation(destinationPoint, Quaternion.identity);
            PreservePropSize(currentItem.transform);
            currentItem.CarrierId = 0; carried.Remove(currentItem);
        }
        else if (gesture == BistroBuilderWaiterGesture.Serve)
        {
            if (currentItem.TableSupport != null)
            {
                currentItem.transform.SetParent(currentItem.TableSupport, false);
                currentItem.transform.localPosition = TableOffset(currentItem);
                currentItem.transform.localRotation = Quaternion.identity;
                PreservePropSize(currentItem.transform);
            }
            currentItem.CarrierId = 0;
            carried.Remove(currentItem);
        }
        else if (destinationSlot != null)
        {
            currentItem.transform.SetParent(destinationSlot, false);
            currentItem.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            PreservePropSize(currentItem.transform);
            currentItem.CarrierId = waiter.WaiterId;
            if (!carried.Contains(currentItem)) carried.Add(currentItem);
        }
        // Retain the contact through release; the arm withdraws during the remaining clip.
    }

    public void Finish(BistroBuilderWaiterGesture gesture)
    {
        if (currentItem != null && (gesture == BistroBuilderWaiterGesture.Pickup || gesture == BistroBuilderWaiterGesture.Serve))
            Debug.Log("[MANO] Camarero " + (waiter != null ? waiter.WaiterId.ToString() : name) + " " + gesture +
                ": el plato ha ido en la mano; la muneca se quedo como mucho a " + maxCarryReachError.ToString("0.00") +
                " m de su objetivo (" + (contactConfirmed ? "dejado en su sitio" : "sin confirmar") + ").", this);
        maxCarryReachError = 0f;
        if (currentItem != null) currentItem.InInteraction = false;
        HideDevices();
        rig?.SetRightHandTarget(null, 0f);
        if (!contactConfirmed) ReconcileCommittedItems();
        if (gesture == BistroBuilderWaiterGesture.Unload && contactConfirmed && currentItem != null) { currentItem.gameObject.SetActive(false); Destroy(currentItem.gameObject); }
        currentItem = null;
        gestureActive = false;
        rig?.SetServiceContactOwnership(false);
    }

    public void AbortContact()
    {
        if (currentItem != null) currentItem.InInteraction = false;
        currentItem = null; gestureActive = false;
        rig?.SetServiceContactOwnership(false);
        rig?.ClearInteractionTargetsImmediate();
    }

    public void HideDevices()
    {
        IndexContactWeight = 0f;
        if (tablet != null) tablet.SetActive(false);
        if (terminal != null) terminal.SetActive(false);
        rig?.SetLookTarget(null, 0f);
    }

    private void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if (handContact == null) return;
        if (gestureActive && currentItem != null)
        {
            float posture = BistroBuilderWaiterHandContact.Smooth(gestureTime / .24f) * (1f - BistroBuilderWaiterHandContact.Smooth((gestureTime - .72f) / .25f));
            rig.ApplyServiceStance(contactSurfaceHeight, posture);
            handContact.Anticipate(gestureTime);
        }
        var device = gestureActive && (activeGesture == BistroBuilderWaiterGesture.TakeOrder || activeGesture == BistroBuilderWaiterGesture.PresentBill) ? tablet :
            gestureActive && activeGesture == BistroBuilderWaiterGesture.CollectPayment ? terminal : null;
        var leftShape = device != null ? BistroBuilderWaiterHandContact.Shape.Device : HasTray ? BistroBuilderWaiterHandContact.Shape.Tray : BistroBuilderWaiterHandContact.Shape.Relaxed;
        bool pointing = gestureActive && device != null && activeGesture != BistroBuilderWaiterGesture.PresentBill;
        var rightShape = pointing ? BistroBuilderWaiterHandContact.Shape.Point : currentItem != null ?
            (currentItem.IsDrink ? BistroBuilderWaiterHandContact.Shape.Glass : BistroBuilderWaiterHandContact.Shape.Plate) : BistroBuilderWaiterHandContact.Shape.Relaxed;
        // Los dedos llegan abiertos y se cierran al tocar (0,24-0,32); se abren al soltar (0,62-0,70).
        // Antes se cerraban al empezar el gesto, con la mano aun lejos del plato.
        float grip = currentItem != null
            ? BistroBuilderWaiterHandContact.Smooth((gestureTime - .24f) / .08f) * (1f - BistroBuilderWaiterHandContact.Smooth((gestureTime - .62f) / .08f))
            : BistroBuilderWaiterHandContact.Smooth((gestureTime - .02f) / .12f) * (1f - BistroBuilderWaiterHandContact.Smooth((gestureTime - .66f) / .13f));
        handContact.Fingers(leftShape, rightShape, grip);
        if (device != null) handContact.SupportLeft(device.transform, true);
        else if (HasTray) ApplyTrayCarry();
        if (pointing)
        {
            handContact.Point(device.transform, gestureTime, rig);
            LastIndexContactError = handContact.IndexError;
        }
        if (device != null && device.activeSelf) handContact.CheckDevice(device.transform);
        if (!gestureActive || currentItem == null) { if (HasTray) handContact.CheckTray(tray.transform); return; }
        if (!transferredToHand && !contactConfirmed) sourcePoint = currentItem.transform.position;
        if (destinationSlot != null) destinationPoint = destinationSlot.position;
        else if (currentItem.TableSupport != null && activeGesture == BistroBuilderWaiterGesture.Serve)
            destinationPoint = currentItem.TableSupport.TransformPoint(TableOffset(currentItem));
        // Un unico arco continuo (Bezier con salida y llegada verticales) recorrido con perfil de
        // minimo tiron entre 0,30 y 0,62: despega en vertical, cruza sin pararse y se posa en
        // vertical. Antes eran 3 tramos rectos con parada en seco en el aire entre cada uno.
        // La altura de paso despeja lo mas alto que ya va en la bandeja (un vaso mide 14 cm).
        float clearance = .07f + TallestCarriedHeight();
        float cruiseY = Mathf.Max(sourcePoint.y, destinationPoint.y) + clearance;
        // Con ambos puntos de control a la misma altura, el vertice de la curva queda al 75 %.
        float controlY = Mathf.Max(sourcePoint.y, destinationPoint.y) + clearance / .75f;
        float carry = BistroBuilderWaiterHandContact.Smooth((gestureTime - .30f) / .32f);
        Vector3 path = BistroBuilderWaiterHandContact.Bezier(
            sourcePoint,
            new Vector3(sourcePoint.x, controlY, sourcePoint.z),
            new Vector3(destinationPoint.x, controlY, destinationPoint.z),
            destinationPoint,
            carry);
        if (contactConfirmed) path = currentItem.transform.position;
        UpdateGaze(carry);
        handContact.Transfer(currentItem.transform, currentItem.IsDrink, path, gestureTime, rig);
        if (!contactConfirmed && gestureTime >= .30f)
        {
            if (!transferredToHand) { currentItem.transform.SetParent(null, true); transferredToHand = true; grabRotation = currentItem.transform.rotation; }
            // El plato va pegado a la mano: si el brazo no llega al objetivo (camarero algo lejos, limite de
            // alcance), el plato se desplaza con el error real de la muneca en vez de volar por delante de ella.
            // Se agarra suavemente (0,30-0,36) y se suelta asentandolo en su destino exacto (0,56-0,64), de modo
            // que en el instante de contacto ya esta donde debe y no hay salto.
            Vector3 held = path;
            if (rightHand != null)
            {
                float hold = BistroBuilderWaiterHandContact.Smooth((gestureTime - .30f) / .06f) *
                    (1f - BistroBuilderWaiterHandContact.Smooth((gestureTime - .56f) / .08f));
                held = path + (rightHand.position - handContact.WristGoal) * hold;
                maxCarryReachError = Mathf.Max(maxCarryReachError, handContact.ReachError);
            }
            // El plato gira con suavidad hasta la orientacion de su destino (la bandeja va inclinada
            // con la mano): antes viajaba con rotacion de mundo fija y daba un salto al apoyarse.
            currentItem.transform.SetPositionAndRotation(held, Quaternion.Slerp(grabRotation, DestinationRotation(), carry));
        }
        if (HasTray) handContact.CheckTray(tray.transform);
        handContact.CheckItem(currentItem.transform, currentItem.IsDrink);
            }
        finally { BistroBuilderPerfProbe.End("Camareros: manos y platos", __perf); }
    }

    // Porte de bandeja al andar o estar de pie (fuera de los gestos, que llevan su propia animacion).
    // Con platos: antebrazo horizontal hacia delante, codo pegado al costado, bandeja plana a la
    // altura del pecho y algo hacia la izquierda, como un camarero real. Vacia: colgando de canto
    // junto al muslo, sujeta por el borde, con el brazo balanceandose al ritmo de la pierna contraria.
    // No hace falta animacion nueva: piernas y brazo derecho siguen la de andar; el brazo izquierdo
    // lo coloca la IK analitica en el mismo frame (sin retraso), y las transiciones duran ~0,4 s.
    private const float TraySlotSpacing = 0.18f;
    private float trayCarryWeight;
    private float trayLoadedBlend;
    private float trayWorkBlend;

    private void ApplyTrayCarry()
    {
        float dt = Time.deltaTime;
        // Al cargar o descargar (recoger, servir, retirar, descargar) la bandeja se aparta a la
        // izquierda, fuera de la encimera o la mesa donde trabaja la mano derecha: antes quedaba
        // justo encima del pase y el plato la atravesaba al subir. Solo coger o dejar la bandeja
        // (TakeTray/StowTray) se queda con la animacion del gesto.
        bool trayGesture = gestureActive && (activeGesture == BistroBuilderWaiterGesture.TakeTray || activeGesture == BistroBuilderWaiterGesture.StowTray);
        bool working = gestureActive && !trayGesture;
        trayCarryWeight = Mathf.MoveTowards(trayCarryWeight, trayGesture ? 0f : 1f, dt / .35f);
        trayLoadedBlend = Mathf.MoveTowards(trayLoadedBlend, CarriedCount > 0 || working ? 1f : 0f, dt / .45f);
        trayWorkBlend = Mathf.MoveTowards(trayWorkBlend, working ? 1f : 0f, dt / .30f);
        float carry = BistroBuilderWaiterHandContact.Smooth(trayCarryWeight);
        float loaded = BistroBuilderWaiterHandContact.Smooth(trayLoadedBlend);
        float work = BistroBuilderWaiterHandContact.Smooth(trayWorkBlend);

        Transform actor = animator != null ? animator.transform : transform;
        Transform shoulder = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
        Transform hips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        Transform leftFoot = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
        Quaternion animatedHand = leftHand != null ? leftHand.rotation : Quaternion.identity;

        if (carry > 0.001f && rig != null && shoulder != null && leftHand != null)
        {
            Vector3 up = Vector3.up;
            Vector3 forward = Vector3.ProjectOnPlane(actor.forward, up).normalized;
            Vector3 outward = -Vector3.ProjectOnPlane(actor.right, up).normalized;
            // Con platos: muneca bajo el pecho, antebrazo hacia delante (la bandeja queda 16 cm por
            // delante de la mano, ver SupportLeft).
            Vector3 loadedWrist = shoulder.position - up * .24f + forward * .24f + outward * .06f;
            // Vacia: mano junto al muslo; el balanceo sale del pie izquierdo real (brazo contrario).
            float swing = 0f;
            if (hips != null && leftFoot != null)
                swing = Mathf.Clamp(-Vector3.Dot(leftFoot.position - hips.position, forward) * .35f, -.10f, .10f);
            Vector3 emptyWrist = shoulder.position - up * .50f + outward * .07f + forward * (.03f + swing);
            // Trabajando: bandeja a la izquierda del cuerpo, algo mas baja y abierta hacia fuera;
            // su borde derecho queda a la altura del hombro izquierdo, lejos de la zona de trabajo.
            Vector3 workWrist = shoulder.position - up * .30f + forward * .10f + outward * .24f;
            Vector3 wrist = Vector3.Lerp(Vector3.Lerp(emptyWrist, loadedWrist, loaded), workWrist, work);
            // Codo hacia abajo, algo hacia fuera y atras, pegado al costado.
            Vector3 pole = -up * .8f + outward * .45f - forward * .25f;
            rig.ApplyServiceContact(false, wrist, leftHand.rotation, carry, pole);
        }

        // Bandeja plana sobre la palma (postura de "con platos").
        handContact.SupportLeft(tray.transform, false);

        // Hacia la postura vacia: mano con su giro natural y bandeja de canto colgando del borde.
        float hang = carry * (1f - loaded);
        if (hang > 0.001f && leftHand != null)
        {
            Vector3 forward = Vector3.ProjectOnPlane(actor.forward, Vector3.up).normalized;
            Vector3 outward = -Vector3.ProjectOnPlane(actor.right, Vector3.up).normalized;
            leftHand.rotation = Quaternion.Slerp(leftHand.rotation, animatedHand, hang);
            Vector3 hangPosition = leftHand.position - Vector3.up * .18f + outward * .035f;
            Quaternion hangRotation = Quaternion.LookRotation(forward, outward);
            tray.transform.SetPositionAndRotation(
                Vector3.Lerp(tray.transform.position, hangPosition, hang),
                Quaternion.Slerp(tray.transform.rotation, hangRotation, hang));
        }
    }

    private float TallestCarriedHeight()
    {
        float tallest = 0f;
        for (int i = 0; i < carried.Count; i++)
        {
            var item = carried[i];
            if (item == null || item == currentItem) continue;
            tallest = Mathf.Max(tallest, item.IsDrink ? .14f : .03f);
        }
        return tallest;
    }

    private Quaternion DestinationRotation()
    {
        if (destinationSlot != null) return destinationSlot.rotation;
        if (activeGesture == BistroBuilderWaiterGesture.Serve && currentItem != null && currentItem.TableSupport != null)
            return currentItem.TableSupport.rotation;
        return Quaternion.identity;
    }

    /// <summary>
    /// La mirada acompana a la mano: mira el plato al ir a cogerlo, lo sigue hasta su destino
    /// (bandeja o mesa) y se libera al soltarlo.
    /// </summary>
    private void UpdateGaze(float carry)
    {
        if (rig == null || currentItem == null) return;
        if (gazeTarget == null)
        {
            gazeTarget = new GameObject("BB_ServiceGaze").transform;
            gazeTarget.SetParent(transform, false);
        }
        Vector3 focus = contactConfirmed ? destinationPoint : Vector3.Lerp(sourcePoint, destinationPoint, carry);
        gazeTarget.position = focus;
        float weight = BistroBuilderWaiterHandContact.Smooth(gestureTime / .14f) *
            (1f - BistroBuilderWaiterHandContact.Smooth((gestureTime - .66f) / .14f));
        rig.SetLookTarget(gazeTarget, .55f * weight);
    }

    public void ReconcileCommittedItems()
    {
        if (currentItem == null) return;
        currentItem.InInteraction = false;
        var interaction = FindFirstObjectByType<BistroBuilderInteractionService>();
        if (interaction != null)
            foreach (var grant in interaction.GetActiveGrantSnapshot())
                if (grant.kind == BistroBuilderInteractionGrantKind.Custody && grant.resourceId == BistroBuilderDishCustodyCoordinator.DirtyDishResourcePrefix + currentItem.LineId)
                {
                    if (grant.holderId == "waiter:" + waiter.WaiterId) { AttachRecovered(currentItem); return; }
                    if (grant.holderId.StartsWith("dirty-return:", System.StringComparison.Ordinal))
                    { carried.Remove(currentItem); currentItem.gameObject.SetActive(false); Destroy(currentItem.gameObject); return; }
                }
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        if (canonical == null || !canonical.TryGetOrderAndLineSnapshot(currentItem.CanonicalOrderId, currentItem.LineId, out _, out var line))
        {
            if (!contactConfirmed && originalItemParent != null)
            {
                currentItem.transform.SetParent(originalItemParent, false);
                currentItem.transform.SetLocalPositionAndRotation(originalItemPosition, originalItemRotation);
                PreservePropSize(currentItem.transform);
            }
            return;
        }
        if (line.State == BistroBuilderCanonicalOrderLineState.InTransit && traySlots.Count > 0)
        {
            AttachRecovered(currentItem);
        }
        else
        {
            Transform support = line.State == BistroBuilderCanonicalOrderLineState.Served || line.State == BistroBuilderCanonicalOrderLineState.Consumed ? currentItem.TableSupport : currentItem.Source;
            if (support != null) { currentItem.transform.SetParent(support, false); currentItem.transform.localPosition = Vector3.zero; PreservePropSize(currentItem.transform); }
            currentItem.CarrierId = 0;
            carried.Remove(currentItem);
        }
        rig?.ClearInteractionTargets();
    }

    public int CountTableItems(RestaurantTable table)
    {
        int count = 0;
        foreach (var item in FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (item.Table == table && item.CarrierId == 0 && item.TableSupport != null && item.transform.IsChildOf(item.TableSupport)) count++;
        return count;
    }

    public void Unload(Transform surface)
    {
        for (int i = carried.Count - 1; i >= 0; i--)
        {
            if (carried[i] == null) continue;
            carried[i].CarrierId = 0;
            if (surface != null)
            {
                carried[i].transform.SetParent(surface, false);
                carried[i].transform.localPosition = new Vector3(i * 0.13f, 0.005f, 0f);
                // Dirty crockery is a visual projection and is returned to the prop pool after discharge.
            }
            carried[i].gameObject.SetActive(false);
            Destroy(carried[i].gameObject);
        }
        carried.Clear();
        if (tray != null) tray.SetActive(false);
    }

    public static Vector3 TableOffset(BistroBuilderWaiterServiceItemVisual item)
    {
        // Use the table's actual seating slots and the line's consumer, not a second seating configuration.
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var seating = item.Table != null ? item.Table.GetComponent<RestaurantTableSeatingConfiguration>() : null;
        if (seating != null && item.TableSupport != null && canonical != null && canonical.TryGetOrderAndLineSnapshot(item.CanonicalOrderId, item.LineId, out var order, out var line))
        {
            var consumers = new List<string>();
            foreach (var candidate in order.Lines) if (!consumers.Contains(candidate.PrimaryCustomerId)) consumers.Add(candidate.PrimaryCustomerId);
            int index = Mathf.Max(0, consumers.IndexOf(line.PrimaryCustomerId));
            var slots = new List<RestaurantTableSeatSlot>();
            seating.WriteCurrentSlots(slots);
            if (slots.Count > 0)
            {
                var renderer = item.Table.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Vector3 direction = slots[index % slots.Count].AssociationPosition - renderer.bounds.center; direction.y = 0f;
                    if (direction.sqrMagnitude > .001f)
                    {
                        direction.Normalize();
                        Vector3 point = SurfaceEdge(renderer.bounds, direction) - direction * .11f;
                        if (item.IsDrink) point += Vector3.Cross(direction, Vector3.up) * .13f;
                        point.x = Mathf.Clamp(point.x, renderer.bounds.min.x + .04f, renderer.bounds.max.x - .04f);
                        point.z = Mathf.Clamp(point.z, renderer.bounds.min.z + .04f, renderer.bounds.max.z - .04f);
                        point.y = item.TableSupport.position.y + .006f;
                        return item.TableSupport.InverseTransformPoint(point);
                    }
                }
                Vector3 local = item.TableSupport.InverseTransformPoint(slots[index % slots.Count].AssociationPosition);
                local.x *= 0.45f; local.z *= 0.45f;
                local.y = 0.01f / Mathf.Max(0.001f, Mathf.Abs(item.TableSupport.lossyScale.y));
                if (item.IsDrink) local += item.TableSupport.InverseTransformVector(item.TableSupport.right * 0.12f);
                return local;
            }
        }
        Vector3 offset = new Vector3(item.IsDrink ? 0.12f : -0.06f, 0.01f, item.IsDrink ? 0.12f : 0f);
        if (item.Table != null && item.TableSupport != null && item.Order != null && item.Order.AssignedWaiter != null)
        {
            var renderer = item.Table.GetComponent<Renderer>();
            if (renderer != null)
            {
                Vector3 direction = item.Order.AssignedWaiter.transform.position - renderer.bounds.center; direction.y = 0f; direction.Normalize();
                Vector3 point = SurfaceEdge(renderer.bounds, direction) - direction * .11f;
                if (item.IsDrink) point += Vector3.Cross(direction, Vector3.up) * .13f;
                point.y = item.TableSupport.position.y + .006f;
                return item.TableSupport.InverseTransformPoint(point);
            }
        }
        return item.TableSupport != null ? item.TableSupport.InverseTransformVector(item.TableSupport.rotation * offset) : offset;
    }

    private static Vector3 SurfaceEdge(Bounds bounds, Vector3 direction)
    {
        float x = Mathf.Abs(direction.x) > .0001f ? bounds.extents.x / Mathf.Abs(direction.x) : float.PositiveInfinity;
        float z = Mathf.Abs(direction.z) > .0001f ? bounds.extents.z / Mathf.Abs(direction.z) : float.PositiveInfinity;
        return bounds.center + direction * Mathf.Min(x, z);
    }

    public static void PreservePropSize(Transform prop)
    {
        Vector3 scale = prop.parent != null ? prop.parent.lossyScale : Vector3.one;
        prop.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(scale.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
    }

    private BistroBuilderWaiterServiceItemVisual FindOrCreateItem(RestaurantOrder order, string lineId, GameObject source)
    {
        var existing = FindItem(order, lineId);
        if (existing != null) return existing;
        bool drink = false;
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        if (canonical != null && catalog != null && canonical.TryGetOrderAndLineSnapshot(order.CanonicalOrderId, lineId, out _, out var line) && catalog.TryGetDefinition(line.DishId, out var dish))
            drink = dish.Category == BistroBuilderDishCategory.Beverage;
        if (!TryResolveSurface(source, out Transform support)) return null;
        GameObject visual = Instantiate(drink ? profile.drinkPrefab : profile.platePrefab, support);
        PreservePropSize(visual.transform);
        var item = visual.AddComponent<BistroBuilderWaiterServiceItemVisual>();
        item.CanonicalOrderId = order.CanonicalOrderId; item.LineId = lineId ?? string.Empty; item.Order = order;
        item.Table = order.Table; item.BarSpot = order.BarSpot; item.Source = support; item.IsDrink = drink;
        item.name = "ServiceItem_" + order.OrderId + "_" + lineId;
        return item;
    }

    private static BistroBuilderWaiterServiceItemVisual FindItem(RestaurantOrder order, string lineId)
    {
        if (order == null) return null;
        foreach (var item in FindObjectsByType<BistroBuilderWaiterServiceItemVisual>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (item.CanonicalOrderId == order.CanonicalOrderId && item.LineId == lineId) return item;
        return null;
    }
}
