using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Your rickshaw on the road: body, roof, wheels, boost flame and a "Stuck!" label.</summary>
    public class RaceRickshawView : MonoBehaviour
    {
        public SpriteRenderer body;
        public GameObject flame;
        public TextMesh stuckLabel;

        public void SetColor(Color c) => body.color = c;

        public void Render(Vector3 pos, bool boosting, bool stuck, string stuckText)
        {
            transform.position = pos;
            if (flame.activeSelf != boosting) flame.SetActive(boosting);
            if (stuckLabel.gameObject.activeSelf != stuck) stuckLabel.gameObject.SetActive(stuck);
            if (stuck && stuckLabel.text != stuckText) stuckLabel.text = stuckText;
        }
    }
}
