using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ClimbingSim.Core
{
    public enum HoldKind { Jug, MiniJug, Edge, SmallEdge, SloperEasy, Sloper, Pocket3, Pocket2, PinchWide, PinchNarrow, Side, Foothold, SmallFoothold, Smear }

    /// <summary>Holds that are developed and tested together (docs/plans/etap-4).</summary>
    public enum HoldGroup { JugsAndEdges = 1, Directions, Feet, Slopers, Pockets, Pinches }

    /// <summary>One type of hold. Its shape and colour are in HoldPrefabs, its card in docs/development/chwyty.</summary>
    public sealed class HoldSpec
    {
        public readonly HoldKind Kind;
        /// <summary>For the player, in Polish.</summary>
        public readonly string Name;
        public readonly HoldGroup Group;
        /// <summary>At the origin, not turned.</summary>
        public readonly HoldData Data;
        /// <summary>Hands take it, and feet may stand on it later. The others are footholds only.</summary>
        public bool ForHands => Data.HandCapacity > 0f;

        public HoldSpec(HoldKind kind, string name, HoldGroup group, Vector3 direction, float friction, float hand, float foot, bool twoHands, bool squeezed)
        {
            Kind = kind;
            Name = name;
            Group = group;
            Data = new HoldData
            {
                Direction = direction, Friction = friction, HandCapacity = hand, FootCapacity = foot, TwoHands = twoHands, Squeezed = squeezed
            };
        }
    }

    /// <summary>
    /// All types of holds. A foot on a hold for hands: the shallower the hold, the less it carries. A new one needs a name in HoldKind, a row here, the same row in docs/analiza/modele/chwyty.py and in
    /// docs/development/chwyty/README.md, and a shape in HoldPrefabs. A test compares the numbers.
    /// </summary>
    public static class HoldCatalog
    {
        public static readonly IReadOnlyList<HoldSpec> All = new[]
        {
            Hand(HoldKind.Jug, "klama", HoldGroup.JugsAndEdges, new Vector3(0f, 1f, -0.5f), 0.9f, 1f, 1.5f, twoHands: true),
            Hand(HoldKind.MiniJug, "miniklama", HoldGroup.JugsAndEdges, new Vector3(0f, 1f, -0.3f), 0.75f, 0.9f, 1.2f),
            Hand(HoldKind.Edge, "krawądka 20 mm", HoldGroup.JugsAndEdges, new Vector3(0f, 1f, -0.2f), 0.6f, 0.74f, 1f, twoHands: true),
            Hand(HoldKind.SmallEdge, "mała krawądka", HoldGroup.JugsAndEdges, new Vector3(0f, 1f, -0.2f), 0.5f, 0.6f, 0.8f),
            // They fall away from the wall by 20 and by 35 degrees, so they hold only a hand that pulls down.
            Hand(HoldKind.SloperEasy, "oblak łagodny", HoldGroup.Slopers, new Vector3(0f, 0.94f, 0.34f), 1.2f, 0.9f, 1.2f, twoHands: true),
            Hand(HoldKind.Sloper, "oblak stromy", HoldGroup.Slopers, new Vector3(0f, 0.82f, 0.57f), 1.2f, 0.7f, 0.8f, twoHands: true),
            // Room for some of the fingers only, so they are weaker than an edge that is not as deep.
            Hand(HoldKind.Pocket3, "dziurka na trzy palce", HoldGroup.Pockets, new Vector3(0f, 1f, -0.3f), 0.6f, 0.65f, 0.8f),
            Hand(HoldKind.Pocket2, "dziurka na dwa palce", HoldGroup.Pockets, new Vector3(0f, 1f, -0.3f), 0.5f, 0.46f, 0.6f),
            // Held by friction on both sides. The strength of the thumb is the limit, so the narrow one is weaker.
            Hand(HoldKind.PinchWide, "ściskacz szeroki", HoldGroup.Pinches, new Vector3(0f, 1f, 0f), 0.9f, 0.87f, 0.8f, squeezed: true),
            Hand(HoldKind.PinchNarrow, "ściskacz wąski", HoldGroup.Pinches, new Vector3(0f, 1f, 0f), 0.9f, 0.62f, 0.6f, squeezed: true),
            // Pushes to the right. Turned by 180 degrees it pushes to the left.
            Hand(HoldKind.Side, "boczny", HoldGroup.Directions, new Vector3(1f, 0f, -0.3f), 0.6f, 0.7f, 0.8f),
            Foot(HoldKind.Foothold, "stopień", HoldGroup.Feet, new Vector3(0f, 1f, 0.5f), 0.8f, 1.5f),
            Foot(HoldKind.SmallFoothold, "mały stopień", HoldGroup.Feet, new Vector3(0f, 1f, 0.25f), 0.7f, 1f),
            Foot(HoldKind.Smear, "tarcie o ścianę", HoldGroup.Feet, new Vector3(0f, 0f, 1f), 0.7f, 0.8f)
        };

        static readonly Dictionary<HoldKind, HoldSpec> ByKind = All.ToDictionary(spec => spec.Kind);

        public static HoldSpec Get(HoldKind kind) =>
            ByKind.TryGetValue(kind, out HoldSpec spec) ? spec : throw new ArgumentOutOfRangeException(nameof(kind), kind, "not in the catalogue");

        static HoldSpec Hand(HoldKind kind, string name, HoldGroup group, Vector3 direction, float friction, float hand, float foot, bool twoHands = false, bool squeezed = false) =>
            new HoldSpec(kind, name, group, direction, friction, hand, foot, twoHands, squeezed);

        static HoldSpec Foot(HoldKind kind, string name, HoldGroup group, Vector3 direction, float friction, float capacity) =>
            new HoldSpec(kind, name, group, direction, friction, 0f, capacity, false, false);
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
            HoldData data = HoldCatalog.Get(Kind).Data;
            data.Position = Position;
            data.Direction = Quaternion.Euler(0f, 0f, Rotation) * data.Direction;
            return data;
        }
    }
}
