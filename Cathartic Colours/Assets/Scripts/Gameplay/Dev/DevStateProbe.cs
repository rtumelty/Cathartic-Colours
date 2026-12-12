// DevStateProbe (CC-047.3, plan decision D4, ADR-007): a read-only state probe for agents driving a development
// build over adb.
//
// DEVELOPMENT BUILDS ONLY. Everything in this file is compiled only when DEVELOPMENT_BUILD or UNITY_EDITOR is defined,
// so a release build contains none of it (checked by ReleaseBuildProbeTests and tools/check-probe.ps1). In the editor
// the code exists for tests but never starts by itself.
//
// How an agent uses it (tools/device.ps1 state):
//   1. Write any text (a request id) to <probe base>/cc-probe/request. On Android the base is the app's internal
//      files folder (/data/user/0/<package>/files), written with `adb shell run-as <package>`, which works because a
//      development build is debuggable. In the editor it is Application.persistentDataPath.
//   2. Within about a quarter of a second the probe deletes the request and writes cc-probe/state.json.
//   3. Read state.json (run-as cat). Its requestId echoes the request text.
//   Until CC-069 the folder was the app's external files folder, which adb's shell user can write directly. On
//   Android 17 the app stopped seeing files the shell user wrote there, so it moved to storage only the app owns.
//
// state.json holds: the scene, the screen size, every named UI Toolkit element with its rectangle in screen pixels
// (top-left origin, as adb input uses), text or value and visibility, the board in test-plan notation with the score,
// move count and game-over flag, and the last FMOD event paths the board raised. Since CC-049 it also holds the view:
// where each grid cell's centre is on screen and which token the game holds there, so a screenshot can be checked
// against the game (tools/device-cases/TP-DROID-15.ps1).
//
// It only reads: no ECS writes (the recorder system only reads AudioEventComponent), no UI changes, no saves.

#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ECS.Components;
using ECS.Systems;
using Simulation;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

namespace Gameplay.Dev
{
    /// <summary>The probe's output, serialised with JsonUtility.</summary>
    [Serializable]
    public class ProbeState
    {
        public string requestId = "";
        public string utc = "";
        public int frame;
        public string scene = "";
        public int screenWidth;
        public int screenHeight;
        public ProbeGame game = new ProbeGame();
        public ProbeElement[] ui = Array.Empty<ProbeElement>();
        public string[] audio = Array.Empty<string>();
        public ProbeView view = new ProbeView();
        public ProbeTilt tilt = new ProbeTilt();
    }

    /// <summary>
    /// The camera's tilt (CC-059.3): where it is, whether a test override is holding it, and what the phone's sensors
    /// say. Angles are in degrees.
    /// </summary>
    [Serializable]
    public class ProbeTilt
    {
        /// <summary>False when there is no gameplay renderer.</summary>
        public bool present;
        /// <summary>The camera's tilt now: x about the board's horizontal axis (positive = camera above), y about its vertical axis (positive = camera to the left).</summary>
        public float x, y;
        /// <summary>True while a tilt request (or a test) holds the tilt; the phone is then ignored.</summary>
        public bool overrideActive;
        /// <summary>The style's tiltEnabled.</summary>
        public bool enabled;
        /// <summary>"attitude", "gravity" or "none" (no sensor, or no reading yet).</summary>
        public string source = "none";
        /// <summary>True when the sensors gave a reading this frame.</summary>
        public bool hasReading;
        /// <summary>The phone's angles: phoneX how far the top leans away from the player, phoneY how far the right edge is lowered. Zero with no reading.</summary>
        public float phoneX, phoneY;
        /// <summary>The phone angle the view treats as straight on now (the drifting rest angle).</summary>
        public float restX, restY;
        /// <summary>The direction of gravity in the device frame (x right, y up the screen, z out of it); zero with no reading.</summary>
        public float downX, downY, downZ;
    }

