using UnityEngine;

namespace DiceMayhem
{
    // La face 9 déclenche un tour d'épée lorsqu'un ennemi passe à portée.
    // Le nom de classe conserve le lien avec les anciens assets de la face.
    public sealed class Glitch : MayhemAbility
    {
        [Header("Épée orbitale")]
        [SerializeField, Min(.01f)] float interval = .83f, sweepDuration = .48f;
        [SerializeField, Min(.1f)] float reach = 4.1f, damage = 32f, push = 16f;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0f)
                return;

            MayhemEnemy target = player.Arena.Nearest(player.Position, reach);
            if (target == null)
                return;

            timer = Mathf.Max(interval, sweepDuration);
            player.Sword.StartSweep(target.transform.position - player.Position, Tint);
        }

        public override void Tick(MayhemPlayer player, ref float timer, float dt) =>
            player.Sword.Step(player.Arena, dt, sweepDuration, reach, damage, push);

        public override void Exit(MayhemPlayer player) => player.Sword.Stop();
    }
}
