using UnityEngine;

namespace DiceMayhem
{
    // Les deux archétypes partagent le déplacement, le gel et le recul. Chaque prefab règle sa propre pression.
    public sealed class MayhemEnemy : MonoBehaviour
    {
        [Header("Archétype")]
        [SerializeField] bool shooter;
        [SerializeField, Min(.1f)] float speed = 3f, resistance = 20f, size = 1f;
        [SerializeField, Range(0, .8f), Tooltip("Écart de vitesse tiré au hasard lors de chaque apparition.")] float variation = .2f;
        [SerializeField, Min(.1f)] float contactDamage = 9f;
        [SerializeField, Min(1f)] float standOff = 7f;
        [SerializeField, Min(.1f)] float fireDelay = 2.4f, shotSpeed = 8f;
        [Header("Silhouette")]
        [SerializeField] Transform body;
        [SerializeField] Renderer shell;
        [SerializeField] Color tint = new(1f, .22f, .35f);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color FrozenTint = new(.35f, .9f, 1f);
        MaterialPropertyBlock paint;
        MayhemArena arena;
        Vector3 momentum;
        float health, freeze, fire, pace, hitTime, phase;

        public bool IsShooter => shooter;
        public bool Alive => health > 0f;
        public uint SpawnVersion { get; private set; }

        public void Spawn(MayhemArena owner, Vector3 point)
        {
            // Une créature recyclée constitue une nouvelle cible pour le balayage en cours.
            SpawnVersion++;
            arena = owner;
            transform.SetPositionAndRotation(point, Quaternion.identity);
            transform.localScale = Vector3.one * size;
            body.localPosition = Vector3.zero;
            body.localScale = Vector3.one;
            momentum = Vector3.zero;
            freeze = hitTime = 0f;
            health = resistance;
            pace = speed * Random.Range(1f - variation, 1f + variation);
            phase = Random.Range(0f, 6.28f);
            fire = Random.Range(.35f, fireDelay);
            SetTint(tint);
            gameObject.SetActive(true);
        }

        void SetTint(Color color)
        {
            paint ??= new MaterialPropertyBlock();
            paint.SetColor(BaseColor, color);
            paint.SetColor(Emission, color * .25f);
            shell.SetPropertyBlock(paint);
        }

        // Le recul et le flottement sont visuels et cinématiques. Aucun Rigidbody par créature.
        public bool Step(float dt)
        {
            if (!Alive)
                return false;

            Vector3 toPlayer = arena.Player.transform.position - transform.position;
            float distance = toPlayer.magnitude;
            Vector3 heading = distance > .001f ? toPlayer / distance : Vector3.zero;
            hitTime = Mathf.Max(0f, hitTime - dt);
            if (freeze > 0f)
            {
                freeze -= dt;
                if (freeze <= 0f)
                    SetTint(tint);
                return true;
            }

            float walk = shooter && distance < standOff ? -.32f : 1f;
            Vector3 drift = Vector3.Cross(Vector3.up, heading) * Mathf.Sin(phase) * .25f;
            transform.position = arena.Clamp(transform.position + (momentum + (heading * walk + drift) * pace) * dt);
            momentum = Vector3.MoveTowards(momentum, Vector3.zero, dt * 13f);
            if (heading.sqrMagnitude > .001f)
                transform.forward = heading;
            phase += dt * (shooter ? 5f : 10f);
            body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * .13f + hitTime * 1.7f);
            body.localScale = new Vector3(1f + hitTime, 1f - hitTime * 1.7f, 1f + hitTime);

            if (distance < .95f * size + arena.Player.ContactRadius)
                arena.Player.Hurt(contactDamage, hostileProjectile: false);

            if (shooter && distance < standOff + 3f && (fire -= dt) <= 0f && heading != Vector3.zero)
            {
                fire = fireDelay;
                arena.Fire(transform.position + heading * .6f + Vector3.up * .65f, heading, tint, shotSpeed, contactDamage, true);
            }
            return true;
        }

        public void Hit(float damage, Vector3 push)
        {
            if (!Alive)
                return;

            health -= damage;
            momentum = Vector3.ClampMagnitude(momentum + push, 24f);
            if (damage > 0f)
                hitTime = .22f;
            if (!Alive)
                arena.Ring(transform.position, .75f * size, tint, .24f);
        }

        public void Freeze(float seconds)
        {
            if (!Alive)
                return;

            if (freeze <= 0f)
            {
                SetTint(FrozenTint);
                body.localPosition = Vector3.zero;
                body.localScale = new Vector3(.84f, 1.18f, .84f);
            }
            freeze = Mathf.Max(freeze, seconds);
        }
    }
}
