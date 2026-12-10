using System.Collections.Generic;
using ARHunt.AR;
using ARHunt.Core;
using ARHunt.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ARHunt.UI
{
    /// <summary>
    /// Drives every screen from <see cref="GameState"/>: exactly the panels for the current state are
    /// shown, and every button listener is added here in code (no Inspector button events).
    /// The hierarchy and all references are created by AR-Hunt > Setup > Build UI.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        const float TrackingDebounceSeconds = 0.5f;

        public static readonly Color Gold = new Color(0.95f, 0.77f, 0.43f);
        public static readonly Color Cream = new Color(1f, 0.95f, 0.86f);
        public static readonly Color Good = new Color(0.47f, 0.92f, 0.47f);
        public static readonly Color Warn = new Color(1f, 0.84f, 0.35f);
        public static readonly Color Bad = new Color(1f, 0.5f, 0.45f);

        [Header("Systems")]
        [SerializeField] GameState gameState;
        [SerializeField] ScanController scanController;
        [SerializeField] TargetRegistry targetRegistry;

        [Header("Screens")]
        [SerializeField] GameObject background;
        [SerializeField] GameObject loginScreen;
        [SerializeField] GameObject mapScreen;
        [SerializeField] GameObject victoryScreen;
        [SerializeField] GameObject hud;
        [SerializeField] GameObject dialogDim;
        [SerializeField] GameObject riddleDialog;
        [SerializeField] GameObject masterDialog;

        [Header("Login")]
        [SerializeField] TMP_InputField teamInput;
        [SerializeField] Button loginButton;
        [SerializeField] TMP_Text loginMessage;

        [Header("Map")]
        [SerializeField] TMP_Text mapTeamLine;
        [SerializeField] TMP_Text mapNextStop;
        [SerializeField] RectTransform zoneListContent;
        [SerializeField] ZoneRow zoneRowTemplate;

        [Header("HUD")]
        [SerializeField] TMP_Text zoneTitle;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text trackingText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Button scanButton;
        [SerializeField] Button backButton;
        [SerializeField] RiddleChecklist checklist;

        [Header("Riddle dialog")]
        [SerializeField] TMP_Text riddleTitle;
        [SerializeField] TMP_Text riddleBody;
        [SerializeField] ScrollRect riddleScroll;
        [SerializeField] TMP_Text riddleFeedback;
        [SerializeField] TMP_InputField riddleInput;
        [SerializeField] Button riddleSubmit;
        [SerializeField] Button riddleBack;
        [Tooltip("Shown instead of the riddle after a correct answer.")]
        [SerializeField] GameObject riddleSuccess;
        [SerializeField] TMP_Text successPoints;
        [SerializeField] TMP_Text successClue;
        [SerializeField] Button continueButton;

        [Header("Master riddle dialog")]
        [SerializeField] TMP_Text masterTitle;
        [SerializeField] TMP_Text masterBody;
        [SerializeField] ScrollRect masterScroll;
        [SerializeField] TMP_Text masterFeedback;
        [SerializeField] TMP_InputField masterInput;
        [SerializeField] Button masterSubmit;
        [SerializeField] Button masterBack;

        [Header("Victory")]
        [SerializeField] TMP_Text victoryDetails;

        [Header("Photos")]
        [SerializeField] ScreenshotService screenshots;
        [SerializeField] Button hudPhotoButton;
        [SerializeField] Button victoryPhotoButton;

        [Tooltip("Full-screen white image flashed when a photo is taken.")]
        [SerializeField] Image photoFlash;

        [Header("Toast")]
        [SerializeField] GameObject toast;
        [SerializeField] TMP_Text toastText;
        [SerializeField] Button toastShareButton;

        [Header("Admin reset (long-press a title 3 s)")]
        [SerializeField] LongPress[] resetGestures = new LongPress[0];
        [SerializeField] GameObject resetDialog;
        [SerializeField] Button resetConfirm;
        [SerializeField] Button resetCancel;

        [Header("How to play")]
        [SerializeField] RulesContent rules;
        [SerializeField] GameObject rulesDialog;
        [SerializeField] TMP_Text rulesTitle;
        [SerializeField] TMP_Text rulesBody;
        [SerializeField] ScrollRect rulesScroll;
        [SerializeField] RectTransform rulesDots;
        [SerializeField] Image rulesDotTemplate;
        [SerializeField] Button rulesBack;
        [SerializeField] Button rulesNext;
        [SerializeField] TMP_Text rulesNextLabel;
        [SerializeField] Button rulesSkip;
        [SerializeField] Button mapHelpButton;

        [Header("Camera permission")]
        [SerializeField] GameObject permissionBanner;
        [SerializeField] Button permissionAllow;
        [SerializeField] Button permissionSettings;

        const float ToastSeconds = 3.5f;
        const float BackToExitSeconds = 2f;
        float toastHideAt = -1f;
        float lastBackPress = -10f;
        float permissionCheckAt;
        int rulesPage;
        bool rulesFromMap;
        readonly List<Image> rulesDotImages = new List<Image>();

        readonly List<ZoneRow> rows = new List<ZoneRow>();
        float timerRefresh;
        bool shownInView;
        float inViewChangedAt;

        void Awake()
        {
            if (gameState == null) Debug.LogError("[UIController] 'gameState' is not set. Run AR-Hunt > Setup > Build UI.", this);
            if (scanController == null) Debug.LogError("[UIController] 'scanController' is not set. Run AR-Hunt > Setup > Build UI.", this);
            if (targetRegistry == null) Debug.LogError("[UIController] 'targetRegistry' is not set. Run AR-Hunt > Setup > Build UI.", this);
            if (zoneRowTemplate != null) zoneRowTemplate.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (gameState != null)
            {
                gameState.StateChanged += Refresh;
                gameState.ProgressChanged += RefreshProgress;
                gameState.ClueRevealed += RefreshHint;
            }
            if (scanController != null) scanController.Scanned += OnScanned;

            Listen(loginButton, OnLoginClicked);
            Listen(scanButton, () => scanController?.Scan());
            Listen(backButton, () => gameState.BackToMap());
            Listen(riddleSubmit, OnRiddleSubmit);
            Listen(continueButton, () => gameState.CloseRiddle());
            Listen(hudPhotoButton, () => screenshots?.Capture());
            Listen(victoryPhotoButton, () => screenshots?.Capture());
            Listen(toastShareButton, () => screenshots?.ShareLast());
            Listen(resetCancel, () => SetActive(resetDialog, false));
            Listen(resetConfirm, OnResetConfirmed);
            Listen(permissionAllow, AndroidSettings.RequestCamera);
            Listen(rulesBack, () => ShowRulesPage(rulesPage - 1));
            Listen(rulesNext, OnRulesNext);
            Listen(rulesSkip, CloseRules);
            Listen(mapHelpButton, () => OpenRules(true));
            Listen(permissionSettings, AndroidSettings.OpenAppSettings);
            if (screenshots != null) { screenshots.Finished += OnPhotoFinished; screenshots.Captured += OnPhotoCaptured; }
            foreach (var g in resetGestures) if (g != null) g.LongPressed += OpenResetDialog;
            Listen(masterSubmit, OnMasterSubmit);
            Listen(riddleBack, () => SetLine(riddleFeedback, "You can't go back until you solve this riddle.", Warn));
            Listen(masterBack, () => SetLine(masterFeedback, "You can't go back until you solve the master riddle.", Warn));
            if (teamInput != null) teamInput.onSubmit.AddListener(_ => OnLoginClicked());
            if (riddleInput != null) riddleInput.onSubmit.AddListener(_ => OnRiddleSubmit());
            if (masterInput != null) masterInput.onSubmit.AddListener(_ => OnMasterSubmit());
        }

        void OnDisable()
        {
            if (gameState != null)
            {
                gameState.StateChanged -= Refresh;
                gameState.ProgressChanged -= RefreshProgress;
                gameState.ClueRevealed -= RefreshHint;
            }
            if (scanController != null) scanController.Scanned -= OnScanned;
            if (screenshots != null) { screenshots.Finished -= OnPhotoFinished; screenshots.Captured -= OnPhotoCaptured; }
            foreach (var g in resetGestures) if (g != null) g.LongPressed -= OpenResetDialog;
            foreach (var b in new[] { loginButton, scanButton, backButton, riddleSubmit, masterSubmit, riddleBack, masterBack, continueButton,
                                      hudPhotoButton, victoryPhotoButton, toastShareButton, resetCancel, resetConfirm, permissionAllow, permissionSettings,
                                      rulesBack, rulesNext, rulesSkip, mapHelpButton })
                if (b != null) b.onClick.RemoveAllListeners();
            foreach (var f in new[] { teamInput, riddleInput, masterInput })
                if (f != null) f.onSubmit.RemoveAllListeners();
        }

        void Update()
        {
            UpdateTrackingLine();
            var keyboard = Keyboard.current;                     // Android back button = Escape
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) OnBackPressed();
            if (toastHideAt > 0f && Time.unscaledTime >= toastHideAt) { toastHideAt = -1f; SetActive(toast, false); }
            UpdatePermissionBanner();
            timerRefresh -= Time.unscaledDeltaTime;
            if (timerRefresh > 0f || gameState == null) return;
            timerRefresh = 0.5f;
            SetText(timerText, FormatTime(gameState.ElapsedSeconds));
            if (gameState.State == GameStateId.Map) RefreshTeamLine();
        }

        // ---------- state → screens ----------

        void Refresh(GameStateId state)
        {

            bool inZone = gameState.IsInZone;
            bool dialog = state == GameStateId.Riddle || state == GameStateId.MasterRiddle;

            SetActive(background, !inZone);          // the camera feed must be visible inside a zone
            SetActive(loginScreen, state == GameStateId.Login);
            SetActive(mapScreen, state == GameStateId.Map);
            SetActive(victoryScreen, state == GameStateId.Victory);
            SetActive(hud, inZone);
            SetActive(dialogDim, dialog);
            SetActive(riddleDialog, state == GameStateId.Riddle);
            SetActive(masterDialog, state == GameStateId.MasterRiddle);
            if (state != GameStateId.Map) SetActive(rulesDialog, false);
            SetActive(scanButton, state == GameStateId.Scanning);
            SetActive(backButton, state == GameStateId.Scanning);
            if (trackingText != null) SetActive(trackingText.transform.parent.gameObject, state == GameStateId.Scanning);
            if (hintText != null) SetActive(hintText.transform.parent.gameObject, state == GameStateId.Scanning);

            switch (state)
            {
                case GameStateId.Login:
                    SetLine(loginMessage, "Enter your team name and tap Start.", Cream);
                    break;
                case GameStateId.Map:
                    RefreshMap();
                    if (gameState.NeedsRules) OpenRules(false);   // a new team: rules before the hunt
                    break;
                case GameStateId.Scanning:
                    var zone = gameState.CurrentZone;
                    SetText(zoneTitle, zone != null ? zone.DisplayNameOrId : "");
                    shownInView = false;
                    inViewChangedAt = -10f;
                    RefreshHint();
                    SetLine(trackingText, "Searching for targets...", Warn);
                    break;
                case GameStateId.Riddle:
                    ShowRiddle(gameState.ActiveRiddle);
                    break;
                case GameStateId.MasterRiddle:
                    ShowMaster(gameState.CurrentZone);
                    break;
                case GameStateId.Victory:
                    SetText(victoryDetails,
                        $"<b>{gameState.TeamName}</b>\n\nScore  <b>{gameState.Score}</b>\nTime  <b>{FormatTime(gameState.ElapsedSeconds)}</b>");
                    break;
            }
            RefreshProgress();
        }

        void RefreshProgress()
        {
            if (gameState == null) return;
            SetText(scoreText, "Score " + gameState.Score);
            if (gameState.State == GameStateId.Map) RefreshMap();
            if (checklist != null && gameState.IsInZone) checklist.Show(gameState.CurrentZone, gameState.Session);
        }

        // ---------- map ----------

        void BuildRowsOnce()
        {
            if (rows.Count > 0 || zoneRowTemplate == null || zoneListContent == null || gameState?.Database == null) return;

            var zones = new List<Zone>();
            foreach (var z in gameState.Database.zones) if (z != null && !z.isFinal) zones.Add(z);
            var final = gameState.Database.FinalZone;
            if (final != null) zones.Add(final);

            foreach (var z in zones)
            {
                var row = Instantiate(zoneRowTemplate, zoneListContent);
                row.gameObject.SetActive(true);
                row.name = "Row_" + z.id;
                row.zoneId = z.id;
                string id = z.id;
                row.button.onClick.AddListener(() => gameState.EnterZone(id));
                rows.Add(row);
            }
            if (final == null)
            {
                // No Final zone in the database yet: show it as "coming soon".
                var row = Instantiate(zoneRowTemplate, zoneListContent);
                row.gameObject.SetActive(true);
                row.name = "Row_Final";
                row.zoneId = "";
                rows.Add(row);
            }
        }

        void RefreshMap()
        {
            BuildRowsOnce();
            var session = gameState.Session;
            foreach (var row in rows)
            {
                bool exists = gameState.Database.TryGetZone(row.zoneId, out Zone zone) && zone.HasContent;
                string name = zone != null ? zone.DisplayNameOrId : "Final";
                if (!exists) { row.Set(name, "SOON", new Color(0.3f, 0.3f, 0.3f, 0.85f), false, false); continue; }

                bool solved = session.IsZoneSolved(row.zoneId);
                bool current = session.IsZoneUnlocked(row.zoneId);
                if (solved) row.Set(name, "DONE", new Color(0.18f, 0.45f, 0.2f, 0.95f), false, false);
                else if (current) row.Set(name, $"GO {session.SolvedCountInZone(zone)}/{zone.riddles.Count}", new Color(0.75f, 0.5f, 0.12f, 1f), true, true);
                else row.Set(name, zone.isFinal ? "LAST" : "LOCKED", new Color(0.25f, 0.2f, 0.15f, 0.9f), false, false);
            }

            var next = gameState.CurrentZone;
            SetLine(mapNextStop, next != null
                ? $"Your next stop: <b>{next.DisplayNameOrId}</b>. Go there, then tap GO."
                : "All zones done!", Cream);
            RefreshTeamLine();
        }

        void RefreshTeamLine()
        {
            SetText(mapTeamLine, $"{gameState.TeamName}   •   Score {gameState.Score}   •   {FormatTime(gameState.ElapsedSeconds)}");
        }

        // ---------- dialogs ----------

        void ShowRiddle(TargetRiddle riddle)
        {
            if (riddle == null) return;
            SetText(riddleTitle, string.IsNullOrWhiteSpace(riddle.title) ? "Riddle" : riddle.title);
            SetText(riddleBody, riddle.text);
            ShowRiddleSuccess(false);
            if (riddleScroll != null) riddleScroll.verticalNormalizedPosition = 1f;
            SetLine(riddleFeedback, "Type your answer and tap Submit.", Cream);
            if (riddleInput != null) riddleInput.text = "";
            if (riddleSubmit != null) riddleSubmit.interactable = true;
        }

        void ShowMaster(Zone zone)
        {
            if (zone == null) return;
            SetText(masterTitle, "Master Riddle\n<size=70%>" + zone.DisplayNameOrId + "</size>");
            SetText(masterBody, zone.masterRiddleText);
            if (masterScroll != null) masterScroll.verticalNormalizedPosition = 1f;
            SetLine(masterFeedback, "Every target here is solved! Answer this to unlock your next zone.", Warn);
            if (masterInput != null) masterInput.text = "";
        }

        // ---------- buttons ----------

        void OnLoginClicked()
        {
            if (gameState.State != GameStateId.Login) return;
            string name = teamInput != null ? teamInput.text : "";
            switch (gameState.Login(name))
            {
                case LoginResult.InvalidTeam:
                    SetLine(loginMessage, string.IsNullOrWhiteSpace(name) ? "Enter your team name." : "Unknown team name. Try again.", Bad);
                    break;
                case LoginResult.NotReady:
                    SetLine(loginMessage, "Loading... tap Start again.", Warn);
                    break;
            }
        }

        void OnScanned(ScanResult result, string target, string message)
        {
            if (gameState.State != GameStateId.Scanning) return;
            if (result == ScanResult.NothingTracked && message.StartsWith("No target"))
                message += " Hold the phone steady, 30 to 60 cm from the picture, in good light.";
            SetLine(hintText, message, result == ScanResult.Matched ? Good : Warn);
        }

        void OnRiddleSubmit()
        {
            if (gameState.State != GameStateId.Riddle || (riddleSubmit != null && !riddleSubmit.interactable)) return;
            string input = riddleInput != null ? riddleInput.text : "";
            switch (gameState.SubmitTargetAnswer(input))
            {
                case TargetAnswerResult.Correct:
                    SetText(successPoints, $"+{gameState.LastPoints} POINTS");
                    SetText(successClue, "<size=80%><color=#F2C46D>YOUR NEXT CLUE IS WAITING</color></size>\n" +
                                         "Tap CONTINUE, then point your camera at this sign again to reveal it.");
                    ShowRiddleSuccess(true);
                    break;
                case TargetAnswerResult.Wrong:
                    SetLine(riddleFeedback, string.IsNullOrWhiteSpace(input) ? "Type an answer first." : "Not quite. Try again.", Bad);
                    break;
                case TargetAnswerResult.AlreadySolved:
                    SetLine(riddleFeedback, "Already solved.", Warn);
                    break;
                default:
                    SetLine(riddleFeedback, "This riddle isn't in your current zone.", Warn);
                    break;
            }
        }

        // ---------- back button, photos, toast, admin reset, camera permission ----------

        void OnBackPressed()
        {
            if (resetDialog != null && resetDialog.activeSelf) { SetActive(resetDialog, false); return; }
            if (rulesDialog != null && rulesDialog.activeSelf)
            {
                if (rulesPage > 0) ShowRulesPage(rulesPage - 1);
                else if (rulesFromMap) CloseRules();
                else ShowToast("Read the rules, then tap LET'S GO.", false);
                return;
            }
            switch (gameState.State)
            {
                case GameStateId.Riddle:
                    if (riddleSuccess != null && riddleSuccess.activeSelf) gameState.CloseRiddle();
                    else SetLine(riddleFeedback, "You can't go back until you solve this riddle.", Warn);
                    break;
                case GameStateId.MasterRiddle:
                    SetLine(masterFeedback, "You can't go back until you solve the master riddle.", Warn);
                    break;
                case GameStateId.Scanning:
                    gameState.BackToMap();
                    break;
                default:
                    if (Time.unscaledTime - lastBackPress < BackToExitSeconds) Application.Quit();
                    else { lastBackPress = Time.unscaledTime; ShowToast("Press back again to exit.", false); }
                    break;
            }
        }

        void OnPhotoFinished(bool ok, string message) => ShowToast(message, ok && screenshots != null && screenshots.CanShare);

        void OnPhotoCaptured()
        {
            if (photoFlash != null) StartCoroutine(Flash());
        }

        System.Collections.IEnumerator Flash()
        {
            photoFlash.gameObject.SetActive(true);
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                photoFlash.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.75f, 0f, t / 0.3f));
                yield return null;
            }
            photoFlash.gameObject.SetActive(false);
        }

        void ShowToast(string message, bool share)
        {
            SetText(toastText, message);
            SetActive(toastShareButton, share);
            SetActive(toast, true);
            toastHideAt = Time.unscaledTime + (share ? ToastSeconds + 2f : ToastSeconds);
        }

        void OpenResetDialog() => SetActive(resetDialog, true);

        // ---------- How to play ----------

        int RulesPageCount => rules != null && rules.pages != null ? rules.pages.Count : 0;

        /// <summary>First showing after login (can't skip), or from the Map's "?" button (SKIP allowed).</summary>
        void OpenRules(bool fromMap)
        {
            if (RulesPageCount == 0 || rulesDialog == null) { gameState.MarkRulesSeen(); return; }
            rulesFromMap = fromMap;
            SetActive(rulesDialog, true);
            SetActive(rulesSkip, fromMap);
            ShowRulesPage(0);
        }

        void ShowRulesPage(int page)
        {
            int count = RulesPageCount;
            if (count == 0) return;
            rulesPage = Mathf.Clamp(page, 0, count - 1);
            var p = rules.pages[rulesPage];
            SetText(rulesTitle, p.title);
            SetText(rulesBody, p.body);
            if (rulesScroll != null) rulesScroll.verticalNormalizedPosition = 1f;

            if (rulesDotTemplate != null && rulesDots != null)
            {
                rulesDotTemplate.gameObject.SetActive(false);
                while (rulesDotImages.Count < count)
                {
                    var dot = Instantiate(rulesDotTemplate, rulesDots);
                    dot.gameObject.SetActive(true);
                    rulesDotImages.Add(dot);
                }
                for (int i = 0; i < rulesDotImages.Count; i++)
                {
                    rulesDotImages[i].gameObject.SetActive(i < count);
                    rulesDotImages[i].color = i == rulesPage ? Gold : new Color(1f, 0.95f, 0.86f, 0.3f);
                }
            }
            if (rulesBack != null) rulesBack.interactable = rulesPage > 0;
            SetText(rulesNextLabel, rulesPage == count - 1 ? "LET'S GO" : "NEXT");
        }

        void OnRulesNext()
        {
            if (rulesPage >= RulesPageCount - 1) CloseRules();
            else ShowRulesPage(rulesPage + 1);
        }

        void CloseRules()
        {
            SetActive(rulesDialog, false);
            gameState.MarkRulesSeen();
        }

        void OnResetConfirmed()
        {
            SetActive(resetDialog, false);
            gameState.ResetProgress();
            ShowToast("Progress reset. A new team can log in.", false);
        }

        void UpdatePermissionBanner()
        {
            if (permissionBanner == null || Time.unscaledTime < permissionCheckAt) return;
            permissionCheckAt = Time.unscaledTime + 1f;
            SetActive(permissionBanner, gameState != null && gameState.State == GameStateId.Scanning && !AndroidSettings.HasCamera());
        }

        /// <summary>Scan screen hint: rescan prompt, then the revealed next clue, else the default instruction.</summary>
        void RefreshHint()
        {
            if (gameState == null || gameState.State != GameStateId.Scanning) return;
            if (gameState.CurrentZone == null) { SetLine(hintText, "", Cream); return; }
            if (gameState.IsRescanPending)
            {
                SetLine(hintText, "<b>Rescan the sign</b> you just solved to reveal your next clue.", Warn);
                return;
            }
            string clue = gameState.NextClueText;
            if (clue != null) SetLine(hintText, clue == GameState.MasterUnlockedClue ? clue : "<b>Next clue:</b> " + clue, Gold);
            else SetLine(hintText, "Find any target in this zone and tap SCAN.", Cream);
        }

        /// <summary>Swap the riddle (text, answer, Submit, Back) for the success view, or back.</summary>
        void ShowRiddleSuccess(bool success)
        {
            SetActive(riddleSuccess, success);
            if (riddleScroll != null) SetActive(riddleScroll.gameObject, !success);
            SetActive(riddleFeedback, !success);
            SetActive(riddleInput, !success);
            SetActive(riddleSubmit, !success);
            SetActive(riddleBack, !success);
            SetActive(riddleTitle, !success);
        }

        void OnMasterSubmit()
        {
            if (gameState.State != GameStateId.MasterRiddle) return;
            string input = masterInput != null ? masterInput.text : "";
            if (gameState.SubmitMasterAnswer(input) == MasterAnswerResult.Wrong)
                SetLine(masterFeedback, string.IsNullOrWhiteSpace(input) ? "Type an answer first." : "Not quite. Try again.", Bad);
            // Correct: GameState moves on to the Map (next zone unlocked) or Victory.
        }

        /// <summary>Live line while scanning; debounced so camera jitter does not make it flicker.</summary>
        void UpdateTrackingLine()
        {
            if (trackingText == null || targetRegistry == null || gameState == null || gameState.State != GameStateId.Scanning) return;
            bool inView = targetRegistry.IsAnyTargetTracked;
            if (inView == shownInView) { inViewChangedAt = Time.unscaledTime; return; }
            if (Time.unscaledTime - inViewChangedAt < TrackingDebounceSeconds) return;

            shownInView = inView;
            inViewChangedAt = Time.unscaledTime;
            if (inView) SetLine(trackingText, "Target in view: tap SCAN", Good);
            else if (targetRegistry.IsModelTargetGuideNeeded) SetLine(trackingText, "Line up the statue with the outline", Warn);
            else SetLine(trackingText, "Searching for targets...", Warn);
        }

        // ---------- helpers ----------

        static void Listen(Button b, UnityEngine.Events.UnityAction action) { if (b != null) b.onClick.AddListener(action); }
        static void SetActive(Component c, bool on) { if (c != null) SetActive(c.gameObject, on); }
        static void SetActive(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }
        static void SetText(TMP_Text t, string s) { if (t != null) t.text = s ?? ""; }

        static void SetLine(TMP_Text t, string s, Color c)
        {
            if (t == null) return;
            t.color = c;
            t.text = s ?? "";
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.FloorToInt(seconds);
            return $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}";
        }
    }
}
