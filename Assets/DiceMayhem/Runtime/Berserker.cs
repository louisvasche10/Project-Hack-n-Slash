using UnityEngine;

namespace DiceMayhem
{
    // La charge de proximité se déclenche au contact, avec un coup plus large au clic.
    public sealed class Berserker : MayhemAbility
    {
        [Header("Charge")]
        [SerializeField, Min(.01f)] float cadence = .27f;
        [SerializeField, Min(.1f)] float range = 2.8f, damage = 31f, push = 17f;
        [SerializeField, Min(1f)] float slamMultiplier = 1.42f;

        public override void Tick(MayhemPlayer player, ref float timer, float dt)
        {
            if (timer <= 0 && player.Arena.Nearest(player.Position, range) != null)
                Slam(player, ref timer, range);
        }

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer <= 0)
                Slam(player, ref timer, range * slamMultiplier);
        }

        void Slam(MayhemPlayer player, ref float timer, float distance)
        {
            timer = cadence;
            player.Arena.Blast(player.Position, distance, damage, push);
            player.Arena.Ring(player.Position, distance, Tint);
            player.Arena.Rig.Pulse(.42f);
        }
    }
}
