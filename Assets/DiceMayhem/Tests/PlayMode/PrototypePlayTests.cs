using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DiceMayhem.Tests
{
    // Teste la vraie scène et ses instances de prefabs, avec de vraies entrées du système Unity.
    public sealed class PrototypePlayTests : InputTestFixture
    {
        MayhemArena arena;
        Mouse mouse;

        // Charge la scène depuis le corps du test, après l'installation du système d'entrée isolé.
        IEnumerator OpenScene()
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
            yield return OpenScene();
            arena.Density = 0f;
            mouse = InputSystem.AddDevice<Mouse>();
            MayhemPlayer player = arena.Player;
            Vector3 start = player.Position;
            Assert.That(player.Face, Is.EqualTo(1));
            Assert.That(arena.Rig.View.orthographic, Is.True);

            yield return SetMouse(new Vector3(6, 0, 3), MouseButton.Right);
            yield return new WaitForSeconds(.45f);
            Assert.That(Vector3.Distance(start, player.Position), Is.GreaterThan(.75f));
            Assert.That(Object.FindObjectsByType<MayhemShot>(FindObjectsSortMode.None), Is.Empty);
            yield return SetMouse(player.Position - Vector3.forward * 6f);
            MayhemEnemy target = PlaceFrozenEnemy(player.Position + Vector3.forward * 7f);
            yield return WaitUntil(() => !target.Alive, 2);

            yield return Face(2);
            Assert.That(player.transform.Find("Corps animé/Forme Berserker").gameObject.activeSelf, Is.True);
            yield return Face(3);
            Assert.That(player.transform.Find("Corps animé/Forme standard et Titan").gameObject.activeSelf, Is.True);
            Assert.That(player.transform.Find("Corps animé/Forme Berserker").gameObject.activeSelf, Is.False);
            Assert.That(arena.Rig.ZoomBonus, Is.Zero);

            MayhemEnemy gravityTarget = PlaceFrozenEnemy(player.Position + Vector3.forward * 6f);
            yield return WaitUntil(() => !gravityTarget.Alive, 2);
            yield return new WaitForSecondsRealtime(2.1f);
            Assert.That(Object.FindObjectsByType<MayhemEffect>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<MayhemShot>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ActiveClockAndBothEnemyPrefabs()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            yield return OpenScene();
            GameObject debug = Object.FindFirstObjectByType<MayhemHud>().transform.Find("Debug · F1").gameObject;
            // Traite l'appui dans le système de test, même quand l'éditeur batch est sans focus.
            Press(keyboard.f1Key);
            InputSystem.Update();
            Assert.That(debug.activeSelf, Is.True, "F1 doit ouvrir le panneau de playtest.");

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
            yield return OpenScene();
            arena.Density = 0f;
            mouse = InputSystem.AddDevice<Mouse>();
            MayhemPlayer player = arena.Player;

            yield return Face(4);
            MayhemEnemy chainTarget = PlaceFrozenEnemy(player.Position + Vector3.forward * 7f);
            yield return WaitUntil(() => !chainTarget.Alive, 2);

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

            yield return Face(10);
            Assert.That(player.AbilityName, Does.StartWith("Jackpot · ").And.Contain(" + "));
        }

        [UnityTest]
        public IEnumerator CopiesAimFromTheirOwnPositions()
        {
            yield return OpenScene();
            arena.Density = 0f;
            yield return Face(6);
            MayhemPlayer player = arena.Player;
            MayhemEnemy left = PlaceFrozenEnemy(player.Position + new Vector3(-5, 0, -1));
            MayhemEnemy right = PlaceFrozenEnemy(player.Position + new Vector3(6, 0, -1));

            yield return WaitUntil(() => Object.FindObjectsByType<MayhemShot>(FindObjectsSortMode.None).Length == 4, 1);
            Transform leftCopy = player.Doubles.Copies[0];
            Transform rightCopy = player.Doubles.Copies[2];
            Assert.That(Vector3.Dot(player.Facing.forward, (left.transform.position - player.Position).normalized), Is.GreaterThan(.99f));
            Assert.That(Vector3.Dot(leftCopy.forward, (left.transform.position - leftCopy.position).normalized), Is.GreaterThan(.99f));
            Assert.That(Vector3.Dot(rightCopy.forward, (right.transform.position - rightCopy.position).normalized), Is.GreaterThan(.99f));
        }

        [UnityTest]
        public IEnumerator SwordSweepsWithoutMovingThePlayer()
        {
            yield return OpenScene();
            arena.Density = 0f;
            yield return Face(9);
            MayhemPlayer player = arena.Player;
            Vector3 start = player.Position;
            Assert.That(player.AbilityName, Is.EqualTo("Épée orbitale"));
            Assert.That(player.Sword.GetComponent<MeshFilter>().sharedMesh.bounds.max.z, Is.EqualTo(3.8f).Within(.02f));
            Assert.That(player.Sword.gameObject.activeSelf, Is.False);

            // Une cible résiste à un coup, mais doit tomber au deuxième tour de lame.
            MayhemEnemy sturdy = PlaceFrozenEnemy(start + Vector3.right * 2.8f, 55f);
            MayhemEnemy otherSide = PlaceFrozenEnemy(start - Vector3.right * 3f);
            MayhemEnemy distant = PlaceFrozenEnemy(start + Vector3.forward * 5f);
            yield return WaitUntil(() => player.Sword.gameObject.activeSelf, 1);
            Quaternion initialRotation = player.Sword.transform.rotation;
            yield return WaitUntil(() => !otherSide.Alive, 1);
            Assert.That(Quaternion.Angle(initialRotation, player.Sword.transform.rotation), Is.GreaterThan(10f));
            yield return WaitUntil(() => !player.Sword.gameObject.activeSelf, 1);
            Assert.That(sturdy.Alive, Is.True);
            yield return WaitUntil(() => !sturdy.Alive, 2);
            Assert.That(distant.Alive, Is.True);
            Assert.That(player.Position, Is.EqualTo(start));

            yield return Face(1);
            Assert.That(player.Sword.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator HordeCapAndPoolReuse()
        {
            yield return OpenScene();
            Configure("enemiesPerSecond", 380f);
            Configure("maximumPerSecond", 380f);
            yield return WaitUntil(() => arena.Enemies.Count == 280, 5);
            var firstWave = new System.Collections.Generic.HashSet<MayhemEnemy>(arena.Enemies);
            int previousKnockouts = arena.Knockouts;

            arena.Density = 0f;
            arena.Blast(Vector3.zero, 30f, 1000f, 0f);
            yield return null;
            Assert.That(arena.Knockouts, Is.EqualTo(previousKnockouts + 280));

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
            // Injecte la souris de test directement pour que le focus du Game View n'affecte pas les commandes.
            Vector2 screen = arena.Rig.View.WorldToScreenPoint(point);
            var state = new MouseState { position = screen };
            foreach (MouseButton button in buttons)
                state = state.WithButton(button);

            InputState.Change(mouse, state);
            bool right = System.Array.IndexOf(buttons, MouseButton.Right) >= 0;
            yield return WaitUntil(() => Mouse.current == mouse && mouse.position.ReadValue() == screen &&
                !mouse.leftButton.isPressed && mouse.rightButton.isPressed == right, 2);
        }

        void Configure(string field, object value) =>
            typeof(MayhemArena).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(arena, value);

        // Utilise le vrai réservoir de la partie pour placer des cibles immobiles et reproductibles.
        MayhemEnemy PlaceFrozenEnemy(Vector3 position, float? resistance = null)
        {
            var pool = (ObjectPool<MayhemEnemy>)typeof(MayhemArena)
                .GetField("runners", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(arena);
            MayhemEnemy enemy = pool.Get();
            FieldInfo field = typeof(MayhemEnemy).GetField("resistance", BindingFlags.NonPublic | BindingFlags.Instance);
            object original = field.GetValue(enemy);
            if (resistance.HasValue)
                field.SetValue(enemy, resistance.Value);
            enemy.Spawn(arena, position);
            field.SetValue(enemy, original);
            enemy.Freeze(30f);
            ((List<MayhemEnemy>)arena.Enemies).Add(enemy);
            return enemy;
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < end)
                yield return null;
            Assert.That(condition(), Is.True, "Délai dépassé pendant une transition Unity.");
        }
    }
}
