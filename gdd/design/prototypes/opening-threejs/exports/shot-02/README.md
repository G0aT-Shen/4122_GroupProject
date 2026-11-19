# Shot 02 - An Investigator

**Latest status: Shot 02 has passed.** The user explicitly said "02过了，来做03" on 2026-11-19. Continue with the [Shot 03 handoff](../shot-03/README.md). This directory retains the Shot 02 generation inputs and blockout; the user's acceptance does not identify a newly supplied final MP4 for archiving here.

## Reference images and prompts

1. **Image 1: `01-style-reference.png`** - the user-approved Shot 01 screenshot, copied unchanged. It controls the film's palette, light, material rendering and painted treatment. The screenshot's surrounding margins are not part of the new scene.
2. **Image 2: `02-nate-identity.png`** - the original official Nate portrait, copied unchanged. It controls the face, hat, blue-grey coat/scarf, brass left arm and cane. Never mirror it.
3. **Video 1: `shot-02-blockout-720p.mp4`** - the isolated eight-second blockout. It supplies broad staging, relative positions and camera movement. The layered portrait is a placeholder; the final shot places a life-size Nate on the floor beside the desk. `first-frame.png` is available as a still layout reference.

**Current prompt: concise Chinese, as explicitly requested by the user.** Use `shot-02-prompt.txt` with Video 1 and Images 1 and 2. It defines each reference's role, the scene contents, character/environment action, camera movement and output size. A separate finished keyframe is not a prerequisite for this prompt. The earlier English video prompt is preserved as `shot-02-prompt-previous-en.txt`; the English keyframe prompt is an optional earlier approach. The Chinese prompt is an authoring instruction; on-screen text and the editorial narration remain English.

The essential constraints are included in the current prompt. `shot-02-negative.txt` is retained from the earlier handoff as an optional additional field. The shared image and portrait have different roles; neither is a picture of the final interior. Do not use the old three-column style-comparison board as a generation frame.

## Content and timing

- Story: introduce Nate Ward as an investigator in his British study before departure. The room is separate from the later quarantine-station home on the outer reef.
- Picture: Nate beside the working desk, lamp, papers and rainy window; patient forward movement. Performance stays subtle. A close study of the arm belongs to Shot 06, and the father/letter/journal reveals remain in their later shots.
- Duration: **8 seconds**, corresponding to **00:06-00:14** in the full animatic.
- Video: **1280 x 720, 16:9, 30 fps, H.264/yuv420p**, picture only. The clean blockout has no audio, UI, subtitles, letterbox bars or crossfade into Shot 03.
- Editorial subtitle: **[My name is Nate Ward. I am an investigator.]** Suggested display is 0.8-7.2 seconds. Use `shot-02-narration.srt` in editing. The character does not speak on camera. No voice or sound effects are requested.
- Typography: English only; conventional serif narration. Fountain-pen lettering belongs only to letters, journals and written paper props. Exact document text can be composited later.

## Files and verification

`first-frame.png`, `middle-frame.png`, `last-frame.png` and `review.jpg` are exact decoded blockout samples. `metadata.json` and `decode-verification.txt` record complete MP4 verification. `sources.json` records the copied reference assets and hashes. The preview page plays the clean MP4 and displays the editorial subtitle separately from the video.

Verification completed: all 240 frames decode, duration is exactly 8.00 seconds, and the MP4 has no audio stream. The first, middle and last decoded frames were inspected. Browser playback advances at the expected 1280 x 720 size, both prompts and reference images load, and the browser reports no errors or warnings. `preview.jpg` records the playback page. The ZIP archive passes its integrity check.

The blockout uses the existing layered portrait and simple geometry. It is a reference for shot intent and movement, not a finished performance or approved character rendering. Shot 02's generated result still needs visual review for identity, scale, left-arm consistency and stable movement.

To regenerate locally: run `node export-server.cjs`, open `/?export=02&t=6` on that server and click **Export Shot 02 Frames**. Then run `encode-shot.py --shot 02 --ffmpeg PATH_TO_FFMPEG`. The encoder verifies all 240 frames and removes only the 240 known temporary PNGs after success.
