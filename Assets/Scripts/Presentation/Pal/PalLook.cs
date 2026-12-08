using DG.Tweening;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The materials and face mesh one Pal shows: the context its look states (Hidden / Revealing / Revealed) work on.
    // Owned by PalView. Assigns shared material arrays and shared meshes only (no .material, no MaterialPropertyBlock).
    public sealed class PalLook
    {
        private const int k_MaterialSlots = 2;
        private static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly SkinnedMeshRenderer m_Renderer;
        private readonly Material[] m_WipeSet = new Material[k_MaterialSlots];
        private readonly TweenCallback m_OnWipeDone;
        private RevealMaterialPool m_WipePool;
        private Material[] m_WipeTarget;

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

        // Wipes the question marks off toward color and returns true. No clone free (or no material for the color):
        // an instant reveal, returns false. The revealed part takes the color material's own base color.
        public bool PlayRevealWipe(PalColor color, float duration, RevealMaterialPool pool)
        {
            // Finish a running wipe before borrowing: Revealing.Exit returns WipeClone, which must still be the old clone.
            if (State == PalRevealingState.Instance)
            {
                TransitionTo(PalRevealedState.Instance);
            }

            Material[] target = MaterialSets != null ? MaterialSets.Get(color, false) : null;
            if (pool == null || target == null || !pool.TryRent(out Material clone))
            {
                Show(color, false);
                return false;
            }

            PalColor = color;
            IsDimmed = false;
            WipeTint = target[0].HasProperty(s_BaseColorId) ? target[0].GetColor(s_BaseColorId) : Color.white;
            m_WipeTarget = target;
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
            if (MaterialSets != null)
            {
                ShowMesh(MaterialSets.NeutralMesh);
            }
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

        // Swaps the face; a null mesh is never assigned (the current one stays), an unchanged one is not re-assigned.
        internal void ShowMesh(Mesh mesh)
        {
            if (mesh != null && m_Renderer != null && m_Renderer.sharedMesh != mesh)
            {
                m_Renderer.sharedMesh = mesh;
            }
        }

        internal void ShowWipeClone()
        {
            // Body wipes; the eyes keep the color set's eye material throughout.
            m_WipeSet[0] = WipeClone;
            m_WipeSet[1] = m_WipeTarget[1];
            ShowMaterials(m_WipeSet);
        }

        internal void ReturnWipeClone()
        {
            if (m_WipePool != null)
            {
                m_WipePool.Return(WipeClone);
            }

            m_WipePool = null;
            m_WipeTarget = null;
            WipeClone = null;
        }

        private void OnWipeDone()
        {
            Wipe = null;
            TransitionTo(PalRevealedState.Instance);
        }
    }
}
