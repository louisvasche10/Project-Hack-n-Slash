using System;
using UnityEngine;

namespace DiceMayhem
{
    // Le même résultat pilote l'orientation du D10, le texte de révélation et l'équipement du joueur.
    public sealed class MayhemDie : MonoBehaviour
    {
        enum Phase { Waiting, Spin, Reveal, Lift, Dive }

        [Serializable]
        public struct JackpotPair
        {
            public MayhemAbility first, second;
        }

        [Header("Faces")]
        [SerializeField, Tooltip("Placer les neuf capacités dans l'ordre des numéros affichés.")] MayhemAbility[] faces;
        [SerializeField] JackpotPair[] jackpots;
        [SerializeField] Color jackpotColor = new(1f, .68f, .14f);
        [Header("D10 et scène")]
        [SerializeField] MayhemArena arena;
        [SerializeField] Transform die;
        [SerializeField] Transform[] faceAnchors;
        [SerializeField] TextMesh[] numerals;
        [Header("Temps et trajectoire")]
        [SerializeField, Min(.1f), Tooltip("Temps de jeu actif entre deux résultats, en secondes.")] float rollInterval = 10f;
        [SerializeField, Min(.05f)] float spinDuration = .48f, revealDuration = .25f, liftDuration = .13f, diveDuration = .25f;
        [SerializeField] Vector3 spinSpeed = new(840, 620, 330);
        [SerializeField, Min(.1f)] float displaySize = 2.15f;
        [SerializeField, Min(0f)] float liftHeight = .85f, impactSize = 7.5f, impactShake = 1.25f;
        [SerializeField] AnimationCurve settle = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] AnimationCurve diveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        Phase phase;
        float elapsed, phaseTime, previousTimeScale = 1f;
        Quaternion startRotation, finalRotation;
        int pendingFace;
        MayhemAbility first, second;
        bool ownsPause;

        public bool Rolling => phase >= Phase.Reveal;
        public float Remaining => Mathf.Max(0, rollInterval - elapsed);
        public int RevealedFace => Rolling ? pendingFace : 0;
        public string RevealedName => Rolling ? (second == null ? first.DisplayName : "Jackpot") : "";

        void Start() => arena.Player.Equip(1, faces[0]);

        // Le pré-lancer anime le dé pendant les dernières images actives. La révélation marque la pause.
        public void Advance(float dt)
        {
            elapsed += dt;
            float spin = Mathf.Min(rollInterval, spinDuration);
            if (phase == Phase.Waiting && Remaining <= spin)
                StartSpin(RandomFace(), Mathf.Clamp01(1f - Remaining / spin));

            if (phase == Phase.Spin)
            {
                SpinPose(Mathf.Clamp01(1f - Remaining / spin));
                if (Remaining == 0f)
                    Reveal();
            }
        }

        public bool ForceRoll(int face = 0)
        {
            if (Rolling || arena.Player.Health <= 0f)
                return false;

            if (face == 0)
                face = RandomFace();
            if (face < 1 || face > 10 || (face == 10 ? jackpots.Length == 0 : face > faces.Length || faces[face - 1] == null))
                return false;

            elapsed = Mathf.Max(0f, rollInterval - spinDuration);
            StartSpin(face, 0f);
            return true;
        }

        int RandomFace() => UnityEngine.Random.Range(1, jackpots.Length > 0 ? 11 : faces.Length + 1);

        void StartSpin(int face, float progress)
        {
            pendingFace = face;
            second = null;
            if (face == 10)
            {
                JackpotPair pair = jackpots[UnityEngine.Random.Range(0, jackpots.Length)];
                first = pair.first;
                second = pair.second;
            }
            else
                first = faces[face - 1];

            phase = Phase.Spin;
            startRotation = UnityEngine.Random.rotation;
            for (int i = 0; i < numerals.Length; i++)
                numerals[i].color = i == face - 1 ? new Color(1f, .8f, .32f) : Color.white;

            die.gameObject.SetActive(true);
            SpinPose(progress);
        }

        Vector3 DisplayPoint()
        {
            Camera camera = arena.Rig.View;
            return camera.ViewportToWorldPoint(new Vector3(.5f, .62f, 9.5f));
        }

        // Aligne la normale et le haut du vrai numéro gravé sur la direction du regard.
        Quaternion ResultRotation()
        {
            Camera camera = arena.Rig.View;
            Transform anchor = faceAnchors[pendingFace - 1];
            Quaternion localFace = Quaternion.LookRotation(anchor.localRotation * Vector3.forward,
                anchor.localRotation * Vector3.up);
            return Quaternion.LookRotation(-camera.transform.forward, camera.transform.up)
                * Quaternion.Inverse(localFace);
        }

        void SpinPose(float progress)
        {
            finalRotation = ResultRotation();
            Quaternion spinning = startRotation * Quaternion.Euler(spinSpeed * (progress * spinDuration));
            die.SetPositionAndRotation(DisplayPoint(), Quaternion.Slerp(spinning, finalRotation, settle.Evaluate(progress)));
            die.localScale = Vector3.one * Mathf.Lerp(.25f, displaySize, Mathf.Clamp01(progress * 3f));
        }

        void Reveal()
        {
            die.rotation = finalRotation;
            previousTimeScale = Time.timeScale;
            ownsPause = true;
            Time.timeScale = 0f;
            phaseTime = 0f;
            phase = Phase.Reveal;
        }

        // La pause gèle hordes et commandes. Seuls le dé, la caméra et les effets utilisent le temps réel.
        void LateUpdate()
        {
            if (!Rolling)
            {
                if (phase == Phase.Spin && arena.Player.Health <= 0f)
                    die.gameObject.SetActive(false);
                return;
            }

            phaseTime += Time.unscaledDeltaTime;
            Vector3 display = DisplayPoint();
            Vector3 raised = display + arena.Rig.View.transform.up * liftHeight;
            switch (phase)
            {
                case Phase.Reveal:
                    die.position = display;
                    if (phaseTime >= revealDuration)
                        Next(Phase.Lift);
                    break;
                case Phase.Lift:
                    die.position = Vector3.Lerp(display, raised, phaseTime / liftDuration);
                    if (phaseTime >= liftDuration)
                        Next(Phase.Dive);
                    break;
                case Phase.Dive:
                    float progress = Mathf.Clamp01(phaseTime / diveDuration);
                    Vector3 impact = arena.Player.Position;
                    die.position = Vector3.Lerp(raised, impact, diveCurve.Evaluate(progress));
                    die.localScale = Vector3.one * Mathf.Lerp(displaySize, .12f, progress);
                    if (progress >= 1f)
                        Land(impact);
                    break;
            }
        }

        void Next(Phase next)
        {
            phase = next;
            phaseTime = 0f;
        }

        void Land(Vector3 impact)
        {
            die.gameObject.SetActive(false);
            Color tint = second == null ? first.Tint : jackpotColor;
            arena.Player.Equip(pendingFace, first, second, tint);
            arena.Ring(impact, impactSize, tint, .58f);
            arena.Ring(impact, impactSize * .59f, Color.white, .34f);
            arena.Rig.Pulse(impactShake);
            elapsed = 0f;
            Next(Phase.Waiting);
            RestoreClock();
        }

        void OnDisable() => RestoreClock();

        void RestoreClock()
        {
            if (!ownsPause)
                return;

            Time.timeScale = previousTimeScale;
            ownsPause = false;
        }
    }
}
