using System.Collections.Generic;
using UnityEngine;

namespace DiceMayhem
{
    // L'arc part de l'ennemi le plus proche à portée. Chaque rebond cherche une nouvelle cible.
    public sealed class ChainReaction : MayhemAbility
    {
        [Header("Électricité")]
        [SerializeField, Min(.01f)] float interval = .37f;
        [SerializeField, Min(.1f)] float castDistance = 11f, jumpRadius = 4f, damage = 26f;
        [SerializeField, Min(1)] int maximumTargets = 7;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0)
                return;

            MayhemArena arena = player.Arena;
            MayhemEnemy next = arena.Nearest(player.Position, castDistance);
            if (next == null)
                return;

            timer = interval;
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
            arena.Rig.Pulse(.17f + .035f * visited.Count);
        }
    }
}
