using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    public sealed class BackgroundView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer m_Renderer;
        [SerializeField] private Camera m_Camera;

        private Vector2Int m_LastScreen;
        private float m_LastOrthoSize;
        private bool m_Fitted;

        private void Awake()
        {
            if (m_Camera == null)
            {
                m_Camera = Camera.main;
            }
        }

        private void Start()
        {
            Fit();
        }

        private void LateUpdate()
        {
            if (m_Camera == null)
            {
                return;
            }

            if (m_Fitted && Screen.width == m_LastScreen.x && Screen.height == m_LastScreen.y
                && Mathf.Approximately(m_Camera.orthographicSize, m_LastOrthoSize))
            {
                return;
            }

            Fit();
        }

        public void Fit()
        {
            if (m_Camera == null || m_Renderer == null || m_Renderer.sprite == null)
            {
                return;
            }

            m_LastScreen = new Vector2Int(Screen.width, Screen.height);
            m_LastOrthoSize = m_Camera.orthographicSize;
            m_Fitted = true;

            Vector2 spriteSize = m_Renderer.sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            {
                return;
            }

            float viewHeight = m_Camera.orthographicSize * 2f;
            float viewWidth = viewHeight * m_Camera.aspect;
            float scale = Mathf.Max(viewWidth / spriteSize.x, viewHeight / spriteSize.y);
            Transform cameraTransform = m_Camera.transform;
            Vector3 center = m_Renderer.sprite.bounds.center * scale;
            Vector3 position = transform.position;
            transform.position = new Vector3(
                cameraTransform.position.x - center.x,
                cameraTransform.position.y - center.y,
                position.z);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
