// Playing with a headset on, through the browser: where your head and hands are, the buttons, and the menu in
// front of you. The rules and numbers are the ones in GameRunner.cs, PilotControls.cs and PauseMenu.cs.
const T = THREE;
const FIRE = 1, HAND = 2, BOMB = 4, FLIP = 8;
const EYES = ['BOTH EYES', 'LEFT EYE', 'RIGHT EYE'], COLOURS = ['BLUE AND GOLD', 'HIGH CONTRAST', 'SHADES ONLY'];

const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), dead = v => Math.abs(v) < .12 ? 0 : v, wrap = (v, n) => (v % n + n) % n;
/** Gentle near the middle for aiming, full speed at the edge. */
const curve = (x, y) => { const d = Math.hypot(x, y), m = clamp((d - .12) / .86, 0, 1); return m ? [x / d * m * (.4 + .6 * m), y / d * m * (.4 + .6 * m)] : [0, 0]; };

export class Headset {
  constructor(world, options) {
    Object.assign(this, { world, options, on: false, centred: false, menuAt: 0, repeat: 0, vignette: 0, buttons: {}, hands: {}, offset: 0 });
    this.onEnter = this.onLeave = this.onBlur = () => {};
    this.head = new T.Quaternion(); this.at = new T.Vector3(); this.eye = new T.Vector3();
    const xr = world.renderer.xr;
    xr.setReferenceSpaceType('local');
    xr.cameraAutoUpdate = false; // World.render does it, so that it can leave one eye out
    xr.addEventListener('sessionend', () => { this.on = false; xr.enabled = false; world.leaveHeadset(); this.onLeave(); });
  }

  static async available() { try { return !!await navigator.xr?.isSessionSupported('immersive-vr'); } catch { return false; } }

  /** Call it from a tap: browsers do not allow it otherwise. */
  async enter() {
    if (this.on || this.entering) return;
    this.entering = true;
    try {
      const session = await navigator.xr.requestSession('immersive-vr'), xr = this.world.renderer.xr;
      try { if (session.supportedFrameRates?.includes(72)) session.updateTargetFrameRate(72).catch(() => {}); } catch { /* the headset chooses */ }
      session.addEventListener('visibilitychange', () => { if (session.visibilityState !== 'visible') this.onBlur(); });
      xr.enabled = true;
      await xr.setSession(session);
      xr.getReferenceSpace().addEventListener?.('reset', () => { this.centred = false; });
      const layer = xr.getBaseLayer();
      this.world.enterHeadset(layer.framebufferWidth / 2, layer.framebufferHeight);
      this.on = true; this.centred = false; this.buttons = {}; this.menuAt = 0;
      this.onEnter();
    } catch (e) { this.world.renderer.xr.enabled = false; throw e; } finally { this.entering = false; }
  }

  leave() { this.world.renderer.xr.getSession()?.end().catch(() => {}); }

  /** Reads the head, the hands and the buttons. "worn" is the engine's own list of numbers: see Bridge.cs. */
  read(worn) {
    const xr = this.world.renderer.xr, frame = xr.getFrame(), space = xr.getReferenceSpace(), pose = frame?.getViewerPose(space);
    this.pressed = {}; this.stick = { left: [0, 0], right: [0, 0] };
    if (pose) this.look(pose);
    const tracking = this.world.tracking.matrix, turn = new T.Quaternion().setFromRotationMatrix(tracking), put = (i, v) => worn.set([v.x, v.y, v.z], i);
    const head = turn.clone().multiply(this.head), eye = this.eye.clone().applyMatrix4(tracking);
    worn[0] = 1; put(1, eye); put(4, this.ahead = new T.Vector3(0, 0, -1).applyQuaternion(head)); put(7, this.up = new T.Vector3(0, 1, 0).applyQuaternion(head));
    worn[10] = this.halfWidth || .9; worn[11] = .9;
    this.local = eye;
    this.world.wear(this.at, this.head, eye);

    worn[12] = worn[19] = 0;
    const seen = {};
    for (const source of xr.getSession()?.inputSources || []) {
      const side = source.handedness, pad = source.gamepad;
      if (side !== 'left' && side !== 'right') continue;
      this.hands[side] = source;
      const point = frame.getPose(source.targetRaySpace, space), grip = source.gripSpace && frame.getPose(source.gripSpace, space) || point;
      if (point) {
        const o = side === 'right' ? 12 : 19, q = new T.Quaternion().copy(point.transform.orientation), p = new T.Vector3().copy(grip.transform.position);
        worn[o] = 1; put(o + 1, p.clone().applyMatrix4(tracking)); put(o + 4, new T.Vector3(0, 0, -1).applyQuaternion(turn.clone().multiply(q)));
        this.world.glove(side, p, q); seen[side] = true;
      }
      if (!pad) continue;
      const a = pad.axes, was = this.buttons[side] || [];
      this.stick[side] = a.length > 3 ? [a[2], -a[3]] : [a[0] || 0, -(a[1] || 0)];
      const now = this.buttons[side] = pad.buttons.map((b, i) => i === 0 ? b.value > (was[0] ? .3 : .5) : b.pressed);
      this.pressed[side] = now.map((b, i) => b && !was[i]);
    }
    for (const side of ['left', 'right']) if (!seen[side]) this.world.glove(side, null);
  }

