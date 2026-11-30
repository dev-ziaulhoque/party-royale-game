using UnityEngine;
using UnityEngine.InputSystem;

namespace PartyRoyale.Players
{
    /// <summary>
    /// Local player input (Input System). The character accelerates toward the pointer, like the prototype:
    /// a mouse steers by hovering, a finger steers while touching. Boost: Space or the HUD button.
    /// Presses in the bottom band (where the Boost button sits) do not move the steering target.
    /// The mini-game reads <see cref="TargetWorld"/> and calls <see cref="ConsumeBoost"/>; physics is not done here.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] Camera worldCamera;
        [Tooltip("Fraction of screen height at the bottom reserved for the Boost button.")]
        [Range(0f, 0.5f)] [SerializeField] float ignoreBottomFraction = 0.16f;

        bool boostQueued;

        public bool HasTarget { get; private set; }
        public Vector2 TargetWorld { get; private set; }

        public void SetCamera(Camera cam) => worldCamera = cam;

        /// <summary>Forget the last target (new round).</summary>
        public void ResetInput()
        {
            HasTarget = false;
            boostQueued = false;
        }

        public void QueueBoost() => boostQueued = true;

        public bool ConsumeBoost()
        {
            bool b = boostQueued;
            boostQueued = false;
            return b;
        }

        void Update()
        {
            if (worldCamera == null) worldCamera = Camera.main;

            var pointer = Pointer.current;
            if (pointer != null && worldCamera != null)
            {
                bool isTouch = pointer is Touchscreen;
                if (!isTouch || pointer.press.isPressed)
                {
                    Vector2 screen = pointer.position.ReadValue();
                    bool onScreen = screen.x >= 0 && screen.y >= 0 && screen.x <= Screen.width && screen.y <= Screen.height;
                    if (onScreen && screen.y > Screen.height * ignoreBottomFraction)
                    {
                        Vector3 w = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
                        TargetWorld = new Vector2(w.x, w.y);
                        HasTarget = true;
                    }
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) boostQueued = true;
        }
    }
}
