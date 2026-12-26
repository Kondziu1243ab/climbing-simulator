using System.IO;
using System.Threading.Tasks;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Climbs in Play Mode with a virtual pad, through the same input code as a real one. Records it to Recordings and measures how far elbows
/// and knees jump between two pictures. Start it with play.sh, it cleans up afterwards.
/// Run: the wall of the open scene, with parts of it on the film. Mistakes: the same wall with a player who goes wrong.
/// Lab: the boards of one group of holds, all of them on the film. Trial: the wall for fatigue, without a rest and with it.
/// Sprint: the fast test wall by its bend, then only the fork by its jumps.
/// Puzzles: short scenes without any explanation, to find out whether a person understands the signals.
/// Falls: ten falls. The reason that the game gives comes a moment later, so that a person can first think of an own one.
/// Technique: one wall climbed well, like a spider, and like a spider that straightens its legs half way up.
/// Jumps: single jumps, then the start of the wall for fatigue without shortcuts and with them. Shortcuts: the open wall with jumps, as a run.
/// </summary>
public static class RecordRun
{
    const int Width = 1280, Height = 720, FramesPerSecond = 30;
    // Seconds of the run that go to the film. All of it would take minutes to watch.
    static readonly (float From, float To)[] Highlights = { (0f, 12f), (44f, 60f), (110f, 999f) }, Beginning = { (0f, 40f) };

    // Seconds at which a row of the sheet with pictures starts, and how far apart the pictures are.
    static readonly float[] SheetRows = { 3f, 17f, 105f };
    const float SheetStep = 0.45f;
    // The group of holds that is worked on now. Every board gives a row of pictures, each taken after one of these moves (see HoldLab.Build).
    // The boards with both hands on one hold show mostly that. One picture is also saved alone, for the card of the hold.
    const HoldGroup Group = HoldGroup.Pinches;
    static readonly int[] OneHand = { 2, 5, 7, 9, 11, 17, 19, 22 }, TwoHands = { 2, 9, 19, 21, 22, 23, 25, 27 };
    const int OneHandPhoto = 7, TwoHandsPhoto = 23;
    const int SheetColumns = 8, SheetWidth = 480;
    /// <summary>Where the energy bars start, right of the names of the limbs. In halves of the picture height.</summary>
    const float BarLeft = 0.45f;

    // The hand of the first person. The dead zone comes from the input system.
    static readonly PlayerStyle Steady = PlayerStyle.People[0].With(style => style.DeadZone = false);
    static readonly PlayerStyle Clumsy = PlayerStyle.PeopleWithMistakes[0].With(style => style.DeadZone = false);

    static readonly PlayerStyle Jumper = Steady.With(style => style.Jumps = JumpHabit.Wisely);

    static Gamepad pad;
    static SpeedRun run;
    static Climber climber;
    static RenderTexture picture;
    static Texture2D pixels, sheet;
    static MediaEncoder film;
    static SkeletonPose last;
    static int frames, filmed, jumps, taken, sheetRows;
    static float begin;
    static (float From, float To)[] parts;
    static float worst, trembling, boardBegin;
    static float[] pictures;
    static int[] shots;
    static bool wanted, alone, hidden;
    static int photoMove;
    static string photo, snapshot;
    static Camera side;
    static Transform[] bars;
    static bool stopWhenLost;
    /// <summary>The other films show a wall or a fall to its end, without the rope.</summary>
    static bool rope;

    static ClimberSimulation Sim => climber.Simulation;
    static bool Lost => Sim.Phase == ClimberPhase.Falling;
    static bool Running => run == null || run.Run.State == RunState.Running;
    static float Clock => run == null ? Time.time - boardBegin : run.Run.Seconds;

    public static Task<string> Run() => Wall(Steady, Highlights);

    public static Task<string> Mistakes() => Wall(Clumsy, Beginning);

    public static Task<string> Shortcuts() => Wall(Jumper, Beginning);

