// Draws the world with Three.js. The shaders are copies of the ones in the Unity project.
const T = THREE;

/** Things on this layer show up in reflections: the ground, the caves, shots and stars. */
const SCENERY = 1, TILES = 5;
const VERTEX = `attribute vec4 col;varying vec4 c;varying vec3 w,n;
void main(){c=col;w=(modelMatrix*vec4(position,1.)).xyz;n=mat3(modelMatrix)*normal;gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);}`;
// The page has no sRGB frame buffer to write to, so colours are converted here.
const SCREEN = `vec4 toScreen(vec3 c,float a){c=clamp(c,0.,1.);return vec4(mix(c*12.92,1.055*pow(c,vec3(1./2.4))-.055,step(.0031308,c)),a);}`;
const SUN = `vec3 sunFrom(vec3 w){vec3 u=normalize(w),d=-cross(u,vec3(.36,.80,-.48));return normalize(mix(u+d*.25,normalize(u*.5+d),smoothstep(236.,252.,length(w))));}`;

const SUN_AXIS = new T.Vector3(.36, .80, -.48);

const uniforms = o => Object.fromEntries(Object.entries(o).map(([k, value]) => [k, { value }]));
const colour = () => new T.Vector3(1, 1, 1);

/** Painted metal, glass and rubber that reflect what is around them. A copy of Solid.shader. */
const HULL_VERTEX = `attribute vec4 col;attribute vec4 normal4;varying vec4 c;varying vec3 w,n,o,f;varying float open;varying mat3 turn;
void main(){c=col;o=position;f=normal4.xyz;open=normal4.w;w=(modelMatrix*vec4(position,1.)).xyz;mat3 m=mat3(modelMatrix);n=m*normal4.xyz;turn=mat3(normalize(m[0]),normalize(m[1]),normalize(m[2]));gl_Position=projectionMatrix*viewMatrix*vec4(w,1.);}`;
const HULL_FRAGMENT = SUN + SCREEN + `uniform vec3 A,B,M,sky,ground;uniform float fillFar,fillNear,tile,plates,grime,gloss,flake,reflections,shadows,blur;
uniform samplerCube around;uniform sampler2D hull,atlas;uniform mat4 from[${TILES}];uniform vec4 ball[${TILES}];
varying vec4 c;varying vec3 w,n,o,f;varying float open;varying mat3 turn;
vec3 Around(vec3 d,vec3 up,float r){if(reflections>.5)return pow(textureLod(around,d,r*blur).rgb,vec3(2.2))*7.;float e=.08+r*.7;return mix(ground,sky,smoothstep(-e,e,dot(d,up)))*3.;}
float lit(vec2 p,float z){return clamp((textureLod(atlas,p,0.).r-z)*400.+1.,0.,1.);}
float Shadow(vec3 N){if(shadows<.5)return 1.;for(int k=0;k<${TILES};k++){vec3 d=w-ball[k].xyz;if(dot(d,d)>=ball[k].w)continue;
vec3 a=(from[k]*vec4(w+N*sqrt(ball[k].w)*.012,1.)).xyz;vec2 z=vec2(textureSize(atlas,0)),p=a.xy*z-1.,b=floor(p),g=p-b;vec3 X=vec3(1.-g.x,1.,g.x),Y=vec3(1.-g.y,1.,g.y);float t=0.;
for(int y=0;y<3;y++)for(int x=0;x<3;x++)t+=X[x]*Y[y]*lit((b+vec2(x,y)+.5)/z,a.z);return t*.25;}return 1.;}
vec3 Film(vec3 x){return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.);}
void main(){vec3 s=sunFrom(w),up=normalize(w),e=cameraPosition-w;float away=length(e);e/=max(away,.001);
vec3 paint=mix(M,mix(A,B,c.g),c.a)*c.r;
if(c.b>.5){gl_FragColor=toScreen(Film(mix(paint,vec3(1.),.2)*1.5),1.);return;}
vec3 q=o/tile,dx=dFdx(q),dy=dFdy(q),k=abs(f),push=vec3(0.);vec4 h;
if(k.y>k.x&&k.y>k.z){h=textureGrad(hull,q.xz,dx.xz,dy.xz);push.xz=h.ba*2.-1.;}else if(k.x>k.z){h=textureGrad(hull,q.zy,dx.zy,dy.zy);push.zy=h.ba*2.-1.;}else{h=textureGrad(hull,q.xy,dx.xy,dy.xy);push.xy=h.ba*2.-1.;}
float dark=(1.-c.a)*step(c.r,.1),glass=dark*step(c.r,.04),rubber=dark-glass,metal=1.-max(c.a,dark),seam=h.g*plates*(1.-dark),clean=smoothstep(.25,.6,h.r);
vec3 body=paint/max(c.r,.1)*mix(1.,c.r,c.a)*mix(1.,.75*(.35+.65*c.r),metal);
body*=mix(vec3(1.),mix(vec3(.66,.63,.6),vec3(1.03),clean),grime);body*=1.-seam*.7;
body=mix(mix(body,vec3(.022,.024,.028),rubber),vec3(.006,.008,.012),glass);
float r=mix(.27,gloss,c.a)+(.5-h.r)*.5*grime+seam*.3;r=clamp(mix(mix(r,.6,rubber),.04,glass),.04,.95);
vec3 S=normalize(n),N=normalize(S-turn*push*(plates*(1.-dark)*.8)),H=normalize(s+e),R=reflect(-e,N);
float nv=max(dot(N,e),.03),nh=max(dot(N,H),0.),vh=max(dot(e,H),0.),nl=max(dot(N,s),0.);if(nl>0.)nl*=Shadow(S)*(.45+.55*open);
vec3 base=mix(mix(vec3(.05),body,flake*.6*(1.-dark)),body,metal);
float a=r*r,a2=a*a,d=nh*nh*(a2-1.)+1.,g=a*.5,spot=min(a2/(3.1416*d*d+1e-4)/(4.*(nl*(1.-g)+g)*(nv*(1.-g)+g)),9.);
vec3 edge=base+(max(vec3(1.-r),base)-base)*pow(1.-nv,5.),shine=base+(1.-base)*pow(1.-vh,5.);
float fill=mix(fillNear,fillFar,smoothstep(12.,80.,away));vec3 soft=(Around(N,up,1.)*.34+.02+fill*(.35+.65*nv))*open;
float t=max(dot(R,s),0.);vec3 seen=Around(R,up,r)+vec3(1.,.96,.9)*(pow(t,mix(900.,9.,sqrt(r)))*mix(9.,.5,r)*step(.001,nl)+pow(t,7.)*.35+pow(t,2.)*.05);
seen*=clamp(open*open+open*nv,0.,1.);
vec3 col=body*(1.-metal)*(nl*1.25+soft*1.05)*(1.-flake*.45*c.a)+shine*(spot*nl*2.6)+seen*edge*mix(1.,1.35,metal)+metal*body*soft*.8;
col+=pow(1.-nv,4.)*vec3(.5,.7,1.)*.28*(1.-glass*.6)*open;gl_FragColor=toScreen(Film(col*.92),1.);}`;

