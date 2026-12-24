using System.Collections;
using HamsterEscape.Data;
using HamsterEscape.Interaction;
using HamsterEscape.Puzzle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HamsterEscape.Tests.PlayMode
{
    public sealed class PuzzleSystemsPlayModeTests
    {
        private GameObject _gridGo;
        private CardboardGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _gridGo = new GameObject("PuzzleTestGrid");
            _grid = _gridGo.AddComponent<CardboardGrid>();
            _grid.Configure(new[] { "NAR" }, null, null, null, null, tapePeelable: false);
            _grid.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_gridGo != null)
            {
                Object.Destroy(_gridGo);
            }

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator DroppingBox_DropsWhenSupportCellRemoved()
        {
            var boxGo = new GameObject("DroppingBox");
            boxGo.AddComponent<BoxCollider2D>();
            var dropBox = boxGo.AddComponent<DroppingBox>();
            dropBox.Configure(_grid, new[] { new Vector2Int(0, 0) }, DroppingBox.SupportMode.AllRemoved, new Vector3(0f, -1f, 0f), 0.1f);

            float startY = boxGo.transform.position.y;
            _grid.NotifyTileRemoved(0, 0);

            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(dropBox.HasDropped);
            Assert.AreEqual(startY - 1f, boxGo.transform.position.y, 0.05f);

            Object.Destroy(boxGo);
        }

        [UnityTest]
        public IEnumerator WaterBottleAndSoaker_SoaksNormalAndAutoPeelsTapeLeavesReinforced()
        {
            var soakerGo = new GameObject("Soaker");
            var soaker = soakerGo.AddComponent<WaterSoaker>();
            soaker.Configure(_grid, new Vector2(5f, 5f), Vector2.zero);

            var bottleGo = new GameObject("Bottle");
            var bottle = bottleGo.AddComponent<WaterBottle>();
            bottle.Configure(soaker, -75f, 0.05f);

            bottle.Tip();
            yield return new WaitForSeconds(0.15f);

            Assert.IsTrue(bottle.HasTipped);
            Assert.AreEqual(CardboardTileState.Wet, _grid.Tiles[0].State);
            Assert.AreEqual(CardboardTileState.Wet, _grid.Tiles[1].State);
            Assert.AreEqual(CardboardTileState.Reinforced, _grid.Tiles[2].State);

            Object.Destroy(bottleGo);
            Object.Destroy(soakerGo);
        }

        [Test]
        public void CatPawHazard_CyclesThroughTelegraphAndActiveSafely()
        {
            var pawGo = new GameObject("CatPaw");
            pawGo.AddComponent<BoxCollider2D>();
            var paw = pawGo.AddComponent<CatPawHazard>();

            Assert.AreEqual(CatPawHazard.Phase.Idle, paw.CurrentPhase);
            paw.Advance(1.25f);
            Assert.AreEqual(CatPawHazard.Phase.Telegraph, paw.CurrentPhase);
            Assert.IsFalse(paw.IsActive);

            paw.Advance(0.85f);
            Assert.AreEqual(CatPawHazard.Phase.Active, paw.CurrentPhase);
            Assert.IsTrue(paw.IsActive);

            paw.Advance(0.4f);
            Assert.AreEqual(CatPawHazard.Phase.Recover, paw.CurrentPhase);
            Assert.IsFalse(paw.IsActive);

            Object.DestroyImmediate(pawGo);
        }
    }
}
