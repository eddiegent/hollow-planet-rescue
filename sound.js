// Plays the game's generated sounds. The names are the ones in SoundBank.cs, the numbers those in AudioDirector.cs.
const RATE = 44100;

export class Sound {
  constructor(index, data) {
    this.index = index; this.data = data; this.volume = .8; this.depth = 0;
  }

  /** Browsers only allow sound after a tap, so this is called from one. */
  start() {
    if (this.ctx) { this.ctx.resume().catch(() => {}); return; }
    const Context = window.AudioContext || window.webkitAudioContext;
    if (!Context) return;
    const ctx = this.ctx = new Context();
    ctx.resume().catch(() => {});
    this.clips = {};
    for (const [name, [at, length]] of Object.entries(this.index)) {
      const from = new Int16Array(this.data, at * 2, length), buffer = ctx.createBuffer(1, length, RATE), to = buffer.getChannelData(0);
      for (let i = 0; i < length; i++) to[i] = from[i] / 32768;
      this.clips[name] = buffer;
    }
    this.master = ctx.createGain(); this.master.gain.value = this.volume; this.master.connect(ctx.destination);
    // In the caves everything gets an echo: noise that dies away, used as the shape of the room.
    // It must have the device's own rate: 44100 on some, 48000 on iPads.
    const rate = ctx.sampleRate, room = ctx.createBuffer(2, Math.round(rate * 2.2), rate);
    for (let c = 0; c < 2; c++) { const x = room.getChannelData(c); let low = 0; for (let i = 0; i < x.length; i++) { low += .3 * (Math.random() * 2 - 1 - low); x[i] = low * Math.exp(-i / rate * 2.6); } }
    const echo = ctx.createConvolver(); echo.buffer = room;
    this.wet = ctx.createGain(); this.wet.gain.value = 0;
    this.bus = ctx.createGain(); this.bus.connect(this.master); this.bus.connect(echo); echo.connect(this.wet); this.wet.connect(this.master);
    this.engine = this.loop('EngineLoop'); this.wind = this.loop('CaveLoop'); this.alarm = this.loop('AlarmLoop');
    this.hums = [0, 1, 2, 3].map(() => {
      const p = this.panner(); p.connect(this.bus);
      return { panner: p, lander: this.loop('LanderLoop', p), mutant: this.loop('MutantLoop', p) };
    });
  }

  loop(name, to = this.bus) {
    const s = this.ctx.createBufferSource(), g = this.ctx.createGain();
    s.buffer = this.clips[name]; s.loop = true; g.gain.value = 0; s.connect(g).connect(to); s.start();
    return { pitch: s.playbackRate, volume: g.gain };
  }

  panner() {
    const p = this.ctx.createPanner();
    p.panningModel = 'equalpower'; p.distanceModel = 'inverse'; p.refDistance = 22; p.maxDistance = 500;
    return p;
  }

  play(name, volume, at, spread = 0) {
    if (!this.ctx || this.ctx.state !== 'running') return;
    const s = this.ctx.createBufferSource(), g = this.ctx.createGain();
    s.buffer = this.clips[name]; g.gain.value = volume; s.playbackRate.value = 1 + (Math.random() * 2 - 1) * spread;
    s.connect(g);
    if (at) { const p = this.panner(); this.move(p, at); g.connect(p).connect(this.bus); } else g.connect(this.bus);
    s.start();
  }

  move(p, [x, y, z]) {
    if (p.positionX) { p.positionX.value = x; p.positionY.value = y; p.positionZ.value = z; } else p.setPosition(x, y, z);
  }

  setVolume(v) { this.volume = v; if (this.master) this.master.gain.value = v; }
  pause(on) { if (this.ctx) (on ? this.ctx.suspend() : this.ctx.resume()).catch(() => {}); }

  /** ears: where you look when a headset is on. Otherwise you face the nose of the ship. */
  update(s, dt, alive, danger, ears = [s[9], s[10], s[11], s[6], s[7], s[8]]) {
    if (!this.ctx) return;
    const l = this.ctx.listener, now = this.ctx.currentTime, to = (p, v) => p.setTargetAtTime(v, now, .12);
    if (l.positionX) {
      l.positionX.value = s[0]; l.positionY.value = s[1]; l.positionZ.value = s[2];
      [l.forwardX, l.forwardY, l.forwardZ, l.upX, l.upY, l.upZ].forEach((p, i) => { p.value = ears[i]; });
    } else { l.setPosition(s[0], s[1], s[2]); l.setOrientation(...ears); }
    const speed = Math.min(1, s[22]);
    to(this.engine.volume, alive ? .1 + .22 * speed : 0); to(this.engine.pitch, .7 + .9 * speed);
    to(this.alarm.volume, danger ? .16 : 0);
    to(this.wind.volume, .3 * s[23]); to(this.wet.gain, .5 * s[23]);
    this.hums.forEach((h, i) => {
      const o = 27 + i * 4;
      this.move(h.panner, [s[o + 1], s[o + 2], s[o + 3]]);
      to(h.lander.volume, s[o] === 1 ? .5 : 0); to(h.mutant.volume, s[o] === 2 ? .5 : 0);
    });
  }
}
