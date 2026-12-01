using UnityEngine;

namespace DiceMayhem
{
    // Le coup de zone se déclenche automatiquement à portée d'un ennemi.
    public sealed class Berserker : MayhemAbility
    {
        [Header("Charge")]
        [SerializeField, Min(.01f)] float cadence = .27f;
        [SerializeField, Min(.1f)] float range = 2.8f, damage = 31f, push = 17f;
        [SerializeField, Min(1f)] float slamMultiplier = 1.42f;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            float distance = range * slamMultiplier;
            if (timer > 0f || player.Arena.Nearest(player.Position, distance) == null)
                return;

            timer = cadence;
            player.Arena.Blast(player.Position, distance, damage, push);
            player.Arena.Ring(player.Position, distance, Tint);
            player.Arena.Rig.Pulse(.42f);
        }
    }
}
