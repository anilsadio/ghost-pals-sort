using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    // Decorative shelf. The sprite is authored Simple with a top-center pivot; Place scales the transform so the
    // sprite is TubeWidth * ratio wide and keeps the 366:154 aspect, hanging down from the board position.
    public sealed class ShelfView : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer m_Sprite;

        public void Place(Vector2 boardPosition, LayoutMetrics metrics, float shelfWidthRatio, float z)
        {
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, z);
            if (m_Sprite == null || m_Sprite.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = m_Sprite.sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            {
                return;
            }

            float width = BoardLayout.ShelfWidth(metrics, shelfWidthRatio);
            float height = width * BoardLayout.k_ShelfAspect;
            transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
        }
    }
}
