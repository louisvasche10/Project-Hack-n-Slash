using UnityEngine;

namespace DiceMayhem
{
    // Les doubles suivent le trajet du pilote et choisissent chacun une cible depuis leur propre position.
    public sealed class Multiplication : MayhemAbility
    {
        [Header("Salve des doubles")]
        [SerializeField, Min(.01f)] float interval = .32f;
        [SerializeField, Min(.1f)] float speed = 20f, damage = 13f;

        public override void Enter(MayhemPlayer player) => player.Doubles.Begin(player);
        public override void Exit(MayhemPlayer player) => player.Doubles.End();

        public override void Tick(MayhemPlayer player, ref float timer, float dt) => player.Doubles.Step(player, dt);

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0f)
                return;

            // Sans cible accessible, la salve garde sa disponibilité pour la prochaine apparition.
            bool fired = FireAtNearest(player.Arena, player.Facing, player.Position);
            foreach (Transform copy in player.Doubles.Copies)
                fired |= FireAtNearest(player.Arena, copy, copy.position);
            if (fired)
                timer = interval;
        }

        bool FireAtNearest(MayhemArena arena, Transform facing, Vector3 position)
        {
            MayhemEnemy target = arena.ShotTarget(position, speed);
            if (target == null)
                return false;

            Vector3 direction = (target.transform.position - position).normalized;
            if (direction != Vector3.zero)
                facing.forward = direction;
            arena.Fire(position + Vector3.up * .78f, facing.forward, Tint, speed, damage);
            return true;
        }
    }
}
