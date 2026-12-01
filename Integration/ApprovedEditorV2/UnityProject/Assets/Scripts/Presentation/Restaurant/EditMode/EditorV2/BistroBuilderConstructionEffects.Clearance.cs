using System.Collections.Generic;
using BistroBuilder.ConstructionAuthoring;
using UnityEngine;

public sealed partial class BistroBuilderConstructionEffects
{
    readonly List<Bounds> clearanceBounds=new List<Bounds>(256);
    readonly List<Renderer> clearanceScratch=new List<Renderer>(256);
    readonly float[] ghostHinges={86,86,86,86},confirmHinges={86,86,86,86};
    RestaurantPlaceableRegistry clearanceFurniture;BistroBuilderArchitectureRuntimeMaterializer clearanceArchitecture;

    // Read-only presentation clearance. It never decides whether construction is legal.
    // Cache once per gesture/confirmation; no scene scans or physics authority in the render loop.
    void CacheClearance()
    {
        clearanceBounds.Clear();
        if(clearanceFurniture==null)clearanceFurniture=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        if(clearanceArchitecture==null)clearanceArchitecture=FindFirstObjectByType<BistroBuilderArchitectureRuntimeMaterializer>();
        if(clearanceFurniture!=null)foreach(var placeable in clearanceFurniture.RegisteredPlaceables)
        {
            if(placeable==null)continue;clearanceScratch.Clear();placeable.GetComponentsInChildren<Renderer>(false,clearanceScratch);AddClearanceBounds();
        }
        if(clearanceArchitecture!=null){clearanceScratch.Clear();clearanceArchitecture.GetComponentsInChildren<Renderer>(false,clearanceScratch);AddClearanceBounds();}
        clearanceScratch.Clear();tool.GetComponentsInChildren<Renderer>(false,clearanceScratch);
        for(int i=0;i<clearanceScratch.Count;i++)
        {
            var renderer=clearanceScratch[i];if(!renderer.enabled||hidden.Contains(renderer))continue;
            var node=renderer.transform;bool draft=false;
            while(node!=null&&node!=tool.transform){if(node.name.StartsWith("DraftWall3D_")){draft=true;break;}node=node.parent;}
            if(draft&&renderer.bounds.max.y>.09f)clearanceBounds.Add(renderer.bounds);
        }
    }
    void AddClearanceBounds()
    {
        for(int i=0;i<clearanceScratch.Count;i++)
        {var renderer=clearanceScratch[i];if(renderer.enabled&&renderer.bounds.max.y>.09f)clearanceBounds.Add(renderer.bounds);}
    }
    void PrepareHinges(IReadOnlyList<WallPose> poses,float h,float d,float[] limits)
    {
        for(int i=0;i<poses.Count&&i<limits.Length;i++)
        {
            Vector3 origin=new Vector3(poses[i].Start.x,0,poses[i].Start.y),axis=new Vector3(poses[i].End.x-poses[i].Start.x,0,poses[i].End.y-poses[i].Start.y).normalized;
            limits[i]=LimitHinge(origin,axis,poses[i].Length,h,d,clearanceBounds);
        }
    }
    public static float LimitHinge(Vector3 origin,Vector3 axis,float length,float h,float d,IReadOnlyList<Bounds> obstacles)
    {
        Vector3 outward=Vector3.Cross(Vector3.up,axis),absAxis=new Vector3(Mathf.Abs(axis.x),0,Mathf.Abs(axis.z)),absOut=new Vector3(Mathf.Abs(outward.x),0,Mathf.Abs(outward.z));
        float available=h;
        for(int i=0;i<obstacles.Count;i++)
        {
            var b=obstacles[i];if(b.max.y<=origin.y+.06f||b.min.y>=origin.y+h)continue;
            Vector3 delta=b.center-origin;float along=Vector3.Dot(delta,axis),alongRadius=Vector3.Dot(b.extents,absAxis);
            if(along+alongRadius<=.015f||along-alongRadius>=length-.015f)continue;
            float offset=Vector3.Dot(delta,outward),radius=Vector3.Dot(b.extents,absOut);
            if(offset+radius<=-d*.5f-.015f)continue;
            available=Mathf.Min(available,Mathf.Max(0,offset-radius-d*.5f-.035f));
        }
        return Mathf.Min(86,Mathf.Asin(Mathf.Clamp01(available/h))*Mathf.Rad2Deg);
    }
}
