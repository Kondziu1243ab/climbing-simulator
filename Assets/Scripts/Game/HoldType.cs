using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>What a hold can do. A different size is a different type and prefab, never a scaled one.</summary>
    [CreateAssetMenu(menuName = "Climbing/Hold Type")]
    public sealed class HoldType : ScriptableObject
    {
        [Tooltip("Direction in which the hold pushes back: x right, y up, z from the wall to the climber.")]
        public Vector3 direction = Vector3.up;
        public float friction = 0.9f;
        [Tooltip("Maximum force of one hand in body weights. Zero: not for hands.")]
        public float handCapacity = 1f;
        [Tooltip("Maximum force of one foot in body weights. Zero: not for feet.")]
        public float footCapacity = 1f;
        [Tooltip("Wide enough for both hands next to each other.")]
        public bool twoHands;
        [Tooltip("A block held between the thumb and the fingers. It holds the same upside down.")]
        public bool squeezed;
        public Color color = Color.white;
    }
}
