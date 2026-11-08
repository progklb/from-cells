/* From Cells devlog.
 * The swimming cell is a small port of the game's CellSpine (Assets/Game/Code/Stages/Cell/CellSpine.cs):
 * a body that curls into turns, ripples as it swims, and gives where it's knocked. */
(() => {
  "use strict";
  const reduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const lerp = (a, b, t) => a + (b - a) * t;
  const invLerp = (a, b, v) => clamp((v - a) / (b - a), 0, 1);
  const deltaAngle = (a, b) => { let d = (b - a) % (Math.PI * 2); if (d > Math.PI) d -= Math.PI * 2; if (d < -Math.PI) d += Math.PI * 2; return d; };

  // ------------------------------------------------------------------ spring + spine
  class Spring {
    constructor() { this.value = 0; this.velocity = 0; }
    update(target, stiffness, damping, dt) {
      const n = clamp(Math.ceil(dt / (1 / 60)), 1, 4), step = dt / n;
      for (let i = 0; i < n; i++) {
        this.velocity += (target - this.value) * stiffness * step;
        this.velocity *= Math.max(0, 1 - damping * step);
        this.value += this.velocity * step;
      }
    }
  }

  class Spine {
    constructor() { this.curl = new Spring(); this.kink = new Spring(); this.swim = 0; this.phase = 0; this.half = 1; this.flex = 0; }
    fit(half, length) { this.half = half; this.flex = lerp(0.2, 1, invLerp(1, 2, length)); }
    tick(dt, turnRate, speed01) {
      const target = clamp(turnRate * 0.18 * this.flex, -0.5, 0.5);
      this.curl.update(target, 38, 5, dt);
      this.kink.update(0, 38 * 1.4, 5, dt);
      this.curl.value = clamp(this.curl.value, -0.62, 0.62);
      this.kink.value = clamp(this.kink.value, -0.35, 0.35);
      this.swim += clamp(0.07 * this.flex * speed01 - this.swim, -dt * 0.3, dt * 0.3);
      this.phase += dt * (4 + 7 * speed01);
    }
    knock(lx, lvy, strength) {
      const u = clamp(lx / this.half, -1, 1), side = lvy * 4 * this.flex * strength;
      this.curl.velocity += side * (u * u - 1 / 3);
      this.kink.velocity += side * (u * u * u - 0.6 * u);
    }
    offset(u) {
      const wave = this.swim * lerp(0.35, 1, (1 - u) * 0.5) * Math.sin(2.6 * u + this.phase);
      return this.half * (this.curl.value * (u * u - 1 / 3) + this.kink.value * (u * u * u - 0.6 * u)) + wave;
    }
    /** Maps an unbent body point onto the bent body. Returns [x, y, angle]. */
    map(x, y) {
      const u = x / this.half, h = 0.02;
      const angle = Math.atan((this.offset(u + h) - this.offset(u - h)) / (2 * h * this.half));
      const s = Math.sin(angle), c = Math.cos(angle);
      return [x - y * s, this.offset(u) + y * c, angle];
    }
  }

  // ------------------------------------------------------------------ the cell
  const GIRTH = [0.75, 1, 1, 0.9, 0.6];
  const girthAt = a => { const x = clamp(a, 0, 1) * 4, i = Math.min(Math.floor(x), 3); return lerp(GIRTH[i], GIRTH[i + 1], x - i); };

  class Cell {
    constructor(length) {
      this.spine = new Spine();
      this.x = 0; this.y = 0; this.vx = 0; this.vy = 0; this.heading = 0; this.spin = 0; this.lastHeading = 0;
      this.time = 0;
      this.setLength(length);
    }
    setLength(length) {
      this.length = length;
      this.rx = Math.pow(length, 0.75);
      this.ry = Math.pow(length, -0.25);
      this.spine.fit(this.rx, length);
    }
    rim(along, side) {
      const a = along * Math.PI * side;
      return [Math.cos(a) * this.rx, Math.sin(a) * this.ry * girthAt(along)];
    }
    update(dt, tx, ty, maxSpeed) {
      this.time += dt;
      const dx = tx - this.x, dy = ty - this.y, dist = Math.hypot(dx, dy);
      const want = dist > 1 ? clamp(dist / (maxSpeed * 0.9), 0, 1) * maxSpeed : 0;
      const ux = dist > 1 ? dx / dist : 0, uy = dist > 1 ? dy / dist : 0;
      const ax = ux * want - this.vx, ay = uy * want - this.vy, accel = maxSpeed * 3 * dt;
      const am = Math.hypot(ax, ay);
      if (am > accel && am > 1e-6) { this.vx += ax / am * accel; this.vy += ay / am * accel; } else { this.vx += ax; this.vy += ay; }
      this.x += this.vx * dt; this.y += this.vy * dt;

      const speed = Math.hypot(this.vx, this.vy);
      this.heading += this.spin * dt;
      this.spin *= Math.exp(-dt * 5);
      if (speed > maxSpeed * 0.05) {
        const reach = lerp(1, 0.7, invLerp(1, 2.2, this.length));
        const turn = (240 + 180) * reach * Math.PI / 180 * dt;
        this.heading += clamp(deltaAngle(this.heading, Math.atan2(this.vy, this.vx)), -turn, turn);
      }
      const turnRate = dt > 0 ? deltaAngle(this.lastHeading, this.heading) / dt : 0;
      this.lastHeading = this.heading;
      this.spine.tick(dt, turnRate, clamp(speed / maxSpeed, 0, 1));
    }
    /** A shove at a world point (pixels), with a world velocity (body units per second). */
    knock(wx, wy, vx, vy, scale) {
      const c = Math.cos(-this.heading), s = Math.sin(-this.heading);
      const px = (wx - this.x) / scale, py = (wy - this.y) / scale;
      const lx = px * c - py * s, lvy = vx * s + vy * c;
      this.spine.knock(lx, lvy, 0.3);
      this.spin += clamp((px * vy - py * vx) * 0.6, -6, 6);
    }

    draw(ctx, scale, palette, xray = false) {
      const sp = this.spine;
      ctx.save();
      ctx.translate(this.x, this.y);
      ctx.rotate(this.heading);
      ctx.scale(scale, scale);
      ctx.lineJoin = "round"; ctx.lineCap = "round";
      const P = (x, y) => sp.map(x, y);
      // With the skeleton showing, the flesh turns to a faint x-ray so the bones read through it.
      if (xray) ctx.globalAlpha = 0.3;

      // Tail: a flagellum trailing from the rear, swimming harder at speed.
      // Near the body it follows the spine; past the spine's reach it carries on in the spine's last direction.
      const reach = -this.rx * 1.35, [bx, by, ba] = P(reach, 0), tail = [];
      for (let i = 0; i <= 16; i++) {
        const t = i / 16, x = -this.rx * 0.96 - t * 1.5;
        const y = Math.sin(this.time * 9 - t * 7) * 0.13 * t;
        if (x >= reach) { tail.push(P(x, y)); continue; }
        const e = x - reach;
        tail.push([bx + Math.cos(ba) * e - Math.sin(ba) * y, by + Math.sin(ba) * e + Math.cos(ba) * y]);
      }
      ctx.strokeStyle = palette.body;
      for (let i = 1; i < tail.length; i++) {
        ctx.lineWidth = lerp(0.1, 0.015, i / 16);
        ctx.beginPath(); ctx.moveTo(tail[i - 1][0], tail[i - 1][1]); ctx.lineTo(tail[i][0], tail[i][1]); ctx.stroke();
      }

      // Cilia along both flanks.
      ctx.strokeStyle = palette.hair; ctx.lineWidth = 0.022;
      for (let side = -1; side <= 1; side += 2) {
        for (let i = 0; i < 9; i++) {
          const along = 0.22 + i * 0.065;
          const [rx0, ry0] = this.rim(along, side);
          const [rx1, ry1] = this.rim(along + 0.01, side);
          let nx = (ry1 - ry0) * side, ny = -(rx1 - rx0) * side; const nl = Math.hypot(nx, ny); nx /= nl; ny /= nl;
          const wave = Math.sin(this.time * 12 + i * 0.9) * 0.08;
          const a = P(rx0, ry0), b = P(rx0 + (nx + wave) * 0.32, ry0 + (ny - wave * side) * 0.32);
          ctx.beginPath(); ctx.moveTo(a[0], a[1]); ctx.lineTo(b[0], b[1]); ctx.stroke();
        }
      }

      // Membrane: a fan of flat facets, each toned as though lit from one side.
      const N = 30, rim = [];
      for (let i = 0; i < N; i++) {
        const n = i / N, side = n <= 0.5 ? 1 : -1, along = n <= 0.5 ? n * 2 : (1 - n) * 2;
        const [x, y] = this.rim(along, side); rim.push(P(x, y));
      }
      const c0 = P(0.12 * this.rx, 0.1 * this.ry);
      const lx = -0.55, ly = -0.83;
      for (let i = 0; i < N; i++) {
        const a = rim[i], b = rim[(i + 1) % N];
        const mx = (a[0] + b[0]) / 2 - c0[0], my = (a[1] + b[1]) / 2 - c0[1], ml = Math.hypot(mx, my) || 1;
        const light = 0.62 + 0.38 * ((mx / ml) * lx + (my / ml) * ly);
        ctx.fillStyle = shade(palette.body, light);
        ctx.beginPath(); ctx.moveTo(c0[0], c0[1]); ctx.lineTo(a[0], a[1]); ctx.lineTo(b[0], b[1]); ctx.closePath(); ctx.fill();
        ctx.strokeStyle = shade(palette.body, light); ctx.lineWidth = 0.012; ctx.stroke();
      }
      ctx.strokeStyle = palette.rim; ctx.lineWidth = 0.035;
      ctx.beginPath(); rim.forEach((p, i) => i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1])); ctx.closePath(); ctx.stroke();

      // Filter mouth at the head, a cut-stone nucleus, an organelle and two eyespots.
      gem(ctx, P(this.rx * 1.02, 0), 0.17, 6, palette.mouth, 0.2);
      gem(ctx, P(-0.18 * this.rx, 0), 0.17, 6, palette.nucleus, 0.5);
      gem(ctx, P(-0.55 * this.rx, -0.32 * this.ry), 0.07, 5, shade(palette.body, 0.55), 0.1);
      ctx.fillStyle = palette.eye;
      for (const s of [1, -1]) { const e = P(0.55 * this.rx, 0.24 * this.ry * s); ctx.beginPath(); ctx.arc(e[0], e[1], 0.07, 0, Math.PI * 2); ctx.fill(); }
      ctx.globalAlpha = 1;
      if (xray) this.drawSkeleton(ctx, scale, tail);
      ctx.restore();
    }

    /**
     * The same view as the game's Skeletons toggle: the unbent midline (grey), the live spine and its
     * joints (cyan), how far each station has moved (faint), every part's tie to the spine (green), and
     * the tail chain (violet).
     */
    drawSkeleton(ctx, scale, tail) {
      const sp = this.spine, px = 1 / scale, stations = 9;
      const joint = (x, y, r, color) => {
        ctx.fillStyle = "#090d17"; ctx.strokeStyle = color; ctx.lineWidth = 1.6 * px;
        ctx.beginPath(); ctx.moveTo(x + r, y); ctx.lineTo(x, y + r); ctx.lineTo(x - r, y); ctx.lineTo(x, y - r); ctx.closePath(); ctx.fill(); ctx.stroke();
      };
      const line = (pts, color, width, dash) => {
        ctx.strokeStyle = color; ctx.lineWidth = width * px; ctx.setLineDash(dash ? dash.map(d => d * px) : []);
        ctx.beginPath(); pts.forEach((p, i) => i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1])); ctx.stroke();
        ctx.setLineDash([]);
      };

      const rest = [], bent = [];
      for (let i = 0; i < stations; i++) {
        const x = lerp(this.rx, -this.rx, i / (stations - 1));
        rest.push([x, 0]); bent.push(sp.map(x, 0));
      }
      line(rest, "rgba(133,151,173,0.7)", 1.5, [5, 4]);
      for (let i = 0; i < stations; i++) line([rest[i], bent[i]], "rgba(84,217,224,0.35)", 1);

      // Ties from the spine to each part: mouth, nucleus, organelle, eyes and the cilia rows.
      const ties = [[this.rx * 1.02, 0], [-0.18 * this.rx, 0], [-0.55 * this.rx, -0.32 * this.ry], [0.55 * this.rx, 0.24 * this.ry], [0.55 * this.rx, -0.24 * this.ry]];
      for (const side of [1, -1]) for (const along of [0.24, 0.48, 0.72]) ties.push(this.rim(along, side));
      for (const [x, y] of ties) {
        const from = sp.map(clamp(x, -this.rx, this.rx), 0), to = sp.map(x, y);
        line([from, to], "rgba(64,224,158,0.8)", 1.3);
        joint(to[0], to[1], 3 * px, "#40e09e");
      }

      line(tail, "rgba(158,115,242,0.95)", 1.6);
      for (let i = 0; i < tail.length; i += 4) joint(tail[i][0], tail[i][1], 2.6 * px, "#9e73f2");

      line(bent, "#54d9e0", 2.4);
      bent.forEach((p, i) => joint(p[0], p[1], (i === 0 ? 6 : 4) * px, "#54d9e0"));
    }
  }

  function gem(ctx, at, r, sides, color, spin) {
    const [x, y, a] = at;
    for (let i = 0; i < sides; i++) {
      const t0 = a + spin + (i / sides) * Math.PI * 2, t1 = a + spin + ((i + 1) / sides) * Math.PI * 2;
      ctx.fillStyle = shade(color, 0.7 + 0.3 * Math.cos(t0 + 0.4 - Math.PI * 0.75));
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + Math.cos(t0) * r, y + Math.sin(t0) * r); ctx.lineTo(x + Math.cos(t1) * r, y + Math.sin(t1) * r); ctx.closePath(); ctx.fill();
    }
  }

  function shade(hex, k) {
    const n = parseInt(hex.slice(1), 16);
    const r = Math.min(255, ((n >> 16) & 255) * k), g = Math.min(255, ((n >> 8) & 255) * k), b = Math.min(255, (n & 255) * k);
    return `rgb(${r | 0},${g | 0},${b | 0})`;
  }

  const PALETTE = { body: "#4fbfae", rim: "rgba(220,255,250,0.55)", hair: "rgba(190,240,230,0.75)", mouth: "#d6b48d", nucleus: "#c99a6a", eye: "#090d17" };

  // ------------------------------------------------------------------ a canvas that hosts a cell
  class Pond {
    constructor(canvas) {
      this.canvas = canvas;
      this.ctx = canvas.getContext("2d");
      this.mode = canvas.dataset.mode;
      this.cell = new Cell(this.mode === "hero" ? 1.95 : 2.05);
      this.pointer = null; this.lastMove = -1e9; this.time = 0;
      this.motes = []; this.bursts = []; this.rings = [];
      this.visible = true;
      this.resize();
      this.cell.x = this.w * (this.mode === "hero" ? 0.3 : 0.5); this.cell.y = this.h * 0.62;
      this.seedMotes();
      window.addEventListener("resize", () => this.resize());
      const host = this.mode === "hero" ? canvas.parentElement : canvas;
      host.addEventListener("pointermove", e => this.onMove(e));
      host.addEventListener("pointerleave", () => { this.pointer = null; });
      if (this.mode === "play") {
        host.addEventListener("pointerdown", e => this.onKnock(e));
        const slider = canvas.parentElement.querySelector(".play-length input");
        if (slider) slider.addEventListener("input", () => this.cell.setLength(lerp(0.95, 2.2, slider.value / 100)));
        this.cell.setLength(lerp(0.95, 2.2, 0.85));
        // The skeleton toggle, with live meters for the three springs.
        const box = canvas.parentElement, toggle = box.querySelector(".play-toggle"), readout = box.querySelector(".play-readout");
        if (toggle) toggle.addEventListener("click", () => {
          this.xray = !this.xray;
          toggle.setAttribute("aria-pressed", this.xray);
          readout.hidden = !this.xray;
        });
        if (readout) this.meters = [...readout.querySelectorAll(".spring")].map(el => ({ fill: el.querySelector("i"), value: el.querySelector("b") }));
      }
      new IntersectionObserver(es => { this.visible = es[0].isIntersecting; if (this.visible) this.kick(); }).observe(canvas);
      this.last = performance.now();
      this.kick();
    }
    get scale() { return Math.min(this.w, this.h) * (this.mode === "hero" ? 0.085 : 0.11); }
    resize() {
      const dpr = Math.min(window.devicePixelRatio || 1, 2), r = this.canvas.getBoundingClientRect();
      this.w = Math.max(1, r.width); this.h = Math.max(1, r.height);
      this.canvas.width = this.w * dpr; this.canvas.height = this.h * dpr;
      this.ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    }
    seedMotes() {
      const n = Math.round((this.w * this.h) / (this.mode === "hero" ? 14000 : 9000));
      for (let i = 0; i < n; i++) {
        const r = Math.random();
        this.motes.push({
          x: Math.random() * this.w, y: Math.random() * this.h,
          z: 0.3 + Math.random() * 0.7,
          kind: r < 0.72 ? "sugar" : r < 0.88 ? "dust" : "lumen",
          spin: Math.random() * 6, drift: (Math.random() - 0.5) * 6,
        });
      }
    }
    /** Curl and kink pull either way, so their bars grow from the middle; the swim wave only grows. */
    showSprings() {
      const sp = this.cell.spine;
      const springs = [[sp.curl.value, 0.62, true], [sp.kink.value, 0.35, true], [sp.swim, 0.07, false]];
      springs.forEach(([v, max, signed], i) => {
        const m = this.meters[i], k = clamp(v / max, -1, 1);
        if (signed) { m.fill.style.left = (k < 0 ? 50 + k * 50 : 50) + "%"; m.fill.style.width = Math.abs(k) * 50 + "%"; }
        else { m.fill.style.left = "0"; m.fill.style.width = Math.abs(k) * 100 + "%"; }
        m.value.textContent = (v >= 0 ? "+" : "−") + Math.abs(v).toFixed(2);
      });
    }
    local(e) { const r = this.canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; }
    onMove(e) { this.pointer = this.local(e); this.lastMove = this.time; }
    onKnock(e) {
      const [x, y] = this.local(e), c = this.cell, s = this.scale;
      const dx = c.x - x, dy = c.y - y, d = Math.hypot(dx, dy) || 1;
      if (d > s * 3.2) { this.pointer = [x, y]; this.lastMove = this.time; return; }
      c.knock(x, y, dx / d * 14, dy / d * 14, s);
      c.vx += dx / d * s * 1.5; c.vy += dy / d * s * 1.5;
      this.rings.push({ x, y, age: 0 });
      for (let i = 0; i < 10; i++) { const a = Math.random() * Math.PI * 2, v = 40 + Math.random() * 90; this.bursts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, age: 0, life: 0.5 + Math.random() * 0.4 }); }
    }
    kick() { if (!this.running) { this.running = true; this.last = performance.now(); requestAnimationFrame(t => this.frame(t)); } }
    frame(now) {
      if (!this.visible) { this.running = false; return; }
      // A frame timestamp can be a little earlier than the time recorded at start-up; never step backwards.
      const dt = clamp((now - this.last) / 1000, 0, 0.05); this.last = now; this.time += dt;
      this.step(dt); this.draw();
      requestAnimationFrame(t => this.frame(t));
    }
    target() {
      const idle = this.time - this.lastMove > 2.5 || !this.pointer;
      if (!idle) return this.pointer;
      if (reduced) return [this.cell.x, this.cell.y];
      // Wander a slow figure of eight when nobody is steering.
      const t = this.time * 0.32;
      const cx = this.mode === "hero" ? this.w * 0.5 : this.w * 0.5, cy = this.h * (this.mode === "hero" ? 0.58 : 0.55);
      return [cx + Math.sin(t) * this.w * 0.32, cy + Math.sin(t * 2) * this.h * 0.2];
    }
    step(dt) {
      const [tx, ty] = this.target(), s = this.scale;
      this.cell.update(dt, tx, ty, s * 6.5);
      const px = this.pointer ? (this.pointer[0] / this.w - 0.5) : 0, py = this.pointer ? (this.pointer[1] / this.h - 0.5) : 0;
      for (const m of this.motes) {
        m.y -= m.z * 4 * dt; m.x += m.drift * m.z * dt; m.spin += dt * m.z;
        m.ox = -px * 24 * m.z; m.oy = -py * 24 * m.z;
        if (m.y < -10) { m.y = this.h + 10; m.x = Math.random() * this.w; }
        if (m.x < -10) m.x = this.w + 10; if (m.x > this.w + 10) m.x = -10;
      }
      for (const b of this.bursts) { b.age += dt; b.x += b.vx * dt; b.y += b.vy * dt; b.vx *= 0.92; b.vy *= 0.92; }
      this.bursts = this.bursts.filter(b => b.age < b.life);
      for (const r of this.rings) r.age += dt;
      this.rings = this.rings.filter(r => r.age < 0.6);
    }
    draw() {
      const ctx = this.ctx, s = this.scale;
      ctx.clearRect(0, 0, this.w, this.h);
      for (const m of this.motes) {
        const x = m.x + m.ox, y = m.y + m.oy, r = (m.kind === "dust" ? 1.2 : 3.2) * m.z;
        ctx.globalAlpha = 0.25 + 0.6 * m.z;
        if (m.kind === "lumen") {
          const g = ctx.createRadialGradient(x, y, 0, x, y, r * 5);
          g.addColorStop(0, "rgba(158,115,242,0.55)"); g.addColorStop(1, "rgba(158,115,242,0)");
          ctx.fillStyle = g; ctx.beginPath(); ctx.arc(x, y, r * 5, 0, Math.PI * 2); ctx.fill();
          ctx.fillStyle = "#c9b0ff";
        } else ctx.fillStyle = m.kind === "dust" ? "#4a6280" : "#8fc261";
        ctx.save(); ctx.translate(x, y); ctx.rotate(m.spin);
        ctx.beginPath(); ctx.moveTo(r, 0); ctx.lineTo(0, r * 0.8); ctx.lineTo(-r, 0); ctx.lineTo(0, -r * 0.8); ctx.closePath(); ctx.fill();
        ctx.restore();
      }
      ctx.globalAlpha = 1;
      for (const r of this.rings) {
        const n = r.age / 0.6;
        ctx.strokeStyle = `rgba(84,217,224,${(1 - n) * 0.9})`; ctx.lineWidth = 1.5;
        ctx.beginPath(); ctx.arc(r.x, r.y, 8 + n * s * 1.4, 0, Math.PI * 2); ctx.stroke();
      }
      for (const b of this.bursts) {
        const k = 1 - b.age / b.life; ctx.fillStyle = `rgba(219,227,237,${k})`;
        ctx.save(); ctx.translate(b.x, b.y); ctx.rotate(b.age * 8); ctx.fillRect(-2, -2, 4, 4); ctx.restore();
      }
      this.cell.draw(ctx, s, PALETTE, this.xray);
      if (this.xray && this.meters) this.showSprings();
    }
  }

  document.querySelectorAll("canvas.swim").forEach(c => new Pond(c));

  // ------------------------------------------------------------------ scroll reveals + the lineage line
  const io = new IntersectionObserver(entries => {
    for (const e of entries) if (e.isIntersecting) { e.target.classList.add("in"); io.unobserve(e.target); }
  }, { rootMargin: "0px 0px -8% 0px", threshold: 0.12 });
  document.querySelectorAll(".reveal").forEach(el => io.observe(el));

  const seen = new IntersectionObserver(entries => {
    for (const e of entries) if (e.isIntersecting) { e.target.classList.add("seen"); seen.unobserve(e.target); }
  }, { rootMargin: "0px 0px -30% 0px" });
  document.querySelectorAll(".entry").forEach(el => seen.observe(el));

  const log = document.querySelector(".log"), lineage = document.querySelector(".lineage");
  function progress() {
    const r = lineage.getBoundingClientRect();
    const p = clamp((window.innerHeight * 0.6 - r.top) / r.height, 0, 1);
    log.style.setProperty("--progress", p.toFixed(4));
  }
  window.addEventListener("scroll", progress, { passive: true });
  window.addEventListener("resize", progress);
  progress();

  // ------------------------------------------------------------------ count-up stats
  const counter = new IntersectionObserver(entries => {
    for (const e of entries) {
      if (!e.isIntersecting) continue;
      counter.unobserve(e.target);
      e.target.querySelectorAll("b[data-count]").forEach(b => {
        const end = +b.dataset.count, start = performance.now(), dur = reduced ? 1 : 1400;
        const tick = now => {
          const t = clamp((now - start) / dur, 0, 1), eased = 1 - Math.pow(1 - t, 3);
          b.textContent = Math.round(end * eased);
          if (t < 1) requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
      });
    }
  }, { threshold: 0.5 });
  const stats = document.querySelector(".stats"); if (stats) counter.observe(stats);

  // ------------------------------------------------------------------ before/after sliders
  document.querySelectorAll(".compare").forEach(c => {
    const input = c.querySelector("input");
    const set = v => c.style.setProperty("--pos", v + "%");
    input.addEventListener("input", () => set(input.value));
    // A small sweep the first time it scrolls in, so it's clear it can be dragged.
    if (!reduced) {
      const once = new IntersectionObserver(es => {
        if (!es[0].isIntersecting) return; once.disconnect();
        const start = performance.now();
        const sweep = now => {
          const t = (now - start) / 1800; if (t > 1 || c.dataset.touched) return;
          const v = 50 + Math.sin(t * Math.PI * 2) * 22 * (1 - t); input.value = v; set(v);
          requestAnimationFrame(sweep);
        };
        setTimeout(() => requestAnimationFrame(sweep), 500);
      }, { threshold: 0.6 });
      once.observe(c);
      input.addEventListener("pointerdown", () => { c.dataset.touched = 1; });
    }
  });

  // ------------------------------------------------------------------ flipbooks
  document.querySelectorAll(".flipbook").forEach(book => {
    const frames = [...book.querySelectorAll("img")], ticks = book.querySelector(".flip-ticks");
    const interval = +book.dataset.interval || 1500;
    book.style.setProperty("--dur", interval + "ms");
    frames.forEach(() => ticks.appendChild(document.createElement("i")));
    const marks = [...ticks.children];
    let i = 0, timer = null, paused = reduced;
    const show = n => {
      i = (n + frames.length) % frames.length;
      frames.forEach((f, k) => f.classList.toggle("on", k === i));
      marks.forEach((m, k) => { m.className = k < i ? "done" : ""; });
      void ticks.offsetWidth; marks[i].className = "now";
    };
    const run = () => { clearInterval(timer); if (!paused) timer = setInterval(() => show(i + 1), interval); };
    show(0);
    new IntersectionObserver(es => { if (es[0].isIntersecting) { show(0); run(); } else clearInterval(timer); }, { threshold: 0.4 }).observe(book);
    book.addEventListener("click", () => { paused = !paused; book.classList.toggle("paused", paused); if (paused) clearInterval(timer); else { show(i + 1); run(); } });
  });

  // ------------------------------------------------------------------ the system map
  // Every system in the game, what drives it and what it drives. Click (or tab to) one to light up its links.
  const SYSTEMS = {
    bands: [
      { label: "The run", note: "GameRoot plays the chapters in order, through the curtain", ids: ["title", "genesis", "pool", "turn", "shore", "turn2", "fire", "record"], flow: true },
      { label: "Shared memory", note: "the session: carried through every chapter", ids: ["planet", "climate", "lineage", "species", "chronicle"] },
      { label: "Inside the pool", ids: ["poolworld", "terrain", "growth", "discovery", "guide", "lab"] },
      { label: "Inside the shore and the fire", ids: ["landworld", "calls", "fossils", "tribe"] },
      { label: "On screen and in your ears", ids: ["camera", "hud", "visuals", "audio", "curtain"] },
      { label: "Underneath", ids: ["settings", "core"] },
    ],
    nodes: {
      title: { name: "Title", code: "TitleStage", text: "Rolls (or names) your planet, and with it the kind of pool you'll start in.", drives: ["planet", "genesis"] },
      genesis: { name: "Genesis", code: "GenesisStage", text: "The impact that seeds the planet. Pure spectacle: it changes nothing, then hands over to the pool.", drives: ["pool"] },
      pool: { name: "The Pool", code: "CellStage", text: "Chapter one. It owns the pool's world and the systems that watch it, and ticks the climate while you play. Fill the last size tier and the shore appears.", drives: ["poolworld", "terrain", "growth", "discovery", "guide", "lab", "climate", "turn"] },
      turn: { name: "Turn of the age", code: "GameSession.TurnOfTheAge", text: "Between chapters the world ages: your body changes to suit how you lived (your instinct), every species evolves against what you did to it, and leftover nutrients become biomass.", drives: ["lineage", "species", "shore"] },
      shore: { name: "The Shore", code: "CreatureStage", text: "Chapter two, on land. Same lineage, same species, now animals. Fill Awakening by feeding, fighting, making peace and finding fossils.", drives: ["landworld", "calls", "fossils", "lab", "climate", "turn2"] },
      turn2: { name: "Turn of the age", code: "GameSession.TurnOfTheAge", text: "The world ages again before the fire: another change of body, and another round of evolution for everyone else.", drives: ["lineage", "species", "fire"] },
      fire: { name: "The Fire", code: "TribeStage", text: "Chapter three. Your line is a tribe around a fire, and every rival camp descends from a species you already know.", drives: ["tribe", "climate", "record"] },
      record: { name: "The Record", code: "EpilogueStage", text: "The ending reads back the chronicle and your past forms: what your line did, and who remembers it.", drives: [] },

      planet: { name: "Planet", code: "PlanetIdentity, BiomeProfile", text: "The world's name, colour and kind of pool. The biome sets what the pool is built from, how much it feeds you, how crowded and dangerous it is, and which mood the planet drifts to.", drives: ["terrain", "poolworld", "climate", "species", "visuals"] },
      climate: { name: "Climate", code: "PlanetClimate", text: "The planet's moods (mild, bloom, frost, scorch), shifting about every 48 seconds, sooner and harsher if you strain it. Almost everything reads it.", drives: ["poolworld", "landworld", "tribe", "visuals", "audio", "hud", "discovery"] },
      lineage: { name: "Lineage", code: "Lineage, Genome", text: "You: your genome (the body), the genes you've found, your past forms, and the counters (plants eaten, meat eaten, friends made) that become your instinct.", drives: ["poolworld", "landworld", "tribe", "lab", "fossils", "turn", "turn2"] },
      species: { name: "Species memory", code: "SpeciesRegistry, Species", text: "Every species' kinship with you, its population and its attitude, from vendetta to allied. Every kill and kindness lands here, and it decides who meets you and how.", drives: ["poolworld", "landworld", "tribe", "calls", "hud", "chronicle", "turn", "turn2"] },
      chronicle: { name: "Chronicle", code: "Chronicle", text: "The written history of the run: extinctions, alliances, discoveries, changes of body. Read back at the end.", drives: ["record"] },

      poolworld: { name: "Pool world", code: "PoolWorld, Organism, Food", text: "The living pool: cells with brains, food, jellies, currents and collisions. Eating, wounds, kills and kindness all happen here and are reported upwards.", drives: ["species", "lineage", "growth", "discovery", "audio"] },
      terrain: { name: "Terrain", code: "PoolTerrain", text: "Lays out the pool chunk by chunk around the camera: each size tier's formations, reshaped by the biome's terrain rules.", drives: ["poolworld"] },
      growth: { name: "Growth", code: "PoolGrowth", text: "Everything you eat is growth. Filling a tier makes you bigger, the water deeper, and the body roomier for genes.", drives: ["terrain", "lab", "pool"] },
      discovery: { name: "Discovery", code: "DiscoveryWatch", text: "Watches what happens to you (what wounds you, what you eat, frost you endure) and teaches your line the matching gene.", drives: ["lineage", "guide"] },
      guide: { name: "Field notes", code: "PoolGuide, PoolLessons", text: "The lessons, one at a time, each waiting until you're calm and gone once you've done the thing. They reveal the HUD piece by piece.", drives: ["hud"] },
      lab: { name: "Genome editor", code: "EvolutionLab, LabScreen", text: "Where your body changes: genes you've found, priced in nutrients (pool) or biomass (land), charged only when you commit.", drives: ["lineage"] },

      landworld: { name: "Land world", code: "LandWorld, Creature, WorldField", text: "The shore: terraced terrain, herds of evolved species, browse and carrion. Feeding and fighting earn Awakening and move species' memory.", drives: ["species", "lineage", "audio"] },
      calls: { name: "Calls", code: "SignalExchange", text: "Answering an animal's call note for note. Success is kindness that species remembers; grudges make the call longer, charm shorter.", drives: ["species", "landworld"] },
      fossils: { name: "Fossils", code: "Fossil", text: "Your dead, the species you wiped out, and ancient forms holding the genes you never found in the water. Touching one tells its story, and may teach a gene.", drives: ["lineage", "chronicle"] },
      tribe: { name: "Tribe", code: "TribeSim, TribeCamp, TribeUnit", text: "Your people and the rival camps: gathering, crafting, raids, sieges and serenades. Peace or conquest, every camp's species remembers which.", drives: ["species", "chronicle", "audio"] },

      camera: { name: "Camera", code: "CameraRig", text: "Follows the action, shakes on impacts, and sets the game's speed: hit-stop, slow reading, the debug speed and the pause menu all multiply into it.", drives: [] },
      hud: { name: "HUD", code: "Hud, StandingMeter", text: "The instrument panels: vitals, the planet's mood and strain, which species remember you, and the event log.", drives: [] },
      visuals: { name: "Climate visuals", code: "ClimateVisuals, PoolBackdrop", text: "Turns the mood and the planet's tint into water, sky, fog and light.", drives: [] },
      audio: { name: "Sound and music", code: "Sfx, MusicBox, SoundBank", text: "Twenty synthesised effects, and generative music whose key and tempo follow the planet's mood.", drives: [] },
      curtain: { name: "Curtain and pause", code: "Curtain, PauseMenu", text: "The fade and title card between chapters, and the pause menu that eases time to a stop.", drives: ["camera"] },

      settings: { name: "Settings assets", code: "SettingsAsset, *Settings, BiomeProfile", text: "Every number, colour, sound and gene that might be tuned, in assets edited in the Inspector and read live.", drives: ["planet", "climate", "poolworld", "terrain", "growth", "lab", "landworld", "tribe", "audio", "hud", "visuals", "species"] },
      core: { name: "Core", code: "Assets/Core", text: "The generic layer everything stands on: meshes, springs, particles, the synth, the UI toolkit and settings. It knows nothing about this game.", drives: ["settings", "hud", "audio", "curtain", "camera"] },
    },
  };

  document.querySelectorAll("[data-sysmap]").forEach(root => {
    const nodes = SYSTEMS.nodes;
    const drivenBy = {};
    Object.keys(nodes).forEach(id => { drivenBy[id] = []; });
    Object.keys(nodes).forEach(id => nodes[id].drives.forEach(d => drivenBy[d].push(id)));

    const bands = document.createElement("div");
    bands.className = "sys-bands";
    const buttons = {};
    SYSTEMS.bands.forEach(band => {
      const row = document.createElement("div");
      row.className = "sys-band" + (band.flow ? " flow" : "");
      row.innerHTML = `<div class="sys-label">${band.label}${band.note ? `<span>${band.note}</span>` : ""}</div>`;
      const list = document.createElement("div");
      list.className = "sys-nodes";
      band.ids.forEach((id, k) => {
        if (band.flow && k > 0) { const a = document.createElement("span"); a.className = "sys-arrow"; a.textContent = "→"; a.setAttribute("aria-hidden", "true"); list.appendChild(a); }
        const b = document.createElement("button");
        b.type = "button";
        b.className = "sys-node";
        b.textContent = nodes[id].name;
        b.addEventListener("click", () => select(id));
        buttons[id] = b;
        list.appendChild(b);
      });
      row.appendChild(list);
      bands.appendChild(row);
    });

    const panel = document.createElement("div");
    panel.className = "sys-panel";
    panel.setAttribute("aria-live", "polite");
    root.append(bands, panel);

    const chips = (ids, cls) => ids.length
      ? ids.map(i => `<button type="button" class="sys-chip ${cls}" data-go="${i}">${nodes[i].name}</button>`).join("")
      : `<span class="sys-none">nothing</span>`;

    function select(id) {
      const n = nodes[id];
      Object.keys(buttons).forEach(k => {
        const b = buttons[k];
        b.classList.toggle("on", k === id);
        b.classList.toggle("out", n.drives.includes(k));
        b.classList.toggle("in", drivenBy[id].includes(k));
        b.classList.toggle("far", k !== id && !n.drives.includes(k) && !drivenBy[id].includes(k));
        b.setAttribute("aria-pressed", k === id ? "true" : "false");
      });
      panel.innerHTML =
        `<h3>${n.name}</h3><code>${n.code}</code><p>${n.text}</p>` +
        `<div class="sys-links"><div><b class="in">Driven by</b>${chips(drivenBy[id], "in")}</div>` +
        `<div><b class="out">Drives</b>${chips(n.drives, "out")}</div></div>`;
      panel.querySelectorAll("[data-go]").forEach(c => c.addEventListener("click", () => { select(c.dataset.go); buttons[c.dataset.go].focus({ preventScroll: true }); }));
    }
    select(root.dataset.sysmap || "climate");
  });

  // ------------------------------------------------------------------ lightbox
  const box = document.querySelector(".lightbox"), boxImg = box.querySelector("img"), boxText = box.querySelector("p");
  document.querySelectorAll(".shot, .title-card").forEach(fig => fig.addEventListener("click", () => {
    const img = fig.querySelector("img"), cap = fig.querySelector("figcaption");
    boxImg.src = img.src; boxImg.alt = img.alt; boxText.textContent = cap ? cap.textContent : "";
    box.hidden = false; document.body.style.overflow = "hidden";
  }));
  const close = () => { box.hidden = true; document.body.style.overflow = ""; };
  box.addEventListener("click", close);
  document.addEventListener("keydown", e => { if (e.key === "Escape" && !box.hidden) close(); });
})();
