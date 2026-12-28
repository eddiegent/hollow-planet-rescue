// Steering by tilting the phone or tablet. The browser blends the gyroscope (quick) and the accelerometer (steady)
// into one position; this turns that into a stick, measured from however the device was held at the start.
const rad = Math.PI / 180;

/** Which way is up, as seen by someone looking at the screen: [right, top, out of the glass]. */
export function upOnScreen(beta, gamma, angle) {
  const b = beta * rad, g = gamma * rad, a = angle * rad;
  const x = -Math.cos(b) * Math.sin(g), y = Math.sin(b), z = Math.cos(b) * Math.cos(g);
  return [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a), z];
}
/** Roll: right side down is positive. Lean: top towards you is positive. In degrees. */
export const attitude = ([x, y, z]) => ({ roll: Math.asin(Math.max(-1, Math.min(1, -x))) / rad, lean: Math.atan2(y, z) / rad });
const wrap = d => ((d + 540) % 360) - 180;

export class Tilt {
  constructor() {
    this.state = 'unknown'; // then granted, denied, unavailable, or something else if nobody has been asked yet
    this.now = null; this.level = null; this.smooth = null; this.wait = 0; this.angle = 0;
    this.needsTap = typeof window.DeviceOrientationEvent?.requestPermission === 'function';
  }

  /** Finds out whether the page may read the sensors. Outside the claude.ai viewer only the browser decides. */
  async prepare() {
    const inViewer = !!window.claude?.use;
    try {
      this.permissions = inViewer ? await window.claude.use('permissions') : null;
      this.state = this.permissions ? await this.permissions.state('motion') : inViewer ? 'unavailable' : 'granted';
    } catch { this.state = 'unavailable'; }
    return this.state;
  }

  get undecided() { return !['unknown', 'granted', 'denied', 'unavailable'].includes(this.state); }

  /** Asks once. If the answer is yes, the viewer reloads the page by itself. */
  ask() {
    return this.asking ||= (async () => {
      try { this.state = (await this.permissions.request(['motion'])).motion; } catch { /* no answer: it can be asked again */ }
      this.asking = null;
      if (this.state === 'granted') await new Promise(r => setTimeout(r, 12000));
    })();
  }

  /** Call from a tap: browsers that ask for permission only do so then. Gives '' when the sensors answer, otherwise the reason in words. */
  async listen() {
    if (this.now) return '';
    if (this.undecided) await this.ask();
    if (this.undecided) return 'Motion access has not been allowed yet. Choose Tilt to be asked again.';
    if (this.state === 'denied') return 'Motion access was refused for this page. You can allow it again in the page\'s Permissions menu.';
    if (this.state === 'unavailable') return 'The motion sensors can\'t be reached here. Open this page in Chrome or Safari, not in the Claude app.';
    let refused = false;
    if (this.needsTap) {
      let answer = 'denied';
      try { answer = await window.DeviceOrientationEvent.requestPermission(); } catch { /* not allowed here */ }
      refused = answer !== 'granted'; // some browsers say no here and send the numbers anyway
    }
    if (!this.bound) {
      this.bound = true;
      window.addEventListener('deviceorientation', e => {
        if (e.beta === null || e.gamma === null) return;
        const angle = window.orientation ?? screen.orientation?.angle ?? 0;
        if (angle !== this.angle) { this.angle = angle; this.recentre(); }
        this.now = upOnScreen(e.beta, e.gamma, angle);
      });
    }
    for (let i = 0; i < 24 && !this.now; i++) await new Promise(r => setTimeout(r, 50));
    return this.now ? '' : refused ? 'The browser did not allow the motion sensors. Close this tab and open the page again to be asked once more.' : 'This device has no motion sensors that the browser can read.';
  }

  /** However the device is held a moment from now becomes straight ahead. The moment lets the tap itself settle. */
  recentre() { this.level = null; this.wait = .3; }

  /** The stick, -1 to 1 each way. Strength 9 gives full turn at 25 degrees. */
  read(dt, strength) {
    if (!this.now) return [0, 0];
    const k = 1 - Math.exp(-dt / .05);
    this.smooth = this.smooth && this.level ? this.smooth.map((v, i) => v + (this.now[i] - v) * k) : [...this.now];
    if (!this.level) {
      if ((this.wait -= dt) > 0) return [0, 0];
      this.level = attitude(this.smooth);
    }
    const at = attitude(this.smooth), full = 225 / strength, clip = v => Math.max(-1, Math.min(1, v));
    return [clip((at.roll - this.level.roll) / full), clip(wrap(at.lean - this.level.lean) / (full * .75))];
  }
}
