using System;
using ClimbingSim.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ClimbingSim.Game
{
    /// <summary>Hold a trigger or bumper, move the limb, let go to grab. Hold A, aim, let go to jump. Keyboard is a fallback for testing.</summary>
    public sealed class ClimberControls : IDisposable
    {
        const float PressPoint = 0.35f, ReleasePoint = 0.2f;

        readonly InputActionMap map = new InputActionMap("Climber");
        readonly InputAction[] limbs = new InputAction[4];
        readonly bool[] held = new bool[4];
        readonly InputAction move, look, jump, confirm, letGo, restart, nextBoard, previousBoard, panel;
        Limb? selected;
        Gamepad rumbling;
        float rumbleEnd;

        public ClimberControls()
        {
            limbs[0] = Button("LeftHand", "<Gamepad>/leftTrigger", "<Keyboard>/u");
            limbs[1] = Button("RightHand", "<Gamepad>/rightTrigger", "<Keyboard>/i");
            limbs[2] = Button("LeftFoot", "<Gamepad>/leftShoulder", "<Keyboard>/j");
            limbs[3] = Button("RightFoot", "<Gamepad>/rightShoulder", "<Keyboard>/k");
            move = Stick("Move", "<Gamepad>/leftStick", "w", "s", "a", "d");
            look = Stick("Look", "<Gamepad>/rightStick", "upArrow", "downArrow", "leftArrow", "rightArrow");
            jump = Button("Jump", "<Gamepad>/buttonSouth", "<Keyboard>/space");
            confirm = Button("Confirm", "<Gamepad>/buttonSouth", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space");
            letGo = Button("LetGo", "<Keyboard>/backspace");      // only for tests of the fall
            restart = Button("Restart", "<Gamepad>/start", "<Keyboard>/r");
            nextBoard = Button("NextBoard", "<Gamepad>/dpad/right", "<Keyboard>/n");
            previousBoard = Button("PreviousBoard", "<Gamepad>/dpad/left", "<Keyboard>/b");
            panel = Button("Panel", "<Gamepad>/select", "<Keyboard>/tab");
            map.Enable();
        }

        public Vector2 Look => look.ReadValue<Vector2>();
        public bool ConfirmPressed => confirm.WasPressedThisFrame();
        public bool RestartPressed => restart.WasPressedThisFrame();
        public bool NextBoardPressed => nextBoard.WasPressedThisFrame();
        public bool PreviousBoardPressed => previousBoard.WasPressedThisFrame();
        public bool PanelPressed => panel.WasPressedThisFrame();

        /// <summary>Call once per frame. The last pressed limb wins.</summary>
        public void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                bool now = limbs[i].ReadValue<float>() > (held[i] ? ReleasePoint : PressPoint);
                if (now && !held[i]) selected = (Limb)i;
                if (!now && selected == (Limb)i) selected = null;
                held[i] = now;
            }
            if (rumbling != null && Time.unscaledTime >= rumbleEnd) StopRumble();
        }

        public ClimberInput Read() => new ClimberInput
        {
            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f), Selected = selected, Jump = jump.ReadValue<float>() > PressPoint,
            LetGo = letGo.ReadValue<float>() > PressPoint
        };

        public void Rumble(float seconds)
        {
            StopRumble();
            rumbling = Gamepad.current;
            rumbleEnd = Time.unscaledTime + seconds;
            rumbling?.SetMotorSpeeds(0.25f, 0.6f);
        }

        void StopRumble()
        {
            rumbling?.SetMotorSpeeds(0f, 0f);
            rumbling = null;
        }

        public void Dispose()
        {
            StopRumble();
            map.Dispose();
        }

        InputAction Button(string name, params string[] paths)
        {
            InputAction action = map.AddAction(name, InputActionType.Value, expectedControlLayout: "Axis");
            foreach (string path in paths) action.AddBinding(path);
            return action;
        }

        InputAction Stick(string name, string stick, string up, string down, string left, string right)
        {
            InputAction action = map.AddAction(name, InputActionType.Value, expectedControlLayout: "Vector2");
            action.AddBinding(stick);
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/" + up).With("Down", "<Keyboard>/" + down)
                .With("Left", "<Keyboard>/" + left).With("Right", "<Keyboard>/" + right);
            return action;
        }
    }
}
