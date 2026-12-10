using System;
using System.Collections.Generic;
using ARHunt.Data;

namespace ARHunt.Core
{
    /// <summary>
    /// The hunt rules, without Unity scene objects (Edit Mode tests use this directly).
    /// One score; each target scores once; the master riddle opens after
    /// <see cref="Zone.RequiredSolveCount"/> distinct solves in the current zone; zones are played
    /// in <see cref="HuntProgress.zoneOrder"/>, the Final zone last.
    /// </summary>
    public class HuntSession
    {
        public ZoneDatabase Database { get; }
        public HuntProgress Progress { get; private set; }

        public HuntSession(ZoneDatabase database, HuntProgress progress = null)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
            Progress = progress ?? new HuntProgress();
        }

        // ---------- setup ----------

        /// <summary>New hunt for a team: shuffled non-final zones, then the Final zone if it has content.</summary>
        public void StartNew(string teamName, Random rng)
        {
            Progress = new HuntProgress { teamName = teamName.Trim(), zoneOrder = BuildZoneOrder(Database, rng) };
        }

        public static List<string> BuildZoneOrder(ZoneDatabase db, Random rng)
        {
            var order = new List<string>();
            foreach (var z in db.zones)
                if (z != null && !z.isFinal && !string.IsNullOrWhiteSpace(z.id) && z.HasContent) order.Add(z.id);

            if (db.randomiseOrder && rng != null)
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

            var final = db.FinalZone;
            if (final != null && final.HasContent) order.Add(final.id);
            return order;
        }

        /// <summary>
        /// After loading a save: drop zones that no longer exist and add new ones before Final,
        /// so content edits between app versions never strand a team.
        /// </summary>
        public void ReconcileWithDatabase()
        {
            var valid = BuildZoneOrder(Database, null);
            var order = Progress.zoneOrder ?? new List<string>();
            order.RemoveAll(id => !valid.Contains(id));
            string finalId = Database.FinalZone != null && Database.FinalZone.HasContent ? Database.FinalZone.id : null;
            foreach (var id in valid)
                if (!order.Contains(id))
                {
                    int insertAt = finalId != null && order.Contains(finalId) ? order.IndexOf(finalId) : order.Count;
                    order.Insert(id == finalId ? order.Count : insertAt, id);
                }
            Progress.zoneOrder = order;
            Progress.currentZoneIndex = Math.Max(0, Math.Min(Progress.currentZoneIndex, order.Count));
        }

        /// <summary>
        /// Saves written before the rules guide existed have no rulesSeen flag. A team that already made
        /// progress has clearly played, so it counts as having seen the rules (no guide on resume).
        /// </summary>
        public void InferRulesSeenForOldSaves()
        {
            if (Progress.rulesSeen) return;
            if (Progress.score > 0 || Progress.solvedTargetIds.Count > 0 || Progress.currentZoneIndex > 0) Progress.rulesSeen = true;
        }

        // ---------- queries ----------

        public bool IsComplete => Progress.zoneOrder.Count == 0 || Progress.currentZoneIndex >= Progress.zoneOrder.Count;

        public string CurrentZoneId => IsComplete ? null : Progress.zoneOrder[Progress.currentZoneIndex];

        public Zone CurrentZone => CurrentZoneId != null && Database.TryGetZone(CurrentZoneId, out var z) ? z : null;

        public bool IsZoneUnlocked(string zoneId) => CurrentZoneId != null && string.Equals(CurrentZoneId, zoneId, StringComparison.OrdinalIgnoreCase);

        public bool IsZoneSolved(string zoneId) => Progress.solvedZoneIds.Exists(z => string.Equals(z, zoneId, StringComparison.OrdinalIgnoreCase));

        public bool IsTargetSolved(string targetId) => Progress.solvedTargetIds.Contains(targetId);

        /// <summary>True once every non-final zone in the order is solved.</summary>
        public bool IsFinalUnlocked
        {
            get
            {
                foreach (var id in Progress.zoneOrder)
                    if (Database.TryGetZone(id, out var z) && !z.isFinal && !IsZoneSolved(id)) return false;
                return true;
            }
        }

        public int SolvedCountInZone(Zone zone)
        {
            if (zone?.riddles == null) return 0;
            int n = 0;
            foreach (var r in zone.riddles)
                if (r != null && IsTargetSolved(r.targetId)) n++;
            return n;
        }

        /// <summary>
        /// Clue chain: the next UNSOLVED target after <paramref name="afterTargetId"/> in the zone's riddle
        /// order, wrapping round. Whatever target a team scans first, following these clues visits every
        /// target. Null when every target in the zone is solved or <paramref name="afterTargetId"/> isn't in it.
        /// </summary>
        public TargetRiddle NextClueTarget(Zone zone, string afterTargetId)
        {
            if (zone?.riddles == null || zone.riddles.Count == 0) return null;
            int start = zone.riddles.FindIndex(r => r != null && r.targetId == afterTargetId);
            if (start < 0) return null;
            int n = zone.riddles.Count;
            for (int k = 1; k <= n; k++)
            {
                var r = zone.riddles[(start + k) % n];
                if (r != null && !IsTargetSolved(r.targetId)) return r;
            }
            return null;
        }

        /// <summary>Next clue target in the current zone, after the last target this team solved there.</summary>
        public TargetRiddle CurrentNextClueTarget => NextClueTarget(CurrentZone, Progress.lastSolvedTargetId);

        public bool IsMasterReady => CurrentZone != null && SolvedCountInZone(CurrentZone) >= CurrentZone.RequiredSolveCount;

        // ---------- actions ----------

        public TargetAnswerResult SubmitTargetAnswer(TargetRiddle riddle, string input)
        {
            var zone = CurrentZone;
            if (riddle == null || zone == null || !zone.riddles.Contains(riddle)) return TargetAnswerResult.NotInCurrentZone;
            if (IsTargetSolved(riddle.targetId)) return TargetAnswerResult.AlreadySolved;
            if (!AnswerMatcher.IsMatch(input, riddle.acceptedAnswers)) return TargetAnswerResult.Wrong;

            Progress.solvedTargetIds.Add(riddle.targetId);
            Progress.lastSolvedTargetId = riddle.targetId;
            Progress.score += riddle.points;
            return TargetAnswerResult.Correct;
        }

        public MasterAnswerResult SubmitMasterAnswer(string input)
        {
            var zone = CurrentZone;
            if (zone == null || !IsMasterReady) return MasterAnswerResult.NotReady;

            bool ok = AnswerMatcher.HasAnyAnswer(zone.masterAcceptedAnswers)
                ? AnswerMatcher.IsMatch(input, zone.masterAcceptedAnswers)
                : AnswerMatcher.Normalize(input).Length > 0; // misconfigured zone: never strand a team (validator flags it)
            if (!ok) return MasterAnswerResult.Wrong;

            Progress.score += zone.masterPoints;
            if (!IsZoneSolved(zone.id)) Progress.solvedZoneIds.Add(zone.id);
            Progress.currentZoneIndex++;
            return MasterAnswerResult.Correct;
        }
    }
}
