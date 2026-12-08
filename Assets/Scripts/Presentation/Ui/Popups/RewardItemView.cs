using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // One pre-placed slot of the Level Complete reward row: item icon with its amount beside it.
    public sealed class RewardItemView : MonoBehaviour
    {
        [SerializeField] private Image m_Icon;
        [SerializeField] private TMP_Text m_Amount;

        public void Show(Sprite icon, int amount)
        {
            m_Icon.sprite = icon;
            m_Amount.SetText("{0}", amount);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
