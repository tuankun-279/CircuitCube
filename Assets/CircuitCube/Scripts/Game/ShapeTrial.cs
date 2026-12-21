using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// Trying the next shape before it opens. Once the player has beaten <c>trialAfterLevels</c> levels of the shape
    /// it unlocks from, one rewarded ad lets them play the first <c>trialLevels</c> levels of the next locked shape.
    /// Once per shape; trial wins give no stars and count for no unlock, so the way in stays the shape before.
    /// Only the first locked shape is offered (no skipping ahead).
    /// </summary>
    public static class ShapeTrial
    {
        public enum Kind
        {
            None,        // not the next locked shape, the shape is open, or trials are off
            NeedLevels,  // the next locked shape: beat more levels of the shape before it first
            Offer,       // an ad starts the trial
            Playing,     // trial started, levels left
            Done,        // all trial levels won
        }

        public static int Levels => Mathf.Max(0, GameData.Rules.trialLevels);
        public static int AfterLevels => Mathf.Max(0, GameData.Rules.trialAfterLevels);

        /// <summary>The first locked shape, or -1 when every shape is open.</summary>
        public static int NextLocked()
        {
            for (int g = 0; g < GameData.GroupCount; g++) if (!CubeSave.GroupOpen(g)) return g;
            return -1;
        }

        /// <summary>The shape <paramref name="group"/> unlocks from (its rule's group), or -1.</summary>
        public static int Before(int group) => GameData.IndexOf(GameData.Unlock(group).group);

        public static Kind StateOf(int group)
        {
            if (group < 0 || group != NextLocked()) return Kind.None;
            int pre = Before(group);
            if (pre < 0 || !CubeSave.GroupOpen(pre)) return Kind.None;
            return StateOf(Levels, AfterLevels, CubeSave.Beaten(pre), CubeSave.TrialWon(group));
        }

        /// <summary>The rule, pure for the tests. <paramref name="won"/> is -1 before the trial starts.</summary>
        public static Kind StateOf(int trialLevels, int afterLevels, int beatenBefore, int won)
        {
            if (trialLevels <= 0) return Kind.None;
            if (won >= trialLevels) return Kind.Done;
            if (won >= 0) return Kind.Playing;
            return beatenBefore >= afterLevels ? Kind.Offer : Kind.NeedLevels;
        }

        /// <summary>The trial level to play next (1-based).</summary>
        public static int NextLevel(int group) => Mathf.Clamp(CubeSave.TrialWon(group) + 1, 1, Mathf.Max(1, Levels));

        /// <summary>A trial is waiting for this player: an offer not taken yet, or levels left to play.</summary>
        public static bool Waiting()
        {
            var k = StateOf(NextLocked());
            return k == Kind.Offer || k == Kind.Playing;
        }
    }
}
