using System.Collections.Generic;
using System.Text;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [CreateAssetMenu(menuName = "GhostPalsSort/LevelDefinition", fileName = "LevelDefinition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string m_Id;
        [Tooltip("Capacity of the reserve tube the Extra tube booster adds (4-11). Target tubes have their own capacity.")]
        [SerializeField] private int m_TargetCapacity = 4;
        [Tooltip("Normal, Hard or SuperHard. Drives the HUD badge look; no gameplay effect.")]
        [SerializeField] private LevelDifficulty m_Difficulty;
        [SerializeField] private List<TubeDefinition> m_Tubes = new();
        [SerializeField] private Vector2 m_ExtraTubeSpot;
        [SerializeField] private List<Vector2> m_Shelves = new();
        [Tooltip("Width factor per shelf, parallel to the shelves (1-4; 1 is the natural width). A missing entry means 1.")]
        [SerializeField] private List<float> m_ShelfWidths = new();

        public string Id => m_Id;
        public int ExtraTubeCapacity => m_TargetCapacity;
        public LevelDifficulty Difficulty => m_Difficulty;
        public IReadOnlyList<TubeDefinition> Tubes => m_Tubes;
        public Vector2 ExtraTubeSpot => m_ExtraTubeSpot;
        public IReadOnlyList<Vector2> Shelves => m_Shelves;
        public IReadOnlyList<float> ShelfWidths => m_ShelfWidths;

#if UNITY_EDITOR
        // Editor feedback only: reports the static level checks as one warning and never touches the data.
        private void OnValidate()
        {
            // Only saved assets warn; transient instances (tests, tools) stay quiet.
            if (!UnityEditor.EditorUtility.IsPersistent(this))
            {
                return;
            }

            ValidationReport report = LevelValidator.Validate(LevelDataConverter.Convert(this));
            if (report.IsValid)
            {
                return;
            }

            var message = new StringBuilder();
            message.Append("Level '").Append(name).Append("' has validation issues:");
            for (int issueIndex = 0; issueIndex < report.Issues.Count; issueIndex++)
            {
                message.Append("\n - ").Append(report.Issues[issueIndex].Message);
            }

            Debug.LogWarning(message.ToString(), this);
        }
#endif
    }
}
