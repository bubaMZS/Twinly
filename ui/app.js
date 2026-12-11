// Music volume follows how loud it sounds, not a straight line: the slider spans 40 dB, so the low end stays usable
// even with headphone "loudness" boost on, while the top end still reaches full volume.
const musicGain = (v) => v <= 0 ? 0 : Math.pow(10, (-40 * (1 - Math.min(100, v) / 100)) / 20);
const { html, Component, render } = htmPreact;

class App extends Component {
  constructor(p) {
    super(p);
    this.state = { page:'home', navOpen:false, power:'off', holding:false, burst:false, secs:0, rec:false, recSecs:0, recs:[], flash:false, toast:'', toastKey:0, santaTalk:false,
      res:'1080p', fps:60, rx:{ full:true, audio:true, lowlat:true, overlay:true }, dev:{ pin:false, notify:true }, name:'Twinly-PC', lang:'en', recAuto:false, pinCode:'', srv:{ found:true, supports:{ pin:true, mp4:false }, gpu:'', version:'' }, files:[], diagRes:[],
      theme: p.initTheme ?? 'dark', accent:'arancio', xmas: p.initXmas ?? true, snow:true, anim:true, plx:50,
      sys:{ sound:true, santaVoice:true, boot:false, tray:true }, vol:60, diagStep:-1, mPlay:false, track:0, mVol:60, mPos:0, mDur:0 };
    this.el = {}; this.mx = 0; this.my = 0; this.cx = 0; this.cy = 0; this.t = 0; this.last = 0;
    const reg = (k) => (node) => { this.el[k] = node; };
    this.R = { cv: reg('cv'), card: reg('card'), phone: reg('phone'), side: reg('side'), stats: reg('stats'), orn1: reg('orn1'), orn2: reg('orn2'), fill: reg('fill'), santa: reg('santa'), sl: reg('sl'), m0: reg('m0'), m1: reg('m1'), m2: reg('m2'), disc: reg('disc'), eq0: reg('eq0'), eq1: reg('eq1'), eq2: reg('eq2'), eq3: reg('eq3') };
    this.tracks = [{ title:'Jazz Christmas Theme', artist:'mickeyscat' }, { title:'Christmas Music', artist:'tatamusic' }, { title:'Christmas', artist:'Tunetank' }];
    this.disc = 0;
    const r = (a, b) => a + Math.random() * (b - a);
    this.flakes = Array.from({ length: 110 }, () => ({ x: r(0, window.SW || 1280), y: r(0, window.SH || 800), r: r(0.8, 2.8), v: r(0.35, 1.3), f: r(0.4, 1.4), ph: r(0, 6.28), z: r(0.3, 1.2), a: r(0.45, 0.95) }));
    this.big = Array.from({ length: 10 }, () => ({ x: r(0, window.SW || 1280), y: r(0, window.SH || 800), r: r(7, 16), v: r(0.5, 1.1), ph: r(0, 6.28), rot: r(0, 6.28), rs: r(-0.6, 0.6), a: r(0.18, 0.4) }));
    const cols = ['#FF4D4D','#FFC94D','#3DDC84','#6FD3FF'];
    this.bulbs = [];
    for (let x = 18, i = 0; x < 1270; x += 30, i++) {
      const seg = x < 640 ? x / 640 : (x - 640) / 640;
      this.bulbs.push({ x: x - 4, y: Math.round(6 + 80 * seg * (1 - seg)), c: cols[i % 4], d: (1.4 + (i % 5) * 0.25).toFixed(2), delay: ((i * 0.17) % 1.6).toFixed(2) });
    }
    this.timers = [];
  }
  tr(k, x, y) { return makeT(this.state.lang)(k, x, y); }
  api(path, body) {
    const o = body === undefined ? {} : { method:'POST', headers:{ 'Content-Type':'application/json', 'X-Twinly':'1' }, body: JSON.stringify(body) };
    return fetch('/api/' + path, o).then((r) => r.json()).catch(() => ({ ok:false, error:this.tr('Twinly non risponde') }));
  }
  persisted() { const s = this.state; return { lang:s.lang, name:s.name, res:s.res, fps:s.fps, rx:s.rx, dev:s.dev, pinCode:s.pinCode, recAuto:s.recAuto, theme:s.theme, accent:s.accent, xmas:s.xmas, snow:s.snow, anim:s.anim, plx:s.plx, sys:s.sys, vol:s.vol, mVol:s.mVol, navOpen:s.navOpen }; }
  componentDidUpdate() {
    if (!this.loaded) return;
    const j = JSON.stringify(this.persisted());
    if (j !== this.savedJ) { this.savedJ = j; clearTimeout(this.saveT); this.saveT = setTimeout(() => this.api('config', this.persisted()), 450); }
  }
  poll() {
    this.api('state').then((r) => {
      if (!r || r.ok === false) return;
      const s = this.state, P = r.power, was = s.power;
      const upd = { srv: r.srv || s.srv, files: r.files || s.files };
      if (r.srv && r.srv.update && !this.updShown) { this.updShown = true; this.say(this.tr('Aggiornamento disponibile: {x}', r.srv.update)); }
      if (r.srv && r.srv.updateError && r.srv.updateError !== this.updErr) { this.updErr = r.srv.updateError; this.say(this.tr(r.srv.updateError)); }
      if (r.srv && !r.srv.updateError) this.updErr = '';
      if (r.srv && s.srv && s.srv.saving && !r.srv.saving && !r.srv.recError) this.say(this.tr('Registrazione salvata in Video › Twinly'));
      if (r.srv && r.srv.recError && r.srv.recError !== this.recErr) { this.recErr = r.srv.recError; this.say(this.tr(r.srv.recError)); }
      if (was === 'starting' && P === 'off' && Date.now() - (this.startAt || 0) < 4000) { this.setState(upd); return; }
      if (P !== was) {
        upd.power = P;
        if (P === 'live') { upd.secs = 0; this.sfx('on'); this.say(this.tr('iPhone connesso')); }
        else if (was === 'live' && P === 'listening') this.say(this.tr('iPhone disconnesso'));
        else if (P === 'listening' && was === 'starting') this.say(this.tr('Ricevitore attivo: scegli {x} sull\'iPhone', s.name));
        else if (P === 'off' && was !== 'off') { this.sfx('stop'); this.say(r.error ? this.tr('UxPlay si è fermato: {x}', this.tr(r.error)) : this.tr('Ricevitore spento')); }
      }
      this.setState(upd);
    });
  }
  componentDidMount() {
    window.addEventListener('stage', () => this.forceUpdate());
    this.api('config').then((c) => {
      if (c && c.ok !== false && c.config) { const k = c.config, s = this.state, pick = {}; Object.keys(this.persisted()).forEach((key) => { if (k[key] !== undefined && k[key] !== null) pick[key] = (s[key] && typeof s[key] === 'object' && !Array.isArray(s[key])) ? { ...s[key], ...k[key] } : k[key]; }); this.setState(pick); }
      setTimeout(() => { this.savedJ = JSON.stringify(this.persisted()); this.loaded = true; }, 0);
    });
    this.poll(); this.pollId = setInterval(() => this.poll(), 1000);
    const loop = (now) => { this.frame(now); this.raf = requestAnimationFrame(loop); };
    this.raf = requestAnimationFrame(loop);
    this.tickId = setInterval(() => {
      const s = this.state;
      if (s.power === 'live') this.setState({ secs: s.secs + 1 });
      const m = this.el['m' + s.track];
      if (m && s.mPlay) this.setState({ mPos: m.currentTime || 0, mDur: m.duration || 0 });
    }, 1000);
  }
  componentWillUnmount() { clearInterval(this.pollId); [0,1,2].forEach((i) => { const m = this.el['m' + i]; if (m) m.pause(); }); cancelAnimationFrame(this.raf); clearInterval(this.tickId); this.timers.forEach(clearTimeout); this.stopHoldTone(); }
  later(fn, ms) { this.timers.push(setTimeout(fn, ms)); }

