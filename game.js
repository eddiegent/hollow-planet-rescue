// Hollow Planet Rescue, test version for the browser. The rules are the game's own C# code, compiled for the web
// (see engine/ and Bridge.cs). This file loads everything, passes the controls in and draws what comes out.
import { World } from './draw.js';
import { Sound } from './sound.js';
import { Controls } from './controls.js';
import { Tilt } from './tilt.js';
import { Headset } from './headset.js';

const $ = id => document.getElementById(id);
const EVENTS = ['GameStart', 'WaveStart', 'WaveClear', 'GameOver', 'Shoot', 'ShotHitGround', 'EnemyShoot', 'EnemySpawn', 'EnemyKilled', 'Abduct', 'HumanFalling', 'HumanDied', 'HumanLanded', 'Mutated',
  'PlanetLost', 'HookLaunch', 'HookGrab', 'HookMiss', 'HookFull', 'Aboard', 'DropOff', 'Bomb', 'BombEmpty', 'ShipHit', 'ShipDestroyed', 'Respawn', 'Flip', 'ExtraBomb', 'ExtraLife'];
const TITLE = 0, PLAYING = 1, WAVE_CLEAR = 2, DYING = 3, GAME_OVER = 4;

const oops = window.oops; // in index.html, so that it works even if this file does not load

const options = { palette: 0, outline: 2, turning: 9, tilting: 9, steer: '', volume: 8, invert: false, curve: true, reflections: true, shadows: true, eyes: 0, comfort: 2, icons: 2, best: 0 };
try { Object.assign(options, JSON.parse(localStorage.getItem('hollow-planet') || '{}')); } catch { /* start with the defaults */ }
const save = () => { try { localStorage.setItem('hollow-planet', JSON.stringify(options)); } catch { /* not kept */ } };

// ------------------------------------------------------------------ how to steer

const tilt = new Tilt(), touchScreen = matchMedia('(pointer:coarse)').matches || navigator.maxTouchPoints > 1;
// Phones start on tilt. Tablets are heavy to tilt for long, so they start on the thumb.
if (!['tilt', 'thumb'].includes(options.steer)) options.steer = Math.min(screen.width, screen.height) < 600 ? 'tilt' : 'thumb';
let steer = touchScreen ? options.steer : 'thumb';

function showSteering(note = '') {
  const tilting = steer === 'tilt';
  for (const e of document.getElementsByName('steer')) e.checked = e.value === steer;
  $('steer').value = steer;
  $('steerBy').hidden = $('steerRow').hidden = !touchScreen;
  $('tiltRow').hidden = !tilting; $('thumbRow').hidden = tilting;
  $('stick').hidden = tilting; $('level').hidden = $('levelHow').hidden = !tilting;
  $('steerHead').textContent = tilting ? 'Tilt, and right thumb' : 'Right thumb';
  $('steerHow').textContent = tilting ? 'Tilt sideways to turn, away from you to dive, towards you to climb.' : 'Put it anywhere on the right and slide to steer.';
  $('note').textContent = $('menuNote').textContent = note;
}
/** Switches to tilt if the sensors answer, and otherwise back to the thumb with the reason. Call it from a tap. */
async function useTilt() {
  const reason = await tilt.listen();
  if (steer !== 'tilt') return false; // changed their mind while being asked
  if (reason) steer = 'thumb';
  showSteering(reason && reason + ' Your thumb steers for now.');
  return !reason;
}
async function choose(mode) {
  steer = options.steer = mode; save(); showSteering();
  if (mode === 'tilt' && await useTilt()) tilt.recentre();
}
showSteering();
// Asked while the game loads, because the page starts afresh once the answer is yes.
tilt.prepare().then(() => { if (steer === 'tilt' && tilt.undecided) return tilt.ask(); });

// ------------------------------------------------------------------ loading

const parts = {}, total = { world: 18.1e6, sounds: 5.2e6, engine: 5.4e6 };
function progress(name, bytes) {
  parts[name] = Math.min(bytes, total[name]);
  $('bar').style.width = 100 * Object.values(parts).reduce((a, b) => a + b, 0) / Object.values(total).reduce((a, b) => a + b, 0) + '%';
}
/** The moon and the sounds are packed as text, because the page's host does not serve raw data files. */
async function download(name) {
  const r = await fetch(name + '-data.json');
  if (!r.ok) throw new Error(`${name} did not load (${r.status})`);
  const chunks = [], reader = r.body.getReader();
  let n = 0;
  for (;;) { const { done, value } = await reader.read(); if (done) break; chunks.push(value); progress(name, n += value.length); }
  const pieces = JSON.parse(await new Blob(chunks).text()).map(atob), all = new Uint8Array(pieces.reduce((a, p) => a + p.length, 0));
  n = 0;
  for (const p of pieces) for (let i = 0; i < p.length; i++) all[n++] = p.charCodeAt(i);
  return all.buffer;
}
// The engine asks for its settings file with cookies, which a locked-down frame refuses.
const plainFetch = window.fetch.bind(window);
window.fetch = (url, o) => plainFetch(url, o?.credentials === 'include' ? { ...o, credentials: 'same-origin' } : o);
try { void window.caches; } catch { Object.defineProperty(window, 'caches', { value: undefined }); }
async function engine() {
  const { dotnet } = await import('./engine/dotnet.js');
  const runtime = await dotnet.withConfig({ disableIntegrityCheck: true, cacheBootResources: false }).withModuleConfig({ onDownloadResourceProgress: (n, of) => progress('engine', total.engine * n / of) }).create();
  const all = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
  return { runtime, game: all.Bridge };
}

