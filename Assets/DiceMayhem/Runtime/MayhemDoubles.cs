using System;
using UnityEngine;

namespace DiceMayhem
{
    // Les doubles relisent un court historique circulaire des poses du pilote, chacun avec son propre retard.
    public sealed class MayhemDoubles : MonoBehaviour
    {
        [SerializeField] Transform[] copies;
        [SerializeField, Min(.01f)] float sampleInterval = .06f;
        [SerializeField, Min(1)] int samplesBetweenCopies = 3;
        [SerializeField, Min(0)] float lateralSpace = .94f;

        Pose[] history;
        int head;
        float untilNextSample;

        public Transform[] Copies => copies;

        public void Begin(MayhemPlayer player)
        {
            int length = samplesBetweenCopies * copies.Length + 1;
            if (history == null || history.Length != length)
                history = new Pose[length];

            head = 0;
            untilNextSample = sampleInterval;
            Array.Fill(history, new Pose(player.Position, player.Facing.rotation));
            PlaceCopies(player);
            foreach (Transform copy in copies)
            {
                copy.rotation = player.Facing.rotation;
                copy.gameObject.SetActive(true);
            }
        }

        public void Step(MayhemPlayer player, float dt)
        {
            untilNextSample -= dt;
            while (untilNextSample <= 0f)
            {
                untilNextSample += sampleInterval;
                head = (head + 1) % history.Length;
                history[head] = new Pose(player.Position, player.Facing.rotation);
            }
            PlaceCopies(player);
        }

        void PlaceCopies(MayhemPlayer player)
        {
            for (int i = 0; i < copies.Length; i++)
            {
                Pose past = history[(head + history.Length - (i + 1) * samplesBetweenCopies) % history.Length];
                float side = (i - (copies.Length - 1) * .5f) * lateralSpace;
                Vector3 offset = past.rotation * new Vector3(side, 0f, -.75f - i * .29f);
                Vector3 point = player.Arena.Clamp(past.position + offset);
                // L'historique place le double. Son tir oriente ensuite son masque vers sa cible.
                copies[i].position = point;
            }
        }

        public void End()
        {
            foreach (Transform copy in copies)
                copy.gameObject.SetActive(false);
        }
    }
}