  /* ---------- motion: runs every frame, even with the mouse still ---------- */
  frame(now) {
    const s = this.state, dt = this.last ? Math.min(0.05, (now - this.last) / 1000) : 0.016; this.last = now;
    if (s.anim) this.t += dt;
    const k = s.anim ? s.plx / 100 : 0;
    this.cx += (this.mx * k - this.cx) * 0.08; this.cy += (this.my * k - this.cy) * 0.08;
    const cx = this.cx, cy = this.cy, t = this.t, E = this.el;
    if (E.card) E.card.style.transform = 'translate(' + (cx * 10).toFixed(2) + 'px,' + (cy * 8).toFixed(2) + 'px)';
    if (E.side) E.side.style.transform = 'translate(' + (cx * 5).toFixed(2) + 'px,' + (cy * 4).toFixed(2) + 'px)';
    if (E.stats) E.stats.style.transform = 'translate(' + (cx * 6).toFixed(2) + 'px,' + (cy * 5).toFixed(2) + 'px)';
    if (E.phone) E.phone.style.transform = 'translate(' + (cx * 22).toFixed(2) + 'px,' + (cy * 14 + Math.sin(t * 1.05) * 9).toFixed(2) + 'px) rotate(' + (Math.sin(t * 0.8) * 1.4 + cx * 3).toFixed(2) + 'deg)';
    if (E.orn1) E.orn1.style.transform = 'rotate(' + (Math.sin(t * 1.7) * 7 - cx * 6).toFixed(2) + 'deg)';
    if (E.orn2) E.orn2.style.transform = 'rotate(' + (Math.sin(t * 1.4 + 1) * 8 - cx * 8).toFixed(2) + 'deg)';
    if (E.santa) E.santa.style.transform = 'translateY(' + (Math.sin(t * 2.2) * 3 - (this.santaJump || 0)).toFixed(2) + 'px) rotate(' + (Math.sin(t * 1.1) * 4).toFixed(2) + 'deg)';
    if (this.state.mPlay) this.disc += dt * 120;
    if (E.disc) E.disc.style.transform = 'rotate(' + this.disc.toFixed(1) + 'deg)';
    for (let i = 0; i < 4; i++) { const b = E['eq' + i]; if (b) b.style.height = (this.state.mPlay ? 3 + Math.abs(Math.sin(now / 1000 * (5 + i * 1.7) + i)) * 7 : 3).toFixed(1) + 'px'; }
    if (this.santaJump) this.santaJump = Math.max(0, this.santaJump - dt * 40);
    if (this.holdStart != null && E.fill) {
      const pr = Math.min(1, (now - this.holdStart) / 1000);
      E.fill.style.transition = 'none'; E.fill.style.width = (pr * 100).toFixed(1) + '%';
      if (pr >= 1) this.holdDone();
    }
    this.draw(t, dt, cx, cy);
  }
  hexA(h, a) { const n = parseInt(h.slice(1), 16); return 'rgba(' + (n >> 16) + ',' + ((n >> 8) & 255) + ',' + (n & 255) + ',' + a + ')'; }
  blob(ctx, x, y, rx, ry, col, a) {
    ctx.save(); ctx.translate(x, y); ctx.scale(1, ry / rx);
    const g = ctx.createRadialGradient(0, 0, 0, 0, 0, rx);
    g.addColorStop(0, this.hexA(col, a)); g.addColorStop(0.55, this.hexA(col, a * 0.45)); g.addColorStop(1, this.hexA(col, 0));
    ctx.fillStyle = g; ctx.beginPath(); ctx.arc(0, 0, rx, 0, 6.2832); ctx.fill(); ctx.restore();
  }
  draw(t, dt, cx, cy) {
    const cv = this.el.cv; if (!cv || !this.T) return;
    const ctx = cv.getContext('2d'), W = cv.width, H = cv.height, T = this.T, s = this.state;
    ctx.clearRect(0, 0, W, H);
    ctx.globalCompositeOperation = T.dark ? 'lighter' : 'source-over';
    const px = -cx * 40, py = -cy * 28;
    this.blob(ctx, W * (0.48 + 0.14 * Math.sin(t * 0.21)) + px, H * (0.42 + 0.12 * Math.cos(t * 0.17)) + py, 420, 380, T.g1, T.ga);
    this.blob(ctx, W * (0.86 + 0.08 * Math.cos(t * 0.15)) + px * 1.3, H * (0.12 + 0.1 * Math.sin(t * 0.23)) + py, 360, 320, T.g2, T.gb);
    this.blob(ctx, W * (0.1 + 0.08 * Math.sin(t * 0.19 + 2)) + px * 0.7, H * (0.88 + 0.06 * Math.cos(t * 0.13)) + py, 360, 320, T.g3, T.gb);
    for (let i = 0; i < 6; i++) {
      const x = W * (0.38 + i * 0.13) + Math.sin(t * 0.35 + i * 0.9) * 50 + px * 0.5;
      const y = H * 0.74 + Math.sin(t * 0.5 + i * 1.3) * 34 + py * 0.5;
      this.blob(ctx, x, y, 200, 70 + 20 * Math.sin(t * 0.6 + i), T.aurora, T.aa);
    }
    ctx.globalCompositeOperation = 'source-over';
    if (!(s.xmas && s.snow)) return;
    const on = s.anim ? 1 : 0;
    ctx.fillStyle = T.flake;
    for (const f of this.flakes) {
      f.y += f.v * 60 * dt * on * f.z; f.x += (Math.sin(t * f.f + f.ph) * 0.35 + 0.18) * on * 60 * dt * 0.5;
      if (f.y > H + 6) { f.y = -6; f.x = Math.random() * W; } if (f.x > W + 6) f.x = -6;
      ctx.globalAlpha = f.a * (0.55 + 0.45 * f.z); ctx.beginPath(); ctx.arc(f.x - cx * 16 * f.z, f.y - cy * 10 * f.z, f.r * f.z, 0, 6.2832); ctx.fill();
    }
    ctx.strokeStyle = T.flake; ctx.lineCap = 'round';
    for (const b of this.big) {
      b.y += b.v * 60 * dt * on * 0.6; b.rot += b.rs * dt * on;
      if (b.y > H + 20) { b.y = -20; b.x = Math.random() * W; }
      const x = b.x + Math.sin(t * 0.7 + b.ph) * 18 - cx * 30, y = b.y - cy * 18;
      ctx.globalAlpha = b.a; ctx.lineWidth = b.r / 6;
      ctx.save(); ctx.translate(x, y); ctx.rotate(b.rot);
      for (let k = 0; k < 3; k++) { ctx.rotate(1.0472); ctx.beginPath(); ctx.moveTo(-b.r, 0); ctx.lineTo(b.r, 0); ctx.moveTo(b.r * 0.55, 0); ctx.lineTo(b.r * 0.8, b.r * 0.22); ctx.moveTo(b.r * 0.55, 0); ctx.lineTo(b.r * 0.8, -b.r * 0.22); ctx.moveTo(-b.r * 0.55, 0); ctx.lineTo(-b.r * 0.8, b.r * 0.22); ctx.moveTo(-b.r * 0.55, 0); ctx.lineTo(-b.r * 0.8, -b.r * 0.22); ctx.stroke(); }
      ctx.restore();
    }
    ctx.globalAlpha = 1;
  }

  /* ---------- sounds (synthesised, no files) ---------- */
  ac() { if (!this._ac) { const C = window.AudioContext || window.webkitAudioContext; if (!C) return null; this._ac = new C(); } if (this._ac.state === 'suspended') this._ac.resume(); return this._ac; }
  tone(f, dur, type, g, at, f2) {
    const s = this.state; if (!s.sys.sound) return; const a = this.ac(); if (!a) return;
    const t0 = a.currentTime + (at || 0), o = a.createOscillator(), v = a.createGain();
    o.type = type || 'sine'; o.frequency.setValueAtTime(f, t0); if (f2) o.frequency.exponentialRampToValueAtTime(f2, t0 + dur);
    v.gain.setValueAtTime(0.0001, t0); v.gain.exponentialRampToValueAtTime(Math.max(0.0002, g * s.vol / 100), t0 + 0.01); v.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
    o.connect(v).connect(a.destination); o.start(t0); o.stop(t0 + dur + 0.02);
  }
  bell(f, at, g) { this.tone(f, 0.9, 'sine', g, at); this.tone(f * 2.76, 0.35, 'sine', g * 0.35, at); this.tone(f * 5.4, 0.15, 'sine', g * 0.15, at); }
  noise(dur, g, hp) {
    const s = this.state; if (!s.sys.sound) return; const a = this.ac(); if (!a) return;
    const b = a.createBuffer(1, a.sampleRate * dur, a.sampleRate), d = b.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * (1 - i / d.length);
    const n = a.createBufferSource(), fl = a.createBiquadFilter(), v = a.createGain();
    n.buffer = b; fl.type = 'highpass'; fl.frequency.value = hp || 1500; v.gain.value = g * s.vol / 100;
    n.connect(fl).connect(v).connect(a.destination); n.start();
  }
  sfx(name) {
    const x = this.state.xmas;
    if (name === 'tap') this.tone(880, 0.06, 'sine', 0.12, 0, 560);
    if (name === 'nav') { this.tone(520, 0.08, 'sine', 0.1, 0, 760); if (x) this.tone(2093, 0.12, 'sine', 0.03, 0.03); }
    if (name === 'on') { this.tone(620, 0.06, 'triangle', 0.11); this.tone(930, 0.08, 'triangle', 0.11, 0.05); }
    if (name === 'off') { this.tone(930, 0.06, 'triangle', 0.1); this.tone(620, 0.08, 'triangle', 0.1, 0.05); }
    if (name === 'success') { if (x) [784, 988, 1175, 1568].forEach((f, i) => this.bell(f, i * 0.09, 0.12)); else [523, 659, 784, 1047].forEach((f, i) => this.tone(f, 0.22, 'triangle', 0.13, i * 0.08)); }
    if (name === 'stop') this.tone(660, 0.22, 'sine', 0.12, 0, 200);
    if (name === 'shutter') { this.noise(0.09, 0.35, 2500); this.noise(0.06, 0.25, 1200); }
    if (name === 'cancel') this.tone(420, 0.12, 'sine', 0.08, 0, 260);
    if (name === 'jingle') { for (let i = 0; i < 7; i++) this.bell([1568, 1760, 2093][i % 3], i * 0.07, 0.05); }
  }
  startHoldTone() {
    if (!this.state.sys.sound) return; const a = this.ac(); if (!a) return;
    const o = a.createOscillator(), v = a.createGain(), t0 = a.currentTime;
    o.type = 'sawtooth'; o.frequency.setValueAtTime(180, t0); o.frequency.exponentialRampToValueAtTime(720, t0 + 1.0);
    const fl = a.createBiquadFilter(); fl.type = 'lowpass'; fl.frequency.setValueAtTime(600, t0); fl.frequency.exponentialRampToValueAtTime(3000, t0 + 1.0);
    v.gain.setValueAtTime(0.0001, t0); v.gain.exponentialRampToValueAtTime(0.05 * this.state.vol / 100 + 0.0002, t0 + 0.15);
    o.connect(fl).connect(v).connect(a.destination); o.start(); this.hold = { o, v };
  }
  stopHoldTone() { if (this.hold && this._ac) { const t0 = this._ac.currentTime; try { this.hold.v.gain.cancelScheduledValues(t0); this.hold.v.gain.setValueAtTime(this.hold.v.gain.value, t0); this.hold.v.gain.exponentialRampToValueAtTime(0.0001, t0 + 0.08); this.hold.o.stop(t0 + 0.1); } catch (e) {} } this.hold = null; }

