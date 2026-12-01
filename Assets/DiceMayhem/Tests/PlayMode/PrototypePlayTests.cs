using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DiceMayhem.Tests
{
    // Teste la vraie scène et ses instances de prefabs, avec de vraies entrées du système Unity.
    public sealed class PrototypePlayTests : InputTestFixture
    {
        MayhemArena arena;
        Mouse mouse;

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("DiceMayhem");
            arena = Object.FindFirstObjectByType<MayhemArena>();
            Assert.That(arena, Is.Not.Null);
            yield return null;
        }

        [TearDown]
        public void ReleaseInput()
        {
            mouse = null;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator MouseAndFirstThreeFaces()
        {
            arena.Density = 0f;
            mouse = InputSystem.AddDevice<Mouse>();
            MayhemPlayer player = arena.Player;
            Vector3 start = player.Position;
            Assert.That(player.Face, Is.EqualTo(1));
            Assert.That(arena.Rig.View.orthographic, Is.True);

            yield return SetMouse(new Vector3(6, 0, 3), MouseButton.Right, MouseButton.Left);
            yield return new WaitForSeconds(.45f);
            Assert.That(Vector3.Distance(start, player.Position), Is.GreaterThan(.75f));
            Assert.That(Object.FindObjectsByType<MayhemShot>(FindObjectsSortMode.None).Length, Is.GreaterThan(0));
            yield return SetMouse(Vector3.zero);
            yield return null;

            yield return Face(2);
            Assert.That(player.transform.Find("Corps animé/Forme Berserker").gameObject.activeSelf, Is.True);
            yield return Face(3);
            Assert.That(player.transform.Find("Corps animé/Forme standard et Titan").gameObject.activeSelf, Is.True);
            Assert.That(player.transform.Find("Corps animé/Forme Berserker").gameObject.activeSelf, Is.False);
            Assert.That(arena.Rig.ZoomBonus, Is.Zero);

            yield return SetMouse(new Vector3(-2, 0, 2), MouseButton.Left);
            yield return new WaitForSeconds(.25f);
            Assert.That(Object.FindObjectsByType<MayhemEffect>(FindObjectsSortMode.None).Length, Is.GreaterThan(0));
            yield return SetMouse(Vector3.zero);
            yield return new WaitForSecondsRealtime(2.1f);
            Assert.That(Object.FindObjectsByType<MayhemEffect>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<MayhemShot>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ActiveClockAndBothEnemyPrefabs()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            GameObject debug = Object.FindFirstObjectByType<MayhemHud>().transform.Find("Debug · F1").gameObject;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
            yield return WaitUntil(() => debug.activeSelf, 2);

            // Les seuils de la horde sont réduits uniquement dans cette instance du test.
            Configure("shooterDelay", 0f);
            Configure("shooterShare", 0f);
            Configure("enemiesPerSecond", 10f);
            yield return new WaitForSeconds(.35f);
            Assert.That(arena.Enemies.Count, Is.GreaterThan(0));
            Assert.That(arena.Enemies[0].IsShooter, Is.False);

            Configure("shooterShare", 1f);
            yield return new WaitForSeconds(.4f);
            Assert.That(System.Linq.Enumerable.Any(arena.Enemies, enemy => enemy.IsShooter), Is.True);
            arena.Density = 0f;
            arena.Blast(Vector3.zero, 30f, 1000f, 0f);
            yield return null;
            Assert.That(arena.Knockouts, Is.GreaterThan(0));
            Assert.That(arena.Enemies, Is.Empty);

            Time.timeScale = 3f;
            yield return WaitUntil(() => arena.Die.Rolling, 8);
            float active = arena.Elapsed;
            int face = arena.Die.RevealedFace;
            Assert.That(active, Is.InRange(10f, 10.25f));
            Assert.That(Time.timeScale, Is.Zero);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(arena.Elapsed, Is.EqualTo(active));
            yield return WaitUntil(() => !arena.Die.Rolling, 2);
            Assert.That(arena.Player.Face, Is.EqualTo(face));
            Assert.That(Time.timeScale, Is.EqualTo(3f));
        }

        [UnityTest]
        public IEnumerator RemainingFacesAndTransformationCleanup()
        {
            arena.Density = 0f;
            mouse = InputSystem.AddDevice<Mouse>();
            MayhemPlayer player = arena.Player;

            yield return Face(4);
            yield return SetMouse(new Vector3(3, 0, 3), MouseButton.Left);
            yield return null;
            Assert.That(Object.FindObjectsByType<MayhemEffect>(FindObjectsSortMode.None).Length, Is.GreaterThan(2));
            yield return SetMouse(Vector3.zero);

            yield return Face(5);
            Assert.That(player.transform.Find("Corps animé/Forme Pinball").gameObject.activeSelf, Is.True);
            yield return SetMouse(new Vector3(12, 0, 0), MouseButton.Right);
            yield return new WaitForSeconds(.4f);
            yield return SetMouse(Vector3.zero);
            float momentum = player.Velocity.magnitude;
            yield return new WaitForSeconds(.12f);
            Assert.That(momentum, Is.GreaterThan(4f));
            Assert.That(player.Velocity.magnitude, Is.GreaterThan(momentum * .75f));

            yield return Face(6);
            Assert.That(System.Array.TrueForAll(player.Doubles.Copies, copy => copy.gameObject.activeSelf), Is.True);
            Assert.That(player.transform.Find("Corps animé/Forme Pinball").gameObject.activeSelf, Is.False);
            Vector3 ghostStart = player.Doubles.Copies[0].position;
            yield return SetMouse(new Vector3(-5, 0, 1), MouseButton.Right);
            yield return new WaitForSeconds(.53f);
            yield return SetMouse(Vector3.zero);
            Assert.That(Vector3.Distance(ghostStart, player.Doubles.Copies[0].position), Is.GreaterThan(.5f));

            yield return Face(7);
            Assert.That(arena.Rig.ZoomBonus, Is.GreaterThan(0f));
            Assert.That(System.Array.TrueForAll(player.Doubles.Copies, copy => !copy.gameObject.activeSelf), Is.True);
            yield return new WaitForSeconds(.28f);
            Assert.That(player.transform.Find("Corps animé").localScale.x, Is.GreaterThan(2f));

            yield return Face(8);
            Assert.That(arena.Rig.ZoomBonus, Is.Zero);
            yield return new WaitForSeconds(.5f);
            Assert.That(player.transform.Find("Corps animé").localScale.x, Is.InRange(.98f, 1.04f));
            Assert.That(Object.FindObjectsByType<MayhemEffect>(FindObjectsSortMode.None).Length, Is.GreaterThan(0));

            yield return Face(9);
            Vector3 from = player.Position;
            yield return SetMouse(arena.Clamp(from + new Vector3(4, 0, 3)), MouseButton.Left);
            yield return new WaitForSeconds(.09f);
            yield return SetMouse(Vector3.zero);
            Assert.That(Vector3.Distance(from, player.Position), Is.GreaterThan(2f));

            yield return Face(10);
            Assert.That(player.AbilityName, Does.StartWith("Jackpot · ").And.Contain(" + "));
        }

        [UnityTest]
        public IEnumerator HordeCapAndPoolReuse()
        {
            Configure("enemiesPerSecond", 380f);
            Configure("maximumPerSecond", 380f);
            yield return WaitUntil(() => arena.Enemies.Count == 280, 5);
            var firstWave = new System.Collections.Generic.HashSet<MayhemEnemy>(arena.Enemies);

            arena.Density = 0f;
            arena.Blast(Vector3.zero, 30f, 1000f, 0f);
            yield return null;
            Assert.That(arena.Knockouts, Is.EqualTo(280));

            arena.Density = 1f;
            yield return WaitUntil(() => arena.Enemies.Count >= 12, 2);
            foreach (MayhemEnemy enemy in arena.Enemies)
            {
                Assert.That(firstWave.Contains(enemy), Is.True);
                Assert.That(enemy.Alive, Is.True);
            }
        }

        IEnumerator Face(int expected)
        {
            Assert.That(arena.Die.ForceRoll(expected), Is.True);
            yield return WaitUntil(() => arena.Die.Rolling, 2);
            Assert.That(arena.Die.RevealedFace, Is.EqualTo(expected));
            Transform die = arena.Die.transform.Find("D10");
            Transform anchor = die.Find($"Face {expected:00}");
            TextMesh face = anchor.GetComponentInChildren<TextMesh>();
            Assert.That(face.text, Is.EqualTo(expected.ToString()));
            Assert.That(Vector3.Dot(anchor.forward, -arena.Rig.View.transform.forward), Is.GreaterThan(.999f));
            yield return WaitUntil(() => !arena.Die.Rolling, 2);
            Assert.That(arena.Player.Face, Is.EqualTo(expected));
        }

        IEnumerator SetMouse(Vector3 point, params MouseButton[] buttons)
        {
            // L'événement isolé est lu au prochain cycle d'entrée, juste avant le déplacement.
            Vector2 screen = arena.Rig.View.WorldToScreenPoint(point);
            var state = new MouseState { position = screen };
            foreach (MouseButton button in buttons)
                state = state.WithButton(button);

            InputSystem.QueueStateEvent(mouse, state);
            bool left = System.Array.IndexOf(buttons, MouseButton.Left) >= 0;
            bool right = System.Array.IndexOf(buttons, MouseButton.Right) >= 0;
            yield return WaitUntil(() => Mouse.current == mouse && mouse.position.ReadValue() == screen &&
                mouse.leftButton.isPressed == left && mouse.rightButton.isPressed == right, 2);
        }

        void Configure(string field, object value) =>
            typeof(MayhemArena).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(arena, value);

        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(condition(), Is.True, "Délai dépassé pendant une transition Unity.");
        }
    }
}
