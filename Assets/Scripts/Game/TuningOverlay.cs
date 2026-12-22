using System.Linq;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Developer view: forces, centre of mass, grip quality and sliders for every tuning value.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class TuningOverlay : MonoBehaviour
    {
        const float ForceScale = 0.8f;
        static readonly string[] LimbNames = { "Lewa ręka", "Prawa ręka", "Lewa noga", "Prawa noga" };
        static readonly Color Good = new Color(0.2f, 0.85f, 0.35f), Bad = new Color(0.9f, 0.15f, 0.1f);
        static readonly Color TooFar = new Color(0.08f, 0.08f, 0.09f);

        [SerializeField] Climber climber;
        [SerializeField] Material lineMaterial;
        [SerializeField] Material pointMaterial;
        [SerializeField] bool visible;

        readonly LineRenderer[] arrows = new LineRenderer[4];
        LineRenderer plumb;
        Transform centerOfMass, aim;
        Hold[] coloredHolds;
        Vector2 scroll;
        string[] boardNames;

        void Start()
        {
            for (int i = 0; i < 4; i++)
            {
                arrows[i] = Line("Force" + (Limb)i, 4);
                arrows[i].widthCurve = new AnimationCurve(Flat(0f, 0.25f), Flat(0.74f, 0.25f), Flat(0.75f, 1f), Flat(1f, 0f));
                arrows[i].widthMultiplier = 0.07f;
            }
            plumb = Line("Plumb", 2);
            plumb.widthMultiplier = 0.01f;
            plumb.startColor = plumb.endColor = Color.magenta;
            centerOfMass = Point("CenterOfMass", 0.09f);
            aim = Point("Aim", 0.05f);
        }

        static Keyframe Flat(float time, float value) => new Keyframe(time, value, 0f, 0f, 0f, 0f);

        LineRenderer Line(string name, int points)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = lineMaterial;
            line.positionCount = points;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        Transform Point(string name, float size)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = name;
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * size;
            sphere.GetComponent<Renderer>().sharedMaterial = pointMaterial;
            return sphere.transform;
        }

        void LateUpdate()
        {
            if (climber.Controls.PanelPressed) visible = !visible;
            ClimberSimulation sim = climber.Simulation;
            Board board = climber.Board;

            ColorHolds(sim, board);
            aim.gameObject.SetActive(sim.ActiveLimb.HasValue);
            aim.position = board.ToWorld(sim.Aim + Vector3.forward * 0.03f);

            centerOfMass.gameObject.SetActive(visible);
            plumb.enabled = visible;
            Vector3 com = board.ToWorld(climber.SmoothPose.CenterOfMass);
            centerOfMass.position = com;
            plumb.SetPosition(0, com);
            plumb.SetPosition(1, com + Vector3.down * 0.8f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 force = board.DirectionToWorld(sim.Force((Limb)i)) * ForceScale;
                arrows[i].enabled = visible && force.sqrMagnitude > 1e-4f;
                if (!arrows[i].enabled) continue;
                Vector3 from = board.ToWorld(climber.SmoothPose.Tip[i] + Vector3.forward * 0.06f);
                arrows[i].SetPosition(0, from);
                arrows[i].SetPosition(1, from + force * 0.74f);
                arrows[i].SetPosition(2, from + force * 0.75f);
                arrows[i].SetPosition(3, from + force);
                arrows[i].startColor = arrows[i].endColor = Color.Lerp(Good, Bad, sim.Use((Limb)i));
            }
        }

        void ColorHolds(ClimberSimulation sim, Board board)
        {
            if (coloredHolds != null && coloredHolds != board.Holds)
                foreach (Hold hold in coloredHolds) hold.SetColor(hold.Type.color);
            coloredHolds = board.Holds;
            foreach (Hold hold in coloredHolds) hold.SetColor(hold.Type.color);
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                if (sim.State(limb) != LimbState.Planted) continue;
                Color color = QualityColor(sim.Quality(limb));
                if (sim.GrabCount > 0 && sim.LastGrabbed == limb)
                    color = Color.Lerp(Color.white, color, (Time.time - climber.LastGrabTime) / 0.25f);
                coloredHolds[sim.HoldOf(limb)].SetColor(color);
            }
            // The candidate shows its quality before the grab. The blinking tells it from the holds already taken.
            if (sim.Candidate >= 0)
                coloredHolds[sim.Candidate].SetColor(Color.Lerp(QualityColor(sim.CandidateQuality), Color.white, Mathf.PingPong(Time.time * 2.5f, 0.5f)));
            if (sim.OutOfReach >= 0) coloredHolds[sim.OutOfReach].SetColor(TooFar);
        }

        static Color QualityColor(float quality) => Color.Lerp(Bad, Good, Mathf.InverseLerp(GripQuality.Min, 1f, quality));

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            GUI.Label(new Rect(12, height - 48, width, 44),
                "LT / RT ręce, LB / RB nogi: przytrzymaj, celuj lewą gałką, puść żeby chwycić. Prawa gałka: rozejrzyj się.\n" +
                "Krzyżak lewo / prawo (B / N): zmiana planszy   Start (R): od nowa   Select (Tab): podgląd   Klawiatura: U I J K + WSAD");
            GUI.Label(new Rect(12, 8, width, 22), climber.Board.Title);
            if (visible) DrawPanel(new Rect(12, 32, 330, height - 90));
        }

        void DrawPanel(Rect area)
        {
            ClimberSimulation sim = climber.Simulation;
            ClimberTuning t = climber.Tuning;
            GUILayout.BeginArea(area, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            boardNames ??= climber.Boards.Select(board => board.name).ToArray();
            int chosen = GUILayout.SelectionGrid(climber.BoardIndex, boardNames, 6);
            if (chosen != climber.BoardIndex) climber.SelectBoard(chosen);
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                GUILayout.Label(sim.State(limb) == LimbState.Planted
                    ? $"{LimbNames[i]}: siła {sim.Force(limb).magnitude:F2} BW, wykorzystanie {sim.Use(limb):P0}, jakość {sim.Quality(limb):F2}"
                    : LimbNames[i] + (sim.State(limb) == LimbState.Free ? ": wolna" : ": w ruchu"));
            }
            GUILayout.Label($"Brak równowagi {sim.Residual:F3}   Brak zapasu {sim.Wobble:F3}"
                + $"   Obrót {sim.Turn:F0}°"
                + (sim.Residual > t.residualTolerance ? "   NIESTABILNIE" : ""));

            Header("Kończyna");
            Slider("Prędkość [m/s]", ref t.limbSpeed, 0.3f, 3f);
            Slider("Magnes [m]", ref t.magnetRadius, 0f, 0.3f);
            Slider("Wyprzedzenie celu [m]", ref t.aimLead, 0f, 0.6f);
            Slider("Prędkość chwytu [m/s]", ref t.placeSpeed, 1f, 10f);
            Header("Ciężar ciała");
            Slider("Szybkość ciała", ref t.bodyResponse, 2f, 15f);
            Slider("Szybkość pod obciążeniem", ref t.strainedResponse, 1f, 15f);
            Slider("Tłumienie", ref t.damping, 0.1f, 1.5f);
            Slider("Tłumienie bez zapasu", ref t.unstableDamping, 0.05f, 1.5f);
            Slider("Maks. przyspieszenie", ref t.maxAcceleration, 1f, 20f);
            Slider("Czas reakcji [s]", ref t.reactionTime, 0f, 0.4f);
            Slider("Opadanie [m]", ref t.sag, 0f, 0.4f);
            Slider("Bujanie tułowia", ref t.torsoSwing, 0f, 3f);
            Slider("Otwieranie drzwi [°]", ref t.turnGain, 0f, 2000f);
            Slider("Obrót przy sięganiu [°]", ref t.reachTurn, 0f, 18f);
            Header("Biodra");
            t.hipStick = GUILayout.Toggle(t.hipStick, " Gałka bez przycisku przesuwa biodra");
            Slider("Zakres gałki [m]", ref t.hipRange, 0f, 0.4f);
            Slider("Automat bioder", ref t.hipAssist, 0f, 1f);
            Slider("Waga równowagi", ref t.residualWeight, 0f, 60f);
            Slider("Waga zasięgu", ref t.reachWeight, 0f, 3000f);
            Slider("Waga wysokości bioder", ref t.heightWeight, 0f, 4f);
            Slider("Tolerancja równowagi", ref t.residualTolerance, 0f, 0.3f);
            if (GUILayout.Button("Przywróć wartości startowe")) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new ClimberTuning()), t);
            if (GUILayout.Button("Skopiuj wartości do schowka")) GUIUtility.systemCopyBuffer = JsonUtility.ToJson(t, true);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void Header(string text) => GUILayout.Label("<b>" + text + "</b>", new GUIStyle(GUI.skin.label) { richText = true });

        static void Slider(string label, ref float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:0.###}", GUILayout.Width(185));
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
        }
    }
}
