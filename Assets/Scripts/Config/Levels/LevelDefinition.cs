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

        public string Id => m_Id;
        public int TargetCapacity => m_TargetCapacity;
        public IReadOnlyList<TubeDefinition> Tubes => m_Tubes;
        public Vector2 ExtraTubeSpot => m_ExtraTubeSpot;
        public IReadOnlyList<Vector2> Shelves => m_Shelves;
    }
}
