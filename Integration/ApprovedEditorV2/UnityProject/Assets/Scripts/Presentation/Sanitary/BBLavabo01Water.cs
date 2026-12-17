using UnityEngine;
using UnityEngine.Rendering;
[DisallowMultipleComponent]
public sealed class BBLavabo01Water : MonoBehaviour
{
    [SerializeField] Transform lever, outlet, impact;
    [SerializeField] Material waterMaterial;
    [SerializeField] Quaternion closedRotation, openRotation;
    [SerializeField, Min(.01f)] float travelTime = .4f;
    [SerializeField, Min(.001f)] float fullRadius = .0055f;
    float target, current, reach, clock;
    Mesh mesh, splashMesh;
    MeshRenderer streamRenderer, splashRenderer;
    const int Sides=12, Rings=17, Drops=8;
    Vector3[] vertices = new Vector3[Sides*Rings];
    Vector3[] dropVertices = new Vector3[Drops*6];
    public float CurrentFlow => current;
    public bool IsWaterRunning => streamRenderer!=null && streamRenderer.enabled;
    public bool IsFullyOpen => current>=.999f;
    public bool IsFullyClosed => current<=.001f;
    public void Configure(Transform handle, Transform start, Transform end, Quaternion shut, Quaternion raised, Material material)
    {
        lever=handle; outlet=start; impact=end; closedRotation=shut; openRotation=raised; waterMaterial=material;
        lever.localRotation=closedRotation;
    }
    public void Open() => SetFlow(1);
    public void Close() => SetFlow(0);
    public void SetFlow(float fraction) => target=Mathf.Clamp01(fraction);
    void Update() => Advance(Time.deltaTime);
    void OnDisable()
    {
        target=current=reach=0;
        if(lever!=null) lever.localRotation=closedRotation;
        if(streamRenderer!=null) streamRenderer.enabled=false;
        if(splashRenderer!=null) splashRenderer.enabled=false;
    }
    Mesh MakeMesh(string label, Vector3[] verts, int[] indices, out MeshRenderer renderer)
    {
        var g=new GameObject(label);g.transform.SetParent(transform,false);
        var mf=g.AddComponent<MeshFilter>();renderer=g.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=waterMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;
        var m=new Mesh {name=label};m.MarkDynamic();m.vertices=verts;m.triangles=indices;mf.sharedMesh=m;return m;
    }
    void EnsureFX()
    {
        if(mesh!=null) return;
        var ix=new int[(Rings-1)*Sides*6];int t=0;
        for(int j=0;j<Rings-1;j++)for(int k=0;k<Sides;k++){
            int a=j*Sides+k,b=j*Sides+(k+1)%Sides,c=b+Sides,d=a+Sides;
            ix[t++]=a;ix[t++]=b;ix[t++]=c;ix[t++]=a;ix[t++]=c;ix[t++]=d;
        }
        mesh=MakeMesh("Water_Stream_Runtime",vertices,ix,out streamRenderer);
        int[] unit={0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5};
        var dix=new int[Drops*unit.Length];
        for(int j=0;j<Drops;j++)for(int k=0;k<unit.Length;k++)dix[j*unit.Length+k]=6*j+unit[k];
        splashMesh=MakeMesh("Water_Splash_Runtime",dropVertices,dix,out splashRenderer);
    }
    // Public to support deterministic simulation tests and integration with custom time systems.
    public void Advance(float dt)
    {
        if(!lever || !outlet || !impact || !waterMaterial) return;
        dt=Mathf.Max(0,dt);
        current=Mathf.MoveTowards(current,target,dt/Mathf.Max(.01f,travelTime));
        lever.localRotation=Quaternion.Slerp(closedRotation,openRotation,Mathf.SmoothStep(0,1,current));
        bool on=current>.07f;
        reach=Mathf.MoveTowards(reach,on?1f:0f,dt/.14f);
        if(!on){ if(streamRenderer)streamRenderer.enabled=false; if(splashRenderer)splashRenderer.enabled=false; return; }
        EnsureFX();clock+=dt;
        Vector3 start=transform.InverseTransformPoint(outlet.position), end=transform.InverseTransformPoint(impact.position);
        Vector3 axis=(end-start).normalized, side=Vector3.Cross(axis,Vector3.forward).normalized;
        if(side.sqrMagnitude<.1f)side=Vector3.Cross(axis,Vector3.right).normalized;
        Vector3 other=Vector3.Cross(axis,side).normalized;
        float radius=fullRadius*Mathf.Sqrt(current);
        for(int j=0;j<Rings;j++){
            float s=(float)j/(Rings-1), f=s*reach;
            Vector3 center=Vector3.Lerp(start,end,f)+side*(Mathf.Sin(f*29-clock*20)*.00035f*f);
            float r=radius*(1-.28f*f)*(1+.055f*Mathf.Sin(f*42-clock*28));
            for(int k=0;k<Sides;k++){
                float a=k*Mathf.PI*2/Sides;vertices[j*Sides+k]=center+r*(Mathf.Cos(a)*side+Mathf.Sin(a)*other);
            }
        }
        mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
        streamRenderer.enabled=reach>.001f;
        splashRenderer.enabled=reach>.98f && current>.12f;
        if(splashRenderer.enabled){
            for(int i=0;i<Drops;i++){
                float p=Mathf.Repeat(clock*4.5f+i*.173f,1);
                float angle=i*2.399963f;Vector3 dir=side*Mathf.Cos(angle)+other*Mathf.Sin(angle);
                Vector3 c=end+dir*(p*.025f*current)-axis*(.012f*4*p*(1-p)*current);
                float r=.0009f*(1-.6f*p);int n=i*6;
                dropVertices[n]=c-axis*r*1.5f;dropVertices[n+1]=c+axis*r*1.5f;
                dropVertices[n+2]=c+side*r;dropVertices[n+3]=c+other*r;dropVertices[n+4]=c-side*r;dropVertices[n+5]=c-other*r;
            }
            splashMesh.vertices=dropVertices;splashMesh.RecalculateNormals();splashMesh.RecalculateBounds();
        }
    }
    void OnDestroy()
    {
        if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
        if(splashMesh){if(Application.isPlaying)Destroy(splashMesh);else DestroyImmediate(splashMesh);}
    }
}
