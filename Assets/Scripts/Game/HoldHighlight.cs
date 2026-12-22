using System.Collections.Generic;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Colours the holds: which are taken, which one comes next, and how well they suit the body. Also shows the aim.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class HoldHighlight : MonoBehaviour
    {
        static readonly Color Good = new Color(0.2f, 0.85f, 0.35f), Bad = new Color(0.9f, 0.15f, 0.1f);
        static readonly Color TooFar = new Color(0.08f, 0.08f, 0.09f);

        [SerializeField] Climber climber;
        [SerializeField] Material pointMaterial;

        readonly List<Hold> lit = new List<Hold>();
        Transform aim;

        void Start()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "Aim";
            sphere.GetComponent<Renderer>().sharedMaterial = pointMaterial;
            aim = sphere.transform;
            aim.SetParent(transform, false);
            aim.localScale = Vector3.one * 0.05f;
        }

        void LateUpdate()
        {
            ClimberSimulation sim = climber.Simulation;
            Board board = climber.Board;
            aim.gameObject.SetActive(sim.ActiveLimb.HasValue);
            aim.position = board.ToWorld(sim.Aim + Vector3.forward * 0.03f);

            // Only a few holds change, and a wall has hundreds of them.
            foreach (Hold hold in lit) hold.SetColor(hold.Type.color);
            lit.Clear();
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                if (sim.State(limb) != LimbState.Planted) continue;
                Color color = QualityColor(sim.Quality(limb));
                if (sim.GrabCount > 0 && sim.LastGrabbed == limb)
                    color = Color.Lerp(Color.white, color, (Time.time - climber.LastGrabTime) / 0.25f);
                Light(board.Holds[sim.HoldOf(limb)], color);
            }
            // The candidate shows its quality before the grab. The blinking tells it from the holds already taken.
            if (sim.Candidate >= 0)
                Light(board.Holds[sim.Candidate], Color.Lerp(QualityColor(sim.CandidateQuality), Color.white, Mathf.PingPong(Time.time * 2.5f, 0.5f)));
            if (sim.OutOfReach >= 0) Light(board.Holds[sim.OutOfReach], TooFar);
        }

        void Light(Hold hold, Color color)
        {
            hold.SetColor(color);
            lit.Add(hold);
        }

        static Color QualityColor(float quality) => Color.Lerp(Bad, Good, Mathf.InverseLerp(GripQuality.Min, 1f, quality));
    }
}