/** light: shared by all hulls, see Lighting. The numbers are the ones in Look.cs. */
function hull(names, light, [fillFar, fillNear, tile, plates, grime, gloss, flake]) {
  const m = new T.ShaderMaterial({ side: T.BackSide, vertexShader: HULL_VERTEX, fragmentShader: HULL_FRAGMENT,
    uniforms: { ...uniforms({ A: colour(), B: colour(), M: colour(), fillFar, fillNear, tile, plates, grime, gloss, flake }), ...light } });
  m.paint = { A: names[0], B: names[1], M: 'Metal' };
  return m;
}
function solid(names, fill, shine = .22) {
  const m = new T.ShaderMaterial({ side: T.BackSide, vertexShader: VERTEX, uniforms: uniforms({ A: colour(), B: colour(), M: colour(), F: fill, H: shine }),
    fragmentShader: SUN + SCREEN + `uniform vec3 A,B,M;uniform float F,H;varying vec4 c;varying vec3 w,n;
void main(){vec3 N=normalize(n),s=sunFrom(w),e=normalize(cameraPosition-w);vec3 p=mix(M,mix(A,B,c.g),c.a)*c.r;
float l=.16+.84*clamp(dot(N,s),0.,1.);l=max(l,F*(.3+.7*clamp(dot(N,e),0.,1.)));float h=pow(clamp(dot(N,normalize(s+e)),0.,1.),36.)*H;
gl_FragColor=toScreen(mix(p*l+h,p,c.b),1.);}` });
  m.paint = { A: names[0], B: names[1], M: 'Metal' };
  return m;
}
/** The same shape pushed outwards and turned inside out, so only its rim shows. */
function outline(name, size) {
  const m = new T.ShaderMaterial({ side: T.FrontSide, polygonOffset: true, polygonOffsetFactor: 2, polygonOffsetUnits: 2, uniforms: { E: { value: colour() }, px: size.px, res: size.res, near: size.near },
    vertexShader: `attribute vec3 rim;uniform float px,near;uniform vec2 res;
void main(){gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);vec3 r=mat3(modelMatrix)*rim;vec2 q=(projectionMatrix*vec4(mat3(viewMatrix)*r,0.)).xy*res;
q/=max(length(q),.0001);float p=px*smoothstep(near,near*3.+.01,gl_Position.w);gl_Position.xy+=q*(p*2./res)*gl_Position.w;if(dot(rim,rim)<.01)gl_Position=vec4(0.,0.,0.,1.);}`,
    fragmentShader: SCREEN + `uniform vec3 E;void main(){gl_FragColor=toScreen(E,1.);}` });
  m.paint = { E: name };
  return m;
}
function glow(name, alpha, options = {}) {
  const { additive, rim, ...rest } = options;
  const m = new T.ShaderMaterial({ side: T.DoubleSide, transparent: true, depthWrite: false, blending: additive ? T.AdditiveBlending : T.NormalBlending, vertexShader: VERTEX,
    uniforms: uniforms({ C: colour(), a: alpha, R: rim ? 1 : 0 }),
    fragmentShader: SCREEN + `uniform vec3 C;uniform float a,R;varying vec4 c;varying vec3 w,n;
void main(){float k=1.;if(R>0.)k=pow(1.-abs(dot(normalize(n),normalize(cameraPosition-w))),2.5);gl_FragColor=vec4(c.rgb*toScreen(C,1.).rgb,c.a*a*k);}`, ...rest });
  m.paint = name ? { C: name } : {};
  return m;
}
function moon(texture) {
  const m = new T.ShaderMaterial({ side: T.BackSide, vertexShader: VERTEX, uniforms: uniforms({ t: texture, A: colour(), B: colour(), K: colour(), Q: colour(), Y: colour() }),
    fragmentShader: SUN + SCREEN + `uniform sampler2D t;uniform vec3 A,B,K,Q,Y;varying vec4 c;varying vec3 w,n;
vec4 rock(vec3 p,vec3 k){vec3 x=texture2D(t,p.yz).rgb,y=texture2D(t,p.xz).rgb,z=texture2D(t,p.xy).rgb;vec3 u=k.x*vec3(0.,x.rg*2.-1.)+k.z*vec3(z.rg*2.-1.,0.);u.xz+=k.y*(y.rg*2.-1.);return vec4(-u,dot(k,vec3(x.b,y.b,z.b)));}
void main(){vec3 N=normalize(n);vec3 k=pow(abs(N),vec3(4.));k/=k.x+k.y+k.z;vec4 b=rock(w/118.,k),f=rock(w/27.+.37,k);N=normalize(N+b.xyz*1.5+f.xyz*1.1);
float l=clamp(dot(N,sunFrom(w))*1.3-.05,0.,1.),q=clamp(mix(.5,1.,c.r)*(b.w+.38)*(.62+.62*f.w),0.,1.);vec3 o=mix(B,A,l)*q;
vec3 e=cameraPosition-w;float d=length(e),h=clamp(dot(N,e/d)*1.15+.1,0.,1.)*exp(-d/85.);
vec3 lit=mix(B,mix(Q,Y,(1.-c.a)*c.g),clamp(.06+h*.6+c.g*(.6+.4*l),0.,1.))*q;
o=mix(max(o,Q*q*c.g*.9),lit,c.b);o=mix(o,K,clamp(d/620.,0.,1.)*.6);gl_FragColor=toScreen(o,1.);}` });
  m.paint = { A: 'Ground', B: 'GroundShade', K: 'Space', Q: 'Rock', Y: 'BandRock' };
  return m;
}

