using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoomSpeechPlate : MaskableGraphic
    {
        internal const float TailLength = 17;
        private const float CornerRadius = 11;
        private const float RimWidth = 2;
        private const int CornerSegments = 5;
        private static readonly Color32 Paper = new Color32(255, 249, 232, 255);
        private static readonly Color32 Rim = new Color32(179, 137, 101, 255);
        private static readonly Color32 Shadow = new Color32(32, 21, 33, 99);
        private float tailX;
        private float tailLean;

        internal void SetTail(float x, float lean)
        {
            if (Mathf.Approximately(x, tailX) && Mathf.Approximately(lean, tailLean))
                return;

            tailX = x;
            tailLean = lean;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect outer = rectTransform.rect;
            if (outer.width <= 2 * RimWidth || outer.height <= 2 * RimWidth)
                return;

            var shadow = new Rect(outer.position + new Vector2(1, -3), outer.size);
            var inner = Rect.MinMaxRect(outer.xMin + RimWidth, outer.yMin + RimWidth,
                outer.xMax - RimWidth, outer.yMax - RimWidth);
            float x = outer.xMin + tailX;
            DrawTail(mesh, shadow.yMin, x + 1, TailLength, 13, Shadow);
            DrawRoundedRect(mesh, shadow, CornerRadius, Shadow);
            DrawTail(mesh, outer.yMin, x, TailLength, 13, Rim);
            DrawRoundedRect(mesh, outer, CornerRadius, Rim);
            DrawTail(mesh, inner.yMin, x, TailLength - 2, 10, Paper);
            DrawRoundedRect(mesh, inner, CornerRadius - RimWidth, Paper);
        }

        private void DrawTail(VertexHelper mesh, float bottom, float x, float length, float halfWidth, Color32 fill)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x - halfWidth, bottom + 4), fill, Vector2.zero);
            mesh.AddVert(new Vector3(x + halfWidth, bottom + 4), fill, Vector2.zero);
            mesh.AddVert(new Vector3(x + tailLean, bottom - length), fill, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private static void DrawRoundedRect(VertexHelper mesh, Rect rect, float radius, Color32 fill)
        {
            int center = mesh.currentVertCount;
            mesh.AddVert(rect.center, fill, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner is 0 or 3 ? rect.xMax - radius : rect.xMin + radius;
                float y = corner < 2 ? rect.yMax - radius : rect.yMin + radius;
                for (int segment = 0; segment <= CornerSegments; segment++)
                {
                    float angle = (corner + segment / (float)CornerSegments) * Mathf.PI / 2;
                    mesh.AddVert(new Vector3(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius),
                        fill, Vector2.zero);
                }
            }

            int count = 4 * (CornerSegments + 1);
            for (int i = 0; i < count; i++)
                mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % count);
        }
    }
}
