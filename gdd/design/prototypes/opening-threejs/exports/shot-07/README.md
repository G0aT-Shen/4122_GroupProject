# Shot 07 — Leaving Home

Seven-second reference shot, timeline 00:44–00:51. Nate stands beside a Victorian train window while urban buildings pass away and reveal the grey coast. The shot pauses the narration before arrival at Mist Harbor.

Upload the individual references in this order:

- Video 1: `shot-07-blockout-720p.mp4` — composition, restrained camera approach and travel parallax. The portrait is a blocking/identity placeholder; the generated character should occupy the carriage naturally and look out of the window.
- Image 1: `01-style-reference.png` — unchanged approved Shot 01 appearance reference. Apply its painted surfaces, cool atmosphere and small warm lights; do not copy its street composition or surrounding margins.
- Image 2: `02-nate-identity.png` — unchanged official portrait. Preserve identity, coat, hat, anatomical left prosthesis and natural right hand holding the cane. Do not mirror it or copy its dark backdrop.
- Prompt: `shot-07-prompt.txt` — short Chinese instructions. Explicitly select 16:9 and 720p in the generation interface.

The reference export is 1280 × 720, 30 fps, 210 frames, H.264/yuv420p, silent and free of player UI, subtitles, letterboxing and transition into Shot 08. This is a Three.js blockout for refinement, not a generated final film. No narration is written for Shot 07; no SRT is required.

Export with `?export=07&t=44`; encode with `encode-shot.py --shot 07 --ffmpeg PATH_TO_FFMPEG`. Only the train shot's framing and scenery have been revised. Shot 06 remains at its previous planning/prompt stage and is not marked as approved or produced.

Verification: all 210 MP4 frames decoded; 1280 × 720, 30 fps, seven seconds, no audio stream. First/middle/last decoded samples were visually inspected, including the complete hat and the city-to-sea progression. The browser played to its seven-second endpoint without a media error. Character acting and final painted scenery still depend on video-model refinement and the user's review.
