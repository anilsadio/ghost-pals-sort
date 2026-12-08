using DG.Tweening;
using GhostPalsSort.Logic.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GhostPalsSort.Presentation.Ui
{
    // The HUD level badge: the tier's sprite at a shared art scale, the "Level N" label on its plate, a punch for hard tiers.
    public sealed class LevelBadgeView : MonoBehaviour
    {
        [SerializeField] private Image m_Badge;
        [SerializeField] private TMP_Text m_Label;
        [Tooltip("Indexed by LevelDifficulty: Normal, Hard, SuperHard.")]
        [SerializeField] private LevelBadgeStyle[] m_Styles = new LevelBadgeStyle[3];
        [Tooltip("Canvas units per sprite pixel, shared by every tier so the plates match in size.")]
        [SerializeField, Min(0.01f)] private float m_ArtScale = 0.6f;
        [SerializeField, Min(0f)] private float m_PunchStrength = 0.12f;
        [SerializeField, Min(0f)] private float m_PunchDuration = 0.35f;

        private RectTransform m_BadgeRect;
        private RectTransform m_LabelRect;

        private void Awake()
        {
            m_BadgeRect = m_Badge.rectTransform;
            m_LabelRect = m_Label.rectTransform;
        }

        private void OnDestroy()
        {
            DOTween.Kill(m_BadgeRect, true);
        }

        public void Show(int levelIndex, LevelDifficulty difficulty)
        {
            if (levelIndex < 0)
            {
                m_Label.SetText("Test");
            }
            else
            {
                m_Label.SetText("Level {0}", levelIndex + 1);
            }

            ApplyStyle(StyleFor(difficulty));
            if (difficulty != LevelDifficulty.Normal)
            {
                DOTween.Kill(m_BadgeRect, true);
                m_BadgeRect.DOPunchScale(Vector3.one * m_PunchStrength, m_PunchDuration, 6, 0.6f).SetUpdate(true);
            }
        }

        private LevelBadgeStyle StyleFor(LevelDifficulty difficulty)
        {
            int index = (int)difficulty;
            return index >= 0 && index < m_Styles.Length ? m_Styles[index] : m_Styles[0];
        }

        private void ApplyStyle(LevelBadgeStyle style)
        {
            m_Badge.sprite = style.Sprite;
            m_BadgeRect.pivot = style.PlateCenter;
            m_BadgeRect.sizeDelta = style.Sprite.rect.size * m_ArtScale;
            m_LabelRect.anchorMin = style.PlateCenter;
            m_LabelRect.anchorMax = style.PlateCenter;
            m_LabelRect.anchoredPosition = Vector2.zero;
        }
    }
}
