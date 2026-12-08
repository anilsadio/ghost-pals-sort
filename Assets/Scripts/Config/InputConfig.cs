using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/InputConfig", fileName = "InputConfig")]
    public sealed class InputConfig : ScriptableObject
    {
        [Tooltip("Extra board units around each tube that still count as a hit, so thumbs do not miss.")]
        [SerializeField, Min(0f)] private float m_TouchMargin = 0.15f;

        public float TouchMargin => m_TouchMargin;
    }
}
