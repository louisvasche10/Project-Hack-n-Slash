using UnityEngine;
using UnityEngine.Serialization;

namespace DiceMayhem
{
    // Le géant privilégie le piétinement puissant dès qu'une cible est à portée.
    public sealed class Titan : MayhemAbility
    {
        [Header("Piétinement")]
        [SerializeField, Min(.01f)] float interval = .59f;
        [SerializeField, Min(.1f)] float range = 4.3f, damage = 36f, force = 22f;
        [FormerlySerializedAs("manualRangeFactor")]
        [SerializeField, Min(1)] float stompRangeFactor = 1.35f;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0f)
                return;

            float stompRange = range * stompRangeFactor;
            if (player.Arena.Nearest(player.Position, stompRange) != null)
                Stomp(player, ref timer, stompRange, damage * 1.35f);
            else if (player.Velocity.sqrMagnitude > 6f)
                Stomp(player, ref timer, range, damage);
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
