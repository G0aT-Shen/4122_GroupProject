'use strict';

// Synthetic test pixels are temporary validation fixtures, never game assets.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { spawnSync } = require('node:child_process');
const { PNG, TASKS, WIDTH, HEIGHT, validateInput, packageAssets } = require('./prepare_eight_direction_assets.cjs');
const tempParent = fs.realpathSync(os.tmpdir());
const root = fs.mkdtempSync(path.join(tempParent, 'ca01-asset-pipeline-test-'));
const input = path.join(root, 'frames');
let passed = 0;

function test(name, run) { run(); passed++; process.stdout.write(`PASS ${name}\n`); }
function frameBuffer({ width = WIDTH, height = HEIGHT, alpha = 255, x = 100, y = 80, empty = false, colorType = 6 } = {}) {
  const image = new PNG({ width, height }); image.data.fill(0);
  if (!empty) image.data.set([50, 80, 90, alpha], (y * width + x) * 4);
  return PNG.sync.write(image, { colorType, bitDepth: 8 });
}
function fixture() {
  fs.mkdirSync(input, { recursive: true });
  for (const task of TASKS) {
    const directory = path.join(input, task.id); fs.mkdirSync(directory);
    fs.writeFileSync(path.join(directory, 'metadata.json'), JSON.stringify({ taskId: task.id,
      fps: 24, contactFrame: 1, followThroughFrame: 3,
      tipX: [128, 129, 130, 131, 132], tipY: [80, 80, 80, 80, 80] }));
    for (let index = 0; index < 5; index++) fs.writeFileSync(path.join(directory, `frame_${String(index).padStart(3, '0')}.png`), frameBuffer({ x: 100 + index }));
  }
}
function withFrame(buffer, run) {
  const file = path.join(input, TASKS[0].id, 'frame_000.png'), original = fs.readFileSync(file);
  try { fs.writeFileSync(file, buffer); run(); } finally { fs.writeFileSync(file, original); }
}
function withMetadata(mutate, run) {
  const file = path.join(input, TASKS[0].id, 'metadata.json'), original = fs.readFileSync(file);
  try { const metadata = JSON.parse(original); mutate(metadata); fs.writeFileSync(file, JSON.stringify(metadata)); run(); }
  finally { fs.writeFileSync(file, original); }
}
function expectCode(code) {
  const report = validateInput(input).report;
  assert.equal(report.complete, false);
  assert.ok(report.errors.some(error => error.code === code), JSON.stringify(report.errors));
}