const [info, index, worldData, soundData, { runtime, game }] = await Promise.all([
  fetch('world.json').then(r => r.json()), fetch('sounds.json').then(r => r.json()), download('world'), download('sounds'), engine()]);

game.Init(5); // the moon in world.bin
const address = [0, 1, 2, 3, 4, 5].map(i => game.Address(i) >> 2);
const floats = (i, n) => runtime.localHeapViewF32().subarray(address[i], address[i] + n);
const ints = n => runtime.localHeapViewI32().subarray(address[4], address[4] + n);
const sheet = (s, size) => s.set(size, floats(3, 98000), ints(120000));

const world = new World($('view'), info, worldData), sound = new Sound(index, soundData), controls = new Controls(options), vr = new Headset(world, options);

function applyOptions() {
  game.SetPalette(options.palette);
  game.SetCurve(options.curve);
  game.SetIcons(options.icons);
  const colours = Object.fromEntries(game.Colours(options.palette).split(';').filter(Boolean).map(s => { const [k, v] = s.split(':'); return [k, +v]; }));
  world.setColours(colours, options.outline);
  world.light.reflections = options.reflections; world.light.shadows = options.shadows;
  sheet(world.console, game.Shape(0));
  sound.setVolume(options.volume / 10);
}
applyOptions();
function say(label, words) {
  const s = world.labels[label];
  if (s.words === words) return;
  s.words = words;
  s.mesh.visible = !!words;
  if (words) sheet(s, game.Text(words));
  if (label === 'menu') world.fitCard(words);
}

// ------------------------------------------------------------------ playing

let quiet = '', paused = false, playing = false, shade = 0, pointsTime = 0, slow = 0, lastRatio = 0, frameTime = 1 / 60;

function react(type, at, value, kind) {
  const c = world.colours, cockpit = (n, v) => sound.play(n, v), here = (n, v = 1) => sound.play(n, v, at, .06), burst = (hex, ...r) => world.sparks.burst(at, hex, ...r);
  const points = () => { say('points', '+' + value); pointsTime = 1.6; };
  switch (type) {
    case 'Shoot': cockpit('Laser', .32); vr.buzz('right', .25, .03); break;
    case 'ShotHitGround': here('HookMiss', .25); burst(c.Laser, 6, 14, .7); break;
    case 'EnemyShoot': here('EnemyShot', .8); break;
    case 'EnemySpawn': here('Warp', .7); world.sparks.gather(at, c.LanderEdge); break;
    case 'EnemyKilled': here(kind ? 'BigExplosion' : 'Explosion'); burst(kind ? c.Mutant : c.Lander, 90, 45, 1.8); break;
    case 'Abduct': cockpit('Abduct', .35); here('Scream'); break;
    case 'HumanFalling': here('Scream'); break;
    case 'HumanDied': here('Death'); burst(c.HumanEdge, 30, 14, .9); break;
    case 'HumanLanded': cockpit('Land', .5); points(); break;
    case 'Mutated': here('Mutate'); burst(c.Mutant, 60, 25, 1.4); break;
    case 'PlanetLost': cockpit('BigExplosion', .9); break;
    case 'HookLaunch': cockpit('HookOut', .55); vr.buzz('left', .5, .08); break;
    case 'HookGrab': cockpit('HookGrab', .7); vr.buzz('left', 1, .25); burst(c.HumanEdge, 24, 12, .8); points(); break;
    case 'HookMiss': cockpit('HookMiss', .4); break;
    case 'HookFull': cockpit('HookFull', .5); break;
    case 'Aboard': cockpit('Aboard', .6); vr.buzz('left', .4, .1); break;
    case 'DropOff': cockpit('DropOff', .6); burst(c.HumanEdge, 20, 9, .8); points(); break;
    case 'Bomb': cockpit('Bomb', 1); vr.buzz(null, 1, .6); break;
    case 'BombEmpty': cockpit('Empty', .5); break;
    case 'ShipHit': cockpit('Hit', .85); vr.buzz(null, .9, .25); break;
    case 'ShipDestroyed': cockpit('BigExplosion', 1); vr.buzz(null, 1, .8); burst(c.Warning, 200, 40, 1.6); break;
    case 'Respawn': shade = 1; break;
    case 'Flip': cockpit('Flip', .5); if (vr.on) shade = .85; break;
    case 'WaveStart': cockpit('WaveStart', .55); break;
    case 'WaveClear': cockpit('WaveClear', .6); break;
    case 'ExtraBomb': case 'ExtraLife': cockpit('Extra', .7); break;
    case 'GameOver': cockpit('GameOver', .8); break;
  }
}

