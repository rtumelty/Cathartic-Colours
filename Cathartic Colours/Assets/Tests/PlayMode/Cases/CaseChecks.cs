// Checks shared by the test-plan cases (CC-046.3): the merge case (start from a known board, make one move, check the board,
// the score and the move counter), the first-move case, and the boards the game-over cases share.
using System.Collections;
using NUnit.Framework;
using Simulation;
using TestSupport;

namespace PlayModeTests
{
    static class CaseChecks
    {
        /// <summary>Score and move count the merge cases start from, so "Score +10" is a real change from a non-zero value.</summary>
        public const int StartScore = 40, StartMoves = 3;

        /// <summary>
        /// A merge case: starts from <paramref name="start"/> (spawning off, no indicator, so the board is exact), presses
        /// <paramref name="direction"/> once and checks the board, that the score rose by <paramref name="points"/>, that the move
        /// counter rose by one (or stayed, when the board doesn't change: an invalid move, CC-061), and that the HUD labels show both. Saves a screenshot named <paramref name="shot"/> after the move.
        /// </summary>
        public static IEnumerator Merge(GameDriver driver, GameMode mode, string start, Direction direction, string expected, int points, string shot = null, string beforeShot = null)
        {
            yield return driver.ResumeWith(start, mode, moveCount: StartMoves, score: StartScore);
            driver.AudioEvents();
            Assert.AreEqual(start, driver.Board(), "The game starts from the known board.");
            if (beforeShot != null)
                yield return driver.Screenshot(beforeShot);

            yield return driver.Move(direction);

            driver.AssertBoard(expected, $"{direction} from '{start}'");
            Assert.AreEqual(StartScore + points, driver.Score, $"Score after {direction} from '{start}'");
            // A press that slides and merges nothing is invalid since CC-061: it isn't counted.
            int moves = expected == start ? StartMoves : StartMoves + 1;
            Assert.AreEqual(moves, driver.MoveCount, expected == start ? "A press that changes nothing isn't counted." : "The move counts.");
            Assert.AreEqual($"Score: {StartScore + points}", driver.ScoreText);
            Assert.AreEqual($"Moves: {moves}", driver.MovesText);
            if (shot != null)
                yield return driver.Screenshot(shot);
        }

        /// <summary>
        /// The first-move case of every mode. A new game starts with one indicator at the centre cell (width / 2, height / 2),
        /// which resolves on its own, without input (CC-061 D5): the centre holds a Small Red, Yellow or Blue block, a new
        /// indicator waits in a different cell, and the counters read 0 and 0. The first press, in a direction where the
        /// centre block has an empty cell to slide into, moves it one cell, resolves the indicator, places the next one and
        /// counts 1.
        /// </summary>
        public static IEnumerator FirstMove(GameDriver driver, GameMode mode, int width, int height, string shotPrefix)
        {
            yield return driver.StartFromMenu(mode, width, height, true);
            int cx = width / 2, cy = height / 2;
            Assert.AreEqual(mode, driver.Mode);
            Assert.AreEqual(width, driver.GridWidth);
            Assert.AreEqual(height, driver.GridHeight);
            yield return GameDriver.WaitUntil(() => !BoardNotation.IsIndicatorToken(BoardNotation.TokenAt(driver.Board(), cx, cy)),
                "the starting indicator to resolve on its own");

            string start = driver.Board();
            string centre = BoardNotation.TokenAt(start, cx, cy);
            Assert.IsTrue(centre == "Rs" || centre == "Ys" || centre == "Bs",
                $"The starting indicator became a Small Red, Yellow or Blue block at the centre. Board: {start}");
            Assert.AreEqual(1, BoardNotation.CountIndicators(start), "The next indicator waits. Board: " + start);
            Assert.AreEqual(2, driver.Blocks(), "Only the resolved block and the next indicator are on the board.");
            Assert.AreEqual(0, driver.MoveCount, "Resolving on its own is not a move.");
            Assert.AreEqual("Moves: 0", driver.MovesText);
            Assert.AreEqual("Score: 0", driver.ScoreText);
            yield return driver.Screenshot(shotPrefix + "-before");

            // Left, unless the next indicator is in the way; then right.
            bool blockedLeft = BoardNotation.TokenAt(start, cx - 1, cy) != ".";
            var direction = blockedLeft ? Direction.Right : Direction.Left;
            int tx = blockedLeft ? cx + 1 : cx - 1;
            yield return driver.Move(direction);

            string after = driver.Board();
            Assert.AreEqual(centre, BoardNotation.TokenAt(after, tx, cy), $"The centre block moved one cell {direction}. Board: {after}");
            Assert.AreEqual(1, BoardNotation.CountIndicators(after), "The indicator resolved and a new one appears. Board: " + after);
            Assert.AreEqual(3, driver.Blocks(), "The moved block, the resolved indicator and the new indicator.");
            Assert.AreEqual(1, driver.MoveCount);
            Assert.AreEqual(0, driver.Score);
            Assert.AreEqual("Moves: 1", driver.MovesText);
            Assert.AreEqual("Score: 0", driver.ScoreText);
            yield return driver.Screenshot(shotPrefix + "-after");
        }

