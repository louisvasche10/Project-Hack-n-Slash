using UnityEngine;

namespace DiceMayhem
{
    // Rafale d'énergie dirigée vers la souris. Maintenir le clic répète le tir à la cadence de l'asset.
    public sealed class Overdrive : MayhemAbility
    {
        [Header("Rafale")]
        [SerializeField, Min(.01f)] float interval = .13f;
        [SerializeField, Min(1)] int pellets = 3;
        [SerializeField, Min(0f)] float spread = 12f;
        [SerializeField, Min(.1f)] float shotSpeed = 26f, damage = 17f;

        public override void Press(MayhemPlayer player, ref float timer)
        {
            if (timer > 0)
                return;

            timer = interval;
            for (int i = 0; i < pellets; i++)
            {
                float angle = pellets > 1 ? Mathf.Lerp(-spread, spread, i / (float)(pellets - 1)) : 0f;
                player.Arena.Fire(player.Muzzle, Quaternion.Euler(0, angle, 0) * player.Aim, Tint, shotSpeed, damage);
            }
            player.Arena.Ring(player.Muzzle - Vector3.up * .74f, 1f, Tint, .16f);
            player.Arena.Rig.Pulse(.11f);
        }
    }
}
