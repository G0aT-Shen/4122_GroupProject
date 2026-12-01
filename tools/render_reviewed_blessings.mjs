import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { loadEffect, renderFrames } from '../Vendor/PixelFX/tools/lib/fxlib.mjs';
import { encodePNG } from '../Vendor/PixelFX/tools/lib/png.mjs';
import { stockActor, fit, PAL, TAU, createFrame, painterFor, composite } from '../Vendor/PixelFX/src/core/index.js';

const root = new URL('../Assets/_Project/Resources/', import.meta.url);
const folder = new URL('ReviewedBlessings/', root);
mkdirSync(folder, { recursive: true });
const read = path => readFileSync(new URL(path, root), 'utf8');
const guid = key => createHash('sha256').update('whisper.review.blessing/' + key).digest('hex').slice(0, 32);
const write = (path, data) => writeFileSync(new URL(path, folder), data);
const textureMeta = read('PixelVfxTrial/burn.png.meta').replace(/\r/g, '')
  .replace(/maxTextureSize: \d+/g, 'maxTextureSize: 4096')
  .replace(/textureCompression: \d+/g, 'textureCompression: 0');
function atlasMeta(name, count, columns, rows, width, height, px, py) {
  const textures = [], sprites = [], table = [];
  for (let i = 0; i < count; i++) {
    const key = name + '_' + String(i).padStart(3, '0');
    const hex = guid(key).slice(0, 15), id = BigInt('0x' + hex).toString();
    const spriteID = hex.padStart(16, '0').split('').reverse().join('') + '0800000000000000';
    textures.push('  - first:\n      213: ' + id + '\n    second: ' + key);
    const rect = { x: i % columns * width, y: (rows - 1 - Math.floor(i / columns)) * height, width, height };
    sprites.push([
      '    - serializedVersion: 2', '      name: ' + key, '      rect:', '        serializedVersion: 2',
      ...Object.entries(rect).map(([k,v]) => '        ' + k + ': ' + v),
      '      alignment: 9', '      pivot: {x: ' + px + ', y: ' + py + '}',
      '      border: {x: 0, y: 0, z: 0, w: 0}', '      outline: []', '      physicsShape: []',
      '      tessellationDetail: -1', '      bones: []', '      spriteID: ' + spriteID,
      '      internalID: ' + id, '      vertices: []', '      indices: ', '      edges: []', '      weights: []',
    ].join('\n'));
    table.push('      ' + key + ': ' + id);
  }
  return meta(textureMeta, name)
    .replace(/(  internalIDToNameTable:\n)[\s\S]*?(?=  externalObjects:)/, '$1' + textures.join('\n') + '\n')
    .replace(/(    sprites:\n)[\s\S]*?(?=^    outline:)/m, '$1' + sprites.join('\n') + '\n')
    .replace(/(    nameFileIdTable:\n)[\s\S]*?(?=  mipmapLimitGroupName:)/, '$1' + table.join('\n') + '\n');
}
function meta(template, key) { return template.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid(key)); }
write('../ReviewedBlessings.meta', meta(read('PixelVfxTrial.meta'), 'folder'));
write('clips.json.meta', meta(read('PixelVfxTrial/blessing-vfx.json.meta'), 'clips'));
const clips = [];
const actor = stockActor(2);
actor.pixels = new Uint32Array(actor.pixels.length);
actor.mask = { ...actor.mask, data: new Uint8Array(actor.mask.data.length) };

function publish(name, source, frames, w, h, anchor, duration, loop, fps = 30) {
  // Drop common transparent margins only. Sprite pixels are never resampled.
  let x0 = Math.floor(anchor[0]), x1 = x0 + 1, y0 = Math.floor(anchor[1]), y1 = y0 + 1;
  for (const frame of frames) for (let i = 3; i < frame.length; i += 4) {
    if (!frame[i]) continue;
    const p = (i - 3) / 4, x = p % w, y = Math.floor(p / w);
    x0 = Math.min(x0, x); x1 = Math.max(x1, x + 1); y0 = Math.min(y0, y); y1 = Math.max(y1, y + 1);
  }
  const width = x1 - x0, height = y1 - y0;
  const columns = Math.ceil(Math.sqrt(frames.length * height / width));
  const rows = Math.ceil(frames.length / columns), sw = width * columns, sh = height * rows;
  if (Math.max(sw, sh) > 4096) throw Error(name + ' oversized atlas');
  const sheet = new Uint8ClampedArray(sw * sh * 4);
  frames.forEach((f, i) => {
    const left = i % columns * width, top = Math.floor(i / columns) * height;
    for (let y = 0; y < height; y++) {
      const start = ((y + y0) * w + x0) * 4;
      sheet.set(f.subarray(start, start + width * 4), ((top + y) * sw + left) * 4);
    }
  });
  write(name + '.png.meta', atlasMeta(name, frames.length, columns, rows, width, height,
    (anchor[0] - x0) / width, 1 - (anchor[1] - y0) / height));
  write(name + '.png', encodePNG(sw, sh, sheet));
  clips.push({ name, source, width, height, columns, count: frames.length, fps, duration, loop,
    pivotX: (anchor[0] - x0) / width, pivotY: 1 - (anchor[1] - y0) / height });
  console.log(name, frames.length, sw, sh);
}

