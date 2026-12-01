using UnityEngine;

namespace DiceMayhem
{
    // Suit le joueur et superpose une impulsion brève, indépendante du mouvement de suivi.
    public sealed class MayhemCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Camera view;
        [Header("Cadrage")]
        [SerializeField] Vector3 offset = new(13f, 19f, -16f);
        [SerializeField, Min(1), Tooltip("Demi-hauteur du cadre en mètres. Une valeur élevée élargit la vue.")] float zoom = 13.5f;
        [SerializeField, Min(.01f)] float smoothing = .14f;
        [Header("Impulsion")]
        [SerializeField, Min(0), Tooltip("Amplitude générale des impulsions. Zéro désactive le déplacement de caméra.")] float impactScale = .35f;
        [SerializeField, Min(.01f)] float impactRecovery = 7f;

        Vector3 focus, velocity;
        float impact, zoomBonus;

        public Camera View => view;
        public float ZoomBonus { get => zoomBonus; set => zoomBonus = value; }

        void Awake()
        {
            focus = target.position;
            view.orthographic = true;
            view.orthographicSize = zoom;
            transform.rotation = Quaternion.LookRotation(-offset);
            transform.position = focus + offset;
        }

        public void Pulse(float strength) => impact = Mathf.Max(impact, strength);

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            focus = Vector3.SmoothDamp(focus, target.position, ref velocity, smoothing, Mathf.Infinity, dt);
            impact = Mathf.MoveTowards(impact, 0f, dt * impactRecovery);
            float shake = Mathf.Sin(Time.unscaledTime * 62f) * impact * impactScale;
            transform.position = focus + offset + transform.right * shake;
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, zoom + zoomBonus, 1f - Mathf.Exp(-8f * dt));
        }
    }
}
