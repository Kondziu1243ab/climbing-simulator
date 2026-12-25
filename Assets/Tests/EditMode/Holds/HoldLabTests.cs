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
    /// <summary>The same trials for every type of hold in the catalogue and for its other uses. A new hold gets them without any more code.</summary>
    [Category(Group.Holds)]
    public class HoldLabTests
    {
        static readonly Tempo[] Tempos = { Tempo.Calm, Tempo.Race, Tempo.SlowRace };
        /// <summary>Seconds in a whole climb. It used to be up to 11 on steep slopers.</summary>
        const float ElbowAcross = 2.5f;

        static IEnumerable<HoldKind> Kinds => HoldCatalog.All.Select(spec => spec.Kind);
        static IEnumerable<HoldUse> Uses => HoldLab.Uses;
        static IEnumerable<HoldUse> Upright => Uses.Where(use => !use.IsTurned);
        static IEnumerable<HoldUse> ForHands => Upright.Where(use => !use.OnFeet);
        static IEnumerable<HoldUse> ForFeet => Upright.Where(use => use.OnFeet);

        static IEnumerable<Ascent> ClimbsOf(HoldUse use) => Tempos.Select(tempo => Ascents.Get(use.Board, tempo));

        static string Read(params string[] path) => File.ReadAllText(Path.Combine(path.Prepend("..").Prepend(Application.dataPath).ToArray()));

        [OneTimeSetUp]
        public void ClimbEverythingOnce() => Ascents.Prepare(HoldLab.Boards.Select(board => board.Name), Tempos);

        [TestCaseSource(nameof(Uses))]
        public void BoardIsClimbedInEveryTempo(HoldUse use)
        {
            foreach (Ascent climb in ClimbsOf(use)) Assert.That(climb.Report.ReachedTop, climb.ToString());
        }

        [TestCaseSource(nameof(Uses))]
        public void BodyStaysHealthyOnTheBoard(HoldUse use)
        {
            foreach (Ascent climb in ClimbsOf(use))
            {
                Assert.That(climb.Damage, Is.Null, climb.ToString());
                Assert.That(climb.BadJoint, Is.Null, climb.ToString());
                Assert.That(climb.JointJump, Is.LessThan(0.053f), climb.ToString());
                Assert.That(climb.ElbowThrows, Is.LessThanOrEqualTo(2), climb.ToString());
                // On jugs never. On harder holds the body has to stand where it can hold on, and that may be on the wrong side of the hand.
                Assert.That(climb.ElbowAcross, Is.LessThan(ElbowAcross), climb.ToString());
                // With both hands on one hold the elbows lean against the chest.
                Assert.That(climb.ElbowToTorso, Is.GreaterThan(use.Spec.Data.TwoHands && !use.OnFeet ? 0.11f : 0.13f), climb.ToString());
            }
        }

        /// <summary>The best way to turn a hold is the one in which it pushes up. A painted square has no direction in the wall.</summary>
        [TestCaseSource(nameof(Upright))]
        public void HoldIsBestWhenItPushesUpAndWorstUpsideDown(HoldUse use)
        {
            HoldTrial trial = HoldTrial.Get(use);
            if (use.Push.magnitude < 0.1f) Assert.Pass("no direction");
            if (use.Spec.Data.Squeezed) Assert.Pass("no upside down, see PinchTests");
            int up = Mathf.Abs(use.Push.x) > Mathf.Abs(use.Push.y) ? 2 : 0, down = up + HoldTrial.Turns / 2;
            Assert.That(trial.Dial[up], Is.LessThan(1.05f * trial.Dial.Min()), trial.ToString());
            Assert.That(trial.Dial[down], Is.GreaterThan(0.95f * trial.Dial.Max()), trial.ToString());
            // Above 1 everything is out of strength and the numbers come close together.
            Assert.That(trial.Dial[down], Is.GreaterThan((trial.Dial[up] < 1f ? 1.3f : 1.05f) * trial.Dial[up]), trial.ToString());
        }

        /// <summary>
        /// Holds of one group stand in the catalogue from the easiest. On a vertical wall, the main mode, the player has to feel every step.
        /// </summary>
        [Test]
        public void HoldsOfOneGroupGetHarderByAtLeastATenth()
        {
            foreach (IGrouping<HoldGroup, HoldTrial> group in Uses.Where(use => use.IsType).Select(HoldTrial.Get).GroupBy(trial => trial.Use.Group))
                foreach ((HoldTrial easier, HoldTrial harder) in group.Zip(group.Skip(1), (easier, harder) => (easier, harder)))
                {
                    Assert.That(harder.OneHand, Is.GreaterThan(1.1f * easier.OneHand), $"{easier}\n{harder}");
                    Assert.That(harder.OneHandSteep, Is.GreaterThan(1.05f * easier.OneHandSteep), $"{easier}\n{harder}");
                }
        }

        /// <summary>The hand follows the direction of the hold, so a bad angle could twist the arm.</summary>
        [TestCaseSource(nameof(ForHands))]
        public void ArmsStayHealthyInEveryTurn(HoldUse use) => Assert.That(HoldTrial.Get(use).BadJoint, Is.Null);

        [TestCaseSource(nameof(Uses))]
        public void BodyRestsWithoutTrembling(HoldUse use)
        {
            HoldTrial trial = HoldTrial.Get(use);
            Assert.That(trial.RestSpeed, Is.LessThan(0.005f), trial.ToString());
            Assert.That(trial.RestTremble, Is.Zero, trial.ToString());
            Assert.That(trial.SharedTremble, Is.EqualTo(use.Spec.Data.TwoHands && !use.OnFeet ? 0f : -1f), trial.ToString());
        }

        /// <summary>One hand on a hold that is upside down, on large footholds: when the picture shows a trouble, it is the hand.</summary>
        [TestCaseSource(nameof(ForHands))]
        public void BadHoldIsBlamedAndNotTheFeet(HoldUse use)
        {
            HoldTrial trial = HoldTrial.Get(use);
            // Under a hold that is upside down the body leans back, so the feet may really be closer to slipping.
            Assert.That(trial.BlamedFoot, Is.LessThan(0.2f), trial.ToString());
            bool goodAnyway = use.Spec.Kind == HoldKind.Jug || use.Spec.Kind == HoldKind.MiniJug || use.Spec.Data.Squeezed;
            Assert.That(trial.BlamedHand, goodAnyway ? Is.LessThan(0.2f) : Is.GreaterThan(0.5f), trial.ToString());
        }

        /// <summary>The same hand suffers here because the feet have nothing to stand on. A painted square has no wrong way.</summary>
        [TestCaseSource(nameof(ForFeet))]
        public void BadFootholdIsBlamedAndNotTheHand(HoldUse use)
        {
            HoldTrial trial = HoldTrial.Get(use);
            Assert.That(trial.BlamedFoot, Is.GreaterThan(0.5f), trial.ToString());
            Assert.That(trial.BlamedHand, Is.LessThan(0.2f), trial.ToString());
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
            Assert.That(Cell(card, "Siła"), Is.EqualTo(Show(spec.ForHands ? spec.Data.HandCapacity : spec.Data.FootCapacity, "0.0#") + " BW"));
            if (spec.ForHands)
            {
                Assert.That(Cell(card, "Siła stopy"), Is.EqualTo(Show(spec.Data.FootCapacity, "0.0#") + " BW"));
                Assert.That(Cell(card, "Dwie ręce"), Is.EqualTo(spec.Data.TwoHands ? "tak" : "nie"));
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab");
            Assert.That(prefab, Is.Not.Null);
            float width = prefab.GetComponentsInChildren<Renderer>().Max(part => part.transform.localScale.x);
            if (spec.Data.TwoHands) Assert.That(width, Is.GreaterThanOrEqualTo(0.12f), "two hands do not fit");
        }

        /// <summary>A hold turned around or under a foot has the numbers of its type, so its card has only its results.</summary>
        [Test]
        public void OtherUseOfAHoldHasACard([ValueSource(nameof(Uses))] HoldUse use)
        {
            if (use.IsType) Assert.Pass("checked with its type");
            string row = Read("docs", "development", "chwyty", "README.md").Split('\n').Single(line => line.StartsWith($"| `{use.Name}`"));
            string card = Read("docs", "development", "chwyty", Regex.Match(row, @"\[karta\]\((.+?)\)").Groups[1].Value);
            Assert.That(card, Does.Contain($"`{use.Name}`"));
            Assert.That(card, Does.Match(@"\*\*Stan:\*\* w grze"));
        }

        /// <summary>For the cards: Temp/dev-tests/hold-table.txt.</summary>
        [Test]
        public void TableOfAllHolds()
        {
            string folder = Path.Combine(Application.dataPath, "..", "Temp", "dev-tests");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "hold-table.txt"), HoldTrial.All.Select(trial => trial.ToString()).Concat(
                from trial in HoldTrial.All from tempo in Tempos select $"{trial.Use.Name,-14} {tempo.Name,-14} {Ascents.Get(trial.Use.Board, tempo)}"));
        }

        static string Cell(string card, string name) => Regex.Match(card, $@"(?m)^\| {name} \| (.+?) \|").Groups[1].Value;

        static string Show(float value, string format = "0.##") => value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',').Replace('-', '−');
    }
}
