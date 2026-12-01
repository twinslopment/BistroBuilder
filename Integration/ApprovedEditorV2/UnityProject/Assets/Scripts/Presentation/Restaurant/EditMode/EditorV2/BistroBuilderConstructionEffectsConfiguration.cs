using System;
using UnityEngine;

public enum BistroBuilderConstructionEffectsQuality { Optimized, Ultra }

/// <summary>Presentation data only. Does not own prices, dimensions or construction records.</summary>
[CreateAssetMenu(menuName="Bistro Builder/Construction/Cinematic effects")]
public sealed class BistroBuilderConstructionEffectsConfiguration : ScriptableObject
{
    [Serializable] public sealed class Sequence
    {
        public string code;
        [Range(.2f,2)] public float wallDuration=1.25f,roomDuration=1.4f;
        public AnimationCurve motion=AnimationCurve.EaseInOut(0,0,1,1);
        [Range(0,.15f)] public float cornerStagger=.025f;
        public Sequence(string id,float wall,float room){code=id;wallDuration=wall;roomDuration=room;if(id=="K")motion=AnimationCurve.Linear(0,0,1,1);}
    }
    public Sequence[] sequences={new Sequence("A",1.2f,1.4f),new Sequence("C",1.3f,1.45f),new Sequence("E",1.4f,1.5f),new Sequence("I",1.3f,1.45f),new Sequence("K",.40f,.75f),new Sequence("T",1.4f,1.5f)};
    [ColorUsage(false,true)] public Color filament=new Color(4.5f,1.8f,.24f,1);
    [Range(6,20)] public int strata=12;
    [Range(0,.06f)] public float strataSeparation=.017f;
    [Range(.002f,.04f)] public float strataOverlap=.012f;
    [Range(.05f,.3f)] public float assemblyLift=.125f;
    [Range(.01f,.18f)] public float zipperTooth=.058f;
    [Header("K2 · Encaje laminar")]
    [Range(12,36)] public int laminarRows=24;
    [Range(.12f,.9f)] public float laminarBand=.75f;
    [Range(.01f,.20f)] public float laminarWave=.16f;
    [Range(0,.08f)] public float laminarFlex=.065f;
    [Range(0,.02f)] public float laminarGap=.012f;
    [Range(0,.25f)] public float laminarOcclusion=.14f;
    [Range(.02f,.08f)] public float laminarConfirmSeconds=.05f;
    [Range(.08f,.16f)] public float laminarSealSeconds=.12f;
    [Range(0,.4f)] public float laminarVelocityEasing=.18f;
    [Range(.4f,1)] public float laminarRoomMin=.65f,laminarRoomMax=.90f;
    [Range(4,30)] public float laminarReferencePerimeter=15.2f;
    [Range(0,.05f)] public float laminarRoomSecondsPerMetre=.025f;
    [Range(.2f,.7f)] public float laminarWallMin=.34f,laminarWallMax=.46f;
    [Range(0,.03f)] public float laminarWallSecondsPerMetre=.012f;
    [Range(0,.16f)] public float organicRelief=.065f;
    [Range(0,1)] public float bloomIntensity=.48f;
    [Range(1,5)] public float bloomThreshold=2.1f;
    public Sequence Find(string code){for(int i=0;i<sequences.Length;i++)if(sequences[i]!=null&&sequences[i].code==code)return sequences[i];throw new InvalidOperationException("Missing construction sequence: "+code);}
    public float Duration(string code,bool room,float pathLength=0)
    {
        var s=Find(code);float duration=room?s.roomDuration:s.wallDuration;
        if(code=="K"&&pathLength>0)
            duration=room?Mathf.Clamp(duration+(pathLength-laminarReferencePerimeter)*laminarRoomSecondsPerMetre,laminarRoomMin,laminarRoomMax):
                Mathf.Clamp(duration+(pathLength-4.6f)*laminarWallSecondsPerMetre,laminarWallMin,laminarWallMax);
        return Mathf.Clamp(duration,.1f,10);
    }
    public float Motion(string code,float p){var curve=Find(code).motion;return Mathf.Clamp01(curve==null?p:curve.Evaluate(Mathf.Clamp01(p)));}
}
