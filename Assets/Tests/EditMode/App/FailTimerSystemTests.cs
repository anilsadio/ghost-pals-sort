using GhostPalsSort.App.Flow;
using GhostPalsSort.App.Tests.Support;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class FailTimerSystemTests
    {
        private const float k_GraceSeconds = 1f;

        private FlowConfig m_Config;
        private MessageChannel<LevelFailedMessage> m_Failed;
        private MessageChannel<NoMovesMessage> m_NoMoves;
        private MessageChannel<MovesRestoredMessage> m_MovesRestored;
        private MessageChannel<LevelStartedMessage> m_LevelStarted;
        private MessageChannel<LevelWonMessage> m_LevelWon;
        private FailTimerSystem m_System;

        [SetUp]
        public void SetUp()
        {
            m_Config = ScriptableObject.CreateInstance<FlowConfig>();
            var serialized = new SerializedObject(m_Config);
            serialized.FindProperty("m_FailGraceSeconds").floatValue = k_GraceSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Failed = new MessageChannel<LevelFailedMessage>();
            m_NoMoves = new MessageChannel<NoMovesMessage>();
            m_MovesRestored = new MessageChannel<MovesRestoredMessage>();
            m_LevelStarted = new MessageChannel<LevelStartedMessage>();
            m_LevelWon = new MessageChannel<LevelWonMessage>();
            m_System = new FailTimerSystem(m_Config, m_Failed, m_NoMoves, m_MovesRestored, m_LevelStarted, m_LevelWon, m_Failed);
            m_System.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            m_System.Dispose();
            Object.DestroyImmediate(m_Config);
        }

        [Test]
        public void Tick_WithoutNoMoves_PublishesNothing()
        {
            m_System.Tick(10f);

            Assert.That(m_Failed.Published, Is.Empty);
        }

        [Test]
        public void Tick_BeforeTheGraceElapses_PublishesNothing()
        {
            m_NoMoves.Publish(new NoMovesMessage());

            m_System.Tick(k_GraceSeconds * 0.5f);

            Assert.That(m_Failed.Published, Is.Empty);
        }

        [Test]
        public void Tick_AfterTheGraceElapses_PublishesLevelFailedOnce()
        {
            m_NoMoves.Publish(new NoMovesMessage());

            m_System.Tick(k_GraceSeconds * 0.6f);
            m_System.Tick(k_GraceSeconds * 0.6f);
            m_System.Tick(k_GraceSeconds);

            Assert.That(m_Failed.Published.Count, Is.EqualTo(1));
        }

        [Test]
        public void MovesRestored_CancelsTheGrace()
        {
            m_NoMoves.Publish(new NoMovesMessage());

            m_MovesRestored.Publish(new MovesRestoredMessage());
            m_System.Tick(k_GraceSeconds * 2f);

            Assert.That(m_Failed.Published, Is.Empty);
        }

        [Test]
        public void LevelStarted_CancelsTheGrace()
        {
            m_NoMoves.Publish(new NoMovesMessage());

            m_LevelStarted.Publish(new LevelStartedMessage(0, LevelDifficulty.Normal));
            m_System.Tick(k_GraceSeconds * 2f);

            Assert.That(m_Failed.Published, Is.Empty);
        }

        [Test]
        public void LevelWon_CancelsTheGrace()
        {
            m_NoMoves.Publish(new NoMovesMessage());

            m_LevelWon.Publish(new LevelWonMessage(0));
            m_System.Tick(k_GraceSeconds * 2f);

            Assert.That(m_Failed.Published, Is.Empty);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            m_System.Dispose();

            Assert.That(m_NoMoves.SubscriberCount, Is.EqualTo(0));
        }
    }
}
