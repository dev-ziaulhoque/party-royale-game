using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Maps prototype field pixels (origin top-left, y down) to world units (origin at field centre, y up).
    /// </summary>
    public readonly struct FieldSpace
    {
        public readonly float Width, Height, PixelsPerUnit;

        public FieldSpace(float width, float height, float pixelsPerUnit)
        {
            Width = width; Height = height; PixelsPerUnit = pixelsPerUnit;
        }

        public Vector3 ToWorld(float x, float y) =>
            new Vector3((x - Width * 0.5f) / PixelsPerUnit, -(y - Height * 0.5f) / PixelsPerUnit, 0f);

        public float ToFieldX(float worldX) => worldX * PixelsPerUnit + Width * 0.5f;
        public float ToFieldY(float worldY) => -worldY * PixelsPerUnit + Height * 0.5f;
        public float Length(float pixels) => pixels / PixelsPerUnit;
    }
}