    public static async Task<string> Sprint()
    {
        run = Object.FindAnyObjectByType<SpeedRun>();
        shots = null;
        BoardLayout wall = SprintWall.Layout;
        if (run == null || run.Climber.Board.name != wall.Name) return "STOP: otwórz scenę Sprint i wejdź w Play Mode";
        climber = run.Climber;
        // When the bold way is in the fork: from just before its second jump to a while after the third one.
        float from = 0f, to = 0f, clock = 0f;
        VirtualPlayer.Climb(new BoardLayout("", "", 0f, wall.Holds, wall.Bold.Moves), Steady, watch: sim =>
        {
            clock += 0.01f;
            if (sim.JumpCount == 1) from = clock;
            if (sim.JumpCount == 2) to = clock;
        });
        var fork = (From: from - 3f, To: to + 5f);
        float[] Times(float first, float last) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, SheetColumns),
            column => Mathf.Lerp(first, last, column / (SheetColumns - 1f))));
        float[] whole = Times(3f, 78f), jumping = Times(fork.From, fork.To - 0.5f);
        pictures = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(whole, jumping));
        TextMesh label = Label();
        label.transform.localPosition += new Vector3(0f, -1.5f * label.transform.localPosition.y, 0f);     // under the clock and the best time
        var hud = GameObject.Find("Hud").GetComponent<Canvas>();
        try
        {
            return await Record("sprint", 2, async () =>
            {
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = Camera.main;
                hud.planeDistance = 0.1f;
                string all = "";
                foreach ((string title, BoardLayout way, (float From, float To) seconds, int first) in new[] { ("Droga łukiem", wall, (0f, 999f), 0), ("Rozwidlenie skokami", wall.Bold, fork, SheetColumns) })
                {
                    label.text = title;
                    parts = new[] { seconds };
                    taken = pictures.Length;    // none until the new run starts its clock
                    begin = Time.realtimeSinceStartup;
                    await StartRun();
                    taken = first;
                    last = null;
                    string result = await Climb(way, Steady);
                    all += $"{title}: {run.Run.State} {ClimbingSim.Core.Run.Format(run.Run.Seconds)}, skoki {Sim.JumpCount}, {result}; ";
                }
                return all;
            });
        }
        finally { hud.renderMode = RenderMode.ScreenSpaceOverlay; }
    }

    /// <summary>A whole run on the trial wall with somebody who falls and climbs on: the clock and the texts of the main mode.</summary>
    public static Task<string> Rescue() => Falling(7, "rescue");
    /// <summary>The same with somebody whose tired hand lets go: does the pulsing forearm warn of it (concern C15)?</summary>
    public static Task<string> TiredHand() => Falling(2, "tired-hand");

    static async Task<string> Falling(int who, string name)
    {
        run = Object.FindAnyObjectByType<SpeedRun>();
        shots = null;
        if (run == null || run.Climber.Board.name != TrialWall.Layout.Name) return "STOP: otwórz scenę TrialWall i wejdź w Play Mode";
        climber = run.Climber;
        PlayerStyle player = PlayerStyle.PeopleWithMistakes[who].With(style => { style.DeadZone = false; style.Falls = 6; });
        var falls = new System.Collections.Generic.List<float>();
        float clock = 0f;
        VirtualPlayer.Climb(TrialWall.Layout, player, new ClimberTuning(), watch: sim =>
        {
            clock += 0.01f;
            if (sim.FallCount > falls.Count) falls.Add(clock);
        });
        // The pad and the frames of the game change the time a little, so the first pictures come a while before a fall.
        pictures = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(System.Linq.Enumerable.Take(falls, 3),
            fall => System.Linq.Enumerable.Range(0, SheetColumns), (fall, column) => fall - 1.5f + 0.5f * column));
        parts = new[] { (0f, 999f) };
        rope = true;
        var hud = GameObject.Find("Hud").GetComponent<Canvas>();
        try
        {
            string result = await Record(name, Mathf.Max(1, pictures.Length / SheetColumns), async () =>
            {
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = Camera.main;
                hud.planeDistance = 0.1f;
                await StartRun();
                _ = PhotoOfTheFall(name);
                string climbed = await Climb(TrialWall.Layout, player);
                return $"upadki {Sim.FallCount} (bez sceny {falls.Count}), {climbed}";
            });
            return $"{run.Run.State} {ClimbingSim.Core.Run.Format(run.Run.Seconds)}, {result}";
        }
        finally { hud.renderMode = RenderMode.ScreenSpaceOverlay; }
    }

    /// <summary>The whole picture with its texts, a second after the first fall.</summary>
    static async Task PhotoOfTheFall(string name)
    {
        while (!Lost && Running) await Task.Yield();
        for (float fell = Clock; Clock < fell + 1f && Running;) await Task.Yield();
        snapshot = $"Recordings/{name}.jpg";
    }

    static async Task<string> Wall(PlayerStyle player, (float From, float To)[] film)
    {
        parts = film;
        run = Object.FindAnyObjectByType<SpeedRun>();
        shots = null;
        if (run == null) return "STOP: otwórz scenę ściany i wejdź w Play Mode";
        var hud = GameObject.Find("Hud").GetComponent<Canvas>();
        pictures = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(SheetRows,
            begin => System.Linq.Enumerable.Range(0, SheetColumns), (begin, column) => begin + column * SheetStep));
        try
        {
            string result = await Record("run", SheetRows.Length, async () =>
            {
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = Camera.main;
                hud.planeDistance = 0.1f;
                await StartRun();
                return await Climb(Walls.Get(climber.Board.name), player);
            });
            return $"{run.Run.State} {ClimbingSim.Core.Run.Format(run.Run.Seconds)}, {result}";
        }
        finally { hud.renderMode = RenderMode.ScreenSpaceOverlay; }
    }

    public static async Task<string> Lab()
    {
        run = null;
        HoldUse[] uses = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(HoldLab.Uses, use => use.Group == Group));
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        TextMesh label = Label();
        side = SideCamera();
        return await Record("lab", uses.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < uses.Length; i++)
            {
                label.text = uses[i].Title;
                climber.SelectBoard(System.Linq.Enumerable.ToList(HoldLab.Boards).FindIndex(board => board.Name == uses[i].Board));
                last = null;
                boardBegin = Time.time;
                taken = i * SheetColumns;
                bool shared = uses[i].Spec.Data.TwoHands && uses[i].IsType;
                shots = shared ? TwoHands : OneHand;
                photoMove = shared ? TwoHandsPhoto : OneHandPhoto;
                photo = $"Recordings/{uses[i].Name}.jpg";
                for (int k = 0; k < FramesPerSecond; k++) await Frame();
                all += $"{uses[i].Title}: {await Climb(HoldLab.Boards[climber.BoardIndex], Steady)}, {Clock:F0} s; ";
            }
            return all;
        });
    }

    public static async Task<string> Trial()
    {
        run = Object.FindAnyObjectByType<SpeedRun>();
        shots = null;
        if (run == null || run.Climber.Board.name != TrialWall.Layout.Name) return "STOP: otwórz scenę TrialWall i wejdź w Play Mode";
        climber = run.Climber;
        parts = new[] { (0f, 999f) };
        pictures = new[] { 4f, 7f, 10f, 13f, 16f, 19f, 22f, 25f, 12f, 18f, 21f, 24f, 28f, 32f, 36f, 40f };
        TextMesh label = Label();
        bars = EnergyBars();
        PlayerStyle player = Steady.With(style => style.AirTime = 0.6f);
        BoardLayout wall = TrialWall.Layout;
        var hurried = new BoardLayout(wall.Name, wall.Title, 0f, wall.Holds, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(wall.Moves, move => move.RestSeconds == 0f)),
            width: wall.Width, finish: wall.Finish);
        return await Record("trial", 2, async () =>
        {
            stopWhenLost = true;
            string all = "";
            foreach ((string title, BoardLayout moves, int first) in new[] { ("Bez odpoczynku", hurried, 0), ("Odpoczynek na klamach", wall, SheetColumns) })
            {
                label.text = title;
                label.color = Color.white;
                taken = pictures.Length;    // none until the new run starts its clock
                begin = Time.realtimeSinceStartup;
                await StartRun();
                taken = first;
                last = null;
                string result = await Climb(moves, player);
                if (Lost)
                {
                    label.text = FallText.Describe(Sim.Fall.Value);
                    label.color = new Color(1f, 0.35f, 0.25f);
                    snapshot = "Recordings/trial-koniec-sil.jpg";
                    for (int i = 0; i < 2 * FramesPerSecond; i++) await Frame();
                }
                all += $"{title}: {(Lost ? "upadek, " + Sim.Fall : run.Run.State.ToString())} po {Clock:F1} s, {result}; ";
            }
            stopWhenLost = false;
            return all;
        });
    }

    /// <summary>What happens before the film, what the film shows, and what the player presses in it. The answers are in plan 3.2.</summary>
    struct Puzzle
    {
        public HoldKind Hand, Foot;
        public Limb Lifted;
        /// <summary>Seconds on one hand before the film, then on both hands.</summary>
        public float Before, Settle;
        /// <summary>Seconds of the film: with both hands, on one hand, with both hands again. Below zero: until the climber is going to fall.</summary>
        public float Calm, Lift, After;
    }

    static readonly Puzzle[] Scenes =
    {
        new Puzzle { Hand = HoldKind.Sloper, Foot = HoldKind.Foothold, Lifted = Limb.LeftHand, Before = 9f, Settle = 1.5f, Calm = 5f },
        new Puzzle { Hand = HoldKind.SloperEasy, Foot = HoldKind.Smear, Lifted = Limb.RightHand, Settle = 1f, Calm = 1f, Lift = 0.6f, After = 4f },
        new Puzzle { Hand = HoldKind.Jug, Foot = HoldKind.Foothold, Lifted = Limb.LeftHand, Settle = 1f, Calm = 1f, Lift = 4f, After = 1f },
        new Puzzle { Hand = HoldKind.Sloper, Foot = HoldKind.Foothold, Lifted = Limb.RightHand, Before = 6.5f, Settle = 0.5f, Calm = 1.5f, Lift = 1f, After = 4.5f },
        new Puzzle { Hand = HoldKind.Jug, Foot = HoldKind.Smear, Lifted = Limb.LeftHand, Settle = 1f, Calm = 1f, Lift = -1f }
    };

    public static async Task<string> Puzzles()
    {
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        var boards = new Board[Scenes.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(Station(Scenes[i].Hand, Scenes[i].Foot), -20f - 6f * i);
        UseBoards(boards);
        TextMesh label = Label();
        shots = new int[0];
        return await Record("puzzles", Scenes.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < Scenes.Length; i++)
            {
                Puzzle scene = Scenes[i];
                label.text = $"Scena {i + 1}";
                climber.SelectBoard(i);
                last = null;
                hidden = true;
                await Wait(1f);
                await Wait(scene.Before, scene.Lifted);
                await Wait(scene.Settle);
                hidden = false;
                boardBegin = Time.time;
                taken = i * SheetColumns;
                float length = scene.Calm + Mathf.Abs(scene.Lift < 0f ? 6f : scene.Lift) + scene.After, next = 0f;
                string signals = "";
                async Task Show(float seconds, Limb? limb = null)
                {
                    float end = Time.time + seconds;
                    while (seconds < 0f ? !Lost : Time.time < end)
                    {
                        Send(limb, Vector2.zero);
                        wanted = Clock >= next && taken < (i + 1) * SheetColumns;
                        if (wanted)
                        {
                            ClimberFeedback f = climber.Feedback;
                            signals += $"\n  {Clock:F1} s: drży {f.Tremble(Limb.LeftHand):F1}/{f.Tremble(Limb.RightHand):F1}, zmęczona {f.Tired(Limb.LeftHand):F1}/{f.Tired(Limb.RightHand):F1}, traci {f.Losing:F1}";
                            next += length / SheetColumns;
                        }
                        await Frame();
                    }
                }
                await Show(scene.Calm);
                if (scene.Lift != 0f) await Show(scene.Lift, scene.Lifted);
                if (scene.After > 0f) await Show(scene.After);
                Send(null, Vector2.zero);
                all += $"Scena {i + 1}{(Lost ? " (upadek)" : "")}:{signals}\n";
            }
            return all;
        });
    }

    static async Task Wait(float seconds, Limb? limb = null)
    {
        for (float end = Time.time + seconds; Time.time < end;)
        {
            Send(limb, Vector2.zero);
            await Frame();
        }
    }

    /// <summary>One fall: where, how tired before the film, and what the player does then. The reason is not written here, the game has to find it.</summary>
    struct Tumble
    {
        public BoardLayout Where;
        /// <summary>Held up before and in the film. Before: seconds on one hand that nobody sees.</summary>
        public Limb? Lifted;
        public float Before;
        public Vector2 Stick;
        /// <summary>Seconds of one press, when the hands change all the time and nobody waits until the last one holds.</summary>
        public float Changing;
        /// <summary>Climbs the moves of the board instead.</summary>
        public bool Climbs;
    }

    static BoardLayout Steeper(string name, float overhang)
    {
        BoardLayout board = BoardLayouts.Get(name);
        return new BoardLayout(board.Name, "", overhang, board.Holds, board.Moves, width: board.Width);
    }

    static readonly Tumble[] Tumbles =
    {
        new Tumble { Where = Station(HoldKind.Edge, HoldKind.Smear), Lifted = Limb.LeftHand },
        new Tumble { Where = Station(HoldKind.Sloper, HoldKind.Foothold), Lifted = Limb.RightHand, Before = 9f },
        new Tumble { Where = Station(HoldKind.Edge, HoldKind.Foothold, 15f, 180f), Lifted = Limb.RightHand },
        new Tumble { Where = BoardLayouts.Get("P10"), Stick = Vector2.right },
        new Tumble { Where = Station(HoldKind.Jug, HoldKind.Smear), Lifted = Limb.LeftHand },
        new Tumble { Where = Station(HoldKind.SmallEdge, HoldKind.Foothold, 30f), Lifted = Limb.LeftHand },
        new Tumble { Where = Station(HoldKind.Jug, HoldKind.Smear), Changing = 0.2f },
        new Tumble { Where = Station(HoldKind.Pocket2, HoldKind.Smear) },
        new Tumble { Where = Steeper("P5", 15f), Climbs = true },
        new Tumble { Where = BoardLayouts.Get("P10"), Lifted = Limb.LeftHand }
    };

    public static async Task<string> Falls()
    {
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        var boards = new Board[Tumbles.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(Tumbles[i].Where, -20f - 6f * i);
        UseBoards(boards);
        TextMesh label = Label();
        shots = new int[0];
        return await Record("falls", Tumbles.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < Tumbles.Length; i++)
            {
                Tumble scene = Tumbles[i];
                label.text = $"Upadek {i + 1}";
                label.color = Color.white;
                climber.SelectBoard(i);
                last = null;
                hidden = true;
                await Wait(0.3f);
                await Wait(scene.Before, scene.Lifted);
                await Wait(scene.Before > 0f ? 0.7f : 0f);
                hidden = false;
                await Wait(0.7f);
                boardBegin = Time.time;
                taken = i * SheetColumns;
                float slipped = 0f, next = 0f;
                var player = new VirtualPlayer(scene.Where.Data(), scene.Where.Moves, Steady);
                while (!Lost && Clock < 9f)
                {
                    ClimberInput input = scene.Climbs ? player.Input(Sim) : new ClimberInput { Selected = scene.Lifted, Move = scene.Stick };
                    if (scene.Changing > 0f) input.Selected = (Limb)((int)(Clock / scene.Changing) % 2);
                    Send(input.Selected, input.Move);
                    // Four pictures of the way to the fall, then the slip and the fall.
                    wanted = Clock >= next && taken < i * SheetColumns + 4;
                    if (wanted) next += 0.35f;
                    if (Sim.SlipCount > 0 && slipped == 0f)
                    {
                        slipped = Clock;
                        taken = i * SheetColumns + 4;
                        wanted = true;
                    }
                    await Frame();
                    if (scene.Climbs) player.Look(Sim, Time.deltaTime);
                }
                float fell = Clock;
                taken = i * SheetColumns + 5;
                all += $"\n  {i + 1}: {(slipped > 0f ? $"puszcza po {slipped:F1} s, " : "")}upadek po {fell:F1} s. {(Lost ? FallText.Describe(Sim.Fall.Value) : "NIE SPADA")}";
                Send(null, Vector2.zero);
                wanted = true;
                for (int k = 0; k < 1.5f * FramesPerSecond; k++)
                {
                    if (k == FramesPerSecond / 5) wanted = true;
                    await Frame();
                }
                if (Lost) label.text = $"Upadek {i + 1}. {FallText.Describe(Sim.Fall.Value)}";
                label.color = new Color(1f, 0.8f, 0.3f);
                wanted = true;
                for (int k = 0; k < 2.7f * FramesPerSecond; k++) await Frame();
            }
            return all;
        });
    }

    /// <summary>One way off the wall, for the look of the falling body.</summary>
    struct Drop
    {
        public string Title;
        public BoardLayout Where;
        public Limb? Lifted;
        public Vector2 Stick;
        public float Energy;
        /// <summary>Climbs the moves of the board until it falls.</summary>
        public PlayerStyle Climbs;
    }

    static readonly PlayerStyle Impatient = Steady.With(style => style.Limit = 1.5f);

    // Below Impatient: the fields of a class get their values in the order of the text.
    static readonly Drop[] Drops =
    {
        new Drop { Title = "Pion, ręka za ręką", Where = Station(HoldKind.Jug, HoldKind.Smear), Lifted = Limb.LeftHand },
        new Drop { Title = "Przewieszenie 45° (P6)", Where = BoardLayouts.Get("P6"), Lifted = Limb.RightHand, Energy = 0.05f },
        new Drop { Title = "Za krótki skok", Where = BoardLayouts.Get("P12d"), Climbs = Impatient },
        new Drop { Title = "Noga nad głową puszcza", Where = Station(HoldKind.SmallEdge, HoldKind.Foothold, 30f), Lifted = Limb.LeftHand },
        new Drop { Title = "Wychylenie w bok", Where = BoardLayouts.Get("P10"), Stick = Vector2.right }
    };

    /// <summary>Every fall two times: at normal speed from behind, then slowly from the side.</summary>
    public static async Task<string> Bodies()
    {
        const float slow = 0.25f;
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        var boards = new Board[Drops.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(Drops[i].Where, -20f - 6f * i, 3f);
        UseBoards(boards);
        TextMesh label = Label();
        shots = new int[0];
        side = SideCamera();
        side.rect = new Rect(0f, 0f, 1f, 1f);
        across = true;
        return await Record("bodies", 2 * Drops.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < 2 * Drops.Length; i++)
            {
                Drop scene = Drops[i / 2];
                bool slowly = i % 2 == 1;
                side.enabled = slowly;
                label.transform.SetParent(slowly ? side.transform : Camera.main.transform, false);
                label.text = $"{scene.Title}{(slowly ? ", z boku, 4 razy wolniej" : "")}";
                climber.SelectBoard(i / 2);
                last = null;
                hidden = true;
                await Wait(0.5f);
                for (int limb = 0; limb < 4 && scene.Energy > 0f; limb++) Sim.SetEnergy((Limb)limb, scene.Energy);
                boardBegin = Time.time;
                taken = i * SheetColumns;
                var player = scene.Climbs != null ? new VirtualPlayer(scene.Where.Data(), scene.Where.Moves, scene.Climbs) : null;
                hidden = slowly;
                while (!Lost && Clock < 9f)
                {
                    ClimberInput input = player?.Input(Sim) ?? new ClimberInput { Selected = scene.Lifted, Move = scene.Stick };
                    Send(input.Selected, input.Move, input.Jump);
                    // Slow from the moment that a limb slips.
                    if (slowly && (Sim.SlipCount > 0 || Sim.JumpPhase == JumpPhase.Flight)) { Time.timeScale = slow; hidden = false; }
                    await Frame();
                    player?.Look(Sim, Time.deltaTime);
                }
                hidden = false;
                Send(null, Vector2.zero);
                float fell = Clock, next = 0f, lowest = 9f;
                if (slowly) Time.timeScale = slow;
                while (Clock - fell < (slowly ? 1.3f : 2.2f))
                {
                    wanted = Clock - fell >= next && taken < (i + 1) * SheetColumns;
                    if (wanted) next += 0.15f;
                    await Frame();
                    lowest = Mathf.Min(lowest, climber.Board.ToWorld(climber.SmoothPose.Hips).y);
                }
                Time.timeScale = 1f;
                all += $"\n  {scene.Title}: spada po {fell:F1} s, biodra najniżej {lowest:F1} m nad ziemią";
            }
            across = false;
            return all;
        });
    }

    /// <summary>A climb that falls several times, seen from one side.</summary>
    struct Catch
    {
        public string Title;
        public BoardLayout Where;
        /// <summary>Climbs this many moves before the first fall and between the falls, or gets tired and lifts a hand.</summary>
        public int Moves;
        public PlayerStyle Climbs;
        public int Falls;
        public bool FromTheSide;
        public float Speed;
    }

    static readonly Catch[] Catches =
    {
        new Catch { Title = "Upadek w połowie ściany", Where = WithoutButton(TrialWall.Layout), Climbs = Steady, Moves = 26, Falls = 1, Speed = 1f },
        new Catch { Title = "To samo z boku, 2 razy wolniej", Where = WithoutButton(TrialWall.Layout), Climbs = Steady, Moves = 26, Falls = 1, FromTheSide = true, Speed = 0.5f },
        new Catch { Title = "Trzy upadki pod rząd, przewieszenie 45° (P6)", Where = BoardLayouts.Get("P6"), Falls = 3, Speed = 1f },
        new Catch { Title = "P6 z boku", Where = BoardLayouts.Get("P6"), Falls = 1, FromTheSide = true, Speed = 0.5f },
        new Catch { Title = "Za krótki skok", Where = BoardLayouts.Get("P12d"), Climbs = Impatient, Moves = 99, Falls = 1, Speed = 1f },
        new Catch { Title = "Za krótki skok z boku", Where = BoardLayouts.Get("P12d"), Climbs = Impatient, Moves = 99, Falls = 1, FromTheSide = true, Speed = 0.5f }
    };

    /// <summary>The rope and the way back to the wall. Measures what the player waits for and how the picture moves.</summary>
    public static async Task<string> Ropes()
    {
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        climber.Tuning.rope = true;
        var boards = new Board[Catches.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(Catches[i].Where, -20f - 6f * i, Catches[i].Where.Overhang > 0f ? 1f : 0f);
        UseBoards(boards);
        TextMesh label = Label();
        shots = new int[0];
        side = SideCamera();
        side.rect = new Rect(0f, 0f, 1f, 1f);
        across = true;
        rope = true;
        Keyboard keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        return await Record("ropes", Catches.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < Catches.Length; i++)
            {
                Catch scene = Catches[i];
                side.enabled = scene.FromTheSide;
                label.transform.SetParent(scene.FromTheSide ? side.transform : Camera.main.transform, false);
                label.text = scene.Title;
                climber.SelectBoard(i);
                last = null;
                hidden = true;
                await Wait(0.7f);
                boardBegin = Time.time;
                taken = i * SheetColumns;
                var player = scene.Climbs != null ? new VirtualPlayer(scene.Where.Data(), scene.Where.Moves, scene.Climbs.With(style => style.Falls = 9)) : null;
                for (int fall = 0; fall < scene.Falls; fall++)
                {
                    int falls = Sim.FallCount;
                    float give = Clock + 40f;
                    if (player == null)
                        for (int limb = 0; limb < 4; limb++) Sim.SetEnergy((Limb)limb, 0.05f);
                    while (Sim.FallCount == falls && Clock < give)
                    {
                        // The long way up is not worth watching.
                        hidden = scene.FromTheSide || player != null && player.Index < scene.Moves - 3 && scene.Moves < 99;
                        Time.timeScale = hidden && scene.Moves < 99 ? 2f : scene.Speed;
                        ClimberInput input = player?.Input(Sim) ?? new ClimberInput { Selected = Limb.RightHand };
                        Send(input.Selected, input.Move, input.Jump);
                        if (player != null && player.Index >= scene.Moves) InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.Backspace));
                        await Frame();
                        player?.Look(Sim, Time.deltaTime);
                    }
                    InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                    Send(null, Vector2.zero);
                    hidden = false;
                    Time.timeScale = scene.Speed;
                    string why = FallText.Describe(Sim.Fall.Value);
                    // Two pictures of the fall, the rest of the way back.
                    float begins = Clock, next = 0.4f, from = climber.Board.ToWorld(climber.SmoothPose.Hips).y, pull = 0f, lowest = 99f, quickest = 0f, inWall = 9f, hip = 0f;
                    var before = new SkeletonPose();
                    while (Sim.Phase != ClimberPhase.Holding)
                    {
                        wanted = Clock - begins >= next && taken < (i + 1) * SheetColumns;
                        if (wanted) next += next < 1f ? 0.8f : 0.2f;
                        bool returns = Sim.Phase == ClimberPhase.Returning;
                        before.CopyFrom(climber.SmoothPose);
                        await Frame();
                        SkeletonPose now = climber.SmoothPose;
                        pull = Mathf.Max(pull, climber.RopePull);
                        lowest = Mathf.Min(lowest, climber.Board.ToWorld(now.Hips).y);
                        Quaternion turned = Quaternion.Inverse(Quaternion.LookRotation(-now.Facing, now.Neck - now.Hips));
                        for (int k = 0; k < 4; k++)
                        {
                            inWall = Mathf.Min(inWall, now.Tip[k].z, Mathf.Min(now.Middle[k].z, now.End[k].z));
                            if (returns) quickest = Mathf.Max(quickest, Vector3.Distance(before.Tip[k], now.Tip[k]) / Time.deltaTime);
                            if (k > 1) hip = Mathf.Max(hip, BodyModel.OverHipRange(turned * (now.Middle[k] - now.Root[k]), k == 2 ? -1f : 1f));
                        }
                    }
                    all += $"\n  {scene.Title}, {fall + 1}: {why} Bez sterowania {Clock - begins:F2} s, lina {pull:F1} BW, najniżej {from - lowest:F2} m, wraca {from - climber.Board.ToWorld(climber.SmoothPose.Hips).y:F2} m niżej, " +
                        $"najszybsza dłoń lub stopa {quickest:F1} m/s, najbliżej ściany {inWall * 100f:F0} cm, udo poza zakresem {hip:F0} st";
                }
                // The climb goes on.
                float end = Clock + 2.5f;
                while (Clock < end)
                {
                    ClimberInput input = player?.Input(Sim) ?? default;
                    Send(input.Selected, input.Move, input.Jump);
                    await Frame();
                    player?.Look(Sim, Time.deltaTime);
                }
                Send(null, Vector2.zero);
                Time.timeScale = 1f;
            }
            across = false;
            return all;
        });
    }

    /// <summary>One jump, or a climb with a clock when there is no text about it.</summary>
    struct Leap
    {
        public string Title, Afterwards;
        public BoardLayout Where;
        public PlayerStyle Player;
        /// <summary>Energy of all limbs at the start. 0: rested.</summary>
        public float Energy;
        public float Seconds;
    }

    static BoardLayout Gap(HoldKind hand, float rise) => new BoardLayout("Gap", "", 0f, new[]
    {
        new HoldPlacement(HoldKind.Jug, -0.25f, 1.5f), new HoldPlacement(HoldKind.Jug, 0.25f, 1.5f),
        new HoldPlacement(HoldKind.Foothold, -0.2f, 0.1f), new HoldPlacement(HoldKind.Foothold, 0.2f, 0.1f),
        new HoldPlacement(hand, -0.25f, 1.5f + rise), new HoldPlacement(hand, 0.25f, 1.5f + rise),
        new HoldPlacement(HoldKind.Foothold, -0.2f, 0.3f + rise), new HoldPlacement(HoldKind.Foothold, 0.2f, 0.3f + rise)
    }, new[] { ClimbMove.Jump(4, 5), new ClimbMove(Limb.LeftFoot, 6), new ClimbMove(Limb.RightFoot, 7) }, width: 3f);

    /// <summary>Nobody watches the clock here, so the climb ends with the last hold.</summary>
    static BoardLayout WithoutButton(BoardLayout wall) => new BoardLayout(wall.Name, "", 0f, wall.Holds,
        System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(wall.Moves, move => !move.Touched.HasValue)), width: wall.Width);

    static readonly Leap[] Leaps =
    {
        new Leap { Title = "Skok 1", Where = BoardLayouts.Get("P12"), Player = Steady, Seconds = 7f, Afterwards = "0,9 m z klam na klamy, wypoczęty. Zielony: pewny" },
        new Leap { Title = "Skok 2", Where = Gap(HoldKind.Jug, 1.05f), Player = Steady, Seconds = 6f, Afterwards = "1,05 m. Żółty: na styk" },
        new Leap { Title = "Skok 3", Where = BoardLayouts.Get("P12d"), Player = Impatient, Seconds = 5f, Afterwards = "1,3 m. Czerwony: za daleko" },
        new Leap { Title = "Skok 4", Where = BoardLayouts.Get("P13"), Player = Steady, Seconds = 7f, Afterwards = "0,6 m w bok i 0,5 m w górę" },
        new Leap { Title = "Skok 5", Where = Gap(HoldKind.Edge, 0.8f), Player = Steady, Seconds = 6f, Afterwards = "0,8 m na krawądki, wypoczęty" },
        new Leap { Title = "Skok 6", Where = Gap(HoldKind.Edge, 0.8f), Player = Steady, Energy = 0.6f, Seconds = 6f, Afterwards = "Ten sam skok, ale zmęczony (siły 60%)" },
        new Leap { Title = "Bez skoków", Where = WithoutButton(TrialWall.Layout), Player = Steady, Seconds = 40f },
        new Leap { Title = "Ze skrótami", Where = WithoutButton(TrialWall.Layout), Player = Jumper, Seconds = 40f }
    };

    public static async Task<string> Jumps()
    {
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        var boards = new Board[Leaps.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(Leaps[i].Where, -20f - 6f * i);
        UseBoards(boards);
        TextMesh label = Label();
        shots = new int[0];
        return await Record("jumps", Leaps.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < Leaps.Length; i++)
            {
                Leap scene = Leaps[i];
                bool race = scene.Afterwards == null;
                label.text = scene.Title;
                label.color = Color.white;
                climber.SelectBoard(i);
                last = null;
                hidden = true;
                await Wait(1f);
                for (int limb = 0; limb < 4 && scene.Energy > 0f; limb++) Sim.SetEnergy((Limb)limb, scene.Energy);
                hidden = false;
                boardBegin = Time.time;
                taken = i * SheetColumns;
                float next = 0f, release = -1f;
                var player = new VirtualPlayer(scene.Where.Data(), scene.Where.Moves, scene.Player);
                JumpPhase before = JumpPhase.None;
                string chance = "";
                while (Clock < scene.Seconds && !(race && player.Done))
                {
                    ClimberInput input = Lost ? default : player.Input(Sim);
                    Send(input.Selected, input.Move, input.Jump);
                    if (Sim.JumpPhase == JumpPhase.Crouch) chance = $"{Sim.JumpChance} {Sim.JumpSpare * 100f:F0} cm";
                    if (Sim.JumpPhase == JumpPhase.Push && before == JumpPhase.Crouch)
                    {
                        // From here on many pictures: the push, the flight and the catch last less than a second.
                        release = Clock;
                        taken = i * SheetColumns + (race ? 0 : 1);
                    }
                    before = Sim.JumpPhase;
                    if (race) label.text = $"{scene.Title}   {Clock:F1} s";
                    if (release < 0f) wanted = !race && Sim.JumpPhase == JumpPhase.Crouch && Clock > 0.5f && taken == i * SheetColumns || race && Clock >= next;
                    else wanted = Clock >= next && taken < (i + 1) * SheetColumns;
                    if (wanted) next = Clock + (race ? 3.4f : Clock - release < 0.7f ? 0.12f : 0.8f);
                    await Frame();
                    if (!Lost) player.Look(Sim, Time.deltaTime);
                    if (!race && (Clock > scene.Seconds - 2.8f || Lost)) label.text = Lost ? $"{scene.Afterwards}.\n{FallText.Describe(Sim.Fall.Value).Replace(", a do", ",\na do")}" : scene.Afterwards;
                }
                Send(null, Vector2.zero);
                if (race) for (int k = 0; k < 2 * FramesPerSecond; k++) await Frame();
                all += $"\n  {scene.Title}{(race ? $" {label.text}" : "")}: {chance}, skoki {Sim.JumpCount}, biodra {Sim.Hips.y:F1} m, energia rąk {Sim.Energy(Limb.LeftHand):F2}/{Sim.Energy(Limb.RightHand):F2}{(Lost ? $", UPADEK {Sim.Fall}" : "")}";
            }
            return all;
        });
    }

    public static async Task<string> Technique()
    {
        run = null;
        climber = Object.FindAnyObjectByType<Climber>();
        if (climber == null || climber.Boards.Count != HoldLab.Boards.Count) return "STOP: otwórz scenę HoldLab i wejdź w Play Mode";
        const int hands = 40;
        (string Title, BoardLayout Way)[] ways =
        {
            ("1. Dobra technika: noga się prostuje, potem ręka", TechniqueWall.Good(hands)),
            ("2. Pająk: stopy tuż pod rękami, nogi ciągle zgięte", TechniqueWall.Spider(hands)),
            ("3. Pająk, który w połowie prostuje nogi", TechniqueWall.Corrected(hands / 2, hands))
        };
        var boards = new Board[ways.Length];
        for (int i = 0; i < boards.Length; i++) boards[i] = Wall(ways[i].Way, -20f - 6f * i);
        UseBoards(boards);
        TextMesh label = Label();
        bars = EnergyBars();
        shots = new int[0];
        PlayerStyle calm = Steady.With(style => style.AirTime = 0.4f);
        return await Record("technika", ways.Length, async () =>
        {
            string all = "";
            for (int i = 0; i < ways.Length; i++)
            {
                climber.SelectBoard(i);
                last = null;
                hidden = true;
                await Wait(1f);
                hidden = false;
                boardBegin = Time.time;
                taken = i * SheetColumns;
                float next = 4f, legs = 1f;
                string times = "";
                var player = new VirtualPlayer(ways[i].Way.Data(), ways[i].Way.Moves, calm);
                while (!player.Done && !Lost && Clock < 90f)
                {
                    label.text = $"{ways[i].Title}   {Clock:F0} s";
                    ClimberInput input = player.Input(Sim);
                    Send(input.Selected, input.Move, input.Jump);
                    wanted = Clock >= next && taken < (i + 1) * SheetColumns;
                    if (wanted)
                    {
                        next += 7f;
                        times += $" {Clock:F0}s:{Sim.Energy(Limb.LeftFoot):F2}/{Sim.Energy(Limb.RightFoot):F2}";
                    }
                    legs = Mathf.Min(legs, Mathf.Min(Sim.Energy(Limb.LeftFoot), Sim.Energy(Limb.RightFoot)));
                    await Frame();
                    if (!Lost) player.Look(Sim, Time.deltaTime);
                }
                Send(null, Vector2.zero);
                string end = Lost ? FallText.Describe(Sim.Fall.Value).Replace(", a do", ",\na do") : $"Na górze po {Clock:F0} s";
                label.text = $"{ways[i].Title}\n{end}";
                for (int k = 0; k < 3 * FramesPerSecond; k++) await Frame();
                all += $"\n  {ways[i].Title}: {end}, nogi najniżej {legs:F2},{times}";
            }
            return all;
        });
    }

    static void UseBoards(Board[] boards) =>
        typeof(Climber).GetField("boards", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(climber, boards);

    /// <summary>Two holds for the hands above two for the feet, as in the tests.</summary>
    static BoardLayout Station(HoldKind hand, HoldKind foot, float overhang = 0f, float turn = 0f) => new BoardLayout("Station", "", overhang, new[]
    {
        new HoldPlacement(hand, -0.25f, 1.5f, turn), new HoldPlacement(hand, 0.25f, 1.5f, turn),
        new HoldPlacement(foot, -0.25f, 0.1f), new HoldPlacement(foot, 0.25f, 0.1f)
    }, new ClimbMove[0], width: 3f);

    /// <summary>A wall that is only in the memory of this Play Mode.</summary>
    static Board Wall(BoardLayout layout, float x, float height = 1f)
    {
        var board = new GameObject(layout.Name).AddComponent<Board>();
        // Some room to fall, and a slipping foot must not go into the ground.
        board.transform.SetPositionAndRotation(new Vector3(x, height, 0f), Quaternion.Euler(-layout.Overhang, 0f, 0f));
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetParent(board.transform, false);
        float top = Mathf.Max(3f, System.Linq.Enumerable.Max(layout.Holds, hold => hold.Position.y) + 1f);
        wall.transform.localPosition = new Vector3(0f, top / 2f - 0.5f, 0.05f);
        wall.transform.localScale = new Vector3(layout.Width, top + 1f, 0.1f);
        wall.GetComponent<Renderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Wall.mat");
        // The ground of the scene ends before these boards.
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(x, -0.05f, 0f);
        ground.transform.localScale = new Vector3(6f, 0.1f, 14f);
        ground.GetComponent<Renderer>().sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Ground.mat");
        var data = new UnityEditor.SerializedObject(board);
        for (int i = 0; i < layout.Holds.Count; i++)
        {
            HoldPlacement placement = layout.Holds[i];
            GameObject hold = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{placement.Kind}.prefab"), board.transform);
            hold.transform.localPosition = placement.Position;
            hold.transform.localRotation = Quaternion.Euler(0f, 0f, placement.Rotation);
            int slot = System.Array.IndexOf(layout.Start, i);
            if (slot >= 0) data.FindProperty("start").GetArrayElementAtIndex(slot).objectReferenceValue = hold.GetComponent<Hold>();
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        return board;
    }

    static readonly string[] LimbNames = { "lewa ręka", "prawa ręka", "lewa noga", "prawa noga" };

    /// <summary>The energy of the four limbs in the upper left corner, only for the film: the game shows it on the body.</summary>
    static Transform[] EnergyBars()
    {
        var rows = new Transform[4];
        float up = Mathf.Tan(Camera.main.fieldOfView * Mathf.Deg2Rad / 2f), left = -0.96f * up * Width / Height;
        for (int i = 0; i < 4; i++)
        {
            TextMesh name = Label();
            name.characterSize = 0.0055f;
            name.text = LimbNames[i];
            name.transform.localPosition = new Vector3(left, (0.76f - 0.1f * i) * up, 1f);
            rows[i] = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            rows[i].SetParent(Camera.main.transform, false);
            rows[i].localPosition = new Vector3(left + BarLeft * up, (0.725f - 0.1f * i) * up, 1f);
            rows[i].GetComponent<MeshRenderer>().material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }
        return rows;
    }

    static void ShowEnergy()
    {
        float up = Mathf.Tan(Camera.main.fieldOfView * Mathf.Deg2Rad / 2f), left = -0.96f * up * Width / Height + BarLeft * up;
        for (int i = 0; i < 4; i++)
        {
            float energy = Sim.Energy((Limb)i), width = 0.5f * up * Mathf.Max(energy, 0.01f);
            bars[i].localScale = new Vector3(width, 0.045f * up, 1f);
            bars[i].localPosition = new Vector3(left + width / 2f, bars[i].localPosition.y, 1f);
            bars[i].GetComponent<MeshRenderer>().material.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.35f), (energy - 0.4f) / 0.5f);
        }
    }

    /// <summary>The name of the hold, in the upper left corner.</summary>
    static TextMesh Label()
    {
        var label = new GameObject("Label").AddComponent<TextMesh>();
        label.transform.SetParent(Camera.main.transform, false);
        float up = Mathf.Tan(Camera.main.fieldOfView * Mathf.Deg2Rad / 2f);
        label.transform.localPosition = new Vector3(-0.96f * up * Width / Height, 0.92f * up, 1f);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().material = label.font.material;
        label.fontSize = 60;
        label.characterSize = 0.008f;
        label.color = Color.white;
        return label;
    }

    /// <summary>In the game the head hides the hands, and the wall the shoes. The right part of the film shows the limbs of this group from the side.</summary>
    static Camera SideCamera()
    {
        var camera = new GameObject("SideCamera").AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.targetTexture = null;
        camera.rect = new Rect(0.75f, 0f, 0.25f, 1f);
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.05f;
        camera.depth = Camera.main.depth + 1f;
        return camera;
    }

    /// <summary>The side camera shows the whole body from the side.</summary>
    static bool across;

    static void MoveSideCamera()
    {
        if (across)
        {
            Vector3 body = climber.Board.ToWorld(climber.SmoothPose.Hips);
            Vector3 stand = new Vector3(climber.Board.transform.position.x + 3.6f, Mathf.Max(0.7f, body.y + 0.5f), body.z - 1.4f);
            side.targetTexture = picture;
            side.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(body - stand, Vector3.up));
            return;
        }
        bool feet = Group == HoldGroup.Feet;
        Vector3 middle = climber.SmoothPose.Hips + new Vector3(0f, feet ? -0.6f : 0.5f, 0f);
        middle.z = 0.15f;
        side.targetTexture = picture;
        Vector3 from = climber.Board.ToWorld(middle + new Vector3(1.5f, feet ? 0.35f : 0.7f, 0.75f));
        side.transform.SetPositionAndRotation(from, Quaternion.LookRotation(climber.Board.ToWorld(middle) - from, Vector3.up));
    }

    /// <summary>The virtual player of the tests, but its input goes through the pad and the game runs on its own.</summary>
    static async Task<string> Climb(BoardLayout board, PlayerStyle style)
    {
        var player = new VirtualPlayer(board.Data(), board.Moves, style);
        while (!player.Done && Running && !(stopWhenLost && Lost) && Time.realtimeSinceStartup - begin < 95f)
        {
            ClimberInput input = player.Input(Sim);
            Send(input.Selected, input.Move, input.Jump);
            await Frame();
            int before = player.Index;
            player.Look(Sim, Time.deltaTime);
            if (player.Index == before || shots == null || System.Array.IndexOf(shots, before) < 0) continue;
            wanted = true;
            alone = before == photoMove;
            await Frame();
        }
        Send(null, Vector2.zero);
        for (int i = 0; i < FramesPerSecond; i++) await Frame();
        VirtualPlayerReport report = player.Report;
        bool finished = run != null && run.Run.State == RunState.Finished;
        return $"ruchów {report.Done + (finished ? 1 : 0)}/{report.Moves}{(Lost ? " (upadek)" : "")}, błędy {report.Mistakes}, powtórki {report.Missed.Count} " +
            $"[{string.Join(", ", System.Linq.Enumerable.Select(report.Missed, move => move + 1))}]";
    }

    static async Task<string> Record(string name, int rows, System.Func<Task<string>> climb)
    {
        climber = Object.FindAnyObjectByType<Climber>();
        climber.Tuning.rope = rope;
        last = null;
        frames = filmed = jumps = taken = 0;
        hidden = false;
        worst = trembling = 0f;
        begin = Time.realtimeSinceStartup;
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = (Gamepad)InputSystem.GetDevice("TestPad") ?? InputSystem.AddDevice<Gamepad>("TestPad");

        Camera camera = Camera.main;
        picture = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
        pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        sheet = new Texture2D(SheetColumns * SheetWidth / 2, rows * Height / 2, TextureFormat.RGB24, false);
        sheetRows = rows;
        camera.targetTexture = picture;
        Time.captureFramerate = FramesPerSecond;
        Directory.CreateDirectory("Recordings");
        var video = new VideoTrackAttributes
        {
            frameRate = new MediaRational(FramesPerSecond), width = Width, height = Height, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.Low
        };
        string result;
        try
        {
            using (film = new MediaEncoder($"Recordings/{name}.mp4", video)) result = await climb();
        }
        finally
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            bars = null;
            camera.targetTexture = null;
            if (side != null) side.targetTexture = null;
            sheet.Apply();
            File.WriteAllBytes($"Recordings/{name}.png", sheet.EncodeToPNG());
        }
        return $"{result}, skoki stawów ponad 8 cm na klatkę {jumps}, największy {worst * 100f:F1} cm, coś drży w {100f * trembling / frames:F0}% klatek, " +
            $"nagranie {filmed / FramesPerSecond} s w Recordings/{name}.mp4, klatki w Recordings/{name}.png";
    }

    static async Task StartRun()
    {
        await Press(GamepadButton.South);
        if (run.Run.State != RunState.Countdown) await Press(GamepadButton.Start);
        while (run.Run.State == RunState.Countdown) await Frame();
    }

    static async Task Press(GamepadButton button)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        await Frame();
        await Frame();
        Send(null, Vector2.zero);
        await Frame();
    }

    static void Send(Limb? limb, Vector2 stick, bool jump = false)
    {
        var state = new GamepadState { leftStick = stick, leftTrigger = limb == Limb.LeftHand ? 1f : 0f, rightTrigger = limb == Limb.RightHand ? 1f : 0f };
        if (jump) state = state.WithButton(GamepadButton.South);
        if (limb == Limb.LeftFoot) state = state.WithButton(GamepadButton.LeftShoulder);
        if (limb == Limb.RightFoot) state = state.WithButton(GamepadButton.RightShoulder);
        InputSystem.QueueStateEvent(pad, state);
    }

    static async Task Frame()
    {
        for (int frame = Time.frameCount; Time.frameCount == frame;) await Task.Yield();
        frames++;
        if (side != null) MoveSideCamera();
        if (bars != null) ShowEnergy();
        SkeletonPose pose = climber.SmoothPose;
        if (last == null) last = new SkeletonPose();
        else if (Running)
            for (int i = 0; i < 4; i++)
            {
                float carried = Mathf.Max(Vector3.Distance(pose.Root[i], last.Root[i]), Vector3.Distance(pose.Tip[i], last.Tip[i]));
                float jump = Vector3.Distance(pose.Middle[i], last.Middle[i]) - carried;
                if (jump > 0.08f) jumps++;
                worst = Mathf.Max(worst, jump);
            }
        last.CopyFrom(pose);
        if (Mathf.Max(climber.Feedback.Tremble(Limb.LeftHand), climber.Feedback.Tremble(Limb.RightHand)) > 0.05f) trembling++;

        if (hidden || run != null && run.Run.State != RunState.Running && run.Run.State != RunState.Finished) return;
        bool onFilm = run == null || System.Array.Exists(parts, part => Clock >= part.From && Clock < part.To);
        bool onSheet = run == null ? wanted : taken < pictures.Length && Clock >= pictures[taken];
        wanted = false;
        if (!onFilm && !onSheet) return;
        RenderTexture.active = picture;
        pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        pixels.Apply();
        RenderTexture.active = null;
        if (onSheet) AddToSheet();
        if (snapshot != null) File.WriteAllBytes(snapshot, pixels.EncodeToJPG(85));
        snapshot = null;
        if (onSheet && alone) File.WriteAllBytes(photo, pixels.EncodeToJPG(85));
        if (!onFilm) return;
        film.AddFrame(pixels);
        filmed++;
    }

    /// <summary>The middle of the picture, at half the size. Rows go down, time goes to the right.</summary>
    static void AddToSheet()
    {
        int left = taken % SheetColumns * SheetWidth / 2, bottom = (sheetRows - 1 - taken / SheetColumns) * Height / 2;
        for (int y = 0; y < Height / 2; y++)
            for (int x = 0; x < SheetWidth / 2; x++)
                sheet.SetPixel(left + x, bottom + y, pixels.GetPixel((Width - SheetWidth) / 2 + 2 * x, 2 * y));
        taken++;
    }
}
