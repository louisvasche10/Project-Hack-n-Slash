using UnityEngine;

namespace DiceMayhem
{
    // La rafale automatique centre son éventail sur la cible la plus proche à portée.
    public sealed class Overdrive : MayhemAbility
    {
        [Header("Rafale")]
        [SerializeField, Min(.01f)] float interval = .13f;
        [SerializeField, Min(1)] int pellets = 3;
        [SerializeField, Min(0f)] float spread = 12f;
        [SerializeField, Min(.1f)] float shotSpeed = 26f, damage = 17f;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0)
                return;

            MayhemEnemy target = player.Arena.ShotTarget(player.Position, shotSpeed);
            if (target == null)
                return;

            timer = interval;
            Vector3 direction = (target.transform.position - player.Position).normalized;
            if (direction != Vector3.zero)
                player.Facing.forward = direction;
            direction = player.Facing.forward;
            for (int i = 0; i < pellets; i++)
            {
                float angle = pellets > 1 ? Mathf.Lerp(-spread, spread, i / (float)(pellets - 1)) : 0f;
                player.Arena.Fire(player.Muzzle, Quaternion.Euler(0, angle, 0) * direction, Tint, shotSpeed, damage);
            }
            player.Arena.Ring(player.Position, 1f, Tint, .16f);
            player.Arena.Rig.Pulse(.11f);
        }
    }
}
