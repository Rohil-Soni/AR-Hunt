using System;
using System.Collections.Generic;
using ARHunt.Data;
using UnityEngine;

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

        readonly Dictionary<string, GameObject> spawnedRewards = new Dictionary<string, GameObject>();
        readonly TeamList teams = new TeamList();
        Transform activeTargetTransform;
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
        /// <summary>Score, solved targets or zones changed.</summary>
        public event Action ProgressChanged;

        void Awake()
        {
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
                SpawnReward(ActiveRiddle, activeTargetTransform);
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

        /// <summary>Admin reset: wipes the save and returns to Login.</summary>
        public void ResetProgress()
        {
            ProgressStore.Clear();
            foreach (var r in spawnedRewards.Values) if (r != null) Destroy(r);
            spawnedRewards.Clear();
            Session = new HuntSession(database);
            ActiveRiddle = null;
            ProgressChanged?.Invoke();
            SetState(GameStateId.Login, force: true);
        }

        // ---------- helpers ----------

        void SpawnReward(TargetRiddle riddle, Transform target)
        {
            if (riddle.rewardPrefab == null || target == null) return;
            if (spawnedRewards.TryGetValue(riddle.targetId, out var existing) && existing != null) return;

            var reward = Instantiate(riddle.rewardPrefab, target, false);
            reward.transform.localPosition = riddle.rewardLocalOffset;
            reward.transform.localRotation = Quaternion.identity;
            reward.transform.localScale = Vector3.one * riddle.rewardScale;
            reward.SetActive(true);
            spawnedRewards[riddle.targetId] = reward;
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