  look(pose) {
    const eyes = this.options.eyes, view = eyes ? pose.views.find(v => v.eye === EYES[eyes].split(' ')[0].toLowerCase()) : null;
    this.at.copy(pose.transform.position); this.head.copy(pose.transform.orientation);
    this.eye.copy((view || pose).transform.position);
    this.world.onlyEye = view ? pose.views.indexOf(view) : -1;
    // A single eye sees less on the side of the nose, so ask the headset how much.
    this.halfWidth = view ? clamp((1 - Math.abs(view.projectionMatrix[8])) / view.projectionMatrix[0], .5, .9) : .9;
    if (this.centred) return;
    // Put the pilot's eyes at the middle of the cockpit, facing the nose, wherever they sit or stand.
    // With one eye in use, that eye goes in the middle, so the aiming marks and the console line up for it.
    const ahead = new T.Vector3(0, 0, -1).applyQuaternion(this.head);
    if (Math.hypot(ahead.x, ahead.z) < .22) return;
    const q = new T.Quaternion().setFromAxisAngle(new T.Vector3(0, 1, 0), Math.atan2(ahead.x, -ahead.z));
    this.world.tracking.matrix.makeRotationFromQuaternion(q).setPosition(this.eye.clone().applyQuaternion(q).negate());
    this.centred = true;
  }

  get confirm() { return !!(this.pressed.right?.[0] || this.pressed.right?.[4]); }
  get pause() { return !!this.pressed.left?.[5]; }
  get recentre() { return !!this.pressed.right?.[3]; }

  /** The same numbers as Controls.read. */
  input() {
    const { left, right } = this.stick, p = this.pressed, [x, y] = curve(...right);
    const buttons = (this.buttons.right?.[0] ? FIRE : 0) | (p.left?.[0] ? HAND : 0) | (p.left?.[4] ? BOMB : 0) | (p.right?.[4] ? FLIP : 0);
    return { throttle: dead(left[1]), side: dead(left[0]), x, y: this.options.invert ? -y : y, buttons };
  }

  buzz(side, strength, seconds) {
    if (!this.on) return;
    for (const s of side ? [side] : ['left', 'right']) try { this.hands[s]?.gamepad?.hapticActuators?.[0]?.pulse(strength, seconds * 1000)?.catch?.(() => {}); } catch { /* it does not buzz */ }
  }

  /** Darkens the edges of the view during turns, and everything during a fade. */
  comfort(dt, turning, speed, calm, fade) {
    const want = calm ? 0 : this.options.comfort / 3 * clamp(turning * 1.1 + speed * .25, 0, 1), d = want - this.vignette;
    this.vignette += clamp(d, -dt * 3, dt * 3);
    this.world.shadeEdges(this.vignette, fade);
  }

  // ---------------------------------------------------------------- the menu in front of you

  /** The menu. "do" has the things only the game can do: resume, again, changed. */
  menu(act) {
    const o = this.options, tick = k => [() => o[k] ? 'ON' : 'OFF', () => { o[k] = !o[k]; }], step = (k, from, n) => [() => String(o[k] || 'OFF'), d => { o[k] = wrap(o[k] - from + d, n) + from; }];
    const items = this.items = [
      ['RESUME', null, null, act.resume],
      ['HEADSET VIEW', () => EYES[o.eyes], d => { o.eyes = wrap(o.eyes + d, 3); this.centred = false; }],
      ['COLOURS', () => COLOURS[o.palette], d => { o.palette = wrap(o.palette + d, 3); }],
      ['OUTLINES', ...step('outline', 1, 5)],
      ['RADAR ICONS', ...step('icons', 1, 5)],
      ['REFLECTIONS', ...tick('reflections')],
      ['SHADOWS', ...tick('shadows')],
      ['COMFORT SHADE', ...step('comfort', 0, 4)],
      ['INVERT PITCH', ...tick('invert')],
      ['FOLLOW CURVE', ...tick('curve')],
      ['VOLUME', () => String(o.volume), d => { o.volume = wrap(o.volume + d, 11); }],
      ['RECENTRE VIEW', null, null, () => { this.centred = false; }],
      ['START AGAIN', null, null, act.again],
      ['LEAVE VR', null, null, () => this.leave()]];
    this.changed = act.changed;
    return items;
  }

  useMenu(dt) {
    const x = this.stick.left[0] + this.stick.right[0], y = this.stick.left[1] + this.stick.right[1];
    let dx = 0, dy = 0;
    this.repeat -= dt;
    if (Math.hypot(x, y) < .5) this.repeat = 0;
    else if (this.repeat <= 0) { this.repeat = .28; if (Math.abs(y) > Math.abs(x)) dy = Math.sign(y); else dx = Math.sign(x); }
    if (dy) { this.menuAt = wrap(this.menuAt - dy, this.items.length); return; }
    const [, , change, run] = this.items[this.menuAt];
    if (this.confirm && run) run();
    else if (change && (dx || this.confirm)) { change(dx || 1); this.changed(); }
  }

  menuText(rate) {
    return this.items.map(([name, value], i) => (i === this.menuAt ? '> ' : '  ') + name.padEnd(15) + (value ? value() : '').padEnd(13)).join('\n') + `\n\n${rate} FRAMES A SECOND`;
  }
}
