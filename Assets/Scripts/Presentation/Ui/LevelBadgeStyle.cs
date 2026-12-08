using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui
{
    // One difficulty tier's badge art. The badge pivots on its dark plate so every tier keeps the label in one place.
    [Serializable]
    public struct LevelBadgeStyle
    {
        public Sprite Sprite;
        [Tooltip("Centre of the dark label plate inside the sprite, normalized (0..1, from the bottom-left).")]
        public Vector2 PlateCenter;
    }
}
