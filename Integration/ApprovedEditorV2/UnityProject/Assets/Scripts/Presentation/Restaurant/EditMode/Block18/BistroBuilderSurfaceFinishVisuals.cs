using System.Collections.Generic;
using UnityEngine;

/// <summary>Render-only projection of saved and draft finish patches; no colliders or spatial authority.</summary>
public static class BistroBuilderSurfaceFinishVisuals
{
    public static void Build(Transform parent, BistroBuilderEditDocument document,BistroBuilderEditId only=default)
    {
        var kit = BistroBuilderConstructionAssetKit.Load();
        if (document == null) return;
        var library=BistroBuilderSurfaceLibrary.Load();
        foreach (var patch in document.surfaces)
        {
            if(only.IsValid && (patch==null||patch.surfacePatchId!=only))continue;
            if (patch == null || patch.fallbackBoundary.Count < 3 || !BistroBuilderSurfaceCoverage.IsRole(patch.surfaceRole)) continue;
            var finish=library!=null?library.Find(patch.finishDefinitionId):null;
            var material=finish!=null && finish.Supports(patch.surfaceRole)?finish.material:
                patch.surfaceRole=="floor" && patch.finishDefinitionId=="finish.floor.default" && kit!=null?kit.floorMaterial:null;
            if(material==null)continue;
            bool continuous = UsesContinuousTexture(patch, finish);
            var mesh = Mesh(document, patch, continuous, finish);
            if (mesh == null) continue;
            string name = "SurfaceFinish_" + patch.surfacePatchId.Value;
            Transform surface = CreateRenderer(parent, name, mesh, material);
            if (patch.surfaceRole == "wall" || patch.surfaceRole == "skirting")
                BistroBuilderPerimeterFinishProjection.Build(surface, document, patch, material,
                    NestedLayer(document, patch) * .002f, continuous, finish);
        }
    }
    internal static Transform CreateRenderer(Transform parent, string name, Mesh mesh, Material material)
    {
        AnchorToWorld(mesh, parent);
        mesh.RecalculateTangents();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        return go.transform;
    }

    private static bool UsesContinuousTexture(BistroBuilderSurfaceFinishPatchRecord patch, BistroBuilderSurfaceLibrary.Finish finish) =>
        (finish != null && finish.continuousWallTexture) ||
        (BistroBuilderSurfaceCoverage.IsPremises(patch) && (patch.surfaceRole == "wall" || patch.surfaceRole == "skirting"));

