// DevStateProbe (CC-047.3, plan decision D4, ADR-007): a read-only state probe for agents driving a development
// build over adb.
//
// DEVELOPMENT BUILDS ONLY. Everything in this file is compiled only when DEVELOPMENT_BUILD or UNITY_EDITOR is defined,
// so a release build contains none of it (checked by ReleaseBuildProbeTests and tools/check-probe.ps1). In the editor
// the code exists for tests but never starts by itself.
//
// How an agent uses it (tools/device.ps1 state):
//   1. Write any text (a request id) to <persistentDataPath>/cc-probe/request, which on Android is
//      /storage/emulated/0/Android/data/<package>/files/cc-probe/request (writable by adb's shell user).
//   2. Within about a quarter of a second the probe deletes the request and writes cc-probe/state.json.
//   3. Pull state.json. Its requestId echoes the request text.
//
// state.json holds: the scene, the screen size, every named UI Toolkit element with its rectangle in screen pixels
// (top-left origin, as adb input uses), text or value and visibility, the board in test-plan notation with the score,
// move count and game-over flag, and the last FMOD event paths the board raised.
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

    public static class DevStateProbe
    {
        public const string FolderName = "cc-probe";
        public const string RequestFileName = "request";
        public const string StateFileName = "state.json";
        public const string LogTag = "CC-PROBE";

        public static string Folder => Path.Combine(Application.persistentDataPath, FolderName);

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
            return game;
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
            var cells = new string[width, height];
            foreach (var b in blocks)
            {
                int x = b.GridPosition.x, y = b.GridPosition.y;
                if (x < 0 || y < 0 || x >= width || y >= height)
                    continue;
                cells[x, y] = cells[x, y] == null ? CellToken(b) : "!";
            }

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

        public static string CellToken(BlockComponent block)
        {
            if (block.IsNextColorIndicator) return "i";
            return ColorLetter(block.Color) + SizeLetter(block.Size);
        }

        static string ColorLetter(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.Red: return "R";
                case BlockColor.Green: return "G";
                case BlockColor.Yellow: return "Y";
                case BlockColor.Blue: return "B";
                case BlockColor.Magenta: return "M";
                case BlockColor.Cyan: return "C";
                case BlockColor.White: return "W";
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
