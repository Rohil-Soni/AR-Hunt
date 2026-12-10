using System.Collections.Generic;
using System.Linq;
using ARHunt.Core;
using ARHunt.Data;
using NUnit.Framework;
using UnityEngine;

namespace ARHunt.Tests
{
    public class HuntSessionTests
    {
        ZoneDatabase db;

        static Zone MakeZone(string id, int riddles, bool isFinal = false, string masterAnswer = "master")
        {
            var z = new Zone { id = id, isFinal = isFinal, masterRiddleText = "M " + id, masterAcceptedAnswers = new[] { masterAnswer } };
            for (int i = 1; i <= riddles; i++)
                z.riddles.Add(new TargetRiddle { targetId = $"{id}_{i}", acceptedAnswers = new[] { "a" + i }, points = 10 });
            return z;
        }

        [SetUp]
        public void SetUp()
        {
            db = ScriptableObject.CreateInstance<ZoneDatabase>();
            db.zones = new List<Zone> { MakeZone("Cafe", 2), MakeZone("CDC", 1), MakeZone("Delhi", 3), MakeZone("Final", 1, isFinal: true) };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(db);

        HuntSession NewSession(int seed = 1)
        {
            var s = new HuntSession(db);
            s.StartNew("TeamAlpha", new System.Random(seed));
            return s;
        }

        static void SolveZone(HuntSession s)
        {
            foreach (var r in s.CurrentZone.riddles) s.SubmitTargetAnswer(r, r.acceptedAnswers[0]);
            Assert.AreEqual(MasterAnswerResult.Correct, s.SubmitMasterAnswer("master"));
        }

        [Test]
        public void ZoneOrderIsAllNonFinalZonesThenFinal()
        {
            var s = NewSession();
            var order = s.Progress.zoneOrder;
            Assert.AreEqual(4, order.Count);
            Assert.AreEqual("Final", order.Last());
            CollectionAssert.AreEquivalent(new[] { "Cafe", "CDC", "Delhi" }, order.Take(3));
        }

        [Test]
        public void ZoneOrderIsShuffledPerSeed()
        {
            var orders = new HashSet<string>();
            for (int seed = 0; seed < 20; seed++) orders.Add(string.Join(",", NewSession(seed).Progress.zoneOrder));
            Assert.Greater(orders.Count, 1);
        }

        [Test]
        public void FinalWithoutContentIsSkipped()
        {
            db.zones.Find(z => z.isFinal).riddles.Clear();
            db.zones.Find(z => z.isFinal).masterRiddleText = "";
            var s = NewSession();
            CollectionAssert.DoesNotContain(s.Progress.zoneOrder, "Final");
            for (int i = 0; i < 3; i++) SolveZone(s);
            Assert.IsTrue(s.IsComplete);
        }

        [Test]
        public void OnlyCurrentZoneIsUnlocked()
        {
            var s = NewSession();
            foreach (var id in s.Progress.zoneOrder)
                Assert.AreEqual(id == s.CurrentZoneId, s.IsZoneUnlocked(id), id);
        }

        [Test]
        public void SameTargetScoresOnceAndCountsOnce()
        {
            var s = NewSession();
            var zone = s.CurrentZone;
            var r = zone.riddles[0];
            Assert.AreEqual(TargetAnswerResult.Correct, s.SubmitTargetAnswer(r, r.acceptedAnswers[0]));
            Assert.AreEqual(TargetAnswerResult.AlreadySolved, s.SubmitTargetAnswer(r, r.acceptedAnswers[0]));
            Assert.AreEqual(10, s.Progress.score);
            Assert.AreEqual(1, s.SolvedCountInZone(zone));
        }

        [Test]
        public void WrongAnswerScoresNothing()
        {
            var s = NewSession();
            Assert.AreEqual(TargetAnswerResult.Wrong, s.SubmitTargetAnswer(s.CurrentZone.riddles[0], "nope"));
            Assert.AreEqual(0, s.Progress.score);
        }

        [Test]
        public void RiddleFromAnotherZoneIsRejected()
        {
            var s = NewSession();
            var other = db.zones.First(z => z.id != s.CurrentZoneId);
            Assert.AreEqual(TargetAnswerResult.NotInCurrentZone, s.SubmitTargetAnswer(other.riddles[0], "a1"));
        }

        [Test]
        public void MasterOpensOnlyAfterAllDistinctTargets()
        {
            var s = NewSession();
            var zone = s.CurrentZone;
            for (int i = 0; i < zone.riddles.Count; i++)
            {
                Assert.IsFalse(s.IsMasterReady);
                Assert.AreEqual(MasterAnswerResult.NotReady, s.SubmitMasterAnswer("master"));
                s.SubmitTargetAnswer(zone.riddles[i], zone.riddles[i].acceptedAnswers[0]);
                s.SubmitTargetAnswer(zone.riddles[i], zone.riddles[i].acceptedAnswers[0]); // repeat must not count
            }
            Assert.IsTrue(s.IsMasterReady);
        }

        [Test]
        public void MasterAdvancesToNextZoneAndFinalUnlocksLast()
        {
            var s = NewSession();
            var first = s.CurrentZoneId;
            SolveZone(s);
            Assert.AreNotEqual(first, s.CurrentZoneId);
            Assert.IsTrue(s.IsZoneSolved(first));
            Assert.IsFalse(s.IsFinalUnlocked);

            SolveZone(s);
            SolveZone(s);
            Assert.IsTrue(s.IsFinalUnlocked);
            Assert.AreEqual("Final", s.CurrentZoneId);

            SolveZone(s);
            Assert.IsTrue(s.IsComplete);
            Assert.AreEqual(7 * 10 + 4 * 20, s.Progress.score); // 7 riddles, 4 master riddles
        }

        [Test]
        public void MissingMasterAnswerNeverStrandsATeam()
        {
            foreach (var z in db.zones) z.masterAcceptedAnswers = new string[0];
            var s = NewSession();
            foreach (var r in s.CurrentZone.riddles) s.SubmitTargetAnswer(r, r.acceptedAnswers[0]);
            Assert.AreEqual(MasterAnswerResult.Wrong, s.SubmitMasterAnswer("  "));
            Assert.AreEqual(MasterAnswerResult.Correct, s.SubmitMasterAnswer("anything"));
        }

        [Test]
        public void SaveAndReloadKeepsEverything()
        {
            var s = NewSession(7);
            var r = s.CurrentZone.riddles[0];
            s.SubmitTargetAnswer(r, r.acceptedAnswers[0]);
            s.Progress.elapsedSeconds = 123.5f;

            var json = JsonUtility.ToJson(s.Progress);
            var loaded = new HuntSession(db, JsonUtility.FromJson<HuntProgress>(json));
            loaded.ReconcileWithDatabase();

            CollectionAssert.AreEqual(s.Progress.zoneOrder, loaded.Progress.zoneOrder);
            Assert.AreEqual(s.CurrentZoneId, loaded.CurrentZoneId);
            Assert.AreEqual(10, loaded.Progress.score);
            Assert.AreEqual(123.5f, loaded.Progress.elapsedSeconds);
            Assert.IsTrue(loaded.IsTargetSolved(r.targetId));
            Assert.AreEqual(TargetAnswerResult.AlreadySolved, loaded.SubmitTargetAnswer(r, r.acceptedAnswers[0]));
        }

        [Test]
        public void ReconcileAddsNewZoneBeforeFinalAndDropsRemovedOne()
        {
            var s = NewSession(3);
            db.zones.RemoveAll(z => z.id == "CDC");
            db.zones.Add(MakeZone("Fountain", 1));
            s.ReconcileWithDatabase();
            CollectionAssert.DoesNotContain(s.Progress.zoneOrder, "CDC");
            Assert.AreEqual("Final", s.Progress.zoneOrder.Last());
            CollectionAssert.Contains(s.Progress.zoneOrder, "Fountain");
        }

        [Test]
        public void AliasResolvesDatabaseTypo()
        {
            db.aliases.Add(new TargetAlias { databaseName = "Cafe_typo", targetId = "Cafe_1" });
            Assert.AreEqual("Cafe_1", db.ResolveTargetId("Cafe_typo"));
            Assert.AreEqual("Cafe_2", db.ResolveTargetId("Cafe_2"));
        }

        [Test]
        public void TeamListIsCaseInsensitiveAndFallsBackToAnyName()
        {
            var t = new TeamList();
            t.SetFromText("# comment\nTeamAlpha\n  TechSquad \n");
            Assert.IsTrue(t.IsAllowed("teamalpha"));
            Assert.IsTrue(t.IsAllowed("TECHSQUAD"));
            Assert.IsFalse(t.IsAllowed("Other"));
            Assert.IsFalse(t.IsAllowed(" "));

            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("any non-empty team name"));
            t.SetFromText(null);
            Assert.IsTrue(t.IsAllowed("Anyone"));
        }

