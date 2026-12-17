using System.Collections.Generic;
using UnityEngine;

namespace BistroBuilder.ConstructionAuthoring
{
    /// <summary>Reuse shared boundaries, including a shorter room against a long wall.</summary>
    public static class ConstructionWallCoverage
    {
        public static void AppendUncovered(ArchitectureQueryCache queries, WallPose desired,
            BistroBuilderWallRecord template, IReadOnlyList<BistroBuilderWallRecord> premises,
            List<Vector2> remaining, List<WallPose> output)
        {
            remaining.Clear();
            remaining.Add(new Vector2(0, desired.Length));
            Vector2 axis = (desired.End - desired.Start).normalized;
            float tolerance = ConstructionGeometry.Tolerance;
            foreach (var existing in queries.Walls)
                if (Mathf.Abs(existing.baseElevation - template.baseElevation) <= tolerance)
                    Subtract(existing);
            foreach (var existing in premises)
                if (Mathf.Min(existing.baseElevation + existing.height, template.baseElevation + template.height) -
                    Mathf.Max(existing.baseElevation, template.baseElevation) > tolerance)
                    Subtract(existing);

            void Subtract(BistroBuilderWallRecord existing)
            {
                if (existing.buildPlaneId != template.buildPlaneId) return;
                Vector2 a=existing.axisStart-desired.Start,b=existing.axisEnd-desired.Start;
                if(Mathf.Abs(a.x*axis.y-a.y*axis.x)>tolerance || Mathf.Abs(b.x*axis.y-b.y*axis.x)>tolerance) return;
                float start=Mathf.Min(Vector2.Dot(a,axis),Vector2.Dot(b,axis));
                float end=Mathf.Max(Vector2.Dot(a,axis),Vector2.Dot(b,axis));
                for(int i=remaining.Count-1;i>=0;i--)
                {
                    Vector2 span=remaining[i]; if(end<=span.x+tolerance || start>=span.y-tolerance) continue;
                    remaining.RemoveAt(i);
                    if(start>span.x+tolerance) remaining.Add(new Vector2(span.x,start));
                    if(end<span.y-tolerance) remaining.Add(new Vector2(end,span.y));
                }
            }
            remaining.Sort((a,b)=>a.x.CompareTo(b.x));
            foreach (var span in remaining)
                output.Add(new WallPose(default, desired.Start + axis * span.x, desired.Start + axis * span.y));
        }
    }
}
