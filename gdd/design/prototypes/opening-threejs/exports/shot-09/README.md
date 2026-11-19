# Shot 09 — A Shadow Below

Nine-second reference shot, timeline 00:59–01:08. Looking down at the water beside the boat, a single enormous blurred fish-shaped shadow passes from right to left below the surface. A small piece of boat at the lower right supplies scale. The body exceeds the frame; its tail passes away before a short return to water alone. This replaces the old clocktower-reflection idea.

Upload the individual references in this order:

- Video 1: `shot-09-blockout-720p.mp4` — composition, scale, travel direction and timing. The geometry and flat shadow are blocking; the model should depict murky depth, soft edges and coherent water over the silhouette.
- Image 1: `01-style-reference.png` — unchanged approved Shot 01 image, controlling semi-realistic painted treatment and restrained palette. Do not copy its street layout or margins.
- Image 2: `02-shot-08-continuity.png` — unchanged clean middle frame from Shot 08, controlling water colour and wooden boat identity/materials. Do not bring its harbor buildings, station, tower or passenger into this downward water view.
- Prompt: `shot-09-prompt.txt` — short Chinese instructions for references, action and camera. Select 16:9 and 720p explicitly in the model interface.

No narration, subtitles or audio are required. No character portrait is supplied because this shot contains no visible character. Keep the creature entirely submerged and indistinct: no eyes, scales, skin, glowing features, tentacles, named species or full creature reveal. It does not attack or breach. Ordinary ripples and reflections continue above the shadow.

Output specification: 1280 × 720, 16:9, 30 fps, nine seconds, 270 frames, H.264/yuv420p, silent, free of player UI, letterboxing and the transition to Shot 10. This is a Three.js reference export for video-model refinement, not a generated finished film.

Export with `?export=09&t=59`; encode with `encode-shot.py --shot 09 --ffmpeg PATH_TO_FFMPEG`. The boat geometry is positioned to leave a cropped corner as a scale reference, and the shadow's path allows its head/body/tail to pass across the frame. Final production should read as looking over the gunwale of the occupied boat; the blockout does not provide a literal finished first-person camera or a detailed creature model.

Verification: all 270 MP4 frames decoded at 1280 × 720, 30 fps, nine seconds, with no audio stream. Decoded samples at 0, 2, 4.5, 7.5 and 8.97 seconds were visually inspected for the water/head/body/tail/water progression and the cropped boat scale reference. Browser playback reached the nine-second endpoint without a media error. Water brightness was raised locally for readable blocking. Final painted water, submerged depth and natural tail motion still require model refinement and user review.
