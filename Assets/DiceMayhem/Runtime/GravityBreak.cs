using UnityEngine;

namespace DiceMayhem
{
    // Le puits s'ouvre automatiquement sur l'ennemi le plus proche à portée et attire ses voisins.
    public sealed class GravityBreak : MayhemAbility
    {
        [Header("Puits")]
        [SerializeField, Min(.01f)] float interval = .18f;
        [SerializeField, Min(.1f)] float castDistance = 9f, radius = 4.8f, damage = 11f, pull = 10f;

        public override void Attack(MayhemPlayer player, ref float timer)
        {
            if (timer > 0)
                return;

            MayhemEnemy target = player.Arena.Nearest(player.Position, castDistance);
            if (target == null)
                return;

            timer = interval;
            Vector3 center = target.transform.position;
            player.Arena.Ring(center, radius, Tint, .48f);
            player.Arena.Ring(center, radius * .55f, new Color(.92f, .37f, 1f), .38f);
            // Les fragments suivent une spirale stylisée autour du point d'aspiration.
            for (int i = 0; i < 3; i++)
            {
                float angle = Time.time * 4f + i * 2.094f;
                Vector3 orbiting = new(Mathf.Cos(angle), .45f + .3f * i, Mathf.Sin(angle));
                player.Arena.Ice(center + orbiting * (radius * .36f), .55f, Tint);
            }
            foreach (MayhemEnemy enemy in player.Arena.Enemies)
            {
                Vector3 toCenter = center - enemy.transform.position;
                if (toCenter.sqrMagnitude > radius * radius)
                    continue;

                Vector3 orbit = Vector3.Cross(Vector3.up, toCenter.normalized);
                enemy.Hit(damage, (toCenter.normalized + orbit * .75f) * pull);
            }
        }
    }
}
