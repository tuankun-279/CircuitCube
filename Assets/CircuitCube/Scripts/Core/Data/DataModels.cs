using System;
using System.Collections.Generic;

namespace CircuitCube.Core
{
    // Level data, format v3. One class per file; JsonUtility reads and writes all of them.
    //   manifest.json            ManifestData   (index of groups: id + unlock rule only)
    //   groups/<id>.json         GroupData      (details, order chunks)
    //   orders/<id>/<k>.json     OrderChunk     (100 positions -> serials)
    //   levels/<id>/<0001>.json  LevelData      (one board, tiles string)
    //   shapes/voxel/<id>.json   VoxelShapeFile (free-form block shapes)

    /// <summary>
    /// When a group opens. From 1.4.2 a rule can ask for stars: the total stars won on every group (whole stars,
    /// half stars count as halves). With stars set, the level rule (beat level <see cref="cleared"/> of
    /// <see cref="group"/>) is a second way in, so a player who wins with few stars is never stuck; apps before 1.4.2
    /// only read the level rule.
    /// </summary>
    [Serializable] public class UnlockRule
    {
        public string group;   // empty (and no stars) = open from the start
        public int cleared;
        public int stars;      // total stars needed (0 = the level rule only)
        public int groupStars; // with stars: at least this many of them won in <see cref="group"/>, so no shape is skipped
        public bool IsNone => string.IsNullOrEmpty(group) && stars <= 0;

        /// <summary>Open with this many star halves on every group, this many levels beaten in <see cref="group"/>
        /// (-1 when that group is not in the game) and this many star halves won in it.</summary>
        public bool Opens(int starHalves, int groupBeaten, int groupStarHalves = 0)
        {
            if (IsNone) return true;
            if (stars > 0 && starHalves >= stars * 2 && (groupStars <= 0 || groupBeaten < 0 || groupStarHalves >= groupStars * 2)) return true;
            if (string.IsNullOrEmpty(group)) return false;
            if (groupBeaten < 0) return stars <= 0;   // prerequisite gone: open, unless stars decide
            return (stars <= 0 || cleared > 0) && groupBeaten >= cleared;
        }
    }

    [Serializable] public class GroupRef
    {
        public string id;
        public UnlockRule unlock = new UnlockRule();
    }

    [Serializable] public class GameRules
    {
        public int windowBack = 10, windowAhead = 10;
        public int hintsPerLevel = 3, hintPenalty = 1;
        // hints kept from level to level (HintBank): a new player gets hintStart, every expertsPerHint first-time Expert
        // wins add one up to hintMax; with none left a rewarded ad gives one, hintAdsPerLevel times a level.
        // hintsPerLevel now only limits the tutorial levels
        public int hintStart = 3, hintMax = 10, expertsPerHint = 10, hintAdsPerLevel = 1;
        // shape trial (ShapeTrial): after trialAfterLevels levels beaten in the shape before it, one rewarded ad lets the
        // player play the first trialLevels levels of the next locked shape, once; wins there count for nothing. 0 = off
        public int trialLevels = 3, trialAfterLevels = 10;
        // each undo costs a rewarded ad; a level allows this many
        public int undosPerLevel = 5;
        // 1 = a hint or an undo plays a rewarded ad first; 0 = free for everyone (closed test);
        // 2 = ads only on the devices listed in adsTesters. Switched from Level Lab
        public int adsOn = 1;
        // device codes (settings card, seven taps on the version line) that see ads while adsOn is 2; commas or spaces between
        public string adsTesters = "";
        // installed version codes below this get the full-screen Play update at start (0 = never forced)
        public int updateBelow = 0;
        public int minScore = 3, parScore = 6, overParScore = 5;
        // wasted moves (past the fewest taps to the finished board) a win may have and still count as par (3 stars, Expert)
        public int wasteAllowed = 3;
        // the old par slack (par + percent, at least min): only app versions before the wasted-moves rule read it
        public int expertSlackPercent = 15, expertSlackMin = 0;
    }

    [Serializable] public class ManifestData
    {
        public int schema = 3;
        public string minApp = "0.1.0";
        public int shapesVersion = 1;
        public GameRules rules = new GameRules();
        public List<GroupRef> groups = new List<GroupRef>();
        /// <summary>Publish number from Level Lab (content-v&lt;n&gt; tag in the repo).</summary>
        public int contentVersion;
        /// <summary>Where the files of this publish are served (an immutable tag on jsDelivr); empty = next to the manifest.</summary>
        public string cdn = "";
        /// <summary>The weekly challenge now open (empty id = none). Older apps ignore it.</summary>
        public ChallengeWeek challenge = new ChallengeWeek();
    }