/** Sends only the first part of a buffer to the graphics chip. */
function send(buffer, count) {
  if (!count) return;
  buffer.clearUpdateRanges(); buffer.addUpdateRange(0, count); buffer.needsUpdate = true;
}

/** A flat shape that is redrawn every frame from the numbers the game hands over. */
class Sheet {
  constructor(material, order, parent, corners = 9000) {
    this.data = new T.InterleavedBuffer(new Float32Array(corners * 7), 7).setUsage(T.DynamicDrawUsage);
    this.index = new T.BufferAttribute(new Uint16Array(corners * 4), 1).setUsage(T.DynamicDrawUsage);
    const g = new T.BufferGeometry();
    g.setAttribute('position', new T.InterleavedBufferAttribute(this.data, 3, 0));
    g.setAttribute('col', new T.InterleavedBufferAttribute(this.data, 4, 3));
    g.setIndex(this.index);
    this.mesh = new T.Mesh(g, material);
    this.mesh.frustumCulled = false; this.mesh.renderOrder = order;
    parent.add(this.mesh);
  }
  set(size, verts, tris) {
    const v = Math.floor(size / 100000), t = size % 100000 * 3;
    if (v * 7 > this.data.array.length || t > this.index.array.length) return;
    this.data.array.set(verts.subarray(0, v * 7)); send(this.data, v * 7);
    this.index.array.set(tris.subarray(0, t)); send(this.index, t);
    this.mesh.geometry.setDrawRange(0, t);
  }
}

