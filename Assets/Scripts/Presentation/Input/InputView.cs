using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VContainer;

namespace GhostPalsSort.Presentation.Input
{
    public sealed class InputView : MonoBehaviour
    {
        private const int k_RaycastCapacity = 16;

        [SerializeField] private Transform m_BoardRoot;
        [SerializeField] private Camera m_Camera;

        private readonly List<RaycastResult> m_UiHits = new(k_RaycastCapacity);

        private GameControls m_Controls;
        private IGameSession m_Session;
        private IInputGate m_Gate;
        private ITapFilter m_Filter;
        private InputConfig m_Input;
        private ITubeHitTarget m_HitTarget;
        private PointerEventData m_PointerData;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private ILevelDebugNavigation m_Debug;
#endif

        [Inject]
        public void Construct(IGameSession session, IInputGate gate, InputConfig input, ITubeHitTarget hitTarget,
            ITapFilter filter)
        {
            m_Session = session;
            m_Gate = gate;
            m_Input = input;
            m_HitTarget = hitTarget;
            m_Filter = filter;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Debug keys: C wins the level, F fails it. Registered only in the editor and development builds.
        [Inject]
        public void ConstructDebug(ILevelDebugNavigation debug)
        {
            m_Debug = debug;
        }
#endif

        private void Awake()
        {
            m_Controls = new GameControls();
        }

        private void OnEnable()
        {
            m_Controls.Gameplay.Enable();
            m_Controls.Gameplay.Tap.performed += OnTap;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            m_Controls.Debug.Enable();
            m_Controls.Debug.Win.performed += OnDebugWin;
            m_Controls.Debug.Fail.performed += OnDebugFail;
#endif
        }

        private void OnDisable()
        {
            if (m_Controls == null)
            {
                return;
            }

            m_Controls.Gameplay.Tap.performed -= OnTap;
            m_Controls.Gameplay.Disable();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            m_Controls.Debug.Win.performed -= OnDebugWin;
            m_Controls.Debug.Fail.performed -= OnDebugFail;
            m_Controls.Debug.Disable();
#endif
        }

        private void OnDestroy()
        {
            if (m_Controls != null)
            {
                m_Controls.Dispose();
            }
        }

        private void OnTap(InputAction.CallbackContext context)
        {
            if (m_Gate.IsBlocked)
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 screenPoint = pointer.position.ReadValue();
            if (IsPointerOverUi(screenPoint))
            {
                return;
            }

            Vector3 world = m_Camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 0f));
            Vector3 local = m_BoardRoot.InverseTransformPoint(world);
            int tubeId = m_HitTarget.HitTest(new Vector2(local.x, local.y), m_Input.TouchMargin);
            if (m_Filter.Allows(tubeId))
            {
                m_Session.Tap(tubeId);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnDebugWin(InputAction.CallbackContext context)
        {
            if (m_Debug != null)
            {
                m_Debug.ForceWin();
            }
        }

        private void OnDebugFail(InputAction.CallbackContext context)
        {
            if (m_Debug != null)
            {
                m_Debug.ForceFail();
            }
        }
#endif

        private bool IsPointerOverUi(Vector2 screenPoint)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            m_PointerData ??= new PointerEventData(eventSystem);
            m_PointerData.position = screenPoint;
            m_UiHits.Clear();
            eventSystem.RaycastAll(m_PointerData, m_UiHits);
            return m_UiHits.Count > 0;
        }
    }
}
