// CC-018.5: many tiles appearing with no move (a resume here) sweep in diagonally from the bottom-left cell, and the
// whole cascade ends within BoardStyle's cap. A move made during the cascade finishes it at once.
using System.Collections;
using System.Collections.Generic;
using Gameplay;
using Gameplay.Board;
using NUnit.Framework;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class CascadeTests : PlaythroughTest
    {
        const int Size = 8;
        const float FrameMargin = 0.35f; // frame timing: a frame can be long in batchmode, and the wait polls once per frame

        // Every cell holds a block. Pairs of columns share a colour, so a move Left merges every row; the rows
        // alternate colour so nothing merges vertically.
        static string FullBoard()
        {
            var cells = new List<(int x, int y, string token)>();
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool red = ((x / 2) + y) % 2 == 0;
                    cells.Add((x, y, red ? "Rs" : "Ys"));
                }
            return BoardNotation.Build(Size, Size, cells.ToArray());
        }

        static TileVisual VisualAt(GameRenderer renderer, int x, int y)
        {
            foreach (var visual in renderer.TileVisuals.Values)
                if (!visual.IsIndicator && visual.Cell.x == x && visual.Cell.y == y)
                    return visual;
            return null;
        }

        [UnityTest, Category("TP_SAVE_13")]
        public IEnumerator ResumingAFullBoard_CascadesFromTheBottomLeft_AndFinishesWithinTheCap()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.Standard);
            float t0 = Time.time;
            var renderer = PresentationRegistry.ActiveGameRenderer;
            var style = renderer.Style;

            float nearStart = -1f, farStart = -1f;
            while (!renderer.VisualsIdle)
            {
                float t = Time.time - t0;
                var near = VisualAt(renderer, 0, 0);
                var far = VisualAt(renderer, Size - 1, Size - 1);
                if (nearStart < 0f && near != null && near.AnimationScale.x > 0.01f)
                    nearStart = t;
                if (farStart < 0f && far != null && far.AnimationScale.x > 0.01f)
                    farStart = t;
                Assert.Less(t, style.cascadeCapSeconds + FrameMargin, "The cascade is over within the cap, plus frame timing.");
                yield return null;
            }

            Assert.GreaterOrEqual(farStart, 0f, "The far corner appeared.");
            if (nearStart >= 0f)
                Assert.Less(nearStart, farStart, "The bottom-left tile starts before the top-right one.");
            Assert.Less(Time.time - t0, style.cascadeCapSeconds + FrameMargin, "Idle within the cap, plus frame timing.");
            MotionTests.AssertEveryVisualRestsOnItsBlock("After the cascade");
        }

        [UnityTest, Category("TP_SAVE_13")]
        public IEnumerator AMoveDuringTheCascade_FinishesItAtOnce_AndLeavesEveryVisualAtRest()
        {
            yield return Driver.ResumeWith(FullBoard(), GameMode.Standard);
            var renderer = PresentationRegistry.ActiveGameRenderer;
            Assert.IsFalse(renderer.VisualsIdle, "The cascade is still running when the move is made.");

            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(1, Driver.MoveCount, "The move was accepted.");

            yield return GameDriver.WaitForVisualsIdle(1f);
            MotionTests.AssertEveryVisualRestsOnItsBlock("After the move made during the cascade");
        }
    }
}
