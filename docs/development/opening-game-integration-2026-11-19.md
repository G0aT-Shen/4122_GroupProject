# Opening film and new-save flow — 2026-11-19

> 开发记录署名：Shen Hanyang

The user-confirmed flow is: a new save plays the finished opening film, the image turns black, the menu appears gradually, Start plays the original black-screen objective subtitle and voice, and the existing quarantine-station home becomes playable.

Current acceptance requirements:

- The menu holds on black for one second, then fades in over three seconds. Controls remain blocked until the fade finishes.
- Each independent save sees the opening once. Returning to a viewed save opens the ordinary menu directly. Creating another save starts a fresh opening.
- The film receipt is stored when the film finishes or the player explicitly skips it. If the player quits at the menu, returning to that save skips the film but retains the objective after Start.
- The objective receipt is stored when its segment finishes or is explicitly skipped. Existing saves from schema versions 1–4 skip the new opening; loading them does not rewrite the file.
- The film, its original audio and English objective text come from the finished 1080p edit. Ordinary menu settings and save management continue to use the existing game systems.

Implementation uses `CampaignOpeningSequence`, installed by `CampaignStartMenu` in the existing `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity` scene. The finished film is bundled at `Assets/StreamingAssets/Opening/opening-film.mp4`. It pauses at 108.45835 seconds (frame 6501 at 60000/1001 fps), before the final objective. The same VideoPlayer resumes that tail after Start, keeping picture and recorded voice together. Playback uses unscaled time while gameplay remains paused. World music and ambience are muted during the sequence and restored after the reveal.

Save schema 5 adds `openingPresentationStage`: 0 is a new save, 1 means the film has been seen, and 2 means the objective has finished. These receipts use the existing atomic progress transaction. Save switching already reloads the playable scene, so every slot consults its own receipt.

Validation: 51 focused EditMode tests passed for per-slot receipt persistence, older-save compatibility, failed writes and existing save/progress regressions. All eight focused PlayMode tests passed for playback at paused game time, film skipping, natural menu gating, the full black-hold/fade duration, duplicate Start input, objective completion, control restoration, reopening a viewed profile, a separate new profile and the existing ferry transition. Results are in `docs/evidence/current/opening-game-integration-2026-11-19/`.

Earlier playback tests stalled in the inactive Unity window under its current Play Focused preview mode. `Application.isFocused` and the test runner's background flag did not expose the condition. Native window activation and Game View focus restored video advancement, after which all eight tests passed. The temporary DSP-clock experiment was reverted; the shipped sequence retains unscaled game time. The earlier broad window-inventory attempt timed out; a later direct native-window inventory succeeded and the game window/menu were inspected. No continuous film review or audio listening is claimed. The user watched the first in-game integration and requested the slower menu and per-save policy recorded above.

To preview normally, open the existing playable scene and enter Play mode. Use Save Management to create a separate new investigation when checking the complete opening again. Escape / gamepad B skips the current cinematic segment.
