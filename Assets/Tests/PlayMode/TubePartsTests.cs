using System.Collections;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Tube;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GhostPalsSort.PlayMode.Tests
{
    // Optional tube parts are pooled prefabs: a tube holds exactly the parts its kind and obstacles need.
    [TestFixture]
    [Timeout(60000)]
    public sealed class TubePartsTests
    {
        private const int k_PlainA = 0;
        private const int k_PlainB = 1;
        private const int k_Covered = 2;
        private const int k_Giver = 3;
        private const int k_Bound = 4;

        private PlayModeTestHelpers m_Helpers;

        [SetUp]
        public void SetUp()
        {
            m_Helpers = new PlayModeTestHelpers();
            m_Helpers.SaveAndResetProgress();
        }

        [TearDown]
        public void TearDown()
        {
            m_Helpers.RestoreProgress();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            yield return m_Helpers.Cleanup();
        }

        [UnityTest]
        public IEnumerator Parts_FollowTubeNeeds_AndReturnToPoolOnRestart()
        {
            yield return m_Helpers.Boot();
            m_Helpers.Session.Start(BuildPartsLevel(), 0, true);
            yield return m_Helpers.WaitForBoardIdle();

            AssertParts(k_PlainA, 0, 0, 0, 0, 0);
            AssertParts(k_PlainB, 0, 0, 0, 0, 0);
            AssertParts(k_Covered, 1, 0, 0, 0, 0);
            AssertParts(k_Giver, 0, 1, 0, 0, 0);
            AssertParts(k_Bound, 0, 0, 1, 0, 0);
            AssertPartsMatchBoard();

            m_Helpers.Session.UseExtraTube();
            yield return m_Helpers.WaitForBoardIdle();
            int extraTube = m_Helpers.Board.Tubes.Count - 1;
            AssertParts(extraTube, 0, 0, 0, 0, 1);

            m_Helpers.Session.Tap(k_PlainB);
            m_Helpers.Session.Tap(k_PlainA);
            yield return m_Helpers.WaitForBoardIdle();
            Assert.That(m_Helpers.Reader.IsLocked(k_PlainA), Is.True, "The red move must lock the tube");
            AssertParts(k_PlainA, 0, 0, 0, 1, 0);
            AssertParts(k_PlainB, 0, 0, 0, 0, 0);

            m_Helpers.Flow.Restart();
            yield return m_Helpers.WaitForBoardIdle();

            AssertPartsMatchBoard();
        }

        // Capacity 2: two lone reds (a move locks one), a full blue tube covered until red locks, a giver, an empty
        // green-bound tube.
        private static LevelData BuildPartsLevel()
        {
            var tubes = new List<TubeData>
            {
                new TubeData(TubeKind.Target, 2, 0f, 0f) { Contents = Pals(PalColor.Red) },
                new TubeData(TubeKind.Target, 2, 1.5f, 0f) { Contents = Pals(PalColor.Red) },
                new TubeData(TubeKind.Target, 2, 3f, 0f) { CoverColor = PalColor.Red, Contents = Pals(PalColor.Blue, PalColor.Blue) },
                new TubeData(TubeKind.Giver, 1, 4.5f, 0f) { GiverVisibleSlots = 1, GiverQueue = Pals(PalColor.Green, PalColor.Green) },
                new TubeData(TubeKind.Target, 2, 6f, 0f) { BoundColor = PalColor.Green }
            };
            return new LevelData("tube-parts", 2, tubes, 7.5f, 0f);
        }

        private static List<PalData> Pals(params PalColor[] colors)
        {
            var pals = new List<PalData>(colors.Length);
            for (int palIndex = 0; palIndex < colors.Length; palIndex++)
            {
                pals.Add(new PalData(colors[palIndex], false));
            }

            return pals;
        }

        private void AssertParts(int tubeId, int covers, int givers, int labels, int caps, int badges)
        {
            Transform tube = m_Helpers.Board.Tubes[tubeId].transform;
            string where = "tube " + tubeId + ": ";
            Assert.That(CountParts<CoverVisual>(tube), Is.EqualTo(covers), where + "covers");
            Assert.That(CountParts<GiverVisual>(tube), Is.EqualTo(givers), where + "givers");
            Assert.That(CountParts<ColorLabelVisual>(tube), Is.EqualTo(labels), where + "color labels");
            Assert.That(CountParts<TubeCapVisual>(tube), Is.EqualTo(caps), where + "caps");
            Assert.That(CountParts<ReserveBadgeVisual>(tube), Is.EqualTo(badges), where + "reserve badges");
        }

        // Every tube holds what the board needs, and every part no tube holds is inactive back in its pool.
        private void AssertPartsMatchBoard()
        {
            int attached = 0;
            for (int tubeId = 0; tubeId < m_Helpers.Board.Tubes.Count; tubeId++)
            {
                TubeKind kind = m_Helpers.Reader.GetKind(tubeId);
                int covers = m_Helpers.Reader.IsCovered(tubeId) ? 1 : 0;
                int givers = kind == TubeKind.Giver ? 1 : 0;
                int labels = m_Helpers.Reader.GetBoundColor(tubeId) != PalColor.None ? 1 : 0;
                int caps = m_Helpers.Reader.IsLocked(tubeId) && kind != TubeKind.Giver ? 1 : 0;
                int badges = kind == TubeKind.Reserve ? 1 : 0;
                AssertParts(tubeId, covers, givers, labels, caps, badges);
                attached += covers + givers + labels + caps + badges;
            }

            int pooledActive = 0;
            int heldByTubes = 0;
            CountLoose<CoverVisual>(ref heldByTubes, ref pooledActive);
            CountLoose<GiverVisual>(ref heldByTubes, ref pooledActive);
            CountLoose<ColorLabelVisual>(ref heldByTubes, ref pooledActive);
            CountLoose<TubeCapVisual>(ref heldByTubes, ref pooledActive);
            CountLoose<ReserveBadgeVisual>(ref heldByTubes, ref pooledActive);
            Assert.That(heldByTubes, Is.EqualTo(attached), "Parts held by tubes");
            Assert.That(pooledActive, Is.Zero, "Pooled parts must be inactive");
        }

        private static int CountParts<T>(Transform tube) where T : Component
        {
            int count = 0;
            for (int childIndex = 0; childIndex < tube.childCount; childIndex++)
            {
                if (tube.GetChild(childIndex).GetComponent<T>() != null)
                {
                    count++;
                }
            }

            return count;
        }

        // Part roots only: the cover's own nested label is not a pooled part.
        private static void CountLoose<T>(ref int heldByTubes, ref int pooledActive) where T : Component
        {
            T[] parts = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int partIndex = 0; partIndex < parts.Length; partIndex++)
            {
                Transform parent = parts[partIndex].transform.parent;
                if (parent != null && parent.GetComponent<CoverVisual>() != null)
                {
                    continue;
                }

                if (parent != null && parent.GetComponent<TubeView>() != null)
                {
                    heldByTubes++;
                }
                else if (parts[partIndex].gameObject.activeSelf)
                {
                    pooledActive++;
                }
            }
        }
    }
}
