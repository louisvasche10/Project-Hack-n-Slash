using System.Collections.Generic;
using UnityEngine;

namespace DiceMayhem
{
    // Anime la lame autour du pilote et applique les dégâts au passage du tranchant.
    public sealed class MayhemSword : MonoBehaviour
    {
        [SerializeField] TrailRenderer trail;

        const float HalfWidth = 12f;
        readonly HashSet<(MayhemEnemy enemy, uint spawn)> hits = new();
        float angle, remaining;

        public void StartSweep(Vector3 direction, Color tint)
        {
            hits.Clear();
            remaining = 360f;
            // Part légèrement avant la première cible pour rendre le départ du balayage visible.
            angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg - 30f;
            transform.rotation = Quaternion.Euler(0, angle, 0);
            gameObject.SetActive(true);
            trail.startColor = tint;
            trail.endColor = new Color(tint.r, tint.g, tint.b, 0f);
            trail.Clear();
            trail.emitting = true;
        }

        public void Step(MayhemArena arena, float dt, float duration, float reach, float damage, float push)
        {
            if (remaining <= 0f || dt <= 0f)
                return;

            float span = Mathf.Min(remaining, 360f * dt / duration);
            foreach (MayhemEnemy enemy in arena.Enemies)
            {
                if (!enemy.Alive)
                    continue;

                Vector3 offset = enemy.transform.position - arena.Player.Position;
                if (offset.sqrMagnitude > reach * reach)
                    continue;

                // Teste tout l'arc parcouru entre deux images, même si les images sont espacées.
                float bearing = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                float arc = Mathf.Repeat(bearing - angle + HalfWidth, 360f);
                bool inSweep = arc <= span + 2f * HalfWidth || offset.sqrMagnitude < .35f;
                if (inSweep && hits.Add((enemy, enemy.SpawnVersion)))
                    enemy.Hit(damage, offset.normalized * push);
            }

            angle += span;
            remaining -= span;
            transform.rotation = Quaternion.Euler(0, angle, 0);
            if (remaining <= 0f)
                Stop();
        }

        public void Stop()
        {
            remaining = 0f;
            hits.Clear();
            trail.emitting = false;
            trail.Clear();
            gameObject.SetActive(false);
        }
    }
}