    /// <summary>
    /// Where the board is drawn (CC-049): each cell's centre in screen pixels and the token the game holds there, the
    /// colours of an empty cell and the background, and how many block visuals the renderer has.
    /// </summary>
    [Serializable]
    public class ProbeView
    {
        /// <summary>False when there is no gameplay renderer, camera or game.</summary>
        public bool present;
        /// <summary>Block GameObjects the renderer holds; the game's block count is game.blocks.</summary>
        public int visuals;
        /// <summary>True while tiles are still sliding, popping, appearing or shrinking away (CC-018.4); screenshots wait for false.</summary>
        public bool animating;
        /// <summary>An empty cell's colour and the camera background, as RRGGBB.</summary>
        public string gridColor = "";
        public string backgroundColor = "";
        /// <summary>One cell's width in screen pixels.</summary>
        public int cellPixels;
        public ProbeCell[] cells = Array.Empty<ProbeCell>();
    }

    [Serializable]
    public class ProbeCell
    {
        public int x, y;
        /// <summary>The board token there: ".", "i", "!" or colour and size ("Rs").</summary>
        public string token = "";
        /// <summary>The cell's centre in screen pixels, top-left origin (as screenshots and adb input use).</summary>
        public int sx, sy;
    }

    [Serializable]
    public class ProbeGame
    {
        /// <summary>False on the menu, or before the gameplay scene has created its entities.</summary>
        public bool present;
        public string mode = "";
        public int width;
        public int height;
        /// <summary>Test-plan notation: rows top first, separated by "|"; cells ".", "i" or colour and size ("Rs").</summary>
        public string board = "";
        public int blocks;
        public int score;
        public int moves;
        public bool gameOver;
        public bool waitingForInput;
        /// <summary>The spawn colour policy of the running game ("Uniform" or "NeedBiased", CC-035.5); empty with no game.</summary>
        public string spawnPolicy = "";
        /// <summary>How much danger the board is in, 0 to 100, as the colour policy measures it; -1 with no game or rules.</summary>
        public int danger = -1;
        /// <summary>The weights the next spawn's colour is drawn with, (1, 1, 1) under Uniform; zeros with no game or rules.</summary>
        public ProbeWeights spawnWeights = new ProbeWeights();
    }

    [Serializable]
    public class ProbeWeights
    {
        public int primaryA, primaryB, primaryC;
    }

    [Serializable]
    public class ProbeElement
    {
        public string name = "";
        public string type = "";
        public string document = "";
        /// <summary>A text element's text, or a field's value as text; empty otherwise.</summary>
        public string text = "";
        public bool visible;
        /// <summary>Rectangle in screen pixels, top-left origin; cx, cy is the centre to tap.</summary>
        public int x, y, width, height, cx, cy;
    }

    [NoAutoStaticsCleanup]
    public static class DevStateProbe
    {
        public const string FolderName = "cc-probe";
        public const string RequestFileName = "request";
        public const string StateFileName = "state.json";
        public const string LogTag = "CC-PROBE";

        static string s_BaseFolder;

        /// <summary>
        /// The probe's folder: the app's internal files folder in an Android player (CC-069), so files that
        /// <c>adb shell run-as</c> writes are seen at once, and <see cref="Application.persistentDataPath"/> elsewhere.
        /// </summary>
        public static string Folder => Path.Combine(BaseFolder, FolderName);

        static string BaseFolder => s_BaseFolder ??= ResolveBaseFolder(Application.isEditor, Application.platform, Application.persistentDataPath, AndroidInternalFilesDir);

        /// <summary>
        /// Picks the probe's base folder. Pure, for tests: an Android player uses the internal files folder when it is
        /// known, everything else (and an Android player that can't read it) uses <paramref name="persistentDataPath"/>.
        /// </summary>
        public static string ResolveBaseFolder(bool isEditor, RuntimePlatform platform, string persistentDataPath, Func<string> androidInternalFilesDir)
        {
            if (isEditor || platform != RuntimePlatform.Android || androidInternalFilesDir == null)
                return persistentDataPath;
            string dir = null;
            try
            {
                dir = androidInternalFilesDir();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{LogTag} can't read the internal files folder ({e.Message}); using {persistentDataPath}");
            }
            return string.IsNullOrEmpty(dir) ? persistentDataPath : dir;
        }

