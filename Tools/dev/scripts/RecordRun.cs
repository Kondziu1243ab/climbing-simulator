using System.Collections.Generic;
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
/// Run: the main wall, with parts of it on the film. Lab: the boards of one group of holds, all of them on the film.
/// </summary>
public static class RecordRun
{
    const int Width = 1280, Height = 720, FramesPerSecond = 30;
    // Seconds of the run that go to the film. All of it would take minutes to watch.
    static readonly (float From, float To)[] Film = { (0f, 12f), (44f, 60f), (110f, 999f) };

    // Seconds at which a row of the sheet with pictures starts, and how far apart the pictures are.
    static readonly float[] SheetRows = { 3f, 17f, 105f };
    const float SheetStep = 0.45f;
    // The group of holds that is worked on now. Every board gives a row of pictures, each taken after one of these moves (see HoldLab.Build).
    // The boards with both hands on one hold show mostly that. One picture is also saved alone, for the card of the hold.
    const HoldGroup Group = HoldGroup.Slopers;
    static readonly int[] OneHand = { 2, 5, 7, 9, 11, 17, 19, 22 }, TwoHands = { 2, 9, 19, 21, 22, 23, 25, 27 };
    const int OneHandPhoto = 7, TwoHandsPhoto = 23;
    const int SheetColumns = 8, SheetWidth = 480;

    static Gamepad pad;
    static SpeedRun run;
    static Climber climber;
    static RenderTexture picture;
    static Texture2D pixels, sheet;
    static MediaEncoder film;
    static SkeletonPose last;
    static int frames, filmed, jumps, taken, sheetRows;
    static float begin;
    static float worst, trembling, boardBegin;
    static float[] pictures;
    static int[] shots;
    static bool wanted, alone;
    static int photoMove;
    static string photo;
    static Camera side;

    static ClimberSimulation Sim => climber.Simulation;
    static bool Running => run == null || run.Run.State == RunState.Running;
    static float Clock => run == null ? Time.time - boardBegin : run.Run.Seconds;

    public static async Task<string> Run()
    {
        run = Object.FindAnyObjectByType<SpeedRun>();
        shots = null;
        if (run == null) return "STOP: otwórz scenę SpeedWall i wejdź w Play Mode";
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
                return await Climb(SpeedWall.Layout);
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
                all += $"{uses[i].Title}: {await Climb(HoldLab.Boards[climber.BoardIndex])}, {Clock:F0} s; ";
            }
            return all;
        });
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

    static void MoveSideCamera()
    {
        bool feet = Group == HoldGroup.Feet;
        Vector3 middle = climber.SmoothPose.Hips + new Vector3(0f, feet ? -0.6f : 0.5f, 0f);
        middle.z = 0.15f;
        side.targetTexture = picture;
        Vector3 from = climber.Board.ToWorld(middle + new Vector3(1.5f, feet ? 0.35f : 0.7f, 0.75f));
        side.transform.SetPositionAndRotation(from, Quaternion.LookRotation(climber.Board.ToWorld(middle) - from, Vector3.up));
    }

    /// <summary>Climbs all moves. A missed one is tried again, like a person would.</summary>
    static async Task<string> Climb(BoardLayout board)
    {
        int moves = 0;
        var misses = new List<int>();
        foreach (ClimbMove move in board.Moves)
        {
            bool done = false;
            for (int attempt = 0; attempt < 4 && !done && Running; attempt++)
            {
                done = await Make(board, move);
                if (!done) misses.Add(moves + 1);
            }
            if (shots != null && System.Array.IndexOf(shots, moves) >= 0)
            {
                wanted = true;
                alone = moves == photoMove;
                await Frame();
            }
            moves++;
            if (!done || Time.realtimeSinceStartup - begin > 95f) break;
        }
        Send(null, Vector2.zero);
        for (int i = 0; i < FramesPerSecond; i++) await Frame();
        return $"ruchów {moves}/{board.Moves.Count}, powtórki {misses.Count} [{string.Join(", ", misses)}]";
    }

    static async Task<string> Record(string name, int rows, System.Func<Task<string>> climb)
    {
        climber = Object.FindAnyObjectByType<Climber>();
        last = null;
        frames = filmed = jumps = taken = 0;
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

    /// <summary>Selects the limb, steers it to the hold with the stick and lets go of the button, like a person.</summary>
    static async Task<bool> Make(BoardLayout board, ClimbMove move)
    {
        Vector2 target = move.Touched ?? (Vector2)board.Holds[move.Hold].Position;
        Send(move.Limb, Vector2.zero);
        await Frame();
        await Frame();
        for (float start = Clock; Clock < start + 3f && Running;)
        {
            Send(move.Limb, Vector2.ClampMagnitude((target - (Vector2)Sim.Aim) * 5f, 1f));
            await Frame();
            if (move.Hold >= 0 && Sim.Candidate == move.Hold && Clock - start > 0.3f) break;
        }
        if (!Running) return true;
        Send(null, Vector2.zero);
        bool Holds() => Sim.HoldOf(move.Limb) == move.Hold && Sim.State(move.Limb) == LimbState.Planted;
        for (float start = Clock; Clock < start + 0.6f && Running && !Holds();) await Frame();
        return !Running || Holds();  // the clock stops at the finish
    }

    static async Task Press(GamepadButton button)
    {
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        await Frame();
        await Frame();
        Send(null, Vector2.zero);
        await Frame();
    }

    static void Send(Limb? limb, Vector2 stick)
    {
        var state = new GamepadState { leftStick = stick, leftTrigger = limb == Limb.LeftHand ? 1f : 0f, rightTrigger = limb == Limb.RightHand ? 1f : 0f };
        if (limb == Limb.LeftFoot) state = state.WithButton(GamepadButton.LeftShoulder);
        if (limb == Limb.RightFoot) state = state.WithButton(GamepadButton.RightShoulder);
        InputSystem.QueueStateEvent(pad, state);
    }

    static async Task Frame()
    {
        for (int frame = Time.frameCount; Time.frameCount == frame;) await Task.Yield();
        frames++;
        if (side != null) MoveSideCamera();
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

        if (run != null && run.Run.State != RunState.Running && run.Run.State != RunState.Finished) return;
        bool onFilm = run == null || System.Array.Exists(Film, part => Clock >= part.From && Clock < part.To);
        bool onSheet = run == null ? wanted : taken < pictures.Length && Clock >= pictures[taken];
        wanted = false;
        if (!onFilm && !onSheet) return;
        RenderTexture.active = picture;
        pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        pixels.Apply();
        RenderTexture.active = null;
        if (onSheet) AddToSheet();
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
