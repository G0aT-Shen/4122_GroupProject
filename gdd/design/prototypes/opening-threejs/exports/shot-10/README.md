# Shot 10 — Sight and Hearsay

Direct local export requested by the user. Eight seconds, timeline 01:08–01:16: return to Nate after the underwater shadow, with a restrained camera approach and the existing field-note insert. The camera leaves room above his hat. The existing portrait and note animation are retained.

- `shot-10-blockout-720p.mp4`: 1280 × 720, 16:9, 30 fps, 240 frames, H.264/yuv420p, silent, clean picture, no UI, subtitle overlay or crossfade into Shot 11.
- `shot-10-narration.srt` and `shot-10-narration.txt`: separate bracketed English editorial narration: **[Father taught me to keep what I heard separate from what I saw.]** Use conventional subtitle type; handwriting stays on written paper props.

Export with `?export=10&t=68`; encode with `encode-shot.py --shot 10 --ffmpeg PATH_TO_FFMPEG`. No model generation, new generation prompt or reference-image handoff is required for this direct-export request. This retains the local animatic's layered portrait and field-note insert; it does not add a new acted writing performance.

Verification: all 240 MP4 frames decoded; eight seconds, 1280 × 720, 30 fps and no audio stream. First/middle/last decoded samples were visually inspected, including the complete hat and character framing. Browser playback reached the eight-second endpoint without a media error. The user has not yet approved this shot's appearance.
