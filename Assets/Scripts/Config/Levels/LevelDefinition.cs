using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [CreateAssetMenu(menuName = "GhostPalsSort/LevelDefinition", fileName = "LevelDefinition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string m_Id;
        [SerializeField] private int m_TargetCapacity = 4;
        [SerializeField] private List<TubeDefinition> m_Tubes = new();
        [SerializeField] private Vector2 m_ExtraTubeSpot;
        [SerializeField] private List<Vector2> m_Shelves = new();
        [Tooltip("Per-shelf width as a multiple of the standard shelf, matched to m_Shelves by index. Missing or 0 = 1 (standard).")]
        [SerializeField] private List<float> m_ShelfWidths = new();
        [Tooltip("Tube size in this level as a fraction of the shared size (BoardLayoutConfig.MaxBoardScale). Below 1 for crowded rows, e.g. 0.95 for 5 tubes in a row.")]
        [SerializeField, Range(0.5f, 1f)] private float m_TubeScale = 1f;

        public string Id => m_Id;
        public int TargetCapacity => m_TargetCapacity;
        public IReadOnlyList<TubeDefinition> Tubes => m_Tubes;
        public Vector2 ExtraTubeSpot => m_ExtraTubeSpot;
        public IReadOnlyList<Vector2> Shelves => m_Shelves;
        public IReadOnlyList<float> ShelfWidths => m_ShelfWidths;
        public float TubeScale => m_TubeScale;
    }
}
