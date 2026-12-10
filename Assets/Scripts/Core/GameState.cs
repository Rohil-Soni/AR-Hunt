using System;
using System.Collections.Generic;
using ARHunt.AR;
using ARHunt.Data;
using UnityEngine;
using Vuforia;

namespace ARHunt.Core
{
    /// <summary>
    /// The single source of truth for the hunt: current screen, team, score, timer, zone order and
    /// solved targets. Lives on ARSystems. UI, camera and scanner only react to <see cref="StateChanged"/>
    /// and call the methods below; nothing else changes game state.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public class GameState : MonoBehaviour
    {
        const float AutosaveSeconds = 10f;

        [SerializeField] ZoneDatabase database;
        [Tooltip("Spawned on a target when its riddle is solved (Assets/Prefabs/ARCelebration.prefab).")]
        [SerializeField] ARCelebration celebrationPrefab;
        [Tooltip("The AR camera; the celebration plaque faces it.")]
        [SerializeField] Camera arCamera;

        public const string MasterUnlockedClue = "All targets here are solved! The master riddle is unlocked.";

        readonly Dictionary<string, ARCelebration> spawnedRewards = new Dictionary<string, ARCelebration>();
        readonly TeamList teams = new TeamList();
        Transform activeTargetTransform;
        TargetRiddle pendingCelebration;
        Transform pendingCelebrationTarget;
        string rescanPendingTargetId;
        bool appPaused;
        float autosaveTimer;
        bool started;

        public ZoneDatabase Database => database;
        public HuntSession Session { get; private set; }
        public GameStateId State { get; private set; } = GameStateId.Login;

        /// <summary>The riddle open in the Riddle state (null otherwise).</summary>
        public TargetRiddle ActiveRiddle { get; private set; }

        public string TeamName => Session?.Progress.teamName ?? "";
        public int Score => Session?.Progress.score ?? 0;
        public float ElapsedSeconds => Session?.Progress.elapsedSeconds ?? 0f;
        public string CurrentZoneId => Session?.CurrentZoneId;
        public Zone CurrentZone => Session?.CurrentZone;
        public bool IsInZone => State == GameStateId.Scanning || State == GameStateId.Riddle || State == GameStateId.MasterRiddle;

        public event Action<GameStateId> StateChanged;
        /// <summary>Points from the last correct target answer (for the success screen).</summary>
        public int LastPoints { get; private set; }

        /// <summary>
        /// The clue to the next target in the current zone ("near the …"), following the clue chain from
        /// the last solved target; the master-riddle message once all are solved; null before the first solve.
        /// </summary>
        public string NextClueText
        {
            get
            {
                var zone = CurrentZone;
                if (zone == null || Session == null) return null;
                var last = zone.riddles.Find(r => r.targetId == Session.Progress.lastSolvedTargetId);
                return last == null ? null : ClueAfter(last);
            }
        }

        /// <summary>True after a correct answer until the solved sign is seen again (its celebration and clue appear).</summary>
        public bool IsRescanPending => rescanPendingTargetId != null;

        /// <summary>The solved target's celebration became visible: the next clue is revealed.</summary>
        public event Action ClueRevealed;

        /// <summary>Clue shown after solving <paramref name="solved"/>: the next unsolved target's hint, or the master riddle message.</summary>
        public string ClueAfter(TargetRiddle solved)
        {
            var zone = CurrentZone;
            if (zone == null || solved == null || Session == null) return null;
            var next = Session.NextClueTarget(zone, solved.targetId);
            if (next != null)
                return string.IsNullOrWhiteSpace(next.locationHint) ? $"Find target {zone.riddles.IndexOf(next) + 1} of {zone.DisplayNameOrId}." : next.locationHint;
            return Session.IsMasterReady ? MasterUnlockedClue : null;
        }

        /// <summary>Score, solved targets or zones changed.</summary>
        public event Action ProgressChanged;

        void Awake()
        {
            if (celebrationPrefab == null) Debug.LogError("[GameState] 'celebrationPrefab' is not set. Run AR-Hunt > Setup > Build AR Celebration.", this);
            if (arCamera == null) Debug.LogError("[GameState] 'arCamera' is not set.", this);
            if (database == null)
            {
                Debug.LogError("[GameState] 'database' is not set. Drag Assets/Data/ZoneDatabase.asset here.", this);
                enabled = false;
                return;
            }
            Session = new HuntSession(database);
        }

        void Start()
        {
            StartCoroutine(teams.Load());

            if (ProgressStore.TryLoad(out var saved))
            {
                Session = new HuntSession(database, saved);
                Session.ReconcileWithDatabase();
                Session.InferRulesSeenForOldSaves();
                Debug.Log($"[GameState] Resumed team '{saved.teamName}' (score {saved.score}).");
                SetState(Session.IsComplete ? GameStateId.Victory : GameStateId.Map, force: true);
            }
            else
            {
                SetState(GameStateId.Login, force: true);
            }
            started = true;
        }

        void Update()
        {
            if (appPaused || Session == null || !started) return;
            if (State == GameStateId.Login || State == GameStateId.Victory) return;

            Session.Progress.elapsedSeconds += Time.unscaledDeltaTime;
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= AutosaveSeconds) Save();
        }

