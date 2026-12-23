using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The numbers of the holds are the same everywhere.</summary>
    [Category(Group.Holds)]
    public class HoldCatalogTests
    {
        static string Read(string path) => File.ReadAllText(Path.Combine(Application.dataPath, "..", path));

        static float[] Numbers(params string[] texts) => string.Join(" ", texts).Split(' ').Select(text => float.Parse(text, CultureInfo.InvariantCulture)).ToArray();

        static float[] Numbers(HoldSpec spec) =>
            new[] { spec.Data.Direction.x, spec.Data.Direction.y, spec.Data.Direction.z, spec.Data.Friction };

        [Test]
        public void EveryKindHasExactlyOneRow() =>
            Assert.That(HoldCatalog.All.Select(spec => spec.Kind), Is.EquivalentTo(Enum.GetValues(typeof(HoldKind))));

        [Test]
        public void PythonHasTheSameHolds()
        {
            string python = Read("docs/analiza/modele/chwyty.py");
            MatchCollection rows = Regex.Matches(python, @"(?m)^    ""(\w+)"": \(\(([^)]*)\), ([\d.]+), ([\d.]+)\)");
            Assert.That(rows.Select(row => row.Groups[1].Value), Is.EquivalentTo(HoldCatalog.All.Select(spec => spec.Kind.ToString())));
            foreach (Match row in rows)
            {
                HoldSpec spec = HoldCatalog.All.Single(one => one.Kind.ToString() == row.Groups[1].Value);
                Assert.That(Numbers(spec).Append(spec.ForHands ? spec.Data.HandCapacity : spec.Data.FootCapacity),
                    Is.EqualTo(Numbers(row.Groups[2].Value.Replace(",", ""), row.Groups[3].Value, row.Groups[4].Value)).Within(1e-5f), row.Value);
            }
            MatchCollection feet = Regex.Matches(python, @"(?m)^    ""(\w+)"": ([\d.]+),");
            Assert.That(feet.Select(row => (row.Groups[1].Value, Numbers(row.Groups[2].Value)[0])),
                Is.EquivalentTo(HoldCatalog.All.Where(spec => spec.ForHands).Select(spec => (spec.Kind.ToString(), spec.Data.FootCapacity))), "a foot on a hold for hands");
        }

        /// <summary>Rows: | `Kind` | name | group | (x, y, z) | friction | capacity of a hand | and of a foot | with a decimal comma and a dash for none.</summary>
        [Test]
        public void DocumentsShowTheSameHolds()
        {
            // The shorter rows of the second table are other uses of the same holds.
            string[][] rows = Read("docs/development/chwyty/README.md").Split('\n').Where(line => line.StartsWith("| `"))
                .Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray()).Where(row => row.Length > 8).ToArray();
            Assert.That(rows.Select(row => row[1].Trim('`')), Is.EquivalentTo(HoldCatalog.All.Select(spec => spec.Kind.ToString())));
            foreach (string[] row in rows)
            {
                HoldSpec spec = HoldCatalog.All.Single(one => one.Kind.ToString() == row[1].Trim('`'));
                Assert.That(row[2], Is.EqualTo(spec.Name));
                Assert.That(row[3], Is.EqualTo(((int)spec.Group).ToString()), row[1]);
                string numbers = string.Join(" ", row[4].Trim('(', ')').Replace(", ", " "), row[5], row[6], row[7]).Replace(',', '.').Replace('−', '-').Replace("–", "0");
                Assert.That(Numbers(numbers), Is.EqualTo(Numbers(spec).Append(spec.Data.HandCapacity).Append(spec.Data.FootCapacity)).Within(1e-5f), row[1]);
            }
        }

        [Test]
        public void TurnedSideHoldPushesTheOtherWay()
        {
            Assert.That(new HoldPlacement(HoldKind.Side, 0f, 0f).ToData().Direction.x, Is.EqualTo(1f).Within(1e-5f));
            HoldData turned = new HoldPlacement(HoldKind.Side, 0f, 0f, 180f).ToData();
            Assert.That(turned.Direction.x, Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(turned.Direction.z, Is.EqualTo(-0.3f).Within(1e-5f));
        }
    }
}
