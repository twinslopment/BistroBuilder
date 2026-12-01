using UnityEngine;
using UnityEngine.UI;

public sealed class BistroBuilderPersonalIcon : MaskableGraphic
{
    public string Glyph { get; set; }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = GetPixelAdjustedRect();
        float width = Mathf.Min(rect.width, rect.height);
        if (width <= 0) return;
        Vector2 center = rect.center;
        Vector2 P(float x, float y) => center + new Vector2((x - 12) * width / 24, (12 - y) * width / 24);
        void Line(Vector2 a, Vector2 b)
        {
            Vector2 vector = (b - a).normalized * width * .035f;
            Vector2 normal = new Vector2(vector.y, -vector.x);
            int start = mesh.currentVertCount;
            mesh.AddVert(a - normal, color, Vector2.zero);
            mesh.AddVert(a + normal, color, Vector2.zero);
            mesh.AddVert(b + normal, color, Vector2.zero);
            mesh.AddVert(b - normal, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
        void Path(params float[] points)
        {
            for (int index = 2; index < points.Length; index += 2)
                Line(P(points[index - 2], points[index - 1]), P(points[index], points[index + 1]));
        }
        void Ring(float x, float y, float radius)
        {
            Vector2 previous = P(x + radius, y);
            for (int step = 1; step <= 16; step++)
            {
                float angle = step * Mathf.PI / 8;
                Vector2 next = P(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
                Line(previous, next);
                previous = next;
            }
        }
        switch (Glyph)
        {
            case "inventory":
                Path(3,7,12,2,21,7,21,18,12,23,3,18,3,7);Path(3,7,12,12,21,7);Path(12,12,12,23);Path(8,4,17,9);break;
            case "supplier":
                Path(2,5,14,5,14,17,2,17,2,5);Path(14,10,19,10,23,14,23,17,14,17);Ring(6,19,2);Ring(19,19,2);break;
            case "history":
                Path(3,5,3,11,9,11);Path(4,10,5,6,9,3,15,3,20,7,21,13,18,19,12,22,6,19);Path(12,7,12,13,16,15);break;
            case "activity-table":
                Path(3,9,21,9,21,14,3,14,3,9); Path(6,14,6,22); Path(18,14,18,22); Path(7,9,7,5,17,5,17,9); break;
            case "econ-overview":
                Path(2,10,12,2,22,10); Path(5,8,5,22,19,22,19,8); Path(9,22,9,14,15,14,15,22); break;
            case "econ-results":
                Path(5,2,19,2,19,22,5,22,5,2); Path(8,7,16,7); Path(8,12,16,12); Path(8,17,12,17); break;
            case "econ-cash":
                Path(2,5,22,5,22,20,2,20,2,5); Path(2,10,22,10); Path(16,15,19,15); break;
            case "econ-chart":
                Path(3,2,3,22,23,22); Path(7,17,12,10,16,13,21,5); break;
            case "econ-loans":
                Path(2,8,12,2,22,8,2,8); Path(2,21,22,21); Path(5,8,5,18); Path(12,8,12,18); Path(19,8,19,18); break;
            case "marketing":
                Path(2,10,7,10,19,4,19,21,7,15,2,15,2,10); Path(7,15,10,22,14,22,12,17); Path(22,8,22,17); break;
            case "dish":
                Path(2,19,22,19);
                for(int i=0;i<12;i++)
                {
                    float a=Mathf.PI*i/12, b=Mathf.PI*(i+1)/12;
                    Line(P(12+8*Mathf.Cos(a),16-8*Mathf.Sin(a)),P(12+8*Mathf.Cos(b),16-8*Mathf.Sin(b)));
                }
                Path(12,5,12,3); Path(10,3,14,3); Path(5,22,19,22);
                break;
            case "rules":
                Path(4,3,20,3,20,21,4,21,4,3);
                Path(8,7,16,7); Path(8,12,16,12); Path(8,17,13,17);
                break;
            case "calendar":
                Path(2, 6, 22, 6, 22, 22, 2, 22, 2, 6);
                Path(2, 11, 22, 11);
                Path(7, 2, 7, 8);
                Path(17, 2, 17, 8);
                Path(7, 16, 10, 19, 16, 14);
                break;
            case "search":
                Ring(10, 10, 6);
                Path(14, 14, 22, 22);
                break;
            case "chevron":
                Path(5, 9, 12, 16, 19, 9);
                break;
            case "opt-save":
                Path(3,2,17,2,22,7,22,22,2,22,2,2,3,2);Path(7,2,7,10,17,10,17,2);Path(7,22,7,15,17,15,17,22);break;
            case "opt-audio":
                Path(11,3,5,9,2,9,2,15,5,15,11,21,11,3);Path(16,7,19,10,19,14,16,17);Path(19,3,23,8,23,16,19,21);break;
            case "opt-video":
                Path(2,3,22,3,22,17,2,17,2,3);Path(12,17,12,22);Path(7,22,17,22);break;
            case "opt-game":
                Path(5,7,19,7,23,20,20,22,15,17,9,17,4,22,1,20,5,7);Path(7,10,7,16);Path(4,13,10,13);Ring(16,11,1);Ring(19,14,1);break;
            case "opt-interface":
                Path(2,2,22,2,22,22,2,22,2,2);Path(2,8,22,8);Path(8,8,8,22);break;
            case "opt-controls":
                Path(2,5,22,5,22,20,2,20,2,5);Path(7,15,17,15);Ring(6,9,.6f);Ring(10,9,.6f);Ring(14,9,.6f);Ring(18,9,.6f);break;
            case "opt-access":
                Ring(12,3,1);Path(4,7,12,9,20,7);Path(12,9,12,15,6,22);Path(12,15,18,22);break;
            case "opt-language":
                Path(2,4,15,4);Path(8,2,8,4);Path(4,8,13,18);Path(13,4,11,10,7,15,2,19);Path(14,22,19,10,24,22);Path(16,18,22,18);break;
            case "opt-legal":
                Path(5,2,15,2,20,7,20,22,5,22,5,2);Path(15,2,15,7,20,7);Path(8,12,17,12);Path(8,17,17,17);break;
            case "reputation-outline":
                Path(12,1,15,8,23,9,17,14,19,23,12,19,5,23,7,14,1,9,9,8,12,1); break;
            case "reputation-review":
                Path(3,3,21,3,21,17,9,17,3,22,3,3); Path(7,7,17,7); Path(7,12,14,12); break;
            case "star":
                mesh.AddVert(center, color, Vector2.zero);
                for (int i = 0; i < 10; i++)
                {
                    float angle = i * Mathf.PI / 5 - Mathf.PI / 2;
                    float radius = i % 2 == 0 ? 11.4f : 4.8f;
                    mesh.AddVert(P(12 + Mathf.Cos(angle) * radius, 12 + Mathf.Sin(angle) * radius),
                        color, Vector2.zero);
                }
                for (int i = 0; i < 10; i++) mesh.AddTriangle(0, i + 1, (i + 1) % 10 + 1);
                break;
            default:
                Ring(9, 6, 4);
                Path(2, 22, 2, 17, 5, 13, 13, 13, 16, 17, 16, 22, 2, 22);
                if (Glyph == "candidate")
                {
                    Path(19, 3, 19, 11);
                    Path(15, 7, 23, 7);
                }
                else
                {
                    Path(15, 3, 19, 4, 20, 8, 17, 11);
                    Path(18, 14, 21, 17, 22, 21);
                }
                break;
        }
    }
}
