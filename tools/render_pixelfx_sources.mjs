// Deterministic upstream renders used by prepare_pixelfx.py. Node 18+, no npm install.
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadEffect, renderFrames, spriteSheet, save } from '../Vendor/PixelFX/tools/lib/fxlib.mjs';
import { stockActor } from '../Vendor/PixelFX/src/core/index.js';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const out = resolve(process.argv[2] ?? join(root, 'Temp/pixelfx-source-renders'));
export const palettes = {
  brass: ['#171b26','#443526','#795637','#af7945','#d4aa69','#f1d7a0','#fff5dc'],
  sun: ['#281c20','#623527','#98562c','#d28d3f','#eabf6b','#ffe6ad','#fff7dd'],
  night: ['#131b30','#263451','#3c5472','#597f99','#8eb2c3','#bed8df','#e6f0eb'],
  maw: ['#1b1426','#382238','#5c324e','#8b4969','#b7758c','#dba7af','#f5dbce'],
  tide: ['#111f27','#1e3540','#2d5158','#437775','#6da19a','#aed0ba','#e0e8ce'],
};
const recipes = {
  slash: ['melee/sword-slash','brass'], double: ['melee/double-slash','brass'], heavy: ['melee/heavy-cleave','brass'],
  whirl: ['melee/spin-slash','brass'], rend: ['melee/claw-swipe','brass'], impact: ['impacts/hit-spark','brass'],
  hurt: ['impacts/crit-hit','maw'], skill: ['impacts/ground-slam','brass'], dust: ['impacts/heavy-landing','brass'],
  dash: ['melee/thrust','night'], sun: ['holy/sunburst','sun'], night: ['shadow/curse','night'],
  maw: ['shadow/grasping-hands','maw'], burn: ['fire/campfire','sun'], shield: ['holy/divine-shield','sun'],
  night_shield: ['holy/divine-shield','night'], maw_shield: ['holy/divine-shield','maw'],
  stealth: ['shadow/eclipse','night'], lifesteal: ['shadow/life-steal','maw'], sacrifice: ['shadow/hex-sigil','maw'],
  reveal: ['holy/holy-pillar','sun'], heal: ['holy/heal','sun'], maw_heal: ['holy/heal','maw'],
  tentacle: ['shadow/shadow-tendrils','tide'], tide: ['water/wave-crash','tide'], bell: ['water/ripples','tide'],
  warning: ['water/ripples','sun'], orb: ['water/water-orb','tide'], wave: ['water/ripples','night'],
  heart: ['pickups/heart-pickup','maw'], gaze: ['arcane/arcane-beam','maw'], mist: ['weather/fog','tide'],
  pickup: ['pickups/collect-burst','sun'],
  enemy_slash: ['melee/sword-slash','tide'], enemy_rend: ['melee/claw-swipe','tide'],
};
mkdirSync(out, {recursive:true});
const index = {};
for (const [name,[id,palette]] of Object.entries(recipes)) {
  const fx = await loadEffect(id);
  // actor:false only hides the gallery stand-in. Body-recolor effects would still
  // bake its pixels into the exported sprite. Keep the anchors, remove its art.
  const actor=stockActor(2);
  actor.pixels=new Uint32Array(actor.pixels.length);
  actor.mask={...actor.mask,data:new Uint8Array(actor.mask.data.length)};
  const r = renderFrames(fx, {actor:false, fps:30, options:{palette:palettes[palette],light:.45,seed:17,actor}});
  const sheet = spriteSheet(fx,r,name);
  save(join(out,name+'.png'),sheet.png);
  index[name] = {id,palette,fps:r.fps,count:r.n,width:r.w,height:r.h,columns:sheet.json.meta.pixelfx.columns,
    origin:fx.meta.origin,duration:fx.meta.duration,loop:fx.meta.loop,act:sheet.json.meta.pixelfx.act??null};
  console.log(`${name}: ${id} (${r.n} frames)`);
}
writeFileSync(join(out,'index.json'),JSON.stringify(index,null,2)+'\n');
