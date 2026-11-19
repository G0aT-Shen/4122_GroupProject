# Shot 08 — Mist Harbor

Eight-second arrival reference, timeline 00:51–00:59. A small boat approaches the outer reef. The low quarantine station and its pier occupy the near left; the mainland harbor and pointed bell tower remain across a separate stretch of water. The tower echoes Shot 05's journal drawing. The shot ends afloat, before Shot 09's underwater shadow and Shot 11's docking.

Use the individual files in this order:

- Video 1: `shot-08-blockout-720p.mp4` — geography, composition, boat approach and restrained camera movement. Geometry and the cropped portrait supply blocking; final materials, natural seated posture and character integration come from the model.
- Image 1: `01-style-reference.png` — unchanged approved Shot 01 image, controlling painted treatment, materials, palette and lighting. Do not copy its street layout or screenshot margins.
- Image 2: `02-nate-identity.png` — unchanged official Nate portrait. Preserve the face, hat, coat/scarf, anatomical left prosthesis and right-hand cane. Do not mirror it or copy the backdrop or standing pose.
- Prompt: `shot-08-prompt.txt` — concise Chinese instructions. Explicitly select 16:9 landscape and 720p in the model interface.

Editorial narration: **[Mist Harbor. This is where my father’s trail went cold.]** The separate TXT and SRT preserve the English wording and brackets. The generated picture and the reference MP4 remain silent and free of narration subtitles. Conventional subtitle type is applied in editing; no handwritten screen titles.

Output specification: 1280 × 720, 16:9, 30 fps, eight seconds, 240 frames, H.264/yuv420p, no audio, player UI, letterboxing or crossfade into Shot 09. This is a Three.js reference export for video-model refinement, not a generated finished Shot 08.

Export with `?export=08&t=51`; encode with `encode-shot.py --shot 08 --ffmpeg PATH_TO_FFMPEG`. The passenger uses an upper-body crop for seated blocking, the boat heads toward the reef and a faint wake follows it. The original identity image supplied separately is unchanged. No new character or monster reveal is introduced.

Verification: all 240 MP4 frames decoded; eight seconds, 1280 × 720, 30 fps and no audio stream. First/middle/last decoded samples were visually inspected for the boat, near station, distant tower and the ending afloat. Browser playback reached its eight-second endpoint without a media error. Final painted detail and character performance remain for model refinement and user review.
