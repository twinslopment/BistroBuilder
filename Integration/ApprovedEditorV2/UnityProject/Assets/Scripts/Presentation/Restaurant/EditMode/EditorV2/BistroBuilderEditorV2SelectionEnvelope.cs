using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>K5 is rendering only. No child transforms, colliders, registrations,
/// selection bounds, original materials or persisted state are ever changed.</summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class BistroBuilderEditorV2SelectionEnvelope : MonoBehaviour
{
    [SerializeField] private Color satinYellow = new Color(.95f,.73f,.22f,.55f);
    [SerializeField, Range(.5f,3)] private float edgePixels = 1.35f;
    [SerializeField, Range(0,.01f)] private float riseMeters = .004f;
    [SerializeField, Range(.1f,1)] private float riseSeconds = .25f;
    [SerializeField, Range(0,1)] private float horizontalPixels = .45f;
    [SerializeField, Range(0,1)] private float verticalPixels = .7f;
    private sealed class TargetState
    {
        public RestaurantPlaceableObject Target;
        public MeshFilter[] Filters;
        public BistroBuilderTableParametricGeometry Parametric;
        public float Appeared;
        public bool Desired;
    }
    private sealed class MeshState { public Mesh Source, Draw; public int Version; public bool Smoothed; public Task<List<Vector3>> Work; public CancellationTokenSource Cancel; }
    private static readonly SemaphoreSlim smoothingSlots=new SemaphoreSlim(2);
    private int meshInstallFrame=-1;
    private readonly Dictionary<RestaurantPlaceableObject,TargetState> targets = new Dictionary<RestaurantPlaceableObject,TargetState>();
    private readonly Dictionary<Mesh,MeshState> meshes = new Dictionary<Mesh,MeshState>();
    private readonly List<RestaurantPlaceableObject> remove = new List<RestaurantPlaceableObject>();
    private readonly HashSet<Transform> drawn = new HashSet<Transform>();
    private readonly Plane[] planes = new Plane[6];
    private MaterialPropertyBlock properties;
    private BistroBuilderEditorV2ResizeService resize;
    private BistroBuilderEditorV2SelectionCoordinator selection;
    private RestaurantEditModeService mode;
    private RestaurantPlaceableRegistry registry;
    private RestaurantEditInteractionController interaction;
    private Material edge, film;
    private static BistroBuilderEditorV2SelectionEnvelope instance;
    public int RenderedTargetCount => drawn.Count;
    public Vector2 CurrentMicroShift { get; private set; }
    public bool IsAvailable => edge != null && film != null;
    public bool IsRendered(Transform target) => target != null && drawn.Contains(target);
    public static bool ReplacesSceneSelection(Transform target)
    {
        if (instance == null || target == null || !instance.IsAvailable) return false;
        var owner = target.GetComponentInParent<RestaurantPlaceableObject>();
        return owner != null && instance.drawn.Contains(owner.transform);
    }
    private void Awake()
    {
        properties=new MaterialPropertyBlock();
        instance=this; resize=GetComponent<BistroBuilderEditorV2ResizeService>();
        var shader=Resources.Load<Shader>("BistroBuilder/UI/SelectionEnvelopeK5");
        if(shader==null || !shader.isSupported)return;
        edge=new Material(shader){name="K5_SatinEdge",hideFlags=HideFlags.HideAndDontSave}; edge.SetFloat("_Cull",1);
        film=new Material(shader){name="K5_ClearFilm",hideFlags=HideFlags.HideAndDontSave}; film.SetFloat("_Cull",2);
    }
    private void Want(RestaurantPlaceableObject target)
    {
        if(target==null || !target.isActiveAndEnabled)return;
        if(!targets.TryGetValue(target,out var state))
        {
            state=new TargetState { Target=target, Filters=target.GetComponentsInChildren<MeshFilter>(),
                Parametric=target.GetComponent<BistroBuilderTableParametricGeometry>(), Appeared=Time.unscaledTime };
            targets.Add(target,state);
        }
        state.Desired=true;
    }
    private void LateUpdate()
    {
        drawn.Clear(); if(!IsAvailable)return;
        if(mode==null)mode=FindFirstObjectByType<RestaurantEditModeService>();
        if(mode==null || !mode.IsEditModeActive){ClearTargets();return;}
        if(selection==null)selection=FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>();
        if(registry==null)registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if(interaction==null)interaction=FindFirstObjectByType<RestaurantEditInteractionController>();
        Camera camera=interaction!=null?interaction.ResizeInteractionCamera:Camera.main;
        if(camera==null)return;
        foreach(var pair in targets)pair.Value.Desired=false;
        if(resize!=null)foreach(var seat in resize.HighlightedSeats)if(seat!=null)Want(seat.GetComponent<RestaurantPlaceableObject>());
        if(selection!=null && registry!=null && (interaction==null || !interaction.HasActivePlacement || resize!=null && resize.IsActive))
            foreach(var selected in selection.SelectionSet)
                if(selected.kind==BistroBuilderEditorV2SelectionKind.Furniture && registry.TryGetByInstanceId(selected.stableId,out var item))Want(item);
        remove.Clear();
        foreach(var pair in targets)if(pair.Key==null || !pair.Value.Desired)remove.Add(pair.Key);
        foreach(var key in remove)targets.Remove(key);
        GeometryUtility.CalculateFrustumPlanes(camera,planes);
        float time=Time.unscaledTime;
        CurrentMicroShift=new Vector2(Mathf.Sin(time*2.1f)*horizontalPixels,Mathf.Sin(time*2.6f+.6f)*verticalPixels);
        foreach(var state in targets.Values)
        {
            float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-state.Appeared)/riseSeconds));
            properties.SetColor("_Tint",satinYellow); properties.SetFloat("_Opacity",reveal);
            properties.SetFloat("_Lift",riseMeters*reveal);
            properties.SetVector("_MicroShift",new Vector4(CurrentMicroShift.x*reveal,CurrentMicroShift.y*reveal,0,0));
            int version=state.Parametric!=null?state.Parametric.RebuildCount:0;
            bool any=false;
            foreach(var filter in state.Filters)
            {
                if(filter==null || !filter.gameObject.activeInHierarchy || filter.sharedMesh==null)continue;
                var renderer=filter.GetComponent<MeshRenderer>();
                if(renderer==null || !renderer.enabled || !GeometryUtility.TestPlanesAABB(planes,renderer.bounds))continue;
                var geometry=ResolveMesh(filter.sharedMesh,version);
                properties.SetFloat("_HasSmoothNormals",geometry.Smoothed?1:0);
                for(int sub=0;sub<geometry.Draw.subMeshCount;sub++)
                {
                    properties.SetFloat("_Surface",0);properties.SetFloat("_ShellPixels",edgePixels);
                    var draw=new RenderParams(edge){layer=filter.gameObject.layer,camera=camera,worldBounds=renderer.bounds,matProps=properties,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,lightProbeUsage=LightProbeUsage.Off,forceMeshLod=-1};
                    Graphics.RenderMesh(draw,geometry.Draw,sub,filter.transform.localToWorldMatrix);
                    properties.SetFloat("_Surface",1);properties.SetFloat("_ShellPixels",edgePixels*.35f);
                    draw.material=film;
                    Graphics.RenderMesh(draw,geometry.Draw,sub,filter.transform.localToWorldMatrix);
                }
                any=true;
            }
            if(any)drawn.Add(state.Target.transform);
        }
    }
    private MeshState ResolveMesh(Mesh source,int version)
    {
        if(meshes.TryGetValue(source,out var cached) && cached.Version==version){CompleteSmoothing(cached);return cached;}
        if(cached!=null){cached.Cancel?.Cancel();if(cached.Draw!=source)Destroy(cached.Draw);}
        var state=new MeshState {Source=source,Draw=source,Version=version};
        if(source.isReadable)
        {
            var vertices=source.vertices;var normals=source.normals;
            if(normals.Length==vertices.Length)
            {
                if(vertices.Length<=4096)InstallSmoothing(state,Smooth(vertices,normals,CancellationToken.None));
                else{state.Cancel=new CancellationTokenSource();var token=state.Cancel.Token;state.Work=Task.Run(async()=>{await smoothingSlots.WaitAsync(token).ConfigureAwait(false);try{return Smooth(vertices,normals,token);}finally{smoothingSlots.Release();}},token);}
            }
        }
        meshes[source]=state;return state;
    }
    static List<Vector3> Smooth(Vector3[] vertices,Vector3[] normals,CancellationToken token)
    {
        // The worker owns copied arrays only. Unity objects and mesh uploads stay on the main thread.
        var sums=new Dictionary<Vector3Int,Vector3>(vertices.Length);
        for(int i=0;i<vertices.Length;i++){if((i&4095)==0)token.ThrowIfCancellationRequested();var key=Vector3Int.RoundToInt(vertices[i]*10000);sums.TryGetValue(key,out var sum);sums[key]=sum+normals[i];}
        var smooth=new List<Vector3>(vertices.Length);
        for(int i=0;i<vertices.Length;i++){if((i&4095)==0)token.ThrowIfCancellationRequested();smooth.Add(sums[Vector3Int.RoundToInt(vertices[i]*10000)].normalized);}
        return smooth;
    }
    void CompleteSmoothing(MeshState state)
    {
        if(state.Work==null||!state.Work.IsCompleted)return;
        if(state.Work.Status==TaskStatus.RanToCompletion){if(meshInstallFrame==Time.frameCount)return;InstallSmoothing(state,state.Work.Result);meshInstallFrame=Time.frameCount;}
        else if(state.Work.IsFaulted)Debug.LogWarning("K5 uses original normals: "+state.Work.Exception.GetBaseException().Message);
        state.Work=null;state.Cancel?.Dispose();state.Cancel=null;
    }
    void InstallSmoothing(MeshState state,List<Vector3> smooth)
    {
        state.Draw=Instantiate(state.Source);state.Draw.name="K5_VisualOnly_"+state.Source.name;state.Draw.hideFlags=HideFlags.HideAndDontSave;
        state.Draw.SetUVs(3,smooth);state.Smoothed=true;
    }
    private void ClearTargets()
    {
        targets.Clear();drawn.Clear();
        foreach(var mesh in meshes.Values){mesh.Cancel?.Cancel();if(mesh.Draw!=null && mesh.Draw!=mesh.Source)Destroy(mesh.Draw);}
        meshes.Clear();
    }
    private void OnDisable(){ClearTargets();}
    private void OnDestroy(){ClearTargets();if(edge!=null)Destroy(edge);if(film!=null)Destroy(film);if(instance==this)instance=null;}
}
