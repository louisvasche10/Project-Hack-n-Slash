using UnityEngine;

namespace DiceMayhem
{
    // Les doubles suivent le trajet récent du pilote et donnent plusieurs angles à son tir.
    public sealed class Multiplication : MayhemAbility
    {
        [Header("Salve des doubles")]
        [SerializeField, Min(.01f)] float interval = .32f;
        [SerializeField, Min(.1f)] float speed = 20f, damage = 13f;
        [SerializeField, Min(0f)] float spreadPerCopy = 9f;

        public override void Enter(MayhemPlayer player) => player.Doubles.Begin(player);
        public override void Exit(MayhemPlayer player) => player.Doubles.End();

        public override void Tick(MayhemPlayer player, ref float timer, float dt) => player.Doubles.Step(player, dt);

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer > 0f)
                return;

            timer = interval;
            player.Arena.Fire(player.Muzzle, player.Aim, Tint, speed, damage);
            Transform[] copies = player.Doubles.Copies;
            for (int i = 0; i < copies.Length; i++)
            {
                float offset = (i - (copies.Length - 1) * .5f) * spreadPerCopy;
                Vector3 direction = Quaternion.Euler(0, offset, 0) * player.Aim;
                player.Arena.Fire(copies[i].position + Vector3.up * .78f + direction * .45f, direction, Tint, speed, damage);
            }
        }
    }
}
