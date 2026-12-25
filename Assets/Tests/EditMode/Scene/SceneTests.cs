using System.Collections.Generic;
using System.Linq;
using ClimbingSim.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClimbingSim.Core.Tests
{
    /// <summary>The scenes are built copies of the layouts in Core. An old copy would play differently from the tested boards.</summary>
    [Category(Group.Scene)]
    public class SceneTests
    {
        [Test]
        public void TestBoardsSceneMatchesTheLayouts() => AssertBoards("TestBoards", BoardLayouts.All);

        [Test]
        public void HoldLabSceneMatchesTheCatalogue() => AssertBoards("HoldLab", HoldLab.Boards);

        static IEnumerable<string> WallNames => Walls.All.Select(wall => wall.Name);

        [TestCaseSource(nameof(WallNames))]
        public void SceneOfAWallMatchesItsLayout(string name) => AssertBoards(name, new[] { Walls.Get(name) });

        /// <summary>The game starts with the first scene. A wall that is not on this list would be missing in a finished game.</summary>
        [Test]
        public void GameHasEveryWallAndStartsWithTheFirst()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.That(scenes.Take(Walls.All.Count), Is.EqualTo(WallNames.Select(name => $"Assets/Scenes/{name}.unity")), "run Climbing > Rebuild Walls");
        }

        static void AssertBoards(string name, IReadOnlyList<BoardLayout> layouts)
        {
            string path = $"Assets/Scenes/{name}.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Board[] boards = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Board>()).ToArray();
                Climber climber = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Climber>()).Single();
                Assert.That(climber.Boards.Select(board => board.name), Is.EqualTo(layouts.Select(layout => layout.Name)),
                    "run Climbing > Rebuild");
                Assert.That(boards.Length, Is.EqualTo(layouts.Count));
                AssertSolid(scene.GetRootGameObjects().Single(root => root.name == "Ground").transform, "the ground must stop a falling body");
                foreach (BoardLayout layout in layouts)
                {
                    Board board = boards.Single(candidate => candidate.name == layout.Name);
                    Assert.That(board.Title, Is.EqualTo(layout.Title));
                    AssertSolid(board.transform.Find("Wall"), $"{layout.Name}: a falling body must not go through the wall");
                    Assert.That(board.GetComponentsInChildren<Hold>().SelectMany(hold => hold.GetComponentsInChildren<Collider>()), Is.Empty, $"{layout.Name}: a falling body would get stuck on a hold");
                    Assert.That(Vector3.Distance(board.Up, layout.Up), Is.LessThan(1e-4f), $"{layout.Name}: overhang");
                    List<HoldData> expected = layout.Data(), actual = board.ReadHolds();
                    Assert.That(actual.Count, Is.EqualTo(expected.Count), layout.Name);
                    for (int i = 0; i < expected.Count; i++) AssertSame(actual[i], expected[i], $"{layout.Name}, hold {i}");
                    Assert.That(board.StartIndices(), Is.EqualTo(layout.Start), layout.Name);
                    Assert.That(board.Finish, Is.EqualTo(layout.Finish), layout.Name);
                }
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(HoldKind.Edge, 135f, 15f), TestCase(HoldKind.Side, 180f, 30f), TestCase(HoldKind.Sloper, -45f, 0f)]
        public void TurnedHoldInTheSceneMatchesItsData(HoldKind kind, float rotation, float overhang)
        {
            var board = new GameObject("board").AddComponent<Board>();
            try
            {
                board.transform.SetPositionAndRotation(new Vector3(3f, 1f, 2f), Quaternion.Euler(-overhang, 0f, 0f));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Holds/{kind}.prefab");
                Transform hold = Object.Instantiate(prefab, board.transform).transform;
                hold.localPosition = new Vector3(0.3f, 1.2f, 0f);
                hold.localRotation = Quaternion.Euler(0f, 0f, rotation);
                AssertSame(board.ReadHolds()[0], new HoldPlacement(kind, 0.3f, 1.2f, rotation).ToData(), kind.ToString());
            }
            finally
            {
                Object.DestroyImmediate(board.gameObject);
            }
        }

        /// <summary>Solid from the same place where it is drawn.</summary>
        static void AssertSolid(Transform box, string why)
        {
            Assert.That(box, Is.Not.Null, why);
            Assert.That(box.TryGetComponent(out BoxCollider collider), Is.True, why);
            Assert.That(collider.enabled && !collider.isTrigger, Is.True, why);
            Assert.That(Vector3.Distance(collider.size, Vector3.one) + collider.center.magnitude, Is.LessThan(1e-3f), why);
        }

        static void AssertSame(HoldData actual, HoldData expected, string what)
        {
            Assert.That(Vector3.Distance(actual.Position, expected.Position), Is.LessThan(1e-3f), $"{what}: position");
            Assert.That(Vector3.Distance(actual.Direction, expected.Direction), Is.LessThan(1e-3f), $"{what}: direction");
            Assert.That(actual.Friction, Is.EqualTo(expected.Friction), $"{what}: friction");
            Assert.That(actual.HandCapacity, Is.EqualTo(expected.HandCapacity), $"{what}: capacity of a hand");
            Assert.That(actual.FootCapacity, Is.EqualTo(expected.FootCapacity), $"{what}: capacity of a foot");
            Assert.That(actual.TwoHands, Is.EqualTo(expected.TwoHands), $"{what}: room for two hands");
            Assert.That(actual.Squeezed, Is.EqualTo(expected.Squeezed), $"{what}: squeezed");
        }
    }
}
