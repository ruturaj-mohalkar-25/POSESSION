using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Possession.Tests
{
    public class TutorialExitJumpTests
    {
        private SimulationMode previousMode;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            previousMode = Physics.simulationMode;
            Time.timeScale = 1;
            EventBus.Clear();
            yield return SceneManager.LoadSceneAsync("Tutorial");
            yield return null;
            foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
                enemy.MoveSpeed = 0f;
            Physics.simulationMode = SimulationMode.Script;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Physics.simulationMode = previousMode;
            Time.timeScale = 1;
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("ExitJumpCleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            EventBus.Clear();
        }

        [UnityTest]
        public IEnumerator WalkingIntoReadyExitCompletesTutorial()
        {
            Prepare(true, 18.2f);
            Traverse(false);
            Assert.That(GameManager.Instance.CurrentState, Is.EqualTo(LevelState.Complete));
            yield break;
        }

        [UnityTest]
        public IEnumerator JumpingAcrossReadyExitCompletesBeforeLeavingTheFloor()
        {
            Prepare(true, 16f);
            Traverse(true);
            var spirit = Object.FindFirstObjectByType<SpiritController>();
            Assert.That(GameManager.Instance.CurrentState, Is.EqualTo(LevelState.Complete),
                "A legal jump must not fly above the exit trigger and fall into the void. Position: " + spirit.transform.position);
            yield break;
        }

        [UnityTest]
        public IEnumerator UnfinishedExitDoesNotLetSpiritWalkOffTheMap()
        {
            Prepare(false, 18.2f);
            Traverse(false);
            var spirit = Object.FindFirstObjectByType<SpiritController>();
            Assert.That(GameManager.Instance.CurrentState, Is.EqualTo(LevelState.InProgress));
            Assert.That(spirit.GetComponent<Rigidbody>().position.y, Is.GreaterThan(-1f),
                "The unfinished tutorial must contain its player instead of letting the camera follow a fall.");
            yield break;
        }

        private static void Prepare(bool ready, float z)
        {
            var wall = Object.FindFirstObjectByType<BreakableWall>();
            Assert.That(wall, Is.Not.Null, "Tutorial wall exists in loaded scene: " + SceneManager.GetActiveScene().name);
            wall.TakeDamage(999);
            if (ready) Object.FindFirstObjectByType<Target>().OnHit();
            var spirit = Object.FindFirstObjectByType<SpiritController>();
            spirit.RestoreAt(new Vector3(4f, 1.05f, z));
            for (int i = 0; i < 20; i++) Step(spirit, Vector2.zero);
        }

        private static void Traverse(bool jump)
        {
            var spirit = Object.FindFirstObjectByType<SpiritController>();
            if (jump) spirit.RequestJump();
            for (int i = 0; i < 180 && GameManager.Instance.CurrentState == LevelState.InProgress; i++)
                Step(spirit, Vector2.up);
        }

        private static void Step(SpiritController spirit, Vector2 input)
        {
            typeof(SpiritController).GetField("moveInput", Private).SetValue(spirit, input);
            typeof(SpiritController).GetMethod("FixedUpdate", Private).Invoke(spirit, null);
            Physics.Simulate(.02f);
        }
    }
}
