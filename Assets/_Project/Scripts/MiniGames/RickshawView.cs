using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Rickshaw hazard: dashed red warning line with a label, then the vehicle driving across.</summary>
    public class RickshawView : MonoBehaviour
    {
        public Transform vehicle;
        public Transform warning;
        public TextMesh warningLabel;

        public void HideAll()
        {
            if (vehicle.gameObject.activeSelf) vehicle.gameObject.SetActive(false);
            if (warning.gameObject.activeSelf) warning.gameObject.SetActive(false);
        }

        public void ShowWarning(float worldY, float labelWorldX, string label)
        {
            if (vehicle.gameObject.activeSelf) vehicle.gameObject.SetActive(false);
            if (!warning.gameObject.activeSelf) warning.gameObject.SetActive(true);
            warning.position = new Vector3(0f, worldY, 0f);
            var lp = warningLabel.transform.position;
            warningLabel.transform.position = new Vector3(labelWorldX, lp.y, lp.z);
            if (warningLabel.text != label) warningLabel.text = label;
        }

        public void ShowVehicle(Vector3 worldPos, int dir)
        {
            if (warning.gameObject.activeSelf) warning.gameObject.SetActive(false);
            if (!vehicle.gameObject.activeSelf) vehicle.gameObject.SetActive(true);
            vehicle.position = worldPos;
            vehicle.localScale = new Vector3(dir >= 0 ? 1f : -1f, 1f, 1f);
        }
    }
}
