using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Keeps the whole field visible on any portrait or landscape aspect.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        public float fieldWidth = 340f;
        public float fieldHeight = 470f;
        public float pixelsPerUnit = 50f;
        [Tooltip("Extra space around the field, as a fraction.")]
        public float margin = 0.04f;

        Camera cam;
        float lastAspect = -1f;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (Mathf.Approximately(cam.aspect, lastAspect)) return;
            lastAspect = cam.aspect;
            float halfH = fieldHeight * 0.5f / pixelsPerUnit;
            float halfW = fieldWidth * 0.5f / pixelsPerUnit;
            cam.orthographicSize = Mathf.Max(halfH, halfW / cam.aspect) * (1f + margin);
        }
    }
}