        // Context.getFilesDir() of the running activity, e.g. /data/user/0/com.eggspree.colors/files. Only called in an
        // Android player (ResolveBaseFolder checks); no #if here, as the file keeps a single development guard.
        static string AndroidInternalFilesDir()
        {
            using (AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity)
            using (AndroidJavaObject filesDir = activity.Call<AndroidJavaObject>("getFilesDir"))
                return filesDir.Call<string>("getAbsolutePath");
        }

        /// <summary>The whole state now, as JSON.</summary>
        public static string CaptureJson(string requestId)
        {
            return JsonUtility.ToJson(Capture(requestId), true);
        }

        public static ProbeState Capture(string requestId)
        {
            var state = new ProbeState
            {
                requestId = requestId ?? "",
                utc = DateTime.UtcNow.ToString("o"),
                frame = Time.frameCount,
                scene = SceneManager.GetActiveScene().name,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                game = CaptureGame(World.DefaultGameObjectInjectionWorld),
                audio = DevAudioRecorderSystem.Recent()
            };
            state.view = CaptureView(PresentationRegistry.ActiveGameRenderer, Camera.main, World.DefaultGameObjectInjectionWorld);
            state.tilt = CaptureTilt(PresentationRegistry.ActiveGameRenderer);

            var elements = new List<ProbeElement>();
            foreach (var doc in UnityEngine.Object.FindObjectsByType<UIDocument>())
            {
                var root = doc.rootVisualElement;
                if (root == null || root.panel == null)
                    continue;
                float panelWidth = root.panel.visualTree.layout.width;
                float scale = panelWidth > 0 ? Screen.width / panelWidth : 1f;
                CollectElements(root, scale, doc.gameObject.name, elements);
            }
            state.ui = elements.ToArray();
            return state;
        }