// Difference between the recipe origin and the actual visual/impact point, in image pixels.
for (const [name, id, offset] of [
  ['fire-ring', 'fire/fire-ring', [0, 0]], ['holy-pillar', 'holy/holy-pillar', [0, 0]],
  ['curse', 'shadow/curse', [0, -60]], ['dark-explosion', 'shadow/dark-explosion', [0, -54]],
  ['life-steal', 'shadow/life-steal', [104, -24]], ['hex-sigil', 'shadow/hex-sigil', [0, -50]],
  ['void-orb', 'shadow/void-orb', [0, -62]], ['heal', 'holy/heal', [0, -22]],
]) {
  const fx = await loadEffect(id), r = renderFrames(fx, { actor: false, bg: 'none', options: { actor } });
  const anchor = fx.meta.origin.map((v, i) => v + offset[i]);
  publish(name, id, r.frames.map(f => f.clear), r.w, r.h, anchor, fx.meta.duration, fx.meta.loop, r.fps);
}

// Keep the upstream fireball's smoke, scattered embers and flame-puff emitter only.
// No head, corona, head glow or flat crop across a bright flame. Rotate source pixels 90°.
const fireball = await loadEffect('fire/fireball');
const fireSource = readFileSync(fireball.file, 'utf8');
function between(source, a, b) {
  const start = source.indexOf(a), end = source.indexOf(b, start + a.length);
  if (start < 0 || end < 0) throw Error('Vendored PixelFX recipe changed at ' + a);
  return source.slice(start, end);
}
const tailModule = between(fireSource, '// The flame-puff', '  // the body:') +
  between(fireSource, '  // embers left behind:', '  // light: a hot heart') + '\n}\n';
const sourceBase = new URL('../Vendor/PixelFX/src/fx/fire/', import.meta.url);
const absoluteImports = tailModule.replace(/from "([^"]+)"/g, (_, path) => 'from "' + new URL(path, sourceBase).href + '"');
const tailMod = await import('data:text/javascript;base64,' + Buffer.from(absoluteImports).toString('base64'));
const tail = renderFrames({ ...fireball, mod: tailMod }, { bg:'none', actor:false });
const upright = tail.frames.map(({clear}) => {
  const out = new Uint8ClampedArray(clear.length);
  for (let y = 0; y < tail.h; y++) for (let x = 0; x < tail.w; x++) {
    const i = (y * tail.w + x) * 4, j = (x * tail.h + tail.h - 1 - y) * 4;
    out.set(clear.subarray(i, i + 4), j);
  }
  return out;
});
publish('fire-tail', fireball.id, upright, tail.h, tail.w, [28, 109], fireball.meta.duration, true);

// Reuse the steady glass, rim, tick marks, hands and hub from the MIT-licensed upstream recipe.
// Draw the face alone, before cracking; both hands run counterclockwise with a 12:1 gear ratio.
const clock = await loadEffect('arcane/time-stop');
const faceSource = readFileSync(clock.file, 'utf8');
const face = between(faceSource, '    const cy = CY, r = RC * s;', '    if (cracked > 0)')
  .replace('const cy = CY, r = RC * s;', 'const cy = 0, r = 26;')
  .replace(/    const ha = .*?;[\r\n]+/, '');
if (face.includes('hand(t)')) throw Error('Upstream hand formula changed');
const drawFace = Function('p', 'K', 'sa', 'ha', 'TAU', face);
const clockPalette = fit(PAL.arcane, 8), frames = [], fps = 30;
const count = 720; // one large-hand turn every two seconds, one small-hand turn per loop
for (let i = 0; i < count; i++) {
  const frame = createFrame(60, 60), p = painterFor(frame).place(30, 30);
  const phase = i / count * TAU;
  drawFace(p, clockPalette, -Math.PI / 2 - phase * 12, -Math.PI / 2 + .9 - phase, TAU);
  frames.push(composite(frame, new Uint8ClampedArray(60 * 60 * 4)));
}
publish('reverse-clock', clock.id, frames, 60, 60, [30, 30], count / fps, true, fps);
write('clips.json', JSON.stringify({ clips }, null, 2) + '\n');
