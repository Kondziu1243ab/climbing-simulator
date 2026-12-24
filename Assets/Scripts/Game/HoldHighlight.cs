using System.Collections.Generic;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Colours the holds: which are taken, which one comes next, and how well they suit the body. Also shows the aim.
    /// Outlines are visible through the body: of the next hold, and a red one of the hold that is the reason of a trouble.
    /// The limb that suffers has only its trembling: a second outline looked like a gauge of stamina.
    /// Before a jump the holds that the hands will take tell whether they get there: green surely, yellow barely, red not.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class HoldHighlight : MonoBehaviour
    {
        static readonly Color Good = new Color(0.2f, 0.85f, 0.35f), Bad = new Color(0.9f, 0.15f, 0.1f);
        static readonly Color TooFar = new Color(0.08f, 0.08f, 0.09f), Barely = new Color(1f, 0.8f, 0.1f);

        [SerializeField] Climber climber;
        [SerializeField] Material aimMaterial, outlineMaterial;

        const int OutlinePoints = 32;
        const float OutlineRadius = 0.1f;

        readonly List<Hold> lit = new List<Hold>();
        Transform aim;
        LineRenderer nextHold, lostHold;
        readonly LineRenderer[] trouble = new LineRenderer[4], jumpHolds = new LineRenderer[2];

        void Start()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "Aim";
            sphere.GetComponent<Renderer>().sharedMaterial = aimMaterial;
            aim = sphere.transform;
            aim.SetParent(transform, false);
            aim.localScale = Vector3.one * 0.05f;

            nextHold = CreateOutline("NextHold");
            lostHold = CreateOutline("LostHold");
            for (int i = 0; i < 4; i++) trouble[i] = CreateOutline("Trouble" + (Limb)i);
            for (int i = 0; i < 2; i++) jumpHolds[i] = CreateOutline("Jump" + (Limb)i);
        }

        LineRenderer CreateOutline(string name)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = outlineMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.widthMultiplier = 0.012f;
            line.loop = true;
            line.positionCount = OutlinePoints;
            return line;
        }

        void LateUpdate()
        {
            ClimberSimulation sim = climber.Simulation;
            Board board = climber.Board;
            bool crouches = sim.JumpPhase == JumpPhase.Crouch;
            aim.gameObject.SetActive(crouches || sim.ActiveLimb.HasValue);
            aim.position = board.ToWorld((crouches ? sim.JumpAim : sim.Aim) + Vector3.forward * 0.03f);

            // Only a few holds change, and a wall has hundreds of them.
            foreach (Hold hold in lit) hold.SetColor(hold.Type.color);
            lit.Clear();
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                if (sim.State(limb) != LimbState.Planted) continue;
                Color color = QualityColor(sim.Quality(limb));
                if (climber.FeedbackSettings.Slip) color = Color.Lerp(color, Bad, climber.Feedback.Slip(limb));
                if (climber.FeedbackSettings.Flash) color = Color.Lerp(color, Color.white, climber.Feedback.Fresh(limb));
                Light(board.Holds[sim.HoldOf(limb)], color);
            }
            for (int i = 0; i < 4; i++) ShowTrouble((Limb)i, sim, board);
            // The candidate shows its quality before the grab. The blinking tells it from the holds already taken.
            if (sim.Candidate >= 0)
                Light(board.Holds[sim.Candidate], Color.Lerp(QualityColor(sim.CandidateQuality), Color.white, Mathf.PingPong(Time.time * 2.5f, 0.5f)));
            nextHold.enabled = climber.FeedbackSettings.Outline && sim.Candidate >= 0;
            if (nextHold.enabled) Outline(nextHold, board, board.Holds[sim.Candidate], QualityColor(sim.CandidateQuality), OutlineRadius);
            if (sim.OutOfReach >= 0) Light(board.Holds[sim.OutOfReach], TooFar);
            ShowLostHold(sim, board);
            for (int i = 0; i < 2; i++) ShowJump((Limb)i, sim, board);
        }

        /// <summary>These outlines do not depend on the settings: without them nobody can aim a jump.</summary>
        void ShowJump(Limb hand, ClimberSimulation sim, Board board)
        {
            int target = sim.JumpTarget(hand);
            LineRenderer line = jumpHolds[(int)hand];
            line.enabled = target >= 0 && sim.HoldOf(hand) != target | sim.State(hand) != LimbState.Planted;
            if (!line.enabled) return;
            Color color = sim.JumpChance == JumpChance.Sure ? Good : sim.JumpChance == JumpChance.Barely ? Barely : Bad;
            Light(board.Holds[target], color);
            Outline(line, board, board.Holds[target], color, OutlineRadius);
        }

        /// <summary>Where the limb was that did not hold. It gets bigger as it fades, like something that has just gone off.</summary>
        void ShowLostHold(ClimberSimulation sim, Board board)
        {
            float visible = sim.LastSlip is FallReport slip ? climber.Feedback.Slipped(slip.Limb.Value) : 0f;
            lostHold.enabled = climber.FeedbackSettings.Outline && visible > 0f;
            if (!lostHold.enabled) return;
            Color color = Bad;
            color.a = visible;
            Outline(lostHold, board, board.Holds[sim.LastSlip.Value.Hold], color, OutlineRadius * (1.6f - 0.4f * visible));
        }

        void ShowTrouble(Limb limb, ClimberSimulation sim, Board board)
        {
            LineRenderer line = trouble[(int)limb];
            // A weak signal has no outline: pale circles everywhere would hide the one that matters.
            float visible = Mathf.InverseLerp(0.25f, 0.6f, climber.Feedback.Slip(limb));
            line.enabled = climber.FeedbackSettings.Outline && visible > 0f && sim.State(limb) == LimbState.Planted;
            if (!line.enabled) return;
            Color color = Bad;
            color.a = visible;
            Outline(line, board, board.Holds[sim.HoldOf(limb)], color, OutlineRadius);
        }

        static void Outline(LineRenderer line, Board board, Hold hold, Color color, float radius)
        {
            Vector3 center = board.ToWall(hold.transform.position);
            line.startColor = line.endColor = color;
            for (int i = 0; i < OutlinePoints; i++)
            {
                float angle = 2f * Mathf.PI * i / OutlinePoints;
                line.SetPosition(i, board.ToWorld(center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0.05f) * radius));
            }
        }

        void Light(Hold hold, Color color)
        {
            hold.SetColor(color);
            lit.Add(hold);
        }

        static Color QualityColor(float quality) => Color.Lerp(Bad, Good, Mathf.InverseLerp(GripQuality.Min, 1f, quality));
    }
}
