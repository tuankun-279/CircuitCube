using CircuitCube.Core;
using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// Hints the player keeps from level to level. A new player starts with <see cref="GameRules.hintStart"/>; every
    /// <see cref="GameRules.expertsPerHint"/> levels won at Expert for the first time add one, up to
    /// <see cref="GameRules.hintMax"/>. With none left, a rewarded ad gives one hint, at most
    /// <see cref="GameRules.hintAdsPerLevel"/> times a level. Kept in the profile (hintBank, expertCredit).
    /// </summary>
    public static class HintBank
    {
        /// <summary>Hints in the bank now.</summary>
        public static int Count => CubeSave.HintBank;

        /// <summary>Expert wins counted towards the next hint (0 to expertsPerHint).</summary>
        public static int Credit => CubeSave.ExpertCredit;

        public static int PerHint => Mathf.Max(1, GameData.Rules.expertsPerHint);

        /// <summary>Takes one hint from the bank. False when it is empty.</summary>
        public static bool Spend()
        {
            int bank = Count, credit = Credit;
            if (!Spend(ref bank, ref credit, GameData.Rules.hintMax, PerHint)) return false;
            CubeSave.SetHintBank(bank, credit);
            return true;
        }

        /// <summary>A level reached Expert for the first time. True when that earned a hint.</summary>
        public static bool AddExpert()
        {
            int bank = Count, credit = Credit;
            bool earned = AddExpert(ref bank, ref credit, GameData.Rules.hintMax, PerHint);
            CubeSave.SetHintBank(bank, credit);
            return earned;
        }

        // ---------------- the rules, pure for the tests ----------------

        /// <summary>
        /// One more Expert. Each <paramref name="perHint"/> of them turn into a hint; while the bank is full the count
        /// stops at <paramref name="perHint"/> and turns into a hint as soon as one is spent.
        /// </summary>
        public static bool AddExpert(ref int bank, ref int credit, int max, int perHint)
        {
            credit = Mathf.Min(credit + 1, perHint);
            return Convert(ref bank, ref credit, max, perHint);
        }

        public static bool Spend(ref int bank, ref int credit, int max, int perHint)
        {
            if (bank <= 0) return false;
            bank--;
            Convert(ref bank, ref credit, max, perHint);
            return true;
        }

        static bool Convert(ref int bank, ref int credit, int max, int perHint)
        {
            if (credit < perHint || bank >= max) return false;
            bank++;
            credit -= perHint;
            return true;
        }
    }
}
