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
    // (17/12) Paño de limpiar mesa (gesto LimpiarMesa): va apoyado en la mesa bajo la palma derecha.
    private GameObject cloth;
    private GameObject menu, bill, jug, bottle;
    private BistroBuilderWaiterGrips.Grip plateGrip;
    private GameObject authoredProp, gestureTarget;
    private bool leftOnTable;
    private readonly List<BistroBuilderWaiterServiceItemVisual> pouring = new List<BistroBuilderWaiterServiceItemVisual>();
    private const float ClothLength = 0.20f, ClothThickness = 0.031f;
    private BistroBuilderWaiterServiceItemVisual currentItem;
    private readonly List<Transform> traySlots = new List<Transform>();
    private readonly List<BistroBuilderWaiterServiceItemVisual> carried = new List<BistroBuilderWaiterServiceItemVisual>();
    private BistroBuilderCharacterRigAdapter rig;
    private Vector3 sourcePoint;
    private Vector3 destinationPoint;
    private bool transferredToHand;
    private bool contactConfirmed;
    // Tronco, brazos, manos y objetos: un único sistema (ver BistroBuilderWaiterChoreography).
    private BistroBuilderWaiterBody body;
    private BistroBuilderWaiterChoreography play;
    private readonly BistroBuilderWaiterChoreography.Scene scene = new BistroBuilderWaiterChoreography.Scene();
    private bool approaching;
    public BistroBuilderWaiterBody Body => body;
    private BistroBuilderWaiterGesture activeGesture;
    private float gestureTime;
    private bool gestureActive;
    private Transform destinationSlot, traySlot;
    private Transform originalItemParent;
    private Vector3 originalItemPosition;
    private Quaternion originalItemRotation;
    private float maxCarryReachError;
    // Medidas que leían las pruebas antiguas de contacto por piel; el sistema nuevo coloca el objeto desde la propia mano.
    public float TabletPenetration => 0f;
    public float TrayPenetration => 0f;
    public float ItemPenetration => 0f;
    public int HandSurfaceSamples => 0;
    public bool HasVisualContact => gestureActive;
    public float GestureProgress => gestureTime;
    /// <summary>Cuánto está trabajando el brazo (0-1): marca cómo acompañan la cadera, el tronco y el hombro.</summary>
    public float Reach => play != null ? play.Reach : 0f;
    public BistroBuilderWaiterGesture Gesture => activeGesture;
    public string ContactDiagnostic => string.Empty;
    public float ContactReachError => play != null ? play.ReachError : 0f;
    public Vector3 ContactWristGoal => play != null ? play.RightWrist : Vector3.zero;
    public float GripSurfaceGap => 0f;
    public float LastIndexContactError => 0f;
    public float IndexContactWeight { get; private set; }

    public bool HasTray => tray != null && tray.activeSelf;
    /// <summary>La bandeja vacía va bajo el brazo izquierdo: se puede trabajar con la mano derecha sin guardarla.</summary>
    public bool TrayUnderArm => HasTray && CarriedCount == 0 && play != null && play.TrayRaised < .5f;
    /// <summary>Ha servido la bebida con la bandeja bajo el brazo: ya no hace falta ir a dejarla, se la queda para la siguiente ronda.</summary>
    public bool KeepsTray { get; private set; }
    public static bool WorksWithTray(BistroBuilderWaiterGesture gesture) => gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine;
    private BistroBuilderSoftProp softTray; private bool trayKept;
    public int CarriedCount { get { carried.RemoveAll(item => item == null); return carried.Count; } }
    public Transform Tray => tray != null ? tray.transform : null;
    public bool TabletVisible => tablet != null && tablet.activeSelf;
    public Transform Tablet => tablet != null ? tablet.transform : null;
    public BistroBuilderWaiterServiceItemVisual CurrentItem => currentItem;
    /// <summary>Carta, cuenta, tableta, datáfono, jarra, botella o paño que tiene ahora en la mano.</summary>
    public Transform ShownProp => authoredProp != null && authoredProp.activeSelf ? authoredProp.transform : null;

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
                float clearance = (candidate != null ? candidate.Radius : BistroBuilderWaiterServiceItemVisual.PlateRadius) + item.Radius + .005f;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(slot.localPosition.x, slot.localPosition.z)) < clearance) { fits = false; break; }
            }
            if (!fits) continue;
            // Use an accessible triangle: left/front, right/back, right/front. The far left/back
            // corner is outside this character's right-arm reach. Drinks start at right/front.
            bool rightSide = slot.localPosition.x >= .05f;
            bool front = slot.localPosition.z <= -.05f, back = slot.localPosition.z >= .05f;
            float score = !rightSide && front ? 0f : back ? 1f : rightSide && front ? 2f : 3f;   // el de la mano derecha, el último: nunca se pasa el brazo por encima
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
            // Cuelga del camarero, no de la mano: la animación de base recoloca la mano cada fotograma antes de que el gesto la ponga en su sitio.
            tray = Instantiate(profile.trayPrefab, transform);
            tray.name = "ServiceTrayLeft";
            tray.transform.SetLocalPositionAndRotation(profile.trayLocalPosition, Quaternion.Euler(profile.trayLocalEuler));
            PreservePropSize(tray.transform);
            tray.SetActive(false); softTray = new BistroBuilderSoftProp(tray);
            // La bandeja con gestos está compuesta y probada para los platos del prefab; no adopta los cuatro por viaje.
            waiter.KeepAuthoredDeliveryCapacity();
            int capacity = Mathf.Max(1, waiter.FoodDeliveryCapacity);
            // Platos reales de Ø27 cm: van en corona, con los pies (Ø8 cm) sobre la bandeja y las alas asomando por fuera,
            // como se llevan de verdad. La bandeja crece lo justo para que apoyen todos (3 platos: Ø45 cm).
            float ring = capacity == 1 ? 0f : capacity == 2 ? .141f : .1405f / Mathf.Sin(Mathf.PI / capacity);
            Transform body = tray.transform.Find("TrayBody"), model = tray.transform.Find("Model");
            float surface = .009f;
            if (body != null && model != null)
            {
                float factor = Mathf.Max(1f, (ring + .055f) / .172f);
                body.localScale *= factor;
                model.localScale *= factor;
                model.localPosition *= factor;
                surface = body.localScale.y * .5f;
            }
            for (int i = 0; i < capacity; i++)
            {
                // El primero a la derecha y cerca (bebidas), los demás alrededor: ninguno al fondo a la izquierda.
                float angle = (capacity == 2 ? 0f : -30f) * Mathf.Deg2Rad + i * 2f * Mathf.PI / capacity;
                var slot = new GameObject("Load_" + i).transform;
                slot.SetParent(tray.transform, false);
                slot.localPosition = new Vector3(Mathf.Cos(angle) * ring, surface + .001f, Mathf.Sin(angle) * ring);
                traySlots.Add(slot);
            }
        }
        if (tablet == null) { tablet = Device(profile.tabletPrefab, "OrderTablet"); DressTablet(tablet); }
        if (terminal == null) terminal = Device(profile.terminalPrefab, "PaymentTerminal");
        if (menu == null && profile.menuPrefab != null) menu = Device(profile.menuPrefab, "Menu");
        if (bill == null && profile.billPrefab != null) bill = Device(profile.billPrefab, "BillFolder");
        if (jug == null && profile.jugPrefab != null) jug = Device(profile.jugPrefab, "WaterJug");
        if (bottle == null && profile.bottlePrefab != null) bottle = Device(profile.bottlePrefab, "WineBottle");
        plateGrip = BistroBuilderWaiterGrips.Find(animator, "Plate");
        if (cloth == null) cloth = CreateCloth();
        rig = GetComponent<BistroBuilderCharacterRigAdapter>();
        if (rig == null) rig = gameObject.AddComponent<BistroBuilderCharacterRigAdapter>();
        if (body == null) { body = new BistroBuilderWaiterBody(animator, profile); play = new BistroBuilderWaiterChoreography(body); }
    }

    /// <summary>A dónde mira el camarero en cada momento del gesto: al cliente y a lo que tiene entre manos.</summary>
    public bool TryGetAttention(out Vector3 point)
    {
        point = default;
        if (!gestureActive || activeGesture == BistroBuilderWaiterGesture.TakeTray || activeGesture == BistroBuilderWaiterGesture.StowTray) return false;
        if (activeGesture == BistroBuilderWaiterGesture.ClearTable) { if (cloth == null) return false; point = cloth.transform.position; return true; }
        if (currentItem != null)
        {
            // Mira lo que va a coger, lo sigue y suelta la mirada cuando ya está en su sitio.
            if (gestureTime > .74f) return false;
            point = gestureTime > .40f ? destinationPoint : currentItem.transform.position; return true;
        }
        if (pouring.Count > 0 && pouring[0] != null) { point = pouring[0].transform.position; return true; }
        bool object_ = activeGesture == BistroBuilderWaiterGesture.TakeOrder ? gestureTime > .34f && gestureTime < .72f :
            activeGesture == BistroBuilderWaiterGesture.CollectPayment ? gestureTime > .20f && gestureTime < .48f : gestureTime < .44f;
        if (object_ && authoredProp != null) { point = leftOnTable ? scene.spot : authoredProp.transform.position; return true; }
        return TryGetDiner(out point);
    }

    private bool TryGetDiner(out Vector3 point)
    {
        point = default;
        var seating = gestureTarget != null ? gestureTarget.GetComponent<RestaurantTableSeatingConfiguration>() : null;
        if (seating == null) return false;
        dinerSlots.Clear(); seating.WriteCurrentSlots(dinerSlots);
        float best = float.PositiveInfinity;
        foreach (var slot in dinerSlots)
        {
            Vector3 toSeat = slot.AssociationPosition - transform.position; toSeat.y = 0f;
            float cost = toSeat.magnitude + (Vector3.Dot(toSeat.normalized, transform.forward) < .2f ? 2f : 0f);
            if (cost < best) { best = cost; point = slot.AssociationPosition; point.y = transform.position.y; }
        }
        if (animator != null) point.y = animator.transform.position.y + 1.15f;
        return best < 10f;
    }
    private readonly List<RestaurantTableSeatSlot> dinerSlots = new List<RestaurantTableSeatSlot>();

    private void PrepareAuthored(BistroBuilderWaiterGesture gesture, GameObject target)
    {
        authoredProp = null; gestureTarget = target; leftOnTable = false;
        pouring.Clear(); scene.hasGlass = false; scene.obstacles.Clear();
        authoredProp = gesture == BistroBuilderWaiterGesture.TakeOrder ? tablet : gesture == BistroBuilderWaiterGesture.CollectPayment ? terminal :
            gesture == BistroBuilderWaiterGesture.PresentBill ? bill : gesture == BistroBuilderWaiterGesture.DeliverMenu ? menu :
            gesture == BistroBuilderWaiterGesture.PourWater ? jug : gesture == BistroBuilderWaiterGesture.PourWine ? bottle :
            gesture == BistroBuilderWaiterGesture.ClearTable ? cloth : null;
        if (authoredProp == null) return;
        scene.hasDiner = TryGetDiner(out scene.diner);
        if (gesture == BistroBuilderWaiterGesture.TakeOrder || gesture == BistroBuilderWaiterGesture.CollectPayment) return;
        scene.surfaceY = TryResolveSurface(target, out Transform surface) ? surface.position.y : animator.transform.position.y + .75f;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
        TryGetServiceContact(gesture, target, null, null, out _, out Renderer furniture);
        Vector3 edge = transform.position + forward * .40f; float width = .8f, depth = .6f;
        if (furniture != null)
        {
            Bounds b = furniture.bounds; Vector3 origin = transform.position; origin.y = b.center.y;
            if (b.IntersectRay(new Ray(origin, forward), out float hit)) edge = origin + forward * hit;
            width = Mathf.Abs(right.x) * b.size.x + Mathf.Abs(right.z) * b.size.z; depth = Mathf.Abs(forward.x) * b.size.x + Mathf.Abs(forward.z) * b.size.z;
        }
        edge.y = scene.surfaceY;
        if (gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine)
        {
            foreach (var glass in BistroBuilderTableItemsFade.ItemsOn(target != null ? target.GetComponent<RestaurantTable>() : null))
                if (glass.NeedsPour && IsPouredBy(glass, gesture)) pouring.Add(glass);
            pouring.Sort((a, c) => Vector3.Distance(transform.position, a.transform.position).CompareTo(Vector3.Distance(transform.position, c.transform.position)));
            if (pouring.Count > 0) { scene.hasGlass = true; scene.glass = pouring[0].transform.position; scene.glassHeight = pouring[0].Height; }
            else { scene.glass = edge + forward * .15f; scene.glassHeight = .12f; }
            return;
        }
        if (gesture == BistroBuilderWaiterGesture.ClearTable)
        {
            scene.wipeEdge = edge; scene.wipeForward = forward; scene.wipeRight = right; scene.wipeWidth = width; scene.wipeDepth = depth;
            foreach (var item in BistroBuilderTableItemsFade.ItemsOn(target != null ? target.GetComponent<RestaurantTable>() : null))
                scene.obstacles.Add(new Vector4(item.transform.position.x, item.transform.position.z, item.Radius, 1f));
            return;
        }
        // Carta y cuenta: el hueco libre se elige antes de moverse y la mano lo deja justo ahí.
        foreach (var item in BistroBuilderTableItemsFade.ItemsOn(target != null ? target.GetComponent<RestaurantTable>() : null)) scene.obstacles.Add(new Vector4(item.transform.position.x, item.transform.position.z, item.Radius, 1f));
        bool isMenu = gesture == BistroBuilderWaiterGesture.DeliverMenu; Vector3 square = Mathf.Abs(forward.x) > Mathf.Abs(forward.z) ? new Vector3(Mathf.Sign(forward.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(forward.z));
        float halfWide = isMenu ? .21f : .12f, halfDeep = isMenu ? .146f : .081f;
        Vector3 half = Mathf.Abs(square.x) > .5f ? new Vector3(halfDeep, .01f, halfWide) : new Vector3(halfWide, .01f, halfDeep);
        Vector3 wantedSpot = edge + forward * (halfDeep + .035f) + right * .10f;
        scene.spot = furniture != null && target != null ? BistroBuilderTableServiceProp.FreeSpot(target.GetComponent<RestaurantTable>(), wantedSpot, half, furniture.bounds) : wantedSpot;
        scene.spot.y = scene.surfaceY + .001f; scene.spotRotation = Quaternion.LookRotation(square, Vector3.up);
    }

    /// <summary>Echa a andar hacia la mesa con el objeto del gesto ya en la mano (no aparece de golpe al llegar).</summary>
    public void BeginApproach(BistroBuilderWaiterGesture gesture)
    {
        if (gestureActive || play == null || (HasTray && !(WorksWithTray(gesture) && CarriedCount == 0))) return;
        GameObject prop = gesture == BistroBuilderWaiterGesture.PresentBill ? bill : gesture == BistroBuilderWaiterGesture.DeliverMenu ? menu : gesture == BistroBuilderWaiterGesture.PourWater ? jug :
            gesture == BistroBuilderWaiterGesture.PourWine ? bottle : gesture == BistroBuilderWaiterGesture.ClearTable ? cloth : null;
        if (prop == null) return;
        HideDevices(); play.ForgetProp(); activeGesture = gesture; authoredProp = prop; approaching = true;
    }
    public void EndApproach() { if (approaching && !gestureActive) { HideDevices(); authoredProp = null; } approaching = false; }

    public bool HasGlassToPour(GameObject table, BistroBuilderWaiterGesture gesture) => NearestGlassToPour(table, gesture) != null;

    private static bool IsPouredBy(BistroBuilderWaiterServiceItemVisual glass, BistroBuilderWaiterGesture gesture) =>
        glass.DrinkKind == (gesture == BistroBuilderWaiterGesture.PourWine ? BistroBuilderDrinkVisualKind.Wine : BistroBuilderDrinkVisualKind.Water);

    private BistroBuilderWaiterServiceItemVisual NearestGlassToPour(GameObject target, BistroBuilderWaiterGesture gesture)
    {
        BistroBuilderWaiterServiceItemVisual nearest = null; float best = float.PositiveInfinity;
        foreach (var glass in BistroBuilderTableItemsFade.ItemsOn(target != null ? target.GetComponent<RestaurantTable>() : null))
        {
            if (!glass.NeedsPour || !IsPouredBy(glass, gesture)) continue;
            float distance = Vector3.Distance(transform.position, glass.transform.position);
            if (distance < best) { best = distance; nearest = glass; }
        }
        return nearest;
    }

    private void LeaveOnTable(BistroBuilderWaiterGesture gesture, GameObject target)
    {
        var table = target != null ? target.GetComponent<RestaurantTable>() : null;
        if (table == null || !TryResolveSurface(target, out Transform surface)) return;
        var copy = Instantiate(authoredProp, authoredProp.transform.position, authoredProp.transform.rotation);
        copy.name = gesture == BistroBuilderWaiterGesture.PresentBill ? "TableBill" : "TableMenu";
        copy.transform.localScale = Vector3.one;
        copy.SetActive(true);
        leftOnTable = true;
        authoredProp.SetActive(false);
        TryGetServiceContact(gesture, target, null, null, out _, out Renderer furniture);
        copy.AddComponent<BistroBuilderTableServiceProp>().Settle(table, furniture, surface.position.y, gesture == BistroBuilderWaiterGesture.PresentBill, scene.spot);
    }

    private GameObject Device(GameObject prefab, string deviceName)
    {
        var device = Instantiate(prefab, transform);
        device.name = deviceName;
        device.transform.SetLocalPositionAndRotation(profile.tabletLocalPosition, Quaternion.Euler(profile.tabletLocalEuler));
        PreservePropSize(device.transform);
        device.SetActive(false);
        return device;
    }

    /// <summary>La tableta es un modelo de 6 mm con la pantalla en negro: de lejos no se ve. Se le pone una funda de goma y una comanda en pantalla.</summary>
    public static void DressTablet(GameObject device)
    {
        MeshFilter source = null; foreach (var f in device.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && (source == null || f.sharedMesh.vertexCount > source.sharedMesh.vertexCount)) source = f;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit"); if (source == null || lit == null) return;
        const float half = BistroBuilderWaiterChoreography.TabletHalf;
        var rubber = new Material(lit); rubber.SetColor("_BaseColor", new Color(.05f, .40f, .62f)); rubber.SetFloat("_Smoothness", .22f);
        var cover = new GameObject("Case"); cover.transform.SetParent(device.transform, false);
        cover.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh; cover.AddComponent<MeshRenderer>().sharedMaterial = rubber;
        Bounds b = source.sharedMesh.bounds; cover.transform.localScale = new Vector3(.142f / b.size.x, (half * 2f - .001f) / b.size.y, .206f / b.size.z);
        cover.transform.localPosition = new Vector3(0f, -.0005f, 0f) - Vector3.Scale(b.center, cover.transform.localScale);
        var glass = new Material(lit); glass.SetTexture("_BaseMap", OrderScreen()); glass.SetColor("_BaseColor", Color.white); glass.SetFloat("_Smoothness", .35f);
        var quad = new Mesh { name = "OrderScreen" }; const float x = .062f, z = .093f;
        quad.vertices = new[] { new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z) }; quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        quad.triangles = new[] { 0, 1, 2, 0, 2, 3 }; quad.RecalculateNormals(); quad.RecalculateBounds();
        var screen = new GameObject("OrderScreen"); screen.transform.SetParent(device.transform, false); screen.transform.localPosition = new Vector3(0f, half + .0004f, 0f);
        screen.AddComponent<MeshFilter>().sharedMesh = quad; var shown = screen.AddComponent<MeshRenderer>(); shown.sharedMaterial = glass; shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    private static Texture2D orderScreen;
    /// <summary>Comanda sencilla: cabecera de la mesa, líneas con su cantidad y botón de enviar.</summary>
    private static Texture2D OrderScreen()
    {
        if (orderScreen != null) return orderScreen;
        const int w = 128, h = 256; var t = new Texture2D(w, h, TextureFormat.RGB24, true) { name = "OrderScreen", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var p = new Color32[w * h]; Color32 paper = new Color32(246, 242, 232, 255), ink = new Color32(70, 66, 60, 255), soft = new Color32(196, 188, 172, 255), head = new Color32(30, 92, 84, 255), go = new Color32(222, 128, 46, 255), white = new Color32(255, 255, 255, 255);
        void Fill(int x0, int y0, int x1, int y1, Color32 c) { for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) p[y * w + x] = c; }
        Fill(0, 0, w, h, paper); Fill(0, h - 40, w, h, head); Fill(12, h - 26, 66, h - 15, white); Fill(98, h - 28, 116, h - 12, go);
        int[] length = { 62, 48, 70, 40, 56 };
        for (int i = 0; i < 5; i++) { int y = h - 68 - i * 27; Fill(12, y, 26, y + 13, i < 3 ? head : soft); Fill(34, y + 3, 34 + length[i], y + 10, i < 3 ? ink : soft); Fill(12, y - 8, 116, y - 7, soft); }
        Fill(12, 12, 116, 40, go); Fill(42, 22, 86, 30, white);
        t.SetPixels32(p); t.Apply(true, true); return orderScreen = t;
    }

    /// <summary>Paño doblado (modelo de Meshy en Resources; si falta, una caja de 20 x 3 x 15 cm del mismo color).</summary>
    private GameObject CreateCloth()
    {
        GameObject prefab = Resources.Load<GameObject>("BistroBuilder/WaiterService/WaiterCleaningCloth");
        GameObject go;
        if (prefab != null) go = Instantiate(prefab);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.localScale = new Vector3(ClothLength, ClothThickness, 0.154f);
        }
        go.name = "CleaningCloth";
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit != null)
        {
            var mat = new Material(lit);
            Texture2D tex = Resources.Load<Texture2D>("BistroBuilder/WaiterService/WaiterCleaningCloth_color");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tex != null ? UnityEngine.Color.white : new Color(0.914f, 0.894f, 0.839f));
            mat.SetFloat("_Smoothness", 0.15f);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var arr = r.sharedMaterials; for (int i = 0; i < arr.Length; i++) arr[i] = mat; r.sharedMaterials = arr; }
        }
        if (prefab != null)
        {
            // El modelo de Meshy viene a otra escala y con giro de importación: va dentro de un contenedor, tumbado
            // (lado fino en vertical, lado largo a lo ancho del camarero), centrado y con 20 cm de largo.
            var holder = new GameObject("CleaningCloth");
            go.name = "Mesh";
            go.transform.position = Vector3.zero;
            go.transform.SetParent(holder.transform, true);
            Bounds b = RendererBounds(go);
            if (b.size.z < b.size.y && b.size.z <= b.size.x) go.transform.Rotate(Vector3.right, 90f, Space.World);
            else if (b.size.x < b.size.y && b.size.x < b.size.z) go.transform.Rotate(Vector3.forward, 90f, Space.World);
            b = RendererBounds(go);
            if (b.size.z > b.size.x) go.transform.Rotate(Vector3.up, 90f, Space.World);
            b = RendererBounds(go);
            if (b.size.x > 1e-4f) go.transform.localScale *= ClothLength / b.size.x;
            b = RendererBounds(go);
            go.transform.position -= b.center;
            Debug.Log("[MESA] Paño: " + b.size.ToString("0.000") + " m (ancho, alto, fondo).", this);
            go = holder;
        }
        go.transform.SetParent(transform, true);
        go.SetActive(false);
        return go;
    }

    private static Bounds RendererBounds(GameObject root)
    {
        var rs = root.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return default;
        Bounds b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    /// <summary>El tablero de una mesa: en las mesas reales el objeto de la mesa no tiene dibujo propio, lo tiene el mueble que cuelga de él.</summary>
    public static Renderer TableTop(RestaurantTable table)
    {
        if (table == null) return null;
        var r = table.GetComponent<Renderer>();
        if (r == null && TryResolveSurface(table.gameObject, out Transform surface)) r = surface.GetComponentInParent<Renderer>();
        return r != null ? r : table.GetComponentInChildren<Renderer>();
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
        scene.chained = !approaching; if (!approaching) play?.ForgetProp(); approaching = false;
        PrepareAuthored(gesture, target);
        rig?.SetServiceContactOwnership(true);
        rig?.SetRightHandTarget(null, 0f);
        if (authoredProp != null)
        {
            if (WorksWithTray(gesture) && HasTray) KeepsTray = true;
            else if (tray != null) tray.SetActive(false);
            var shown = authoredProp; bool visible = shown.activeSelf; HideDevices(); shown.SetActive(visible);
            return;
        }
        HideDevices();
        trayKept = gesture == BistroBuilderWaiterGesture.TakeTray && HasTray; KeepsTray = false;
        if (tray != null && gesture != BistroBuilderWaiterGesture.TakeTray) { tray.SetActive(true); softTray?.Set(1f); }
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
        traySlot = gesture != BistroBuilderWaiterGesture.Pickup && traySlots.Contains(currentItem.transform.parent) ? currentItem.transform.parent : null;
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
        else if (FreeTraySlot(currentItem) != null) { destinationSlot = FreeTraySlot(currentItem); destinationPoint = destinationSlot.position; traySlot = destinationSlot; }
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
        if (gesture == BistroBuilderWaiterGesture.PourWater || gesture == BistroBuilderWaiterGesture.PourWine)
        {
            var glass = NearestGlassToPour(target, gesture);
            if (glass == null) return false;
            point = glass.transform.position;
            return furniture != null;
        }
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
        if (authoredProp != null)
        {
            // El líquido sube mientras la jarra o la botella está inclinada.
            float level = Mathf.Clamp01((time - .38f) / .30f);
            for (int i = 0; i < pouring.Count; i++) if (pouring[i] != null) pouring[i].SetLevel(level);
            return;
        }
        if (tray == null || trayKept) return;
        // La saca de debajo del brazo y la guarda ahí: va tomando cuerpo, o perdiéndolo, mientras la mano la mueve. Nunca de golpe.
        if (gesture == BistroBuilderWaiterGesture.TakeTray) { softTray.Set(BistroBuilderWaiterChoreography.TrayTaken(time)); tray.SetActive(time > .03f); }
        else if (gesture == BistroBuilderWaiterGesture.StowTray) { softTray.Set(BistroBuilderWaiterChoreography.TrayStowed(time)); tray.SetActive(time < .97f); }
    }

    public void ConfirmContact(BistroBuilderWaiterGesture gesture, GameObject target, RestaurantOrder order, string lineId)
    {
        contactConfirmed = true;
        if (authoredProp != null && (gesture == BistroBuilderWaiterGesture.PresentBill || gesture == BistroBuilderWaiterGesture.DeliverMenu)) LeaveOnTable(gesture, target);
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
                if (play != null) currentItem.transform.position += play.Landing;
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
        for (int i = 0; i < pouring.Count; i++) if (pouring[i] != null) pouring[i].SetLevel(1f);
        pouring.Clear();
        HideDevices();
        rig?.SetRightHandTarget(null, 0f);
        if (!contactConfirmed) ReconcileCommittedItems();
        if (gesture == BistroBuilderWaiterGesture.Unload && contactConfirmed && currentItem != null) { currentItem.gameObject.SetActive(false); Destroy(currentItem.gameObject); }
        currentItem = null;
        if (gesture == BistroBuilderWaiterGesture.StowTray && tray != null) tray.SetActive(false);
        softTray?.Set(1f); trayKept = false;
        gestureActive = false; authoredProp = null;
        rig?.SetServiceContactOwnership(false);
    }

    public void AbortContact()
    {
        if (currentItem != null) currentItem.InInteraction = false;
        currentItem = null; gestureActive = false; approaching = false; authoredProp = null; softTray?.Set(1f); trayKept = false;
        rig?.SetServiceContactOwnership(false);
        rig?.ClearInteractionTargetsImmediate();
    }

    public void HideDevices()
    {
        IndexContactWeight = 0f;
        if (tablet != null) tablet.SetActive(false);
        if (terminal != null) terminal.SetActive(false);
        if (cloth != null) cloth.SetActive(false);
        if (menu != null) menu.SetActive(false);
        if (bill != null) bill.SetActive(false);
        if (jug != null) jug.SetActive(false);
        if (bottle != null) bottle.SetActive(false);
        rig?.SetLookTarget(null, 0f);
    }

    /// <summary>Andar del que toma el braceo del brazo libre.</summary>
    public BistroBuilderWaiterGait Gait { get; set; }

    private void LateUpdate()
    {
        long __perf = BistroBuilderPerfProbe.Begin();
        try
        {
        if (play == null || body == null || !body.Ready) return;
        scene.gesture = activeGesture; scene.active = gestureActive; scene.approaching = approaching; scene.t = gestureTime;
        var timing = BistroBuilderWaiterGestureTimings.For(activeGesture); scene.seconds = timing != null ? timing.Seconds : 1f;
        scene.hasTray = HasTray; scene.tray = tray != null ? tray.transform : null; scene.trayLoaded = HasTray && CarriedCount > 0; scene.trayKept = trayKept; LookAround();
        Transform plate = tray != null ? tray.transform.Find("TrayBody") : null; if (plate != null) scene.trayHalf = plate.localScale * .5f;
        scene.prop = authoredProp != null ? authoredProp.transform : null; scene.propReleased = leftOnTable;
        if (authoredProp != null) authoredProp.SetActive(!leftOnTable && (approaching || gestureActive));
        scene.item = gestureActive && currentItem != null ? currentItem.transform : null;
        if (scene.item != null)
        {
            scene.drink = currentItem.IsDrink; scene.wine = currentItem.DrinkKind == BistroBuilderDrinkVisualKind.Wine; scene.itemRadius = currentItem.Radius; scene.itemHeight = currentItem.Height;
            scene.plateGrip = plateGrip; scene.confirmed = contactConfirmed; scene.tallestCarried = TallestCarriedHeight();
            if (gestureTime < .30f && !contactConfirmed) sourcePoint = currentItem.transform.position;
            if (destinationSlot != null) destinationPoint = destinationSlot.position;
            else if (currentItem.TableSupport != null && activeGesture == BistroBuilderWaiterGesture.Serve && !contactConfirmed && !transferredToHand)
            { destinationPoint = currentItem.TableSupport.TransformPoint(TableOffset(currentItem)); transferredToHand = gestureTime >= .30f; }
            scene.hasSlot = traySlot != null; if (traySlot != null) scene.slot = traySlot.localPosition;
            scene.fit = activeGesture == BistroBuilderWaiterGesture.Serve ? (System.Func<Vector3, Vector3>)FitOnTable : null;
            scene.source = sourcePoint; scene.destination = destinationPoint; scene.destinationRotation = DestinationRotation();
        }
        if (activeGesture == BistroBuilderWaiterGesture.ClearTable && gestureActive)
        {
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, (gestureTime - .5f) * scene.seconds / .8f);
            for (int i = 0; i < scene.obstacles.Count; i++) { var o = scene.obstacles[i]; o.w = alpha; scene.obstacles[i] = o; }
        }
        scene.gait = Gait; play.Update(scene, Time.deltaTime);
        if (scene.item != null) maxCarryReachError = Mathf.Max(maxCarryReachError, play.ReachError);
        }
        finally { BistroBuilderPerfProbe.End("Camareros: manos y platos", __perf); }
    }

    private float TallestCarriedHeight()
    {
        float tallest = 0f;
        for (int i = 0; i < carried.Count; i++)
        {
            var item = carried[i];
            if (item == null || item == currentItem) continue;
            tallest = Mathf.Max(tallest, item.IsDrink ? item.Height : .085f);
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

    /// <summary>Lo que rodea al camarero en este fotograma: para que los codos lo esquiven y la bandeja pase por encima.</summary>
    private void LookAround()
    {
        body.Around.Clear(); body.Carried.Clear(); float clear = 0f;
        if (HasTray && gestureActive)
            foreach (var s in BistroBuilderWaiterObstacles.Items)
                if (s.owner is BistroBuilderWaiterServiceItemVisual mine && mine != currentItem && carried.Contains(mine)) body.Carried.Add(s);
        Vector3 here = animator.transform.position;
        Vector3 under = tray != null && tray.activeSelf ? tray.transform.position : here, drift = (here - lastHere) * 12f; lastHere = here; drift.y = 0f; if (drift.magnitude > .3f) drift = drift.normalized * .3f;
        void Look(List<BistroBuilderWaiterObstacles.Shape> shapes, bool arms, float margin)
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                var s = shapes[i]; float reach = Mathf.Max(s.half.x, s.half.z) + 1.1f;
                if (Mathf.Abs(s.center.x - here.x) > reach || Mathf.Abs(s.center.z - here.z) > reach) continue;
                if (arms) body.Around.Add(s);
                if (s.kind == BistroBuilderWaiterObstacles.Kind.Table || s.kind == BistroBuilderWaiterObstacles.Kind.Counter || !HasTray) continue;
                if (s.kind == BistroBuilderWaiterObstacles.Kind.Item && s.owner is BistroBuilderWaiterServiceItemVisual v && (v.CarrierId != 0 || v == currentItem)) continue;
                float r = scene.trayHalf.x + margin;
                if (Apart(s, under) < r || Apart(s, under + drift) < r) clear = Mathf.Max(clear, s.Top + .035f);
            }
        }
        Look(BistroBuilderWaiterObstacles.Still, true, .03f); Look(BistroBuilderWaiterObstacles.People, true, .07f);
        if (HasTray) Look(BistroBuilderWaiterObstacles.Items, false, .02f);
        scene.trayClear = clear;
        // Un compañero cerca: recoge la bandeja contra el pecho si viene por ese lado, o la aparta si pasa por la derecha.
        scene.trayPull = Vector3.zero; scene.closeRight = scene.closeLeft = 0f;
        if (view == null) view = GetComponent<WaiterMovementView>();
        Transform me = animator.transform;
        foreach (var other in WaiterMovementView.OnDuty)
        {
            if (other == null || other == view) continue;
            Vector3 d = other.BodyPosition - here; d.y = 0f; if (d.magnitude > 2.4f) continue;
            Vector3 soon = d + (other.Drift - (view != null ? view.Drift : Vector3.zero)) * .35f; if (soon.magnitude > d.magnitude) soon = d;
            float x = Vector3.Dot(soon, me.right), z = Vector3.Dot(soon, me.forward); if (z < -.45f) continue;
            // El brazo libre del lado del compañero se recoge delante de la cintura mientras se cruzan.
            float beside = Mathf.InverseLerp(.98f, .74f, soon.magnitude) * Mathf.InverseLerp(-.45f, -.15f, z);
            if (x > 0f) scene.closeRight = Mathf.Max(scene.closeRight, beside * Mathf.InverseLerp(.05f, .25f, x)); else scene.closeLeft = Mathf.Max(scene.closeLeft, beside * Mathf.InverseLerp(-.05f, -.25f, x));
            if (!HasTray) continue;
            float w = Mathf.InverseLerp(1.40f, .85f, soon.magnitude), left = w * Mathf.InverseLerp(.30f, -.05f, x), right = w - left;
            var pull = new Vector3(.17f * left - .15f * right, .05f * left, .015f * left - .04f * right);
            if (pull.sqrMagnitude > scene.trayPull.sqrMagnitude) scene.trayPull = pull;
        }
    }
    private WaiterMovementView view;
    private Vector3 lastHere;
    /// <summary>Distancia en planta de un punto al borde de la forma.</summary>
    private static float Apart(BistroBuilderWaiterObstacles.Shape s, Vector3 p)
    {
        float x = Mathf.Abs(p.x - s.center.x), z = Mathf.Abs(p.z - s.center.z);
        return s.round ? new Vector2(x, z).magnitude - s.radius : new Vector2(Mathf.Max(0f, x - s.half.x), Mathf.Max(0f, z - s.half.z)).magnitude;
    }

    /// <summary>Parte de un desvío (en horizontal) que se puede aplicar al dejar un plato o un vaso sin salirse de la mesa ni pisar otro.</summary>
    private Vector3 FitOnTable(Vector3 miss)
    {
        if (currentItem == null || miss.sqrMagnitude < .000004f) return Vector3.zero;
        var top = TableTop(currentItem.Table); var others = BistroBuilderTableItemsFade.ItemsOn(currentItem.Table);
        for (float k = 1f; k > .05f; k -= .1f)
        {
            Vector3 p = destinationPoint + miss * k; float margin = currentItem.Radius + .004f; bool free = true;
            if (top != null) { Bounds b = top.bounds; free = p.x > b.min.x + margin && p.x < b.max.x - margin && p.z > b.min.z + margin && p.z < b.max.z - margin; }
            foreach (var other in others)
                if (free && other != null && other != currentItem)
                { Vector2 d = new Vector2(other.transform.position.x - p.x, other.transform.position.z - p.z); free = d.magnitude > other.Radius + currentItem.Radius + .004f; }
            if (free) return miss * k;
        }
        return Vector3.zero;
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
                var renderer = TableTop(item.Table);
                if (renderer != null)
                {
                    Vector3 direction = slots[index % slots.Count].AssociationPosition - renderer.bounds.center; direction.y = 0f;
                    if (direction.sqrMagnitude > .001f)
                    {
                        // Justo delante de la silla: el plato entero dentro de la mesa y el vaso a su derecha, sin tocarse.
                        Bounds top = renderer.bounds;
                        Vector3 seat = slots[index % slots.Count].AssociationPosition; seat.y = top.center.y;
                        Vector3 edge = top.ClosestPoint(seat), away = seat - edge; away.y = 0f;
                        if (away.sqrMagnitude < .0004f) { edge = SurfaceEdge(top, direction); away = direction; }
                        away = Mathf.Abs(away.x) > Mathf.Abs(away.z) ? new Vector3(Mathf.Sign(away.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(away.z));
                        Vector3 point = edge - away * (item.IsDrink ? .11f : .148f);
                        if (item.IsDrink) point += Vector3.Cross(away, Vector3.up) * (BistroBuilderWaiterServiceItemVisual.PlateRadius + item.Radius + .012f);
                        float margin = item.Radius + .008f;
                        point.x = Mathf.Clamp(point.x, Mathf.Min(top.center.x, top.min.x + margin), Mathf.Max(top.center.x, top.max.x - margin));
                        point.z = Mathf.Clamp(point.z, Mathf.Min(top.center.z, top.min.z + margin), Mathf.Max(top.center.z, top.max.z - margin));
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
        Vector3 offset = new Vector3(item.IsDrink ? 0.14f : -0.06f, 0.01f, item.IsDrink ? 0.12f : 0f);
        if (item.Table != null && item.TableSupport != null && item.Order != null && item.Order.AssignedWaiter != null)
        {
            var renderer = TableTop(item.Table);
            if (renderer != null)
            {
                Vector3 direction = item.Order.AssignedWaiter.transform.position - renderer.bounds.center; direction.y = 0f; direction.Normalize();
                Vector3 point = SurfaceEdge(renderer.bounds, direction) - direction * .148f;
                if (item.IsDrink) point += Vector3.Cross(direction, Vector3.up) * .19f;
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
        bool drink = false; string dishId = string.Empty;
        var canonical = FindFirstObjectByType<BistroBuilderCanonicalOrderService>();
        var catalog = FindFirstObjectByType<BistroBuilderDishCatalogService>();
        if (canonical != null && catalog != null && canonical.TryGetOrderAndLineSnapshot(order.CanonicalOrderId, lineId, out _, out var line) && catalog.TryGetDefinition(line.DishId, out var dish))
        { drink = dish.Category == BistroBuilderDishCategory.Beverage; dishId = line.DishId; }
        if (!TryResolveSurface(source, out Transform support)) return null;
        var item = BistroBuilderWaiterServiceItemVisual.Create(profile, support, dishId, drink, order.BarSpot != null);
        item.CanonicalOrderId = order.CanonicalOrderId; item.LineId = lineId ?? string.Empty; item.Order = order;
        item.Table = order.Table; item.BarSpot = order.BarSpot; item.Source = support;
        item.name = "ServiceItem_" + order.OrderId + "_" + lineId;
        if (source != null && source.GetComponent<KitchenSystem>() != null) item.transform.localPosition = item.PassOffset(support);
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
