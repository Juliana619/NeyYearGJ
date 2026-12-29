using UnityEngine;
using UnityEngine.UI;

namespace NewYearHustle
{
    public sealed class RoomPostcardOnOpenDoor : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            Rect bounds = GetPixelAdjustedRect();
            mesh.Clear();

            // The door's free edge projects lower and taller than its hinged edge.
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMax), color, new Vector2(0, 1));
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMax - bounds.height * 0.20f), color, new Vector2(1, 1));
            mesh.AddVert(new Vector2(bounds.xMax, bounds.yMin), color, new Vector2(1, 0));
            mesh.AddVert(new Vector2(bounds.xMin, bounds.yMin + bounds.height * 0.27f), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
