# Shot 11B — The Surgery

Direct local export of the existing animatic, requested with Shots 11A–11D. Timeline start: 92 seconds. Existing Husk portrait with operating chair, workbench and parts cabinet. No surgical action or transaction.

- `shot-11B-blockout-720p.mp4`: six seconds, 1280 × 720, 16:9, 30 fps, 180 frames, H.264/yuv420p, silent, clean picture. No subtitle or title overlay and no crossfade into the next shot.
- `shot-11B-narration.srt` and `shot-11B-narration.txt`: separate bracketed English editorial narration. Use conventional type.

This preserves the actual layered home artwork and existing character portraits; it does not add rigged character animation or model refinement. No video-model generation or new generation prompt is included.

Export with `?export=11B&t=92`; encode with `encode-shot.py --shot 11B --ffmpeg PATH_TO_FFMPEG`.

Verification: all 180 frames decoded successfully; six seconds, 1280 x 720, 30 fps and no audio stream confirmed. First, middle and last decoded frames were visually inspected. Browser playback reached the six-second endpoint with no media error. The user has not yet approved this export’s appearance.
