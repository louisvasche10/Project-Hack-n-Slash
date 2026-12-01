using System.Collections.Generic;
using UnityEngine;

namespace DiceMayhem
{
    // La première cible est sous la souris. Chaque rebond cherche une créature encore épargnée par cet arc.
    public sealed class ChainReaction : MayhemAbility
    {
        [Header("Électricité")]
        [SerializeField, Min(.01f)] float interval = .37f;
        [SerializeField, Min(.1f)] float castDistance = 11f, aimRadius = 4f, jumpRadius = 4f, damage = 26f;
        [SerializeField, Min(1)] int maximumTargets = 7;

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer > 0)
                return;

            timer = interval;
            MayhemArena arena = player.Arena;
            Vector3 point = player.Position + Vector3.ClampMagnitude(player.AimPoint - player.Position, castDistance);
            MayhemEnemy next = arena.Nearest(point, aimRadius) ?? arena.Nearest(player.Position, aimRadius);
            var visited = new HashSet<MayhemEnemy>();
            Vector3 from = player.Muzzle;
            for (int i = 0; i < maximumTargets && next != null; i++)
            {
                Vector3 target = next.transform.position;
                arena.Bolt(from, target + Vector3.up * .74f, Tint);
                arena.Ring(target, .82f, Color.white, .18f);
                next.Hit(damage, (target - player.Position).normalized * 7f);
                visited.Add(next);
                from = target + Vector3.up * .74f;
                next = arena.Nearest(target, jumpRadius, visited);
            }
            if (visited.Count == 0)
                arena.Bolt(from, from + player.Aim * 2.8f, Tint);
            arena.Rig.Pulse(.17f + .035f * visited.Count);
        }
    }
}
