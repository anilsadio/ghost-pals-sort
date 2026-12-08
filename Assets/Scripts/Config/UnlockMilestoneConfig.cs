using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Config
{
    // One obstacle introduced at a level: the New Item Unlocked popup shows its picture, name and description.
    [Serializable]
    public struct UnlockMilestone
    {
        [SerializeField] private string m_Id;
        [Tooltip("1-based, as the HUD shows it.")]
        [SerializeField, Min(1)] private int m_LevelNumber;
        [SerializeField] private Sprite m_Image;
        [SerializeField] private Color m_ImageTint;
        [SerializeField] private string m_DisplayName;
        [TextArea(2, 4)]
        [SerializeField] private string m_Description;

        public string Id => m_Id;
        public int LevelNumber => m_LevelNumber;
        public Sprite Image => m_Image;
        public Color ImageTint => m_ImageTint;
        public string DisplayName => m_DisplayName;
        public string Description => m_Description;
    }

    // Which level introduces which obstacle. Persisted ids (seen flags) must never be renamed.
    [CreateAssetMenu(menuName = "GhostPalsSort/UnlockMilestoneConfig", fileName = "UnlockMilestones")]
    public sealed class UnlockMilestoneConfig : ScriptableObject
    {
        [SerializeField] private UnlockMilestone[] m_Milestones = new UnlockMilestone[0];

        public bool TryGetByLevelNumber(int levelNumber, out UnlockMilestone milestone)
        {
            for (int milestoneIndex = 0; milestoneIndex < m_Milestones.Length; milestoneIndex++)
            {
                if (m_Milestones[milestoneIndex].LevelNumber == levelNumber)
                {
                    milestone = m_Milestones[milestoneIndex];
                    return true;
                }
            }

            milestone = default;
            return false;
        }

        public void CollectProblems(List<string> problems)
        {
            for (int milestoneIndex = 0; milestoneIndex < m_Milestones.Length; milestoneIndex++)
            {
                UnlockMilestone milestone = m_Milestones[milestoneIndex];
                if (string.IsNullOrEmpty(milestone.Id))
                {
                    problems.Add("Entry " + milestoneIndex + " has no id.");
                }

                for (int earlierIndex = 0; earlierIndex < milestoneIndex; earlierIndex++)
                {
                    UnlockMilestone earlier = m_Milestones[earlierIndex];
                    if (!string.IsNullOrEmpty(milestone.Id) && earlier.Id == milestone.Id)
                    {
                        problems.Add("Entry " + milestoneIndex + " repeats id " + milestone.Id + ".");
                    }

                    if (earlier.LevelNumber == milestone.LevelNumber)
                    {
                        problems.Add("Entry " + milestoneIndex + " repeats level " + milestone.LevelNumber + ".");
                    }
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            var problems = new List<string>();
            CollectProblems(problems);
            for (int problemIndex = 0; problemIndex < problems.Count; problemIndex++)
            {
                Debug.LogWarning("[UnlockMilestoneConfig] " + problems[problemIndex], this);
            }
        }
#endif
    }
}