export class World {
  constructor(canvas, info, data) {
    this.renderer = new T.WebGLRenderer({ canvas, antialias: true, stencil: true, powerPreference: 'high-performance' });
    this.renderer.outputColorSpace = T.LinearSRGBColorSpace;
    this.ratio = Math.min(devicePixelRatio || 1, 2);
    this.scene = new T.Scene();
    this.scene.matrixWorldAutoUpdate = true;
    this.size = { px: { value: 2 }, res: { value: new T.Vector2(1, 1) }, near: { value: 14 } };
    this.outlineSize = 2;
    this.frames = info.frames;
    const tile = at => Object.assign(new T.DataTexture(new Uint8Array(data, at, 512 * 512 * 4), 512, 512), { wrapS: T.RepeatWrapping, wrapT: T.RepeatWrapping, generateMipmaps: true, minFilter: T.LinearMipmapLinearFilter, magFilter: T.LinearFilter, anisotropy: 4, needsUpdate: true });
    this.light = new Lighting(this.renderer, this.scene, tile(info.hull));

    const plain = (a, b, look) => hull([a, b], this.light.uniforms, look), rimmed = (a, b, e, look) => [plain(a, b, look), outline(e, this.size)];
    const inside = m => { m.stencilWrite = true; m.stencilRef = 1; m.stencilZPass = T.ReplaceStencilOp; return m; };
    const M = this.mats = {
      ground: [moon(tile(info.rock))], base: rimmed('Pad', 'PadLight', 'PadLight', [.35, .05, 11, .35, .4, .34, .45]), bands: [solid(['Band', 'Band'], 1)],
      human: rimmed('Human', 'HumanAccent', 'HumanEdge', [.75, .2, 1.6, 0, .3, .14, 0]), lander: rimmed('Lander', 'LanderAccent', 'LanderEdge', [.6, .1, 5, .4, .8, .2, 1]), mutant: rimmed('Mutant', 'MutantAccent', 'MutantEdge', [.65, .1, 4.4, .4, .8, .2, 1]),
      eshot: rimmed('EnemyShot', 'EnemyShot', 'EnemyShotEdge', [.9, .9, 4, 0, 0, .3, 0]), hand: rimmed('Hook', 'HookAccent', 'HookEdge', [.7, .2, 2.4, 0, .4, .2, .6]),
      laser: [glow('Laser', 1, { additive: true })], rope: [glow('Hook', 1)], shadow: [glow(null, .55, { polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -2 })],
      blast: [glow('Bomb', .9, { additive: true, rim: true })], stars: [glow('Text', .8, { additive: true })], text: [glow('Text', 1)],
      cockpit: [inside(plain('Cockpit', 'CockpitAccent', [.22, .22, 1.3, .3, .35, .32, .6]))], cap: [inside(plain('Warning', 'Warning', [.25, .25, .6, 0, .3, .12, 0]))],
      paint: [glow(null, 1)], hud: [glow(null, 1, { depthTest: false, stencilWrite: true, stencilRef: 1, stencilFunc: T.NotEqualStencilFunc })]
    };
    M.shadow[0].uniforms.C.value.set(0, 0, 0);

    const shapes = {};
    for (const s of info.meshes) (shapes[s.name] ||= []).push(this.geometry(s, data));
    this.deep = new T.Group();
    this.scene.add(this.deep);
    const scenery = o => { for (const m of o.children) m.layers.enable(SCENERY); return o; };
    for (const g of shapes.ground) scenery(this.thing(g, M.ground, this.scene));
    for (const g of shapes.wall) scenery(this.thing(g, M.ground, this.deep));
    scenery(this.thing(shapes.lights[0], M.base, this.scene));
    scenery(this.thing(shapes.bands[0], M.bands, this.deep));
    this.bases = [];
    for (const p of info.places) {
      const o = scenery(this.thing(shapes[p.mesh][0], M.base, this.deep)), f = new T.Vector3(...p.f), u = new T.Vector3(...p.u), x = new T.Vector3().crossVectors(f, u).normalize();
      o.matrix.makeBasis(x, new T.Vector3().crossVectors(x, f).normalize(), f.normalize().negate()).setPosition(...p.p);
      o.matrixWorldNeedsUpdate = true;
      this.bases.push({ shape: shapes[p.mesh][0], matrix: o.matrix, reach: p.mesh === 'pad' ? 21 : 12 });
    }

    // Must match the numbers in Bridge.cs.
    this.kinds = [];
    for (let i = 0; i < info.frames; i++) this.kinds.push([shapes['walk' + i][0], M.human, shapes[`walk${i}Far`][0]]);
    for (let i = 0; i < info.frames; i++) this.kinds.push([shapes['flail' + i][0], M.human, shapes[`flail${i}Far`][0]]);
    for (const [name, m] of [['lander', M.lander], ['mutant', M.mutant], ['laser', M.laser], ['eshot', M.eshot], ['shadow', M.shadow], ['handOpen', M.hand], ['handClosed', M.hand], ['rope', M.rope], ['ball', M.blast], ['cap', M.cap], ['lever', M.cockpit]])
      this.kinds.push([shapes[name][0], m, shapes[name + 'Far']?.[0]]);
    // How far a shadow of each kind can reach, for the kinds that have one, and which show up in reflections.
    const n = info.frames * 2;
    this.reach = this.kinds.map((k, i) => i < n ? 3.9 : { [n]: 5.3, [n + 1]: 5.3, [n + 5]: 3, [n + 6]: 3, [n + 9]: .1, [n + 10]: .1 }[i]);
    this.shiny = new Set([n + 2, n + 3, n + 8]);
    this.pools = this.kinds.map(() => []);

    this.ship = new T.Group(); this.ship.matrixAutoUpdate = false;
    this.scene.add(this.ship);
    this.cockpit = shapes.cockpit[0];
    this.thing(this.cockpit, M.cockpit, this.ship);
    this.stars = scenery(this.thing(shapes.stars[0], M.stars, this.scene));
    this.console = new Sheet(M.paint[0], 10, this.ship, 14000);
    this.screens = new Sheet(M.paint[0], 11, this.ship);
    this.hud = new Sheet(M.hud[0], 20, this.ship);
    const label = (y, z, scale, tilt, corners = 3000) => {
      const s = new Sheet(M.text[0], 30, this.ship, corners);
      s.mesh.position.set(0, y, -z); s.mesh.scale.setScalar(scale); s.mesh.rotation.x = tilt * Math.PI / 180;
      s.words = '';
      return s;
    };
    this.labels = { score: label(.405, 1, .045, 20), points: label(.325, 1, .032, 20), big: label(.32, 2.6, .13, 0), small: label(-.05, 2.6, .06, 0) };
    this.camera = new T.PerspectiveCamera(72, 1, .05, 1500);
    this.camera.rotation.x = -6.5 * Math.PI / 180;
    this.ship.add(this.camera);
    this.sparks = new Sparks(this.scene, this.size);
    this.fitHeadset(shapes);
    this.resize();
  }