        /// <summary>
        /// A 4x4 Standard board with one empty cell (bottom left), no indicator, and colours (x + 2y) mod 3 (Red, Yellow,
        /// Blue), so no two neighbours are equal, even after the bottom row slides one cell. Spawning on, <see cref="GameOverMove"/>
        /// (Left) slides the bottom row, the new indicator fills the cell it frees at the right, and the board is full with
        /// no merge: game over. Right and Up slide nothing, so they are invalid moves (CC-061).
        /// </summary>
        public const string AlmostFullCheckerboard = "Rs Ys Bs Rs|Ys Bs Rs Ys|Bs Rs Ys Bs|. Ys Bs Rs";

        /// <summary>The press that ends the game on <see cref="AlmostFullCheckerboard"/>.</summary>
        public const Direction GameOverMove = Direction.Left;

        /// <summary>
        /// The board after <see cref="GameOverMove"/>: full, no merge possible. As an expected board ("i?": any indicator,
        /// since a spawned one shows its colour, CC-007); to write as a save, use <see cref="GameOverSave"/>.
        /// </summary>
        public const string GameOverBoard = "Rs Ys Bs Rs|Ys Bs Rs Ys|Bs Rs Ys Bs|Ys Bs Rs i?";

        /// <summary>The game over board with a concrete indicator, for writing a save.</summary>
        public const string GameOverSave = "Rs Ys Bs Rs|Ys Bs Rs Ys|Bs Rs Ys Bs|Ys Bs Rs iR";

        /// <summary>Plays the move that ends the game on <see cref="AlmostFullCheckerboard"/> and checks the board is the game over board.</summary>
        /// <summary>
        /// The first of Left, Right, Up and Down in which the cell next to (x, y) is on the board and empty, so a block at
        /// (x, y) slides and the move is valid (CC-061).
        /// </summary>
        public static Direction FreeDirection(string board, int x, int y)
        {
            int width = board.Split('|')[0].Trim().Split(' ').Length;
            int height = board.Split('|').Length;
            foreach (var (d, dx, dy) in new[] { (Direction.Left, -1, 0), (Direction.Right, 1, 0), (Direction.Up, 0, 1), (Direction.Down, 0, -1) })
            {
                int tx = x + dx, ty = y + dy;
                if (tx >= 0 && tx < width && ty >= 0 && ty < height && BoardNotation.TokenAt(board, tx, ty) == ".")
                    return d;
            }
            Assert.Fail($"No free cell next to ({x},{y}). Board: {board}");
            return Direction.Left;
        }

        /// <summary>A direction in which some block (not an indicator) slides into an empty neighbour, so the move is
        /// valid (CC-061). Merges are ignored: meant for sparse boards.</summary>
        public static Direction AnyValidDirection(string board)
        {
            int width = board.Split('|')[0].Trim().Split(' ').Length;
            int height = board.Split('|').Length;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    string token = BoardNotation.TokenAt(board, x, y);
                    if (token == "." || BoardNotation.IsIndicatorToken(token)) continue;
                    foreach (var (d, dx, dy) in new[] { (Direction.Left, -1, 0), (Direction.Right, 1, 0), (Direction.Up, 0, 1), (Direction.Down, 0, -1) })
                    {
                        int tx = x + dx, ty = y + dy;
                        if (tx >= 0 && tx < width && ty >= 0 && ty < height && BoardNotation.TokenAt(board, tx, ty) == ".")
                            return d;
                    }
                }
            Assert.Fail("No block can slide. Board: " + board);
            return Direction.Left;
        }

        /// <summary>
        /// On a new, unseeded game: waits for the starting indicator to resolve on its own, then makes one move that
        /// slides a block, so it is never rejected as invalid (CC-061), and checks that it was counted.
        /// </summary>
        public static IEnumerator ValidMove(GameDriver driver)
        {
            yield return GameDriver.WaitUntil(() => BoardNotation.CountIndicators(driver.Board()) < driver.Blocks(),
                "a block that isn't an indicator");
            int before = driver.MoveCount;
            yield return driver.Move(AnyValidDirection(driver.Board()));
            Assert.AreEqual(before + 1, driver.MoveCount, "The move slid a block and was counted.");
        }

        public static IEnumerator ReachGameOver(GameDriver driver, int score = 0, int moves = 0)
        {
            yield return driver.ResumeWith(AlmostFullCheckerboard, GameMode.Standard, spawnNextColour: true, moveCount: moves, score: score);
            yield return driver.Move(GameOverMove);
            driver.AssertBoard(GameOverBoard, "Left slides the bottom row, so the new indicator fills the cell it frees.");
            Assert.IsTrue(driver.IsGameOver, "A full board with no merge is game over.");
        }
    }

    static class DriverExtensions
    {
        /// <summary>The number of blocks on the board, indicators included.</summary>
        public static int Blocks(this GameDriver driver) => PlayModeTestSupport.Blocks().Length;
    }
}
