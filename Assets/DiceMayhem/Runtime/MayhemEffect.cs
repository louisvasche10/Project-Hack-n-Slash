using UnityEngine;
using UnityEngine.Pool;

namespace DiceMayhem
{
    // Anime des effets de courte durée puis rend leur instance au pool même pendant une transition du D10.
    public sealed class MayhemEffect : MonoBehaviour
    {
        [SerializeField] Renderer shape;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] AnimationCurve sizeOverLife = AnimationCurve.EaseInOut(0, .28f, 1, 1);
        [SerializeField] AnimationCurve opacity = AnimationCurve.Linear(0, 1, 1, 0);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock paint;
        IObjectPool<MayhemEffect> pool;
        Vector3 scale;
        Color tint;
        float lifetime, elapsed;

        public void Show(IObjectPool<MayhemEffect> owner, Vector3 origin, Quaternion rotation,
            Vector3 targetScale, Color color, float seconds)
        {
            pool = owner;
            transform.SetPositionAndRotation(origin, rotation);
            scale = targetScale;
            tint = color;
            lifetime = seconds;
            elapsed = 0;
            Apply(0);
            gameObject.SetActive(true);
            if (sparks != null)
            {
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sparks.main;
                main.startColor = color;
                sparks.Play();
            }
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= lifetime)
            {
                pool.Release(this);
                return;
            }

            Apply(elapsed / lifetime);
        }

        void Apply(float progress)
        {
            transform.localScale = scale * sizeOverLife.Evaluate(progress);
            Color color = tint * 2f;
            color.a = tint.a * Mathf.Clamp01(opacity.Evaluate(progress));
            paint ??= new MaterialPropertyBlock();
            paint.SetColor(BaseColor, color);
            shape.SetPropertyBlock(paint);
        }
    }
}
