using UnityEngine;

/// <summary>Per-character native FK samples. Rebuild from the reviewed source rig after changing bind geometry.</summary>
[CreateAssetMenu(menuName="Bistro Builder/Animation/Native Pose Clip")]
public sealed class BistroBuilderNativePoseClip : ScriptableObject
{
    public int frameRate=30;
    public int frameCount;
    public Mesh sourceMesh;
    public string[] paths;
    public Vector3[] positions;
    public Quaternion[] rotations;
    public Vector3[] scales;
    public float Duration => (frameCount-1f)/frameRate;
    public bool IsValid => sourceMesh!=null && frameCount>1 && frameRate>0 && paths!=null && paths.Length>0 && positions!=null && rotations!=null && scales!=null &&
        positions.Length==paths.Length*frameCount && rotations.Length==positions.Length && scales.Length==positions.Length;
}

