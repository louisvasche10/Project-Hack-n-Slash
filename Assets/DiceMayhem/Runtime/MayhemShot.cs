using UnityEngine;
using UnityEngine.Pool;

namespace DiceMayhem
{
    // Un test de segment évite qu'un tir rapide traverse une cible entre deux images.
    public sealed class MayhemShot : MonoBehaviour
    {
        [SerializeField] Renderer core;
        [SerializeField] TrailRenderer trail;
        [SerializeField, Min(.1f)] float lifetime = 1.8f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock paint;
        MayhemArena arena;
        IObjectPool<MayhemShot> pool;
        Vector3 velocity;
        float life, damage;
        bool hostile;

        public float Lifetime => lifetime;

        public void Launch(MayhemArena owner, IObjectPool<MayhemShot> originPool, Vector3 origin,
            Vector3 direction, Color color, float speed, float power, bool incoming)
        {
            arena = owner;
            pool = originPool;
            velocity = direction.normalized * speed;
            damage = power;
            hostile = incoming;
            life = lifetime;
            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            paint ??= new MaterialPropertyBlock();
            paint.SetColor(BaseColor, color * 2f);
            core.SetPropertyBlock(paint);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            gameObject.SetActive(true);
            trail.Clear();
        }

        void Update()
        {
            if (!arena.Active)
                return;

            float dt = Time.deltaTime;
            Vector3 start = transform.position;
            Vector3 end = start + velocity * dt;
            if (hostile)
            {
                Vector3 point = arena.Player.transform.position + Vector3.up * .65f;
                if (Along(start, end, point, arena.Player.ContactRadius + .15f) <= 1f)
                {
                    arena.Player.Hurt(damage, hostileProjectile: true);
                    pool.Release(this);
                    return;
                }
            }
            else
            {
                MayhemEnemy target = null;
                float firstHit = 2f;
                foreach (MayhemEnemy enemy in arena.Enemies)
                {
                    if (!enemy.Alive)
                        continue;

                    float hit = Along(start, end, enemy.transform.position + Vector3.up * .65f, .66f);
                    if (hit < firstHit)
                    {
                        firstHit = hit;
                        target = enemy;
                    }
                }
                if (target != null)
                {
                    target.Hit(damage, velocity.normalized * 8f);
                    arena.Ring(target.transform.position, 1.25f, trail.startColor, .23f);
                    pool.Release(this);
                    return;
                }
            }

            transform.position = end;
            if ((life -= dt) <= 0f)
                pool.Release(this);
        }

        static float Along(Vector3 start, Vector3 end, Vector3 point, float radius)
        {
            Vector3 span = end - start;
            float t = Mathf.Clamp01(Vector3.Dot(point - start, span) / Mathf.Max(.000001f, span.sqrMagnitude));
            return (point - start - t * span).sqrMagnitude <= radius * radius ? t : 2f;
        }
    }
}
