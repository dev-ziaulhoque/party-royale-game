using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>One player circle: body, optional ring (white = you in solo, team colour in team modes), dash ghost.</summary>
    public class ArenaPlayerView : MonoBehaviour
    {
        public SpriteRenderer body;
        public SpriteRenderer ring;
        public SpriteRenderer ghost;

        /// <summary>Sizes in world units (prototype: body r 11, solo ring r+2, team ring r+3.5, 3 px wide).</summary>
        public void Setup(Color bodyColor, bool showRing, Color ringColor, float bodyDiameter, float ringDiameter, float ghostDiameter)
        {
            body.color = bodyColor;
            body.transform.localScale = new Vector3(bodyDiameter, bodyDiameter, 1f);
            ring.gameObject.SetActive(showRing);
            ring.color = ringColor;
            ring.transform.localScale = new Vector3(ringDiameter, ringDiameter, 1f);
            var g = bodyColor;
            g.a = 0.35f;
            ghost.color = g;
            ghost.transform.localScale = new Vector3(ghostDiameter, ghostDiameter, 1f);
            ghost.gameObject.SetActive(false);
        }

        public void Render(Vector3 position, bool dashing, Vector3 ghostPosition)
        {
            transform.position = position;
            if (ghost.gameObject.activeSelf != dashing) ghost.gameObject.SetActive(dashing);
            if (dashing) ghost.transform.position = ghostPosition;
        }
    }
}