function step(dt) {
  const still = { throttle: 0, side: 0, x: 0, y: 0, buttons: 0 }, i = !playing || paused ? still : vr.on ? vr.input() : controls.read(dt);
  game.Step(dt, i.throttle, i.side, i.x, i.y, i.buttons, world.halfWidth, world.halfHeight, 6.5, paused);
  const s = floats(0, 64).slice(), phase = s[14];
  if (s[13]) {
    const e = floats(2, s[13] * 6).slice();
    game.ClearEvents();
    for (let o = 0; o < e.length; o += 6) react(EVENTS[e[o]], [e[o + 1], e[o + 2], e[o + 3]], e[o + 4], e[o + 5]);
  }
  world.place(s, floats(1, s[12] * 14));
  sheet(world.screens, game.Shape(1));
  const marks = playing && !paused && (phase === PLAYING || phase === WAVE_CLEAR);
  world.hud.mesh.visible = marks;
  if (marks) sheet(world.hud, game.Shape(2));

  say('score', s[17] && !(vr.on && paused) ? String(s[16]).padStart(7, '0') : '');
  say('big', !playing || paused ? '' : phase === WAVE_CLEAR ? `WAVE ${s[17]} CLEAR` : phase === PLAYING && s[15] < 2 && s[20] > 0 && s[21] <= 0 ? `WAVE ${s[17]}` : '');
  say('menu', !vr.on ? '' : playing ? paused ? vr.menuText(Math.round(1 / frameTime)) : '' : (phase === GAME_OVER ? `GAME OVER\n\nSCORE ${s[16]}\n` : 'HOLLOW PLANET RESCUE\n\n') + `BEST ${options.best}\n\nRIGHT TRIGGER TO START`);
  say('small', playing && !paused && phase === WAVE_CLEAR ? `${s[18]} PEOPLE SAFE. BONUS ${s[19]}` : '');
  if ((pointsTime -= dt) <= 0) say('points', '');
  if (!paused) world.sparks.step(dt);

  shade = Math.max(0, shade - dt * 4);
  const black = phase === DYING ? Math.max(shade, Math.min(1, s[15] - 1.8)) : shade;
  $('shade').style.opacity = black;
  if (vr.on) vr.comfort(dt, s[43], s[22], !playing || paused, black);
  sound.update(s, dt, playing && phase !== DYING && phase !== GAME_OVER, phase === PLAYING && s[24] === 1, vr.on ? ears(s) : undefined);

  if (playing && phase === GAME_OVER && s[15] > 1.5) finish(s[16]);
}

/** Which way the pilot's head faces, out in the world. */
function ears(s) { return [vr.ahead, vr.up].flatMap(v => [0, 1, 2].map(k => s[3 + k] * v.x + s[6 + k] * v.y - s[9 + k] * v.z)); }

function finish(score) {
  const best = score > options.best;
  if (best) { options.best = score; save(); }
  playing = false; controls.active = false;
  $('result').textContent = `Game over. ${score.toLocaleString('en')} points` + (best ? ', your best so far.' : `. Your best is ${options.best.toLocaleString('en')}.`);
  $('playText').textContent = 'Play again';
  $('title').hidden = false; $('touch').hidden = $('pause').hidden = true;
  if (document.pointerLockElement) document.exitPointerLock();
}

let starting = false;
async function play() {
  if (starting) return;
  try { sound.start(); sound.pause(false); } catch (e) { sound.ctx = null; quiet = e.message; } // no sound is better than no game
  if (steer === 'tilt' && !vr.on) {
    starting = true;
    const works = await useTilt();
    starting = false;
    if (!works) { if (playing) { $('menu').hidden = true; playing = false; $('title').hidden = false; $('pause').hidden = true; } return; }
  }
  setSteering();
  try { navigator.wakeLock?.request('screen').catch(() => {}); } catch { /* the screen may dim */ }
  game.Start();
  playing = controls.active = true; paused = false; shade = 1;
  controls.throttle = .5; controls.presses = 0;
  $('title').hidden = $('menu').hidden = true; $('pause').hidden = false; $('touch').hidden = !controls.touch;
  controls.showThrottle();
}

