#!/usr/bin/env node
'use strict';

// Copies decoded source pixels; this tool does not create or repair animation.
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const { createRequire } = require('node:module');

function dependency(name) {
  try { return require(name); } catch (original) {
    const roots = [process.env.CODEX_NODE_MODULES,
      path.join(os.homedir(), '.cache', 'codex-runtimes', 'codex-primary-runtime', 'dependencies', 'node', 'node_modules')];
    for (const root of roots.filter(Boolean)) {
      try { return createRequire(path.join(path.resolve(root), '_ca01_loader.cjs'))(name); } catch { /* try next */ }
    }
    throw new Error(`Missing ${name}. Install it in the project or set CODEX_NODE_MODULES to its node_modules directory.`, { cause: original });
  }
}

const { PNG } = dependency('pngjs');
const WIDTH = 256, HEIGHT = 160, COLUMNS = 4, PPU = 48, MAX_FRAMES = 100;
const DIRECTIONS = Object.freeze(['e', 'ne', 'n', 'nw', 'w', 'sw', 's', 'se']);
const ACTIONS = Object.freeze(['attack', 'attack2', 'attack3']);
const TASKS = Object.freeze(ACTIONS.flatMap(action => DIRECTIONS.map(direction => ({
  id: `H-${action}-${direction}`, name: `${action}_${direction}`, action, direction,
}))));
const PNG_SIGNATURE = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);

function issue(report, code, taskId, message, frame) {
  report.errors.push({ code, ...(taskId ? { taskId } : {}), ...(frame ? { frame } : {}), message });
}
function finite(value) { return typeof value === 'number' && Number.isFinite(value); }
function key(value) { return process.platform === 'win32' ? value.toLowerCase() : value; }
function isInside(parent, child) {
  const relative = path.relative(key(parent), key(child));
  return relative === '' || (relative !== '..' && !relative.startsWith(`..${path.sep}`) && !path.isAbsolute(relative));
}
function plainDirectory(file) {
  const stat = fs.lstatSync(file);
  return stat.isDirectory() && !stat.isSymbolicLink();
}
function entryExists(file) {
  try { fs.lstatSync(file); return true; }
  catch (error) { if (error.code === 'ENOENT' || error.code === 'ENOTDIR') return false; throw error; }
}
function safeFrameName(value) {
  return typeof value === 'string' && /^[A-Za-z0-9][A-Za-z0-9_.-]*\.png$/i.test(value) &&
    !value.includes('..') && !/[\\/:\0]/.test(value) && !/[. ]$/.test(value);
}
function readJson(file) {
  const stat = fs.lstatSync(file);
  if (!stat.isFile() || stat.isSymbolicLink() || stat.size > 1024 * 1024)
    throw new Error('metadata.json must be a regular file of at most 1 MiB.');
  return JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
}

function readFrame(file, task, name, report) {
  let buffer;
  try {
    const stat = fs.lstatSync(file);
    if (!stat.isFile() || stat.isSymbolicLink() || stat.size > 8 * 1024 * 1024)
      throw new Error('Frame must be a regular PNG of at most 8 MiB; links are not accepted.');
    buffer = fs.readFileSync(file);
  } catch (error) {
    issue(report, 'FRAME_READ', task.id, error.message, name); return null;
  }
  if (buffer.length < 33 || !buffer.subarray(0, 8).equals(PNG_SIGNATURE) || buffer.toString('ascii', 12, 16) !== 'IHDR') {
    issue(report, 'FRAME_PNG', task.id, 'Not a PNG with a valid IHDR header.', name); return null;
  }
  if (buffer.readUInt32BE(16) !== WIDTH || buffer.readUInt32BE(20) !== HEIGHT) {
    issue(report, 'FRAME_DIMENSIONS', task.id, `Expected exactly ${WIDTH}x${HEIGHT}; no rescaling is performed.`, name); return null;
  }
  if (buffer[24] !== 8 || buffer[25] !== 6) {
    issue(report, 'FRAME_RGBA8', task.id, 'Expected an 8-bit RGBA PNG (PNG color type 6), including real alpha.', name); return null;
  }
  // A clip's temporal frames must be separate files; reject APNG control chunks.
  for (let offset = 8; offset + 12 <= buffer.length;) {
    const length = buffer.readUInt32BE(offset);
    if (offset + length + 12 > buffer.length) break;
    if (buffer.toString('ascii', offset + 4, offset + 8) === 'acTL') {
      issue(report, 'FRAME_APNG', task.id, 'Animated PNG is not an independent frame sequence.', name); return null;
    }
    offset += length + 12;
  }
  let decoded;
  try { decoded = PNG.sync.read(buffer, { checkCRC: true }); }
  catch (error) { issue(report, 'FRAME_DECODE', task.id, error.message, name); return null; }
  let visible = 0, transparent = 0, alphaIssue = false, edgeIssue = false;
  for (let y = 0; y < HEIGHT; y++) for (let x = 0; x < WIDTH; x++) {
    const alpha = decoded.data[(y * WIDTH + x) * 4 + 3];
    if (alpha === 255) visible++;
    else if (alpha === 0) transparent++;
    else if (!alphaIssue) {
      issue(report, 'FRAME_ALPHA_NOT_BINARY', task.id, `Alpha must be 0 or 255; found ${alpha} at (${x},${y}).`, name);
      alphaIssue = true;
    }
    if (alpha !== 0 && (x === 0 || x === WIDTH - 1 || y === 0 || y === HEIGHT - 1) && !edgeIssue) {
      issue(report, 'FRAME_EDGE_NOT_TRANSPARENT', task.id, 'The outer pixel border must be fully transparent; sprite leaves no safe margin.', name);
      edgeIssue = true;
    }
  }
  if (!visible) issue(report, 'FRAME_EMPTY', task.id, 'Frame has no fully opaque character pixels.', name);
  if (!transparent) issue(report, 'FRAME_OPAQUE_BACKGROUND', task.id, 'Frame has no transparent exterior; a painted background is not alpha.', name);
  return { name, pixels: decoded.data, sha256: crypto.createHash('sha256').update(buffer).digest('hex') };
}

