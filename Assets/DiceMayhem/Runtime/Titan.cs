using UnityEngine;

namespace DiceMayhem
{
    // Le géant déclenche des pas lourds en mouvement et un piétinement plus puissant au clic.
    public sealed class Titan : MayhemAbility
    {
        [Header("Piétinement")]
        [SerializeField, Min(.01f)] float interval = .59f;
        [SerializeField, Min(.1f)] float range = 4.3f, damage = 36f, force = 22f;
        [SerializeField, Min(1)] float manualRangeFactor = 1.35f;

        public override void Tick(MayhemPlayer player, ref float timer, float dt)
        {
            if (timer <= 0 && player.Velocity.sqrMagnitude > 6f)
                Stomp(player, ref timer, range, damage);
        }

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer <= 0)
                Stomp(player, ref timer, range * manualRangeFactor, damage * 1.35f);
        }

        void Stomp(MayhemPlayer player, ref float timer, float radius, float power)
        {
            timer = interval;
            player.Arena.Blast(player.Position, radius, power, force);
            player.Arena.Ring(player.Position, radius, Tint, .45f);
            player.Arena.Ring(player.Position, radius * .62f, Color.white, .24f);
            player.Arena.Rig.Pulse(.67f);
        }
    }
}
