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
/// The whole run in Play Mode with a virtual pad, through the same input code as a real one. Records parts of it to Recordings/run.mp4
/// and measures how far elbows and knees jump between two pictures. Start it with play.sh, it cleans up afterwards.
/// </summary>
public static class RecordRun
{
    const int Width = 1280, Height = 720, FramesPerSecond = 30;
    // Seconds of the run that go to the film. All of it would take minutes to watch.
    static readonly (float From, float To)[] Film = { (0f, 12f), (44f, 60f), (110f, 999f) };

    static Gamepad pad;
    static SpeedRun run;
    static Climber climber;
    static RenderTexture picture;
    static Texture2D pixels;
    static MediaEncoder film;
    static SkeletonPose last;
    static int frames, filmed, jumps;
    static float worst, trembling;

    static ClimberSimulation Sim => climber.Simulation;
    static bool Running => run.Run.State == RunState.Running;

    public static async Task<string> Run()
    {
        run = Object.FindAnyObjectByType<SpeedRun>();
        if (run == null) return "STOP: otwórz scenę SpeedWall i wejdź w Play Mode";
        climber = run.Climber;
        last = null;
        frames = filmed = jumps = 0;
        worst = trembling = 0f;
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        pad = (Gamepad)InputSystem.GetDevice("TestPad") ?? InputSystem.AddDevice<Gamepad>("TestPad");

        var hud = GameObject.Find("Hud").GetComponent<Canvas>();
        Camera camera = Camera.main;
        picture = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
        pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        hud.renderMode = RenderMode.ScreenSpaceCamera;
        hud.worldCamera = camera;
        hud.planeDistance = 0.1f;
        camera.targetTexture = picture;
        Time.captureFramerate = FramesPerSecond;
        Directory.CreateDirectory("Recordings");

        int moves = 0;
        var misses = new List<int>();
        float begin = Time.realtimeSinceStartup;
        var video = new VideoTrackAttributes
        {
            frameRate = new MediaRational(FramesPerSecond), width = Width, height = Height, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.Low
        };
        try
        {
            using (film = new MediaEncoder("Recordings/run.mp4", video))
            {
                await StartRun();
                foreach (ClimbMove move in SpeedWall.Layout.Moves)
                {
                    bool done = false;
                    for (int attempt = 0; attempt < 4 && !done && Running; attempt++)
                    {
                        done = await Make(move);
                        if (!done) misses.Add(moves + 1);
                    }
                    moves++;
                    if (!done || Time.realtimeSinceStartup - begin > 95f) break;
                }
                Send(null, Vector2.zero);
                for (int i = 0; i < 2 * FramesPerSecond; i++) await Frame();
            }
        }
        finally
        {
            Time.captureFramerate = 0;
            camera.targetTexture = null;
            hud.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        return $"{run.Run.State} {ClimbingSim.Core.Run.Format(run.Run.Seconds)}, ruchów {moves}, powtórki {misses.Count} [{string.Join(", ", misses)}], " +
            $"skoki stawów ponad 8 cm na klatkę {jumps}, największy {worst * 100f:F1} cm, coś drży w {100f * trembling / frames:F0}% klatek, " +
            $"nagranie {filmed / FramesPerSecond} s w Recordings/run.mp4";
    }

    static async Task StartRun()
    {
        await Press(GamepadButton.South);
        if (run.Run.State != RunState.Countdown) await Press(GamepadButton.Start);
        while (run.Run.State == RunState.Countdown) await Frame();
    }

    /// <summary>Selects the limb, steers it to the hold with the stick and lets go of the button, like a person.</summary>
    static async Task<bool> Make(ClimbMove move)
    {
        Vector2 target = move.Touched ?? (Vector2)SpeedWall.Layout.Holds[move.Hold].Position;
        Send(move.Limb, Vector2.zero);
        await Frame();
        await Frame();
        for (float begin = run.Run.Seconds; run.Run.Seconds < begin + 3f && Running;)
        {
            Send(move.Limb, Vector2.ClampMagnitude((target - (Vector2)Sim.Aim) * 5f, 1f));
            await Frame();
            if (move.Hold >= 0 && Sim.Candidate == move.Hold && run.Run.Seconds - begin > 0.3f) break;
        }
        if (!Running) return true;
        Send(null, Vector2.zero);
        bool Holds() => Sim.HoldOf(move.Limb) == move.Hold && Sim.State(move.Limb) == LimbState.Planted;
        for (float begin = run.Run.Seconds; run.Run.Seconds < begin + 0.6f && !Holds();) await Frame();
        return Holds();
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

        if (run.Run.State != RunState.Running && run.Run.State != RunState.Finished) return;
        if (!System.Array.Exists(Film, part => run.Run.Seconds >= part.From && run.Run.Seconds < part.To)) return;
        RenderTexture.active = picture;
        pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        pixels.Apply();
        RenderTexture.active = null;
        film.AddFrame(pixels);
        filmed++;
    }
}
