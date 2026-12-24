using System.Linq;
using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>Developer view: forces, centre of mass and sliders for every tuning value.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class TuningOverlay : MonoBehaviour
    {
        const float ForceScale = 0.8f, PanelWidth = 330f, ContentWidth = PanelWidth - 36f;
        /// <summary>On a wall with the clock the panel stands on the right, next to the way to the button. Part of the screen height, as in the HUD.</summary>
        const float RoomForWay = 0.17f;
        static readonly string[] LimbNames = { "Lewa ręka", "Prawa ręka", "Lewa noga", "Prawa noga" };
        static readonly Color Good = new Color(0.2f, 0.85f, 0.35f), Bad = new Color(0.9f, 0.15f, 0.1f);

        [SerializeField] Climber climber;
        [SerializeField] Material lineMaterial;
        [SerializeField] Material pointMaterial;
        [SerializeField] bool visible;

        readonly LineRenderer[] arrows = new LineRenderer[4];
        LineRenderer plumb;
        Transform centerOfMass;
        Vector2 scroll;
        string[] boardNames;
        int columns;
        readonly SignalGraph graph = new SignalGraph();
        int attempt;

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
            boardNames = climber.Boards.Select(board => board.name.Replace("Lab ", "")).ToArray();
            columns = Mathf.Clamp((int)ContentWidth / (boardNames.Max(name => name.Length) * 8 + 14), 1, 6);
        }

        void OnDestroy() => graph.Dispose();

        void FixedUpdate()
        {
            if (attempt != climber.Attempt) graph.Clear();
            attempt = climber.Attempt;
            // After a fall the graph stays: the last seconds show what has happened.
            if (climber.Simulation.Phase != ClimberPhase.Falling) graph.Add(climber.Simulation);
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

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            if (climber.Run != null)
            {
                if (visible) DrawPanel(new Rect(width - RoomForWay * height - PanelWidth, 32, PanelWidth, height - 64));
                return;
            }
            GUI.Label(new Rect(12, height - 48, width, 44),
                "LT / RT ręce, LB / RB nogi: przytrzymaj, celuj lewą gałką, puść żeby chwycić. Prawa gałka: rozejrzyj się.\n" +
                "Krzyżak lewo / prawo (B / N): zmiana planszy   Start (R): od nowa   Select (Tab): podgląd   Klawiatura: U I J K + WSAD");
            GUI.Label(new Rect(12, 8, width, 22), climber.Board.Title);
            if (climber.Simulation.Fall is FallReport fall)
                GUI.Label(new Rect(0f, 0.3f * height, width, 60f), $"<size=22><b>{FallText.Describe(fall)}</b></size>",
                    new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.UpperCenter, wordWrap = true });
            if (visible) DrawPanel(new Rect(12, 32, PanelWidth, height - 90));
        }

        void DrawPanel(Rect area)
        {
            ClimberSimulation sim = climber.Simulation;
            ClimberTuning t = climber.Tuning;
            GUILayout.BeginArea(area, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.BeginVertical(GUILayout.Width(ContentWidth));
            if (boardNames.Length > 1)
            {
                int chosen = GUILayout.SelectionGrid(climber.BoardIndex, boardNames, columns);
                if (chosen != climber.BoardIndex) climber.SelectBoard(chosen);
            }
            graph.Draw(ContentWidth);
            if (sim.LastSlip is FallReport slip) GUILayout.Label((sim.Fall.HasValue ? "Upadek. " : "Ostatnie wyślizgnięcie. ") + FallText.Describe(slip));
            else if (sim.Fall is FallReport fall) GUILayout.Label("Upadek. " + FallText.Describe(fall));
            for (int i = 0; i < 4; i++)
            {
                var limb = (Limb)i;
                GUILayout.Label(sim.State(limb) == LimbState.Planted
                    ? $"{LimbNames[i]}: siła {sim.Force(limb).magnitude:F2} BW, wykorzystanie {sim.Use(limb):P0}, jakość {sim.Quality(limb):F2}"
                    : LimbNames[i] + (sim.State(limb) == LimbState.Free ? ": wolna" : ": w ruchu"));
                EnergyBar(sim.Energy(limb));
            }
            GUILayout.Label("Pod celem: " + Aimed(sim));
            GUILayout.Label($"Brak równowagi {sim.Residual:F3}   Brak zapasu {sim.Wobble:F3}"
                + $"   Zużyta łaska {sim.GraceUsed:F2} z {t.grace:F1} s   Obrót {sim.Turn:F0}°"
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
            Slider("Ile równowagi kosztuje pchanie", ref t.pushLimit, 0.02f, 0.2f);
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
            Slider("Koszt zgiętej nogi", ref t.legEffort, 0f, 4f);
            Slider("Koszt zgiętej ręki pod ciężarem", ref t.armEffort, 0f, 4f);
            Slider("Miejsce między barkiem a dłonią [m]", ref t.armRoom, 0f, 0.5f);
            Slider("Waga miejsca dla ręki", ref t.armRoomWeight, 0f, 40f);
            Slider("Miejsce między biodrami a ścianą [m]", ref t.wallRoom, 0.2f, 0.5f);
            Slider("Waga miejsca przy ścianie", ref t.wallRoomWeight, 0f, 60f);
            Slider("Gotowość do ruchu", ref t.readyWeight, 0f, 16f);
            Slider("Tolerancja równowagi", ref t.residualTolerance, 0f, 0.3f);
            Header("Zmęczenie");
            t.fatigue = GUILayout.Toggle(t.fatigue, " Kończyny się męczą");
            Slider("Obciążenie bez zmęczenia", ref t.criticalLoad, 0.1f, 0.8f);
            Slider("Zapas sił [s]", ref t.reserve, 1f, 30f);
            Slider("Tempo odpoczynku", ref t.recovery, 0f, 10f);
            Header("Pośpiech");
            Slider("Siła świeżego chwytu", ref t.gripStart, 0.1f, 1f);
            Slider("Czas do pełnej siły [s]", ref t.gripTime, 0f, 1f);
            Slider("Zapas łaski [s]", ref t.grace, 0.2f, 3f);
            Slider("Powrót łaski", ref t.graceReturn, 0f, 1f);
            Slider("Najszybsza utrata łaski", ref t.graceSpeed, 1f, 5f);
            Header("Skok");
            Slider("Szybkość mięśni [m/s]", ref t.jumpSpeed, 4f, 16f);
            Slider("Zapas wysokości [m]", ref t.jumpSpare, 0f, 0.3f);
            Slider("Cena w siłach rąk", ref t.jumpCost, 0f, 1f);
            Slider("Prędkość celownika [m/s]", ref t.jumpAimSpeed, 0.5f, 5f);
            Slider("Magnes skoku [m]", ref t.jumpMagnet, 0f, 0.6f);
            Slider("Szybkość przysiadu [m/s²]", ref t.crouchAcceleration, 2f, 20f);
            Header("Odpadanie");
            t.canFall = GUILayout.Toggle(t.canFall, " Bez równowagi postać odpada");
            t.limbSlips = GUILayout.Toggle(t.limbSlips, " Najpierw puszcza kończyna, która nie wytrzymała");
            Slider("Ostatnia szansa [s]", ref t.lastChance, 0f, 0.8f);
            Header("Sygnały dla gracza");
            FeedbackSettings signals = climber.FeedbackSettings;
            signals.Tremble = GUILayout.Toggle(signals.Tremble, " Drżenie kończyny blisko granicy");
            signals.Slip = GUILayout.Toggle(signals.Slip, " Ślizganie kończyny, która jest powodem");
            signals.Sway = GUILayout.Toggle(signals.Sway, " Kołysanie bez zapasu równowagi");
            signals.Tired = GUILayout.Toggle(signals.Tired, " Zmęczenie: żółta kończyna, niższy bark");
            signals.Losing = GUILayout.Toggle(signals.Losing, " Odpada: czerwone ciało, czerwona kończyna");
            signals.Flash = GUILayout.Toggle(signals.Flash, " Błysk złapanego chwytu");
            signals.Outline = GUILayout.Toggle(signals.Outline, " Obrys następnego i zagrożonego chwytu");
            if (GUILayout.Button("Przywróć wartości startowe")) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new ClimberTuning()), t);
            if (GUILayout.Button("Skopiuj wartości do schowka")) GUIUtility.systemCopyBuffer = JsonUtility.ToJson(t, true);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        string Aimed(ClimberSimulation sim)
        {
            int hold = sim.Candidate >= 0 ? sim.Candidate : sim.OutOfReach;
            if (hold < 0) return "nic";
            HoldType type = climber.Board.Holds[hold].Type;
            string name = HoldCatalog.Get((HoldKind)System.Enum.Parse(typeof(HoldKind), type.name)).Name;
            return $"{name}, dłoń {type.handCapacity:F2} BW, stopa {type.footCapacity:F2} BW, tarcie {type.friction:F2}"
                + (sim.Candidate >= 0 ? $", jakość {sim.CandidateQuality:F2}" : ", poza zasięgiem");
        }

        static void EnergyBar(float energy)
        {
            Rect bar = GUILayoutUtility.GetRect(100f, 7f);
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            bar.width *= energy;
            GUI.color = Color.Lerp(Bad, Good, energy);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;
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
