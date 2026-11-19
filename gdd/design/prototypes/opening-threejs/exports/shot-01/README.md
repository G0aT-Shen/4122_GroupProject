# Shot 01 · Victorian Britain

This package contains the isolated blockout reference and an English prompt for video-model refinement. It is not a generated final-quality clip.

**Latest status: Shot 01 passed.** The user explicitly accepted the result and method on 2026-11-19 and requested Shot 02. The [approved image](../../art-direction/approved/shot-01-approved-reference.png) is the current appearance anchor. Prompt v2 and the earlier rejected result remain a record of the trials. The previous prompt and exclusions are preserved as `shot-01-prompt-v1.txt` and `shot-01-negative-v1.txt`. Continue with the [Shot 02 package](../shot-02/README.md).

| File | Purpose |
| --- | --- |
| `shot-01-blockout-720p.mp4` | Main upload reference: 6 seconds, 1280 × 720 (16:9), 30 fps, H.264, no audio stream |
| `shot-01-blockout.mp4` | Original 1920 × 1080 export used to make the 720p delivery |
| `shot-01-prompt.txt` | Current v2 English prompt, including overall film style; upload the MP4 as the structural/motion reference |
| `shot-01-negative.txt` | Optional exclusions, for models with a separate negative-prompt field |
| `first-frame.png`, `middle-frame.png`, `last-frame.png` | Exact reference frames from the exported clip |
| `review.jpg` | Three-frame review of the actual MP4 |
| `metadata.json` | Capture settings and video verification |
| `metadata-720p.json` | Delivery settings and verification for the 720p file |

The user’s video-model workflow accepts **720p**, so use `shot-01-blockout-720p.mp4` for upload. Subsequent shot handoffs should default to 1280 × 720, 16:9. The prompt specifies that output size.

Verification: both MP4 files decode to 180 frames over 6 seconds, contain no audio stream, and use H.264/yuv420p at 30 fps. The 720p delivery is 1280 × 720. The original export’s first, middle and last decoded frames were visually inspected; its browser playback had an advancing playhead and no errors. `preview.jpg` records that earlier 1080p playback page.

Only the city shot is included. The player interface, era title, chapter mark, subtitles, CSS letterbox bars and transition into Shot 02 are excluded. The original shot's camera, train motion, street geometry, lighting and procedural atmosphere are retained. The final reference sample is at 5.9667 seconds; the encoded clip contains 180 frames over exactly 6 seconds.

The v2 refinement uses semi-realistic painted illustration: grounded perspective and light, selective contours, fine brushwork, clear focal shapes, a restrained slate-blue/charcoal palette and small amber lights. The blockout controls framing and motion; its simple geometry and flat materials are replaced. Keep the world inhabited and subtly uneasy; no monster reveal belongs in this shot. The [reusable overall film style](../../art-direction/film-style-prompt.txt) also records character continuity for later shots. The comparison board contains labels and unrelated compositions; it is a discussion artifact, not a Shot 01 input frame.

Use a video-reference workflow when available. An image-to-video workflow can use `first-frame.png`, but a single still does not encode the full reference camera path or train timing. Exact generation controls depend on the selected model. No video-model run has been performed for this package.

Titles and other on-screen text are added during editing in conventional type. Shot 01 has no narration. The reference and requested output are silent.

To reproduce the reference frames: run `node export-server.cjs` from the prototype directory, open `http://127.0.0.1:4179/?export=01`, and use **Export Shot 01 Frames**. The explicit local export writes PNG frames to `.render-frames/shot-01/`.