        /// <summary>The board and counters from the world's singletons; present is false if there is no game.</summary>
        public static ProbeGame CaptureGame(World world)
        {
            var game = new ProbeGame();
            if (world == null || !world.IsCreated)
                return game;
            var em = world.EntityManager;

            using var gridQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GridConfigComponent>());
            using var stateQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GameStateComponent>());
            using var scoreQuery = em.CreateEntityQuery(ComponentType.ReadOnly<ScoreComponent>());
            using var modeQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GameModeComponent>());
            using var blockQuery = em.CreateEntityQuery(ComponentType.ReadOnly<BlockComponent>());
            if (gridQuery.CalculateEntityCount() != 1 || stateQuery.CalculateEntityCount() != 1)
                return game;

            var grid = gridQuery.GetSingleton<GridConfigComponent>();
            var gameState = stateQuery.GetSingleton<GameStateComponent>();
            using var blocks = blockQuery.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            game.present = true;
            game.width = grid.Width;
            game.height = grid.Height;
            game.board = FormatBoard(grid.Width, grid.Height, blocks);
            game.blocks = blocks.Length;
            game.moves = gameState.MoveCount;
            game.gameOver = gameState.GameOver;
            game.waitingForInput = gameState.WaitingForInput;
            if (scoreQuery.CalculateEntityCount() == 1)
                game.score = scoreQuery.GetSingleton<ScoreComponent>().TotalScore;
            if (modeQuery.CalculateEntityCount() == 1)
                game.mode = modeQuery.GetSingleton<GameModeComponent>().Mode.ToString();

            using var rulesQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GameRulesComponent>());
            if (rulesQuery.CalculateEntityCount() == 1)
                CaptureSpawn(game, rulesQuery.GetSingleton<GameRulesComponent>().Rules, grid.Width, grid.Height, blocks);
            return game;
        }

        /// <summary>
        /// Fills the spawn colour fields (CC-035.5) from the rules and the board, with the same calls the colour
        /// policy makes. The weights are for the cell of the current next-colour indicator if the board has one, else
        /// the centre cell (<c>Width / 2 + Height / 2 * Width</c>, where a new game puts its first indicator), because
        /// only the Local need measure looks at the cell.
        /// </summary>
        public static void CaptureSpawn(ProbeGame game, in GameRules rules, int width, int height, NativeArray<BlockComponent> blocks)
        {
            if (width <= 0 || height <= 0)
                return;
            var board = new BoardState(width, height, Allocator.Temp);
            int cell = width / 2 + height / 2 * width;
            bool foundIndicator = false;
            foreach (var b in blocks)
            {
                if (!board.InBounds(b.GridPosition))
                    continue;
                board[b.GridPosition] = b.ToSimulationBlock();
                if (b.IsNextColorIndicator && !foundIndicator)
                {
                    cell = board.IndexOf(b.GridPosition);
                    foundIndicator = true;
                }
            }

            game.spawnPolicy = rules.SpawnColor.ToString();
            // Under Uniform the bias settings are empty, so show danger by the default measure to stay informative.
            var dangerSettings = rules.Bias.HasCurves ? rules.Bias.Settings.Danger : DangerSettings.Default;
            game.danger = BoardDanger.Percent(rules, board, dangerSettings);
            var weights = SpawnColorPolicies.Weights(rules, board, cell);
            game.spawnWeights = new ProbeWeights { primaryA = weights.x, primaryB = weights.y, primaryC = weights.z };
            board.Dispose();
        }

        /// <summary>The view of the board (CC-049); present is false without a renderer, a camera or a game.</summary>
        public static ProbeView CaptureView(GameRenderer renderer, Camera camera, World world)
        {
            var view = new ProbeView();
            if (renderer == null || camera == null || world == null || !world.IsCreated)
                return view;
            var em = world.EntityManager;
            using var gridQuery = em.CreateEntityQuery(ComponentType.ReadOnly<GridConfigComponent>());
            using var blockQuery = em.CreateEntityQuery(ComponentType.ReadOnly<BlockComponent>());
            if (gridQuery.CalculateEntityCount() != 1)
                return view;
            var grid = gridQuery.GetSingleton<GridConfigComponent>();
            using var blocks = blockQuery.ToComponentDataArray<BlockComponent>(Allocator.Temp);

            view.present = true;
            view.visuals = renderer.BlockVisualCount;
            view.animating = !renderer.VisualsIdle;
            var profile = GameManager.ActiveColorProfile;
            if (profile != null)
                view.gridColor = ColorUtility.ToHtmlStringRGB(profile.GridBackgroundColor);
            view.backgroundColor = ColorUtility.ToHtmlStringRGB(camera.backgroundColor);
            view.cells = ProjectCells(camera, grid.Width, grid.Height, renderer.CellCentre, CellTokens(grid.Width, grid.Height, blocks));
            view.cellPixels = CellPixels(camera, renderer.CellCentre(0, 0), renderer.cellSize);
            return view;
        }

        /// <summary>The camera's tilt and what the sensors say (CC-059.3); present is false without a gameplay renderer.</summary>
        public static ProbeTilt CaptureTilt(GameRenderer renderer)
        {
            var tilt = new ProbeTilt();
            if (renderer == null)
                return tilt;
            tilt.present = true;
            tilt.x = renderer.CameraTilt.x;
            tilt.y = renderer.CameraTilt.y;
            tilt.overrideActive = renderer.TiltOverride.HasValue;
            tilt.enabled = renderer.Style == null || renderer.Style.tiltEnabled;
            var controller = renderer.TiltController;
            if (controller.HasRest)
            {
                tilt.restX = controller.Rest.x;
                tilt.restY = controller.Rest.y;
            }
            var sensor = renderer.TiltSensor;
            if (sensor != null)
            {
                tilt.source = sensor.Source;
                if (sensor.Angles.HasValue)
                {
                    tilt.hasReading = true;
                    tilt.phoneX = sensor.Angles.Value.x;
                    tilt.phoneY = sensor.Angles.Value.y;
                }
                tilt.downX = sensor.Down.x;
                tilt.downY = sensor.Down.y;
                tilt.downZ = sensor.Down.z;
            }
            return tilt;
        }

        /// <summary>
        /// Applies a tilt request (CC-059.3): <c>tilt &lt;x&gt; &lt;y&gt;</c> holds the camera at that tilt in degrees
        /// (clamped to the style's limit), <c>tilt off</c> gives it back to the phone. Returns true when the text was a
        /// tilt request. Any other text is a plain request id.
        /// </summary>
        public static bool TryApplyTiltRequest(string request, GameRenderer renderer)
        {
            if (request == null)
                return false;
            string[] parts = request.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || !string.Equals(parts[0], "tilt", StringComparison.OrdinalIgnoreCase))
                return false;
            if (renderer == null)
                return true;
            if (parts.Length == 2 && string.Equals(parts[1], "off", StringComparison.OrdinalIgnoreCase))
            {
                renderer.TiltOverride = null;
            }
            else if (parts.Length == 3
                     && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)
                     && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y))
            {
                renderer.TiltOverride = new Vector2(x, y);
            }
            return true;
        }

        /// <summary>Each cell's centre projected through the camera, in pixels with a top-left origin, with its token.</summary>
        public static ProbeCell[] ProjectCells(Camera camera, int width, int height, Func<int, int, Vector3> centre, string[,] tokens)
        {
            var cells = new List<ProbeCell>(Math.Max(width * height, 0));
            for (int y = height - 1; y >= 0; y--)
                for (int x = 0; x < width; x++)
                {
                    Vector3 p = camera.WorldToScreenPoint(centre(x, y));
                    cells.Add(new ProbeCell
                    {
                        x = x,
                        y = y,
                        token = tokens[x, y] ?? ".",
                        sx = Mathf.RoundToInt(p.x),
                        sy = Mathf.RoundToInt(camera.pixelHeight - p.y)
                    });
                }
            return cells.ToArray();
        }

        /// <summary>How many screen pixels one cell's width covers.</summary>
        public static int CellPixels(Camera camera, Vector3 cellCentre, float cellSize)
        {
            Vector3 a = camera.WorldToScreenPoint(cellCentre);
            Vector3 b = camera.WorldToScreenPoint(cellCentre + Vector3.right * cellSize);
            return Mathf.RoundToInt(Mathf.Abs(b.x - a.x));
        }

        /// <summary>
        /// The board in test-plan notation (the same as the tests' BoardNotation): rows top first separated by "|",
        /// cells separated by spaces, "." empty, "i" the next-colour indicator, else colour and size letters ("Rs").
        /// A block outside the grid, or two in one cell, is shown as "!" so a broken board is visible, not hidden.
        /// </summary>
        public static string FormatBoard(int width, int height, NativeArray<BlockComponent> blocks)
        {
            if (width <= 0 || height <= 0)
                return "";
            var cells = CellTokens(width, height, blocks);

            var sb = new StringBuilder();
            for (int y = height - 1; y >= 0; y--)
            {
                if (y != height - 1) sb.Append('|');
                for (int x = 0; x < width; x++)
                {
                    if (x > 0) sb.Append(' ');
                    sb.Append(cells[x, y] ?? ".");
                }
            }
            return sb.ToString();
        }

        /// <summary>Each cell's token, null where it's empty: "!" for two blocks in one cell; blocks off the grid are skipped.</summary>
        public static string[,] CellTokens(int width, int height, NativeArray<BlockComponent> blocks)
        {
            var cells = new string[Math.Max(width, 0), Math.Max(height, 0)];
            foreach (var b in blocks)
            {
                int x = b.GridPosition.x, y = b.GridPosition.y;
                if (x < 0 || y < 0 || x >= width || y >= height)
                    continue;
                cells[x, y] = cells[x, y] == null ? CellToken(b) : "!";
            }
            return cells;
        }

        public static string CellToken(BlockComponent block)
        {
            // "i" for a wildcard indicator, "iR", "iY", "iB" for a decided one (CC-007), as in the test plan's notation.
            if (block.IsNextColorIndicator)
                return block.Color == BlockColor.All || block.Color == BlockColor.None ? "i" : "i" + ColorLetter(block.Color);
            return ColorLetter(block.Color) + SizeLetter(block.Size);
        }

        static string ColorLetter(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.PrimaryA: return "R";
                case BlockColor.PrimaryB: return "Y";
                case BlockColor.MixAB: return "O";
                case BlockColor.PrimaryC: return "B";
                case BlockColor.MixAC: return "P";
                case BlockColor.MixBC: return "G";
                case BlockColor.All: return "A";
                default: return "?";
            }
        }

        static string SizeLetter(BlockSize size)
        {
            switch (size)
            {
                case BlockSize.Small: return "s";
                case BlockSize.Medium: return "m";
                case BlockSize.Large: return "l";
                default: return "?";
            }
        }

        /// <summary>
        /// Every named element under <paramref name="root"/>, with rectangles scaled from panel units to screen pixels
        /// by <paramref name="scale"/>. Panel and screen coordinates both have a top-left origin.
        /// </summary>
        public static void CollectElements(VisualElement root, float scale, string document, List<ProbeElement> into)
        {
            root.Query<VisualElement>().ForEach(e =>
            {
                if (string.IsNullOrEmpty(e.name))
                    return;
                Rect r = e.worldBound;
                bool hasRect = !float.IsNaN(r.width) && !float.IsNaN(r.height) && r.width > 0 && r.height > 0;
                var item = new ProbeElement
                {
                    name = e.name,
                    type = e.GetType().Name,
                    document = document ?? "",
                    text = TextOf(e),
                    visible = hasRect && IsShown(e)
                };
                if (hasRect)
                {
                    item.x = Mathf.RoundToInt(r.x * scale);
                    item.y = Mathf.RoundToInt(r.y * scale);
                    item.width = Mathf.RoundToInt(r.width * scale);
                    item.height = Mathf.RoundToInt(r.height * scale);
                    item.cx = Mathf.RoundToInt(r.center.x * scale);
                    item.cy = Mathf.RoundToInt(r.center.y * scale);
                }
                into.Add(item);
            });
        }

        /// <summary>A text element's text (TextElement is an INotifyValueChanged&lt;string&gt;), or a field's value as text.</summary>
        public static string TextOf(VisualElement e)
        {
            switch (e)
            {
                case INotifyValueChanged<string> s: return s.value ?? "";
                case INotifyValueChanged<bool> b: return b.value ? "true" : "false";
                case INotifyValueChanged<int> i: return i.value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                case INotifyValueChanged<float> f: return f.value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                default: return "";
            }
        }

        /// <summary>Shown when it and every ancestor are displayed, visible and not fully transparent.</summary>
        static bool IsShown(VisualElement e)
        {
            for (var v = e; v != null; v = v.parent)
            {
                var style = v.resolvedStyle;
                if (style.display == DisplayStyle.None || style.visibility != Visibility.Visible || style.opacity <= 0f)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Answers a waiting request, if there is one: deletes the request and writes state.json (to a temporary file
        /// first, so a pull never sees half a file). Returns true when it wrote.
        /// </summary>
        public static bool AnswerRequest(string folder)
        {
            string request = Path.Combine(folder, RequestFileName);
            if (!File.Exists(request))
                return false;
            string requestId = File.ReadAllText(request).Trim();
            File.Delete(request);
            TryApplyTiltRequest(requestId, PresentationRegistry.ActiveGameRenderer);

            string json = CaptureJson(requestId);
            string target = Path.Combine(folder, StateFileName);
            string temporary = target + ".tmp";
            File.WriteAllText(temporary, json, new UTF8Encoding(false));
            if (File.Exists(target))
                File.Delete(target);
            File.Move(temporary, target);
            return true;
        }
    }

    /// <summary>
    /// Polls for probe requests in development players. Created once at start-up, kept across scenes. Never runs in
    /// the editor, so editor tests and play mode are unaffected.
    /// </summary>
    public class DevStateProbeRunner : MonoBehaviour
    {
        const float PollSeconds = 0.25f;
        float nextPoll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartInDevelopmentPlayer()
        {
            if (Application.isEditor)
                return;
            var go = new GameObject("CC-047 DevStateProbe") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<DevStateProbeRunner>();
            Debug.Log($"{DevStateProbe.LogTag} ready: write {Path.Combine(DevStateProbe.Folder, DevStateProbe.RequestFileName)}");
        }

        void Awake()
        {
            try
            {
                Directory.CreateDirectory(DevStateProbe.Folder);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{DevStateProbe.LogTag} can't create {DevStateProbe.Folder}: {e.Message}");
            }
        }

        void Update()
        {
            DevAudioRecorderSystem.EnsureInDefaultWorld();
            if (Time.unscaledTime < nextPoll)
                return;
            nextPoll = Time.unscaledTime + PollSeconds;
            try
            {
                if (DevStateProbe.AnswerRequest(DevStateProbe.Folder))
                    Debug.Log($"{DevStateProbe.LogTag} wrote {DevStateProbe.StateFileName}");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{DevStateProbe.LogTag} request failed: {e.Message}");
            }
        }
    }

    /// <summary>
    /// Keeps the last FMOD event paths the board raised, for the probe. It only reads AudioEventComponent, between
    /// BoardStepSystem (which creates the events) and AudioSystem (which plays and destroys them in the same frame).
    /// Never auto-created; the probe runner adds it to the default world in development players. Not Burst-compiled:
    /// it keeps a managed list, and it exists only in development builds.
    /// </summary>
    [DisableAutoCreation]
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BoardStepSystem))]
    [UpdateBefore(typeof(AudioSystem))]
    [NoAutoStaticsCleanup]
    public partial class DevAudioRecorderSystem : SystemBase
    {
        public const int Capacity = 20;
        static readonly Queue<string> recent = new Queue<string>();
        EntityQuery query;

        /// <summary>The last event paths, oldest first, each prefixed with the frame it was raised in ("123 event:/...").</summary>
        public static string[] Recent() => recent.ToArray();

        public static void Clear() => recent.Clear();

        /// <summary>Adds the recorder to the default world once; later calls do nothing.</summary>
        public static void EnsureInDefaultWorld()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || world.GetExistingSystemManaged<DevAudioRecorderSystem>() != null)
                return;
            var group = world.GetExistingSystemManaged<SimulationSystemGroup>();
            if (group == null)
                return;
            var system = world.CreateSystemManaged<DevAudioRecorderSystem>();
            group.AddSystemToUpdateList(system);
            group.SortSystems();
        }

        protected override void OnCreate()
        {
            query = GetEntityQuery(ComponentType.ReadOnly<AudioEventComponent>());
        }

        protected override void OnUpdate()
        {
            if (query.IsEmpty)
                return;
            using var events = query.ToComponentDataArray<AudioEventComponent>(Allocator.Temp);
            foreach (var e in events)
            {
                recent.Enqueue(UnityEngine.Time.frameCount + " " + e.EventPath.ToString());
                while (recent.Count > Capacity)
                    recent.Dequeue();
            }
        }
    }
}
#endif
