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
    /// <summary>The scene is a built copy of BoardLayouts. An old copy would play differently from the tested boards.</summary>
    public class SceneTests
    {
        const string ScenePath = "Assets/Scenes/TestBoards.unity";

        [Test]
        public void SceneContainsEveryBoardFromTheLayouts()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                Board[] boards = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Board>()).ToArray();
                Climber climber = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Climber>()).Single();
                Assert.That(climber.Boards.Select(board => board.name), Is.EqualTo(BoardLayouts.All.Select(layout => layout.Name)),
                    "run Climbing > Rebuild Test Boards");
                Assert.That(boards.Length, Is.EqualTo(BoardLayouts.All.Count));
                foreach (BoardLayout layout in BoardLayouts.All)
                {
                    Board board = boards.Single(candidate => candidate.name == layout.Name);
                    Assert.That(board.Title, Is.EqualTo(layout.Title));
                    Assert.That(Vector3.Distance(board.Up, layout.Up), Is.LessThan(1e-4f), $"{layout.Name}: overhang");
                    List<HoldData> expected = layout.Data(), actual = board.ReadHolds();
                    Assert.That(actual.Count, Is.EqualTo(expected.Count), layout.Name);
                    for (int i = 0; i < expected.Count; i++) AssertSame(actual[i], expected[i], $"{layout.Name}, hold {i}");
                    Assert.That(board.StartIndices(), Is.EqualTo(BoardLayouts.Start), layout.Name);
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

        static void AssertSame(HoldData actual, HoldData expected, string what)
        {
            Assert.That(Vector3.Distance(actual.Position, expected.Position), Is.LessThan(1e-3f), $"{what}: position");
            Assert.That(Vector3.Distance(actual.Direction, expected.Direction), Is.LessThan(1e-3f), $"{what}: direction");
            Assert.That(actual.Friction, Is.EqualTo(expected.Friction), $"{what}: friction");
            Assert.That(actual.Capacity, Is.EqualTo(expected.Capacity), $"{what}: capacity");
            Assert.That(actual.ForHands, Is.EqualTo(expected.ForHands), $"{what}: limb");
        }
    }
}