        void OnApplicationPause(bool pause)
        {
            appPaused = pause;
            if (pause) Save();
        }

        void OnApplicationQuit() => Save();

        // ---------- navigation ----------

        public LoginResult Login(string teamName)
        {
            if (State != GameStateId.Login) return LoginResult.NotReady;
            if (!teams.Loaded) return LoginResult.NotReady;
            if (!teams.IsAllowed(teamName)) return LoginResult.InvalidTeam;

            Session.StartNew(teamName, new System.Random());
            Debug.Log($"[GameState] Team '{TeamName}' logged in. Zone order: {string.Join(" → ", Session.Progress.zoneOrder)}");
            ProgressChanged?.Invoke();
            SetState(Session.IsComplete ? GameStateId.Victory : GameStateId.Map);
            return LoginResult.Ok;
        }

        /// <summary>Map → zone. Only the current zone can be entered.</summary>
        public bool EnterZone(string zoneId)
        {
            if (State != GameStateId.Map || !Session.IsZoneUnlocked(zoneId)) return false;
            SetState(Session.IsMasterReady ? GameStateId.MasterRiddle : GameStateId.Scanning);
            return true;
        }

        /// <summary>Back button inside a zone. Progress is kept.</summary>
        public void BackToMap()
        {
            if (!IsInZone) return;
            ActiveRiddle = null;
            activeTargetTransform = null;
            rescanPendingTargetId = null;
            SetState(GameStateId.Map);
        }

        /// <summary>Called by ScanController on a match.</summary>
        public void OpenRiddle(TargetRiddle riddle, Transform target)
        {
            if (State != GameStateId.Scanning || riddle == null) return;
            ActiveRiddle = riddle;
            activeTargetTransform = target;
            SetState(GameStateId.Riddle);
        }

        /// <summary>Close the riddle dialog: back to scanning, or on to the master riddle when it is ready.</summary>
        public void CloseRiddle()
        {
            if (State != GameStateId.Riddle) return;
            // Play the AR celebration now that the dialog no longer covers the camera feed.
            if (pendingCelebration != null)
            {
                rescanPendingTargetId = pendingCelebration.targetId;
                SpawnReward(pendingCelebration, pendingCelebrationTarget);
            }
            pendingCelebration = null;
            pendingCelebrationTarget = null;
            ActiveRiddle = null;
            activeTargetTransform = null;
            SetState(Session.IsMasterReady ? GameStateId.MasterRiddle : GameStateId.Scanning);
        }

        // ---------- answers ----------

        public TargetAnswerResult SubmitTargetAnswer(string input)
        {
            if (State != GameStateId.Riddle || ActiveRiddle == null) return TargetAnswerResult.NotInCurrentZone;

            var result = Session.SubmitTargetAnswer(ActiveRiddle, input);
            if (result == TargetAnswerResult.Correct)
            {
                LastPoints = ActiveRiddle.points;
                pendingCelebration = ActiveRiddle;
                pendingCelebrationTarget = activeTargetTransform;
                RefreshCelebrationClues();
                Save();
                ProgressChanged?.Invoke();
            }
            return result;
        }