  /* ---------- actions ---------- */
  say(text) { this.setState({ toast: text, toastKey: this.state.toastKey + 1 }); const k = this.state.toastKey + 1; this.later(() => { if (this.state.toastKey === k) this.setState({ toast:'' }); }, 2400); }
  holdBegin() {
    if (this.state.power !== 'off' || this.holdStart != null) return;
    this.holdStart = performance.now(); this.startHoldTone(); this.setState({ holding:true });
  }
  holdEnd() {
    if (this.holdStart == null) return;
    this.holdStart = null; this.stopHoldTone(); this.sfx('cancel');
    const f = this.el.fill; if (f) { f.style.transition = 'width .4s cubic-bezier(.2,.8,.2,1)'; f.style.width = '0%'; }
    this.setState({ holding:false });
  }
  holdDone() {
    this.holdStart = null; this.stopHoldTone(); this.sfx('success');
    const f = this.el.fill; this.startAt = Date.now();
    this.setState({ holding:false, burst:true, power:'starting', secs:0 });
    this.later(() => { if (f) { f.style.transition = 'width .5s ease, opacity .5s'; f.style.width = '0%'; } this.setState({ burst:false }); }, 650);
    this.api('start', {}).then((r) => { if (!r.ok) { this.setState({ power:'off' }); this.sfx('cancel'); this.say(r.error ? this.tr(r.error) : this.tr('Non riesco ad avviare UxPlay')); } });
  }
  stopAll() {
    this.setState({ power:'off', secs:0 }); this.sfx('stop'); this.say(this.tr('Ricevitore interrotto'));
    this.api('stop', {});
  }
  fmtM(n) { n = Math.floor(n || 0); return Math.floor(n / 60) + ':' + String(n % 60).padStart(2, '0'); }
  fmt(n) { return String(Math.floor(n / 60)).padStart(2, '0') + ':' + String(n % 60).padStart(2, '0'); }
  shot() {
    if (this.state.power !== 'live') { this.sfx('cancel'); this.say(this.tr('Collega prima l\'iPhone')); return; }
    this.api('screenshot', {}).then((r) => {
      if (r.ok) { this.sfx('shutter'); this.setState({ flash:true }); this.later(() => this.setState({ flash:false }), 380); this.say(this.tr('Screenshot salvato in Immagini\\Twinly')); }
      else { this.sfx('cancel'); this.say(r.error ? this.tr(r.error) : this.tr('Screenshot non riuscito')); }
    });
  }
  toggleRec() {
    const s = this.state;
    if (!s.srv.supports.mp4) { this.sfx('cancel'); this.say(this.tr('Questa versione di UxPlay non sa registrare')); return; }
    const v = !s.recAuto; this.setState({ recAuto:v }); this.sfx(v ? 'on' : 'off');
    this.say(v ? (s.power === 'off' ? this.tr('Registrerò le prossime sessioni') : this.tr('Riavvio il ricevitore per registrare…')) : this.tr('Registrazione disattivata'));
  }
  santa() {
    this.santaJump = 14; this.setState({ santaTalk:true }); this.later(() => this.setState({ santaTalk:false }), 2600);
    const st = this.state, a = this.el.sl;
    if (!a || !st.sys.santaVoice || !st.sys.sound) { this.sfx('tap'); return; }
    try { a.currentTime = 0; a.volume = Math.min(1, st.vol / 100); a.play().catch(() => {}); } catch (e) {}
    const m = this.el['m' + st.track];
    if (m && st.mPlay) { m.volume = musicGain(st.mVol) * 0.3; this.later(() => { if (this.el['m' + this.state.track]) this.el['m' + this.state.track].volume = musicGain(this.state.mVol); }, 2600); }
  }
  mToggle() {
    const s = this.state, m = this.el['m' + s.track]; if (!m) return;
    if (s.mPlay) { m.pause(); this.setState({ mPlay:false }); }
    else { m.volume = musicGain(s.mVol); m.play().then(() => this.setState({ mPlay:true, mDur: m.duration || 0 })).catch(() => this.say(this.tr('Il browser ha bloccato l\'audio: riprova'))); }
  }
  mGo(i, autoplay) {
    const s = this.state, cur = this.el['m' + s.track];
    if (cur) { cur.pause(); cur.currentTime = 0; }
    const m = this.el['m' + i]; this.setState({ track:i, mPos:0, mDur: (m && m.duration) || 0 });
    if (m && autoplay) { m.currentTime = 0; m.volume = musicGain(s.mVol); m.play().then(() => this.setState({ mPlay:true })).catch(() => this.setState({ mPlay:false })); }
  }
  mStop() { const m = this.el['m' + this.state.track]; if (m) m.pause(); this.setState({ mPlay:false }); }
  runDiag() {
    if (this.state.diagStep >= 0 && this.state.diagStep < 5) return;
    this.sfx('tap'); this.setState({ diagStep:0, diagRes:[] });
    this.api('diag').then((r) => {
      const res = (r && r.checks) || [];
      this.setState({ diagRes: res });
      for (let i = 1; i <= 5; i++) this.later(() => { this.setState({ diagStep:i }); const c = res[i - 1]; this.sfx(i === 5 ? (res.length && res.every((x) => x.ok) ? 'success' : 'cancel') : (c && !c.ok ? 'cancel' : 'tap')); }, i * 480);
    });
  }
  renderVals() {
    const s = this.state, dark = s.theme === 'dark';
    const ACC = {
      arancio:{c:'#FF7A2F', grad:'linear-gradient(135deg,#FFB37A,#FF6A2B)', ink:'#1A1411', fg:'#1A1411', labelD:'#FFB37A', labelL:'#A8420C', shadow:'rgba(255,106,43,0.35)'},
      viola:{c:'#8B6BFF', grad:'linear-gradient(135deg,#B9A6FF,#6B4BFF)', ink:'#fff', fg:'#fff', labelD:'#B9A6FF', labelL:'#5435D6', shadow:'rgba(107,75,255,0.35)'},
      ciano:{c:'#2FC8FF', grad:'linear-gradient(135deg,#8BE3FF,#14A6E0)', ink:'#06222E', fg:'#06222E', labelD:'#8BE3FF', labelL:'#0B6F8F', shadow:'rgba(20,166,224,0.35)'},
      rosa:{c:'#FF4D8D', grad:'linear-gradient(135deg,#FF9CC0,#F0306F)', ink:'#2A0614', fg:'#2A0614', labelD:'#FF9CC0', labelL:'#B01F55', shadow:'rgba(240,48,111,0.35)'},
      natale:{c:'#E5383B', grad:'linear-gradient(135deg,#E5383B,#A8121A)', ink:'#fff', fg:'#fff', labelD:'#FFC94D', labelL:'#B3141B', shadow:'rgba(200,29,37,0.4)'}
    };
    const a = ACC[s.xmas ? 'natale' : s.accent];
    const A = { c:a.c, grad:a.grad, ink:a.ink, fg:a.fg, shadow:a.shadow, label: dark ? a.labelD : a.labelL };
    const glassOf = (bg, br, sh) => 'background:' + bg + ';border:1px solid ' + br + ';box-shadow:inset 0 1px 0 rgba(255,255,255,0.22),' + sh;
    const T = dark ? {
      dark:true, bg: s.xmas ? '#0B1F16' : '#141210', text:'#F4EFEA', sub: s.xmas ? '#B7CBBE' : '#B9B1A9', label: s.xmas ? '#A9BFB1' : '#ADA59C',
      border:'rgba(255,255,255,0.13)', well:'rgba(0,0,0,0.25)', chip:'rgba(255,255,255,0.06)', line:'rgba(255,255,255,0.08)', navOn:'rgba(255,255,255,0.13)',
      glass: glassOf(s.xmas ? 'rgba(140,220,170,0.07)' : 'rgba(255,255,255,0.07)', 'rgba(255,255,255,0.13)', '0 20px 50px rgba(0,0,0,0.35)'),
      g1: s.xmas ? '#E5383B' : a.c, g2: s.xmas ? '#1FA35C' : '#6B4BFF', g3: s.xmas ? '#FFC94D' : '#FF4D6D', aurora: '#19C2A6',
      ga: s.xmas ? 0.3 : 0.34, gb: s.xmas ? 0.26 : 0.22, aa: s.xmas ? 0.12 : 0.09, flake:'#FFFFFF', ok:'#7BE0A0', wire:'rgba(255,255,255,0.35)',
      phoneRim:'linear-gradient(160deg,rgba(255,255,255,0.35),rgba(255,255,255,0.06))', offTrack:'rgba(255,255,255,0.18)', segOn:'rgba(255,255,255,0.92)', segOnFg:'#1A1411', segFg:'#D8D0C8'
    } : {
      dark:false, bg: s.xmas ? '#EAF2EC' : '#F2EDE7', text: s.xmas ? '#10241A' : '#1C1714', sub: s.xmas ? '#3B5546' : '#5A5149', label: s.xmas ? '#4A6355' : '#665D55',
      border:'rgba(255,255,255,0.85)', well:'rgba(255,255,255,0.5)', chip:'rgba(255,255,255,0.55)', line:'rgba(20,20,20,0.08)', navOn:'rgba(255,255,255,0.85)',
      glass: glassOf('rgba(255,255,255,0.5)', 'rgba(255,255,255,0.85)', '0 20px 50px rgba(70,50,30,0.12)'),
      g1: s.xmas ? '#E5383B' : a.c, g2: s.xmas ? '#1FA35C' : '#8B6BFF', g3: s.xmas ? '#FFC94D' : '#FF7AA2', aurora:'#19C2A6',
      ga: 0.32, gb: 0.26, aa: 0.12, flake: s.xmas ? '#8FB8CC' : '#B9D0DC', ok:'#1E8A4C', wire:'rgba(30,50,40,0.35)',
      phoneRim:'linear-gradient(160deg,#FFFFFF,#D9D2CB)', offTrack:'rgba(20,20,20,0.15)', segOn:'#1C1714', segOnFg:'#FFFFFF', segFg:'#4A423B'
    };
    this.T = T;
    const sw = (val, onv) => ({ bg: val ? onv : T.offTrack, knob: val ? 20 : 0, on: val ? 'true' : 'false' });
    const seg = (sel) => ({ bg: sel ? T.segOn : 'transparent', fg: sel ? T.segOnFg : T.segFg });
    const flip = (group, key, extra) => () => { const v = !s[group][key]; this.setState({ [group]: { ...s[group], [key]: v } }); this.sfx(v ? 'on' : 'off'); if (extra) extra(v); };
    const go = (pg) => () => { if (s.page !== pg) this.sfx('nav'); this.setState({ page:pg }); };
    const P = s.power, live = P === 'live', active = P === 'listening' || live;
    const now = new Date(); let xd = new Date(now.getFullYear(), 11, 25);
    if (now - xd > 864e5) xd = new Date(now.getFullYear() + 1, 11, 25);
    const days = Math.max(0, Math.ceil((xd - now) / 864e5));
    const stats = [
      { label:this.tr('Risoluzione'), value: s.res === '720p' ? '1280×720' : s.res === '1080p' ? '1920×1080' : '2560×1440', note:this.tr('Dall\'iPhone'), color:T.text },
      { label:this.tr('Frame rate'), value: s.fps + ' fps', note: s.fps === 60 ? this.tr('Fluido') : this.tr('Risparmio'), color:T.text },
      { label:this.tr('Decodifica'), value:'GPU', note: s.srv.gpu || 'Direct3D 11', color:T.text }
    ];
    if (s.xmas) stats.push({ label:this.tr('Natale'), value: days === 0 ? this.tr('È oggi!') : this.tr(days === 1 ? this.tr('{x} giorno') : this.tr('{x} giorni'), days), note:this.tr('Countdown'), color: dark ? '#FFC94D' : '#B3141B' });
    stats.forEach((x, i) => { x.delay = (0.3 + i * 0.08).toFixed(2); });
    const NAV = [
      ['home',this.tr('Mirroring'),'M3 5h18v12H3zM8 21h8M12 17v4'],
      ['dev',this.tr('Dispositivi'),'M8 2h8a1 1 0 0 1 1 1v18a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1zM11 18h2'],
      ['rec',this.tr('Registrazioni'),'M12 20a8 8 0 1 0 0-16 8 8 0 0 0 0 16zM12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z'],
      ['diag',this.tr('Diagnostica'),'M3 12h4l3-7 4 14 3-7h4']
    ];
    const idx = NAV.findIndex((n) => n[0] === s.page);
    const titles = { home:[this.tr('Mirroring'), s.xmas ? this.tr('Ricevitore AirPlay · edizione di Natale') : this.tr('Ricevitore AirPlay personale')], dev:[this.tr('Dispositivi'),this.tr('Chi può collegarsi al PC')], rec:[this.tr('Registrazioni'),this.tr('Video e screenshot delle sessioni')], diag:[this.tr('Diagnostica'),this.tr('Controlla che tutto sia pronto')], set:[this.tr('Impostazioni'),this.tr('Ricezione, aspetto e suoni')] };
    const names = { arancio:this.tr('Arancio'), viola:this.tr('Viola'), ciano:this.tr('Ciano'), rosa:this.tr('Rosa') };
    const CHECKS = [this.tr('UxPlay installato'),this.tr('Bonjour attivo'),this.tr('Firewall configurato'),this.tr('Rete impostata come Privata'),this.tr('Scheda video')];
    const qOff = live ? 1 : 0.5;
    return {
      T, A, R: this.R, xmas: s.xmas,
      rootClass: s.anim ? '' : 'noanim',
      onMove: (e) => { const r = e.currentTarget.getBoundingClientRect(); this.mx = ((e.clientX - r.left) / r.width - 0.5) * 2; this.my = ((e.clientY - r.top) / r.height - 0.5) * 2; },
      onLeave: () => { this.mx = 0; this.my = 0; },
      navW: s.navOpen ? 228 : 72, navOpenStr: s.navOpen ? 'true' : 'false', navLabelOp: s.navOpen ? 1 : 0,
      menuIcon: s.navOpen ? 'M6 6l12 12M18 6L6 18' : 'M4 7h16M4 12h16M4 17h16',
      toggleNav: () => { this.sfx('tap'); this.setState({ navOpen: !s.navOpen }); },
      navY: Math.max(0, idx) * 56,
      navItems: NAV.map(([id, label, icon]) => ({ label, icon, go: go(id), cur: s.page === id ? 'page' : 'false', fg: s.page === id ? T.text : T.sub, badge: id === 'rec' && live && s.recAuto })),
      goSettings: go('set'), setCur: s.page === 'set' ? 'page' : 'false', setBg: s.page === 'set' ? T.navOn : 'transparent', setBorder: s.page === 'set' ? T.border : 'transparent', setFg: s.page === 'set' ? T.text : T.sub,
      santaClick: () => this.santa(), santaTalk: s.santaTalk,
      pageTitle: titles[s.page][0], pageSub: titles[s.page][1],
      pgHome: s.page === 'home', pgDev: s.page === 'dev', pgRec: s.page === 'rec', pgDiag: s.page === 'diag', pgSet: s.page === 'set',
      rec: live && (s.recAuto || s.srv.recording), recTime: this.fmt(s.secs),
      dot: live ? T.ok : active ? (dark ? '#FFC94D' : '#B07A00') : (dark ? '#8A8178' : '#8A8178'),
      statusText: live ? this.tr('iPhone connesso') : P === 'listening' ? this.tr('In ascolto') : P === 'starting' ? this.tr('Avvio…') : this.tr('Spento'),
      eyebrow: live ? this.tr('Mirroring attivo') : active ? this.tr('In attesa dell\'iPhone') : (s.xmas ? this.tr('Buone feste · ricevitore spento') : this.tr('Ricevitore spento')),
      headline: live ? this.tr('Stai duplicando\nil tuo iPhone') : active ? this.tr('Scegli {x}\nsull\'iPhone', s.name) : (s.xmas ? this.tr('Il tuo iPhone,\nsotto l\'albero') : this.tr('Il tuo iPhone,\nsul grande schermo')),
      heroText: live ? this.tr('Lo schermo dell\'iPhone è nella sua finestra. Da qui puoi registrare, fare screenshot o interrompere.') : this.tr('Sull\'iPhone apri Centro di Controllo → Duplica schermo → {x}. Nessuna app da installare sul telefono.', s.name),
      holdDown: (e) => { if (e.button !== undefined && e.button !== 0) return; this.holdBegin(); },
      holdUp: () => this.holdEnd(),
      holdKey: (e) => { if ((e.key === ' ' || e.key === 'Enter') && !e.repeat) { e.preventDefault(); this.holdBegin(); } },
      holdKeyUp: (e) => { if (e.key === ' ' || e.key === 'Enter') this.holdEnd(); },
      btnClick: () => { if (active) this.stopAll(); },
      btnLabel: P === 'starting' ? this.tr('Avvio in corso…') : active ? this.tr('Interrompi') : s.holding ? this.tr('Continua a tenere…') : this.tr('Avvia ricevitore'),
      btnHint: active ? this.tr('Un clic per fermare') : this.tr('Tieni premuto 1 secondo'),
      btnBg: active ? T.segOn : A.grad, btnFg: active ? T.segOnFg : A.fg,
      btnScale: s.holding ? 0.96 : s.burst ? 1.06 : 1, btnShine: P === 'off' && !s.holding, burst: s.burst, starting: P === 'starting',
      radar: active, isLive: live, notLive: !live,
      phoneGlow: live ? T.ok : A.c, phoneGlowOp: P === 'off' ? 0.35 : 0.85,
      sessTitle: live ? 'iPhone' : active ? this.tr('In attesa…') : this.tr('Nessun dispositivo'),
      sessSub: live ? this.tr(s.rx.audio ? this.tr('{x} · {y} fps · audio attivo') : this.tr('{x} · {y} fps · audio spento'), s.res, s.fps) : active ? this.tr('{x} è visibile sulla rete', s.name) : (s.srv.found ? this.tr('Avvia il ricevitore per iniziare') : this.tr('UxPlay non trovato: reinstalla Twinly')),
      sessColor: live ? T.ok : T.sub, sessTime: live ? this.fmt(s.secs) : '—',
      quick: [
        { label: s.recAuto ? this.tr('Registrazione ON') : this.tr('Registra'), note: s.recAuto ? 'ON' : 'MP4', icon: s.recAuto ? 'M7 7h10v10H7z' : 'M12 18a6 6 0 1 0 0-12 6 6 0 0 0 0 12z', act: () => this.toggleRec(), bg: s.recAuto ? 'rgba(229,56,59,0.2)' : T.chip, fg: s.recAuto ? '#FF6B6B' : T.text, op: s.srv.supports.mp4 ? 1 : 0.5 },
        { label:this.tr('Screenshot'), note:'PNG', icon:'M4 8h3l2-3h6l2 3h3v11H4zM12 16a3 3 0 1 0 0-6 3 3 0 0 0 0 6z', act: () => this.shot(), bg: T.chip, fg: T.text, op: qOff },
        { label:this.tr('Mostra iPhone'), note:'', icon:'M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5', act: () => { if (!live) { this.sfx('cancel'); this.say(this.tr('Collega prima l\'iPhone')); } else { this.sfx('tap'); this.api('focus', {}); } }, bg: T.chip, fg: T.text, op: qOff }
      ],
      stats, statCols: stats.length,
      stopNow: () => this.stopAll(),
      devToggles: [
        { label:this.tr('Chiedi un PIN a ogni connessione'), note:this.tr('Nessuno si collega senza il codice'), ...sw(s.dev.pin, A.c), flip: flip('dev','pin') },
        { label:this.tr('Avvisami quando si collega qualcuno'), note:this.tr('Notifica di Windows'), ...sw(s.dev.notify, A.c), flip: flip('dev','notify') }
      ],
      pinOn: s.dev.pin,
      recToggle: () => this.toggleRec(), recLabel: s.recAuto ? this.tr('Registrazione attiva') : this.tr('Registra le sessioni'), recShape: s.recAuto ? '3px' : '50%',
      recBtnBg: s.recAuto ? '#3A3A3A' : 'linear-gradient(135deg,#FF6B6B,#D62828)', recOp: s.srv.supports.mp4 ? 1 : 0.5,
      recHint: !s.srv.supports.mp4 ? this.tr('La versione di UxPlay installata non supporta la registrazione') : s.recAuto ? (live ? this.tr('Sto registrando questa sessione') : this.tr('Ogni sessione verrà salvata in MP4')) : this.tr('Un clic per salvare in MP4 ogni sessione'),
      recList: s.files.map((r) => ({ ...r, icon: r.kind === 'shot' ? 'M4 8h3l2-3h6l2 3h3v11H4zM12 16a3 3 0 1 0 0-6 3 3 0 0 0 0 6z' : 'M4 6h12v12H4zM16 10l4-2v8l-4-2', open: () => { this.sfx('tap'); this.api('open', { file: r.path }); } })), recEmpty: s.files.length === 0,
      openVideos: () => { this.sfx('tap'); this.api('open', { what:'videos' }); },
      nameVal: s.name, nameInput: (e) => this.setState({ name: e.target.value.replace(/["\\]/g, '').slice(0, 40) }),
      runDiag: () => this.runDiag(), diagBtn: s.diagStep >= 0 && s.diagStep < 5 ? this.tr('Controllo…') : s.diagStep === 5 ? this.tr('Ripeti test') : this.tr('Esegui test'),
      checks: CHECKS.map((label, i) => {
        const done = s.diagStep > i, run = s.diagStep === i, res = s.diagRes[i] || { ok:false, detail:this.tr('Nessuna risposta') }, bad = done && !res.ok;
        return { label, spin: run, mark: done ? (res.ok ? '✓' : '!') : run ? '' : '·', state: done ? this.tr(res.detail || this.tr('{x}'), res.arg) : run ? this.tr('Controllo…') : this.tr('Da controllare'), bg: bad ? 'rgba(255,107,107,0.2)' : done ? (dark ? 'rgba(123,224,160,0.18)' : 'rgba(30,138,76,0.14)') : T.well, fg: bad ? '#FF6B6B' : done ? T.ok : T.sub };
      }),
      tips: [{ n:'1', t:this.tr('Collega il PC al router con il cavo ethernet.') }, { n:'2', t:this.tr('Tieni l\'iPhone sul Wi-Fi a 5 GHz, non sulla rete ospiti.') }, { n:'3', t:this.tr('Disattiva la VPN su entrambi i dispositivi.') }, { n:'4', t:this.tr('Se va a scatti, prova 1080p a 60 fps invece di 1440p.') }],
      resOptions: ['720p','1080p','1440p'].map((r) => ({ label:r, ...seg(s.res === r), pick: () => { this.sfx('tap'); this.setState({ res:r }); } })),
      fpsOptions: [30, 60].map((f) => ({ label: f + ' fps', ...seg(s.fps === f), pick: () => { this.sfx('tap'); this.setState({ fps:f }); } })),
      rxToggles: [
        { label:this.tr('Schermo intero alla connessione'), ...sw(s.rx.full, A.c), flip: flip('rx','full') },
        { label:this.tr('Audio dall\'iPhone'), ...sw(s.rx.audio, A.c), flip: flip('rx','audio') },
        { label:this.tr('Bassa latenza'), ...sw(s.rx.lowlat !== false, A.c), flip: flip('rx','lowlat') },
        { label:this.tr('Controlli sullo schermo dell\'iPhone'), ...sw(s.rx.overlay !== false, A.c), flip: flip('rx','overlay') }
      ],
      themeOptions: [['dark',this.tr('Scuro')],['light',this.tr('Chiaro')]].map(([id, label]) => ({ label, ...seg(s.theme === id), pick: () => { this.sfx('tap'); this.setState({ theme:id }); } })),
      swatches: Object.keys(names).map((key) => ({ label: this.tr(names[key]), grad: ACC[key].grad, on: s.accent === key ? 'true' : 'false', ring: s.accent === key && !s.xmas ? (dark ? '#fff' : '#1C1714') : 'transparent', op: s.xmas ? 0.4 : 1, pick: () => { this.sfx('tap'); this.setState({ accent:key }); } })),
      swatchNote: s.xmas ? this.tr('Col tema natalizio si usano rosso, verde e oro.') : this.tr('Colore scelto: {x}', this.tr(names[s.accent])),
      lookToggles: [
        { label:this.tr('Tema natalizio'), ...sw(s.xmas, '#E5383B'), flip: () => { const v = !s.xmas; if (!v) this.mStop(); this.setState({ xmas:v }); this.sfx(v ? 'jingle' : 'off'); } },
        { label:this.tr('Neve che cade'), ...sw(s.snow && s.xmas, A.c), flip: () => { this.setState({ snow: !s.snow }); this.sfx(!s.snow ? 'on' : 'off'); } },
        { label:this.tr('Animazioni'), ...sw(s.anim, A.c), flip: () => { this.setState({ anim: !s.anim }); this.sfx(!s.anim ? 'on' : 'off'); } }
      ],
      plxVal: s.plx,
      plxChange: (e) => { const v = Math.round(Number(e.target.value) / 25) * 25; if (v !== s.plx) this.sfx('tap'); this.setState({ plx:v }); },
      plxStops: [0,25,50,75,100].map((v) => ({ label: v + '%', fg: s.plx === v ? T.text : T.label, pick: () => { this.sfx('tap'); this.setState({ plx:v }); } })),
      sysToggles: [
        { label:this.tr('Effetti sonori'), ...sw(s.sys.sound, A.c), flip: () => { const v = !s.sys.sound; this.setState({ sys: { ...s.sys, sound:v } }); if (v) this.later(() => this.sfx('on'), 30); } },
        { label:this.tr('Risata di Babbo Natale'), ...sw(s.sys.santaVoice, A.c), flip: flip('sys','santaVoice') },
        { label:this.tr('Avvia con Windows'), ...sw(s.sys.boot, A.c), flip: flip('sys','boot') },
        { label:this.tr('Chiudendo, resta nella tray'), ...sw(s.sys.tray, A.c), flip: flip('sys','tray') }
      ],
      volVal: s.vol, volChange: (e) => this.setState({ vol: Number(e.target.value) }),
      testSound: () => { this.sfx('success'); },
      bulbs: this.bulbs, wire: 'M14 6Q330 46 640 6Q950 46 1266 6',
      flash: s.flash, toastOn: !!s.toast, toast: s.toast,
      mTitle: this.tracks[s.track].title, mArtist: this.tracks[s.track].artist,
      mTime: s.mDur ? this.fmtM(s.mPos) + ' / ' + this.fmtM(s.mDur) : (s.mPlay ? '…' : this.tr('In pausa')),
      mPct: s.mDur ? Math.min(100, s.mPos / s.mDur * 100).toFixed(1) : 0,
      mPlayIcon: s.mPlay ? 'M6 5h4v14H6zM14 5h4v14h-4z' : 'M7 4.5l12 7.5-12 7.5z', mPlayLabel: s.mPlay ? this.tr('Metti in pausa la musica') : this.tr('Riproduci la musica'),
      mToggle: () => { this.sfx('tap'); this.mToggle(); },
      mNext: () => { this.sfx('nav'); this.mGo((s.track + 1) % 3, s.mPlay); },
      mEnded: () => this.mGo((this.state.track + 1) % 3, true),
      mVol: s.mVol, mVolIcon: s.mVol === 0 ? 'M11 5L6 9H3v6h3l5 4zM22 9l-6 6M16 9l6 6' : 'M11 5L6 9H3v6h3l5 4zM15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13',
      mVolChange: (e) => { const v = Number(e.target.value); [0,1,2].forEach((i) => { const m = this.el['m' + i]; if (m) m.volume = musicGain(v); }); this.setState({ mVol:v }); }
    };
  }

  render() {
    const V = this.renderVals();
    const { openVideos, nameVal, nameInput, A, R, T, btnBg, btnClick, btnFg, btnHint, btnLabel, btnScale, btnShine, bulbs, burst, checks, devToggles, diagBtn, dot, eyebrow, flash, fpsOptions, goSettings, headline, heroText, holdDown, holdKey, holdKeyUp, holdUp, isLive, lookToggles, mArtist, mEnded, mNext, mPct, mPlayIcon, mPlayLabel, mTime, mTitle, mToggle, mVol, mVolChange, mVolIcon, menuIcon, navItems, navLabelOp, navOpenStr, navW, navY, notLive, onLeave, onMove, pageSub, pageTitle, pgDev, pgDiag, pgHome, pgRec, pgSet, phoneGlow, phoneGlowOp, pinOn, plxChange, plxStops, plxVal, quick, radar, rec, recBtnBg, recEmpty, recHint, recLabel, recList, recOp, recShape, recTime, recToggle, resOptions, rootClass, runDiag, rxToggles, santaClick, santaTalk, sessColor, sessSub, sessTime, sessTitle, setBg, setBorder, setCur, setFg, starting, statCols, stats, statusText, stopNow, swatchNote, swatches, sysToggles, testSound, themeOptions, tips, toast, toastOn, toggleNav, volChange, volVal, wire, xmas } = V;
    return html`<div class=${rootClass} onMouseMove=${onMove} onMouseLeave=${onLeave} style="width:100%;height:100%;position:relative;overflow:hidden;background:${T.bg};font-family:Inter,sans-serif;color:${T.text};transition:background .5s,color .5s">
  <canvas ref=${R.cv} width=${window.SW || 1280} height=${window.SH || 800} aria-hidden="true" style="position:absolute;inset:0;width:100%;height:100%;pointer-events:none"></canvas>
  <audio ref=${R.sl} src="audio/santa-laugh.mp3" preload="auto"></audio>
  <audio ref=${R.m0} src="audio/jazz-christmas.mp3" preload="metadata" onEnded=${mEnded}></audio>
  <audio ref=${R.m1} src="audio/christmas-music.mp3" preload="metadata" onEnded=${mEnded}></audio>
  <audio ref=${R.m2} src="audio/christmas.mp3" preload="metadata" onEnded=${mEnded}></audio>

  <div style="position:relative;display:flex;gap:20px;height:100%;box-sizing:border-box;padding:24px">

    <nav class="glass tr" aria-label=${this.tr('Menu')} style="${T.glass};width:${navW}px;flex:none;border-radius:24px;display:flex;flex-direction:column;gap:8px;padding:14px 12px;box-sizing:border-box;position:relative;z-index:3;animation:up .7s both">
      <div style="display:flex;align-items:center;gap:12px;height:48px;padding-left:2px">
        <button onClick=${toggleNav} aria-label=${this.tr('Apri o chiudi il menu')} aria-expanded=${navOpenStr} class="nb pop" style="flex:none;width:44px;height:44px;border-radius:14px;border:0;background:transparent;color:${T.text};cursor:pointer;display:flex;align-items:center;justify-content:center;transition:transform .15s">
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d=${menuIcon}/></svg>
        </button>
        <div style="position:relative;flex:none;width:34px;height:34px;border-radius:11px;background:${A.grad};display:flex;align-items:center;justify-content:center;opacity:${navLabelOp};pointer-events:none" class="tr">
          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke=${A.ink} stroke-width="2.2" stroke-linecap="round" aria-hidden="true"><rect x="7" y="3" width="10" height="18" rx="2.5"/><path d="M2 9v6M22 9v6"/></svg>
        </div>
        <span class="tr" style="font:600 17px Sora,sans-serif;white-space:nowrap;opacity:${navLabelOp};pointer-events:none">Twinly</span>
      </div>
      <div style="height:1px;background:${T.line};margin:6px 4px 8px"></div>
      <div style="position:relative;display:flex;flex-direction:column;gap:8px">
        <div aria-hidden="true" style="position:absolute;left:0;right:0;top:0;height:48px;border-radius:15px;background:${T.navOn};border:1px solid ${T.border};box-sizing:border-box;transform:translateY(${navY}px);transition:transform .45s cubic-bezier(.3,1.4,.5,1)"></div>
        ${(navItems).map((n) => html`
          <button onClick=${n.go} aria-current=${n.cur} class="nb" style="position:relative;height:48px;border-radius:15px;border:0;background:transparent;color:${n.fg};cursor:pointer;display:flex;align-items:center;gap:14px;padding:0 14px;font:500 14px Inter,sans-serif;white-space:nowrap;overflow:hidden">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" style="flex:none" aria-hidden="true"><path d=${n.icon}/></svg>
            <span class="tr" style="opacity:${navLabelOp}">${n.label}</span>
            ${n.badge ? html`<span aria-hidden="true" style="position:absolute;left:30px;top:12px;width:8px;height:8px;border-radius:50%;background:#FF4D4D;animation:blink 1s infinite"></span>` : null}
          </button>
        `)}
      </div>
      <div style="flex:1"></div>
      ${xmas ? html`
        <div style="position:relative;display:flex;justify-content:center;padding-bottom:6px">
          <button ref=${R.santa} onClick=${santaClick} aria-label=${this.tr('Babbo Natale: cliccami')} style="width:62px;height:66px;border:0;background:transparent;cursor:pointer;padding:0">
            <svg width="62" height="66" viewBox="0 0 62 66" aria-hidden="true"><path d="M12 30C14 12 28 2 42 6c8 2 12 10 12 18-4-5-9-7-14-6z" fill="#E5383B"/><circle cx="55" cy="26" r="5" fill="#fff"/><circle cx="31" cy="38" r="15" fill="#F6CBA9"/><path d="M14 40c0 14 8 24 17 24s17-10 17-24c-4 5-9 4-11 2-3 3-9 3-12 0-2 2-7 3-11-2z" fill="#fff"/><rect x="9" y="25" width="44" height="10" rx="5" fill="#fff"/><circle cx="25" cy="38" r="2" fill="#2B1B14"/><circle cx="37" cy="38" r="2" fill="#2B1B14"/><circle cx="21" cy="43" r="3" fill="#F39A9A" opacity=".7"/><circle cx="41" cy="43" r="3" fill="#F39A9A" opacity=".7"/><ellipse cx="31" cy="44" rx="4" ry="3" fill="#E89A86"/><path d="M26 49c3 2 7 2 10 0" stroke="#C9BFB8" stroke-width="1.5" fill="none" stroke-linecap="round"/></svg>
          </button>
          ${santaTalk ? html`
            <div style="position:absolute;left:68px;bottom:34px;white-space:nowrap;padding:10px 14px;border-radius:16px 16px 16px 4px;background:#fff;color:#B3141B;font:700 14px Sora,sans-serif;box-shadow:0 10px 30px rgba(0,0,0,0.3);animation:bubble 2.2s both">${this.tr('Oh oh oh! Buon Natale!')}</div>
          ` : null}
        </div>
      ` : null}
      <button onClick=${goSettings} aria-current=${setCur} class="nb" style="height:48px;border-radius:15px;border:1px solid ${setBorder};background:${setBg};color:${setFg};cursor:pointer;display:flex;align-items:center;gap:14px;padding:0 14px;font:500 14px Inter,sans-serif;white-space:nowrap;overflow:hidden">
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" style="flex:none" aria-hidden="true"><circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M4.9 4.9l2.1 2.1M17 17l2.1 2.1M4.9 19.1L7 17M17 7l2.1-2.1"/></svg>
        <span class="tr" style="opacity:${navLabelOp}">${this.tr('Impostazioni')}</span>
      </button>
    </nav>

    <main style="flex:1;display:flex;flex-direction:column;gap:18px;min-width:0">
      <header style="display:flex;align-items:center;justify-content:space-between;height:52px;flex:none;animation:up .7s .05s both">
        <div style="display:flex;align-items:baseline;gap:14px;min-width:0;flex:1 1 auto;overflow:hidden">
          <h1 style="margin:0;font:600 30px Sora,sans-serif;letter-spacing:-0.5px;flex:none">${pageTitle}</h1>
          <span style="font-size:14px;color:${T.sub};white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${pageSub}</span>
        </div>
        ${xmas ? html`
          <div class="glass" role="group" aria-label=${this.tr('Musica del tema natalizio')} style="${T.glass};flex:none;display:flex;align-items:center;gap:10px;height:52px;width:440px;box-sizing:border-box;padding:0 14px 0 6px;border-radius:999px;position:relative;overflow:hidden;margin:0 14px">
            <div ref=${R.disc} aria-hidden="true" style="flex:none;width:40px;height:40px;border-radius:50%;background:radial-gradient(circle,#E5383B 0 7px,#1B1B1B 7.5px 9px,#2A2A2A 9.5px 11px,#161616 11.5px 14px,#262626 14.5px 16px,#111 16.5px);box-shadow:0 4px 12px rgba(0,0,0,0.4),inset 0 0 0 1px rgba(255,255,255,0.12);display:flex;align-items:center;justify-content:center">
              <svg width="10" height="10" viewBox="0 0 24 24"><path d="M12 2l2.9 6.3 6.9.7-5.2 4.6 1.5 6.8L12 16.9 5.9 20.4l1.5-6.8L2.2 9l6.9-.7z" fill="#FFC94D"/></svg>
            </div>
            <div style="flex:1;min-width:0;display:flex;flex-direction:column;gap:3px">
              <span style="font:600 13px Sora,sans-serif;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">${mTitle}</span>
              <div style="display:flex;align-items:center;gap:7px;font-size:11px;color:${T.label};white-space:nowrap">
                <span aria-hidden="true" style="display:flex;align-items:flex-end;gap:2px;height:10px">
                  <span ref=${R.eq0} style="width:2px;height:3px;border-radius:1px;background:#FFC94D"></span><span ref=${R.eq1} style="width:2px;height:3px;border-radius:1px;background:#3DDC84"></span><span ref=${R.eq2} style="width:2px;height:3px;border-radius:1px;background:#FF4D4D"></span><span ref=${R.eq3} style="width:2px;height:3px;border-radius:1px;background:#6FD3FF"></span>
                </span>
                <span style="overflow:hidden;text-overflow:ellipsis">${mArtist} · ${mTime}</span>
              </div>
            </div>
            <button onClick=${mToggle} aria-label=${mPlayLabel} class="pop" style="flex:none;width:36px;height:36px;border-radius:50%;border:0;background:${A.grad};color:${A.ink};cursor:pointer;display:flex;align-items:center;justify-content:center;transition:transform .15s;box-shadow:0 4px 14px ${A.shadow}">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d=${mPlayIcon}/></svg>
            </button>
            <button onClick=${mNext} aria-label=${this.tr('Brano successivo')} class="pop nb" style="flex:none;width:32px;height:32px;border-radius:50%;border:0;background:transparent;color:${T.text};cursor:pointer;display:flex;align-items:center;justify-content:center;transition:transform .15s">
              <svg width="15" height="15" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="M5 5l10 7-10 7zM17 5h2.5v14H17z"/></svg>
            </button>
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke=${T.sub} stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="flex:none"><path d=${mVolIcon}/></svg>
            <input type="range" min="0" max="100" step="1" value=${mVol} onInput=${mVolChange} aria-label=${this.tr('Volume musica')} style="flex:none;width:64px;accent-color:${A.c}" />
            <div aria-hidden="true" style="position:absolute;left:0;bottom:0;height:3px;width:${mPct}%;background:linear-gradient(90deg,#3DDC84,#FFC94D,#FF4D4D);transition:width 1s linear;pointer-events:none"></div>
          </div>
        ` : null}
        <div style="display:flex;align-items:center;gap:10px;flex:none">
          ${rec ? html`
            <div class="glass" style="${T.glass};display:flex;align-items:center;gap:8px;height:40px;padding:0 14px;border-radius:999px;font-size:13px;color:#FF6B6B"><span style="width:9px;height:9px;border-radius:50%;background:#FF4D4D;animation:blink 1s infinite"></span>REC ${recTime}</div>
          ` : null}
          <div class="glass" style="${T.glass};display:flex;align-items:center;gap:10px;height:40px;padding:0 16px;border-radius:999px;font-size:13px">
            <span aria-hidden="true" style="width:9px;height:9px;border-radius:50%;background:${dot};color:${dot};animation:pulse 1.8s ease-out infinite"></span>
            <span>${statusText}</span>
            
          </div>
        </div>
      </header>

      ${pgHome ? html`
        <div style="flex:1;display:flex;flex-direction:column;gap:18px;min-height:0">
          <div style="flex:1;display:flex;gap:18px;min-height:0">
            <div ref=${R.card} style="flex:1.75;display:flex;min-width:0;will-change:transform">
              <section class="glass" style="${T.glass};border-radius:30px;flex:1;display:flex;padding:32px 36px;gap:24px;position:relative;animation:up .8s .1s both">
                ${xmas ? html`
                  <svg aria-hidden="true" viewBox="0 0 700 26" preserveAspectRatio="none" style="position:absolute;left:14px;top:-9px;width:calc(100% - 28px);height:24px"><path d="M0 18C10 6 30 4 48 9c14-9 40-8 52 1 18-8 44-6 58 2 16-9 46-9 60 0 14-6 40-7 56 2 18-9 44-8 58 0 16-7 42-6 58 2 14-8 40-8 56 0 18-8 46-7 60 1 14-7 38-6 52 1 16-8 44-8 60 0 14-6 34-5 42 2v8H0z" fill="#fff"/></svg>
                  <svg aria-hidden="true" width="120" height="96" viewBox="0 0 120 96" style="position:absolute;right:-18px;top:-30px;transform:rotate(12deg)"><path d="M60 50C44 30 24 34 8 22c6 14 2 26 14 34-8 6-10 12-6 20 14-8 28-6 44-26z" fill="#2FA84F"/><path d="M60 50c16-20 36-16 52-28-6 14-2 26-14 34 8 6 10 12 6 20-14-8-28-6-44-26z" fill="#22913F"/><circle cx="52" cy="54" r="9" fill="#E5383B"/><circle cx="68" cy="56" r="9" fill="#D62828"/><circle cx="60" cy="68" r="9" fill="#F04747"/><circle cx="49" cy="51" r="3" fill="#fff" opacity=".6"/></svg>
                  <div ref=${R.orn1} aria-hidden="true" style="position:absolute;left:57%;top:-2px;transform-origin:top center">
                    <div style="width:2px;height:58px;background:${T.sub};margin:0 auto;opacity:.6"></div>
                    <svg width="46" height="52" viewBox="0 0 46 52"><rect x="17" y="0" width="12" height="8" rx="2" fill="#E8B83A"/><circle cx="23" cy="29" r="21" fill="#E5383B"/><path d="M4 22c12 6 26 6 38 0M3 32c13 6 27 6 40 0M8 42c10 4 20 4 30 0" stroke="#fff" stroke-width="4" fill="none" stroke-linecap="round"/><circle cx="15" cy="20" r="4" fill="#fff" opacity=".55"/></svg>
                  </div>
                  <div ref=${R.orn2} aria-hidden="true" style="position:absolute;left:65%;top:-2px;transform-origin:top center">
                    <div style="width:2px;height:28px;background:${T.sub};margin:0 auto;opacity:.6"></div>
                    <svg width="40" height="40" viewBox="0 0 24 24"><path d="M12 2l2.9 6.3 6.9.7-5.2 4.6 1.5 6.8L12 16.9 5.9 20.4l1.5-6.8L2.2 9l6.9-.7z" fill="#FFC94D" stroke="#E8A317" stroke-width=".8" stroke-linejoin="round"/></svg>
                  </div>
                ` : null}
                <div style="flex:1;display:flex;flex-direction:column;justify-content:center;gap:16px;min-width:0;position:relative">
                  <span style="font-size:12px;letter-spacing:1.4px;text-transform:uppercase;color:${A.label};font-weight:600">${eyebrow}</span>
                  <h2 style="margin:0;font:600 36px/1.1 Sora,sans-serif;letter-spacing:-1px;white-space:pre-line">${headline}</h2>
                  <p style="margin:0;font-size:15px;line-height:1.5;color:${T.sub};max-width:360px">${heroText}</p>
                  <div style="display:flex;align-items:center;gap:14px;margin-top:8px">
                    <button onPointerDown=${holdDown} onPointerUp=${holdUp} onPointerLeave=${holdUp} onKeyDown=${holdKey} onKeyUp=${holdKeyUp} onClick=${btnClick} style="position:relative;overflow:hidden;width:250px;height:54px;border-radius:999px;border:0;background:${btnBg};color:${btnFg};font:600 15px Inter,sans-serif;cursor:pointer;box-shadow:0 10px 30px ${A.shadow};transform:scale(${btnScale});transition:transform .3s cubic-bezier(.3,1.7,.5,1),background .45s,color .45s;user-select:none;touch-action:none">
                      <span ref=${R.fill} aria-hidden="true" style="position:absolute;left:0;top:0;bottom:0;width:0%;background:rgba(255,255,255,0.38)"></span>
                      ${btnShine ? html`<span aria-hidden="true" style="position:absolute;top:0;bottom:0;left:0;width:40%;background:linear-gradient(90deg,transparent,rgba(255,255,255,0.45),transparent);animation:shine 3.2s ease-in-out infinite"></span>` : null}
                      ${burst ? html`<span aria-hidden="true" style="position:absolute;left:50%;top:50%;width:80px;height:80px;margin:-40px 0 0 -40px;border-radius:50%;border:3px solid #fff;animation:burst .7s ease-out both"></span>` : null}
                      <span style="position:relative;display:inline-flex;align-items:center;justify-content:center;gap:10px">
                        ${starting ? html`<span aria-hidden="true" style="width:16px;height:16px;border-radius:50%;border:2px solid currentColor;border-right-color:transparent;animation:spin .7s linear infinite"></span>` : null}
                        ${btnLabel}
                      </span>
                    </button>
                    <span style="font-size:12px;color:${T.label};max-width:120px;line-height:1.35">${btnHint}</span>
                  </div>
                </div>
                <div ref=${R.phone} aria-hidden="true" style="width:190px;flex:none;display:flex;align-items:center;justify-content:center;position:relative;will-change:transform">
                  ${radar ? html`
                    <div style="position:absolute;width:180px;height:180px;border-radius:50%;border:2px solid ${A.c};animation:ring 2.6s ease-out infinite"></div>
                    <div style="position:absolute;width:180px;height:180px;border-radius:50%;border:2px solid ${A.c};animation:ring 2.6s ease-out 1.3s infinite"></div>
                  ` : null}
                  <div style="position:relative">
                    <div style="width:160px;height:326px;border-radius:38px;padding:8px;background:${T.phoneRim};box-shadow:0 30px 60px rgba(0,0,0,0.35);box-sizing:border-box">
                      <div style="width:100%;height:100%;border-radius:31px;background:linear-gradient(170deg,#2A211C,#0E0C0B);position:relative;overflow:hidden;display:flex;align-items:center;justify-content:center">
                        <div style="position:absolute;top:10px;left:50%;transform:translateX(-50%);width:60px;height:18px;border-radius:999px;background:#000"></div>
                        <div style="width:110px;height:110px;border-radius:50%;background:${phoneGlow};filter:blur(30px);opacity:${phoneGlowOp};position:absolute;transition:opacity .6s,background .6s"></div>
                        ${isLive ? html`<div style="position:absolute;top:38px;left:50%;transform:translateX(-50%);padding:3px 8px;border-radius:999px;background:#E5383B;color:#fff;font:700 10px Inter,sans-serif;letter-spacing:1px">LIVE</div>` : null}
                        <svg width="44" height="44" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="1.6" stroke-linecap="round" style="position:relative"><path d="M5 17H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2h-1"/><path d="M12 15l5 6H7z"/></svg>
                      </div>
                    </div>
                    ${xmas ? html`
                      <svg width="92" height="76" viewBox="0 0 96 78" style="position:absolute;left:-28px;top:-36px;transform:rotate(-20deg)"><path d="M14 58C18 30 40 8 62 10c14 1 24 14 26 30-8-8-16-12-24-10 2 10 0 20-6 28z" fill="#E5383B"/><path d="M62 10c14 1 24 14 26 30-8-8-16-12-24-10z" fill="#C81D25"/><rect x="6" y="52" width="62" height="18" rx="9" fill="#fff"/><circle cx="88" cy="42" r="8" fill="#fff"/></svg>
                    ` : null}
                  </div>
                </div>
              </section>
            </div>

            <div ref=${R.side} style="flex:1;display:flex;flex-direction:column;gap:18px;min-width:0;will-change:transform">
              <section class="glass" style="${T.glass};border-radius:26px;padding:22px;display:flex;flex-direction:column;gap:14px;animation:up .8s .18s both">
                <h3 style="margin:0;font:600 16px Sora,sans-serif">${this.tr('Sessione')}</h3>
                <div style="display:flex;align-items:center;gap:14px">
                  <div style="width:48px;height:48px;border-radius:16px;background:${T.well};border:1px solid ${T.border};display:flex;align-items:center;justify-content:center;color:${sessColor}"><svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><rect x="7" y="2" width="10" height="20" rx="2.5"/><path d="M11 18h2"/></svg></div>
                  <div style="display:flex;flex-direction:column;gap:3px;min-width:0">
                    <span style="font:600 16px Sora,sans-serif">${sessTitle}</span>
                    <span style="font-size:13px;color:${T.sub}">${sessSub}</span>
                  </div>
                </div>
                <div style="display:flex;justify-content:space-between;padding-top:12px;border-top:1px solid ${T.line};font-size:13px"><span style="color:${T.label}">${this.tr('Durata')}</span><span style="font:600 14px Sora,sans-serif">${sessTime}</span></div>
              </section>
              <section class="glass" style="${T.glass};border-radius:26px;padding:22px;display:flex;flex-direction:column;gap:12px;flex:1;animation:up .8s .24s both">
                <h3 style="margin:0;font:600 16px Sora,sans-serif">${this.tr('Azioni rapide')}</h3>
                ${(quick).map((q) => html`
                  <button onClick=${q.act} class="nb pop" style="display:flex;align-items:center;gap:12px;height:50px;padding:0 14px;border-radius:16px;border:1px solid ${T.border};background:${q.bg};color:${q.fg};font:500 14px Inter,sans-serif;cursor:pointer;opacity:${q.op};transition:transform .15s,background .3s">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d=${q.icon}/></svg>
                    <span style="flex:1;text-align:left">${q.label}</span>
                    <span style="font-size:12px;color:${T.label}">${q.note}</span>
                  </button>
                `)}
              </section>
            </div>
          </div>

          <div ref=${R.stats} style="display:grid;grid-template-columns:repeat(${statCols},minmax(0,1fr));gap:14px;flex:none;will-change:transform">
            ${(stats).map((st) => html`
              <div class="glass" style="${T.glass};border-radius:22px;padding:15px 18px;animation:up .7s ${st.delay}s both">
                <div style="font-size:12px;color:${T.label}">${st.label}</div>
                <div style="font:600 20px Sora,sans-serif;margin-top:5px;color:${st.color}">${st.value}</div>
                <div style="font-size:11px;color:${T.label};margin-top:2px">${st.note}</div>
              </div>
            `)}
          </div>
        </div>
      ` : null}

      ${pgDev ? html`
        <div style="flex:1;display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:18px;min-height:0;align-content:start">
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:16px;animation:up .6s both">
            <h3 style="margin:0;font:600 18px Sora,sans-serif">${this.tr('Dispositivi')}</h3>
            ${isLive ? html`
              <div style="display:flex;align-items:center;gap:14px;padding:14px;border-radius:18px;background:${T.well};border:1px solid ${T.border}">
                <div style="width:44px;height:44px;border-radius:14px;background:${A.grad};display:flex;align-items:center;justify-content:center;color:${A.ink}"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><rect x="7" y="2" width="10" height="20" rx="2.5"/></svg></div>
                <div style="flex:1"><div style="font:600 15px Sora,sans-serif">iPhone</div><div style="font-size:13px;color:${T.sub}">${this.tr('Connesso ora')} · ${sessTime}${this.state.srv.remote ? ' · ' + this.state.srv.remote : ''}</div></div>
                <button onClick=${stopNow} class="pop" style="height:38px;padding:0 16px;border-radius:999px;border:1px solid ${T.border};background:${T.chip};color:${T.text};font:500 13px Inter,sans-serif;cursor:pointer">${this.tr('Disconnetti')}</button>
              </div>
            ` : null}
            ${notLive ? html`
              <div style="display:flex;flex-direction:column;align-items:center;gap:10px;padding:34px 20px;border-radius:20px;border:1px dashed ${T.border};text-align:center">
                <svg width="34" height="34" viewBox="0 0 24 24" fill="none" stroke=${T.sub} stroke-width="1.6" stroke-linecap="round" aria-hidden="true"><rect x="7" y="2" width="10" height="20" rx="2.5"/><path d="M11 18h2"/></svg>
                <span style="font:600 15px Sora,sans-serif">${this.tr('Nessun dispositivo collegato')}</span>
                <span style="font-size:13px;color:${T.sub};max-width:300px;line-height:1.5">${this.tr('Il primo iPhone che si collega compare qui, e puoi decidere se fidarti sempre di lui.')}</span>
              </div>
            ` : null}
          </section>
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:6px;animation:up .6s .08s both">
            <h3 style="margin:0 0 8px;font:600 18px Sora,sans-serif">${this.tr('Sicurezza')}</h3>
            ${(devToggles).map((t) => html`
              <div style="display:flex;align-items:center;justify-content:space-between;gap:12px;min-height:58px;border-bottom:1px solid ${T.line}">
                <div><div style="font-size:14px">${t.label}</div><div style="font-size:12px;color:${T.label};margin-top:2px">${t.note}</div></div>
                <button onClick=${t.flip} aria-label=${t.label} aria-pressed=${t.on} style="flex:none;width:50px;height:30px;border-radius:999px;border:0;cursor:pointer;padding:3px;background:${t.bg};display:flex;transition:background .3s"><span style="width:24px;height:24px;border-radius:50%;background:#fff;box-shadow:0 2px 6px rgba(0,0,0,0.3);transform:translateX(${t.knob}px);transition:transform .3s cubic-bezier(.3,1.5,.5,1)"></span></button>
              </div>
            `)}
            ${pinOn ? html`
              <div style="margin-top:12px;font-size:13px;color:${T.sub};line-height:1.5">${this.tr('Alla connessione il PC mostra un codice di 4 cifre da inserire sull\'iPhone.')}</div>
            ` : null}
          </section>
        </div>
      ` : null}

      ${pgRec ? html`
        <div style="flex:1;display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:18px;min-height:0;align-content:start">
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:16px;animation:up .6s both">
            <h3 style="margin:0;font:600 18px Sora,sans-serif">${this.tr('Registra lo schermo')}</h3>
            <p style="margin:0;font-size:14px;line-height:1.5;color:${T.sub}">${this.tr('Salva in MP4 quello che arriva dall\'iPhone, con l\'audio.')}</p>
            <button onClick=${recToggle} class="pop" style="display:flex;align-items:center;justify-content:center;gap:10px;height:52px;border-radius:999px;border:0;background:${recBtnBg};color:#fff;font:600 15px Inter,sans-serif;cursor:pointer;opacity:${recOp};transition:transform .15s,background .3s">
              <span style="width:12px;height:12px;border-radius:${recShape};background:#fff;transition:border-radius .3s"></span>${recLabel}
            </button>
            <span style="font-size:12px;color:${T.label};text-align:center">${recHint}</span>
            <div style="display:flex;align-items:center;justify-content:space-between;padding-top:14px;border-top:1px solid ${T.line}">
              <div><div style="font-size:12px;color:${T.label}">${this.tr('Cartella')}</div><div style="font-size:14px;margin-top:3px">${this.tr('Video\\Twinly')}</div></div>
              <button onClick=${openVideos} class="pop nb" style="height:38px;padding:0 16px;border-radius:999px;border:1px solid ${T.border};background:${T.chip};color:${T.text};font:500 13px Inter,sans-serif;cursor:pointer">${this.tr('Apri cartella')}</button>
            </div>
          </section>
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:10px;animation:up .6s .08s both">
            <h3 style="margin:0 0 6px;font:600 18px Sora,sans-serif">${this.tr('Registrazioni e screenshot')}</h3>
            ${(recList).map((r) => html`
              <div onClick=${r.open} title=${this.tr('Apri')} style="display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:16px;background:${T.well};border:1px solid ${T.border};animation:up .4s both;cursor:pointer">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke=${A.c} stroke-width="1.9" stroke-linecap="round" aria-hidden="true"><path d=${r.icon}/></svg>
                <div style="flex:1"><div style="font-size:14px">${r.label}</div><div style="font-size:12px;color:${T.label}">${r.meta}</div></div>
              </div>
            `)}
            ${recEmpty ? html`
              <div style="padding:34px 20px;border-radius:20px;border:1px dashed ${T.border};text-align:center;font-size:13px;color:${T.sub};line-height:1.5">${this.tr('Ancora niente qui. Le registrazioni e gli screenshot che fai compaiono in questa lista.')}</div>
            ` : null}
          </section>
        </div>
      ` : null}

      ${pgDiag ? html`
        <div style="flex:1;display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:18px;min-height:0;align-content:start">
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:8px;animation:up .6s both">
            <div style="display:flex;align-items:center;justify-content:space-between;margin-bottom:8px">
              <h3 style="margin:0;font:600 18px Sora,sans-serif">${this.tr('Controlli')}</h3>
              <button onClick=${runDiag} class="pop" style="height:40px;padding:0 18px;border-radius:999px;border:0;background:${A.grad};color:${A.fg};font:600 13px Inter,sans-serif;cursor:pointer;transition:transform .15s">${diagBtn}</button>
            </div>
            ${(checks).map((c) => html`
              <div style="display:flex;align-items:center;gap:12px;height:50px;border-bottom:1px solid ${T.line}">
                <span style="width:26px;height:26px;border-radius:50%;display:flex;align-items:center;justify-content:center;background:${c.bg};color:${c.fg};font-size:13px;font-weight:700;flex:none">
                  ${c.spin ? html`<span style="width:14px;height:14px;border-radius:50%;border:2px solid currentColor;border-right-color:transparent;animation:spin .6s linear infinite"></span>` : null}${c.mark}
                </span>
                <span style="flex:1;font-size:14px">${c.label}</span>
                <span style="font-size:12px;color:${T.label}">${c.state}</span>
              </div>
            `)}
          </section>
          <section class="glass" style="${T.glass};border-radius:28px;padding:26px;display:flex;flex-direction:column;gap:14px;animation:up .6s .08s both">
            <h3 style="margin:0;font:600 18px Sora,sans-serif">${this.tr('Per avere meno ritardo')}</h3>
            ${(tips).map((tp) => html`
              <div style="display:flex;gap:12px;font-size:14px;line-height:1.5"><span style="flex:none;width:24px;height:24px;border-radius:8px;background:${T.well};border:1px solid ${T.border};display:flex;align-items:center;justify-content:center;font:600 12px Sora,sans-serif;color:${A.label}">${tp.n}</span><span>${tp.t}</span></div>
            `)}
          </section>
        </div>
      ` : null}

      ${pgSet ? html`
        <div style="flex:1;display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:18px;min-height:0;align-content:start">
          <section class="glass" style="${T.glass};border-radius:28px;padding:24px;display:flex;flex-direction:column;gap:14px;animation:up .6s both">
            <h3 style="margin:0;font:600 17px Sora,sans-serif">${this.tr('Ricezione')}</h3>
            <div style="display:flex;flex-direction:column;gap:8px">
              <label for="rname" style="font-size:12px;color:${T.label}">${this.tr('Nome sull\'iPhone')}</label>
              <input id="rname" value=${nameVal} onInput=${nameInput} maxlength="40" style="height:42px;border-radius:14px;border:1px solid ${T.border};background:${T.well};color:${T.text};padding:0 14px;font:500 14px Inter,sans-serif;outline:none" />
            </div>
            <div style="display:flex;flex-direction:column;gap:8px">
              <span style="font-size:12px;color:${T.label}">${this.tr('Risoluzione')}</span>
              <div style="display:flex;gap:4px;padding:4px;border-radius:999px;background:${T.well};border:1px solid ${T.border}">
                ${(resOptions).map((o) => html`
                  <button onClick=${o.pick} class="tr" style="flex:1;height:34px;border-radius:999px;border:0;cursor:pointer;font:600 13px Inter,sans-serif;background:${o.bg};color:${o.fg}">${o.label}</button>
                `)}
              </div>
            </div>
            <div style="display:flex;flex-direction:column;gap:8px">
              <span style="font-size:12px;color:${T.label}">${this.tr('Frame rate')}</span>
              <div style="display:flex;gap:4px;padding:4px;border-radius:999px;background:${T.well};border:1px solid ${T.border}">
                ${(fpsOptions).map((o) => html`
                  <button onClick=${o.pick} class="tr" style="flex:1;height:34px;border-radius:999px;border:0;cursor:pointer;font:600 13px Inter,sans-serif;background:${o.bg};color:${o.fg}">${o.label}</button>
                `)}
              </div>
            </div>
            <div style="display:flex;flex-direction:column">
              ${(rxToggles).map((t) => html`
                <div style="display:flex;align-items:center;justify-content:space-between;height:46px;border-bottom:1px solid ${T.line}">
                  <span style="font-size:14px">${t.label}</span>
                  <button onClick=${t.flip} aria-label=${t.label} aria-pressed=${t.on} style="width:50px;height:30px;border-radius:999px;border:0;cursor:pointer;padding:3px;background:${t.bg};display:flex;transition:background .3s"><span style="width:24px;height:24px;border-radius:50%;background:#fff;box-shadow:0 2px 6px rgba(0,0,0,0.3);transform:translateX(${t.knob}px);transition:transform .3s cubic-bezier(.3,1.5,.5,1)"></span></button>
                </div>
              `)}
            </div>
          </section>

          <section class="glass" style="${T.glass};border-radius:28px;padding:24px;display:flex;flex-direction:column;gap:14px;animation:up .6s .06s both">
            <h3 style="margin:0;font:600 17px Sora,sans-serif">${this.tr('Aspetto')}</h3>
            <div style="display:flex;gap:4px;padding:4px;border-radius:999px;background:${T.well};border:1px solid ${T.border}">
              ${(themeOptions).map((o) => html`
                <button onClick=${o.pick} class="tr" style="flex:1;height:34px;border-radius:999px;border:0;cursor:pointer;font:600 13px Inter,sans-serif;background:${o.bg};color:${o.fg}">${o.label}</button>
              `)}
            </div>
            <div style="display:flex;flex-direction:column;gap:8px">
              <span style="font-size:12px;color:${T.label}">${this.tr('Colore')}</span>
              <div style="display:flex;gap:12px;align-items:center">
                ${(swatches).map((w) => html`
                  <button onClick=${w.pick} aria-label=${w.label} aria-pressed=${w.on} class="pop" style="width:32px;height:32px;border-radius:50%;cursor:pointer;background:${w.grad};border:3px solid ${w.ring};opacity:${w.op};transition:transform .15s,opacity .3s"></button>
                `)}
              </div>
              <span style="font-size:12px;color:${T.label}">${swatchNote}</span>
            </div>
            <div style="display:flex;flex-direction:column">
              ${(lookToggles).map((t) => html`
                <div style="display:flex;align-items:center;justify-content:space-between;height:44px;border-bottom:1px solid ${T.line}">
                  <span style="font-size:14px">${t.label}</span>
                  <button onClick=${t.flip} aria-label=${t.label} aria-pressed=${t.on} style="width:50px;height:30px;border-radius:999px;border:0;cursor:pointer;padding:3px;background:${t.bg};display:flex;transition:background .3s"><span style="width:24px;height:24px;border-radius:50%;background:#fff;box-shadow:0 2px 6px rgba(0,0,0,0.3);transform:translateX(${t.knob}px);transition:transform .3s cubic-bezier(.3,1.5,.5,1)"></span></button>
                </div>
              `)}
            </div>
            <div style="display:flex;flex-direction:column;gap:8px">
              <div style="display:flex;justify-content:space-between;font-size:12px"><label for="plx" style="color:${T.label}">${this.tr('Movimento col mouse (parallax)')}</label><span style="font-weight:600">${plxVal}%</span></div>
              <input id="plx" type="range" min="0" max="100" step="25" value=${plxVal} onInput=${plxChange} style="accent-color:${A.c}" />
              <div style="display:flex;justify-content:space-between">
                ${(plxStops).map((ps) => html`
                  <button onClick=${ps.pick} style="border:0;background:transparent;padding:2px 0;cursor:pointer;font:500 11px Inter,sans-serif;color:${ps.fg}">${ps.label}</button>
                `)}
              </div>
            </div>
          </section>

          <section class="glass" style="${T.glass};border-radius:28px;padding:24px;display:flex;flex-direction:column;gap:14px;animation:up .6s .12s both">
            <h3 style="margin:0;font:600 17px Sora,sans-serif">${this.tr('Suoni e sistema')}</h3>
            <div style="display:flex;align-items:center;justify-content:space-between;height:46px;border-bottom:1px solid ${T.line}">
              <label for="lang" style="font-size:14px">${this.tr('Lingua')}</label>
              <select id="lang" value=${this.state.lang} onChange=${(e) => { this.sfx('tap'); this.setState({ lang: e.target.value }); }} style="height:34px;border-radius:12px;border:1px solid ${T.border};background:${T.well};color:${T.text};padding:0 10px;font:500 13px Inter,sans-serif;outline:none;cursor:pointer">
                ${window.TWINLY_LANGS.map(([code, label]) => html`<option value=${code} style="color:#111">${label}</option>`)}
              </select>
            </div>
            <div style="display:flex;flex-direction:column">
              ${(sysToggles).map((t) => html`
                <div style="display:flex;align-items:center;justify-content:space-between;height:46px;border-bottom:1px solid ${T.line}">
                  <span style="font-size:14px">${t.label}</span>
                  <button onClick=${t.flip} aria-label=${t.label} aria-pressed=${t.on} style="width:50px;height:30px;border-radius:999px;border:0;cursor:pointer;padding:3px;background:${t.bg};display:flex;transition:background .3s"><span style="width:24px;height:24px;border-radius:50%;background:#fff;box-shadow:0 2px 6px rgba(0,0,0,0.3);transform:translateX(${t.knob}px);transition:transform .3s cubic-bezier(.3,1.5,.5,1)"></span></button>
                </div>
              `)}
            </div>
            <div style="display:flex;flex-direction:column;gap:8px">
              <div style="display:flex;justify-content:space-between;font-size:12px"><label for="vol" style="color:${T.label}">${this.tr('Volume effetti')}</label><span style="font-weight:600">${volVal}%</span></div>
              <input id="vol" type="range" min="0" max="100" step="5" value=${volVal} onInput=${volChange} style="accent-color:${A.c}" />
            </div>
            <button onClick=${testSound} class="pop nb" style="height:42px;border-radius:999px;border:1px solid ${T.border};background:${T.chip};color:${T.text};font:500 13px Inter,sans-serif;cursor:pointer;transition:transform .15s">${this.tr('Prova i suoni')}</button>
            <div style="display:flex;flex-direction:column;gap:8px;padding-top:6px;border-top:1px solid ${T.line}">
              <div style="display:flex;justify-content:space-between;font-size:12px"><span style="color:${T.label}">${this.tr('Versione')}</span><span style="font-weight:600">Twinly ${this.state.srv.app || ''}</span></div>
              ${this.state.srv.update ? html`<button onClick=${() => { if ((this.state.srv.updating ?? -1) >= 0) return; this.sfx('tap'); this.api('update', {}); }} class="pop" style="height:42px;border-radius:999px;border:0;background:${A.grad};color:${A.fg};font:600 13px Inter,sans-serif;cursor:pointer">${(this.state.srv.updating ?? -1) > 100 ? this.tr('Installazione…') : (this.state.srv.updating ?? -1) >= 0 ? this.tr('Download… {x}%', this.state.srv.updating) : this.tr('Aggiorna a {x}', this.state.srv.update)}</button>` : html`<button onClick=${async () => { if (this.state.checking) return; this.sfx('tap'); this.setState({ checking: true }); const r = await this.api('checkupdate', {}); this.setState({ checking: false }); if (r && r.ok === false) this.say(this.tr(r.error || 'Impossibile controllare gli aggiornamenti')); else if (r && !r.update) this.say(this.tr('Hai già la versione più recente')); this.poll && this.poll(); }} class="pop nb" style="height:42px;border-radius:999px;border:1px solid ${T.border};background:${T.chip};color:${T.text};font:500 13px Inter,sans-serif;cursor:pointer">${this.state.checking ? this.tr('Controllo…') : this.tr('Controlla aggiornamenti')}</button>`}
            </div>
          </section>
        </div>
      ` : null}
    </main>
  </div>

  ${xmas ? html`
    <div aria-hidden="true" style="position:absolute;left:0;top:0;width:100%;height:120px;pointer-events:none;z-index:4">
      <svg width="100%" height="120" viewBox="0 0 1280 120" preserveAspectRatio="none" style="position:absolute;left:0;top:0"><path d=${wire} stroke=${T.wire} stroke-width="1.5" fill="none" vector-effect="non-scaling-stroke"/></svg>
      ${(bulbs).map((b) => html`
        <div style="position:absolute;left:${b.x * (window.SW || 1280) / 1280}px;top:${b.y}px;width:8px;height:11px;border-radius:50% 50% 45% 45%;background:${b.c};box-shadow:0 0 10px 2px ${b.c};animation:twinkle ${b.d}s ease-in-out ${b.delay}s infinite"></div>
      `)}
    </div>
  ` : null}

  ${flash ? html`
    <div aria-hidden="true" style="position:absolute;inset:0;background:#fff;pointer-events:none;z-index:8;animation:flash .35s ease-out both"></div>
  ` : null}
  ${toastOn ? html`
    <div role="status" class="glass" style="${T.glass};position:absolute;left:50%;bottom:30px;z-index:9;padding:12px 20px;border-radius:999px;font:500 14px Inter,sans-serif;white-space:nowrap;animation:toast 2.4s both">${toast}</div>
  ` : null}
</div>`;
  }
}

render(html`<${App} />`, document.getElementById('app'));
