namespace PartyRoyale.Core
{
    /// <summary>
    /// One seat's input for a tick, in field pixels (340 x 470). Arena/Bazar steer toward (TargetX, TargetY);
    /// Race uses TargetX / field width as the lane. Sent from clients to the host each network tick.
    /// </summary>
    public struct SeatInput
    {
        public float TargetX;
        public float TargetY;
        public bool Boost;
        /// <summary>False until the seat has sent any input (keeps the default target).</summary>
        public bool HasTarget;
    }

    /// <summary>
    /// A mini-game simulation whose full state can be copied into a float buffer on the host and applied on
    /// clients (state sync). Import also raises the visual events (eliminations, pickups, hits) the client
    /// would otherwise miss, by comparing with the previous state.
    /// </summary>
    public interface INetSim
    {
        /// <summary>Floats needed for the whole state.</summary>
        int StateSize { get; }
        void ExportState(float[] buffer);
        void ImportState(float[] buffer);
        /// <summary>Apply a human seat's input for the next step.</summary>
        void ApplyInput(int seat, in SeatInput input, int sensitivity);
        /// <summary>Hand a seat to the bot brain (disconnect takeover) or back to a human.</summary>
        void SetBot(int seat, bool bot);
        void Step();
        bool IsDone { get; }
        float Time { get; }
        int[] Standings();
    }
}
