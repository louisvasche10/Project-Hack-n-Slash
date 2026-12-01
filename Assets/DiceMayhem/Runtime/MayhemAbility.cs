using UnityEngine;

namespace DiceMayhem
{
    // Une face décrit ses réglages et ses actions. L'état mutable reste dans le joueur, jamais dans l'asset partagé.
    public abstract class MayhemAbility : ScriptableObject
    {
        public enum Silhouette { Normal, Berserker, Ball, Titan }

        [Header("Identité")]
        [SerializeField] string displayName;
        [SerializeField, ColorUsage(false, true)] Color tint = Color.white;
        [Header("Transformation")]
        [SerializeField] Silhouette shape;
        [SerializeField, Min(.1f)] float speedFactor = 1f, bodyScale = 1f;
        [SerializeField, Min(0f)] float zoomBonus;

        public string DisplayName => displayName;
        public Color Tint => tint;
        public Silhouette Shape => shape;
        public float SpeedFactor => speedFactor;
        public float BodyScale => bodyScale;
        public float ZoomBonus => zoomBonus;

        public virtual void Enter(MayhemPlayer player) { }
        public virtual void Exit(MayhemPlayer player) { }
        public virtual void Tick(MayhemPlayer player, ref float timer, float dt) { }
        // Le joueur appelle cette action automatiquement. Chaque face décide quand elle peut attaquer.
        public virtual void Attack(MayhemPlayer player, ref float timer) { }
    }
}
