using System.Collections;
using System.Collections.Generic;
using ARHunt.AR;
using ARHunt.Core;
using ARHunt.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ARHunt.UI
{
    /// <summary>
    /// TEMPORARY (Step A): drives the existing legacy-uGUI panels from <see cref="GameState"/>.
    /// Exactly the panels for the current state are shown; every button listener is added here in
    /// code (the scene has no Inspector button events). Step B replaces this with the new UI.
    /// References are filled by AR-Hunt > Setup.
    /// </summary>
    public class LegacyUIBridge : MonoBehaviour
    {
        const float CorrectAutoCloseSeconds = 2f;

        [Header("Systems")]
        [SerializeField] GameState gameState;
        [SerializeField] ScanController scanController;
        [SerializeField] TargetRegistry targetRegistry;

        [Header("Screens")]
        [SerializeField] GameObject background;
        [SerializeField] GameObject loginPanel;
        [SerializeField] GameObject mapPanel;
        [SerializeField] GameObject riddlePanel;
        [SerializeField] GameObject masterPanel;
        [SerializeField] GameObject victoryPanel;

        [Header("Login")]
        [SerializeField] InputField teamNameInput;
        [SerializeField] Button loginButton;
        [SerializeField] Text loginErrorText;

        [Header("Map")]
        [SerializeField] List<ZoneButtonBinding> zoneButtons = new List<ZoneButtonBinding>();

        [Header("Zone HUD")]
        [SerializeField] Button scanButton;
        [SerializeField] Button backButton;
        [Tooltip("Hint / scan result line. Shown on the Map and while scanning.")]
        [SerializeField] Text scanStatusText;
        [Tooltip("Live tracking chip: searching vs target in view.")]
        [SerializeField] Text trackingText;
        [SerializeField] Text scoreText;
        [SerializeField] Text timerText;

        [Header("Riddle dialog")]
        [SerializeField] Text riddleTitleText;
        [SerializeField] Text riddleBodyText;
        [SerializeField] Text riddleFeedbackText;
        [SerializeField] InputField riddleAnswerInput;
        [SerializeField] Button riddleSubmitButton;

        [Header("Master riddle dialog")]
        [SerializeField] Text masterTitleText;
        [SerializeField] Text masterBodyText;
        [SerializeField] Text masterFeedbackText;
        [SerializeField] InputField masterAnswerInput;
        [SerializeField] Button masterSubmitButton;

        [Header("Victory")]
        [SerializeField] Text victoryDetailsText;

        const float TrackingDebounceSeconds = 0.5f;
        static readonly Color Good = new Color(0.45f, 1f, 0.45f);
        static readonly Color Warn = new Color(1f, 0.85f, 0.3f);
        static readonly Color Bad = new Color(1f, 0.45f, 0.45f);

        Coroutine autoClose;
        float timerRefresh;
        bool shownInView;
        float inViewChangedAt;

        void Awake()
        {
            if (gameState == null) Debug.LogError("[LegacyUIBridge] 'gameState' is not set. Run AR-Hunt > Setup.", this);
            if (scanController == null) Debug.LogError("[LegacyUIBridge] 'scanController' is not set. Run AR-Hunt > Setup.", this);
            if (targetRegistry == null) Debug.LogError("[LegacyUIBridge] 'targetRegistry' is not set. Run AR-Hunt > Setup.", this);
        }

        void OnEnable()
        {
            if (gameState != null)
            {
                gameState.StateChanged += Refresh;
                gameState.ProgressChanged += RefreshProgress;
            }
            if (scanController != null) scanController.Scanned += OnScanned;

            AddListener(loginButton, OnLoginClicked);
            AddListener(scanButton, () => scanController?.Scan());
            AddListener(backButton, OnBackClicked);
            AddListener(riddleSubmitButton, OnRiddleSubmit);
            AddListener(masterSubmitButton, OnMasterSubmit);
            foreach (var b in zoneButtons)
            {
                string id = b.zoneId;
                AddListener(b.button, () => gameState.EnterZone(id));
            }
        }

        void OnDisable()
        {
            if (gameState != null)
            {
                gameState.StateChanged -= Refresh;
                gameState.ProgressChanged -= RefreshProgress;
            }
            if (scanController != null) scanController.Scanned -= OnScanned;

            RemoveListeners(loginButton, scanButton, backButton, riddleSubmitButton, masterSubmitButton);
            foreach (var b in zoneButtons) RemoveListeners(b.button);
        }

        void Update()
        {
            UpdateTrackingChip();

            timerRefresh -= Time.unscaledDeltaTime;
            if (timerRefresh > 0f || timerText == null || gameState == null) return;
            timerRefresh = 0.5f;
            timerText.text = "Time " + FormatTime(gameState.ElapsedSeconds);
        }

        // ---------- state → panels ----------

        void Refresh(GameStateId state)
        {
            if (autoClose != null) { StopCoroutine(autoClose); autoClose = null; }

            bool inZone = state == GameStateId.Scanning || state == GameStateId.Riddle || state == GameStateId.MasterRiddle;

            SetActive(background, !inZone);          // camera feed must be visible inside a zone
            SetActive(loginPanel, state == GameStateId.Login);
            SetActive(mapPanel, state == GameStateId.Map);
            SetActive(riddlePanel, state == GameStateId.Riddle);
            SetActive(masterPanel, state == GameStateId.MasterRiddle);
            SetActive(victoryPanel, state == GameStateId.Victory);
            SetActive(scanButton, state == GameStateId.Scanning);
            SetActive(backButton, inZone);
            SetActive(scanStatusText, state == GameStateId.Scanning || state == GameStateId.Map);
            SetActive(trackingText, state == GameStateId.Scanning);
            SetActive(scoreText, state != GameStateId.Login);
            SetActive(timerText, state != GameStateId.Login);

            switch (state)
            {
                case GameStateId.Login:
                    SetFeedback(loginErrorText, "Enter your team name and tap Login.", Color.white);
                    break;
                case GameStateId.Map:
                    RefreshMap();
                    var next = gameState.CurrentZone;
                    SetFeedback(scanStatusText, next != null
                        ? $"Your next stop: {next.DisplayNameOrId}. Go there and tap it on the map."
                        : "All zones done!", Color.white);
                    break;
                case GameStateId.Scanning:
                    var zone = gameState.CurrentZone;
                    shownInView = false;
                    inViewChangedAt = -10f;
                    SetFeedback(scanStatusText, zone != null
                        ? $"{zone.DisplayNameOrId}: {gameState.Session.SolvedCountInZone(zone)} of {zone.RequiredSolveCount} solved. Find a target, then tap SCAN OBJECT."
                        : "", Color.white);
                    SetFeedback(trackingText, "Searching for targets...", Warn);
                    break;
                case GameStateId.Riddle:
                    ShowRiddle(gameState.ActiveRiddle);
                    break;
                case GameStateId.MasterRiddle:
                    ShowMaster(gameState.CurrentZone);
                    break;
                case GameStateId.Victory:
                    SetText(victoryDetailsText,
                        $"TEAM: {gameState.TeamName}\nFINAL SCORE: {gameState.Score} pts\nTOTAL TIME: {FormatTime(gameState.ElapsedSeconds)}\n\nShow this screen to the Event Admin!");
                    break;
            }
            RefreshProgress();
        }

        void RefreshProgress()
        {
            if (gameState == null) return;
            SetText(scoreText, "Score " + gameState.Score);
        }

        void RefreshMap()
        {
            var session = gameState.Session;
            foreach (var b in zoneButtons)
            {
                if (b.button == null) continue;
                bool exists = gameState.Database.TryGetZone(b.zoneId, out Zone zone) && zone.HasContent;
                bool solved = exists && session.IsZoneSolved(b.zoneId);
                bool unlocked = exists && session.IsZoneUnlocked(b.zoneId);

                b.button.interactable = unlocked;
                string name = exists ? zone.DisplayNameOrId : (string.IsNullOrEmpty(b.zoneId) ? "Final" : b.zoneId);
                SetText(b.label, !exists ? name + "\n(coming soon)"
                                 : solved ? name + "\n(done)"
                                 : unlocked ? name + "\n(go!)"
                                 : name);
            }
        }

        void ShowRiddle(TargetRiddle riddle)
        {
            if (riddle == null) return;
            SetText(riddleTitleText, riddle.title);
            SetText(riddleBodyText, riddle.text);
            SetFeedback(riddleFeedbackText, "Type your answer and tap Submit.", Color.white);
            if (riddleAnswerInput != null) riddleAnswerInput.text = "";
            if (riddleSubmitButton != null) riddleSubmitButton.interactable = true;
        }

        void ShowMaster(Zone zone)
        {
            if (zone == null) return;
            SetText(masterTitleText, zone.DisplayNameOrId + ": Master Riddle");
            SetText(masterBodyText, zone.masterRiddleText);
            SetFeedback(masterFeedbackText, "All targets here are solved! Answer the master riddle to unlock your next zone.", Warn);
            if (masterAnswerInput != null) masterAnswerInput.text = "";
        }

        // ---------- buttons ----------

        void OnLoginClicked()
        {
            string name = teamNameInput != null ? teamNameInput.text : "";
            switch (gameState.Login(name))
            {
                case LoginResult.InvalidTeam:
                    SetFeedback(loginErrorText, string.IsNullOrWhiteSpace(name) ? "Enter your team name." : "Unknown team name. Try again.", Bad);
                    break;
                case LoginResult.NotReady:
                    SetFeedback(loginErrorText, "Loading... tap Login again.", Color.yellow);
                    break;
            }
        }

        void OnBackClicked()
        {
            // Rohil, 2026-12-09: no going back until the open riddle is solved.
            switch (gameState.State)
            {
                case GameStateId.Riddle:
                    SetFeedback(riddleFeedbackText, "You can't go back until you solve this riddle.", Warn);
                    break;
                case GameStateId.MasterRiddle:
                    SetFeedback(masterFeedbackText, "You can't go back until you solve the master riddle.", Warn);
                    break;
                default:
                    gameState.BackToMap();
                    break;
            }
        }

        void OnScanned(ScanResult result, string target, string message)
        {
            if (gameState.State != GameStateId.Scanning) return;
            if (result == ScanResult.NothingTracked)
                message += " Hold the phone steady, 30 to 60 cm from the picture, in good light.";
            SetFeedback(scanStatusText, message, result == ScanResult.Matched ? Good : Warn);
        }

        /// <summary>Live chip while scanning; debounced so camera jitter does not make it flicker.</summary>
        void UpdateTrackingChip()
        {
            if (trackingText == null || targetRegistry == null || gameState == null || gameState.State != GameStateId.Scanning) return;
            bool inView = targetRegistry.IsAnyTargetTracked;
            if (inView == shownInView) { inViewChangedAt = Time.unscaledTime; return; }
            if (Time.unscaledTime - inViewChangedAt < TrackingDebounceSeconds) return;

            shownInView = inView;
            inViewChangedAt = Time.unscaledTime;
            if (inView) SetFeedback(trackingText, "Target in view: tap SCAN OBJECT", Good);
            else if (targetRegistry.IsModelTargetGuideNeeded) SetFeedback(trackingText, "Line up the statue with the outline", Warn);
            else SetFeedback(trackingText, "Searching for targets...", Warn);
        }

        void OnRiddleSubmit()
        {
            string input = riddleAnswerInput != null ? riddleAnswerInput.text : "";
            switch (gameState.SubmitTargetAnswer(input))
            {
                case TargetAnswerResult.Correct:
                    SetFeedback(riddleFeedbackText, gameState.Session.IsMasterReady
                        ? "Correct! That was the last one here. The master riddle opens next..."
                        : "Correct! Reward unlocked. Find the next target.", Good);
                    if (riddleSubmitButton != null) riddleSubmitButton.interactable = false;
                    autoClose = StartCoroutine(CloseRiddleAfter(CorrectAutoCloseSeconds));
                    break;
                case TargetAnswerResult.Wrong:
                    SetFeedback(riddleFeedbackText, "Not quite. Try again.", Bad);
                    break;
                case TargetAnswerResult.AlreadySolved:
                    SetFeedback(riddleFeedbackText, "Already solved.", Color.yellow);
                    break;
                default:
                    SetFeedback(riddleFeedbackText, "This riddle isn't in your current zone.", Color.yellow);
                    break;
            }
        }

        IEnumerator CloseRiddleAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            autoClose = null;
            gameState.CloseRiddle();
        }

        void OnMasterSubmit()
        {
            string input = masterAnswerInput != null ? masterAnswerInput.text : "";
            if (gameState.SubmitMasterAnswer(input) == MasterAnswerResult.Wrong)
                SetFeedback(masterFeedbackText, "Not quite. Try again.", Bad);
            // Correct: GameState moves to Map (next zone unlocked) or Victory.
        }

        // ---------- helpers ----------

        static void AddListener(Button b, UnityEngine.Events.UnityAction action)
        {
            if (b != null) b.onClick.AddListener(action);
        }

        static void RemoveListeners(params Button[] buttons)
        {
            foreach (var b in buttons) if (b != null) b.onClick.RemoveAllListeners();
        }

        static void SetActive(Component c, bool on) { if (c != null) SetActive(c.gameObject, on); }

        static void SetActive(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        static void SetText(Text t, string s) { if (t != null) t.text = s ?? ""; }

        static void SetFeedback(Text t, string s, Color c)
        {
            if (t == null) return;
            t.gameObject.SetActive(true);
            t.color = c;
            t.text = s;
        }

        static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
        }
    }
}
