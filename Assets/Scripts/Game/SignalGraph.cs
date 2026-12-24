using ClimbingSim.Core;
using UnityEngine;

namespace ClimbingSim.Game
{
    /// <summary>The last ten seconds in the developer view: the highest load, the lowest energy and the grace that is gone.</summary>
    sealed class SignalGraph
    {
        // One column of the picture for every fourth step of 0.01 s.
        const int Columns = 250, Rows = 60, EverySteps = 4;
        static readonly Color32 Background = new Color32(20, 22, 26, 230), Limit = new Color32(80, 84, 92, 255);
        static readonly Color32[] Colors = { new Color32(235, 235, 235, 255), new Color32(255, 215, 40, 255), new Color32(235, 50, 40, 255) };

        readonly float[,] values = new float[Colors.Length, Columns];
        readonly Color32[] pixels = new Color32[Columns * Rows];
        Texture2D picture;
        int next, count, steps;

        public void Clear() => next = count = steps = 0;

        public void Add(ClimberSimulation climber)
        {
            if (steps++ % EverySteps != 0) return;
            float use = 0f, energy = 1f;
            for (int i = 0; i < 4; i++)
            {
                use = Mathf.Max(use, climber.Use((Limb)i));
                energy = Mathf.Min(energy, climber.Energy((Limb)i));
            }
            values[0, next] = use;
            values[1, next] = energy;
            values[2, next] = climber.GraceUsed / climber.Tuning.grace;
            next = (next + 1) % Columns;
            count = Mathf.Min(count + 1, Columns);
        }

        public void Draw(float width)
        {
            if (Event.current.type == EventType.Repaint) Paint();
            Rect area = GUILayoutUtility.GetRect(width, Rows, GUILayout.ExpandWidth(false));
            if (picture != null) GUI.DrawTexture(area, picture);
            GUILayout.Label("Ostatnie 10 s: białe największe wykorzystanie, żółta najmniejsza energia, czerwona zużyta łaska. Kreska to 100%.");
        }

        void Paint()
        {
            if (picture == null) picture = new Texture2D(Columns, Rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            int limit = Row(1f);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = i / Columns == limit ? Limit : Background;
            for (int line = 0; line < Colors.Length; line++)
            {
                int last = -1;
                for (int k = 0; k < count; k++)
                {
                    int row = Row(values[line, (next - count + k + Columns) % Columns]), from = last < 0 ? row : last;
                    for (int y = Mathf.Min(from, row); y <= Mathf.Max(from, row); y++) pixels[y * Columns + Columns - count + k] = Colors[line];
                    last = row;
                }
            }
            picture.SetPixels32(pixels);
            picture.Apply();
        }

        // A bit of room above the limit, because a load can be higher for a moment.
        static int Row(float value) => Mathf.Clamp(Mathf.RoundToInt(value / 1.15f * (Rows - 1)), 0, Rows - 1);

        public void Dispose()
        {
            if (picture != null) Object.Destroy(picture);
        }
    }
}