function validateClip(input, task, report) {
  const directory = path.join(input, task.id);
  try {
    if (!plainDirectory(directory)) throw new Error('Task path must be a real directory, not a link.');
  } catch (error) { issue(report, 'TASK_MISSING', task.id, `${task.id}: ${error.message}`); return null; }
  let metadata;
  try { metadata = readJson(path.join(directory, 'metadata.json')); }
  catch (error) { issue(report, 'METADATA_READ', task.id, error.message); return null; }
  if (!metadata || Array.isArray(metadata) || typeof metadata !== 'object') {
    issue(report, 'METADATA_OBJECT', task.id, 'metadata.json must contain an object.'); return null;
  }
  if (metadata.taskId !== undefined && metadata.taskId !== task.id)
    issue(report, 'METADATA_TASK', task.id, 'metadata.taskId does not match its directory.');
  if (metadata.name !== undefined && metadata.name !== task.name)
    issue(report, 'METADATA_NAME', task.id, 'metadata.name does not match its task.');
  const pngs = fs.readdirSync(directory).filter(name => /\.png$/i.test(name));
  let names = metadata.frames;
  if (names === undefined) {
    names = pngs.slice().sort((a, b) => a.localeCompare(b, 'en'));
    if (names.some((name, index) => name !== `frame_${String(index).padStart(3, '0')}.png`))
      issue(report, 'FRAME_SEQUENCE', task.id, 'Use contiguous frame_000.png, frame_001.png, ... or an explicit metadata.frames array.');
  }
  if (!Array.isArray(names) || names.some(name => !safeFrameName(name))) {
    issue(report, 'FRAME_NAME_UNSAFE', task.id, 'frames must contain only simple PNG basenames, without paths, links or traversal.'); return null;
  }
  if (new Set(names.map(name => name.toLowerCase())).size !== names.length)
    issue(report, 'FRAME_DUPLICATE', task.id, 'Frame basenames must be unique, including case-insensitive file systems.');
  const declared = new Set(names.map(name => name.toLowerCase()));
  if (pngs.some(name => !declared.has(name.toLowerCase())))
    issue(report, 'FRAME_UNDECLARED', task.id, 'Clip directory contains PNGs not included in its frame list.');
  const count = names.length;
  if (count < 4 || count > MAX_FRAMES)
    issue(report, 'FRAME_COUNT', task.id, `Expected 4..${MAX_FRAMES} final game frames; four-column sheets must fit 4096px textures.`);
  if (!finite(metadata.fps) || metadata.fps <= 0)
    issue(report, 'FPS', task.id, 'fps must be a positive finite number.');
  if (!Number.isInteger(metadata.contactFrame) || !Number.isInteger(metadata.followThroughFrame) ||
      !(0 < metadata.contactFrame && metadata.contactFrame < metadata.followThroughFrame && metadata.followThroughFrame < count - 1))
    issue(report, 'CONTACT_TIMING', task.id, 'Required frame indices: 0 < contactFrame < followThroughFrame < count-1.');
  for (const [field, limit] of [['tipX', WIDTH], ['tipY', HEIGHT]]) {
    if (!Array.isArray(metadata[field]) || metadata[field].length !== count ||
        metadata[field].some(value => !finite(value) || value < 0 || value >= limit))
      issue(report, 'TIP_COORDINATES', task.id, `${field} requires one finite coordinate in [0,${limit}) for every frame.`);
  }
  // Bound the work even if metadata contains an unreasonably long list.
  const frames = count >= 4 && count <= MAX_FRAMES ? names.map(name => readFrame(path.join(directory, name), task, name, report)) : [];
  const summary = { taskId: task.id, name: task.name, count, fps: metadata.fps,
    contactFrame: metadata.contactFrame, followThroughFrame: metadata.followThroughFrame };
  report.clips.push(summary);
  return { ...summary, action: task.action, frames, metadata };
}