        [Test]
        public void ClueChainVisitsEveryTargetWhateverTheFirstScan()
        {
            var zone = MakeZone("Loop", 5);
            db.zones = new List<Zone> { zone };
            for (int first = 0; first < zone.riddles.Count; first++)
            {
                var s = NewSession();
                var visited = new List<string>();
                var current = zone.riddles[first];
                while (current != null)
                {
                    Assert.AreEqual(TargetAnswerResult.Correct, s.SubmitTargetAnswer(current, current.acceptedAnswers[0]));
                    visited.Add(current.targetId);
                    current = s.CurrentNextClueTarget;
                }
                CollectionAssert.AreEquivalent(zone.riddles.Select(r => r.targetId), visited, "start " + first);
                Assert.IsTrue(s.IsMasterReady);
            }
        }

        [Test]
        public void ClueSkipsTargetsSolvedOutOfOrder()
        {
            var zone = MakeZone("Loop", 4);
            db.zones = new List<Zone> { zone };
            var s = NewSession();
            s.SubmitTargetAnswer(zone.riddles[2], "a3");          // scanned 3 first
            Assert.AreEqual("Loop_4", s.CurrentNextClueTarget.targetId);
            s.SubmitTargetAnswer(zone.riddles[0], "a1");          // ignored the clue, found 1
            Assert.AreEqual("Loop_2", s.CurrentNextClueTarget.targetId);
            s.SubmitTargetAnswer(zone.riddles[1], "a2");
            Assert.AreEqual("Loop_4", s.CurrentNextClueTarget.targetId); // wraps round, skips solved 3 and 1
        }

