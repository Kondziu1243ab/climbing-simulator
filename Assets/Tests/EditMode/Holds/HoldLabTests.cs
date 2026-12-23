using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The same trials for every type of hold in the catalogue. A new hold gets them without any more code.</summary>
    [Category(Group.Holds)]
    public class HoldLabTests
    {
        static readonly Tempo[] Tempos = { Tempo.Calm, Tempo.Race, Tempo.SlowRace };

        /// <summary>
        /// Holds that still fail on their boards, until the work on their group. The trials check that they do fail,
        /// so nobody forgets to take them off this list. The steep sloper: group 4.
        /// </summary>
        static readonly HoldKind[] Unfinished = { HoldKind.Sloper };

        static IEnumerable<HoldKind> Kinds => HoldCatalog.All.Select(spec => spec.Kind);
        static IEnumerable<HoldKind> ForHands => HoldCatalog.All.Where(spec => spec.Data.ForHands).Select(spec => spec.Kind);
        static IEnumerable<HoldKind> Finished => Kinds.Except(Unfinished);

        static IEnumerable<Ascent> ClimbsOf(HoldKind kind) => Tempos.Select(tempo => Ascents.Get(HoldLab.NameOf(kind), tempo));

        static string Read(params string[] path) => File.ReadAllText(Path.Combine(path.Prepend("..").Prepend(Application.dataPath).ToArray()));

        [OneTimeSetUp]
        public void ClimbEverythingOnce() => Ascents.Prepare(HoldLab.Boards.Select(board => board.Name), Tempos);

        [TestCaseSource(nameof(Kinds))]
        public void BoardIsClimbedInEveryTempo(HoldKind kind)
        {
            foreach (Ascent climb in ClimbsOf(kind)) Assert.That(climb.Report.ReachedTop, Is.EqualTo(!Unfinished.Contains(kind)), climb.ToString());
        }

        [TestCaseSource(nameof(Finished))]
        public void BodyStaysHealthyOnTheBoard(HoldKind kind)
        {
            foreach (Ascent climb in ClimbsOf(kind))
            {
                Assert.That(climb.Damage, Is.Null, climb.ToString());
                Assert.That(climb.BadJoint, Is.Null, climb.ToString());
                Assert.That(climb.JointJump, Is.LessThan(0.051f), climb.ToString());
                Assert.That(climb.ElbowThrows, Is.LessThanOrEqualTo(1), climb.ToString());
                // With both hands on one hold the elbows lean against the chest.
                Assert.That(climb.ElbowToTorso, Is.GreaterThan(HoldCatalog.Get(kind).Data.TwoHands ? 0.11f : 0.13f), climb.ToString());
            }
        }

        /// <summary>The best way to turn a hold is the one in which it pushes up. A painted square has no direction in the wall.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void HoldIsBestWhenItPushesUpAndWorstUpsideDown(HoldKind kind)
        {
            HoldTrial trial = HoldTrial.Get(kind);
            Vector3 direction = trial.Spec.Data.Direction;
            if (new Vector2(direction.x, direction.y).magnitude < 0.1f) Assert.Pass("no direction");
            int up = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) ? 2 : 0, down = up + HoldTrial.Turns / 2;
            Assert.That(trial.Dial[up], Is.LessThan(1.05f * trial.Dial.Min()), trial.ToString());
            Assert.That(trial.Dial[down], Is.GreaterThan(0.95f * trial.Dial.Max()), trial.ToString());
            // Above 1 everything is out of strength and the numbers come close together.
            Assert.That(trial.Dial[down], Is.GreaterThan((trial.Dial[up] < 1f ? 1.3f : 1.05f) * trial.Dial[up]), trial.ToString());
        }

        /// <summary>
        /// Holds of one group stand in the catalogue from the easiest. On a vertical wall, the main mode, the player has to feel every step.
        /// </summary>
        [Test]
        public void HandHoldsOfOneGroupGetHarderByAtLeastATenth()
        {
            foreach (IGrouping<HoldGroup, HoldTrial> group in HoldTrial.All.Where(trial => trial.Spec.Data.ForHands).GroupBy(trial => trial.Spec.Group))
                foreach ((HoldTrial easier, HoldTrial harder) in group.Zip(group.Skip(1), (easier, harder) => (easier, harder)))
                {
                    Assert.That(harder.OneHand, Is.GreaterThan(1.1f * easier.OneHand), $"{easier}\n{harder}");
                    Assert.That(harder.OneHandSteep, Is.GreaterThan(1.05f * easier.OneHandSteep), $"{easier}\n{harder}");
                }
        }

        [TestCaseSource(nameof(Finished))]
        public void BodyRestsWithoutTrembling(HoldKind kind)
        {
            HoldTrial trial = HoldTrial.Get(kind);
            Assert.That(trial.RestSpeed, Is.LessThan(0.005f), trial.ToString());
            Assert.That(trial.RestTremble, Is.Zero, trial.ToString());
            Assert.That(trial.SharedTremble, Is.EqualTo(trial.Spec.Data.TwoHands ? 0f : -1f), trial.ToString());
        }

        /// <summary>One hand on a hold that is upside down, on large footholds: when the picture shows a trouble, it is the hand.</summary>
        [TestCaseSource(nameof(ForHands))]
        public void BadHoldIsBlamedAndNotTheFeet(HoldKind kind)
        {
            HoldTrial trial = HoldTrial.Get(kind);
            // Under a hold that is upside down the body leans back, so the feet may really be closer to slipping.
            Assert.That(trial.BlamedFoot, Is.LessThan(0.2f), trial.ToString());
            bool goodAnyway = kind == HoldKind.Jug || kind == HoldKind.MiniJug;
            Assert.That(trial.BlamedHand, goodAnyway ? Is.LessThan(0.2f) : Is.GreaterThan(0.5f), trial.ToString());
        }

        /// <summary>The numbers in the card are those of the game, and the prefab is there.</summary>
        [TestCaseSource(nameof(Kinds))]
        public void HoldHasACardAndAShape(HoldKind kind)
        {
            HoldSpec spec = HoldCatalog.Get(kind);
            string row = Read("docs", "development", "chwyty", "README.md").Split('\n').Single(line => line.StartsWith($"| `{kind}`"));
            string card = Read("docs", "development", "chwyty", Regex.Match(row, @"\[karta\]\((.+?)\)").Groups[1].Value);
            Assert.That(card, Does.Contain($"**Kod:** `{kind}`"));
            Assert.That(card, Does.Match(@"\*\*Stan:\*\* w grze"));
            Vector3 direction = spec.Data.Direction;
            Assert.That(Cell(card, "Kierunek"), Is.EqualTo($"({Show(direction.x)}, {Show(direction.y)}, {Show(direction.z)})"));
            Assert.That(Cell(card, "Tarcie"), Is.EqualTo(Show(spec.Data.Friction, "0.0#")));
            Assert.That(Cell(card, "Siła"), Is.EqualTo(Show(spec.Data.Capacity, "0.0#") + " BW"));
            if (spec.Data.ForHands) Assert.That(Cell(card, "Dwie ręce"), Is.EqualTo(spec.Data.TwoHands ? "tak" : "nie"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab");
            Assert.That(prefab, Is.Not.Null);
            float width = prefab.GetComponentsInChildren<Renderer>().Max(part => part.transform.localScale.x);
            if (spec.Data.TwoHands) Assert.That(width, Is.GreaterThanOrEqualTo(0.12f), "two hands do not fit");
        }

        /// <summary>For the cards: Temp/dev-tests/hold-table.txt.</summary>
        [Test]
        public void TableOfAllHolds()
        {
            string folder = Path.Combine(Application.dataPath, "..", "Temp", "dev-tests");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "hold-table.txt"), HoldTrial.All.Select(trial => trial.ToString()).Concat(
                from trial in HoldTrial.All from tempo in Tempos select $"{trial.Spec.Kind,-12} {tempo.Name,-14} {Ascents.Get(HoldLab.NameOf(trial.Spec.Kind), tempo)}"));
        }

        static string Cell(string card, string name) => Regex.Match(card, $@"(?m)^\| {name} \| (.+?) \|").Groups[1].Value;

        static string Show(float value, string format = "0.##") => value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',').Replace('-', '−');
    }
}