        public MasterAnswerResult SubmitMasterAnswer(string input)
        {
            if (State != GameStateId.MasterRiddle) return MasterAnswerResult.NotReady;

            var zone = Session.CurrentZone;
            if (zone != null && !AnswerMatcher.HasAnyAnswer(zone.masterAcceptedAnswers))
                Debug.LogError($"[GameState] Zone '{zone.id}' has no master answer; accepting any answer. Fill it in ZoneDatabase.", this);

            var result = Session.SubmitMasterAnswer(input);
            if (result == MasterAnswerResult.Correct)
            {
                Save();
                ProgressChanged?.Invoke();
                SetState(Session.IsComplete ? GameStateId.Victory : GameStateId.Map);
            }
            return result;
        }

        /// <summary>True when this team hasn't been through the "How to play" guide yet.</summary>
        public bool NeedsRules => Session != null && Session.Progress.HasTeam && !Session.Progress.rulesSeen;

        /// <summary>The team finished the guide (LET'S GO). Saved, so it is not shown again on resume.</summary>
        public void MarkRulesSeen()
        {
            if (Session == null || Session.Progress.rulesSeen) return;
            Session.Progress.rulesSeen = true;
            Save();
        }

        /// <summary>Admin reset: wipes the save and returns to Login.</summary>
        public void ResetProgress()
        {
            ProgressStore.Clear();
            foreach (var r in spawnedRewards.Values) if (r != null) Destroy(r.gameObject);
            spawnedRewards.Clear();
            Session = new HuntSession(database);
            ActiveRiddle = null;
            ProgressChanged?.Invoke();
            SetState(GameStateId.Login, force: true);
        }

        // ---------- helpers ----------

        /// <summary>
        /// A solved target was scanned again (e.g. after an app restart): make sure its celebration exists;
        /// it reveals itself while the target is tracked.
        /// </summary>
        public void ShowSolvedTarget(TargetRiddle riddle, Transform target)
        {
            if (riddle == null || target == null || !Session.IsTargetSolved(riddle.targetId)) return;
            SpawnReward(riddle, target);
        }

        static string PlaqueClue(string clue) =>
            string.IsNullOrEmpty(clue) ? "" : clue == MasterUnlockedClue ? clue : "<size=80%><color=#F2C46D>NEXT CLUE</color></size>\n" + clue;

        /// <summary>
        /// AR celebration (and the optional extra reward prefab) on the solved target, once. It follows the
        /// target's live tracking and appears when the sign is (re)scanned.
        /// </summary>
        void SpawnReward(TargetRiddle riddle, Transform target)
        {
            if (target == null || celebrationPrefab == null) return;
            if (spawnedRewards.TryGetValue(riddle.targetId, out var existing) && existing != null) return;

            var celebration = Instantiate(celebrationPrefab, target, false);
            celebration.transform.localPosition = riddle.rewardLocalOffset;
            celebration.transform.localRotation = Quaternion.identity;
            celebration.transform.localScale = Vector3.one * Mathf.Max(0.1f, riddle.rewardScale);
            if (riddle.rewardPrefab != null)
            {
                var reward = Instantiate(riddle.rewardPrefab, celebration.transform, false);
                reward.SetActive(true);
            }
            celebration.Revealed += c => OnCelebrationRevealed(riddle.targetId);
            celebration.Play(arCamera, target.GetComponent<ObserverBehaviour>(), $"SOLVED!  +{riddle.points}", PlaqueClue(ClueAfter(riddle)));
            spawnedRewards[riddle.targetId] = celebration;
        }

        void OnCelebrationRevealed(string targetId)
        {
            if (rescanPendingTargetId != targetId) return;
            rescanPendingTargetId = null;
            ClueRevealed?.Invoke();
        }

        /// <summary>Clues depend on what is solved, so refresh every plaque in the current zone.</summary>
        void RefreshCelebrationClues()
        {
            var zone = CurrentZone;
            if (zone == null) return;
            foreach (var r in zone.riddles)
                if (r != null && spawnedRewards.TryGetValue(r.targetId, out var c) && c != null) c.SetClue(PlaqueClue(ClueAfter(r)));
        }

        void SetState(GameStateId next, bool force = false)
        {
            if (!force && State == next) return;
            State = next;
            Save();
            StateChanged?.Invoke(next);
        }

        void Save()
        {
            autosaveTimer = 0f;
            if (Session != null && Session.Progress.HasTeam) ProgressStore.Save(Session.Progress);
        }
    }
}
