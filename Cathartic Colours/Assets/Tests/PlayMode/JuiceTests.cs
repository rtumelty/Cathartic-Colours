// CC-018.6: the extra juice on a merge and at game over. A merge starts a ripple along the grid lines, a heavy tier
// (Tier3 and up) adds a shockwave ring, more particles and a short camera shake, the particles are the merged
// tile's shape, and a move vibrates once (Android only; the pulse is counted everywhere). Game over dims the tiles
// and flickers the grid out before the panel shows, and a restart brings everything back. Each effect has an off switch.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Data;
using Gameplay;
using Gameplay.Board;
using NUnit.Framework;
using SaveSystem;
using Simulation;
using TestSupport;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlayModeTests
{
    public class JuiceTests : PlaythroughTest
    {
        // Two Small reds merge (Tier1); a yellow Large and the indicator sit apart.
        static readonly string Tier1Board = BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Yl"), (2, 2, "i"));
        // Two Large reds clear each other (Tier3 in Standard mode).
        static readonly string Tier3Board = BoardNotation.Build(4, 3, (0, 0, "Rl"), (1, 0, "Rl"), (3, 2, "Yl"), (2, 2, "i"));
        // Two merges in one move: a Small red pair and a Small blue pair.
        static readonly string TwoMergesBoard = BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (0, 1, "Bs"), (1, 1, "Bs"), (3, 2, "Yl"), (2, 2, "i"));
        // Advanced mode: Orange Large + Blue Medium make a Rainbow Large (Tier3) without clearing; Red Small + Red Small make a Medium (Tier1).
        static readonly string AdvancedTier3Board = BoardNotation.Build(4, 3, (0, 0, "Ol"), (1, 0, "Bm"), (3, 2, "Yl"), (2, 2, "i"));
        static readonly string AdvancedTier1Board = BoardNotation.Build(4, 3, (0, 0, "Rs"), (1, 0, "Rs"), (3, 2, "Yl"), (2, 2, "i"));

        static GameRenderer Renderer => PresentationRegistry.ActiveGameRenderer;

        // Runs a test with some BoardStyle values changed, and puts the shared asset back afterwards.
        static IEnumerator WithStyle(Action<BoardStyle> change, Func<IEnumerator> body)
        {
            BoardStyle style = Renderer.Style;
            string saved = JsonUtility.ToJson(style);
            change(style);
            try
            {
                yield return body();
            }
            finally
            {
                JsonUtility.FromJsonOverwrite(saved, style);
            }
        }

        // The grid shader's ripple arrays, as set on the grid renderer.
        static Vector4[] RippleStrengths()
        {
            var block = new MaterialPropertyBlock();
            Renderer.GridRenderer.GetPropertyBlock(block);
            return block.GetVectorArray("_RippleB");
        }

        // Plays the move, then watches the camera until the visuals are idle. The camera's rest position can move for
        // other reasons (the layout reacts to the HUD changing), so the shake is measured against the renderer's own
        // rest position. Returns the biggest distance from rest, and the last rest position seen while it shook.
        IEnumerator WatchMove(Direction direction, Action<float, Vector3?> done, Action midShake = null)
        {
            float biggest = 0f;
            Vector3? lastRest = null;
            bool calledMid = false;
            yield return Driver.Move(direction);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (true)
            {
                var renderer = Renderer;
                if (renderer.Shake.Active)
                {
                    if (midShake != null && !calledMid)
                    {
                        calledMid = true;
                        midShake();
                    }
                    lastRest = renderer.CameraRestPosition;
                    biggest = Mathf.Max(biggest, Vector3.Distance(Camera.main.transform.position, lastRest.Value));
                }
                if (renderer.VisualsIdle)
                    break;
                Assert.Less(Time.realtimeSinceStartup, deadline, "The move's animations finish.");
                yield return null;
            }
            done(biggest, lastRest);
        }

        // ------------------------------------------------------------------ grid ripple

        [UnityTest]
        public IEnumerator AMerge_StartsARippleAtTheTargetCell_AndAMoveWithoutAMergeDoesNot()
        {
            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            Assert.AreEqual(0, renderer.Ripples.ActiveCount(Time.time), "No ripple before the move.");
            int before = renderer.Ripples.StartedCount;

            yield return Driver.Move(Direction.Up); // nothing can merge going up: the reds sit in the top-most free row
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(before, renderer.Ripples.StartedCount, "A move that merges nothing starts no ripple.");

            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            renderer = Renderer;
            before = renderer.Ripples.StartedCount;
            yield return Driver.Move(Direction.Left);

            Assert.AreEqual(before + 1, renderer.Ripples.StartedCount, "The merge starts one ripple.");
            Assert.IsTrue(renderer.Ripples.IsActiveAtCell(new Vector2Int(0, 0), Time.time), "The ripple is centred on the target cell (0, 0).");
            Assert.Greater(RippleStrengths().Max(v => v.x), 0f, "The grid shader has been given the ripple.");
        }

        [UnityTest]
        public IEnumerator ARippleOfAHigherTier_TravelsFurtherAndBrighter()
        {
            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            yield return Driver.Move(Direction.Left);
            Vector4 high = default;
            for (int i = 0; i < Gameplay.Board.GridRipples.Capacity; i++)
                if (renderer.Ripples.IsActive(i, Time.time)) high = renderer.Ripples.A[i];
            yield return GameDriver.WaitForVisualsIdle(1f);

            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            renderer = Renderer;
            yield return Driver.Move(Direction.Left);
            Vector4 low = default;
            for (int i = 0; i < Gameplay.Board.GridRipples.Capacity; i++)
                if (renderer.Ripples.IsActive(i, Time.time)) low = renderer.Ripples.A[i];
            Assert.Greater(high.w, low.w, "Tier3's ripple reaches further than Tier1's (reach, in cells).");
        }

        [UnityTest]
        public IEnumerator TheRippleSwitch_StopsRipples()
        {
            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.rippleEnabled = false, () => RippleOffBody());
        }

        IEnumerator RippleOffBody()
        {
            int before = Renderer.Ripples.StartedCount;
            yield return Driver.Move(Direction.Left);
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(before, Renderer.Ripples.StartedCount, "No ripple with the switch off.");
        }

        // ------------------------------------------------------------------ camera shake

        [UnityTest]
        public IEnumerator ATier1Merge_LeavesTheCameraStill()
        {
            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            int shakes = Renderer.Shake.StartedCount;
            float biggest = -1f;
            Vector3? lastRest = null;
            yield return WatchMove(Direction.Left, (d, r) => { biggest = d; lastRest = r; });
            Assert.AreEqual(shakes, Renderer.Shake.StartedCount, "No shake for a Tier1 merge.");
            Assert.AreEqual(0f, biggest, "The camera is never offset.");
            Assert.IsNull(lastRest, "The camera was never in a shake.");
        }

        [UnityTest]
        public IEnumerator ATier3Merge_ShakesTheCamera_AndItIsBackAtRestExactlyWhenTheVisualsAreIdle()
        {
            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            int shakes = Renderer.Shake.StartedCount;
            float biggest = -1f;
            Vector3? lastRest = null;
            yield return WatchMove(Direction.Left, (d, r) => { biggest = d; lastRest = r; });

            Assert.AreEqual(shakes + 1, Renderer.Shake.StartedCount, "A Tier3 merge shakes the camera.");
            Assert.IsNotNull(lastRest);
            Assert.Greater(biggest, 0.0005f, "The camera moved during the shake.");
            Assert.Less(biggest, Renderer.cellSize * 0.2f, "The shake is small.");
            Assert.IsFalse(Renderer.Shake.Active);
            Assert.AreEqual(lastRest.Value, Camera.main.transform.position, "Back exactly on its rest position once the visuals are idle.");
            Assert.AreEqual(Camera.main.transform.position, Renderer.CameraRestPosition);
        }

        // CC-064: a swipe that can't slide or merge anything shakes the camera along the swipe's axis only.
        static readonly string AgainstTheWallBoard = BoardNotation.Build(4, 3, (0, 0, "Rs"), (3, 2, "i"));

        IEnumerator InvalidSwipeBody(Direction direction, bool horizontal)
        {
            var renderer = Renderer;
            int shakes = renderer.Shake.StartedCount;
            int moves = Driver.MoveCount;
            float alongAxis = 0f, acrossAxis = 0f;
            Vector3? lastRest = null;
            yield return Driver.Move(direction);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (true)
            {
                renderer = Renderer;
                if (renderer.Shake.Active)
                {
                    lastRest = renderer.CameraRestPosition;
                    Vector3 offset = Camera.main.transform.position - lastRest.Value;
                    alongAxis = Mathf.Max(alongAxis, Mathf.Abs(horizontal ? offset.x : offset.y));
                    acrossAxis = Mathf.Max(acrossAxis, Mathf.Abs(horizontal ? offset.y : offset.x));
                }
                if (renderer.VisualsIdle) break;
                Assert.Less(Time.realtimeSinceStartup, deadline, "The shake finishes.");
                yield return null;
            }
            Assert.AreEqual(shakes + 1, renderer.Shake.StartedCount, "An invalid swipe starts one shake.");
            Assert.AreEqual(moves, Driver.MoveCount, "The swipe isn't counted as a move.");
            Assert.Greater(alongAxis, 0.0005f, "The camera moved along the swipe axis.");
            Assert.Less(alongAxis, renderer.cellSize * 0.2f, "The shake is small.");
            Assert.AreEqual(0f, acrossAxis, 1e-5f, "The camera never moved across the swipe axis.");
            Assert.AreEqual(lastRest.Value, Camera.main.transform.position, "Back exactly on its rest position.");
        }

        [UnityTest]
        public IEnumerator AnInvalidSwipe_ShakesTheCameraAlongTheSwipeAxisOnly_AndItReturnsToRest()
        {
            yield return Driver.ResumeWith(AgainstTheWallBoard, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return InvalidSwipeBody(Direction.Left, true); // the red block already sits against the left wall

            yield return Driver.ResumeWith(AgainstTheWallBoard, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return InvalidSwipeBody(Direction.Down, false); // and on the bottom row
        }

        [UnityTest]
        public IEnumerator AValidMoveWithoutAHeavyMerge_StartsNoShake_AndTheInvalidSwitchStopsTheShake()
        {
            yield return Driver.ResumeWith(AgainstTheWallBoard, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            int shakes = Renderer.Shake.StartedCount;
            yield return Driver.Move(Direction.Up); // slides up: valid
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(shakes, Renderer.Shake.StartedCount, "A valid move shakes nothing.");

            yield return Driver.ResumeWith(AgainstTheWallBoard, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.invalidMoveShakeEnabled = false, () => InvalidOffBody());
        }

        IEnumerator InvalidOffBody()
        {
            int shakes = Renderer.Shake.StartedCount;
            yield return Driver.Move(Direction.Left);
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(shakes, Renderer.Shake.StartedCount, "No shake with the switch off.");
        }

        [UnityTest]
        public IEnumerator TheShakeAndTierFeedbackSwitches_StopTheShake()
        {
            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.shakeEnabled = false, () => NoShakeBody());

            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.tierFeedbackEnabled = false, () => NoShakeBody());
        }

        IEnumerator NoShakeBody()
        {
            int shakes = Renderer.Shake.StartedCount;
            float biggest = -1f;
            yield return WatchMove(Direction.Left, (d, r) => biggest = d);
            Assert.AreEqual(shakes, Renderer.Shake.StartedCount);
            Assert.AreEqual(0f, biggest);
        }

        [UnityTest]
        public IEnumerator ALayoutChangeDuringAShake_MovesTheRestPosition_AndTheShakeStillEndsOnIt()
        {
            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            MethodInfo updateCamera = typeof(GameRenderer).GetMethod("UpdateCamera", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(updateCamera, "GameRenderer.UpdateCamera is the layout callback.");

            Vector3 restBefore = renderer.CameraRestPosition;
            Vector3 restDuring = default;
            float offsetDuring = -1f;
            Vector3? lastRest = null;
            // The layout callback runs mid-shake (as when the window resizes) with other HUD heights, so the camera rests elsewhere.
            yield return WatchMove(Direction.Left, (d, r) => lastRest = r, () =>
            {
                updateCamera.Invoke(renderer, new object[] { 150f, 400f });
                restDuring = renderer.CameraRestPosition;
                offsetDuring = Vector3.Distance(Camera.main.transform.position, restDuring);
            });

            Assert.AreNotEqual(restBefore, restDuring, "The layout change moved the rest position.");
            Assert.Less(offsetDuring, renderer.cellSize * 0.2f, "The camera stays within the shake's reach of the new rest position, not the old one.");
            Assert.IsNotNull(lastRest);
            Assert.AreEqual(lastRest.Value, Camera.main.transform.position, "The shake ended exactly on the rest position.");
        }

        // ------------------------------------------------------------------ shockwave and tiers

        [UnityTest]
        public IEnumerator AHeavyMergeThatClearsNothing_GetsAShockwaveRing_AndALightOneDoesNot()
        {
            yield return Driver.ResumeWith(AdvancedTier1Board, GameMode.AdvancedColorMerge);
            yield return GameDriver.WaitForVisualsIdle();
            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(0, AnimatorRings(), "A Tier1 merge has no ring.");
            yield return GameDriver.WaitForVisualsIdle(1f);

            yield return Driver.ResumeWith(AdvancedTier3Board, GameMode.AdvancedColorMerge);
            yield return GameDriver.WaitForVisualsIdle();
            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(1, AnimatorRings(), "A Tier3 merge that destroys neither tile has a ring where it landed.");
            yield return GameDriver.WaitForVisualsIdle(1f);
        }

        static int AnimatorRings() => Renderer.AnimatorRingCount;

        // ------------------------------------------------------------------ shaped particles

        IEnumerator WaitForBurst(int emittedBefore)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (Renderer.ShapedParticles.EmittedCount == emittedBefore)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "The merge burst.");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AMergeBurstsIntoParticlesInTheMergedTilesShape()
        {
            foreach (var (colour, token, shape) in new[] { (BlockColor.PrimaryA, "R", TileShape.Circle), (BlockColor.PrimaryB, "Y", TileShape.Triangle) })
            {
                string board = BoardNotation.Build(4, 3, (0, 0, token + "s"), (1, 0, token + "s"), (3, 2, "Bl"), (2, 2, "i"));
                yield return Driver.ResumeWith(board, GameMode.Standard);
                yield return GameDriver.WaitForVisualsIdle();
                var renderer = Renderer;
                BoardStyle style = renderer.Style;
                Assert.AreEqual(style.ShapeFor(colour), shape, "The style's shape for " + colour);
                int emitted = renderer.ShapedParticles.EmittedCount;

                yield return Driver.Move(Direction.Left);
                yield return WaitForBurst(emitted);

                Assert.AreEqual(shape, renderer.ShapedParticles.LastShape, colour + " merges burst into " + shape + " particles.");
                Assert.AreEqual(style.particleCount, renderer.ShapedParticles.EmittedCount - emitted, "A Tier1 merge bursts into the light count.");
                var system = renderer.ShapedParticles.SystemFor(shape);
                Assert.IsNotNull(system, "A particle system for the shape was made.");
                var particleRenderer = system.GetComponent<ParticleSystemRenderer>();
                Assert.AreEqual(ParticleSystemRenderMode.Mesh, particleRenderer.renderMode, "The particles are meshes, not round blobs.");
                Assert.AreEqual(TileOutlines.CornerCount(shape) + 1, particleRenderer.mesh.vertexCount, "The mesh is the shape's outline filled from its centre.");
                yield return null;
                Assert.Greater(system.particleCount, 0, "Particles are alive.");
                yield return GameDriver.WaitForVisualsIdle(1f);
            }
        }

        [UnityTest]
        public IEnumerator AHeavyMerge_BurstsIntoMoreParticles()
        {
            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            int emitted = renderer.ShapedParticles.EmittedCount;
            yield return Driver.Move(Direction.Left);
            yield return WaitForBurst(emitted);
            Assert.AreEqual(renderer.Style.heavyParticleCount, renderer.ShapedParticles.EmittedCount - emitted);
            Assert.Greater(renderer.Style.heavyParticleCount, renderer.Style.particleCount);
        }

        [UnityTest]
        public IEnumerator TheParticleSwitch_StopsTheBurst()
        {
            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.shapedParticlesEnabled = false, () => NoBurstBody());
        }

        IEnumerator NoBurstBody()
        {
            int emitted = Renderer.ShapedParticles.EmittedCount;
            yield return Driver.Move(Direction.Left);
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(emitted, Renderer.ShapedParticles.EmittedCount, "No shaped particles with the switch off.");
        }

        // ------------------------------------------------------------------ CC-075.2: rainbow particles

        // How many distinct hues the live particles of a burst show (hues bucketed to 1/24 of a turn).
        static int DistinctHues(ParticleSystem system, out int alive)
        {
            var particles = new ParticleSystem.Particle[system.main.maxParticles];
            alive = system.GetParticles(particles);
            var hues = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < alive; i++)
            {
                Color.RGBToHSV(particles[i].startColor, out float hue, out _, out _);
                hues.Add(Mathf.RoundToInt(hue * 24f) % 24);
            }
            return hues.Count;
        }

        IEnumerator BurstAndCountHues(string board, GameMode mode, Direction direction, Action<int, int> result)
        {
            yield return Driver.ResumeWith(board, mode);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            int emitted = renderer.ShapedParticles.EmittedCount;
            yield return Driver.Move(direction);
            yield return WaitForBurst(emitted);
            yield return null;
            var system = renderer.ShapedParticles.SystemFor(renderer.ShapedParticles.LastShape.Value);
            Assert.IsNotNull(system);
            int hues = DistinctHues(system, out int alive);
            result(hues, alive);
            yield return GameDriver.WaitForVisualsIdle(1f);
        }

        [UnityTest]
        public IEnumerator ARainbowClear_InAdvancedColorMerge_BurstsInSeveralHues()
        {
            string board = BoardNotation.Build(4, 3, (0, 0, "Al"), (1, 0, "Al"), (3, 2, "Yl"), (2, 2, "i"));
            int hues = 0, alive = 0;
            yield return BurstAndCountHues(board, GameMode.AdvancedColorMerge, Direction.Left, (h, a) => { hues = h; alive = a; });
            Assert.GreaterOrEqual(alive, 3, "A burst of several particles.");
            Assert.GreaterOrEqual(hues, 3, "A Rainbow clear gives its particles at least 3 distinct hues.");
        }

        [UnityTest]
        public IEnumerator AColorMergeClear_BurstsInSeveralHues()
        {
            string board = BoardNotation.Build(4, 3, (0, 0, "Os"), (1, 0, "Bs"), (3, 2, "Yl"), (2, 2, "i"));
            int hues = 0, alive = 0;
            yield return BurstAndCountHues(board, GameMode.ColorMerge, Direction.Left, (h, a) => { hues = h; alive = a; });
            Assert.GreaterOrEqual(alive, 3, "A burst of several particles.");
            Assert.GreaterOrEqual(hues, 3, "A mix next to its missing primary clears in rainbow: at least 3 distinct hues.");
        }

        [UnityTest]
        public IEnumerator AnOrdinaryMerge_BurstsInOneColour()
        {
            int hues = 0, alive = 0;
            yield return BurstAndCountHues(Tier1Board, GameMode.Standard, Direction.Left, (h, a) => { hues = h; alive = a; });
            Assert.GreaterOrEqual(alive, 3);
            Assert.AreEqual(1, hues, "A Red merge's particles are all red.");
        }

        // ------------------------------------------------------------------ haptics

        [UnityTest]
        public IEnumerator AMove_VibratesOnce_StrongerForAHigherTier_AndNotWithTheSwitchOff()
        {
            yield return Driver.ResumeWith(TwoMergesBoard, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            int pulses = Haptics.PulseCount;
            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(pulses + 1, Haptics.PulseCount, "Two merges in one move make one pulse.");
            int lightMs = Haptics.LastMilliseconds, lightAmplitude = Haptics.LastAmplitude;
            yield return GameDriver.WaitForVisualsIdle(1f);

            yield return Driver.ResumeWith(Tier3Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            pulses = Haptics.PulseCount;
            yield return Driver.Move(Direction.Left);
            Assert.AreEqual(pulses + 1, Haptics.PulseCount);
            Assert.Greater(Haptics.LastMilliseconds, lightMs, "A higher tier vibrates longer.");
            Assert.Greater(Haptics.LastAmplitude, lightAmplitude, "A higher tier vibrates harder.");
            yield return GameDriver.WaitForVisualsIdle(1f);

            yield return Driver.ResumeWith(Tier1Board, GameMode.Standard);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.hapticsEnabled = false, () => NoHapticBody());
        }

        IEnumerator NoHapticBody()
        {
            int pulses = Haptics.PulseCount;
            yield return Driver.Move(Direction.Left);
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.AreEqual(pulses, Haptics.PulseCount, "No pulse with the switch off.");
        }

        // ------------------------------------------------------------------ game over

        static readonly TimeSpan PanelBudget = TimeSpan.FromSeconds(3);

        [UnityTest, Category("TP_OVER_08")]
        public IEnumerator GameOver_DimsTheTilesAndFlickersTheGrid_ThenShowsThePanel_AndARestartBringsItAllBack()
        {
            yield return Driver.ResumeWith(CaseChecks.AlmostFullCheckerboard, GameMode.Standard, spawnNextColour: true);
            yield return GameDriver.WaitForVisualsIdle();
            var renderer = Renderer;
            Assert.IsTrue(renderer.GameOverPanelReady, "Nothing holds the panel back while the game goes on.");
            Assert.AreEqual(1f, renderer.GridBrightness);

            float start = Time.realtimeSinceStartup;
            yield return Driver.MoveWithoutSettling(CaseChecks.GameOverMove);
            Assert.IsTrue(Driver.IsGameOver);
            Assert.IsFalse(Driver.IsGameOverPanelShown, "The panel is not up the moment the game ends.");
            Assert.IsFalse(renderer.VisualsIdle, "The sequence counts as animating.");

            bool sawDimming = false, sawFlicker = false;
            float panelAt = -1f;
            float lowestGrid = 1f;
            while (Time.realtimeSinceStartup - start < PanelBudget.TotalSeconds)
            {
                foreach (var visual in renderer.TileVisuals.Values)
                    if (visual.Brightness < 1f && visual.Brightness > renderer.Style.gameOverTileLevel + 0.01f)
                        sawDimming = true;
                if (renderer.GridBrightness < 1f)
                    sawFlicker = true;
                lowestGrid = Mathf.Min(lowestGrid, renderer.GridBrightness);
                if (Driver.IsGameOverPanelShown)
                {
                    panelAt = Time.realtimeSinceStartup - start;
                    break;
                }
                yield return null;
            }
            Assert.GreaterOrEqual(panelAt, 0f, "The panel appears.");
            Assert.Less(panelAt, 1.2f, "The whole sequence is well under 1.2 s.");
            Assert.Greater(panelAt, renderer.Style.gameOverPanelDelaySeconds * 0.5f, "The panel waited for the sequence.");
            Assert.IsTrue(sawFlicker, "The grid dimmed while the sequence ran.");
            yield return GameDriver.WaitForVisualsIdle(2f);
            Assert.IsTrue(sawDimming, "The tiles dimmed gradually rather than jumping.");

            foreach (var visual in renderer.TileVisuals.Values)
                Assert.AreEqual(renderer.Style.gameOverTileLevel, visual.Brightness, 1e-4f, "Every tile ends dimmed.");
            Assert.AreEqual(renderer.Style.gameOverGridLevel, renderer.GridBrightness, 1e-4f, "The grid ends dimmed.");

            renderer.RestartGame();
            yield return GameDriver.Frames(3);
            yield return GameDriver.WaitForVisualsIdle(1f);
            Assert.IsFalse(Driver.IsGameOverPanelShown, "The panel is gone after the restart.");
            Assert.AreEqual(1f, renderer.GridBrightness, "The grid is back at full brightness.");
            Assert.IsTrue(renderer.GameOverPanelReady);
            Assert.Greater(renderer.TileVisuals.Count, 0);
            foreach (var visual in renderer.TileVisuals.Values)
                Assert.AreEqual(1f, visual.Brightness, "Tiles are back at full brightness.");
        }

        [UnityTest]
        public IEnumerator TheGameOverSwitch_ShowsThePanelAtOnce()
        {
            yield return Driver.ResumeWith(CaseChecks.AlmostFullCheckerboard, GameMode.Standard, spawnNextColour: true);
            yield return GameDriver.WaitForVisualsIdle();
            yield return WithStyle(style => style.gameOverSequenceEnabled = false, () => AtOnceBody());
        }

        IEnumerator AtOnceBody()
        {
            yield return Driver.MoveWithoutSettling(CaseChecks.GameOverMove);
            yield return GameDriver.Frames(2);
            Assert.IsTrue(Driver.IsGameOver);
            Assert.IsTrue(Driver.IsGameOverPanelShown, "The panel shows at once.");
            Assert.AreEqual(1f, Renderer.GridBrightness, "The grid is not dimmed.");
        }

        [UnityTest, Category("TP_OVER_09")]
        public IEnumerator AGameThatLoadsAlreadyOver_ShowsThePanelAtOnce_WithTheTilesDimmed()
        {
            Driver.WriteSave(CaseChecks.GameOverSave, GameMode.Standard, spawnNextColour: true);
            var data = SaveGameManager.LoadSaveGame();
            data.gameOver = true;
            SaveGameManager.WriteSave(data);
            yield return Driver.OpenMenu();
            yield return GameDriver.WaitUntil(() => Driver.IsShown("resume-game-button"), "the Resume button to show");
            yield return Driver.Click("resume-game-button");
            yield return Driver.WaitForGameplay();
            yield return GameDriver.Frames(3);

            Assert.IsTrue(Driver.IsGameOver, "The saved game is over.");
            Assert.IsTrue(Driver.IsGameOverPanelShown, "The panel is up straight away, with no sequence to wait for.");
            Assert.IsFalse(Renderer.GameOverSequenceRunning);
            Assert.AreEqual(Renderer.Style.gameOverGridLevel, Renderer.GridBrightness, 1e-4f);
        }
    }
}
