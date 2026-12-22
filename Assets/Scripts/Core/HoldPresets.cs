using System;
using UnityEngine;

namespace ClimbingSim.Core
{
    /// <summary>Hold types of the test boards. The full catalogue comes in stage 4.</summary>
    public enum HoldKind { Jug, Edge, SmallEdge, Sloper, Side, Foothold, Smear }

    /// <summary>Numbers from docs/analiza/02-fizyka-w-naszej-grze.md, section 4. A test compares them with effort_solver.py.</summary>
    public static class HoldPresets
    {
        public static HoldData Get(HoldKind kind) => kind switch
        {
            HoldKind.Jug => Hand(new Vector3(0f, 1f, -0.5f), 0.9f, 1f),
            HoldKind.Edge => Hand(new Vector3(0f, 1f, -0.2f), 0.6f, 0.74f),
            HoldKind.SmallEdge => Hand(new Vector3(0f, 1f, -0.2f), 0.45f, 0.45f),
            HoldKind.Sloper => Hand(new Vector3(0f, 0.82f, 0.57f), 1f, 0.6f),
            // Pushes to the right. Turned by 180 degrees it pushes to the left.
            HoldKind.Side => Hand(new Vector3(1f, 0f, -0.3f), 0.6f, 0.7f),
            HoldKind.Foothold => Foot(new Vector3(0f, 1f, 0.5f), 0.8f, 1.5f),
            HoldKind.Smear => Foot(new Vector3(0f, 0f, 1f), 0.7f, 0.8f),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        static HoldData Hand(Vector3 direction, float friction, float capacity) =>
            new HoldData { Direction = direction, Friction = friction, Capacity = capacity, ForHands = true };

        static HoldData Foot(Vector3 direction, float friction, float capacity) =>
            new HoldData { Direction = direction, Friction = friction, Capacity = capacity };
    }

    /// <summary>One hold screwed to a board.</summary>
    public readonly struct HoldPlacement
    {
        public readonly HoldKind Kind;
        public readonly Vector2 Position;
        /// <summary>Degrees in the plane of the wall, counter-clockwise for the climber.</summary>
        public readonly float Rotation;

        public HoldPlacement(HoldKind kind, float x, float y, float rotation = 0f)
        {
            Kind = kind;
            Position = new Vector2(x, y);
            Rotation = rotation;
        }

        public HoldData ToData()
        {
            HoldData data = HoldPresets.Get(Kind);
            data.Position = Position;
            data.Direction = Quaternion.Euler(0f, 0f, Rotation) * data.Direction;
            return data;
        }
    }
}
