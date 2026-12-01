using UnityEngine;
using UnityEngine.InputSystem;

namespace DiceMayhem
{
    // Lit la souris, applique la locomotion et héberge l'état temporaire des capacités du D10.
    public sealed class MayhemPlayer : MonoBehaviour
    {
        [Header("Références")]
        [SerializeField] MayhemArena arena;
        [SerializeField] MayhemHud hud;
        [SerializeField] MayhemDoubles doubles;
        [SerializeField] Transform body, normal, berserker, ball;
        [SerializeField] Renderer[] armor;
        [SerializeField] TrailRenderer trail;
        [SerializeField] ParticleSystem aura;
        [Header("Déplacement et vie")]
        [SerializeField, Min(.1f)] float speed = 8.5f, maxHealth = 100f;
        [SerializeField, Min(.1f)] float contactRadius = .45f, ballRadius = .75f, titanRadius = 1.14f;
        [SerializeField, Min(.01f)] float invulnerability = .65f;
        [SerializeField, Min(.1f)] float acceleration = 35f;
        [SerializeField, Min(.1f)] float ballAcceleration = 26f;
        [SerializeField, Min(0f), Tooltip("Intensité du freinage quand le bouton droit est relâché.")] float ballDrag = .42f;
        [SerializeField, Range(.5f, 1.1f)] float restitution = .93f;
        [Header("Animation")]
        [SerializeField, Min(0f)] float bobHeight = .13f;
        [SerializeField, Min(.1f)] float transformSpeed = 14f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock paint;
        MayhemAbility primary, secondary;
        MayhemAbility.Silhouette shape;
        Vector3 velocity;
        float primaryTimer, secondaryTimer, hurtTimer, squash, travelPhase;

