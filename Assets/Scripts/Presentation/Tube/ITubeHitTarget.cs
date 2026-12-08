using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // What a tap can hit: the tube under a board-local point (touch margin included), or TubeIds.k_NoTube.
    public interface ITubeHitTarget
    {
        int HitTest(Vector2 boardLocal, float margin);
    }
}
