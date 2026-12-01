using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace DiceMayhem
{
    // Porte l'état de la partie, la progression de la horde et les réservoirs d'objets temporaires.
    [DefaultExecutionOrder(-100)]
    public sealed class MayhemArena : MonoBehaviour
    {
        [Header("Scène")]
        [SerializeField] MayhemPlayer player;
        [SerializeField] MayhemDie die;
        [SerializeField] MayhemCamera rig;
        [SerializeField] Transform enemyRoot, shotRoot, effectRoot;
        [SerializeField, Min(4), Tooltip("Rayon jouable en mètres autour du centre de l'arène.")] float radius = 17f;
        [Header("Horde")]
        [SerializeField] MayhemEnemy runner, shooter;
        [SerializeField, Min(1), Tooltip("Nombre maximal de créatures présentes simultanément.")] int maximumEnemies = 280;
        [SerializeField, Min(.1f)] float enemiesPerSecond = 3.5f;
        [SerializeField, Min(0), Tooltip("Augmentation de la cadence après chaque minute active.")] float growthPerMinute = 8f;
        [SerializeField, Min(1)] float maximumPerSecond = 23f;
        [SerializeField, Min(0)] float shooterDelay = 12f;
        [SerializeField, Range(0, 1), Tooltip("Probabilité de choisir une sentinelle après son délai d'apparition.")] float shooterShare = .21f;
        [Header("Effets")]
        [SerializeField] MayhemShot projectile;
        [SerializeField] MayhemEffect ring, bolt, echo, ice;

        readonly List<MayhemEnemy> enemies = new();
        ObjectPool<MayhemEnemy> runners, shooters;
        ObjectPool<MayhemShot> shots;
        readonly Dictionary<MayhemEffect, ObjectPool<MayhemEffect>> effects = new();
        float spawnCredit;

        public IReadOnlyList<MayhemEnemy> Enemies => enemies;
        public MayhemPlayer Player => player;
        public MayhemCamera Rig => rig;
        public MayhemDie Die => die;
        public float Elapsed { get; private set; }
        public int Knockouts { get; private set; }
        public bool Active => player.Health > 0 && !die.Rolling;
        public float Density { get; set; } = 1f;

        void Awake()
        {
            runners = MakePool(runner, enemyRoot, maximumEnemies);
            shooters = MakePool(shooter, enemyRoot, maximumEnemies);
            shots = MakePool(projectile, shotRoot, 256);
            foreach (MayhemEffect effect in new[] { ring, bolt, echo, ice })
                effects.Add(effect, MakePool(effect, effectRoot, 64));
        }

        // Les objets sortent inactifs du pool pour recevoir leur position et leur état avant affichage.
        ObjectPool<T> MakePool<T>(T prefab, Transform parent, int limit) where T : Component =>
            new(() => Instantiate(prefab, parent), null, item => item.gameObject.SetActive(false),
                item => Destroy(item.gameObject), true, 16, limit);

        void Update()
        {
            if (!Active)
                return;

            float dt = Time.deltaTime;
            Elapsed += dt;
            die.Advance(dt);
            if (!Active)
                return;

            float rate = Mathf.Min(maximumPerSecond, enemiesPerSecond + growthPerMinute * Elapsed / 60f);
            spawnCredit = Mathf.Min(8f, spawnCredit + dt * rate * Density);
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                MayhemEnemy enemy = enemies[i];
                if (enemy.Step(dt))
                    continue;

                enemies[i] = enemies[enemies.Count - 1];
                enemies.RemoveAt(enemies.Count - 1);
                (enemy.IsShooter ? shooters : runners).Release(enemy);
                Knockouts++;
            }

            while (spawnCredit >= 1f && enemies.Count < maximumEnemies)
            {
                spawnCredit--;
                bool ranged = Elapsed >= shooterDelay && Random.value < shooterShare;
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 edge = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                MayhemEnemy enemy = (ranged ? shooters : runners).Get();
                enemy.Spawn(this, edge * (radius - .6f));
                enemies.Add(enemy);
            }
        }

        public Vector3 Clamp(Vector3 position, float margin = .5f) =>
            Vector3.ClampMagnitude(new Vector3(position.x, 0f, position.z), Mathf.Max(0, radius - margin));

        // Le choix se fait dans la liste active, sans collider ni allocation par cible.
        public MayhemEnemy Nearest(Vector3 point, float range, HashSet<MayhemEnemy> excluded = null)
        {
            MayhemEnemy closest = null;
            float best = range * range;
            foreach (MayhemEnemy enemy in enemies)
            {
                if (!enemy.Alive || (excluded != null && excluded.Contains(enemy)))
                    continue;

                float distance = (enemy.transform.position - point).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    closest = enemy;
                }
            }
            return closest;
        }

        public void Blast(Vector3 center, float range, float damage, float push)
        {
            foreach (MayhemEnemy enemy in enemies)
            {
                Vector3 away = enemy.transform.position - center;
                if (away.sqrMagnitude <= range * range)
                    enemy.Hit(damage, away.normalized * push);
            }
        }

        public void Fire(Vector3 origin, Vector3 direction, Color color, float speed, float damage, bool hostile = false)
        {
            MayhemShot shot = shots.Get();
            shot.Launch(this, shots, origin, direction, color, speed, damage, hostile);
        }

        void Effect(MayhemEffect prefab, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float life)
        {
            ObjectPool<MayhemEffect> pool = effects[prefab];
            pool.Get().Show(pool, position, rotation, scale, color, life);
        }

        public void Ring(Vector3 center, float size, Color color, float life = .36f) =>
            Effect(ring, center + Vector3.up * .10f, Quaternion.identity, new Vector3(size, 1, size), color, life);

        public void Portal(Vector3 center, Vector3 direction, float size, Color color) =>
            Effect(ring, center + Vector3.up * size, Quaternion.LookRotation(direction) * Quaternion.Euler(90, 0, 0),
                new Vector3(size, 1, size), color, .43f);

        public void Bolt(Vector3 from, Vector3 to, Color color)
        {
            Vector3 segment = to - from;
            if (segment.sqrMagnitude > .0001f)
                Effect(bolt, (from + to) * .5f, Quaternion.LookRotation(segment),
                    new Vector3(1, 1, segment.magnitude), color, .17f);
        }

        public void Echo(Vector3 point, Quaternion rotation, Color color) =>
            Effect(echo, point, rotation, Vector3.one, color, .30f);

        public void Ice(Vector3 point, float size, Color color) =>
            Effect(ice, point, Quaternion.Euler(0, Random.Range(0, 360), 0), Vector3.one * size, color, 1.15f);
    }
}