  geometry(s, data) {
    const g = new T.BufferGeometry();
    let at = s.at;
    const attribute = (name, Type, n, unit) => { g.setAttribute(name, new T.BufferAttribute(new Type(data, at, s.verts * n), n, unit)); at += s.verts * n * Type.BYTES_PER_ELEMENT; };
    attribute('position', Float32Array, 3, false);
    attribute('normal4', Int8Array, 4, true); // the fourth number is how open it is to the sky
    g.setAttribute('normal', g.attributes.normal4);
    if (s.rim) attribute('rim', Int8Array, 4, true);
    at = s.col; // people share these two between the steps of their walk
    attribute('col', Uint8Array, 4, true);
    g.setIndex(new T.BufferAttribute(new (s.wide ? Uint32Array : Uint16Array)(data, s.tri, s.tris), 1));
    g.computeBoundingSphere();
    return g;
  }

  /** One object. The rim is a second mesh, left out for shapes that have none. */
  thing(shape, materials, parent, far) {
    const o = new T.Group();
    for (const [i, m] of materials.entries()) {
      if (i === 1 && !shape.attributes.rim) continue;
      const mesh = new T.Mesh(shape, m);
      mesh.matrixAutoUpdate = false;
      mesh.userData.shapes = [shape, far];
      o.add(mesh);
    }
    o.matrixAutoUpdate = false;
    parent.add(o);
    return o;
  }

  setColours(p, outlineSize) {
    const linear = v => { v /= 255; return v <= .04045 ? v / 12.92 : Math.pow((v + .055) / 1.055, 2.4); };
    for (const list of Object.values(this.mats)) for (const m of list)
      for (const [slot, name] of Object.entries(m.paint)) m.uniforms[slot].value.set(linear(p[name] >> 16), linear(p[name] >> 8 & 255), linear(p[name] & 255));
    this.space = new T.Color().setHex(p.Space, T.LinearSRGBColorSpace); this.setSpace();
    this.colours = p;
    this.outlineSize = outlineSize;
    this.size.near.value = outlineSize >= 4 ? 0 : 14;
    for (const [slot, name] of [['sky', 'Space'], ['ground', 'GroundShade']]) this.light.uniforms[slot].value.set(linear(p[name] >> 16), linear(p[name] >> 8 & 255), linear(p[name] & 255));
    this.resize();
  }

  // ---------------------------------------------------------------- with a headset on

  /** What only shows in a headset: your hands, and a small ball round your head that darkens the edges. */
  fitHeadset(shapes) {
    this.tracking = new T.Group(); this.tracking.matrixAutoUpdate = false; // turns the room into the cockpit
    this.ship.add(this.tracking);
    this.pilot = new T.PerspectiveCamera(90, 1, .05, 1500);
    this.tracking.add(this.pilot);
    this.gloves = { left: this.thing(shapes.handOpen[0], this.mats.hand, this.tracking), right: this.thing(shapes.handClosed[0], this.mats.hand, this.tracking) };
    this.gloves.left.size = new T.Vector3(.0405, .0405, .0405); this.gloves.right.size = new T.Vector3(-.04, .04, .04); // the hand is modelled as a left one
    this.comfort = new T.Mesh(new T.IcosahedronGeometry(.12, 4), new T.ShaderMaterial({ side: T.DoubleSide, transparent: true, depthWrite: false, depthTest: false, uniforms: uniforms({ ring: 0, fade: 0 }),
      vertexShader: 'varying vec3 p;void main(){p=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
      fragmentShader: 'uniform float ring,fade;varying vec3 p;void main(){float inner=mix(.35,.86,ring);gl_FragColor=vec4(0.,0.,0.,clamp(max(ring*(1.-smoothstep(inner-.18,inner+.06,-normalize(p).z)),fade),0.,1.));}' }));
    this.comfort.renderOrder = 100; this.comfort.frustumCulled = false; this.comfort.visible = false;
    this.tracking.add(this.comfort);
    // The menu is nearer than the dashboard and covers it, on a dark card.
    const over = name => Object.assign(glow(name, 1, { depthTest: false }), { paint: name ? { C: name } : {} });
    const menu = this.labels.menu = new Sheet(over('Text'), 91, this.ship, 14000);
    this.mats.menu = [menu.mesh.material];
    menu.mesh.position.set(0, .03, -.95); menu.mesh.scale.setScalar(.034); menu.mesh.visible = false; menu.words = '';
    this.card = new T.Mesh(new T.PlaneGeometry(1, 1), new T.MeshBasicMaterial({ color: 0x02030a, transparent: true, opacity: .86, depthTest: false, depthWrite: false }));
    this.card.renderOrder = 90; this.card.visible = false; this.ship.add(this.card);
    this.tracking.visible = false; this.headset = null; this.onlyEye = -1;
  }

  enterHeadset(width, height) { this.headset = { width, height }; this.tracking.visible = true; this.resize(); }
  leaveHeadset() { this.headset = null; this.tracking.visible = false; this.hud.mesh.position.set(0, 0, 0); this.setSpace(); this.resize(); }

  /** Head and eye, once per picture. The aiming marks are drawn round the eye. */
  wear(at, turn, eye) { this.comfort.position.copy(at); this.comfort.quaternion.copy(turn); this.hud.mesh.position.copy(eye); }

