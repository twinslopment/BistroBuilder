using System;
using System.Collections.Generic;
using UnityEngine;

public enum BistroBuilderWaiterGesture
{
    TakeOrder, Pickup, Serve, PresentBill, CollectPayment, ClearTable, Unload, TakeTray, StowTray,
    // (23/12) gestos de BB Anim Studio que faltaban por conectar; siempre al final: los números están guardados en los perfiles
    DeliverMenu, PourWater, PourWine
}

[Serializable]
public sealed class BistroBuilderWaiterFingerRest
{
    public HumanBodyBones bone;
    public Vector3 localPosition;
    public Quaternion localRotation;
}

[Serializable]
public sealed class BistroBuilderWaiterGestureDefinition
{
    public BistroBuilderWaiterGesture gesture;
    public string motionId;
    [Range(0f, 1f)] public float contactTime = 0.62f;
}

/// <summary>Presentation data only. Furniture contracts, custody and orders retain their authorities.</summary>
[CreateAssetMenu(menuName = "Bistro Builder/Waiters/Service Presentation Profile")]
public sealed class BistroBuilderWaiterServiceProfile : ScriptableObject
{
    public const string ResourcePath = "BistroBuilder/WaiterService/DefaultProfile";
    public GameObject characterPrefab;
    /// <summary>La misma presentación con el cuerpo de la camarera (vacío si no hay).</summary>
    public BistroBuilderWaiterServiceProfile waitress;
    public RuntimeAnimatorController controller;
    public GameObject trayPrefab;
    public GameObject tabletPrefab;
    public GameObject terminalPrefab;
    public GameObject platePrefab;
    public GameObject drinkPrefab;
    public GameObject wineGlassPrefab;
    public GameObject menuPrefab;
    public GameObject billPrefab;
    public GameObject jugPrefab;
    public GameObject bottlePrefab;
    [Min(0.1f)] public float walkSpeed = 0.85f;
    /// <summary>Velocidad a la que el clip de andar no patina; el paso se acelera o frena según lo que avance de verdad.</summary>
    [Min(0.1f)] public float walkClipSpeed = 1.4f;
    [Min(0.1f)] public float acceleration = 1.7f;
    public Vector3 trayLocalPosition = new Vector3(0f, 0.035f, 0.035f);
    public Vector3 trayLocalEuler;
    public Vector3 tabletLocalPosition;
    public Vector3 tabletLocalEuler;
    public List<BistroBuilderWaiterGestureDefinition> gestures = new List<BistroBuilderWaiterGestureDefinition>();
    public List<BistroBuilderWaiterFingerRest> fingerRest = new List<BistroBuilderWaiterFingerRest>();

    public bool TryGet(BistroBuilderWaiterGesture gesture, out BistroBuilderWaiterGestureDefinition definition)
    {
        for (int i = 0; i < gestures.Count; i++)
            if (gestures[i] != null && gestures[i].gesture == gesture) { definition = gestures[i]; return true; }
        definition = null;
        return false;
    }

    public bool Validate(out string error)
    {
        if (characterPrefab == null || controller == null || trayPrefab == null || tabletPrefab == null || terminalPrefab == null || platePrefab == null || drinkPrefab == null)
        { error = "Waiter service profile is missing a character, controller or prop."; return false; }
        var seen = new HashSet<BistroBuilderWaiterGesture>();
        for (int i = 0; i < gestures.Count; i++)
            if (gestures[i] == null || string.IsNullOrWhiteSpace(gestures[i].motionId) || !seen.Add(gestures[i].gesture))
            { error = "Waiter gesture definitions must have unique actions and motion IDs."; return false; }
        if (seen.Count != Enum.GetValues(typeof(BistroBuilderWaiterGesture)).Length)
        { error = "Waiter service profile must cover every service gesture."; return false; }
        error = string.Empty;
        return true;
    }
}

/// <summary>One execution, one domain confirmation. Repeated markers cannot repeat a payment/transfer.</summary>
public sealed class BistroBuilderWaiterGestureResult
{
    public bool ContactAttempted { get; private set; }
    public bool Committed { get; private set; }
    public bool Completed { get; internal set; }
    public bool Cancelled { get; internal set; }
    public string Error { get; internal set; } = string.Empty;
    public bool Succeeded => Completed && Committed && !Cancelled;

    public bool TryCommit(Func<bool> confirm)
    {
        if (ContactAttempted || Cancelled) return Committed;
        ContactAttempted = true;
        try { Committed = confirm == null || confirm(); }
        catch (Exception exception) { Error = exception.Message; Committed = false; }
        return Committed;
    }
}
