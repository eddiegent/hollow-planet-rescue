// Touch, gamepad, keyboard and mouse, turned into the same few numbers.
const $ = id => document.getElementById(id);

/** Keeps a finger with the control it landed on. It fails harmlessly if the finger has already gone. */
const grab = (element, e) => { try { element.setPointerCapture(e.pointerId); } catch { /* gone */ } };

export class Controls {
  constructor(options) {
    this.options = options; this.throttle = .5; this.keys = new Set(); this.presses = 0; this.held = 0;
    this.stick = { id: null, x: 0, y: 0 }; this.mouse = { x: 0, y: 0 }; this.pads = [];
    this.touch = matchMedia('(pointer:coarse)').matches || navigator.maxTouchPoints > 1;
    this.tilt = null; // set while tilting steers the ship
    this.active = false; this.onPause = () => {};
    this.bindTouch(); this.bindKeys();
    this.showThrottle();
  }

  bindTouch() {
    const slide = $('throttle');
    const drag = e => {
      const r = slide.getBoundingClientRect(), t = 1 - (e.clientY - r.top - 24) / (r.height - 48);
      let v = -.35 + 1.35 * Math.max(0, Math.min(1, t));
      if (Math.abs(v) < .09) v = 0;
      this.throttle = v; this.showThrottle();
    };
    slide.addEventListener('pointerdown', e => { grab(slide, e); drag(e); });
    slide.addEventListener('pointermove', e => { if (slide.hasPointerCapture(e.pointerId)) drag(e); });

    for (const [id, bit] of [['fire', 1], ['hand', 2], ['bomb', 4], ['flip', 8]]) {
      const b = $(id), up = () => { b.classList.remove('on'); this.held &= ~bit; };
      b.addEventListener('pointerdown', e => { e.preventDefault(); grab(b, e); b.classList.add('on'); this.held |= bit; this.presses |= bit; });
      b.addEventListener('pointerup', up); b.addEventListener('pointercancel', up); b.addEventListener('lostpointercapture', up);
    }

    // The stick appears under whichever finger lands on the right half.
    const view = $('view'), ring = $('stick'), nub = ring.firstElementChild, s = this.stick, reach = 62;
    const end = e => { if (e.pointerId !== s.id) return; s.id = null; s.x = s.y = 0; ring.classList.remove('on'); ring.style.cssText = ''; nub.style.transform = ''; };
    view.addEventListener('pointerdown', e => {
      if (e.pointerType === 'mouse') { this.mouseDown(e); return; }
      if (this.tilt || s.id !== null || e.clientX < innerWidth * .42) return;
      grab(view, e);
      Object.assign(s, { id: e.pointerId, cx: e.clientX, cy: e.clientY });
      ring.classList.add('on');
      ring.style.cssText = `left:${e.clientX - 68}px;top:${e.clientY - 68}px;right:auto;bottom:auto`;
    });
    view.addEventListener('pointermove', e => {
      if (e.pointerId !== s.id) return;
      let x = e.clientX - s.cx, y = e.clientY - s.cy;
      const d = Math.hypot(x, y);
      if (d > reach) {
        // The ring follows a finger that slides past its edge, so turning back works at once.
        s.cx += x * (1 - reach / d); s.cy += y * (1 - reach / d); x *= reach / d; y *= reach / d;
        ring.style.left = s.cx - 68 + 'px'; ring.style.top = s.cy - 68 + 'px';
      }
      s.x = x / reach; s.y = -y / reach;
      nub.style.transform = `translate(${x}px,${y}px)`;
    });
    for (const t of ['pointerup', 'pointercancel', 'lostpointercapture']) view.addEventListener(t, end);
    $('level').addEventListener('pointerdown', e => { e.preventDefault(); this.tilt?.recentre(); });
    for (const t of ['gesturestart', 'contextmenu', 'dblclick']) document.addEventListener(t, e => e.preventDefault());
    addEventListener('pointerdown', e => { if (e.pointerType === 'touch') this.touch = true; }, true);
  }

