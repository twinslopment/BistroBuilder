using System;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Construction presentation consumes canonical poses. It owns no spatial or financial state.</summary>
public sealed partial class BistroBuilderConstructionEffects : MonoBehaviour
{
    public const int VisualRevision=10;
    public sealed class Style
    {
        public readonly string Code,Name,Hint;public readonly float Duration;
        public Style(string code,string name,string hint,float duration){Code=code;Name=name;Hint=hint;Duration=duration;}
    }
    public static readonly Style[] Styles={
        new Style("A","Trazo de luz","Filamento cálido, anclajes de luz y un barrido sobre la coronación.",1.25f),
        new Style("C","Ensamblaje flotante","Paneles suspendidos, sombra real y un encaje suave sobre su huella.",1.35f),
        new Style("E","Pliegue arquitectónico","Guía transparente y paneles que giran desde su bisagra en el suelo.",1.45f),
        new Style("I","Estratos en ascenso","Guía blanca; láminas de enlucido que se alinean y cierran sus juntas.",1.4f),
        new Style("K","Encaje laminar","Habitaciones: 0,65–0,90 s. Láminas curvas y sellado de 120 ms.",.40f),
        new Style("T","Molde evanescente","Cristal esmerilado, abrazaderas de latón y llenado desde los extremos.",1.5f)
    };
    public static bool Requested=>Environment.GetCommandLineArgs().Any(a=>a=="-bb-construction-effects"||a=="-bb-construction-effects-qa"||a=="-bb-effects-reference-qa"||a=="-bb-effects-cinematic-qa"||a=="-bb-effects-k2-preview");
    public bool Ready=>material!=null;
    public int SelectedIndex{get;private set;}
    public bool EffectsEnabled{get;private set;}=true;
    public bool IsPlaying=>confirmation.Count>0;
    public int HiddenRendererCount=>hidden.Count;
    public int ActiveVisualCount=>ghostPool.Used+confirmPool.Used+ghostPool.GlowCount+confirmPool.GlowCount;
    public int GlowQuadCount=>ghostPool.GlowCount+confirmPool.GlowCount;
    public bool IsDemo=>demo;
    public float Progress=>inspection?inspectionProgress:started<0?0:Mathf.Clamp01((Time.unscaledTime-started-demoDelay)/Duration);
    public IReadOnlyList<WallPose> DemoPoses=>confirmation;
    BistroBuilderConstructionAuthoringRuntimeTool tool;
    readonly List<WallPose> ghost=new List<WallPose>(4),confirmation=new List<WallPose>(4);
    readonly List<Renderer> hidden=new List<Renderer>();readonly List<bool> hiddenState=new List<bool>();
    readonly Pool ghostPool=new Pool(),confirmPool=new Pool();
    Material material,metalMaterial,glassMaterial,guideMaterial,glowMaterial,defaultSurface;Mesh cube,sphere;
    float height,thickness,ghostHeight,ghostThickness,confirmedPathLength,started=-1,demoDelay,ghostStarted=-1;bool demo,inspection,inspectionPreview;float inspectionProgress;
    public float TraceProgress=>inspection&&inspectionPreview?1:ghostStarted>=0?Mathf.Clamp01((Time.unscaledTime-ghostStarted)/.42f):demo?Mathf.Clamp01((Time.unscaledTime-started)/.50f):1;
    public BistroBuilderConstructionEffectsConfiguration Configuration{get;private set;}
    public BistroBuilderConstructionEffectsQuality Quality{get;private set;}=BistroBuilderConstructionEffectsQuality.Optimized;
    public float LastRenderCpuMs{get;private set;}
    public long LastRenderAllocatedBytes{get;private set;}
    public Color SurfaceColor{get;private set;}=Plaster;
    public float PlaybackRate{get;private set;}=1;
    public float NormalDuration=>Configuration.Duration(Styles[SelectedIndex].Code,confirmation.Count>1,confirmedPathLength);
    public float Duration=>NormalDuration/PlaybackRate;
    public void ToggleSlowPlayback(){StopAll();PlaybackRate=PlaybackRate<1?1:.35f;RefreshSelector();}
    public void SetQuality(BistroBuilderConstructionEffectsQuality quality){StopAll();Quality=quality;RefreshSelector();}
    public interface IEffect { string Code{get;} void Render(Frame frame); }
    public readonly struct Frame
    {
        public readonly BistroBuilderConstructionEffects Owner;public readonly Pool Pool;
        public readonly float Length,Height,Thickness,Progress,Time,FoldLimit;public readonly bool Preview;public readonly int Wall,Count;
        public readonly IReadOnlyList<WallPose> Path;public readonly float PathOffset,PathLength,PathSide;
        public Frame(BistroBuilderConstructionEffects owner,Pool pool,float l,float h,float d,float p,bool preview,float t,int wall,int count,float foldLimit=86,IReadOnlyList<WallPose> path=null,float pathOffset=0,float pathLength=0,float pathSide=1)
        {Owner=owner;Pool=pool;Length=l;Height=h;Thickness=d;Progress=p;Preview=preview;Time=t;Wall=wall;Count=count;FoldLimit=foldLimit;Path=path;PathOffset=pathOffset;PathLength=pathLength;PathSide=pathSide;}
    }
    readonly Dictionary<string,IEffect> implementations=new Dictionary<string,IEffect>();
    public void RegisterEffect(IEffect effect){if(effect==null||string.IsNullOrEmpty(effect.Code))throw new ArgumentException("Effect needs a code");implementations[effect.Code]=effect;}
    Volume effectsVolume;VolumeProfile effectsProfile;Texture2D plasterDetail;
    static readonly Color Plaster=new Color(.851f,.812f,.725f,1),Gold=new Color(4.5f,1.8f,.24f,1),White=new Color(1.0f,1.08f,1.13f,1);
    public void Configure(BistroBuilderConstructionAuthoringRuntimeTool owner)
    {
        if(Ready){if(tool!=owner)throw new InvalidOperationException("A visual presenter cannot change its construction owner");return;}
        tool=owner;
        Configuration=Resources.Load<BistroBuilderConstructionEffectsConfiguration>("BistroBuilder/Construction/CinematicEffects");
        if(Configuration==null){Configuration=ScriptableObject.CreateInstance<BistroBuilderConstructionEffectsConfiguration>();Configuration.hideFlags=HideFlags.DontSave;}
        foreach(var effect in new IEffect[]{new LightEffect(),new FloatingEffect(),new FoldEffect(),new StrataEffect(),new ZipperEffect(),new MouldEffect()})RegisterEffect(effect);
        if(Environment.GetCommandLineArgs().Contains("-bb-effects-ultra"))Quality=BistroBuilderConstructionEffectsQuality.Ultra;
        material=LoadMaterial("ConstructionEffects","BB_Effects_LitPlaster");
        metalMaterial=new Material(material){name="BB_Effects_Brass"};metalMaterial.SetFloat("_Metallic",.82f);metalMaterial.SetFloat("_Smoothness",.42f);
        glassMaterial=LoadMaterial("ConstructionEffectsGlass","BB_Effects_FrostedMould");guideMaterial=new Material(glassMaterial){name="BB_Effects_Guides"};
        glowMaterial=LoadMaterial("ConstructionEffectsGlow","BB_Effects_FilamentBatch");
        cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if(cube==null){var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);primitive.SetActive(false);cube=primitive.GetComponent<MeshFilter>().sharedMesh;Destroy(primitive);}
        sphere=BuildSphere();plasterDetail=BuildPlasterDetail();material.SetTexture("_PlasterDetail",plasterDetail);metalMaterial.SetTexture("_PlasterDetail",plasterDetail);
        effectsProfile=ScriptableObject.CreateInstance<VolumeProfile>();effectsProfile.hideFlags=HideFlags.DontSave;
        var bloom=effectsProfile.Add<Bloom>(true);bloom.threshold.Override(Configuration.bloomThreshold);bloom.intensity.Override(Configuration.bloomIntensity);bloom.scatter.Override(.58f);bloom.downscale.Override(BloomDownscaleMode.Quarter);bloom.maxIterations.Override(4);
        effectsVolume=new GameObject("ConstructionFilamentBloom").AddComponent<Volume>();effectsVolume.transform.SetParent(transform,false);effectsVolume.isGlobal=true;effectsVolume.priority=80;effectsVolume.sharedProfile=effectsProfile;effectsVolume.weight=0;
        ghostPool.Init(transform,material,metalMaterial,glassMaterial,guideMaterial,glowMaterial,cube,sphere,"ConstructionGhost");
        confirmPool.Init(transform,material,metalMaterial,glassMaterial,guideMaterial,glowMaterial,cube,sphere,"ConstructionConfirm");
        defaultSurface=BistroBuilderConstructionAssetKit.Load()?.wallMaterial;ApplySourceSurface(defaultSurface);
        ghostPool.Warm(52);confirmPool.Warm(52);BuildSelector();InitializeLaminarAudio();
        if(Environment.GetCommandLineArgs().Contains("-bb-effects-k2-preview"))Select(4);
    }
    static Material LoadMaterial(string resource,string name)
    {
        var shader=Resources.Load<Shader>("BistroBuilder/Construction/"+resource);
        if(shader==null||!shader.isSupported)throw new InvalidOperationException("Construction presentation shader unavailable: "+resource);
        return new Material(shader){name=name,hideFlags=HideFlags.DontSave};
    }
    public void Select(int index)
    {if(index<0||index>=Styles.Length)throw new ArgumentOutOfRangeException(nameof(index));StopAll();SelectedIndex=index;RefreshSelector();}
    public void ToggleEffects(){StopAll();EffectsEnabled=!EffectsEnabled;RefreshSelector();}
    public void Preview(IReadOnlyList<WallPose> poses,float wallHeight,float wallThickness)
    {
        ValidateGeometry(poses,wallHeight,wallThickness);
        if(ghost.Count==0){ghostStarted=Time.unscaledTime;if(SelectedIndex==2)CacheClearance();}
        if(demo)EndConfirmation();ghost.Clear();for(int i=0;i<poses.Count;i++)ghost.Add(poses[i]);ghostHeight=wallHeight;ghostThickness=wallThickness;
        if(SelectedIndex==2)PrepareHinges(poses,ghostHeight,ghostThickness,ghostHinges);
    }
    public void ClearGhost(){ghost.Clear();ghostPool.Clear();ghostStarted=-1;}
    public void Confirm(IReadOnlyList<WallPose> poses,float wallHeight,float wallThickness,IReadOnlyList<Renderer> targets)
    {
        ValidateGeometry(poses,wallHeight,wallThickness);
        EndConfirmation();ClearGhost();if(!EffectsEnabled||poses.Count==0)return;
        confirmedPathLength=0;for(int i=0;i<poses.Count;i++){confirmation.Add(poses[i]);confirmedPathLength+=poses[i].Length;}
        if(targets!=null)for(int i=0;i<targets.Count;i++)if(targets[i]!=null){hidden.Add(targets[i]);hiddenState.Add(targets[i].enabled);targets[i].enabled=false;}
        var source=hidden.Count>0?hidden[0].sharedMaterial:null;
        ApplySourceSurface(source??defaultSurface);
        height=wallHeight;thickness=wallThickness;started=Time.unscaledTime;demo=false;demoDelay=0;
        if(SelectedIndex==2){CacheClearance();PrepareHinges(poses,height,thickness,confirmHinges);}
    }
    static void ValidateGeometry(IReadOnlyList<WallPose> poses,float wallHeight,float wallThickness)
    {
        if(poses==null)throw new ArgumentNullException(nameof(poses));
        if(float.IsNaN(wallHeight)||float.IsInfinity(wallHeight)||wallHeight<=0||float.IsNaN(wallThickness)||float.IsInfinity(wallThickness)||wallThickness<=0)throw new ArgumentOutOfRangeException("Construction dimensions must be finite and positive");
        for(int i=0;i<poses.Count;i++)if(!ConstructionGeometry.Finite(poses[i].Start)||!ConstructionGeometry.Finite(poses[i].End)||poses[i].Length<.025f)throw new ArgumentException("Construction poses must be finite, non-degenerate segments");
    }
    public void EndConfirmation()
    {
        StopLaminarAudio();
        for(int i=0;i<hidden.Count;i++)if(hidden[i]!=null)hidden[i].enabled=hiddenState[i];
        hidden.Clear();hiddenState.Clear();confirmation.Clear();confirmedPathLength=0;confirmPool.Clear();started=-1;demo=false;inspection=false;ApplySourceSurface(defaultSurface);
    }
    void ApplySourceSurface(Material source)
    {
        SurfaceColor=source!=null&&source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):Plaster;
        if(material!=null){ghostPool.SetSurface(source);confirmPool.SetSurface(source);}
    }
    // Evaluation freezes a real rendered phase; it does not substitute an image or change construction records.
    public void InspectPhase(float progress,bool preview){if(confirmation.Count==0)return;inspection=true;inspectionProgress=Mathf.Clamp01(progress);inspectionPreview=preview;}
    public void StopAll(){ClearGhost();EndConfirmation();if(effectsVolume!=null)effectsVolume.weight=0;}
    void OnDisable(){StopAll();if(dock!=null)dock.gameObject.SetActive(false);}
    void OnDestroy()
    {
        StopAll();DisposeLaminarAudio();ghostPool.Dispose();confirmPool.Dispose();
        foreach(var m in new[]{material,metalMaterial,glassMaterial,guideMaterial,glowMaterial})if(m!=null)Destroy(m);
        if(effectsVolume!=null)Destroy(effectsVolume.gameObject);if(effectsProfile!=null)Destroy(effectsProfile);if(plasterDetail!=null)Destroy(plasterDetail);if(Configuration!=null&&Configuration.hideFlags==HideFlags.DontSave)Destroy(Configuration);
        if(sphere!=null)Destroy(sphere);if(dock!=null)Destroy(dock.gameObject);
    }
    void LateUpdate()
    {
        RefreshVisibility();UpdateLaminarAudio();if(effectsVolume!=null)effectsVolume.weight=(ghost.Count>0||confirmation.Count>0)&&Quality==BistroBuilderConstructionEffectsQuality.Ultra?1:0;
        if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)StopAll();
        if(tool==null||!tool.isActiveAndEnabled||!Ready)return;
        if(ghost.Count>0)Render(ghostPool,ghost,0,true);
        if(confirmation.Count==0)return;
        if(inspection){Render(confirmPool,confirmation,inspectionProgress,inspectionPreview);return;}
        float elapsed=Time.unscaledTime-started;
        if(demo&&elapsed<demoDelay){Render(confirmPool,confirmation,0,true);return;}
        float p=Mathf.Clamp01((elapsed-demoDelay)/Duration);Render(confirmPool,confirmation,p,false);
        if(elapsed>demoDelay+Duration+(demo?(SelectedIndex==4?.30f:.7f):0))EndConfirmation();
    }
    static float Smooth(float a)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(a));
    static Color Alpha(Color color,float a){color.a=a;return color;}
    void Render(Pool pool,IReadOnlyList<WallPose> poses,float p,bool preview)
    {
        long allocatedStarted=GC.GetAllocatedBytesForCurrentThread(),cpuStarted=System.Diagnostics.Stopwatch.GetTimestamp();
        bool canonicalHandoff=!preview&&p>=.96f&&hidden.Count>0;
        for(int i=0;i<hidden.Count;i++)if(hidden[i]!=null)hidden[i].enabled=canonicalHandoff&&hiddenState[i];
        var camera=tool.InteractionCamera;pool.Begin(camera,canonicalHandoff);
        float t=preview?(inspection?.25f:Mathf.Max(0,Time.unscaledTime-(demo?started:ghostStarted))):p*Duration;
        if(poses.Count>1&&SelectedIndex==0)DrawFootprint(pool,poses,preview?.55f:1-p);
        float renderHeight=pool==ghostPool?ghostHeight:height,renderThickness=pool==ghostPool?ghostThickness:thickness;
        float pathLength=0,pathOffset=0;for(int i=0;i<poses.Count;i++)pathLength+=poses[i].Length;
        Vector3 firstAxis=poses.Count>0?new Vector3(poses[0].End.x-poses[0].Start.x,0,poses[0].End.y-poses[0].Start.y).normalized:Vector3.right;
        Vector3 firstOrigin=poses.Count>0?new Vector3(poses[0].Start.x,0,poses[0].Start.y):Vector3.zero;
        float pathSide=camera!=null&&Vector3.Dot(camera.transform.position-firstOrigin,Vector3.Cross(firstAxis,Vector3.up))<0?-1:1;
        for(int w=0;w<poses.Count;w++)
        {
            var pose=poses[w];if(pose.Length<.025f)continue;
            var origin=new Vector3(pose.Start.x,.008f,pose.Start.y);var axis=new Vector3(pose.End.x-pose.Start.x,0,pose.End.y-pose.Start.y).normalized;
            pool.WallFrame(origin,Quaternion.FromToRotation(Vector3.right,axis),pose.Length);
            implementations[Styles[SelectedIndex].Code].Render(new Frame(this,pool,pose.Length,renderHeight,renderThickness,p,preview,t,w,poses.Count,SelectedIndex==2&&w<4?(pool==ghostPool?ghostHinges[w]:confirmHinges[w]):86,poses,pathOffset,pathLength,pathSide));
            pathOffset+=pose.Length;
        }
        pool.End();LastRenderCpuMs=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-cpuStarted)*1000.0/System.Diagnostics.Stopwatch.Frequency);LastRenderAllocatedBytes=GC.GetAllocatedBytesForCurrentThread()-allocatedStarted;
    }
    static void Guide(Pool pool,float l,float h,float d,Color tint,float alpha)
    {pool.WallBox(l/2,h/2,0,l,h,d,Alpha(tint,alpha),2);}
    static void Outline(Pool pool,float l,float h,float d,Color color,float power=1,bool dashed=false)
    {
        float f=pool.Face*(d*.5f+.006f);
        pool.Beam(new Vector3(0,.022f,f),new Vector3(l,.022f,f),.055f,Alpha(color,power),dashed?l*9:0);
        pool.Beam(new Vector3(0,h,f),new Vector3(l,h,f),.035f,Alpha(color,power*.34f));
        pool.Beam(new Vector3(0,0,f),new Vector3(0,h,f),.035f,Alpha(color,power*.42f));
        pool.Beam(new Vector3(l,0,f),new Vector3(l,h,f),.035f,Alpha(color,power*.56f));
    }
    static void Handles(Pool pool,float l,float d,Color color,bool last=true)
    {
        float f=pool.Face*(d*.5f+.026f);pool.Orb(new Vector3(0,.035f,f),.19f,color);
        pool.FloorRing(new Vector3(0,.025f,f),.17f,Alpha(color,.55f));
        if(last){pool.Orb(new Vector3(l,.035f,f),.19f,color);pool.FloorRing(new Vector3(l,.025f,f),.17f,Alpha(color,.55f));}
    }






    static void Motes(Pool pool,Vector3 basePoint,float h,int count,float time,int seed,float intensity)
    {
        for(int i=0;i<count;i++)
        {
            float phase=Mathf.Repeat(time*.36f+i*.173f+seed*.113f,1),spread=Mathf.Sin(i*17.13f+seed)*.11f;
            var point=basePoint+new Vector3(spread,phase*h,Mathf.Cos(i*5.7f)*.05f);
            float fade=Mathf.Sin(phase*Mathf.PI)*intensity;pool.Orb(point,.045f,Alpha(Gold,fade));
        }
    }
    static void ContactBurst(Pool pool,Vector3 basePoint,float p,int seed)
    {
        pool.Orb(basePoint,.22f+p*.24f,Alpha(Gold,(1-p)*.7f));
        for(int i=0;i<8;i++){float a=i*2.399f+seed;var point=basePoint+new Vector3(Mathf.Sin(a)*p*.22f,Mathf.Sin(p*Mathf.PI)*(.025f+i*.009f),Mathf.Cos(a)*p*.15f);pool.Orb(point,.025f,Alpha(Gold,(1-p)*.6f));}
    }
    static void DrawFootprint(Pool pool,IReadOnlyList<WallPose> poses,float intensity)
    {
        if(intensity<=0)return;Vector2 min=poses[0].Start,max=min;
        for(int i=0;i<poses.Count;i++){min=Vector2.Min(min,poses[i].Start);max=Vector2.Max(max,poses[i].Start);}
        pool.WorldWash(new Vector3((min.x+max.x)/2,.022f,(min.y+max.y)/2),new Vector2(max.x-min.x,max.y-min.y),Alpha(Gold,intensity*.45f));
        float inset=.11f,r=.18f;min+=Vector2.one*inset;max-=Vector2.one*inset;        var edge=Alpha(Gold,intensity*.75f);
        pool.WorldBeam(new Vector3(min.x+r,.025f,min.y),new Vector3(max.x-r,.025f,min.y),.085f,edge);
        pool.WorldBeam(new Vector3(max.x,.025f,min.y+r),new Vector3(max.x,.025f,max.y-r),.085f,edge);
        pool.WorldBeam(new Vector3(max.x-r,.025f,max.y),new Vector3(min.x+r,.025f,max.y),.085f,edge);
        pool.WorldBeam(new Vector3(min.x,.025f,max.y-r),new Vector3(min.x,.025f,min.y+r),.085f,edge);
        for(int c=0;c<4;c++)
        {
            Vector2 centre=new Vector2(c==0||c==3?min.x+r:max.x-r,c<2?min.y+r:max.y-r);Vector3 previous=default;
            for(int j=0;j<=8;j++){float a=(-180+c*90+j*90/8f)*Mathf.Deg2Rad;Vector3 current=new Vector3(centre.x+Mathf.Cos(a)*r,.025f,centre.y+Mathf.Sin(a)*r);if(j>0)pool.WorldBeam(previous,current,.085f,Alpha(Gold,intensity*.75f));previous=current;}
        }
    }
}
