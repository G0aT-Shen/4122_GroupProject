# Shot 03 - Father and Mentor

Shots 01, 02 and 03 have passed the user's review. The user accepted Shot 03's revised wooden tabletop and requested Shot 04. This delivery uses the local Three.js render directly. The Chinese prompt and reference images remain optional generation inputs.

## Wooden tabletop revision

The study desktop uses photographic Wood Table 001 color and OpenGL normal maps from Poly Haven (CC0), with calibrated roughness for a broad, soft lamp reflection. Fine grain, board color variation and small wear marks replace the procedural stripes. The material affects only the study desktop upper face. Sources, authors and hashes are in `../../assets/materials/wood-table/source.json`.

The camera, six-second timing, document typography, names and shared seal retain their established settings. `wood-before-after.jpg` compares matching middle frames. The previous MP4 and samples are preserved separately in `before-wood/`, omitted from the delivery ZIP. The canonical video filename remains `shot-03-blockout-720p.mp4`.

## Optional generation inputs

- **Video 1:** `shot-03-blockout-720p.mp4` controls the document/table composition and the slow approach.
- **Image 1:** `01-style-reference.png` is the unchanged approved Shot 01 screenshot, used for painted materials, palette and light.
- **Image 2:** `02-document-reference.png` is a deterministic prop-layout reference, with conventional printed headings, fountain-pen entries, the two English names and one intact registry seal crossing the name fields. It is a document reference, not a generated finished shot.
- **Prompt:** `shot-03-prompt.txt` is the current concise Chinese prompt. Select **16:9 landscape and 720p in the generation UI**, as well as in the prompt. The portrait-shaped document image is a reference asset, not the output frame or an automatic first-frame choice.

The original certificate and this layout reference both show **Trainee: Nathaniel Elias Ward** and **Instructor: Elias Ward**. The shared seal establishes the apprenticeship. Exact English spelling is important; check it in the generated result and retain controlled typography if the model cannot keep the names stable. The paper's lower repair rubbings remain indistinct background detail.

## Shot contents

Continue the study desk from Shot 02. An aged apprenticeship record lies near a closed notebook, magnifying glass and brass reading lamp. Move slowly in an oblique overhead view towards the two name fields and seal, keeping both fields visible at the end. The paper stays still. No hands, page turns, father portrait, flashback performance, ghost or disclosure of the father's fate.

Editorial narration: **[My father taught me how to investigate.]** The supplied SRT suggests 0.7-5.5 seconds. Add it during editing in conventional serif type. The video reference has no subtitles or audio. English document entries use fountain-pen lettering; Chinese is only the prompt's authoring language.

## Delivery and verification

Target: **6 seconds, 1280 x 720, 16:9, 30 fps, H.264/yuv420p, no audio stream**. This is timeline 00:14-00:20 in the complete animatic. The isolated export excludes the transition into Shot 04 and all DOM interface overlays.

`metadata.json` and `decode-verification.txt` record full verification of the revised MP4. `first-frame.png`, `middle-frame.png`, `last-frame.png` and `review.jpg` are decoded samples of the revised desk. `sources.json` records reference provenance. No video-model generation is required for this shot.

Verification completed: all 180 frames decode at 1280 x 720 and 30 fps over exactly 6.00 seconds, with no audio stream. First, middle and final decoded samples were inspected; both names and the shared seal stay visible. Browser playback advances with no video error, and no browser errors or warnings were reported. The Chinese prompt and both reference images load. `preview.jpg` records the playback page. The ZIP package passes its integrity check.

To regenerate: run `node export-server.cjs`, open `/?export=03&t=14`, click **Export Shot 03 Frames**, then run `encode-shot.py --shot 03 --ffmpeg PATH_TO_FFMPEG`.
