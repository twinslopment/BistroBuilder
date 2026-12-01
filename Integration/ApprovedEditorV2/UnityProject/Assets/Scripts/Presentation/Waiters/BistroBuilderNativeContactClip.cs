using System;
using UnityEngine;

[Serializable]
public sealed class BistroBuilderNativeContactChain
{
    public string upperPath,middlePath,endPath;
    public Vector3[] positions;
    public Quaternion[] rotations;
}

/// <summary>Per-model end-effector targets, independent of FK interpolation.</summary>
[CreateAssetMenu(menuName="Bistro Builder/Animation/Native Contact Clip")]
public sealed class BistroBuilderNativeContactClip : ScriptableObject
{
    public BistroBuilderNativePoseClip pose;
    public string hipsPath;
    public BistroBuilderNativeContactChain[] feet,hands;
    public bool walking;
    public int cycleFrames=40;
    public float swingClearance=.04f;
    [Min(0)] public float maximumPelvisDrop=.025f;
}
