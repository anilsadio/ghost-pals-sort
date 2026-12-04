using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class TubeView : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer m_BodySprite;
        [SerializeField] private Transform m_BodyBase;
        [SerializeField] private Transform m_BodyMiddle;
        [SerializeField] private Transform m_Rim;
        [SerializeField] private Transform m_PalAnchor;
        [SerializeField] private GameObject m_ReserveBadge;
        [SerializeField] private ColorSymbolVisual m_ColorSymbol;
        [SerializeField] private CoverVisual m_Cover;
        [SerializeField] private GiverVisual m_Giver;

        private LayoutMetrics m_Metrics;
        private int m_Capacity;
        private float m_LiftHeight;

        public int TubeId { get; private set; } = -1;
        public Transform PalAnchor => m_PalAnchor;

        public void Setup(int tubeId, TubeKind kind, int capacity, Vector2 boardPosition, LayoutMetrics metrics, float frontZ = 0f)
        {
            TubeId = tubeId;
            m_Capacity = capacity;
            m_Metrics = metrics;
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, 0f);

            if (m_BodySprite != null)
            {
                m_BodySprite.size = new Vector2(metrics.TubeWidth, BoardLayout.TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight));
                m_BodySprite.transform.localPosition = new Vector3(0f, 0f, -frontZ);
            }

            float slotsHeight = capacity * metrics.SlotHeight;
            SetLocalY(m_BodyBase, 0f);
            if (m_BodyMiddle != null)
            {
                m_BodyMiddle.localPosition = new Vector3(0f, metrics.BaseHeight + slotsHeight * 0.5f, 0f);
                Vector3 scale = m_BodyMiddle.localScale;
                m_BodyMiddle.localScale = new Vector3(scale.x, slotsHeight, scale.z);
            }

            SetLocalY(m_Rim, metrics.BaseHeight + slotsHeight);
            if (m_ReserveBadge != null)
            {
                m_ReserveBadge.SetActive(kind == TubeKind.Reserve);
            }

            SetLocked(false);
        }

        public void SetLiftHeight(float liftHeight)
        {
            m_LiftHeight = liftHeight;
        }

        public Vector3 GetSlotLocalPosition(int slot)
        {
            return new Vector3(0f, m_Metrics.BaseHeight + (slot + 0.5f) * m_Metrics.SlotHeight, 0f);
        }

        public float RimTopLocalY => m_Metrics.BaseHeight + m_Capacity * m_Metrics.SlotHeight + m_Metrics.RimHeight;

        // A selected Pal rises a little from its own slot and stays inside the tube (v1.2).
        public Vector3 GetLiftLocalPosition(int slot, float lift)
        {
            Vector3 position = GetSlotLocalPosition(slot);
            position.y += lift;
            return position;
        }

        public Vector3 GetHoverLocalPosition(int indexFromTop)
        {
            float rimTop = m_Metrics.BaseHeight + m_Capacity * m_Metrics.SlotHeight + m_Metrics.RimHeight;
            return new Vector3(0f, rimTop + m_LiftHeight + indexFromTop * m_Metrics.SlotHeight, 0f);
        }

        public Rect GetBoardRect(float touchMargin)
        {
            Vector3 position = transform.localPosition;
            float height = BoardLayout.TubeHeight(m_Capacity, m_Metrics.SlotHeight, m_Metrics.BaseHeight, m_Metrics.RimHeight);
            return new Rect(
                position.x - m_Metrics.TubeWidth * 0.5f - touchMargin,
                position.y - touchMargin,
                m_Metrics.TubeWidth + touchMargin * 2f,
                height + touchMargin * 2f);
        }

        public void SetLocked(bool locked)
        {
        }

        public void ConfigureObstacles(PalColor bound, PalColor cover, bool covered, bool isGiver, PalCatalog catalog)
        {
            if (m_ColorSymbol != null)
            {
                m_ColorSymbol.Configure(bound, catalog);
            }

            float rimTop = m_Metrics.BaseHeight + m_Capacity * m_Metrics.SlotHeight + m_Metrics.RimHeight;
            if (m_Cover != null)
            {
                if (covered)
                {
                    m_Cover.Fit(0f, rimTop);
                    m_Cover.Show(cover, catalog);
                }
                else
                {
                    m_Cover.Hide();
                }
            }

            if (m_Giver != null)
            {
                if (isGiver)
                {
                    m_Giver.Place(rimTop);
                    m_Giver.Activate();
                }
                else
                {
                    m_Giver.Hide();
                }
            }
        }

        public void SetColorGlow(bool glowing)
        {
            if (m_ColorSymbol != null)
            {
                m_ColorSymbol.SetGlow(glowing);
            }
        }

        public void OpenCover()
        {
            if (m_Cover != null)
            {
                m_Cover.Lift();
            }
        }

        public void SetGiverRemaining(int remaining)
        {
            if (m_Giver != null)
            {
                m_Giver.SetRemaining(remaining);
            }
        }

        public void CloseGiver()
        {
            if (m_Giver != null)
            {
                m_Giver.SetClosed();
            }
        }

        public void OnSpawn()
        {
            TubeId = -1;
            m_Capacity = 0;
        }

        public void OnDespawn()
        {
            TubeId = -1;
            m_Capacity = 0;
            if (m_ReserveBadge != null)
            {
                m_ReserveBadge.SetActive(false);
            }

            if (m_ColorSymbol != null)
            {
                m_ColorSymbol.ResetState();
            }

            if (m_Cover != null)
            {
                m_Cover.Hide();
            }

            if (m_Giver != null)
            {
                m_Giver.Hide();
            }
        }

        private static void SetLocalY(Transform target, float y)
        {
            if (target == null)
            {
                return;
            }

            Vector3 position = target.localPosition;
            target.localPosition = new Vector3(position.x, y, position.z);
        }
    }
}
