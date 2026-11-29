namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed partial class LevelEditorWindow
    {
        private const float k_LeftWidth = 220f;
        private const float k_BottomHeight = 140f;

        private LevelListPanel m_ListPanel;
        private ValidationPanel m_ValidationPanel;
        private int m_LastContentVersion;

        partial void OnPanelsInit()
        {
            m_LeftPanelWidth = k_LeftWidth;
            m_BottomPanelHeight = k_BottomHeight;
            m_ListPanel = new LevelListPanel(SetLevel);
            m_ValidationPanel = new ValidationPanel(m_State, m_ListPanel);
        }

        partial void DrawLeftPanel()
        {
            m_ListPanel.Draw(m_Level);
        }

        partial void DrawBottomPanel()
        {
            m_ValidationPanel.Draw(m_Level);
        }

        partial void OnLevelChanged()
        {
            m_LastContentVersion = m_State.ContentVersion;
            m_ValidationPanel.ClearSolve();
            m_ValidationPanel.Revalidate(m_Level);
        }

        partial void OnLevelModified()
        {
            if (m_State.ContentVersion != m_LastContentVersion)
            {
                m_LastContentVersion = m_State.ContentVersion;
                m_ValidationPanel.ClearSolve();
            }

            m_ValidationPanel.Revalidate(m_Level);
        }

        private void OnInspectorUpdate()
        {
            if (m_ValidationPanel != null && m_ValidationPanel.Poll())
            {
                Repaint();
            }
        }

        private void OnDestroy()
        {
            m_ValidationPanel?.CancelSolve();
        }
    }
}