function validateInput(inputPath, options = {}) {
  const input = path.resolve(inputPath);
  const selected = options.taskId ? TASKS.filter(task => task.id === options.taskId) : TASKS;
  const report = { version: 1, scope: options.taskId ? 'single-task' : 'complete-24-clips',
    complete: false, passed: false, errors: [], warnings: [], clips: [],
    requiresVisualReview: [
      'Identity, anatomical left arm and staff hand remain correct in all eight true directions; no mirroring.',
      'Feet stay anchored at (128,132), weapon length and grip are stable, and contact frames match the visible hit.',
      'Unity import, combat/hit-stop/cancellation tests and in-game acceptance are separate required checks.',
    ] };
  if (!selected.length) { issue(report, 'TASK_UNKNOWN', options.taskId, 'Unknown task ID.'); return { report, prepared: [] }; }
  try {
    if (!plainDirectory(input)) throw new Error('Input must be a real directory, not a link.');
  } catch (error) { issue(report, 'INPUT_DIRECTORY', null, error.message); return { report, prepared: [] }; }
  const prepared = selected.map(task => validateClip(input, task, report)).filter(Boolean);
  if (!options.taskId) for (const action of ACTIONS) {
    const group = prepared.filter(clip => clip.action === action);
    if (group.length !== DIRECTIONS.length) continue;
    const first = group[0];
    for (const clip of group.slice(1)) {
      if (clip.count !== first.count || clip.fps !== first.fps || clip.contactFrame !== first.contactFrame ||
          clip.followThroughFrame !== first.followThroughFrame)
        issue(report, 'DIRECTION_TIMING_MISMATCH', clip.taskId, `${action}'s eight directions must share count, fps, contactFrame and followThroughFrame.`);
    }
  }
  report.passed = report.errors.length === 0;
  report.complete = report.passed && !options.taskId && prepared.length === TASKS.length;
  return { report, prepared };
}

function guid(resource) { return crypto.createHash('sha256').update(`Whisper:CA01EightDirection:v1:${resource}`).digest('hex').slice(0, 32); }
function fileMeta(resource) { return `fileFormatVersion: 2\nguid: ${guid(resource)}\n`; }
function canonicalFuture(file) {
  const remainder = [];
  let existing = path.resolve(file);
  while (!fs.existsSync(existing)) { remainder.unshift(path.basename(existing)); existing = path.dirname(existing); }
  return path.join(fs.realpathSync(existing), ...remainder);
}

