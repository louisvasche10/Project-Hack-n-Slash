using UnityEngine;

namespace DiceMayhem
{
    // À grande vitesse, la bille rebondit sur les créatures et les repousse. La souris sert de gouvernail.
    public sealed class Pinball : MayhemAbility
    {
        [Header("Chocs et rebond")]
        [SerializeField, Min(.1f)] float minimumSpeed = 5.5f, reach = 1.36f, damage = 33f, push = 21f;
        [SerializeField, Range(.5f, 1.2f)] float retention = .94f;
        [SerializeField, Min(.01f)] float impactInterval = .12f;

        public override void Tick(MayhemPlayer player, ref float timer, float dt)
        {
            if (timer > 0 || player.Velocity.sqrMagnitude < minimumSpeed * minimumSpeed)
                return;

            MayhemEnemy enemy = player.Arena.Nearest(player.Position, reach);
            if (enemy == null)
                return;

            Vector3 toward = (enemy.transform.position - player.Position).normalized;
            enemy.Hit(damage, toward * push);
            if (Vector3.Dot(player.Velocity, toward) > 0f)
                player.Bounce(toward, retention);

            timer = impactInterval;
            player.Arena.Ring(player.Position, reach * 1.55f, Tint);
            player.Arena.Rig.Pulse(.34f);
        }
    }
}