    /// <summary>Converts a world-space mesh into the local space of the object that will hold it,
    /// so it renders exactly at its world coordinates whatever that object's position, rotation or scale.</summary>
    public static void AnchorToWorld(Mesh mesh,Transform holder)
    {
        if(mesh==null || holder==null)return;
        var toLocal=holder.worldToLocalMatrix;if(toLocal.isIdentity)return;
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var normalToLocal = holder.localToWorldMatrix.transpose;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = toLocal.MultiplyPoint3x4(vertices[i]);
        for (int i = 0; i < normals.Length; i++) normals[i] = normalToLocal.MultiplyVector(normals[i]).normalized;
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.RecalculateBounds();
    }
    public static Mesh Mesh(BistroBuilderEditDocument document,BistroBuilderSurfaceFinishPatchRecord patch)
    {
        var finish=BistroBuilderSurfaceLibrary.Load()?.Find(patch.finishDefinitionId);
        return Mesh(document, patch, UsesContinuousTexture(patch, finish), finish);
    }
    static Mesh Mesh(BistroBuilderEditDocument document, BistroBuilderSurfaceFinishPatchRecord patch,
        bool continuousWallTexture, BistroBuilderSurfaceLibrary.Finish finish)
    {
        float layer=NestedLayer(document,patch)*.002f;
        if(patch.surfaceRole=="floor" || patch.surfaceRole=="ceiling")
        {
            float elevation=patch.surfaceRole=="ceiling"?BistroBuilderSurfaceCoverage.CeilingElevation(document,patch)-.006f-layer:BistroBuilderSurfaceCoverage.IsPremises(patch)?.003f:.005f+layer;
            if(patch.surfaceRole=="ceiling" && elevation<=0)return null;
            var mesh=BistroBuilderPlanarGeometryBuilder.BuildHorizontalPolygon(patch.fallbackBoundary,elevation);
            if(patch.surfaceRole=="ceiling")
            {var triangles=mesh.triangles;for(int i=0;i<triangles.Length;i+=3){int swap=triangles[i];triangles[i]=triangles[i+1];triangles[i+1]=swap;}mesh.triangles=triangles;mesh.RecalculateNormals();}
            mesh.name="BB_Surface_"+patch.surfaceRole;return mesh;
        }
        var faces=BistroBuilderSurfaceCoverage.Faces(document,patch,layer,true);if(faces.Count==0)return null;
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        var profileFaces = patch.surfaceRole == "wall" && finish != null && finish.HasFlutes ? new HashSet<int>() : null;
        foreach(var f in faces)
        {
            if (f.verticalWallFace) profileFaces?.Add(vertices.Count / 4);
            int n=vertices.Count;vertices.Add(f.a);vertices.Add(f.b);vertices.Add(f.c);vertices.Add(f.d);
            float width=Vector3.Distance(f.a,f.b),height=Vector3.Distance(f.a,f.d);
            // Preserve wall courses and dado height across openings instead of restarting each rectangle.
            var origin=continuousWallTexture?f.textureOrigin:Vector2.zero;
            uv.Add(origin);uv.Add(origin+new Vector2(width,0));uv.Add(origin+new Vector2(width,height));uv.Add(origin+new Vector2(0,height));
            // Coverage already orders each face toward its coated side,
            // including reversed boundaries and exterior finishes.
            indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        var result=new Mesh{name="BB_Surface_"+patch.surfaceRole};
        if(vertices.Count>65535)result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        result.SetVertices(vertices);result.SetUVs(0,uv);result.SetTriangles(indices,0);result.RecalculateNormals();result.RecalculateBounds();
        if (profileFaces != null) BistroBuilderWallFinishRelief.Apply(result, finish.flutePitchMeters, finish.fluteDepthMeters, profileFaces);
        return result;
    }
    static int NestedLayer(BistroBuilderEditDocument document,BistroBuilderSurfaceFinishPatchRecord patch)
    {
        if(BistroBuilderSurfaceCoverage.IsPremises(patch))return 0;
        int layer=0;float area=BistroBuilderSurfaceCoverage.PolygonArea(patch.fallbackBoundary);
        foreach(var other in document.surfaces)
        {
            if(other==null || other.surfacePatchId==patch.surfacePatchId || other.surfaceRole!=patch.surfaceRole || other.buildPlaneId!=patch.buildPlaneId || other.fallbackBoundary.Count<3 || BistroBuilderSurfaceCoverage.PolygonArea(other.fallbackBoundary)<=area+.001f)continue;
            bool contained=true;
            foreach(var point in patch.fallbackBoundary)
            {
                if(BistroBuilderSurfaceCoverage.Contains(other.fallbackBoundary,point))continue;
                bool edge=false;
                for(int i=0;i<other.fallbackBoundary.Count;i++)
                {
                    var a=other.fallbackBoundary[i];var delta=other.fallbackBoundary[(i+1)%other.fallbackBoundary.Count]-a;
                    float t=Mathf.Clamp01(Vector2.Dot(point-a,delta)/Mathf.Max(.000001f,delta.sqrMagnitude));
                    if(Vector2.Distance(point,a+t*delta)<.001f){edge=true;break;}
                }
                if(!edge){contained=false;break;}
            }
            if(contained)layer++;
        }
        return layer;
    }
}
