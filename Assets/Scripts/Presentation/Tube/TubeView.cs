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
        [SerializeField] private ColorLabelVisual m_ColorLabel;
        [SerializeField] private TubeCapVisual m_Cap;

        private const float k_DefaultLabelFrontZ = 0.05f;
        private const float k_DefaultGiverBackZ = 0.2f;
        private const float k_DefaultClothTopOverhang = 0.1f;
        private const float k_DefaultCapWidthRatio = 1.05f;
        private const float k_DefaultCapDropHeight = 1f;
        private const float k_LabelWidthRatio = 1f;

        private LayoutMetrics m_Metrics;
        private int m_Capacity;
        private float m_LiftHeight;
        private bool m_IsGiver;
        private float m_FrontZ;
        private float m_LabelFrontZ = k_DefaultLabelFrontZ;
        private float m_GiverBackZ = k_DefaultGiverBackZ;
        private float m_ClothTopOverhang = k_DefaultClothTopOverhang;

        public int TubeId { get; private set; } = -1;
        public Transform PalAnchor => m_PalAnchor;

        public void Setup(int tubeId, TubeKind kind, int capacity, Vector2 boardPosition, LayoutMetrics metrics, float frontZ = 0f,
            BoardLayoutConfig layout = null)
        {
            TubeId = tubeId;
            m_IsGiver = kind == TubeKind.Giver;
            m_FrontZ = frontZ;
            m_LabelFrontZ = layout != null ? layout.LabelFrontZ : k_DefaultLabelFrontZ;
            m_GiverBackZ = layout != null ? layout.GiverBackZ : k_DefaultGiverBackZ;
            m_ClothTopOverhang = layout != null ? layout.ClothTopOverhang : k_DefaultClothTopOverhang;
            m_Capacity = capacity;
            m_Metrics = metrics;
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, 0f);

            if (m_BodySprite != null)
            {
                m_BodySprite.enabled = !m_IsGiver;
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

            if (m_ColorLabel != null)
            {
                m_ColorLabel.Hide();
            }

            if (m_Cap != null)
            {
                if (m_IsGiver)
                {
                    m_Cap.Hide();
                }
                else
                {
                    float capRatio = layout != null ? layout.CapWidthRatio : k_DefaultCapWidthRatio;
                    float dropHeight = layout != null ? layout.CapDropHeight : k_DefaultCapDropHeight;
                    m_Cap.Place(RimTopLocalY, metrics.TubeWidth * capRatio, dropHeight, -(frontZ + m_LabelFrontZ));
                }
            }

            SetLocked(false);
        }

        public void SetLiftHeight(float liftHeight)
        {
            m_LiftHeight = liftHeight;
        }

        public Vector3 GetSlotLocalPosition(int slot)
        {
            if (m_IsGiver)
            {
                return new Vector3(0f, m_Metrics.GiverSlotY + slot * m_Metrics.SlotHeight, 0f);
            }

            return new Vector3(0f, m_Metrics.BaseHeight + (slot + 0.5f) * m_Metrics.SlotHeight, 0f);
        }

        public float RimTopLocalY => m_IsGiver
            ? BoardLayout.GiverBounds(Vector2.zero, m_Metrics).height
            : m_Metrics.BaseHeight + m_Capacity * m_Metrics.SlotHeight + m_Metrics.RimHeight;

        public Vector3 GetSpawnLocalPosition(int slot)
        {
            Vector3 slotPosition = GetSlotLocalPosition(slot);
            return m_IsGiver && m_Giver != null ? m_Giver.GetSpawnLocalPosition(slotPosition) : slotPosition;
        }

        // A selected Pal rises a little from its own slot and stays inside the tube (v1.2).
        public Vector3 GetLiftLocalPosition(int slot, float lift)
        {
            Vector3 position = GetSlotLocalPosition(slot);
            position.y += lift;
            return position;
        }

        public Vector3 GetHoverLocalPosition(int indexFromTop)
        {
            return new Vector3(0f, RimTopLocalY + m_LiftHeight + indexFromTop * m_Metrics.SlotHeight, 0f);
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
            if (m_Cap == null)
            {
                return;
            }

            if (locked && !m_IsGiver)
            {
                m_Cap.Show(true);
            }
            else
            {
                m_Cap.Hide();
            }
        }

        public void PlayCap(float delay)
        {
            if (m_Cap != null && !m_IsGiver)
            {
                m_Cap.Play(delay);
            }
        }

        public void ConfigureObstacles(PalColor bound, PalColor cover, bool covered, bool isGiver, PalCatalog catalog)
        {
            ConfigureBoundColor(bound, catalog);

            float rimTop = RimTopLocalY;
            if (m_Cover != null)
            {
                if (covered)
                {
                    m_Cover.Fit(0f, rimTop);
                    m_Cover.FitSprite(m_Metrics.TubeWidth, rimTop + m_ClothTopOverhang, -(m_FrontZ + m_LabelFrontZ));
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
                    m_Giver.PlaceArch(BoardLayout.GiverWidth(m_Metrics), m_GiverBackZ);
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
            if (m_ColorLabel != null)
            {
                m_ColorLabel.SetGlow(glowing);
                return;
            }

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

        private void ConfigureBoundColor(PalColor bound, PalCatalog catalog)
        {
            if (m_ColorLabel == null)
            {
                if (m_ColorSymbol != null)
                {
                    m_ColorSymbol.Configure(bound, catalog);
                }

                return;
            }

            if (m_ColorSymbol != null)
            {
                m_ColorSymbol.Configure(PalColor.None, catalog);
            }

            if (bound == PalColor.None || catalog == null || !catalog.TryGet(bound, out PalCatalog.ColorVisual visual))
            {
                m_ColorLabel.Hide();
                return;
            }

            m_ColorLabel.Place(m_Metrics.TubeWidth * k_LabelWidthRatio, m_Metrics.BaseHeight, -(m_FrontZ + m_LabelFrontZ));
            m_ColorLabel.ShowDimmable(visual.DisplayTint);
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

            if (m_ColorLabel != null)
            {
                m_ColorLabel.Hide();
            }

            if (m_Cap != null)
            {
                m_Cap.Hide();
            }

            m_IsGiver = false;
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
