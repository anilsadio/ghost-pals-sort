using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The materials one Pal shows: the context its look states (Hidden / Revealing / Revealed) work on.
    // Owned by PalView. Assigns shared material arrays only (no .material, no MaterialPropertyBlock).
    public sealed class PalLook
    {
        private const int k_MaterialSlots = 2;

        private readonly SkinnedMeshRenderer m_Renderer;
        private readonly Material[] m_WipeSet = new Material[k_MaterialSlots];
        private readonly TweenCallback m_OnWipeDone;
        private PalCatalog m_Catalog;
        private RevealMaterialPool m_WipePool;

        public PalLook(SkinnedMeshRenderer renderer)
        {
            m_Renderer = renderer;
            m_OnWipeDone = OnWipeDone;
        }

        internal IPalLookState State { get; private set; } = PalRevealedState.Instance;
        public PalColor PalColor { get; private set; } = PalColor.None;
        public bool IsDimmed { get; private set; }
        public bool IsHidden => State == PalHiddenState.Instance;

        internal PalMaterialSets MaterialSets { get; private set; }
        internal Material WipeClone { get; private set; }
        internal Color WipeTint { get; private set; }
        internal float WipeDuration { get; private set; }
        internal Tween Wipe { get; set; }
        internal TweenCallback WipeDoneCallback => m_OnWipeDone;

        public void Configure(PalCatalog catalog, PalMaterialSets materialSets)
        {
            m_Catalog = catalog;
            MaterialSets = materialSets;
        }

        public void Show(PalColor color, bool hidden)
        {
            PalColor = color;
            IsDimmed = false;
            TransitionTo(hidden ? PalHiddenState.Instance : PalRevealedState.Instance);
        }

        // Wipes the question marks off toward color and returns true. No clone free (or no tint for the color):
        // an instant reveal, returns false.
        public bool PlayRevealWipe(PalColor color, float duration, RevealMaterialPool pool)
        {
            // Finish a running wipe before borrowing: Revealing.Exit returns WipeClone, which must still be the old clone.
            if (State == PalRevealingState.Instance)
            {
                TransitionTo(PalRevealedState.Instance);
            }

            if (pool == null || !m_Catalog.TryGet(color, out PalCatalog.ColorVisual visual) || !pool.TryRent(out Material clone))
            {
                Show(color, false);
                return false;
            }

            PalColor = color;
            IsDimmed = false;
            WipeTint = visual.DisplayTint;
            WipeDuration = duration;
            WipeClone = clone;
            m_WipePool = pool;
            TransitionTo(PalRevealingState.Instance);
            return true;
        }

        // A running wipe completes first. A hidden Pal stays hidden (it has no color to dim).
        public void SetDimmed(bool dimmed)
        {
            if (IsHidden)
            {
                return;
            }

            IsDimmed = dimmed;
            TransitionTo(PalRevealedState.Instance);
        }

        public void FastForward(float multiplier)
        {
            State.FastForward(this, multiplier);
        }

        // Back to a neutral look with nothing borrowed (despawn / destroy).
        public void Clear()
        {
            PalColor = PalColor.None;
            IsDimmed = false;
            TransitionTo(PalRevealedState.Instance);
        }

        internal void TransitionTo(IPalLookState next)
        {
            State.Exit(this);
            State = next;
            next.Enter(this);
        }

        internal void ShowMaterials(Material[] materials)
        {
            if (materials != null && m_Renderer != null)
            {
                m_Renderer.sharedMaterials = materials;
            }
        }

        internal void ShowWipeClone()
        {
            m_WipeSet[0] = WipeClone;
            m_WipeSet[1] = WipeClone;
            ShowMaterials(m_WipeSet);
        }

        internal void ReturnWipeClone()
        {
            if (m_WipePool != null)
            {
                m_WipePool.Return(WipeClone);
            }

            m_WipePool = null;
            WipeClone = null;
        }

        private void OnWipeDone()
        {
            Wipe = null;
            TransitionTo(PalRevealedState.Instance);
        }
    }
}
