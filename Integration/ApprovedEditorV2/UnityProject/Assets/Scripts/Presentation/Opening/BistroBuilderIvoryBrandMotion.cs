using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BistroBuilderIvoryBrandMotion : MonoBehaviour
{
    private sealed class Word
    {
        private readonly TMP_Text text;
        private readonly Vector3[] motion;
        private TMP_MeshInfo[] rest;

        public Word(TMP_Text label, System.Random random)
        {
            text = label;
            motion = new Vector3[label.text.Length];
            for (int i = 0; i < motion.Length; i++)
                motion[i] = new Vector3(.75f + (float)random.NextDouble() * 1.2f,
                    1.2f + (float)random.NextDouble() * .85f, (float)random.NextDouble() * Mathf.PI * 2);
        }

        public void SetPose(float time, bool reduced)
        {
            if (rest == null || text.havePropertiesChanged)
            {
                text.ForceMeshUpdate();
                rest = text.textInfo.CopyMeshInfoVertexData();
            }
            var info = text.textInfo;
            for (int i = 0; i < info.characterCount && i < motion.Length; i++)
            {
                var glyph = info.characterInfo[i];
                if (!glyph.isVisible) continue;
                var original = rest[glyph.materialReferenceIndex].vertices;
                var vertices = info.meshInfo[glyph.materialReferenceIndex].vertices;
                int start = glyph.vertexIndex;
                Vector3 center = (original[start] + original[start + 2]) * .5f;
                float swing = reduced ? 0 : Mathf.Sin(time * motion[i].y + motion[i].z);
                var spin = Quaternion.Euler(0, 0, swing * motion[i].x);
                for (int corner = 0; corner < 4; corner++)
                    vertices[start + corner] = center + spin * (original[start + corner] - center) + Vector3.up * swing * 1.25f;
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }

    private RectTransform house;
    private RawImage fork;
    private Word bistro, builder;
    private bool reducedLast;
    private float shownAt;

    public void Bind(RectTransform mark, RawImage light, TMP_Text first, TMP_Text second)
    {
        house = mark;
        fork = light;
        var random = new System.Random();
        bistro = new Word(first, random);
        builder = new Word(second, random);
        fork.color = Color.clear;
    }

    private void OnEnable() { shownAt = Time.unscaledTime; }

    private void LateUpdate()
    {
        if (house == null) return;
        bool reduced = BistroBuilderOptionsScreen.ReducedMotion;
        if (reduced && reducedLast) return;
        float time = Time.unscaledTime - shownAt;
        float cycle = Mathf.Repeat(time, 12);
        float turn = reduced ? 0 : Mathf.SmoothStep(0, 360, (cycle - 2.88f) / 1.32f);
        float rock = reduced ? 0 : Mathf.Sin(time * 1.11f) * .68f;
        house.localRotation = Quaternion.Euler(0, turn, rock);
        float glow = reduced ? 0 : Mathf.Min(Mathf.InverseLerp(4.2f, 4.56f, cycle), 1 - Mathf.InverseLerp(4.92f, 5.64f, cycle));
        fork.color = new Color(1, 1, 1, glow);
        bistro.SetPose(time, reduced);
        builder.SetPose(time, reduced);
        reducedLast = reduced;
    }
}