    /// <summary>
    /// One weekly challenge: a set of <see cref="count"/> levels per shape, easiest first, ranked by fewest moves and then
    /// time. A player joins the sets of the shapes they have unlocked. Level files sit at
    /// challenge/&lt;id&gt;/&lt;group&gt;/&lt;slot&gt;.json (slot 1..count), next to the other files of the publish.
    /// </summary>
    [Serializable] public class ChallengeWeek
    {
        /// <summary>ISO week, e.g. "2026-W49"; also the version of the weekly boards it is ranked on.</summary>
        public string id = "";
        /// <summary>Opening time in UTC, ISO 8601 ("2026-12-03T00:00:00Z"); it stays open for <see cref="days"/>.</summary>
        public string start = "";
        public int days = 7;
        /// <summary>Group ids (shapes) that have a set this week.</summary>
        public List<string> groups = new List<string>();
        /// <summary>Levels per shape (files 1..count), easiest first.</summary>
        public int count = 3;
        public bool IsNone => string.IsNullOrEmpty(id);
        public bool Has(string group) => !IsNone && groups != null && groups.Contains(group);
        public static string LevelPath(string id, string group, int slot) => "challenge/" + id + "/" + group + "/" + slot + ".json";
    }

    [Serializable] public class ChunkInfo
    {
        public int index, version, count;
    }

    [Serializable] public class GroupData
    {
        public string id, name, blurb, icon;
        public bool endless, enable;
        public int levelCount;
        public int chunkSize = 100;
        // this group's own wasted moves allowed (see GameRules); -1 = use the manifest rule
        public int wasteAllowed = -1;
        // this group's own old par slack, read only by app versions before the wasted-moves rule; -1 = the manifest rule
        public int expertSlackPercent = -1, expertSlackMin = -1;
        public List<ChunkInfo> chunks = new List<ChunkInfo>();
    }

    [Serializable] public class OrderChunk
    {
        public string group;
        public int chunk, version;
        public List<int> levels = new List<int>();
        /// <summary>Revision of each level in <see cref="levels"/> (same order); a newer one is downloaded again.</summary>
        public List<int> revs = new List<int>();
    }

    [Serializable] public class GenInfo
    {
        public int ver;            // 0 = drawn by hand
        public long seed;
        public List<int> colors = new List<int>();
        public float scramble;
        public int minPar;
    }

    [Serializable] public class LevelData
    {
        public string id;
        public int serial;
        public string group;
        public int rev;
        public string shape;
        public int ports;
        public string tiles;
        public List<int> locked = new List<int>();
        public int par;
        public string check;
        public float difficulty;
        public List<string> tags = new List<string>();
        public GenInfo gen = new GenInfo();
        public List<int> hintOrder = new List<int>();
    }

    /// <summary>A free-form shape from the level data: unit block positions, flattened x0,y0,z0,x1,y1,z1…</summary>
    [Serializable] public class VoxelShapeFile
    {
        public string id;
        public string type = "voxel";
        public List<int> blocks = new List<int>();
    }

    // shapes.json: one list per shape type (only for tools and documentation; the game reads shape ids directly).
    [Serializable] public class NShapeDef { public string id; public int n; }
    [Serializable] public class BallShapeDef { public string id; public float r; }
    [Serializable] public class CrossShapeDef { public string id; public int arm, thick; }
    [Serializable] public class TowerShapeDef { public string id; public int w, h; }
    [Serializable] public class EllShapeDef { public string id; public int len, thick; }
    [Serializable] public class ShapeCatalogFile
    {
        public int version;
        public List<NShapeDef> cube = new List<NShapeDef>();
        public List<NShapeDef> tetra = new List<NShapeDef>();
        /// <summary>Octahedra: n x n triangles per face.</summary>
        public List<NShapeDef> octa = new List<NShapeDef>();
        /// <summary>Dodecahedra: n = 2 Kilominx (60 kites), 3 Megaminx (132 tiles).</summary>
        public List<NShapeDef> dodeca = new List<NShapeDef>();
        /// <summary>Balls of pentagons and hexagons: n = 1 soccer ball (32), 2..4 Goldberg GP(n,0).</summary>
        public List<NShapeDef> geo = new List<NShapeDef>();
        public List<BallShapeDef> ball = new List<BallShapeDef>();
        public List<CrossShapeDef> cross = new List<CrossShapeDef>();
        public List<TowerShapeDef> tower = new List<TowerShapeDef>();
        public List<EllShapeDef> ell = new List<EllShapeDef>();
    }
}
