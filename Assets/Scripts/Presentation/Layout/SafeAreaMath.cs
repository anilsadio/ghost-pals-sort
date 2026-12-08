using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    // Screen.safeArea is in render-target pixels. Normalize it by the size the camera or canvas actually renders to,
    // not Screen.width/height: in the Device Simulator Screen can report another view's size while the safe area and
    // the render target follow the simulated device.
    public static class SafeAreaMath
    {
        public static Rect Normalize(Rect safeArea, Vector2 pixelSize)
        {
            if (pixelSize.x <= 0f || pixelSize.y <= 0f)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            float xMin = Mathf.Clamp01(safeArea.xMin / pixelSize.x);
            float yMin = Mathf.Clamp01(safeArea.yMin / pixelSize.y);
            float xMax = Mathf.Clamp01(safeArea.xMax / pixelSize.x);
            float yMax = Mathf.Clamp01(safeArea.yMax / pixelSize.y);
            return Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
        }
    }
}
