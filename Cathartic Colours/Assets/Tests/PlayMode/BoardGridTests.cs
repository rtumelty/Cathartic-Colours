// CC-018.2: the board's grid is one quad. After a restart there is still exactly one, and it covers every cell.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class BoardGridTests : PlaythroughTest
    {
        static int GridCount() => Object.FindObjectsByType<GameObject>().Count(g => g.name == Gameplay.GameRenderer.GridObjectName);

        void AssertOneGridCoveringEveryCell(string when)
        {
            Assert.AreEqual(1, GridCount(), $"{when}: exactly one grid object.");
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsNotNull(renderer.GridRenderer, $"{when}: the renderer holds the grid.");
            var bounds = renderer.GridRenderer.bounds;
            for (int y = 0; y < Driver.GridHeight; y++)
            {
                for (int x = 0; x < Driver.GridWidth; x++)
                {
                    Vector3 centre = renderer.CellCentre(x, y);
                    Assert.IsTrue(bounds.min.x <= centre.x && centre.x <= bounds.max.x && bounds.min.y <= centre.y && centre.y <= bounds.max.y,
                        $"{when}: the grid's bounds {bounds} cover the centre of cell ({x}, {y}) at {centre}.");
                }
            }
        }

        [UnityTest]
        public IEnumerator GridIsOneObjectCoveringTheBoard_BeforeAndAfterARestart()
        {
            yield return Driver.StartFromMenu(GameMode.Standard, 5, 4, spawnNextColour: true);
            yield return GameDriver.Frames(2);
            AssertOneGridCoveringEveryCell("At the start");

            PresentationRegistry.ActiveGameRenderer.RestartGame();
            yield return GameDriver.Frames(5); // destroyed objects go at the end of the frame
            AssertOneGridCoveringEveryCell("After the restart");
        }
    }
}
