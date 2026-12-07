using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class TubeView : MonoBehaviour, IPoolable
    {
        private const float k_LabelWidthRatio = 1f;

        [SerializeField] private SpriteRenderer m_BodySprite;
        [SerializeField] private Transform m_PalAnchor;
        [SerializeField] private GameObject m_ReserveBadge;
        [SerializeField] private CoverVisual m_Cover;
        [SerializeField] private GiverVisual m_Giver;
        [SerializeField] private ColorLabelVisual m_ColorLabel;
        [SerializeField] private TubeCapVisual m_Cap;

        private LayoutMetrics m_Metrics;
        private int m_Capacity;
        private bool m_IsGiver;
        private float m_FrontZ;
        private float m_LabelFrontZ;
        private float m_GiverBackZ;
        private float m_ClothTopOverhang;

        public int TubeId { get; private set; } = TubeIds.k_NoTube;
        public Transform PalAnchor => m_PalAnchor;

        public float RimTopLocalY => m_IsGiver
            ? BoardLayout.GiverBounds(Vector2.zero, m_Metrics).height
            : m_Metrics.BaseHeight + m_Capacity * m_Metrics.SlotHeight + m_Metrics.RimHeight;

        public void Setup(int tubeId, TubeKind kind, int capacity, Vector2 boardPosition, LayoutMetrics metrics, float frontZ,
            BoardLayoutConfig layout)
        {
            TubeId = tubeId;
            m_IsGiver = kind == TubeKind.Giver;
            m_FrontZ = frontZ;
            m_LabelFrontZ = layout.LabelFrontZ;
            m_GiverBackZ = layout.GiverBackZ;
            m_ClothTopOverhang = layout.ClothTopOverhang;
            m_Capacity = capacity;
            m_Metrics = metrics;
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, 0f);

            m_BodySprite.enabled = !m_IsGiver;
            m_BodySprite.size = new Vector2(metrics.TubeWidth, BoardLayout.TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight));
            m_BodySprite.transform.localPosition = new Vector3(0f, 0f, -frontZ);

            m_ReserveBadge.SetActive(kind == TubeKind.Reserve);
            m_ColorLabel.Hide();

            if (m_IsGiver)
            {
                m_Cap.Hide();
            }
            else
            {
                m_Cap.Place(RimTopLocalY, metrics.TubeWidth * layout.CapWidthRatio, layout.CapDropHeight, -(frontZ + m_LabelFrontZ));
            }

            SetLocked(false);
        }

        public Vector3 GetSlotLocalPosition(int slot)
        {
            if (m_IsGiver)
            {
                return new Vector3(0f, m_Metrics.GiverSlotY + slot * m_Metrics.SlotHeight, 0f);
            }

            return new Vector3(0f, m_Metrics.BaseHeight + (slot + 0.5f) * m_Metrics.SlotHeight, 0f);
        }

        public Vector3 GetSpawnLocalPosition(int slot)
        {
            Vector3 slotPosition = GetSlotLocalPosition(slot);
            return m_IsGiver ? m_Giver.GetSpawnLocalPosition(slotPosition) : slotPosition;
        }

        // A selected Pal rises a little from its own slot and stays inside the tube.
        public Vector3 GetLiftLocalPosition(int slot, float lift)
        {
            Vector3 position = GetSlotLocalPosition(slot);
            position.y += lift;
            return position;
        }

        public Rect GetBoardRect(float touchMargin)
        {
            Vector3 position = transform.localPosition;
            if (m_IsGiver)
            {
                Rect arch = BoardLayout.GiverBounds(new Vector2(position.x, position.y), m_Metrics);
                return new Rect(arch.x - touchMargin, arch.y - touchMargin, arch.width + touchMargin * 2f, arch.height + touchMargin * 2f);
            }

            float height = BoardLayout.TubeHeight(m_Capacity, m_Metrics.SlotHeight, m_Metrics.BaseHeight, m_Metrics.RimHeight);
            return new Rect(
                position.x - m_Metrics.TubeWidth * 0.5f - touchMargin,
                position.y - touchMargin,
                m_Metrics.TubeWidth + touchMargin * 2f,
                height + touchMargin * 2f);
        }

        public void SetLocked(bool locked)
        {
            if (locked && !m_IsGiver)
            {
                m_Cap.Show();
            }
            else
            {
                m_Cap.Hide();
            }
        }

        public void PlayCap(float delay)
        {
            if (!m_IsGiver)
            {
                m_Cap.Play(delay);
            }
        }

        public void ConfigureObstacles(PalColor bound, PalColor cover, bool covered, bool isGiver, PalCatalog catalog)
        {
            ConfigureBoundColor(bound, catalog);

            float rimTop = RimTopLocalY;
            if (covered)
            {
                m_Cover.FitSprite(m_Metrics.TubeWidth, rimTop + m_ClothTopOverhang, -(m_FrontZ + m_LabelFrontZ));
                m_Cover.Show(cover, catalog);
            }
            else
            {
                m_Cover.Hide();
            }

            if (isGiver)
            {
                m_Giver.PlaceArch(BoardLayout.GiverWidth(m_Metrics), m_GiverBackZ);
                m_Giver.Activate();
            }
            else
            {
                m_Giver.Hide();
            }
        }

        public void SetColorGlow(bool glowing)
        {
            m_ColorLabel.SetGlow(glowing);
        }

        public void OpenCover()
        {
            m_Cover.Lift();
        }

        public void SetGiverRemaining(int remaining)
        {
            m_Giver.SetRemaining(remaining);
        }

        public void CloseGiver()
        {
            m_Giver.SetClosed();
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            TubeId = TubeIds.k_NoTube;
            m_Capacity = 0;
            m_IsGiver = false;
            m_ReserveBadge.SetActive(false);
            m_ColorLabel.Hide();
            m_Cap.Hide();
            m_Cover.Hide();
            m_Giver.Hide();
        }

        private void ConfigureBoundColor(PalColor bound, PalCatalog catalog)
        {
            if (bound == PalColor.None || catalog == null || !catalog.TryGet(bound, out PalCatalog.ColorVisual visual))
            {
                m_ColorLabel.Hide();
                return;
            }

            m_ColorLabel.Place(m_Metrics.TubeWidth * k_LabelWidthRatio, m_Metrics.BaseHeight, -(m_FrontZ + m_LabelFrontZ));
            m_ColorLabel.ShowDimmable(visual.DisplayTint);
        }
    }
}
