# Shot 12 — The Search Begins

Ten-second closing shot, timeline 01:56–02:06. Nate stands beside the writing desk in the outer-reef quarantine station's records room. The open journal and original bell-tower sketch remain readable beside the enamel-and-brass lamp. Sea, fog, a distant mainland shore and a bell tower sit beyond the window; maritime props and the English records-room sign establish the location.

The camera advances for six seconds, then holds for four. The portrait is reduced and moved left to keep the journal visible, the desk inherits the accepted wood material, and the existing refined lamp and small props are retained. This uses layered identity blocking, not an acted or newly rigged character performance.

- `shot-12-blockout-720p.mp4`: clean reference picture, no fade, film-title overlay, narration overlay, UI or audio. Use this video as the model reference.
- `shot-12-ending-720p.mp4`: the same shot with a controlled fade beginning at 6 seconds and the exact English film title appearing from 6.35 seconds. The title uses conventional Georgia type. No narration is baked into the picture.
- `shot-12-narration.srt` and `shot-12-narration.txt`: separate bracketed English narration, **[First, find the bell tower. That is where I start looking for Father.]**, timed before the title.
- `04-ending-title.png`: transparent 1280 × 720 title artwork for reuse after refinement.

Upload the clean video and reference images in this order:

1. Video 1: clean blockout — composition, layout, camera path and timing.
2. Image 1: `01-style-reference.png` — unchanged approved Shot 01 image for painted appearance, palette and lighting.
3. Image 2: `02-nate-identity.png` — unchanged original Nate portrait. Preserve his face, broad hat, blue-grey clothing, anatomical left brass prosthesis and right-hand cane; do not mirror.
4. Image 3: `03-journal-continuity.png` — unchanged Shot 05 middle frame for the journal, original tower drawing and wood material; do not copy its overhead composition.
5. `shot-12-prompt.txt` — concise Chinese reference, content, action and camera instructions. Explicitly choose 16:9 and 720p in the generation interface.

Both videos are 1280 × 720, 16:9, 30 fps, ten seconds, 300 frames, H.264/yuv420p and silent. The father's fate remains unresolved and no father likeness is shown. Fine acting belongs to optional model refinement; exact English lettering and the final title stay controlled in postproduction. The local sample does not hand control to Unity or implement a new-save intro.

The existing full timeline still contains Shot 11E before this shot. That records-room overview has not been exported as part of the earlier 11A–11D request. No claim is made that every shot in the complete opening has a finished or approved video.

Export with `?export=12&t=116`, then run `encode-shot.py --shot 12 --ffmpeg PATH_TO_FFMPEG` and `finish-shot-12.py --ffmpeg PATH_TO_FFMPEG`. The first command produces the clean reference; the second composites the exact title and verifies the resulting stream.

Verification: both 300-frame streams decoded in full; each is ten seconds, 1280 x 720, 30 fps with no audio. First/middle/last samples of both versions were visually inspected, including the hat, unobscured journal and exact English title. Both browser players reached the ten-second endpoint with no media error. All three reference images are byte-identical copies of their sources. The entire 126-second timeline was not replayed during this isolated-shot task, and aesthetic approval remains with the user.
