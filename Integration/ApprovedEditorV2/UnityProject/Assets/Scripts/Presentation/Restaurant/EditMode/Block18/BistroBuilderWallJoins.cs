using System.Collections.Generic;
using UnityEngine;

/// <summary>Visual/collider end cuts derived from neighbouring canonical walls; never changes wall IDs or opening positions.</summary>
public static class BistroBuilderWallJoins
{
    public static void Apply(BistroBuilderWallRecord wall, IReadOnlyList<BistroBuilderWallRecord> neighbours,
        IReadOnlyList<BistroBuilderWallRecord> premises, List<Vector3> vertices, float coat = 0f)
    {
        if (neighbours == null && premises == null) return;
        bool clipStart = Resolve(true, out float startSlope, out float startOffset);
        bool clipEnd = Resolve(false, out float endSlope, out float endOffset);
        float length = wall.Length;
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 point = vertices[i];
            float startEdge = startOffset + startSlope * point.z;
            float endEdge = length + endOffset + endSlope * point.z;
            // Keep opening reveals inside the cut when an aperture starts very close to the facade.
            if (Mathf.Abs(point.x) < .00001f || (clipStart && point.x < startEdge)) point.x = startEdge;
            else if (Mathf.Abs(point.x - length) < .00001f || (clipEnd && point.x > endEdge)) point.x = endEdge;
            vertices[i] = point;
        }

        bool Resolve(bool start, out float slope, out float offset)
        {
            if (TryGetPremisesCut(wall, premises, start, coat, out _, out slope, out offset)) return true;
            if (neighbours != null) Cut(wall, neighbours, start, out slope, out offset);
            if (slope == 0f && offset == 0f) offset = start ? -coat : coat;
            return false;
        }
    }
    internal static bool TryGetPremisesCut(BistroBuilderWallRecord wall,
        IReadOnlyList<BistroBuilderWallRecord> premises, bool start, float coat,
        out BistroBuilderWallRecord hostWall, out float slope, out float offset)
    {
        const float tolerance = .005f;
        hostWall = null;
        slope = offset = 0f;
        if (premises == null) return false;

        Vector2 endpoint = start ? wall.axisStart : wall.axisEnd;
        Vector2 direction = (wall.axisEnd - wall.axisStart).normalized;
        Vector2 crossSection = new Vector2(-direction.y, direction.x);
        foreach (var host in premises)
        {
            if (host.wallId == wall.wallId || host.buildPlaneId != wall.buildPlaneId ||
                Mathf.Min(host.baseElevation + host.height, wall.baseElevation + wall.height) -
                Mathf.Max(host.baseElevation, wall.baseElevation) <= tolerance) continue;

            Vector2 tangent = (host.axisEnd - host.axisStart).normalized;
            Vector2 towardWall = endpoint - host.axisStart;
            float along = Vector2.Dot(towardWall, tangent);
            if (along < -tolerance || along > host.Length + tolerance) continue;

            Vector2 normal = new Vector2(-tangent.y, tangent.x);
            float fromAxis = Vector2.Dot(towardWall, normal);
            float approach = Vector2.Dot(direction, normal);
            if (Mathf.Abs(fromAxis) > tolerance || Mathf.Abs(approach) <= tolerance) continue;

            // Intersect both sides of the partition with the visible plane of the host.
            // The wall axis stays continuous for the room topology and SaveGame.
            float half = host.thickness * .5f + coat;
            float face = Mathf.Sign(start ? approach : -approach) * half;
            float faceOffset = (face - fromAxis) / approach;
            float faceSlope = -Vector2.Dot(crossSection, normal) / approach;
            if (Mathf.Abs(faceOffset) + Mathf.Abs(faceSlope) * (wall.thickness * .5f + coat) >= wall.Length * .49f)
                continue;

            hostWall = host;
            offset = faceOffset;
            slope = faceSlope;
            return true;
        }
        return false;
    }

    static void Cut(BistroBuilderWallRecord wall,IReadOnlyList<BistroBuilderWallRecord> walls,bool start,out float slope,out float offset)
    {
        slope=offset=0;var point=start?wall.axisStart:wall.axisEnd;
        var u=(wall.axisEnd-wall.axisStart).normalized;var away=start?u:-u;
        const float eps=.005f;BistroBuilderWallRecord corner=null;Vector2 otherDirection=default;
        bool host=false;float hostHalf=0;
        foreach(var other in walls)
        {
            if(other==null||other.wallId==wall.wallId||other.buildPlaneId!=wall.buildPlaneId||
                Mathf.Abs(other.baseElevation-wall.baseElevation)>eps||Mathf.Abs(other.height-wall.height)>eps)continue;
            var axis=other.axisEnd-other.axisStart;float sq=axis.sqrMagnitude;if(sq<eps*eps)continue;
            float t=Vector2.Dot(point-other.axisStart,axis)/sq;
            if(t<0||t>1||(point-(other.axisStart+t*axis)).sqrMagnitude>eps*eps)continue;
            bool atStart=Vector2.Distance(point,other.axisStart)<=eps,atEnd=Vector2.Distance(point,other.axisEnd)<=eps;
            if(!atStart&&!atEnd){host=true;hostHalf=Mathf.Max(hostHalf,other.thickness*.5f);continue;}
            var v=(atStart?axis:-axis).normalized;
            // A straight continuation wins over any branch at a T junction.
            if(Vector2.Dot(away,v)<-.999f)return;
            if(corner!=null&&Vector2.Dot(otherDirection,v)<-.999f){host=true;hostHalf=Mathf.Max(hostHalf,other.thickness*.5f);}
            corner=other;otherDirection=v;
        }
        if(host){offset=(start?1:-1)*Mathf.Min(hostHalf,wall.Length*.25f);return;}
        if(corner==null)return;
        // Equal sections meet on a shared mitre, closing both inner and outer corners.
        if(Mathf.Abs(corner.thickness-wall.thickness)>eps)return;
        var normal=u+(start?-otherDirection:otherDirection);float denominator=Vector2.Dot(normal,u);
        if(Mathf.Abs(denominator)<.001f)return;
        float value=-Vector2.Dot(normal,new Vector2(-u.y,u.x))/denominator;
        if(Mathf.Abs(value)*wall.thickness*.5f<wall.Length*.4f)slope=value;
    }
}
