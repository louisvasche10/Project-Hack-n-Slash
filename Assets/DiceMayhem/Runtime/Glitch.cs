using UnityEngine;

namespace DiceMayhem
{
    // Traverse la ligne entre deux portails. La destination est bornée avant d'appliquer les dégâts.
    public sealed class Glitch : MayhemAbility
    {
        [Header("Téléportation")]
        [SerializeField, Min(.01f)] float interval = .69f;
        [SerializeField, Min(.1f)] float range = 8.5f, minimumTravel = 1.8f, width = 1.4f, damage = 32f;

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer > 0f)
                return;

            Vector3 from = player.Position;
            Vector3 offset = player.AimPoint - from;
            if (offset.sqrMagnitude < minimumTravel * minimumTravel)
                offset = player.Aim * minimumTravel;

            Vector3 to = player.Arena.Clamp(from + Vector3.ClampMagnitude(offset, range), player.ContactRadius);
            Vector3 segment = to - from;
            if (segment.sqrMagnitude < .01f)
                return;

            timer = interval;
            MayhemArena arena = player.Arena;
            foreach (MayhemEnemy enemy in arena.Enemies)
            {
                Vector3 direction = enemy.transform.position - from;
                float fraction = Mathf.Clamp01(Vector3.Dot(direction, segment) / segment.sqrMagnitude);
                Vector3 away = direction - fraction * segment;
                if (away.sqrMagnitude <= width * width)
                    enemy.Hit(damage, away.normalized * 16f);
            }

            arena.Echo(from, player.transform.rotation, Tint);
            arena.Echo(Vector3.Lerp(from, to, .45f), player.transform.rotation, Tint);
            arena.Ring(from, 2.7f, Tint, .48f);
            arena.Ring(to, 2.7f, Tint, .33f);
            arena.Portal(from, segment.normalized, 1.3f, Tint);
            arena.Portal(to, segment.normalized, 1.3f, Tint);
            arena.Bolt(from + Vector3.up, to + Vector3.up, Tint);
            player.Warp(to);
            arena.Rig.Pulse(.43f);
        }
    }
}
