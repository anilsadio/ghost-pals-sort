using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Board;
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
        private GameFeelConfig m_GameFeel;
        private BoardView m_BoardView;
        private PointerEventData m_PointerData;

        [Inject]
        public void Construct(IGameSession session, IInputGate gate, GameFeelConfig gameFeel, BoardView boardView)
        {
            m_Session = session;
            m_Gate = gate;
            m_GameFeel = gameFeel;
            m_BoardView = boardView;
        }

        private void Awake()
        {
            EnsureControls();
        }

        private void OnEnable()
        {
            EnsureControls();
            m_Controls.Gameplay.Enable();
            m_Controls.Gameplay.Tap.performed += OnTap;
        }

        private void OnDisable()
        {
            if (m_Controls == null)
            {
                return;
            }

            m_Controls.Gameplay.Tap.performed -= OnTap;
            m_Controls.Gameplay.Disable();
        }

        private void OnDestroy()
        {
            if (m_Controls != null)
            {
                m_Controls.Dispose();
            }
        }

        private void EnsureControls()
        {
            if (m_Controls == null)
            {
                m_Controls = new GameControls();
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
            int tubeId = TubeHitTester.Hit(new Vector2(local.x, local.y), m_BoardView.Tubes, m_GameFeel.TouchMargin);
            m_Session.Tap(tubeId);
        }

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
