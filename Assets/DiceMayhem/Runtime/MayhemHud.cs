using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DiceMayhem
{
    // Met à jour les éléments sérialisés. Le panneau de playtest est masqué jusqu'à F1.
    public sealed class MayhemHud : MonoBehaviour
    {
        [SerializeField] MayhemArena arena;
        [SerializeField] Text survival, ability, face, countdown, health, knockouts, reveal;
        [SerializeField] Image lifeFill;
        [SerializeField] GameObject debugPanel, defeatedPanel;
        [SerializeField] RectTransform debugBounds;
        [SerializeField] Text densityText;
        [SerializeField] float[] densitySteps = { .25f, .5f, 1f, 2f, 4f, 8f };
        int densityIndex = 2;
        InputAction debugShortcut;

        // Un événement d'entrée capte aussi un appui relâché avant la prochaine image.
        void OnEnable()
        {
            debugShortcut ??= new InputAction("Debug", InputActionType.Button, "<Keyboard>/f1");
            debugShortcut.performed += ToggleDebug;
            debugShortcut.Enable();
        }

        void OnDisable()
        {
            debugShortcut.performed -= ToggleDebug;
            debugShortcut.Disable();
        }

        void OnDestroy() => debugShortcut?.Dispose();

        void ToggleDebug(InputAction.CallbackContext context) => debugPanel.SetActive(!debugPanel.activeSelf);

        public bool BlocksPointer(Vector2 screenPoint) => debugPanel.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(debugBounds, screenPoint);

        void Update()
        {
            MayhemPlayer player = arena.Player;
            MayhemDie die = arena.Die;
            Set(survival, $"{(int)arena.Elapsed / 60:00}:{(int)arena.Elapsed % 60:00}");
            Set(ability, player.AbilityName);
            Set(face, $"{player.Face:00}");
            Set(countdown, $"{die.Remaining:00.0} s");
            Set(health, Mathf.CeilToInt(player.Health).ToString());
            Set(knockouts, arena.Knockouts.ToString());
            lifeFill.rectTransform.localScale = new Vector3(player.LifeFraction, 1, 1);
            defeatedPanel.SetActive(player.Health <= 0);
            reveal.gameObject.SetActive(die.RevealedFace != 0);
            if (die.RevealedFace != 0)
                Set(reveal, $"{die.RevealedFace:00}  ·  {die.RevealedName}");
        }

        // Évite de reconstruire les glyphes quand l'affichage reste identique entre deux images.
        static void Set(Text field, string value)
        {
            if (field.text != value)
                field.text = value;
        }

        public void Roll() => arena.Die.ForceRoll();
        public void SelectFace(int faceNumber) => arena.Die.ForceRoll(faceNumber);
        public void ChangeDensity(int count)
        {
            densityIndex = Mathf.Clamp(densityIndex + count, 0, densitySteps.Length - 1);
            arena.Density = densitySteps[densityIndex];
            Set(densityText, $"Densité ×{arena.Density:0.##}");
        }

        public void Restart()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
        }
    }
}
