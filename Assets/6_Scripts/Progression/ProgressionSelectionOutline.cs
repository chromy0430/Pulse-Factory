using UnityEngine;
using UnityEngine.UI;

namespace PulseFactory.Progression
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ProgressionSelectionOutline : MaskableGraphic
    {
        private readonly Vector2[] corners = new Vector2[8];
        private const float RepeatSeconds = 1.1f;
        private const float HalfWidth = 1.35f;
        private float startTime;

        protected override void OnEnable()
        {
            base.OnEnable();
            startTime = Time.unscaledTime;
        }

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float corner = Mathf.Min(7f, r.width * .24f, r.height * .24f);
            corners[0] = new Vector2(r.xMin + corner, r.yMax);
            corners[1] = new Vector2(r.xMax - corner, r.yMax);
            corners[2] = new Vector2(r.xMax, r.yMax - corner);
            corners[3] = new Vector2(r.xMax, r.yMin + corner);
            corners[4] = new Vector2(r.xMax - corner, r.yMin);
            corners[5] = new Vector2(r.xMin + corner, r.yMin);
            corners[6] = new Vector2(r.xMin, r.yMin + corner);
            corners[7] = new Vector2(r.xMin, r.yMax - corner);
            float perimeter = 2f * (r.width + r.height - 4f * corner) + 4f * corner * Mathf.Sqrt(2f);
            if (perimeter < 1f) return;

            float step = perimeter * .25f;
            float phase = Mathf.Repeat((Time.unscaledTime - startTime) / RepeatSeconds, 1f) * step;
            float edgeStart = 0f;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
                Vector2 direction = b - a;
                float length = direction.magnitude;
                if (length < .001f) continue;
                direction /= length;
                for (int dash = -1; dash < 4; dash++)
                {
                    float dashStart = phase + dash * step;
                    float start = Mathf.Max(dashStart, edgeStart) - edgeStart;
                    float end = Mathf.Min(dashStart + step * .63f, edgeStart + length) - edgeStart;
                    if (end > start)
                        AddStroke(mesh, a + start * direction, a + end * direction);
                }
                edgeStart += length;
            }
        }

        private void AddStroke(VertexHelper mesh, Vector2 start, Vector2 end)
        {
            Vector2 normal = Vector2.Perpendicular((end - start).normalized) * HalfWidth;
            int first = mesh.currentVertCount;
            mesh.AddVert(start - normal, color, Vector2.zero);
            mesh.AddVert(start + normal, color, Vector2.zero);
            mesh.AddVert(end + normal, color, Vector2.zero);
            mesh.AddVert(end - normal, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