        public MayhemArena Arena => arena;
        public MayhemDoubles Doubles => doubles;
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public Vector3 AimPoint { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 Velocity => velocity;
        public Vector3 Muzzle => Position + Vector3.up * .78f + Aim * .75f;
        public float Health { get; private set; }
        public float LifeFraction => Health / maxHealth;
        public float ContactRadius => shape switch
        {
            MayhemAbility.Silhouette.Titan => titanRadius,
            MayhemAbility.Silhouette.Ball => ballRadius,
            _ => contactRadius
        };
        public string AbilityName { get; private set; }
        public int Face { get; private set; } = 1;

        void Awake()
        {
            Health = maxHealth;
            paint = new MaterialPropertyBlock();
        }

        // Toute transition réinitialise les valeurs qu'une forme précédente pourrait laisser derrière elle.
        public void Equip(int face, MayhemAbility first, MayhemAbility second = null, Color? combinedTint = null)
        {
            primary?.Exit(this);
            secondary?.Exit(this);
            Face = face;
            primary = first;
            secondary = second;
            AbilityName = second == null ? first.DisplayName : $"Jackpot · {first.DisplayName} + {second.DisplayName}";
            primaryTimer = secondaryTimer = 0f;
            velocity = Vector3.zero;
            squash = .35f;
            shape = first.Shape;
            normal.gameObject.SetActive(shape is MayhemAbility.Silhouette.Normal or MayhemAbility.Silhouette.Titan);
            berserker.gameObject.SetActive(shape == MayhemAbility.Silhouette.Berserker);
            ball.gameObject.SetActive(shape == MayhemAbility.Silhouette.Ball);
            ball.localRotation = Quaternion.identity;
            arena.Rig.ZoomBonus = first.ZoomBonus;

            Color tint = combinedTint ?? first.Tint;
            paint.SetColor(BaseColor, tint);
            paint.SetColor(Emission, tint * .42f);
            foreach (Renderer piece in armor)
                piece.SetPropertyBlock(paint);
            trail.emitting = false;
            trail.Clear();
            trail.startColor = tint;
            trail.endColor = new Color(tint.r, tint.g, tint.b, 0f);

            aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = aura.main;
            main.startColor = tint;
            if (shape is MayhemAbility.Silhouette.Berserker or MayhemAbility.Silhouette.Titan || second != null)
                aura.Play();

            primary.Enter(this);
            secondary?.Enter(this);
        }

        void Update()
        {
            if (!arena.Active || primary == null)
                return;

            float dt = Time.deltaTime;
            hurtTimer = Mathf.Max(0, hurtTimer - dt);
            primaryTimer -= dt;
            secondaryTimer -= dt;
            Mouse mouse = Mouse.current;
            bool blocked = mouse != null && hud.BlocksPointer(mouse.position.ReadValue());
            if (mouse != null && !blocked)
                ReadAim(mouse.position.ReadValue());

            Move(mouse != null && !blocked && mouse.rightButton.isPressed, dt);
            if (mouse != null && !blocked && (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.isPressed))
            {
                primary.Press(this, ref primaryTimer);
                if (secondary != null)
                    secondary.Press(this, ref secondaryTimer);
            }

            primary.Tick(this, ref primaryTimer, dt);
            if (secondary != null)
                secondary.Tick(this, ref secondaryTimer, dt);
            Animate(dt);
        }

        void ReadAim(Vector2 pointer)
        {
            Ray ray = arena.Rig.View.ScreenPointToRay(pointer);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
                return;

            AimPoint = ray.GetPoint(distance);
            Vector3 direction = AimPoint - Position;
            direction.y = 0;
            if (direction.sqrMagnitude > .018f)
            {
                Aim = direction.normalized;
                transform.forward = Aim;
            }
        }

        // La sphère garde son inertie et réfléchit sa vitesse sur le bord circulaire de l'arène.
        void Move(bool held, float dt)
        {
            bool pinball = shape == MayhemAbility.Silhouette.Ball;
            Vector3 difference = AimPoint - Position;
            difference.y = 0;
            Vector3 desired = held ? Vector3.ClampMagnitude(difference * 8f, speed * primary.SpeedFactor) : Vector3.zero;
            // L'amortissement utilise des secondes, même si la fréquence d'images change.
            if (pinball && !held)
                desired = velocity * Mathf.Exp(-ballDrag * dt);

            velocity = Vector3.MoveTowards(velocity, desired, (pinball ? ballAcceleration : acceleration) * dt);
            Vector3 next = Position + velocity * dt;
            Vector3 bounded = arena.Clamp(next, ContactRadius);
            if (pinball && (next - bounded).sqrMagnitude > .00001f)
            {
                velocity = Vector3.Reflect(velocity, bounded.normalized) * restitution;
                arena.Ring(bounded, 2.8f, primary.Tint);
                arena.Rig.Pulse(.26f);
            }

            transform.position = bounded;
            trail.emitting = velocity.sqrMagnitude > (pinball ? 3f : 20f);
            if (pinball && velocity.sqrMagnitude > .01f)
                ball.Rotate(Vector3.Cross(Vector3.up, velocity.normalized), velocity.magnitude * dt * 85f, Space.World);
        }

        void Animate(float dt)
        {
            float pace = Mathf.Clamp01(velocity.magnitude / speed);
            travelPhase += dt * (4f + pace * 13f);
            squash = Mathf.MoveTowards(squash, 0f, dt * 1.35f);
            body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(travelPhase)) * bobHeight * pace);
            float scale = primary.BodyScale;
            Vector3 target = new Vector3(1f + squash, 1f - squash * .7f, 1f + squash) * scale;
            body.localScale = Vector3.Lerp(body.localScale, target, 1f - Mathf.Exp(-transformSpeed * dt));
        }

        public void Bounce(Vector3 normal, float energy) => velocity = Vector3.Reflect(velocity, normal) * energy;

        public void Warp(Vector3 target)
        {
            transform.position = arena.Clamp(target, ContactRadius);
            velocity = Vector3.zero;
            trail.Clear();
        }

        public void Hurt(float damage, bool hostileProjectile)
        {
            if (Health <= 0f || hurtTimer > 0f)
                return;

            // Une créature qui touche la bille subit ses rebonds, tandis que les tirs restent dangereux.
            if (shape == MayhemAbility.Silhouette.Ball && !hostileProjectile && velocity.sqrMagnitude > 30f)
                return;

            Health = Mathf.Max(0f, Health - damage);
            hurtTimer = invulnerability;
            squash = .26f;
            arena.Ring(Position, 2.1f, new Color(1f, .17f, .27f));
            arena.Rig.Pulse(.48f);
        }
    }
}
