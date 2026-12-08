using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The glass body and the Pal anchor. Optional parts (giver arch, reserve badge, color label, cover, cap) come from
    // TubePartPools the first time the tube needs them and go back on despawn; a call for an absent part does nothing.
    public sealed class TubeView : MonoBehaviour, IPoolable
    {
        private const float k_SquishWidenShare = 0.6f;
        private const float k_SquishPressShare = 0.25f;
        private const float k_SquishOvershoot = 1f;
        private const float k_SquishPeriod = 0.3f;

        [SerializeField] private SpriteRenderer m_BodySprite;
        [SerializeField] private Transform m_PalAnchor;

        private ITubeShape m_Shape = StandardTubeShape.Instance;
        private TubeViewSettings m_Settings;
        private TubePartPools m_Parts;
        private CoverVisual m_Cover;
        private GiverVisual m_Giver;
        private ColorLabelVisual m_ColorLabel;
        private TubeCapVisual m_Cap;
        private ReserveBadgeVisual m_ReserveBadge;
        private Sequence m_Squish;
        private TweenCallback m_OnSquishDone;
        private int m_Capacity;

        public int TubeId { get; private set; } = TubeIds.k_NoTube;
        public Transform PalAnchor => m_PalAnchor;
        public float RimTopLocalY => m_Shape.RimTopLocalY(m_Capacity, m_Settings.Metrics);

        public void OnSpawn()
        {
        }

        private void OnDestroy()
        {
            KillSquish();
        }

        public void OnDespawn()
        {
            KillSquish();
            TubeId = TubeIds.k_NoTube;
            m_Capacity = 0;
            m_Shape = StandardTubeShape.Instance;
            ReleaseParts();
        }

        public void Setup(int tubeId, TubeKind kind, int capacity, Vector2 boardPosition, in TubeViewSettings settings,
            TubePartPools parts)
        {
            TubeId = tubeId;
            m_Shape = TubeShapes.For(kind);
            m_Capacity = capacity;
            m_Settings = settings;
            m_Parts = parts;
            transform.localPosition = new Vector3(boardPosition.x, boardPosition.y, 0f);

            LayoutMetrics metrics = settings.Metrics;
            m_BodySprite.enabled = m_Shape.Body == TubeBody.Glass;
            m_BodySprite.size = new Vector2(metrics.TubeWidth, BoardLayout.TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight));
            m_BodySprite.transform.localPosition = new Vector3(0f, 0f, -settings.FrontZ);
            if (kind == TubeKind.Reserve && m_ReserveBadge == null)
            {
                m_ReserveBadge = Attach(m_Parts.GetBadge());
            }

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
            if (!locked)
            {
                if (m_Cap != null)
                {
                    m_Cap.Hide();
                }

                return;
            }

            if (EnsureCap())
            {
                m_Cap.Show();
            }
        }

        // The cap drops after delay; when it lands the whole tube (glass, cap and the Pals under PalAnchor) squashes
        // toward its base and springs back.
        public void PlayCap(float delay)
        {
            if (!EnsureCap())
            {
                return;
            }

            m_Cap.Play(delay);
            PlaySquish(delay + m_Cap.LandTime);
        }

        public void ConfigureObstacles(PalColor bound, PalColor cover, bool covered, PalCatalog catalog)
        {
            ConfigureBoundColor(bound, catalog);
            if (!covered)
            {
                ReleaseCover();
                return;
            }

            if (m_Cover == null)
            {
                m_Cover = Attach(m_Parts.GetCover());
            }

            m_Cover.Place(m_Settings.Metrics.TubeWidth, RimTopLocalY + m_Settings.ClothTopOverhang, m_Settings.PartsZ,
                m_Settings.CoverLiftDistance, m_Settings.CoverLiftDuration);
            m_Cover.Show(cover, catalog);
        }

        public void SetColorGlow(bool glowing)
        {
            if (m_ColorLabel != null)
            {
                m_ColorLabel.SetGlow(glowing);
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

        // Only a glass body has a rim to cap.
        private bool EnsureCap()
        {
            if (m_Cap != null)
            {
                return true;
            }

            if (m_Shape.Body != TubeBody.Glass)
            {
                return false;
            }

            m_Cap = Attach(m_Parts.GetCap());
            m_Cap.Place(RimTopLocalY - m_Settings.CapSeatDepth, m_Settings.Metrics.TubeWidth * m_Settings.CapWidthRatio,
                m_Settings.CapDropHeight, m_Settings.CapDropDuration, m_Settings.CapLandSquash, m_Settings.PartsZ);
            m_Cap.Hide();
            return true;
        }

        // The root's pivot is the tube's base, so Y squashes downward onto it.
        private void PlaySquish(float delay)
        {
            KillSquish();
            float amount = m_Settings.TubeSquish;
            float duration = m_Settings.TubeSquishDuration;
            if (amount <= 0f || duration <= 0f)
            {
                return;
            }

            Transform self = transform;
            float press = duration * k_SquishPressShare;
            m_OnSquishDone ??= ClearSquish;
            m_Squish = DOTween.Sequence()
                .SetDelay(delay)
                .OnComplete(m_OnSquishDone);
            m_Squish.Append(self.DOScale(new Vector3(1f + amount * k_SquishWidenShare, 1f - amount, 1f), press)
                .SetEase(Ease.OutQuad));
            m_Squish.Append(self.DOScale(Vector3.one, duration - press)
                .SetEase(Ease.OutElastic, k_SquishOvershoot, k_SquishPeriod));
        }

        private void ClearSquish()
        {
            m_Squish = null;
        }

        private void KillSquish()
        {
            if (m_Squish != null)
            {
                m_Squish.Kill();
                m_Squish = null;
            }

            transform.localScale = Vector3.one;
        }

        private void PlaceArch()
        {
            if (m_Shape.Body != TubeBody.Arch)
            {
                return;
            }

            if (m_Giver == null)
            {
                m_Giver = Attach(m_Parts.GetGiver());
            }

            m_Giver.PlaceArch(BoardLayout.GiverWidth(m_Settings.Metrics), BoardLayout.GiverHeight(m_Capacity, m_Settings.Metrics), m_Settings.GiverBackZ);
            m_Giver.Activate();
        }

        private void ConfigureBoundColor(PalColor bound, PalCatalog catalog)
        {
            if (bound == PalColor.None || !catalog.TryGet(bound, out PalCatalog.ColorVisual visual))
            {
                ReleaseLabel();
                return;
            }

            if (m_ColorLabel == null)
            {
                m_ColorLabel = Attach(m_Parts.GetLabel());
            }

            // The ribbon wraps the gold base: its top edge sits on the base's top.
            m_ColorLabel.SetPulse(m_Settings.LabelGlowScale, m_Settings.LabelGlowPulseDuration);
            m_ColorLabel.Place(m_Settings.Metrics.TubeWidth, m_Settings.Metrics.BaseHeight, m_Settings.PartsZ);
            m_ColorLabel.Show(visual.DisplayTint, true);
        }

        private T Attach<T>(T part) where T : Component
        {
            part.transform.SetParent(transform, false);
            return part;
        }

        private void ReleaseParts()
        {
            ReleaseCover();
            ReleaseLabel();
            if (m_Giver != null)
            {
                m_Parts.Release(m_Giver);
                m_Giver = null;
            }

            if (m_Cap != null)
            {
                m_Parts.Release(m_Cap);
                m_Cap = null;
            }

            if (m_ReserveBadge != null)
            {
                m_Parts.Release(m_ReserveBadge);
                m_ReserveBadge = null;
            }
        }

        private void ReleaseCover()
        {
            if (m_Cover == null)
            {
                return;
            }

            m_Parts.Release(m_Cover);
            m_Cover = null;
        }

        private void ReleaseLabel()
        {
            if (m_ColorLabel == null)
            {
                return;
            }

            m_Parts.Release(m_ColorLabel);
            m_ColorLabel = null;
        }
    }
}