  glove(side, at, turn) {
    const g = this.gloves[side];
    g.visible = !!at;
    if (at) { g.matrix.compose(at, turn, g.size); g.matrixWorldNeedsUpdate = true; }
  }

  /** Puts the dark card behind the words of the menu. */
  fitCard(words) {
    this.card.visible = !!words;
    if (!words) return;
    const { data, mesh } = this.labels.menu, a = data.array, n = data.updateRanges[0].count, k = mesh.scale.x, lo = [9e9, 9e9], hi = [-9e9, -9e9];
    for (let i = 0; i < n; i += 7) for (let c = 0; c < 2; c++) { lo[c] = Math.min(lo[c], a[i + c]); hi[c] = Math.max(hi[c], a[i + c]); }
    this.card.scale.set((hi[0] - lo[0]) * k + .09, (hi[1] - lo[1]) * k + .08, 1);
    this.card.position.set((hi[0] + lo[0]) / 2 * k, mesh.position.y + (hi[1] + lo[1]) / 2 * k, mesh.position.z);
  }

  shadeEdges(ring, fade) {
    const u = this.comfort.material.uniforms;
    u.ring.value = ring; u.fade.value = fade;
    this.comfort.visible = ring > .01 || fade > .01;
  }

  /** The colour of the sky. The display that is not in use stays black. */
  setSpace() { this.renderer.setClearColor(this.headset && this.onlyEye >= 0 ? 0x000000 : this.space, 1); }

  resize() {
    if (this.headset) { // the headset decides how many dots there are
      this.size.res.value.set(this.headset.width, this.headset.height);
      this.size.px.value = .4 + .7 * this.outlineSize;
      return;
    }
    const w = innerWidth, h = innerHeight, aspect = w / h;
    this.renderer.setPixelRatio(this.ratio);
    this.renderer.setSize(w, h, false);
    // Narrow screens look further up and down, so the dashboard and side arrows still fit across.
    this.halfHeight = Math.max(Math.tan(36 * Math.PI / 180), .9 / aspect);
    this.halfWidth = this.halfHeight * aspect;
    this.camera.fov = Math.atan(this.halfHeight) * 360 / Math.PI;
    this.camera.aspect = aspect;
    this.camera.updateProjectionMatrix();
    this.size.res.value.set(w * this.ratio, h * this.ratio);
    this.size.px.value = (.4 + .55 * this.outlineSize) * this.ratio;
  }

  /** Places everything from the game's numbers: see Report and Thing in Bridge.cs. */
  place(state, things) {
    const s = state;
    this.ship.matrix.set(s[3], s[6], -s[9], s[0], s[4], s[7], -s[10], s[1], s[5], s[8], -s[11], s[2], 0, 0, 0, 1);
    this.ship.matrixWorldNeedsUpdate = true;
    this.stars.matrix.makeTranslation(s[0], s[1], s[2]); this.stars.matrixWorldNeedsUpdate = true;
    this.deep.visible = s[25] > 0;
    this.mats.blast[0].uniforms.a.value = .9 * s[26];
    const casters = this.casters = [{ shape: this.cockpit, matrix: this.ship.matrix, reach: .1 }];
    if (this.deep.visible) casters.push(...this.bases);
    if (this.headset) for (const g of Object.values(this.gloves)) if (g.visible) casters.push({ shape: g.children[0].geometry, matrix: new T.Matrix4().multiplyMatrices(this.ship.matrix, this.tracking.matrix).multiply(g.matrix), reach: .1 });
    const used = new Array(this.kinds.length).fill(0);
    for (let i = 0; i < s[12]; i++) {
      const o = i * 14, kind = things[o], pool = this.pools[kind], n = used[kind]++;
      const t = pool[n] ||= this.thing(this.kinds[kind][0], this.kinds[kind][1], this.scene, this.kinds[kind][2]), v = things;
      if (this.shiny.has(kind)) for (const m of t.children) m.layers.enable(SCENERY);
      t.visible = true;
      t.matrix.set(v[o + 2], v[o + 5], v[o + 8], v[o + 11], v[o + 3], v[o + 6], v[o + 9], v[o + 12], v[o + 4], v[o + 7], v[o + 10], v[o + 13], 0, 0, 0, 1);
      t.matrixWorldNeedsUpdate = true;
      const reach = this.reach[kind], far = this.kinds[kind][2] && Math.hypot(v[o + 11] - s[0], v[o + 12] - s[1], v[o + 13] - s[2]) > (reach < 5 ? 34 : 65);
      for (const m of t.children) m.geometry = m.userData.shapes[far ? 1 : 0];
      if (reach) casters.push({ shape: t.children[0].geometry, matrix: t.matrix, reach });
    }
    this.pools.forEach((pool, k) => { for (let i = used[k]; i < pool.length; i++) pool[i].visible = false; });
  }

  render() {
    this.at ||= new T.Vector3();
    this.light.draw(this.at.setFromMatrixPosition(this.ship.matrix), this.casters);
    if (!this.headset) { this.renderer.render(this.scene, this.camera); return; }
    const xr = this.renderer.xr, eyes = xr.getCamera().cameras;
    this.setSpace();
    this.scene.updateMatrixWorld(); xr.updateCamera(this.pilot);
    // The other eye is not drawn at all, which saves half the work. Three.js puts it back before the next picture.
    if (this.onlyEye >= 0 && eyes.length > 1) eyes.splice(0, eyes.length, eyes[this.onlyEye]);
    this.renderer.render(this.scene, this.pilot);
  }
}

