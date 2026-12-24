using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    public sealed class Hold : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] HoldType type;
        /// <summary>The parts that show the colour of the hold.</summary>
        [SerializeField] Renderer[] body;
        MaterialPropertyBlock block;

        public HoldType Type => type;

        /// <summary>Turning the hold on the wall also turns the direction in which it pushes back.</summary>
        public HoldData ToData(Board board)
        {
            Vector3 d = type.direction;
            return new HoldData
            {
                Position = board.ToWall(transform.position),
                Direction = board.DirectionToWall(transform.TransformDirection(new Vector3(d.x, d.y, -d.z))),
                Friction = type.friction,
                HandCapacity = type.handCapacity,
                FootCapacity = type.footCapacity,
                TwoHands = type.twoHands,
                Squeezed = type.squeezed
            };
        }

        public void SetColor(Color color)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            foreach (Renderer part in body) part.SetPropertyBlock(block);
        }

        void Awake() => SetColor(type.color);
    }
}