function packageAssets(inputPath, outputPath) {
  const validation = validateInput(inputPath);
  if (!validation.report.complete) return validation.report;
  const input = fs.realpathSync(path.resolve(inputPath)), output = canonicalFuture(outputPath);
  if (isInside(input, output) || isInside(output, input)) throw new Error('Output and input must be separate directories without containment.');
  if (entryExists(output) || entryExists(`${output}.meta`)) throw new Error('Output or its folder .meta already exists. Choose a new output path; nothing will be overwritten.');
  fs.mkdirSync(path.dirname(output), { recursive: true });
  const stage = `${output}.staging-${process.pid}-${crypto.randomBytes(6).toString('hex')}`;
  fs.mkdirSync(stage);
  const manifest = { version: 1, frameWidth: WIDTH, frameHeight: HEIGHT, pixelsPerUnit: PPU,
    status: 'asset_checks_passed_not_unity_validated',
    sheetOrder: 'row-major from top left; four columns; unused cells transparent', clips: [] };
  let movedMeta = false;
  try {
    for (const clip of validation.prepared) {
      const sheet = new PNG({ width: WIDTH * COLUMNS, height: HEIGHT * Math.ceil(clip.count / COLUMNS) });
      sheet.data.fill(0);
      clip.frames.forEach((frame, index) => {
        const x = (index % COLUMNS) * WIDTH, y = Math.floor(index / COLUMNS) * HEIGHT;
        for (let row = 0; row < HEIGHT; row++) frame.pixels.copy(sheet.data,
          ((y + row) * sheet.width + x) * 4, row * WIDTH * 4, (row + 1) * WIDTH * 4);
      });
      fs.writeFileSync(path.join(stage, `${clip.name}.png`), PNG.sync.write(sheet, { colorType: 6, bitDepth: 8 }));
      fs.writeFileSync(path.join(stage, `${clip.name}.png.meta`), fileMeta(`${clip.name}.png`));
      manifest.clips.push({ name: clip.name, resource: `CA01EightDirection/${clip.name}`,
        width: WIDTH, height: HEIGHT, columns: COLUMNS, count: clip.count, fps: clip.fps,
        pivotX: .5, pivotY: .175, loop: false, contactFrame: clip.contactFrame, followThroughFrame: clip.followThroughFrame,
        tipX: clip.metadata.tipX, tipY: clip.metadata.tipY, sourceTaskId: clip.taskId,
        sourceFrames: clip.frames.map(frame => frame.name), sourceFrameSha256: clip.frames.map(frame => frame.sha256) });
    }
    fs.writeFileSync(path.join(stage, 'manifest.json'), `${JSON.stringify(manifest, null, 2)}\n`);
    fs.writeFileSync(path.join(stage, 'manifest.json.meta'), fileMeta('manifest.json'));
    fs.writeFileSync(`${stage}.meta`, `fileFormatVersion: 2\nguid: ${guid('folder')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n`);
    // The manifest only becomes visible together with all 24 complete sheets.
    fs.renameSync(`${stage}.meta`, `${output}.meta`); movedMeta = true;
    fs.renameSync(stage, output);
    validation.report.output = output;
    validation.report.packaged = true;
    validation.report.warnings.push('Unity must import the files and run Whisper/CA01/Import Eight Direction Attacks; minimal .meta files preserve GUIDs but do not claim completed slicing.');
    return validation.report;
  } catch (error) {
    if (movedMeta && !fs.existsSync(output)) fs.unlinkSync(`${output}.meta`);
    throw error;
  } finally {
    // Only this unique, verified staging child may be recursively removed.
    if (path.dirname(stage) === path.dirname(output) && stage.startsWith(`${output}.staging-`) && fs.existsSync(stage))
      fs.rmSync(stage, { recursive: true, force: true });
    if (fs.existsSync(`${stage}.meta`)) fs.unlinkSync(`${stage}.meta`);
  }
}

function parseArgs(argv) {
  const args = {};
  for (let i = 0; i < argv.length; i++) {
    const value = argv[i];
    if (value === '--check-only') args.checkOnly = true;
    else if (value === '--help' || value === '-h') args.help = true;
    else if (['--input', '--output', '--task', '--report'].includes(value)) {
      if (!argv[i + 1] || argv[i + 1].startsWith('--')) throw new Error(`${value} requires a value.`);
      args[{ '--input': 'input', '--output': 'output', '--task': 'taskId', '--report': 'report' }[value]] = argv[++i];
    } else throw new Error(`Unknown argument: ${value}`);
  }
  return args;
}
function runCli(argv = process.argv.slice(2)) {
  try {
    const args = parseArgs(argv);
    if (args.help) {
      process.stdout.write('Usage: node prepare_eight_direction_assets.cjs --input FRAMES [--check-only [--task H-attack-e]] [--output NEW_CA01EightDirection_DIR] [--report NEW_JSON]\n');
      return 0;
    }
    if (!args.input) throw new Error('--input is required.');
    if (args.taskId && !args.checkOnly) throw new Error('--task requires --check-only; partial libraries cannot be packaged.');
    if (!args.checkOnly && !args.output) throw new Error('--output is required for packaging.');
    const report = args.checkOnly ? validateInput(args.input, { taskId: args.taskId }).report : packageAssets(args.input, args.output);
    const json = `${JSON.stringify(report, null, 2)}\n`;
    if (args.report) fs.writeFileSync(path.resolve(args.report), json, { flag: 'wx' });
    process.stdout.write(json);
    return report.passed ? 0 : 1;
  } catch (error) {
    process.stderr.write(`${error.message}\n`);
    return 2;
  }
}

module.exports = { ACTIONS, DIRECTIONS, TASKS, WIDTH, HEIGHT, PNG, validateInput, packageAssets, parseArgs, runCli };
if (require.main === module) process.exitCode = runCli();
