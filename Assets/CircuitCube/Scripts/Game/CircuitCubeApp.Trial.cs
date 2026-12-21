using CircuitCube.UI;
using UnityEngine;

namespace CircuitCube.Game
{
    /// <summary>
    /// Shape trial (see <see cref="ShapeTrial"/>): a rewarded ad on the next locked shape's card plays its first levels.
    /// Trial levels run like debug levels: nothing is saved but the trial count, no stars, no leaderboard.
    /// </summary>
    public sealed partial class CircuitCubeApp
    {
        int _trialGroup = -1;

        /// <summary>The level in play (or just won) is a shape trial level.</summary>
        bool InTrial => _trialGroup >= 0 && !InFtue && _weeklySlot == 0;

        void ReplayLevel()
        {
            if (InTrial) StartTrialLevel(_group, _level.Number);
            else StartLevel(_group, _level.Number);
        }

        /// <summary>The trial button or note on a shape card of the Shapes screen.</summary>
        void SetTrialCard(ShapeCard card, int g)
        {
            var info = GameData.Group(g);
            int pre = ShapeTrial.Before(g);
            switch (ShapeTrial.StateOf(g))
            {
                case ShapeTrial.Kind.Offer:
                    card.SetTrial(Loc.F("Try {0} levels", ShapeTrial.Levels), null, () => OfferTrial(g), AdsGate.On);   // the AD badge marks the ad
                    break;
                case ShapeTrial.Kind.Playing:
                    card.SetTrial(Loc.F("Continue trial · {0} / {1}", CubeSave.TrialWon(g), ShapeTrial.Levels), null,
                        () => StartTrialLevel(g, ShapeTrial.NextLevel(g)));
                    break;
                case ShapeTrial.Kind.NeedLevels:
                    card.SetTrial(null, Loc.F("Beat {0} levels of {1} to try {2}", ShapeTrial.AfterLevels, Loc.T(GameData.Group(pre).name), Loc.T(info.name))
                        + " (" + Mathf.Min(CubeSave.Beaten(pre), ShapeTrial.AfterLevels) + " / " + ShapeTrial.AfterLevels + ")", null);
                    break;
                default:
                    card.SetTrial(null, null, null);
                    break;
            }
        }

        void OfferTrial(int g)
        {
            if (_busy || _state != State.Shapes || ShapeTrial.StateOf(g) != ShapeTrial.Kind.Offer) return;
            string id = GameData.GroupId(g);
            GameAnalytics.Log("trial_offer_tap", ("shape", id));
            WithAd(AdPlacement.Trial, () =>
            {
                CubeSave.SetTrialWon(g, 0);
                GameAnalytics.Log("trial_start", ("shape", id));
                StartTrialLevel(g, 1);
            });
        }

        void StartTrialLevel(int g, int number)
        {
            if (GameData.LevelDataAt(g, number) == null)
            {
                ShowTip(Loc.T("More levels need the internet"), Loc.T("Connect to the internet and try again."), Loc.T("OK"), null);
                return;
            }
            StartLevel(g, number, true, true);
            GameAnalytics.Log("trial_level_start", ("shape", GameData.GroupId(g)), ("level", number));
        }

        /// <summary>A trial level won: count it (only the trial count is saved).</summary>
        void TrialWon()
        {
            int g = _trialGroup;
            if (_level.Number > CubeSave.TrialWon(g)) CubeSave.SetTrialWon(g, Mathf.Min(_level.Number, ShapeTrial.Levels));
            GameAnalytics.Log("trial_level_win", ("shape", GameData.GroupId(g)), ("level", _level.Number), ("moves", _moves));
        }

        /// <summary>"Next level" after a trial level: the next one, or the end of the trial.</summary>
        void TrialNext()
        {
            int g = _trialGroup;
            if (CubeSave.TrialWon(g) < ShapeTrial.Levels) { StartTrialLevel(g, ShapeTrial.NextLevel(g)); return; }
            UI.Result.gameObject.SetActive(false);
            var info = GameData.Group(g);
            int pre = ShapeTrial.Before(g);
            GameAnalytics.Log("trial_done", ("shape", info.id));
            string how = UnlockHint(GameData.Unlock(g), pre, CubeSave.TotalStarHalves);
            bool back = pre >= 0 && CubeSave.GroupOpen(pre);
            ShowTip(Loc.F("{0}: trial complete", Loc.T(info.name)),
                Loc.F("Unlock {0} to keep playing it:", Loc.T(info.name)) + "\n\n" + how,
                back ? Loc.F("Play {0}", Loc.T(GameData.Group(pre).name)) : Loc.T("OK"),
                () => { if (back) StartLevel(pre, CubeSave.Unlocked(pre)); else ShowShapes(); });
        }

        /// <summary>The result card line after a real win in the shape before a trial: where the trial is.</summary>
        string TrialNudge()
        {
            int next = ShapeTrial.NextLocked();
            if (next < 0 || ShapeTrial.Before(next) != _group) return "";
            string name = Loc.T(GameData.Group(next).name);
            switch (ShapeTrial.StateOf(next))
            {
                case ShapeTrial.Kind.Offer:
                    return Loc.F("New: try {0} now on the Shapes screen!", name);
                case ShapeTrial.Kind.NeedLevels:
                    int left = ShapeTrial.AfterLevels - CubeSave.Beaten(_group);
                    return left > 0 && left <= 3 ? Loc.F("{0} more levels to try {1}", left, name) : "";
                default:
                    return "";
            }
        }

        /// <summary>The result card line after a trial level.</summary>
        string TrialResultNote() => InTrial ? Loc.F("Trial {0} / {1} · stars here do not count", _level.Number, ShapeTrial.Levels) : "";
    }
}
