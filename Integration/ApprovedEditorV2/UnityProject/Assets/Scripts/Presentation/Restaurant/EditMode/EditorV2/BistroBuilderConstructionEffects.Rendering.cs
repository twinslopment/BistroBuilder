using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class BistroBuilderConstructionEffects
{
    static void CopySurface(Material target,Material source)
    {
        target.SetTexture("_BaseMap",source!=null&&source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):Texture2D.whiteTexture);
        target.SetTextureScale("_BaseMap",source!=null&&source.HasProperty("_BaseMap")?source.GetTextureScale("_BaseMap"):Vector2.one);
        target.SetTextureOffset("_BaseMap",source!=null&&source.HasProperty("_BaseMap")?source.GetTextureOffset("_BaseMap"):Vector2.zero);
        target.SetFloat("_Smoothness",source!=null&&source.HasProperty("_Smoothness")?source.GetFloat("_Smoothness"):.24f);
        target.SetFloat("_Metallic",source!=null&&source.HasProperty("_Metallic")?source.GetFloat("_Metallic"):0);
    }
    static Texture2D BuildPlasterDetail()
    {
        const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="BB_CinematicPlaster",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4,hideFlags=HideFlags.DontSave};
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float u=x/16f,v=y/16f,n=Mathf.PerlinNoise(u,v);
            pixels[y*size+x]=new Color(n,.5f+(Mathf.PerlinNoise(u+.04f,v)-n)*2,.5f+(Mathf.PerlinNoise(u,v+.04f)-n)*2,1);
        }
        texture.SetPixels(pixels);texture.Apply(true,true);return texture;
    }
    static Mesh BuildSphere()
    {
        const int columns=12,rows=8;var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
        for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++){float a=x*Mathf.PI*2/columns,b=y*Mathf.PI/rows;var n=new Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a));vertices.Add(n*.5f);normals.Add(n);}
        for(int y=0;y<rows;y++)for(int x=0;x<columns;x++){int a=y*(columns+1)+x,b=a+columns+1;triangles.Add(a);triangles.Add(a+1);triangles.Add(b);triangles.Add(b);triangles.Add(a+1);triangles.Add(b+1);}
        var mesh=new Mesh{name="BB_Effects_SharedSmoothSphere"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();return mesh;
    }
    public sealed partial class Pool
    {
        readonly List<MeshRenderer> renderers=new List<MeshRenderer>(160);MaterialPropertyBlock properties;
        Transform root;Material lit,metal,glass,guide;Mesh cube,sphere;Vector3 origin;Quaternion rotation;float wallLength=1;int used;bool canonicalHandoff;GlowBatch glow;SolidBatch solids;
        public int Used=>used+(solids==null?0:solids.Count);public int GlowCount=>glow!=null?glow.Count:0;public float Face{get;private set;}=1;
        static readonly int TintId=Shader.PropertyToID("_Tint"),DimensionsId=Shader.PropertyToID("_Dimensions"),ParametersId=Shader.PropertyToID("_Parameters");
        public void Init(Transform parent,Material solid,Material brass,Material shell,Material ghost,Material luminous,Mesh boxMesh,Mesh sphereMesh,string name)
        {
            properties=new MaterialPropertyBlock();
            root=new GameObject(name).transform;root.SetParent(parent,false);lit=solid;metal=brass;glass=shell;guide=ghost;cube=boxMesh;sphere=sphereMesh;glow=new GlowBatch(root,luminous);solids=new SolidBatch(root,lit);
        }
        public void Warm(int count){for(int i=0;i<count;i++)Part(Vector3.zero,Quaternion.identity,Vector3.one,Color.white,1,cube,new Vector4(1,-5,1,0));Clear();}
        public void Begin(Camera camera,bool handoff=false){used=0;canonicalHandoff=handoff;if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);glow.Begin(camera);solids.Begin();}
        public void SetSurface(Material source){if(lit!=null)CopySurface(lit,source);solids?.SetSurface(source);}
        public void WallFrame(Vector3 point,Quaternion direction,float length=1)
        {origin=point;rotation=direction;wallLength=length;Face=glow.Camera!=null&&Vector3.Dot(glow.Camera.transform.position-origin,rotation*Vector3.forward)<0?-1:1;}
        public void WallBox(float x,float y,float z,float sx,float sy,float sz,Color color,int kind,float angle=0,Vector4? parameters=null,Vector2? uvOrigin=null)
        {Part(origin+rotation*new Vector3(x,y,z),rotation*Quaternion.Euler(angle,0,0),new Vector3(Mathf.Max(.001f,sx),Mathf.Max(.001f,sy),Mathf.Max(.001f,sz)),color,kind,cube,parameters??new Vector4(1,-5,1,0),uvOrigin);}
        public void WallSphere(float x,float y,float z,float sx,float sy,float sz,Color color,int kind)
        {Part(origin+rotation*new Vector3(x,y,z),rotation,new Vector3(sx,sy,sz),color,kind,sphere,new Vector4(1,-5,1,0));}
        void Part(Vector3 position,Quaternion orientation,Vector3 scale,Color tint,int kind,Mesh mesh,Vector4 parameters,Vector2? uvOrigin=null)
        {
            if(tint.a<.001f)return;
            if(kind==0&&canonicalHandoff)return;
            if(kind==0&&mesh==cube){solids.Box(position,orientation,scale,tint,parameters,uvOrigin??Vector2.zero,wallLength);return;}
            if(used==renderers.Count){var go=new GameObject("Visual_"+used);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>();var r=go.AddComponent<MeshRenderer>();r.receiveShadows=true;renderers.Add(r);}
            var renderer=renderers[used++];var desired=kind==0?lit:kind==1?metal:kind==2?guide:glass;
            if(renderer.sharedMaterial!=desired)renderer.sharedMaterial=desired;
            var filter=renderer.GetComponent<MeshFilter>();if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
            renderer.shadowCastingMode=kind==0?ShadowCastingMode.On:ShadowCastingMode.Off;
            if(!renderer.enabled)renderer.enabled=true;renderer.transform.SetPositionAndRotation(position,orientation);renderer.transform.localScale=scale;
            properties.SetColor(TintId,tint);properties.SetVector(DimensionsId,scale);properties.SetVector(ParametersId,parameters);renderer.SetPropertyBlock(properties);
        }
        public void Beam(Vector3 a,Vector3 b,float diameter,Color color,float dashed=0)=>glow.Beam(origin+rotation*a,origin+rotation*b,diameter,color,dashed);
        public void Orb(Vector3 point,float diameter,Color color)=>glow.Billboard(origin+rotation*point,diameter,color,1);
        public void Star(Vector3 point,float diameter,Color color)=>glow.Billboard(origin+rotation*point,diameter,color,3);
        public void Ring(Vector3 point,float diameter,Color color)=>glow.Billboard(origin+rotation*point,diameter,color,2);
        public void FloorRing(Vector3 point,float diameter,Color color)=>glow.Quad(origin+rotation*point,Vector3.right*diameter/2,Vector3.forward*diameter/2,color,new Vector4(2,1,0,0));
        public void WorldBeam(Vector3 a,Vector3 b,float diameter,Color color)=>glow.Beam(a,b,diameter,color,0);
        public void WorldWash(Vector3 point,Vector2 size,Color color)=>glow.Quad(point,Vector3.right*size.x/2,Vector3.forward*size.y/2,color,new Vector4(4,1,0,0));
        public void OrganicHalf(float length,float height,float depth,float fill,int side,int seed,float relief,int rows,Color tint)
        {if(!canonicalHandoff)solids.OrganicHalf(origin,rotation,length,height,depth,fill,side,seed,relief,rows,tint);}
        public void End(){for(int i=used;i<renderers.Count;i++)if(renderers[i].enabled)renderers[i].enabled=false;glow.End();solids.End();}
        public void Clear(){used=0;for(int i=0;i<renderers.Count;i++)if(renderers[i]!=null&&renderers[i].enabled)renderers[i].enabled=false;glow?.Clear();solids?.Clear();if(root!=null)root.gameObject.SetActive(false);}
        public void Dispose(){glow?.Dispose();solids?.Dispose();if(root!=null)UnityEngine.Object.Destroy(root.gameObject);}
    }
    /// <summary>One opaque mesh + shadow submission for all rigid panels, strata and zipper teeth.
    /// Lists retain their capacity. Each box carries per-vertex dimensions and sweep data.</summary>
    sealed partial class SolidBatch
    {
        readonly List<Vector3> vertices=new List<Vector3>(8192),normals=new List<Vector3>(8192),dimensions=new List<Vector3>(8192);
        readonly List<Vector3> locals=new List<Vector3>(8192);readonly List<Vector2> surfaceUvs=new List<Vector2>(8192);readonly List<Color> colors=new List<Color>(8192);readonly List<Vector4> parameters=new List<Vector4>(8192);readonly List<int> indices=new List<int>(12288);
        readonly Mesh mesh;readonly MeshRenderer renderer;readonly Material material;Vector3 origin;Quaternion rotation;
        Vector2 uvOrigin;float wallLength;bool absoluteUv;
        readonly bool linearSpace=QualitySettings.activeColorSpace==ColorSpace.Linear;
        readonly float[] frontGrid=new float[65*5];
        Color vertexColor;Vector3 inverseSize;
        void PrepareVertexData(Color color,Vector3 size)
        {vertexColor=linearSpace?color.linear:color;inverseSize=new Vector3(1/size.x,1/size.y,1/size.z);}
        public int Count{get;private set;}
        public SolidBatch(Transform parent,Material lit)
        {
            material=new Material(lit){name="BB_ConstructionSolidBatch",hideFlags=HideFlags.DontSave};material.EnableKeyword("_EFFECTS_BATCH");
            var root=new GameObject("LitArchitectureBatch").transform;root.SetParent(parent,false);root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            mesh=new Mesh{name="BB_ConstructionSolidBuffer"};mesh.MarkDynamic();root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;renderer.enabled=false;
        }
        public void SetSurface(Material source)=>CopySurface(material,source);
        public void Begin(){Count=0;vertices.Clear();normals.Clear();dimensions.Clear();colors.Clear();locals.Clear();surfaceUvs.Clear();parameters.Clear();indices.Clear();}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Vector3 size,Vector4 data)
        {
            int offset=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            // Mesh vertex colours are raw shader data. Material Color properties are sRGB-authored.
            // Convert explicitly so a batched panel does not brighten at the canonical URP/Lit handoff.
            for(int j=0;j<4;j++){normals.Add(n);dimensions.Add(size);colors.Add(vertexColor);parameters.Add(data);}
            indices.Add(offset);indices.Add(offset+1);indices.Add(offset+2);indices.Add(offset);indices.Add(offset+2);indices.Add(offset+3);
        }
        Vector3 World(Vector3 local)=>origin+rotation*local;
        void LocalQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,Vector3 size,Vector4 data)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            surfaceUvs.Add(SurfaceUv(a,n,size));surfaceUvs.Add(SurfaceUv(b,n,size));surfaceUvs.Add(SurfaceUv(c,n,size));surfaceUvs.Add(SurfaceUv(d,n,size));
            locals.Add(Vector3.Scale(a,inverseSize));locals.Add(Vector3.Scale(b,inverseSize));
            locals.Add(Vector3.Scale(c,inverseSize));locals.Add(Vector3.Scale(d,inverseSize));
            Quad(World(a),World(b),World(c),World(d),rotation*n,size,data);
        }
        Vector2 SurfaceUv(Vector3 p,Vector3 n,Vector3 size)
        {
            float x=absoluteUv?p.x:p.x+size.x*.5f,y=absoluteUv?p.y:p.y+size.y*.5f;
            if(Mathf.Abs(n.z)>.65f)return new Vector2(n.z>0?x+uvOrigin.x:wallLength-x-uvOrigin.x,y+uvOrigin.y);
            if(Mathf.Abs(n.x)>.65f)return new Vector2(n.x>0?size.z*.5f-p.z:p.z+size.z*.5f,y+uvOrigin.y);
            return new Vector2(x+uvOrigin.x,n.y>0?size.z*.5f-p.z:p.z+size.z*.5f);
        }
        public void Box(Vector3 center,Quaternion direction,Vector3 size,Color color,Vector4 data,Vector2 surfaceOrigin,float fullLength)
        {
            Count++;origin=center;rotation=direction;uvOrigin=surfaceOrigin;wallLength=fullLength;absoluteUv=false;float x=size.x*.5f,y=size.y*.5f,z=size.z*.5f;
            PrepareVertexData(color,size);
            LocalQuad(new Vector3(-x,-y,z),new Vector3(x,-y,z),new Vector3(x,y,z),new Vector3(-x,y,z),color,size,data);
            LocalQuad(new Vector3(x,-y,-z),new Vector3(-x,-y,-z),new Vector3(-x,y,-z),new Vector3(x,y,-z),color,size,data);
            LocalQuad(new Vector3(-x,y,z),new Vector3(x,y,z),new Vector3(x,y,-z),new Vector3(-x,y,-z),color,size,data);
            LocalQuad(new Vector3(-x,-y,-z),new Vector3(x,-y,-z),new Vector3(x,-y,z),new Vector3(-x,-y,z),color,size,data);
            LocalQuad(new Vector3(x,-y,z),new Vector3(x,-y,-z),new Vector3(x,y,-z),new Vector3(x,y,z),color,size,data);
            LocalQuad(new Vector3(-x,-y,-z),new Vector3(-x,-y,z),new Vector3(-x,y,z),new Vector3(-x,y,-z),color,size,data);
        }
        float Boundary(float y,float z,float l,float h,float d,float fill,int side,int seed,float relief)
        {
            float growth=Mathf.Sin(fill*Mathf.PI),n=(Mathf.PerlinNoise(y*4.6f+seed*3.13f,z*9.3f+seed*.43f)-.5f)*2;
            float edge=Mathf.Clamp(l*fill*.5f+(n*relief+(1-Mathf.Pow(z/(d*.5f),2))*.045f)*growth,.002f,l*.5f);
            return side==0?edge:l-edge;
        }
        public void OrganicHalf(Vector3 position,Quaternion direction,float l,float h,float d,float fill,int side,int seed,float relief,int rows,Color tint)
        {
            Count++;origin=position;rotation=direction;uvOrigin=Vector2.zero;wallLength=l;absoluteUv=true;var size=new Vector3(l,h,d);var data=new Vector4(1,-5,1,0);float end=side==0?0:l;Color Plaster=tint;
            PrepareVertexData(tint,size);
            // Each spatial sample is shared by adjacent cap/face quads. Evaluate coherent noise once.
            if(rows<1||rows>64)throw new System.ArgumentOutOfRangeException(nameof(rows));
            for(int row=0;row<=rows;row++)for(int column=0;column<=4;column++)
                frontGrid[row*5+column]=Boundary(h*row/rows,d*(column/4f-.5f),l,h,d,fill,side,seed,relief);
            for(int row=0;row<rows;row++)
            {
                float ya=h*row/rows,yb=h*(row+1)/rows;
                float xa=frontGrid[row*5],xb=frontGrid[(row+1)*5];
                float xc=frontGrid[row*5+4],xd=frontGrid[(row+1)*5+4];
                // Both end-grown volumes are closed, with a continuous, irregular cap: no disconnected spheres.
                if(side==0)
                {
                    LocalQuad(new Vector3(end,ya,d/2),new Vector3(xc,ya,d/2),new Vector3(xd,yb,d/2),new Vector3(end,yb,d/2),Plaster,size,data);
                    LocalQuad(new Vector3(xa,ya,-d/2),new Vector3(end,ya,-d/2),new Vector3(end,yb,-d/2),new Vector3(xb,yb,-d/2),Plaster,size,data);
                }
                else
                {
                    LocalQuad(new Vector3(xc,ya,d/2),new Vector3(end,ya,d/2),new Vector3(end,yb,d/2),new Vector3(xd,yb,d/2),Plaster,size,data);
                    LocalQuad(new Vector3(end,ya,-d/2),new Vector3(xa,ya,-d/2),new Vector3(xb,yb,-d/2),new Vector3(end,yb,-d/2),Plaster,size,data);
                }
                for(int column=0;column<4;column++)
                {
                    float za=d*(column/4f-.5f),zb=d*((column+1)/4f-.5f);
                    var a=new Vector3(frontGrid[row*5+column],ya,za);var b=new Vector3(frontGrid[(row+1)*5+column],yb,za);
                    var c=new Vector3(frontGrid[(row+1)*5+column+1],yb,zb);var e=new Vector3(frontGrid[row*5+column+1],ya,zb);
                    if(side==0)LocalQuad(a,b,c,e,Plaster,size,data);else LocalQuad(e,c,b,a,Plaster,size,data);
                }
                if(row==0||row==rows-1)
                {
                    float y=row==0?ya:yb;
                    for(int col=0;col<4;col++)
                    {
                        float za=d*(col/4f-.5f),zb=d*((col+1)/4f-.5f);int edgeRow=row==0?0:rows;float a=frontGrid[edgeRow*5+col],b=frontGrid[edgeRow*5+col+1];
                        var v0=new Vector3(end,y,za);var v1=new Vector3(a,y,za);var v2=new Vector3(b,y,zb);var v3=new Vector3(end,y,zb);
                        if((side==0)==(row==0))LocalQuad(v0,v1,v2,v3,Plaster,size,data);else LocalQuad(v3,v2,v1,v0,Plaster,size,data);
                    }
                }
            }
            // Outer vertical end closes the half volume.
            if(side==0)LocalQuad(new Vector3(end,0,-d/2),new Vector3(end,0,d/2),new Vector3(end,h,d/2),new Vector3(end,h,-d/2),Plaster,size,data);
            else LocalQuad(new Vector3(end,0,d/2),new Vector3(end,0,-d/2),new Vector3(end,h,-d/2),new Vector3(end,h,d/2),Plaster,size,data);
        }
        public void End()
        {
            if(vertices.Count==0){renderer.enabled=false;return;}
            mesh.Clear(false);mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,dimensions);mesh.SetUVs(1,parameters);mesh.SetUVs(2,locals);mesh.SetUVs(3,surfaceUvs);mesh.SetTriangles(indices,0,true);renderer.enabled=true;
        }
        public void Clear(){Begin();renderer.enabled=false;}
        public void Dispose(){UnityEngine.Object.Destroy(material);UnityEngine.Object.Destroy(mesh);}
    }
    /// <summary>All filaments, halos, particles and rings share one dynamic quad buffer and one draw.</summary>
    sealed class GlowBatch
    {
        readonly List<Vector3> vertices=new List<Vector3>(4096);readonly List<Color> colors=new List<Color>(4096);
        readonly List<Vector2> uv=new List<Vector2>(4096);readonly List<Vector4> data=new List<Vector4>(4096);readonly List<int> triangles=new List<int>(6144);
        readonly Mesh mesh;readonly MeshRenderer renderer;readonly Transform root;
        public Camera Camera{get;private set;}public int Count=>vertices.Count/4;
        public GlowBatch(Transform parent,Material material)
        {
            root=new GameObject("FilamentsAndHalos").transform;root.SetParent(parent,false);root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            mesh=new Mesh{name="BB_Effects_OneGlowBuffer"};mesh.MarkDynamic();root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;
        }
        public void Begin(Camera camera){Camera=camera;vertices.Clear();colors.Clear();uv.Clear();data.Clear();triangles.Clear();}
        public void Billboard(Vector3 center,float diameter,Color tint,float kind)
        {if(Camera==null)return;Quad(center,Camera.transform.right*diameter*.5f,Camera.transform.up*diameter*.5f,tint,new Vector4(kind,1,0,0));}
        public void Beam(Vector3 a,Vector3 b,float diameter,Color tint,float dashed)
        {
            if(Camera==null||tint.a<.001f)return;Vector3 axis=b-a;float length=axis.magnitude;if(length<.001f)return;
            Vector3 view=Camera.transform.position-(a+b)*.5f,side=Vector3.Cross(view,axis).normalized;
            if(side.sqrMagnitude<.1f)side=Camera.transform.up;
            Quad((a+b)*.5f,axis*.5f,side*diameter*.5f,tint,new Vector4(0,Mathf.Max(2,length/diameter),dashed,0));
        }
        public void Quad(Vector3 center,Vector3 right,Vector3 up,Color tint,Vector4 parameters)
        {
            if(tint.a<.001f)return;int v=vertices.Count;
            vertices.Add(center-right-up);vertices.Add(center+right-up);vertices.Add(center+right+up);vertices.Add(center-right+up);
            uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
            for(int i=0;i<4;i++){colors.Add(tint);data.Add(parameters);}
            triangles.Add(v);triangles.Add(v+1);triangles.Add(v+2);triangles.Add(v);triangles.Add(v+2);triangles.Add(v+3);
        }
        public void End()
        {
            if(vertices.Count==0){renderer.enabled=false;return;}
            mesh.Clear(false);mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,data);mesh.SetTriangles(triangles,0,true);
            renderer.enabled=true;
        }
        public void Clear(){vertices.Clear();if(renderer!=null)renderer.enabled=false;}
        public void Dispose(){UnityEngine.Object.Destroy(mesh);}
    }
}
