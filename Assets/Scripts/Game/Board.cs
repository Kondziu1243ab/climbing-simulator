using System.Collections.Generic;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>
    /// A wall with holds. The climber faces the local +Z axis. Wall space has z from the wall to the climber,
    /// so z changes sign. Rotating the board around X makes an overhang.
    /// </summary>
    public sealed class Board : MonoBehaviour
    {
        [SerializeField] string title;
        [Tooltip("Left hand, right hand, left foot, right foot.")]
        [SerializeField] Hold[] start = new Hold[4];
        [Tooltip("Button at the top of a wall climbed against the clock. Radius 0: no button.")]
        [SerializeField] Vector2 finishPosition;
        [SerializeField] float finishRadius;

        public string Title => title;
        public Vector3 Up => DirectionToWall(Vector3.up);
        public Hold[] Holds { get; private set; }
        public FinishButton? Finish => finishRadius > 0f ? new FinishButton(finishPosition, finishRadius) : (FinishButton?)null;

        public Vector3 ToWall(Vector3 world) => Flip(transform.InverseTransformPoint(world));
        public Vector3 ToWorld(Vector3 wall) => transform.TransformPoint(Flip(wall));
        public Vector3 DirectionToWall(Vector3 world) => Flip(transform.InverseTransformDirection(world));
        public Vector3 DirectionToWorld(Vector3 wall) => transform.TransformDirection(Flip(wall));

        public List<HoldData> ReadHolds()
        {
            Holds = GetComponentsInChildren<Hold>();
            var data = new List<HoldData>(Holds.Length);
            foreach (Hold hold in Holds) data.Add(hold.ToData(this));
            return data;
        }

        public int[] StartIndices()
        {
            var indices = new int[4];
            for (int i = 0; i < 4; i++) indices[i] = System.Array.IndexOf(Holds, start[i]);
            return indices;
        }

        static Vector3 Flip(Vector3 v) => new Vector3(v.x, v.y, -v.z);
    }
}
