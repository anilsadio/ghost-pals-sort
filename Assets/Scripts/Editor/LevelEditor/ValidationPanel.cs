using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GhostPalsSort.Config.Levels;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Solving;
using GhostPalsSort.Logic.Validation;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed class ValidationPanel
    {
        private const float k_SidePanelWidth = 280f;

        private readonly LevelEditorState m_State;
        private readonly LevelListPanel m_List;

        private ValidationReport m_Report;
        private string m_Error;
        private Task<SolverResult> m_SolveTask;
        private CancellationTokenSource m_SolveCts;
        private string m_SolveResultText;
        private readonly Stopwatch m_SolveClock = new();
        private Vector2 m_Scroll;

        public ValidationPanel(LevelEditorState state, LevelListPanel list)
        {
            m_State = state;
            m_List = list;
        }

        public bool IsSolving => m_SolveTask != null;

        public void Revalidate(LevelDefinition level)
        {
            m_Report = null;
            m_Error = null;
            if (level == null)
            {
                return;
            }

            try
            {
                m_Report = LevelValidator.Validate(LevelDataConverter.Convert(level));
            }
            catch (Exception exception)
            {
                m_Error = exception.Message;
            }
        }

        public string IssueSummary()
        {
            if (m_Error != null)
            {
                return m_Error;
            }

            if (m_Report == null || m_Report.IsValid)
            {
                return null;
            }

            const int maxShown = 8;
            var builder = new StringBuilder();
            int shown = Mathf.Min(maxShown, m_Report.Issues.Count);
            for (int issueIndex = 0; issueIndex < shown; issueIndex++)
            {
                builder.Append("- ").Append(m_Report.Issues[issueIndex].Message).Append('\n');
            }

            if (m_Report.Issues.Count > shown)
            {
                builder.Append("... and ").Append(m_Report.Issues.Count - shown).Append(" more");
            }

            return builder.ToString();
        }

        public void ClearSolve()
        {
            CancelSolve();
            m_SolveResultText = null;
        }

        public void CancelSolve()
        {
            if (m_SolveCts != null)
            {
                m_SolveCts.Cancel();
                m_SolveCts.Dispose();
            }

            m_SolveClock.Stop();

            m_SolveTask = null;
            m_SolveCts = null;
        }

        public bool Poll()
        {
            if (m_SolveTask == null || !m_SolveTask.IsCompleted)
            {
                return m_SolveTask != null;
            }

            m_SolveClock.Stop();
            m_SolveResultText = DescribeResult(m_SolveTask);
            m_SolveCts.Dispose();
            m_SolveTask = null;
            m_SolveCts = null;
            return true;
        }

        public void Draw(LevelDefinition level)
        {
            EditorGUILayout.BeginHorizontal();
            DrawIssues();
            DrawActions(level);
            EditorGUILayout.EndHorizontal();
        }

        private static string DescribeResult(Task<SolverResult> task)
        {
            if (task.IsFaulted)
            {
                return $"Solver error: {task.Exception?.GetBaseException().Message}";
            }

            SolverResult result = task.Result;
            return result.Status switch
            {
                SolverStatus.Solvable => $"Solvable in {result.Moves.Count} moves ({result.ExploredStates} states)",
                SolverStatus.Unsolvable => $"Unsolvable ({result.ExploredStates} states)",
                _ => $"Unknown: budget reached or cancelled ({result.ExploredStates} states)"
            };
        }

        private void DrawIssues()
        {
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
            if (m_Error != null)
            {
                EditorGUILayout.HelpBox(m_Error, MessageType.Error);
            }
            else if (m_Report != null && m_Report.IsValid)
            {
                EditorGUILayout.LabelField("No issues.");
            }
            else if (m_Report != null)
            {
                for (int issueIndex = 0; issueIndex < m_Report.Issues.Count; issueIndex++)
                {
                    DrawIssue(m_Report.Issues[issueIndex]);
                }
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawIssue(ValidationIssue issue)
        {
            string tube = issue.TubeIndex >= 0 ? $"Tube {issue.TubeIndex}: " : string.Empty;
            if (GUILayout.Button($"{tube}{issue.Message}", EditorStyles.helpBox) && issue.TubeIndex >= 0 && issue.TubeIndex < m_State.TubeCount)
            {
                m_State.SelectedTube = issue.TubeIndex;
                m_State.ExtraSpotSelected = false;
            }
        }

        private void DrawActions(LevelDefinition level)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(k_SidePanelWidth));
            EditorGUILayout.LabelField("Solver", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(IsSolving || level == null))
            {
                if (GUILayout.Button("Check solvable"))
                {
                    StartSolve(level);
                }
            }

            using (new EditorGUI.DisabledScope(!IsSolving))
            {
                if (GUILayout.Button("Cancel"))
                {
                    CancelSolve();
                    m_SolveResultText = "Cancelled";
                }
            }

            EditorGUILayout.EndHorizontal();
            using (new EditorGUI.DisabledScope(level == null))
            {
                // Kept right under the solver row: the window can clip the bottom of this panel.
                if (GUILayout.Button("Play this level", GUILayout.Height(24f)))
                {
                    PlayLevelOverride.Play(level, m_List);
                }
            }

            EditorGUILayout.LabelField(IsSolving ? $"Solving... {m_SolveClock.Elapsed.TotalSeconds:0.0} s" : m_SolveResultText ?? string.Empty, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();
        }

        private void StartSolve(LevelDefinition level)
        {
            LevelData data;
            try
            {
                data = LevelDataConverter.Convert(level);
            }
            catch (Exception exception)
            {
                m_SolveResultText = $"Cannot convert level: {exception.Message}";
                return;
            }

            m_SolveResultText = null;
            m_SolveClock.Restart();
            m_SolveCts = new CancellationTokenSource();
            CancellationToken token = m_SolveCts.Token;
            m_SolveTask = Task.Run(() => Solver.Solve(data, Solver.DefaultMaxStates, token), token);
        }
    }
}
