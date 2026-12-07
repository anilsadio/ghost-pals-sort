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
        [SerializeField] private Transform m_PalAnchor;
        [SerializeField] private GameObject m_ReserveBadge;
        [SerializeField] private CoverVisual m_Cover;
        [SerializeField] private GiverVisual m_Giver;
        [SerializeField] private ColorLabelVisual m_ColorLabel;
        [SerializeField] private TubeCapVisual m_Cap;

        private ITubeShape m_Shape = StandardTubeShape.Instance;
        private TubeViewSettings m_Settings;
        private int m_Capacity;

        public int TubeId { get; private set; } = TubeIds.k_NoTube;
        public Transform PalAnchor => m_PalAnchor;
        public float RimTopLocalY => m_Shape.RimTopLocalY(m_Capacity, m_Settings.Metrics);

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            TubeId = TubeIds.k_NoTube;
            m_Capacity = 0;
            m_Shape = StandardTubeShape.Instance;
            m_ReserveBadge.SetActive(false);
            m_ColorLabel.Hide();
            m_Cap.Hide();
            m_Cover.Hide();
            m_Giver.Hide();
        }

        public void Setup(int tubeId, TubeKind kind, int capacity, Vector2 boardPosition, in TubeViewSettings settings)
        {
            TubeId = tubeId;
            m_Shape = TubeShapes.For(kind);
            m_Capacity = capacity;
            m_Settings = settings;
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, 0f);

            LayoutMetrics metrics = settings.Metrics;
            m_BodySprite.enabled = m_Shape.Body == TubeBody.Glass;
            m_BodySprite.size = new Vector2(metrics.TubeWidth, BoardLayout.TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight));
            m_BodySprite.transform.localPosition = new Vector3(0f, 0f, -settings.FrontZ);
            m_ReserveBadge.SetActive(kind == TubeKind.Reserve);
            m_ColorLabel.Hide();
            m_ColorLabel.SetPulse(settings.LabelGlowScale, settings.LabelGlowPulseDuration);
            PlaceCap();
            PlaceArch();
            SetLocked(false);
        }

        public Vector3 GetSlotLocalPosition(int slot)
        {
            return m_Shape.SlotLocalPosition(slot, m_Settings.Metrics);
        }

        public Vector3 GetSpawnLocalPosition(int slot)
        {
            return m_Shape.SpawnLocalPosition(slot, m_Settings.Metrics);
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
            Rect rect = m_Shape.BoundsRect(new Vector2(position.x, position.y), m_Capacity, m_Settings.Metrics);
            return new Rect(rect.x - touchMargin, rect.y - touchMargin, rect.width + touchMargin * 2f, rect.height + touchMargin * 2f);
        }

        public void SetLocked(bool locked)
        {
            if (locked)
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
            m_Cap.Play(delay);
        }

        public void ConfigureObstacles(PalColor bound, PalColor cover, bool covered, PalCatalog catalog)
        {
            ConfigureBoundColor(bound, catalog);
            if (!covered)
            {
                m_Cover.Hide();
                return;
            }

            m_Cover.Place(m_Settings.Metrics.TubeWidth, RimTopLocalY + m_Settings.ClothTopOverhang, m_Settings.PartsZ,
                m_Settings.CoverLiftDistance, m_Settings.CoverLiftDuration);
            m_Cover.Show(cover, catalog);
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
            if (m_Shape.Body == TubeBody.Arch)
            {
                m_Giver.SetRemaining(remaining);
            }
        }

        public void CloseGiver()
        {
            if (m_Shape.Body == TubeBody.Arch)
            {
                m_Giver.SetClosed();
            }
        }

        private void PlaceCap()
        {
            if (m_Shape.Body != TubeBody.Glass)
            {
                m_Cap.Unplace();
                return;
            }

            m_Cap.Place(RimTopLocalY, m_Settings.Metrics.TubeWidth * m_Settings.CapWidthRatio, m_Settings.CapDropHeight,
                m_Settings.CapDropDuration, m_Settings.PartsZ);
        }

        private void PlaceArch()
        {
            if (m_Shape.Body != TubeBody.Arch)
            {
                m_Giver.Hide();
                return;
            }

            m_Giver.PlaceArch(BoardLayout.GiverWidth(m_Settings.Metrics), m_Settings.GiverBackZ);
            m_Giver.Activate();
        }

        private void ConfigureBoundColor(PalColor bound, PalCatalog catalog)
        {
            if (bound == PalColor.None || !catalog.TryGet(bound, out PalCatalog.ColorVisual visual))
            {
                m_ColorLabel.Hide();
                return;
            }

            // The ribbon wraps the gold base: its top edge sits on the base's top.
            m_ColorLabel.Place(m_Settings.Metrics.TubeWidth, m_Settings.Metrics.BaseHeight, m_Settings.PartsZ);
            m_ColorLabel.Show(visual.DisplayTint, true);
        }
    }
}