function setSteering() { controls.tilt = steer === 'tilt' && !vr.on ? tilt : null; tilt.recentre(); }

function pause(on) {
  if (!playing || on === paused) return;
  if (!on) setSteering();
  paused = on; controls.active = !on; controls.held = 0; controls.presses = 0;
  $('menu').hidden = !on; $('touch').hidden = on || !controls.touch;
  $('rate').textContent = `Running at ${Math.round(1 / frameTime)} frames a second, ${Math.round(innerWidth * world.ratio)} by ${Math.round(innerHeight * world.ratio)} dots.${quiet && ' No sound: ' + quiet}`;
  if (on && document.pointerLockElement) document.exitPointerLock();
  sound.pause(on);
}

$('play').addEventListener('click', play);
$('again').addEventListener('click', play);
$('resume').addEventListener('click', () => pause(false));
$('pause').addEventListener('click', () => pause(true));
controls.onPause = () => pause(!paused);
document.addEventListener('visibilitychange', () => { if (document.hidden && !vr.on) pause(true); });
document.addEventListener('pointerlockchange', () => { if (!document.pointerLockElement && playing && !paused) pause(true); });
addEventListener('resize', () => { world.resize(); controls.showThrottle(); });
for (const e of document.getElementsByName('steer')) e.addEventListener('change', () => choose(e.value));
$('steer').addEventListener('change', () => choose($('steer').value));
const settings = ['palette', 'outline', 'turning', 'tilting', 'volume', 'invert', 'curve', 'reflections', 'shadows', 'eyes'];
function showOptions() { for (const id of settings) { const e = $(id); if (e.type === 'checkbox') e.checked = options[id]; else e.value = options[id]; } }
showOptions();
for (const id of settings) {
  const e = $(id), tick = e.type === 'checkbox';
  e.addEventListener('input', () => { options[id] = tick ? e.checked : +e.value; applyOptions(); save(); });
}

/** Draws fewer dots when the device cannot keep up, then leaves out shadows, then reflections. */
function keepUp(now, real) {
  frameTime += (real - frameTime) * .04;
  slow = real > (vr.on ? .018 : 1 / 48) ? slow + 1 : Math.max(0, slow - 1);
  if (slow <= 50 || now - lastRatio < 2500) return;
  const light = world.light;
  if (!vr.on && (world.ratio > 1.3 || (world.ratio > 1 && !light.shadows && !light.reflections))) { world.ratio = Math.max(1, world.ratio * .82); world.resize(); }
  else if (light.shadows) light.shadows = false;
  else if (light.reflections) light.reflections = false;
  slow = 0; lastRatio = now;
}

// ------------------------------------------------------------------ with a headset on

/** Before each picture: head, hands and buttons, then the menu and starting a game. */
function wear(dt) {
  vr.read(floats(5, 32));
  if (vr.recentre) vr.centred = false;
  if (!playing) { if (vr.confirm) play(); return; }
  if (vr.pause) { pause(!paused); return; }
  if (paused) vr.useMenu(dt);
}
vr.menu({ resume: () => pause(false), again: play, changed: () => { applyOptions(); save(); showOptions(); } });
vr.onEnter = () => { controls.tilt = null; showSteering(); };
vr.onLeave = () => { floats(5, 32).fill(0); last = performance.now(); if (playing && !paused) pause(true); else controls.showThrottle(); };
vr.onBlur = () => pause(true);
async function putOn() {
  try { sound.start(); sound.pause(paused && playing); } catch (e) { sound.ctx = null; quiet = e.message; }
  try { await vr.enter(); } catch (e) { $('note').textContent = $('menuNote').textContent = 'The headset view did not start: ' + e.message; }
}
for (const b of document.querySelectorAll('.vr')) b.addEventListener('click', putOn);
Headset.available().then(yes => { document.body.classList.toggle('headset', yes); });

let last = performance.now();
function frame(now) {
  const real = Math.max(0, (now - last) / 1000);
  last = now;
  if (document.hidden && !vr.on) return;
  if (vr.on) wear(Math.min(real, 1 / 20));
  if (playing && !paused && real < .5) keepUp(now, real);
  step(Math.min(real, 1 / 20));
  world.render();
}

if (options.best) $('result').textContent = `Your best is ${options.best.toLocaleString('en')}.`;
$('playText').textContent = 'Play';
$('play').disabled = false;
window.hollowPlanet = { vr, tilt, game, world, controls, step, state: () => floats(0, 64).slice() };
world.renderer.setAnimationLoop(frame);
