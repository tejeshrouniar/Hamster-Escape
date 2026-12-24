using System.Collections;
using HamsterEscape.Data;
using HamsterEscape.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HamsterEscape.Tests.PlayMode
{
    public sealed class CardboardChewPlayModeTests
    {
        private GameObject _gridGo;
        private CardboardGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _gridGo = new GameObject("TestGrid");
            _grid = _gridGo.AddComponent<CardboardGrid>();
            _grid.Configure(new[] { "NAWR" }, null, null, null, null, tapePeelable: true);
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
        public IEnumerator Build_IsIdempotent_AndHandlesTapePeelAndSoak()
        {
            Assert.AreEqual(4, _grid.Tiles.Count);

            // Second Build() should not duplicate tiles.
            _grid.Build();
            Assert.AreEqual(4, _grid.Tiles.Count);

            CardboardTile normalTile = _grid.Tiles[0];
            CardboardTile tapedTile = _grid.Tiles[1];
            CardboardTile wetTile = _grid.Tiles[2];
            CardboardTile reinforcedTile = _grid.Tiles[3];

            Assert.AreEqual(CardboardTileState.Normal, normalTile.State);
            Assert.AreEqual(CardboardTileState.Taped, tapedTile.State);
            Assert.AreEqual(CardboardTileState.Wet, wetTile.State);
            Assert.AreEqual(CardboardTileState.Reinforced, reinforcedTile.State);
            Assert.IsTrue(reinforcedTile.IsBlocked);

            // Peel group 'A' -> becomes Normal.
            _grid.PeelTapeGroup('A');
            Assert.AreEqual(CardboardTileState.Normal, tapedTile.State);

            // Soak world rect over all tiles -> Normal becomes Wet, Reinforced stays Reinforced.
            _grid.SoakWorldRect(new Rect(-1f, -1f, 5f, 5f));
            Assert.AreEqual(CardboardTileState.Wet, normalTile.State);
            Assert.AreEqual(CardboardTileState.Wet, tapedTile.State);
            Assert.AreEqual(CardboardTileState.Reinforced, reinforcedTile.State);

            // Complete chew on normal tile -> removed & collider disabled.
            normalTile.OnChewCompleted();
            Assert.IsTrue(normalTile.IsRemoved);
            Assert.IsFalse(normalTile.GetComponent<BoxCollider2D>().enabled);

            yield return null;
        }
    }
}