try {
  fixture();
  test('complete 24-clip input passes structural and pixel checks', () => {
    const { report } = validateInput(input); assert.equal(report.complete, true); assert.equal(report.clips.length, 24);
  });
  test('packing preserves source pixels, empty cells and metadata; writes Unity GUID files', () => {
    const output = path.join(root, 'CA01EightDirection'), report = packageAssets(input, output);
    assert.equal(report.packaged, true);
    const manifest = JSON.parse(fs.readFileSync(path.join(output, 'manifest.json'), 'utf8'));
    assert.equal(manifest.clips.length, 24);
    assert.equal(manifest.status, 'asset_checks_passed_not_unity_validated');
    const sheet = PNG.sync.read(fs.readFileSync(path.join(output, 'attack_e.png')));
    assert.equal(sheet.width, 1024); assert.equal(sheet.height, 320);
    assert.deepEqual([...sheet.data.subarray((80 * 1024 + 100) * 4, (80 * 1024 + 100) * 4 + 4)], [50, 80, 90, 255]);
    assert.equal(sheet.data[((HEIGHT + 80) * 1024 + 104) * 4 + 3], 255);
    for (let y = HEIGHT; y < sheet.height; y++) for (let x = WIDTH; x < sheet.width; x++) assert.equal(sheet.data[(y * sheet.width + x) * 4 + 3], 0);
    assert.match(fs.readFileSync(path.join(output, 'attack_e.png.meta'), 'utf8'), /guid: [0-9a-f]{32}/);
    assert.ok(fs.existsSync(`${output}.meta`));
    assert.equal(fs.readdirSync(output).filter(name => name.endsWith('.png')).length, 24);
  });
  test('an existing output is never overwritten', () => assert.throws(() => packageAssets(input, path.join(root, 'CA01EightDirection')), /already exists/));
  test('missing direction blocks complete-library readiness', () => {
    const directory = path.join(input, TASKS[1].id), moved = `${directory}.missing`;
    try { fs.renameSync(directory, moved); expectCode('TASK_MISSING'); }
    finally { fs.renameSync(moved, directory); }
  });
  test('semi-transparent edges fail binary-alpha checks', () => withFrame(frameBuffer({ alpha: 128 }), () => expectCode('FRAME_ALPHA_NOT_BINARY')));
  test('wrong frame size fails without rescaling', () => withFrame(frameBuffer({ width: 257 }), () => expectCode('FRAME_DIMENSIONS')));
  test('RGB source is rejected even if decoded to four channels', () => withFrame(frameBuffer({ colorType: 2 }), () => expectCode('FRAME_RGBA8')));
  test('empty frame is rejected', () => withFrame(frameBuffer({ empty: true }), () => expectCode('FRAME_EMPTY')));
  test('content touching the outer border is rejected', () => withFrame(frameBuffer({ x: 0 }), () => expectCode('FRAME_EDGE_NOT_TRANSPARENT')));
  test('invalid contact/follow-through order is rejected', () => withMetadata(metadata => { metadata.contactFrame = 3; metadata.followThroughFrame = 2; }, () => expectCode('CONTACT_TIMING')));
  test('timing differences between directions are rejected', () => withMetadata(metadata => { metadata.fps = 25; }, () => expectCode('DIRECTION_TIMING_MISMATCH')));
  test('null/NaN substitute tip coordinates are rejected', () => withMetadata(metadata => { metadata.tipX[0] = null; }, () => expectCode('TIP_COORDINATES')));
  test('metadata frame traversal is rejected before reading files', () => withMetadata(metadata => { metadata.frames = ['../escape.png']; }, () => expectCode('FRAME_NAME_UNSAFE')));
  test('case-insensitive duplicate frame references are rejected', () => withMetadata(metadata => {
    metadata.frames = ['frame_000.png', 'frame_000.png', 'frame_002.png', 'frame_003.png', 'frame_004.png'];
  }, () => expectCode('FRAME_DUPLICATE')));
  test('single-task validation never claims the full library is complete', () => {
    const report = validateInput(input, { taskId: 'H-attack-e' }).report;
    assert.equal(report.passed, true); assert.equal(report.complete, false); assert.equal(report.scope, 'single-task');
  });
  test('invalid input packaging writes no output directory or manifest', () => withMetadata(metadata => { metadata.contactFrame = -1; }, () => {
    const output = path.join(root, 'should-not-exist'), report = packageAssets(input, output);
    assert.equal(report.passed, false); assert.equal(fs.existsSync(output), false); assert.equal(fs.existsSync(`${output}.meta`), false);
  }));
  test('output containment cannot modify source', () => assert.throws(() => packageAssets(input, path.join(input, 'output')), /separate directories/));
  test('CLI refuses to package a single task', () => {
    const run = spawnSync(process.execPath, [path.join(__dirname, 'prepare_eight_direction_assets.cjs'), '--input', input, '--output', path.join(root, 'partial'), '--task', 'H-attack-e'], { encoding: 'utf8' });
    assert.equal(run.status, 2); assert.match(run.stderr, /partial libraries cannot be packaged/); assert.equal(fs.existsSync(path.join(root, 'partial')), false);
  });
  process.stdout.write(`${passed} tests passed. Synthetic fixtures removed from the temporary directory.\n`);
} finally {
  const absolute = path.resolve(root);
  if (path.dirname(absolute) !== tempParent || !path.basename(absolute).startsWith('ca01-asset-pipeline-test-'))
    throw new Error('Refusing cleanup outside the exact test temporary directory.');
  fs.rmSync(absolute, { recursive: true, force: true });
}
