using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The materials one Pal shows: the context its look states (Hidden / Revealed) work on.
    // Owned by PalView. Assigns shared material arrays only (no .material, no MaterialPropertyBlock).
    public sealed class PalLook
    {
        private readonly SkinnedMeshRenderer m_Renderer;

        public PalLook(SkinnedMeshRenderer renderer)
        {
            m_Renderer = renderer;
        }

        internal IPalLookState State { get; private set; } = PalRevealedState.Instance;
        public PalColor PalColor { get; private set; } = PalColor.None;
        public bool IsDimmed { get; private set; }
        public bool IsHidden => State == PalHiddenState.Instance;

        internal PalMaterialSets MaterialSets { get; private set; }

        public void Configure(PalMaterialSets materialSets)
        {
            MaterialSets = materialSets;
        }

        public void Show(PalColor color, bool hidden)
        {
            PalColor = color;
            IsDimmed = false;
            TransitionTo(hidden ? PalHiddenState.Instance : PalRevealedState.Instance);
        }

        // A hidden Pal stays hidden (it has no color to dim).
        public void SetDimmed(bool dimmed)
        {
            if (IsHidden)
            {
                return;
            }

            IsDimmed = dimmed;
            TransitionTo(PalRevealedState.Instance);
        }

        // Back to a neutral look (despawn / destroy).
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
    }
}