/** Draws the surroundings, for reflections, and how far things are from the sun, for shadows. See Lighting.cs. */
class Lighting {
  constructor(renderer, scene, hullTile) {
    const phone = Math.min(screen.width, screen.height) < 600 || /OculusBrowser/.test(navigator.userAgent), cube = phone ? 64 : 128, wide = phone ? 1024 : 2048;
    Object.assign(this, { renderer, scene, wide, high: wide / 2, reflections: true, shadows: true, face: 0, drawing: 0, filled: false, wait: phone ? 2 : 1, count: 0 });
    this.cubes = [0, 1].map(() => {
      const t = new T.WebGLCubeRenderTarget(cube, { generateMipmaps: true, minFilter: T.LinearMipmapLinearFilter });
      const c = new T.CubeCamera(.5, 1500, t);
      c.coordinateSystem = renderer.coordinateSystem; c.updateCoordinateSystem();
      for (const eye of c.children) eye.layers.set(SCENERY);
      return c;
    });
    this.atlas = new T.WebGLRenderTarget(this.wide, this.high, { type: T.HalfFloatType, minFilter: T.NearestFilter, magFilter: T.NearestFilter, generateMipmaps: false });
    this.uniforms = uniforms({ around: this.cubes[1].renderTarget.texture, atlas: this.atlas.texture, hull: hullTile, sky: colour(), ground: colour(), reflections: 0, shadows: 0, blur: Math.log2(cube) - 1,
      from: Array.from({ length: TILES }, () => new T.Matrix4()), ball: Array.from({ length: TILES }, () => new T.Vector4()) });
    // Some browsers cannot draw into numbers this fine. They go without shadows.
    this.able = renderer.extensions.has('EXT_color_buffer_float') || renderer.extensions.has('EXT_color_buffer_half_float');
    this.sun = new T.OrthographicCamera();
    this.stage = new T.Scene();
    this.stage.matrixWorldAutoUpdate = false;
    this.actors = [];
    this.depth = new T.ShaderMaterial({ side: T.DoubleSide, vertexShader: 'void main(){gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}', fragmentShader: 'void main(){gl_FragColor=vec4(gl_FragCoord.z);}' });
    this.back = new T.Color();
  }

  draw(at, casters) {
    const u = this.uniforms, R = this.renderer, to = R.getRenderTarget(), worn = R.xr.enabled;
    R.xr.enabled = false; // or these pictures would be drawn for the headset
    if (this.reflections) this.capture(at); else this.filled = false;
    u.reflections.value = this.reflections && this.filled ? 1 : 0;
    u.shadows.value = this.shadows && this.able ? 1 : 0;
    if (this.shadows && this.able) this.shade(at, casters);
    R.xr.enabled = worn; R.setRenderTarget(to);
  }

  /** One side of the cube at a time. The finished cube is shown while the other one is being drawn. */
  capture(at) {
    if (this.filled && ++this.count % this.wait) return;
    const c = this.cubes[this.drawing], texture = c.renderTarget.texture;
    c.position.copy(at); c.updateMatrixWorld(true);
    for (const last = this.filled ? this.face : 5; this.face <= last; this.face++) {
      texture.generateMipmaps = this.face === 5;
      this.renderer.setRenderTarget(c.renderTarget, this.face);
      this.renderer.render(this.scene, c.children[this.face]);
    }
    if (this.face < 6) return;
    this.uniforms.around.value = texture;
    this.drawing = 1 - this.drawing; this.face = 0; this.filled = true;
  }

