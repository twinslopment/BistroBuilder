using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shared geometric measurement for Finance and visual finish projections.
/// A vertical finish follows real walls and subtracts the union of hosted openings.</summary>
public static class BistroBuilderSurfaceCoverage
{
    public static BistroBuilderEditDocument WithPremises(BistroBuilderEditDocument source,IReadOnlyList<BistroBuilderWallRecord> walls,IReadOnlyList<BistroBuilderOpeningRecord> openings)
    {
        var result=new BistroBuilderEditDocument{revision=source.revision};result.walls.AddRange(source.walls);result.openings.AddRange(source.openings);result.rooms.AddRange(source.rooms);result.surfaces.AddRange(source.surfaces);result.zones.AddRange(source.zones);
        if(walls!=null)foreach(var wall in walls)if(!result.walls.Exists(w=>w.wallId==wall.wallId))result.walls.Add(wall);
        if(openings!=null)foreach(var opening in openings)if(!result.openings.Exists(o=>o.openingId==opening.openingId))result.openings.Add(opening);
        return result;
    }
    public readonly struct Face
    {
        public readonly Vector3 a,b,c,d;
        public readonly Vector2 textureOrigin;
        public readonly bool verticalWallFace;
        public Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 textureOrigin=default,bool verticalWallFace=false)
        { this.a=a;this.b=b;this.c=c;this.d=d;this.textureOrigin=textureOrigin;this.verticalWallFace=verticalWallFace; }
        public float Area => Vector3.Cross(b-a,d-a).magnitude;
    }
    public static bool IsRole(string role) => role=="floor" || role=="wall" || role=="ceiling" || role=="skirting" || role=="exterior";
    public static bool IsPremises(BistroBuilderSurfaceFinishPatchRecord patch)=>patch.surfacePatchId.IsValid && patch.surfacePatchId.Value.EndsWith("_finish_premises",StringComparison.Ordinal);
    public static float PolygonArea(IReadOnlyList<Vector2> points)
    { double sum=0;for(int i=0;i<points.Count;i++){var a=points[i];var b=points[(i+1)%points.Count];sum+=(double)a.x*b.y-(double)b.x*a.y;}return (float)Math.Abs(sum*.5); }
    public static float Area(BistroBuilderEditDocument document,BistroBuilderSurfaceFinishPatchRecord patch)
    {
        if(patch==null || patch.fallbackBoundary==null || patch.fallbackBoundary.Count<3)return 0;
        if(patch.surfaceRole=="floor" || patch.surfaceRole=="ceiling")return PolygonArea(patch.fallbackBoundary);
        float area=0;foreach(var face in Faces(document,patch))area+=face.Area;return area;
    }
    public static float CeilingElevation(BistroBuilderEditDocument document,BistroBuilderSurfaceFinishPatchRecord patch)
    {
        float elevation=0;
        foreach(var wall in document.walls)
            if(wall.buildPlaneId==patch.buildPlaneId && OnBoundary(wall,patch.fallbackBoundary))elevation=Mathf.Max(elevation,wall.baseElevation+wall.height);
        return elevation;
    }
    public static List<Face> Faces(BistroBuilderEditDocument document,BistroBuilderSurfaceFinishPatchRecord patch,float visualOffset=0,bool includeTrim=false)
    {
        var result=new List<Face>();
        if(document==null || patch==null || patch.fallbackBoundary.Count<3)return result;
        var boundary=patch.fallbackBoundary;
        float signed=0;for(int i=0;i<boundary.Count;i++){var a=boundary[i];var b=boundary[(i+1)%boundary.Count];signed+=a.x*b.y-b.x*a.y;}
        bool exterior=patch.surfaceRole=="exterior";
        var otherFaces=exterior ? new BistroBuilderRoomFaceDetector().Detect(new BistroBuilderWallTopologyBuilder().Build(document.walls,document.revision)) : null;
        for(int edge=0;edge<boundary.Count;edge++)
        {
            Vector2 start=boundary[edge],end=boundary[(edge+1)%boundary.Count],delta=end-start;
            float length=delta.magnitude;if(length<.001f)continue;
            Vector2 tangent=delta/length,inward=new Vector2(-tangent.y,tangent.x)*(signed>=0?1:-1);
            if(exterior && otherFaces!=null)
            {
                Vector2 sample=(start+end)*.5f-inward*.3f;
                bool shared=false;foreach(var face in otherFaces)if(Contains(face.boundary,sample)){shared=true;break;}
                if(shared)continue;
            }
            foreach(var wall in document.walls)
            {
                if(wall.buildPlaneId!=patch.buildPlaneId || wall.Length<.001f)continue;
                if(Mathf.Abs(Cross(tangent,wall.axisStart-start))>.025f || Mathf.Abs(Cross(tangent,wall.axisEnd-start))>.025f)continue;
                float p0=Vector2.Dot(wall.axisStart-start,tangent),p1=Vector2.Dot(wall.axisEnd-start,tangent);
                float lo=Mathf.Max(0,Mathf.Min(p0,p1)),hi=Mathf.Min(length,Mathf.Max(p0,p1));
                if(hi-lo<.001f)continue;
                float height=patch.surfaceRole=="skirting"?Mathf.Min(patch.SkirtingHeight,wall.height):wall.height;
                var holes=new List<Rect>();var breaks=new List<float>{lo,hi};
                foreach(var opening in document.openings)
                {
                    if(opening.hostWallId!=wall.wallId)continue;
                    float center=Mathf.Lerp(p0,p1,opening.axisPosition01);
                    float x0=Mathf.Max(lo,center-opening.width*.5f),x1=Mathf.Min(hi,center+opening.width*.5f);
                    float y0=Mathf.Clamp(opening.bottomElevation,0,height),y1=Mathf.Clamp(opening.bottomElevation+opening.height,0,height);
                    if(x1>x0 && y1>y0){holes.Add(Rect.MinMaxRect(x0,y0,x1,y1));breaks.Add(x0);breaks.Add(x1);}
                }
                breaks.Sort();
                for(int i=0;i+1<breaks.Count;i++)
                {
                    float x0=breaks[i],x1=breaks[i+1];if(x1-x0<.0001f)continue;
                    float mid=(x0+x1)*.5f;var intervals=new List<Vector2>();
                    foreach(var h in holes)if(mid>h.xMin && mid<h.xMax)intervals.Add(new Vector2(h.yMin,h.yMax));
                    intervals.Sort((a,b)=>a.x.CompareTo(b.x));float cursor=0;
                    foreach(var interval in intervals){if(interval.x>cursor)Add(cursor,interval.x);cursor=Mathf.Max(cursor,interval.y);}
                    if(cursor<height)Add(cursor,height);
                    void Add(float y0,float y1)
                    {
                        Vector2 normal=inward*(exterior?-1:1);
                        Vector2 offset=normal*(wall.thickness*.5f+(patch.surfaceRole=="skirting"?(IsPremises(patch)?.008f:.012f):(IsPremises(patch)?.004f:.006f))+visualOffset);
                        var a=start+tangent*x0+offset;var b=start+tangent*x1+offset;
                        var av=new Vector3(a.x,wall.baseElevation+y0,a.y);var bv=new Vector3(b.x,wall.baseElevation+y0,b.y);
                        var cv=new Vector3(b.x,wall.baseElevation+y1,b.y);var dv=new Vector3(a.x,wall.baseElevation+y1,a.y);
                        if((signed>=0)!=exterior)result.Add(new Face(av,bv,cv,dv,new Vector2(x0,y0),true));
                        else result.Add(new Face(bv,av,dv,cv,new Vector2(-x1,y0),true));
                        if (includeTrim && patch.surfaceRole == "skirting" && patch.skirtingHeightMeters > 0 &&
                            Mathf.Approximately(y1, height))
                        {
                            float depth = IsPremises(patch) ? .005f : .007f;
                            Vector3 recess = new Vector3(normal.x, 0, normal.y) * depth;
                            if (signed >= 0) result.Add(new Face(dv, cv, cv - recess, dv - recess, new Vector2(x0, y1)));
                            else result.Add(new Face(cv, dv, dv - recess, cv - recess, new Vector2(-x1, y1)));
                        }
                    }
                }
                // Visual-only trim (not priced): the finish also wraps the top of the wall and the
                // reveals of its openings, so the original wall material no longer shows as a
                // separate layer under the new coat.
                if(includeTrim && patch.surfaceRole!="skirting")
                {
                    Vector2 side=inward*(exterior?-1:1);
                    float coat=IsPremises(patch)?.004f:.006f;
                    float faceDist=wall.thickness*.5f+coat+visualOffset;
                    float bottom=wall.baseElevation;
                    if(!exterior && height>.01f)
                    {
                        // Perimeter walls have no room behind them: their whole top is painted.
                        float far=IsPremises(patch)?-(wall.thickness*.5f+coat):0f;
                        float extend=IsPremises(patch)?wall.thickness*.5f+coat:0f;
                        float y=bottom+height+.003f+(edge%2)*.0008f+visualOffset;
                        Vector2 c0=start+tangent*(lo-extend),c1=start+tangent*(hi+extend);
                        Trim(new Vector3(c0.x+side.x*faceDist,y,c0.y+side.y*faceDist),new Vector3(c1.x+side.x*faceDist,y,c1.y+side.y*faceDist),
                             new Vector3(c1.x+side.x*far,y,c1.y+side.y*far),new Vector3(c0.x+side.x*far,y,c0.y+side.y*far),Vector3.up,new Vector2(lo-extend,height));
                    }
                    const float inset=.004f;
                    foreach(var h in holes)
                    {
                        Vector2 l0=start+tangent*(h.xMin+inset),r0=start+tangent*(h.xMax-inset);
                        Vector2 lf=l0+side*faceDist,rf=r0+side*faceDist;
                        float yb=bottom+h.yMin,yt=bottom+h.yMax-inset;
                        Vector3 t3=new Vector3(tangent.x,0,tangent.y);
                        // jambs
                        Trim(new Vector3(l0.x,yb,l0.y),new Vector3(lf.x,yb,lf.y),new Vector3(lf.x,yt,lf.y),new Vector3(l0.x,yt,l0.y),t3,new Vector2(h.xMin,h.yMin));
                        Trim(new Vector3(r0.x,yb,r0.y),new Vector3(rf.x,yb,rf.y),new Vector3(rf.x,yt,rf.y),new Vector3(r0.x,yt,r0.y),-t3,new Vector2(h.xMax,h.yMin));
                        // head
                        Trim(new Vector3(l0.x,yt,l0.y),new Vector3(r0.x,yt,r0.y),new Vector3(rf.x,yt,rf.y),new Vector3(lf.x,yt,lf.y),Vector3.down,new Vector2(h.xMin,h.yMax));
                        // sill (windows only)
                        if(h.yMin>.02f)
                        {
                            float ys=yb+inset;
                            Trim(new Vector3(l0.x,ys,l0.y),new Vector3(r0.x,ys,r0.y),new Vector3(rf.x,ys,rf.y),new Vector3(lf.x,ys,lf.y),Vector3.up,new Vector2(h.xMin,h.yMin));
                        }
                    }
                }
            }
        }
        return result;
        void Trim(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 facing,Vector2 textureOrigin)
        {
            if(Vector3.Cross(b-a,d-a).sqrMagnitude<.0000001f)return;
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),facing)<0)result.Add(new Face(d,c,b,a,textureOrigin));else result.Add(new Face(a,b,c,d,textureOrigin));
        }
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    static bool OnBoundary(BistroBuilderWallRecord wall,IReadOnlyList<Vector2> boundary)
    {
        Vector2 mid=(wall.axisStart+wall.axisEnd)*.5f;
        for(int i=0;i<boundary.Count;i++){var a=boundary[i];var d=boundary[(i+1)%boundary.Count]-a;float t=Vector2.Dot(mid-a,d)/Mathf.Max(.000001f,d.sqrMagnitude);if(t>=0&&t<=1&&Vector2.Distance(mid,a+d*t)<.03f)return true;}return false;
    }
    public static bool Contains(IReadOnlyList<Vector2> polygon,Vector2 point)
    {
        bool inside=false;for(int i=0,j=polygon.Count-1;i<polygon.Count;j=i++)
            if((polygon[i].y>point.y)!=(polygon[j].y>point.y) && point.x<(polygon[j].x-polygon[i].x)*(point.y-polygon[i].y)/(polygon[j].y-polygon[i].y)+polygon[i].x)inside=!inside;
        return inside;
    }
}

/// <summary>Read-only geometry of the immutable premises; its author remains the premises source.</summary>
public interface IBistroBuilderPremisesSurfaceSource
{
    bool TryWrite(List<BistroBuilderWallRecord> walls,List<BistroBuilderOpeningRecord> openings);
}
