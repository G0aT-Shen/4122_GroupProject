# Shot 11 — Home on the Reef

Ten-second exterior reference, timeline 01:16–01:26. The arrival cut begins after mooring: the boat sits beside the wet pier, Nate moves along it toward the low quarantine station, and the camera advances toward its warm doorway and windows. End outside, before the separate Shot 11A interior overview.

Upload individual references in this order:

- Video 1: `shot-11-blockout-720p.mp4` — spatial layout, route, camera movement and pacing. The moving portrait is a blocking placeholder, not a gait to copy. The final model performance should face the building and walk naturally with the right-hand cane.
- Image 1: `01-style-reference.png` — unchanged approved Shot 01 image for painted treatment, materials, palette and lighting. Do not copy street composition or screenshot margins.
- Image 2: `02-nate-identity.png` — unchanged official portrait. Preserve identity, blue-grey clothing, anatomical left prosthesis and right-hand cane; do not mirror it. Use a rear or three-quarter rear walking view in the final shot.
- Image 3: `03-shot-08-continuity.png` — unchanged clean Shot 08 middle frame for the station roof/door/window arrangement and boat shape. The mainland skyline is not the destination of this pier.
- Prompt: `shot-11-prompt.txt` — concise Chinese reference, action and camera instructions. Explicitly select 16:9 and 720p in the model interface.

No narration or subtitles are required. The station sign reads **Seamen’s Quarantine Station / The Outer Reef** in conventional print. The local source preserves these English words. The generation prompt reserves the sign area and leaves exact lettering to controlled compositing; no handwritten building labels.

Output: 1280 × 720, 16:9, 30 fps, ten seconds, 300 frames, H.264/yuv420p, silent, no UI, letterboxing or crossfade into Shot 11A. This is a Three.js reference for refinement, not a generated final film or a newly rigged walking animation. The home-tour inserts remain separate shots.

Local adjustments align the boat beside the pier with mooring lines and gentle bobbing, add the same reef mass used for the Shot 08 station, and keep the portrait's feet at the deck/foundation height. Export with `?export=11&t=76`; encode with `encode-shot.py --shot 11 --ffmpeg PATH_TO_FFMPEG`.

Verification: all 300 frames decoded successfully; 1280 × 720, 30 fps, ten seconds and no audio stream confirmed. First, middle and last frames were visually inspected for the moored boat, pier route and camera approach. Browser playback reached 10 seconds with no video error. Natural walking remains part of the video-model refinement.