        [Test]
        public void NoClueBeforeTheFirstSolveInAZone()
        {
            var s = NewSession();
            Assert.IsNull(s.CurrentNextClueTarget);
        }

        [Test]
        public void NewTeamHasNotSeenTheRules()
        {
            Assert.IsFalse(NewSession().Progress.rulesSeen);
        }

        [Test]
        public void RulesSeenSurvivesSaveAndReload()
        {
            var s = NewSession();
            s.Progress.rulesSeen = true;
            var loaded = new HuntSession(db, JsonUtility.FromJson<HuntProgress>(JsonUtility.ToJson(s.Progress)));
            loaded.InferRulesSeenForOldSaves();
            Assert.IsTrue(loaded.Progress.rulesSeen);
        }

        [Test]
        public void AfterResetTheNextTeamSeesTheRulesAgain()
        {
            var s = NewSession();
            s.Progress.rulesSeen = true;
            var fresh = new HuntSession(db);          // what GameState.ResetProgress creates
            fresh.StartNew("TechSquad", new System.Random(2));
            Assert.IsFalse(fresh.Progress.rulesSeen);
        }

        [Test]
        public void OldSaveWithProgressCountsAsRulesSeen()
        {
            var s = NewSession();
            var r = s.CurrentZone.riddles[0];
            s.SubmitTargetAnswer(r, r.acceptedAnswers[0]);
            var json = JsonUtility.ToJson(s.Progress).Replace(",\"rulesSeen\":false", "");   // a save from before the field existed
            var loaded = new HuntSession(db, JsonUtility.FromJson<HuntProgress>(json));
            loaded.InferRulesSeenForOldSaves();
            Assert.IsTrue(loaded.Progress.rulesSeen);

            var untouched = new HuntSession(db, JsonUtility.FromJson<HuntProgress>(JsonUtility.ToJson(NewSession().Progress)));
            untouched.InferRulesSeenForOldSaves();
            Assert.IsFalse(untouched.Progress.rulesSeen);    // no progress yet: show the rules
        }

        [Test]
        public void DefaultRulesHaveSixPages()
        {
            var pages = RulesContent.DefaultPages();
            Assert.AreEqual(6, pages.Count);
            foreach (var p in pages) Assert.IsFalse(string.IsNullOrWhiteSpace(p.title) || string.IsNullOrWhiteSpace(p.body));
        }
    }
}