  showThrottle() {
    const h = v => (24 + (1 - (v + .35) / 1.35) * ($('throttle').clientHeight - 48 || 200)) + 'px', k = $('knob');
    k.style.top = `calc(${h(this.throttle)} - 21px)`; k.style.marginBottom = 0; $('zero').style.top = h(0);
    $('throttle').setAttribute('aria-valuenow', Math.round(this.throttle * 100));
  }

  bindKeys() {
    const bits = { ControlLeft: 1, KeyE: 2, KeyB: 4, Space: 8 };
    addEventListener('keydown', e => {
      if (e.code === 'Escape' || e.code === 'KeyP') { this.onPause(); return; }
      if (!this.active) return;
      if (e.code === 'Space' || e.code.startsWith('Arrow')) e.preventDefault();
      if (bits[e.code] && !e.repeat) this.presses |= bits[e.code];
      this.keys.add(e.code);
    });
    addEventListener('keyup', e => this.keys.delete(e.code));
    addEventListener('blur', () => { this.keys.clear(); this.button = 0; });
    addEventListener('mousemove', e => {
      if (!this.active || document.pointerLockElement !== $('view')) return;
      this.mouse.x = Math.max(-1, Math.min(1, this.mouse.x + e.movementX * .006)); this.mouse.y = Math.max(-1, Math.min(1, this.mouse.y - e.movementY * .006));
    });
    addEventListener('mouseup', e => { if (e.button === 0) this.button = 0; });
  }

  mouseDown(e) {
    if (!this.active) return;
    if (document.pointerLockElement !== $('view')) { try { $('view').requestPointerLock()?.catch?.(() => {}); } catch { /* arrows still steer */ } }
    if (e.button === 0) { this.button = 1; this.presses |= 1; } else this.presses |= e.button === 2 ? 2 : 4;
  }

  /** Throttle, sideways, steering and buttons for this frame. */
  read(dt) {
    const k = c => this.keys.has(c) ? 1 : 0, { stick, mouse, options } = this;
    // Gentle near the middle for aiming, full speed at the edge.
    const curve = (x, y) => { const d = Math.hypot(x, y), m = Math.max(0, Math.min(1, (d - .08) / .9)); return m ? [x / d * m * (.4 + .6 * m), y / d * m * (.4 + .6 * m)] : [0, 0]; };
    let [x, y] = curve(stick.x, stick.y), throttle = this.touch ? this.throttle : 0, side = 0, held = this.held | (this.button || 0) | k('ControlLeft');
    if (this.tilt) [x, y] = curve(...this.tilt.read(dt, options.tilting));
    else if (this.touch) { x *= options.turning / 10; y *= options.turning / 10; }
    const calm = Math.exp(-3.5 * dt); mouse.x *= calm; mouse.y *= calm;
    x += mouse.x + k('ArrowRight') - k('ArrowLeft'); y += mouse.y + k('ArrowUp') - k('ArrowDown');
    const go = k('KeyW') - k('KeyS'); if (go) throttle = go;
    side += k('KeyD') - k('KeyA');
    let pads = []; try { pads = navigator.getGamepads?.() || []; } catch { /* not allowed here */ }
    for (const p of pads) {
      if (!p || !p.connected || p.axes.length < 4) continue;
      const dead = v => Math.abs(v) < .14 ? 0 : v, on = i => p.buttons[i]?.pressed, now = (on(7) ? 1 : 0) | (on(6) ? 2 : 0) | (on(3) ? 4 : 0) | (on(0) ? 8 : 0) | (on(9) ? 16 : 0), was = this.pads[p.index] || 0;
      if (now || p.axes.some(dead)) this.padUsed = true;
      if (!this.padUsed) continue;
      throttle = -dead(p.axes[1]); side += dead(p.axes[0]);
      const c = curve(p.axes[2], -p.axes[3]); x += c[0]; y += c[1];
      held |= now & 1; this.presses |= now & ~was & 15;
      if (now & ~was & 16) this.onPause();
      this.pads[p.index] = now;
    }
    const buttons = held & 1 | this.presses; this.presses = 0;
    const limit = Math.max(1, Math.hypot(x, y));
    return { throttle, side: Math.max(-1, Math.min(1, side)), x: x / limit, y: (options.invert ? -y : y) / limit, buttons };
  }
}
