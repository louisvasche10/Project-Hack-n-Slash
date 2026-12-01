using UnityEngine;

namespace DiceMayhem
{
    // L'aura immobilise la horde proche. Le déplacement dépose une piste visuelle d'éclats de glace.
    public sealed class AbsoluteZero : MayhemAbility
    {
        [Header("Aura glaciale")]
        [SerializeField, Min(.01f)] float interval = .32f;
        [SerializeField, Min(.1f)] float radius = 3.65f, freezeTime = 1.25f, chillDamage = 10f;

        public override void Tick(MayhemPlayer player, ref float timer, float dt)
        {
            if (timer > 0f)
                return;

            timer = interval;
            MayhemArena arena = player.Arena;
            foreach (MayhemEnemy enemy in arena.Enemies)
            {
                if (!enemy.Alive || (enemy.transform.position - player.Position).sqrMagnitude > radius * radius)
                    continue;

                enemy.Freeze(freezeTime);
                enemy.Hit(chillDamage, Vector3.zero);
            }

            arena.Ring(player.Position, radius, Tint, .51f);
            if (player.Velocity.sqrMagnitude > 2f)
            {
                Vector3 behind = player.Position - player.Velocity.normalized * .65f;
                Vector3 side = Vector3.Cross(player.Velocity.normalized, Vector3.up) * .21f;
                arena.Ice(behind + side, .86f, Tint);
                arena.Ice(behind - side, 1.22f, Tint);
            }
        }
    }
}
