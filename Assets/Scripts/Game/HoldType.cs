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
        [Tooltip("Maximum force in body weights.")]
        public float capacity = 1f;
        public bool forHands = true;
        [Tooltip("Wide enough for both hands next to each other.")]
        public bool twoHands;
        public Color color = Color.white;
    }
}
