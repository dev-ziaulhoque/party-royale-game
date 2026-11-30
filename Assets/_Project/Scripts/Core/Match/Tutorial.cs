namespace PartyRoyale.Core
{
    public enum TutorialTip { Steer = 1, Boost = 2, Rewards = 3 }

    /// <summary>
    /// First-match tutorial (Build Guide section 7, Phase 6): three short tips, shown once ever.
    /// 1 at the first intro (steer), 2 a few seconds into the first round (Boost), 3 at the first round result
    /// (win coins, spend them in the Shop). Progress is saved so a quit mid-tutorial resumes where it stopped.
    /// </summary>
    public sealed class TutorialFlow
    {
        public const float BoostTipDelaySeconds = 3f;
        readonly System.Func<int> getStep;
        readonly System.Action<int> setStep;

        public TutorialFlow(System.Func<int> getStep, System.Action<int> setStep) { this.getStep = getStep; this.setStep = setStep; }

        public bool Done => getStep() >= 3;

        /// <summary>Returns the tip to show now, or null. Marks it as shown.</summary>
        public TutorialTip? Trigger(TutorialTip tip)
        {
            int step = getStep();
            if ((int)tip != step + 1) return null; // tips come in order, once each
            setStep((int)tip);
            return tip;
        }
    }
}
