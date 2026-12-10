# Device test plan

Run with a development APK (**AR-Hunt > Build > Development APK** → `apk/ARHunt-dev.apk`) and `tools/logcat.sh` recording. Mark each phone's column ✅ / ❌ and attach the logcat file for any ❌.

Phones: **Low** = an older Android 10/11 phone, **Mid**, **High**.

| # | Test | Expected | Low | Mid | High |
|---|---|---|---|---|---|
| 1 | Fresh install, allow camera | Login screen; no crash | | | |
| 2 | Fresh install, **deny** camera, enter a zone | Banner "Camera access is off" with ALLOW / SETTINGS; SETTINGS opens the app's settings page | | | |
| 3 | Login with a name from `teams.txt` | Map | | | |
| 4 | Login with an unknown name | "Unknown team name. Try again." | | | |
| 5 | Login without `teams.txt` in the build | Any non-empty name works | | | |
| 6 | Map | Only the GO zone can be tapped; chip shows `GO x/y`; other zones LOCKED or DONE; Final last | | | |
| 7 | On the Map | Camera light off after a few seconds | | | |
| 8 | Enter a zone, go Back, repeat 5+ times | Feed back within ~2 s every time | | | |
| 9 | Scan with nothing in view | "No target in view…" hint; no popup | | | |
| 10 | Scan a target from another zone | "This target belongs to …" | | | |
| 11 | Each zone end to end on site, **indoor and outdoor light** | Every target opens its riddle; all checkboxes tick; master riddle opens; next zone unlocks | | | |
| 12 | Wrong answer; answer with different case / spaces / hyphens | Wrong: "Not quite"; variants accepted | | | |
| 13 | Correct answer | CORRECT! view; CONTINUE; rescan the sign → confetti + plaque with the next clue; hint shows "Next clue" | | | |
| 14 | Look away from a solved sign and back | Plaque hides while not tracked; reappears with confetti, never floating in the wrong place | | | |
| 15 | Scan a solved sign again (also after an app restart) | "Already solved"; its plaque and clue appear | | | |
| 16 | Follow the clue chain from a random first target | Clues lead through every target in the zone, then "master riddle is unlocked" | | | |
| 17 | Tracking lost mid-scan, then regained | Tracking line goes back to "Searching…" then "Target in view" without flicker | | | |
| 18 | Nehru statue from front, front-left and front-right | Locks within ~5 s; "Line up the statue" hint after 5 s of nothing | | | |
| 19 | App to background during a riddle; app killed and reopened | Resumes on the Map with the same team, score, solved targets and roughly the same time | | | |
| 20 | Android Back on each screen | Riddle / master: "You can't go back…"; zone → Map; Map / Login / Victory: "Press back again to exit", second press exits | | | |
| 21 | Camera button in a zone; SAVE PHOTO on Victory | Toast "Photo saved to Gallery"; picture in Gallery › Pictures › AR-Hunt without buttons; SHARE opens the share sheet | | | |
| 22 | Long-press THE MAP (or VICTORY!) for 3 s | "Reset this phone?"; RESET → Login; CANCEL keeps everything | | | |
| 23 | Keyboard open in a riddle | Answer field stays above the keyboard; Done submits | | | |
| 24 | Phone with a notch / punch-hole camera | Nothing under the notch | | | |
| 25 | 20 minutes of continuous scanning | No crash; FPS above 25 (debug block); phone not too hot | | | |
| 26 | Complete the whole hunt | Victory with team, score and time | | | |
| 27 | 4-finger tap (development build) | Debug block hides / shows | | | |

Record failures as GitHub issues with the step number, the phone, a screenshot and the logcat file.