  shade(at, casters) {
    const cockpit = 1.75, spots = [], R = this.renderer, u = this.uniforms;
    for (const c of casters) {
      c.at = new T.Vector3().setFromMatrixPosition(c.matrix);
      const away = c.at.distanceTo(at);
      if (away > cockpit && away - c.reach < 90) spots.push({ at: c.at, reach: c.reach, score: (away - c.reach) / Math.sqrt(c.reach) });
    }
    spots.sort((a, b) => a.score - b.score);
    spots.unshift({ at, reach: cockpit });
    R.getClearColor(this.back);
    R.setRenderTarget(this.atlas); R.setClearColor(0xffffff, 1);
    this.atlas.viewport.set(0, 0, this.wide, this.high); this.atlas.scissorTest = false;
    R.setRenderTarget(this.atlas); R.clear();
    R.autoClear = false;
    const up = new T.Vector3(), side = new T.Vector3(), sun = new T.Vector3();
    for (let i = 0; i < TILES; i++) {
      const s = spots[i];
      u.ball.value[i].set(0, 0, 0, 0);
      if (!s) continue;
      u.ball.value[i].set(s.at.x, s.at.y, s.at.z, s.reach * s.reach);
      up.copy(s.at).normalize(); side.crossVectors(SUN_AXIS, up);
      sun.copy(up).multiplyScalar(.5).add(side).normalize();
      sun.sub(side.multiplyScalar(.25).add(up)).multiplyScalar(T.MathUtils.smoothstep(s.at.length(), 236, 252)).add(side).normalize();
      const cam = this.sun, half = s.reach * 1.03, size = i ? this.high / 2 : this.high, x = i ? this.high + (i - 1) % 2 * size : 0, y = i ? (i - 1 >> 1) * size : 0;
      Object.assign(cam, { left: -half, right: half, top: half, bottom: -half, near: 0, far: s.reach * 2.2 });
      cam.position.copy(s.at).addScaledVector(sun, s.reach * 1.1);
      cam.up.set(1, 0, 0); if (Math.abs(sun.x) > .8) cam.up.set(0, 1, 0);
      cam.lookAt(s.at); cam.updateProjectionMatrix(); cam.updateMatrixWorld(true);
      u.from.value[i].set(size / this.wide / 2, 0, 0, (x + size / 2) / this.wide, 0, size / this.high / 2, 0, (y + size / 2) / this.high, 0, 0, .5, .5, 0, 0, 0, 1).multiply(cam.projectionMatrix).multiply(cam.matrixWorldInverse);
      let n = 0;
      for (const c of casters) {
        if (c.at.distanceTo(s.at) > s.reach + c.reach) continue;
        let m = this.actors[n];
        if (!m) { m = this.actors[n] = new T.Mesh(c.shape, this.depth); m.matrixAutoUpdate = m.matrixWorldAutoUpdate = m.frustumCulled = false; this.stage.add(m); }
        m.geometry = c.shape; m.matrixWorld.copy(c.matrix); m.visible = true; n++;
      }
      for (; n < this.actors.length; n++) this.actors[n].visible = false;
      this.atlas.viewport.set(x, y, size, size);
      R.setRenderTarget(this.atlas);
      R.render(this.stage, cam);
    }
    R.autoClear = true;
    R.setClearColor(this.back, 1);
  }
}

class Sparks {
  constructor(scene, size) {
    const n = this.max = 1200;
    this.at = new Float32Array(n * 3); this.speed = new Float32Array(n * 3); this.life = new Float32Array(n); this.span = new Float32Array(n);
    this.colour = new Float32Array(n * 4); this.wide = new Float32Array(n); this.next = 0;
    const g = new T.BufferGeometry();
    g.setAttribute('position', new T.BufferAttribute(this.at, 3).setUsage(T.DynamicDrawUsage));
    g.setAttribute('col', new T.BufferAttribute(this.colour, 4).setUsage(T.DynamicDrawUsage));
    g.setAttribute('wide', new T.BufferAttribute(this.wide, 1).setUsage(T.DynamicDrawUsage));
    this.points = new T.Points(g, new T.ShaderMaterial({ transparent: true, depthWrite: false, blending: T.AdditiveBlending, uniforms: { res: size.res },
      vertexShader: `attribute vec4 col;attribute float wide;uniform vec2 res;varying vec4 c;void main(){c=col;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);gl_PointSize=col.a>0.?clamp(wide*projectionMatrix[1][1]*res.y*.5/gl_Position.w,1.,90.):0.;}`,
      fragmentShader: `varying vec4 c;void main(){float r=length(gl_PointCoord-.5)*2.;gl_FragColor=vec4(c.rgb,c.a*clamp(1.2-r*r*1.2,0.,1.));}` }));
    this.points.frustumCulled = false; this.points.renderOrder = 5; this.points.visible = false;
    scene.add(this.points);
  }
  add(x, y, z, vx, vy, vz, hex, wide, span) {
    const i = this.next = (this.next + 1) % this.max;
    this.at.set([x, y, z], i * 3); this.speed.set([vx, vy, vz], i * 3);
    this.colour.set([(hex >> 16) / 255, (hex >> 8 & 255) / 255, (hex & 255) / 255, 1], i * 4);
    this.wide[i] = wide; this.life[i] = this.span[i] = span;
  }
  static way() { const z = Math.random() * 2 - 1, a = Math.random() * 6.2832, r = Math.sqrt(1 - z * z); return [r * Math.cos(a), r * Math.sin(a), z]; }
  burst([x, y, z], hex, count, speed, size) {
    for (let i = 0; i < count; i++) {
      const d = Sparks.way(), v = speed * (.3 + .7 * Math.random());
      this.add(x, y, z, d[0] * v, d[1] * v, d[2] * v, i % 3 ? hex : 0xffffff, size * (.5 + .7 * Math.random()), .5 + .8 * Math.random());
    }
  }
  /** Sparks that rush inwards: something is arriving. */
  gather([x, y, z], hex) {
    for (let i = 0; i < 40; i++) { const d = Sparks.way(); this.add(x + d[0] * 26, y + d[1] * 26, z + d[2] * 26, d[0] * -37, d[1] * -37, d[2] * -37, hex, 1.6, .7); }
  }
  step(dt) {
    const drag = Math.exp(-1.1 * dt);
    let any = false;
    for (let i = 0; i < this.max; i++) {
      if (this.life[i] <= 0) continue;
      any = true;
      this.life[i] -= dt;
      const left = Math.max(0, this.life[i] / this.span[i]);
      this.colour[i * 4 + 3] = left;
      for (let k = i * 3; k < i * 3 + 3; k++) { this.at[k] += this.speed[k] * dt; this.speed[k] *= drag; }
    }
    this.points.visible = any;
    if (any) for (const a of Object.values(this.points.geometry.attributes)) a.needsUpdate = true;
  }
}
