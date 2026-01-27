function gs() {
}
function Zs(s, c) {
  for (const t in c) s[t] = c[t];
  return (
    /** @type {T & S} */
    s
  );
}
function Ts(s) {
  return s();
}
function fs() {
  return /* @__PURE__ */ Object.create(null);
}
function R(s) {
  s.forEach(Ts);
}
function Is(s) {
  return typeof s == "function";
}
function Ls(s, c) {
  return s != s ? c == c : s !== c || s && typeof s == "object" || typeof s == "function";
}
let ss;
function ds(s, c) {
  return s === c ? !0 : (ss || (ss = document.createElement("a")), ss.href = c, s === ss.href);
}
function $s(s) {
  return Object.keys(s).length === 0;
}
function Es(s, c, t, n) {
  if (s) {
    const i = Ss(s, c, t, n);
    return s[0](i);
  }
}
function Ss(s, c, t, n) {
  return s[1] && n ? Zs(t.ctx.slice(), s[1](n(c))) : t.ctx;
}
function Ms(s, c, t, n) {
  if (s[2] && n) {
    const i = s[2](n(t));
    if (c.dirty === void 0)
      return i;
    if (typeof i == "object") {
      const o = [], e = Math.max(c.dirty.length, i.length);
      for (let r = 0; r < e; r += 1)
        o[r] = c.dirty[r] | i[r];
      return o;
    }
    return c.dirty | i;
  }
  return c.dirty;
}
function Os(s, c, t, n, i, o) {
  if (i) {
    const e = Ss(c, t, n, o);
    s.p(e, i);
  }
}
function Cs(s) {
  if (s.ctx.length > 32) {
    const c = [], t = s.ctx.length / 32;
    for (let n = 0; n < t; n++)
      c[n] = -1;
    return c;
  }
  return -1;
}
function w(s, c) {
  s.appendChild(c);
}
function O(s, c, t) {
  s.insertBefore(c, t || null);
}
function S(s) {
  s.parentNode && s.parentNode.removeChild(s);
}
function sc(s, c) {
  for (let t = 0; t < s.length; t += 1)
    s[t] && s[t].d(c);
}
function T(s) {
  return document.createElement(s);
}
function P(s) {
  return document.createTextNode(s);
}
function A() {
  return P(" ");
}
function V(s, c, t, n) {
  return s.addEventListener(c, t, n), () => s.removeEventListener(c, t, n);
}
function k(s, c, t) {
  t == null ? s.removeAttribute(c) : s.getAttribute(c) !== t && s.setAttribute(c, t);
}
function cc(s, c, t) {
  const n = c.toLowerCase();
  n in s ? s[n] = typeof s[n] == "boolean" && t === "" ? !0 : t : c in s ? s[c] = typeof s[c] == "boolean" && t === "" ? !0 : t : k(s, c, t);
}
function tc(s) {
  return Array.from(s.childNodes);
}
function ls(s, c) {
  c = "" + c, s.data !== c && (s.data = /** @type {string} */
  c);
}
function hs(s, c) {
  s.value = c ?? "";
}
function x(s, c, t, n) {
  t == null ? s.style.removeProperty(c) : s.style.setProperty(c, t, "");
}
let cs;
function nc() {
  if (cs === void 0) {
    cs = !1;
    try {
      typeof window < "u" && window.parent && window.parent.document;
    } catch {
      cs = !0;
    }
  }
  return cs;
}
function ps(s, c) {
  getComputedStyle(s).position === "static" && (s.style.position = "relative");
  const n = T("iframe");
  n.setAttribute(
    "style",
    "display: block; position: absolute; top: 0; left: 0; width: 100%; height: 100%; overflow: hidden; border: 0; opacity: 0; pointer-events: none; z-index: -1;"
  ), n.setAttribute("aria-hidden", "true"), n.tabIndex = -1;
  const i = nc();
  let o;
  return i ? (n.src = "data:text/html,<script>onresize=function(){parent.postMessage(0,'*')}<\/script>", o = V(
    window,
    "message",
    /** @param {MessageEvent} event */
    (e) => {
      e.source === n.contentWindow && c();
    }
  )) : (n.src = "about:blank", n.onload = () => {
    o = V(n.contentWindow, "resize", c), c();
  }), w(s, n), () => {
    (i || o && n.contentWindow) && o(), S(n);
  };
}
let $;
function Y(s) {
  $ = s;
}
function js() {
  if (!$) throw new Error("Function called outside component initialization");
  return $;
}
function As(s) {
  js().$$.on_mount.push(s);
}
function oc(s) {
  js().$$.on_destroy.push(s);
}
const K = [], os = [];
let Q = [];
const ms = [], Bs = /* @__PURE__ */ Promise.resolve();
let vs = !1;
function Ns() {
  vs || (vs = !0, Bs.then(Ps));
}
function _s() {
  return Ns(), Bs;
}
function U(s) {
  Q.push(s);
}
const as = /* @__PURE__ */ new Set();
let G = 0;
function Ps() {
  if (G !== 0)
    return;
  const s = $;
  do {
    try {
      for (; G < K.length; ) {
        const c = K[G];
        G++, Y(c), ec(c.$$);
      }
    } catch (c) {
      throw K.length = 0, G = 0, c;
    }
    for (Y(null), K.length = 0, G = 0; os.length; ) os.pop()();
    for (let c = 0; c < Q.length; c += 1) {
      const t = Q[c];
      as.has(t) || (as.add(t), t());
    }
    Q.length = 0;
  } while (K.length);
  for (; ms.length; )
    ms.pop()();
  vs = !1, as.clear(), Y(s);
}
function ec(s) {
  if (s.fragment !== null) {
    s.update(), R(s.before_update);
    const c = s.dirty;
    s.dirty = [-1], s.fragment && s.fragment.p(s.ctx, c), s.after_update.forEach(U);
  }
}
function ic(s) {
  const c = [], t = [];
  Q.forEach((n) => s.indexOf(n) === -1 ? c.push(n) : t.push(n)), t.forEach((n) => n()), Q = c;
}
const ns = /* @__PURE__ */ new Set();
let F;
function rc() {
  F = {
    r: 0,
    c: [],
    p: F
    // parent group
  };
}
function ac() {
  F.r || R(F.c), F = F.p;
}
function N(s, c) {
  s && s.i && (ns.delete(s), s.i(c));
}
function Z(s, c, t, n) {
  if (s && s.o) {
    if (ns.has(s)) return;
    ns.add(s), F.c.push(() => {
      ns.delete(s), n && (t && s.d(1), n());
    }), s.o(c);
  } else n && n();
}
function es(s) {
  return s?.length !== void 0 ? s : Array.from(s);
}
function gc(s, c) {
  s.d(1), c.delete(s.key);
}
function pc(s, c, t, n, i, o, e, r, u, v, y, l) {
  let d = s.length, a = o.length, p = d;
  const g = {};
  for (; p--; ) g[s[p].key] = p;
  const m = [], _ = /* @__PURE__ */ new Map(), E = /* @__PURE__ */ new Map(), C = [];
  for (p = a; p--; ) {
    const h = l(i, o, p), I = t(h);
    let L = e.get(I);
    L ? C.push(() => L.p(h, c)) : (L = v(I, h), L.c()), _.set(I, m[p] = L), I in g && E.set(I, Math.abs(p - g[I]));
  }
  const q = /* @__PURE__ */ new Set(), H = /* @__PURE__ */ new Set();
  function b(h) {
    N(h, 1), h.m(r, y), e.set(h.key, h), y = h.first, a--;
  }
  for (; d && a; ) {
    const h = m[a - 1], I = s[d - 1], L = h.key, W = I.key;
    h === I ? (y = h.first, d--, a--) : _.has(W) ? !e.has(L) || q.has(L) ? b(h) : H.has(W) ? d-- : E.get(L) > E.get(W) ? (H.add(L), b(h)) : (q.add(W), d--) : (u(I, e), d--);
  }
  for (; d--; ) {
    const h = s[d];
    _.has(h.key) || u(h, e);
  }
  for (; a; ) b(m[a - 1]);
  return R(C), m;
}
function vc(s) {
  s && s.c();
}
function Ws(s, c, t) {
  const { fragment: n, after_update: i } = s.$$;
  n && n.m(c, t), U(() => {
    const o = s.$$.on_mount.map(Ts).filter(Is);
    s.$$.on_destroy ? s.$$.on_destroy.push(...o) : R(o), s.$$.on_mount = [];
  }), i.forEach(U);
}
function Ds(s, c) {
  const t = s.$$;
  t.fragment !== null && (ic(t.after_update), R(t.on_destroy), t.fragment && t.fragment.d(c), t.on_destroy = t.fragment = null, t.ctx = []);
}
function lc(s, c) {
  s.$$.dirty[0] === -1 && (K.push(s), Ns(), s.$$.dirty.fill(0)), s.$$.dirty[c / 31 | 0] |= 1 << c % 31;
}
function Fs(s, c, t, n, i, o, e = null, r = [-1]) {
  const u = $;
  Y(s);
  const v = s.$$ = {
    fragment: null,
    ctx: [],
    // state
    props: o,
    update: gs,
    not_equal: i,
    bound: fs(),
    // lifecycle
    on_mount: [],
    on_destroy: [],
    on_disconnect: [],
    before_update: [],
    after_update: [],
    context: new Map(c.context || (u ? u.$$.context : [])),
    // everything else
    callbacks: fs(),
    dirty: r,
    skip_bound: !1,
    root: c.target || u.$$.root
  };
  e && e(v.root);
  let y = !1;
  if (v.ctx = t ? t(s, c.props || {}, (l, d, ...a) => {
    const p = a.length ? a[0] : d;
    return v.ctx && i(v.ctx[l], v.ctx[l] = p) && (!v.skip_bound && v.bound[l] && v.bound[l](p), y && lc(s, l)), d;
  }) : [], v.update(), y = !0, R(v.before_update), v.fragment = n ? n(v.ctx) : !1, c.target) {
    if (c.hydrate) {
      const l = tc(c.target);
      v.fragment && v.fragment.l(l), l.forEach(S);
    } else
      v.fragment && v.fragment.c();
    c.intro && N(s.$$.fragment), Ws(s, c.target, c.anchor), Ps();
  }
  Y(u);
}
class Vs {
  /**
   * ### PRIVATE API
   *
   * Do not use, may change at any time
   *
   * @type {any}
   */
  $$ = void 0;
  /**
   * ### PRIVATE API
   *
   * Do not use, may change at any time
   *
   * @type {any}
   */
  $$set = void 0;
  /** @returns {void} */
  $destroy() {
    Ds(this, 1), this.$destroy = gs;
  }
  /**
   * @template {Extract<keyof Events, string>} K
   * @param {K} type
   * @param {((e: Events[K]) => void) | null | undefined} callback
   * @returns {() => void}
   */
  $on(c, t) {
    if (!Is(t))
      return gs;
    const n = this.$$.callbacks[c] || (this.$$.callbacks[c] = []);
    return n.push(t), () => {
      const i = n.indexOf(t);
      i !== -1 && n.splice(i, 1);
    };
  }
  /**
   * @param {Partial<Props>} props
   * @returns {void}
   */
  $set(c) {
    this.$$set && !$s(c) && (this.$$.skip_bound = !0, this.$$set(c), this.$$.skip_bound = !1);
  }
}
const yc = "4";
typeof window < "u" && (window.__svelte || (window.__svelte = { v: /* @__PURE__ */ new Set() })).v.add(yc);
function bs(s, c, t) {
  const n = s.slice();
  return n[32] = c[t], n;
}
const uc = (s) => ({
  item: s[0] & /*visible*/
  64,
  index: s[0] & /*visible*/
  64,
  style: s[0] & /*itemHeight, average_height*/
  514
}), ws = (s) => ({
  item: (
    /*row*/
    s[32].data
  ),
  index: (
    /*row*/
    s[32].index
  ),
  style: "height:" + /*itemHeight*/
  (s[1] || /*average_height*/
  s[9]) + "px;"
}), fc = (s) => ({}), ks = (s) => ({});
function dc(s) {
  let c;
  return {
    c() {
      c = P("--");
    },
    m(t, n) {
      O(t, c, n);
    },
    d(t) {
      t && S(c);
    }
  };
}
function xs(s) {
  let c, t;
  const n = (
    /*#slots*/
    s[20].item
  ), i = Es(
    n,
    s,
    /*$$scope*/
    s[19],
    ws
  ), o = i || dc();
  return {
    c() {
      o && o.c(), c = A();
    },
    m(e, r) {
      o && o.m(e, r), O(e, c, r), t = !0;
    },
    p(e, r) {
      i && i.p && (!t || r[0] & /*$$scope, visible, itemHeight, average_height*/
      524866) && Os(
        i,
        n,
        e,
        /*$$scope*/
        e[19],
        t ? Ms(
          n,
          /*$$scope*/
          e[19],
          r,
          uc
        ) : Cs(
          /*$$scope*/
          e[19]
        ),
        ws
      );
    },
    i(e) {
      t || (N(o, e), t = !0);
    },
    o(e) {
      Z(o, e), t = !1;
    },
    d(e) {
      e && S(c), o && o.d(e);
    }
  };
}
function hc(s) {
  let c, t, n, i, o, e, r, u, v;
  const y = (
    /*#slots*/
    s[20].header
  ), l = Es(
    y,
    s,
    /*$$scope*/
    s[19],
    ks
  );
  let d = es(
    /*visible*/
    s[6]
  ), a = [];
  for (let g = 0; g < d.length; g += 1)
    a[g] = xs(bs(s, d, g));
  const p = (g) => Z(a[g], 1, 1, () => {
    a[g] = null;
  });
  return {
    c() {
      c = T("svelte-virtual-list-viewport"), t = T("vlh"), l && l.c(), i = A(), o = T("vlc");
      for (let g = 0; g < a.length; g += 1)
        a[g].c();
      U(() => (
        /*vlh_elementresize_handler*/
        s[21].call(t)
      )), x(
        o,
        "padding-top",
        /*top*/
        s[7] + "px"
      ), x(
        o,
        "padding-bottom",
        /*bottom*/
        s[8] + "px"
      ), x(o, "position", "absolute"), x(o, "height", "calc(100% - " + /*virtualHeaderHeight*/
      s[2] + "px)"), x(o, "width", "100%"), k(o, "class", "svelte-1tqdxm4"), x(c, "height", typeof /*height*/
      s[0] == "number" ? (
        /*height*/
        s[0] + "px"
      ) : (
        /*height*/
        s[0]
      )), cc(c, "class", "svelte-1tqdxm4"), U(() => (
        /*svelte_virtual_list_viewport_elementresize_handler*/
        s[24].call(c)
      ));
    },
    m(g, m) {
      O(g, c, m), w(c, t), l && l.m(t, null), n = ps(
        t,
        /*vlh_elementresize_handler*/
        s[21].bind(t)
      ), w(c, i), w(c, o);
      for (let _ = 0; _ < a.length; _ += 1)
        a[_] && a[_].m(o, null);
      s[22](o), s[23](c), e = ps(
        c,
        /*svelte_virtual_list_viewport_elementresize_handler*/
        s[24].bind(c)
      ), r = !0, u || (v = V(
        c,
        "scroll",
        /*handle_scroll*/
        s[10]
      ), u = !0);
    },
    p(g, m) {
      if (l && l.p && (!r || m[0] & /*$$scope*/
      524288) && Os(
        l,
        y,
        g,
        /*$$scope*/
        g[19],
        r ? Ms(
          y,
          /*$$scope*/
          g[19],
          m,
          fc
        ) : Cs(
          /*$$scope*/
          g[19]
        ),
        ks
      ), m[0] & /*$$scope, visible, itemHeight, average_height*/
      524866) {
        d = es(
          /*visible*/
          g[6]
        );
        let _;
        for (_ = 0; _ < d.length; _ += 1) {
          const E = bs(g, d, _);
          a[_] ? (a[_].p(E, m), N(a[_], 1)) : (a[_] = xs(E), a[_].c(), N(a[_], 1), a[_].m(o, null));
        }
        for (rc(), _ = d.length; _ < a.length; _ += 1)
          p(_);
        ac();
      }
      (!r || m[0] & /*top*/
      128) && x(
        o,
        "padding-top",
        /*top*/
        g[7] + "px"
      ), (!r || m[0] & /*bottom*/
      256) && x(
        o,
        "padding-bottom",
        /*bottom*/
        g[8] + "px"
      ), (!r || m[0] & /*virtualHeaderHeight*/
      4) && x(o, "height", "calc(100% - " + /*virtualHeaderHeight*/
      g[2] + "px)"), (!r || m[0] & /*height*/
      1) && x(c, "height", typeof /*height*/
      g[0] == "number" ? (
        /*height*/
        g[0] + "px"
      ) : (
        /*height*/
        g[0]
      ));
    },
    i(g) {
      if (!r) {
        N(l, g);
        for (let m = 0; m < d.length; m += 1)
          N(a[m]);
        r = !0;
      }
    },
    o(g) {
      Z(l, g), a = a.filter(Boolean);
      for (let m = 0; m < a.length; m += 1)
        Z(a[m]);
      r = !1;
    },
    d(g) {
      g && S(c), l && l.d(g), n(), sc(a, g), s[22](null), s[23](null), e(), u = !1, v();
    }
  };
}
function mc(s, c, t) {
  let n, i, { $$slots: o = {}, $$scope: e } = c, { items: r } = c, { height: u = "100%" } = c, { itemHeight: v } = c, { start: y = 0 } = c, { end: l = 0 } = c, d = [], a, p, g, m, _, E = 0, C = 0, q, H;
  r.length;
  let b = 0, h = 0;
  function I() {
    return !p || !(p.scrollWidth > p.clientWidth) ? 0 : p.offsetHeight - p.clientHeight;
  }
  let L;
  async function W(f, z, j, D = !0) {
    if (!p) return;
    let J = m[0]?.index ?? 0;
    t(6, m = []), t(12, l = 0), t(11, y = 0);
    const { scrollTop: M } = p;
    D && p?.scrollTo({ top: 0, behavior: "auto" }), f.length < y && await is(f.length - 1, { behavior: "auto" }), await _s();
    let X = E - M, B = y;
    for (; X < z && B < f.length; ) {
      let rs = a[B - y];
      rs || (t(12, l = B + 1), await _s(), rs = a[B - y]);
      const Ys = d[B] = j || rs.offsetHeight;
      X += Ys, B += 1;
    }
    t(12, l = B);
    const Xs = f.length - l;
    t(9, q = (E + X) / l), h = I(), t(8, C = Xs * q + z - h), d.length = f.length, D || await is(J, { behavior: "auto" });
  }
  async function ys() {
    requestAnimationFrame(() => {
      const { scrollTop: f } = p;
      for (let M = 0; M < a.length; M += 1)
        d[y + M] = v || a[M].offsetHeight;
      let z = 0, j = 0;
      for (; z < r.length; ) {
        const M = d[z] || q;
        if (j + M > f) {
          t(11, y = z), t(7, E = j);
          break;
        }
        j += M, z += 1;
      }
      for (; z < r.length && (j += d[z] || q, z += 1, !(j > f + i + q)); )
        ;
      t(12, l = Math.min(z, r.length));
      let D = r.length - l;
      for (t(9, q = j / l), D < 0 && (D = 0); z < r.length; ) d[z++] = q;
      h = I();
      const J = D * q;
      t(8, C = Math.ceil(J + i - h));
    });
  }
  async function is(f, z) {
    const { scrollTop: j, scrollHeight: D, scrollLeft: J } = p, X = (f - y) * (v || q);
    z = {
      left: J ?? 0,
      top: X,
      behavior: "smooth",
      ...z
    }, p.scrollTo(z), ys();
  }
  function us(f) {
    f.key === "End" ? (f.preventDefault(), p.scrollTo({ top: p.scrollHeight + 500 })) : f.key === "Home" && (f.preventDefault(), p.scrollTo({ top: 0 }));
  }
  As(() => {
    a = g.children ?? [], t(15, _ = !0), window.addEventListener("keydown", us);
  }), oc(() => {
    window.removeEventListener("keydown", us);
  });
  function Gs() {
    H = this.offsetHeight, t(2, H);
  }
  function Ks(f) {
    os[f ? "unshift" : "push"](() => {
      g = f, t(5, g);
    });
  }
  function Qs(f) {
    os[f ? "unshift" : "push"](() => {
      p = f, t(4, p);
    });
  }
  function Us() {
    n = this.offsetHeight, t(3, n);
  }
  return s.$$set = (f) => {
    "items" in f && t(13, r = f.items), "height" in f && t(0, u = f.height), "itemHeight" in f && t(1, v = f.itemHeight), "start" in f && t(11, y = f.start), "end" in f && t(12, l = f.end), "$$scope" in f && t(19, e = f.$$scope);
  }, s.$$.update = () => {
    s.$$.dirty[0] & /*items, start, end*/
    14336 && t(6, m = r.slice(y, l).map((f, z) => ({ index: z + y, data: f }))), s.$$.dirty[0] & /*viewport_height, virtualHeaderHeight*/
    12 && t(18, i = n - H), s.$$.dirty[0] & /*mounted, items, previousItemsLength, virtualHeightCombined, itemHeight*/
    368642 && _ && r && r.length !== b && (W(r, i, v), t(16, b = r.length)), s.$$.dirty[0] & /*mounted, viewport_height, refreshTimeout, items, virtualHeightCombined, itemHeight*/
    434186 && _ && n && (L && clearTimeout(L), t(17, L = setTimeout(
      () => {
        W(r, i, v, !1);
      },
      100
    )));
  }, t(3, n = 0), [
    u,
    v,
    H,
    n,
    p,
    g,
    m,
    E,
    C,
    q,
    ys,
    y,
    l,
    r,
    is,
    _,
    b,
    L,
    i,
    e,
    o,
    Gs,
    Ks,
    Qs,
    Us
  ];
}
class _c extends Vs {
  constructor(c) {
    super(), Fs(
      this,
      c,
      mc,
      hc,
      Ls,
      {
        items: 13,
        height: 0,
        itemHeight: 1,
        start: 11,
        end: 12,
        scrollToIndex: 14
      },
      null,
      [-1, -1]
    );
  }
  get scrollToIndex() {
    return this.$$.ctx[14];
  }
}
var bc = ["src/assets/content/icons/app/2fa-icon.svg", "src/assets/content/icons/app/accounts.svg", "src/assets/content/icons/app/bill.svg", "src/assets/content/icons/app/cactus.svg", "src/assets/content/icons/app/confirmation.svg", "src/assets/content/icons/app/gift-card.svg", "src/assets/content/icons/app/gift.svg", "src/assets/content/icons/app/pay-bill.svg", "src/assets/content/icons/app/phone-ver.svg", "src/assets/content/icons/app/plug-app.svg", "src/assets/content/icons/app/qr.svg", "src/assets/content/icons/app/saving2.svg", "src/assets/content/icons/app/stats.svg", "src/assets/content/icons/app/transfer-icon.svg", "src/assets/content/icons/app/trends.svg", "src/assets/content/icons/app/wallet2.svg", "src/assets/content/icons/icons/add-plus.svg", "src/assets/content/icons/icons/addressbook.svg", "src/assets/content/icons/icons/apart.svg", "src/assets/content/icons/icons/archive.svg", "src/assets/content/icons/icons/arrow-down.svg", "src/assets/content/icons/icons/arrow-full-left.svg", "src/assets/content/icons/icons/arrow-left.svg", "src/assets/content/icons/icons/arrow-point-right.svg", "src/assets/content/icons/icons/arrow-right.svg", "src/assets/content/icons/icons/arrow-up.svg", "src/assets/content/icons/icons/arrowup-strong.svg", "src/assets/content/icons/icons/asic.svg", "src/assets/content/icons/icons/bank.svg", "src/assets/content/icons/icons/bars.svg", "src/assets/content/icons/icons/bell-o.svg", "src/assets/content/icons/icons/biometric.svg", "src/assets/content/icons/icons/bolt-off.svg", "src/assets/content/icons/icons/bolt.svg", "src/assets/content/icons/icons/braille.svg", "src/assets/content/icons/icons/card.svg", "src/assets/content/icons/icons/cart.svg", "src/assets/content/icons/icons/ccw.svg", "src/assets/content/icons/icons/check-black.svg", "src/assets/content/icons/icons/check-circle-green.svg", "src/assets/content/icons/icons/check-white.svg", "src/assets/content/icons/icons/check.svg", "src/assets/content/icons/icons/checkbox-empty.svg", "src/assets/content/icons/icons/checkbox-full.svg", "src/assets/content/icons/icons/checkbox-white-empty.svg", "src/assets/content/icons/icons/checkbox-white-full.svg", "src/assets/content/icons/icons/checking.svg", "src/assets/content/icons/icons/clipboard.svg", "src/assets/content/icons/icons/close-white.svg", "src/assets/content/icons/icons/close.svg", "src/assets/content/icons/icons/cold-badge.svg", "src/assets/content/icons/icons/commenting-o.svg", "src/assets/content/icons/icons/credit.svg", "src/assets/content/icons/icons/cross.svg", "src/assets/content/icons/icons/cube.svg", "src/assets/content/icons/icons/customize.svg", "src/assets/content/icons/icons/dark.svg", "src/assets/content/icons/icons/dashboard.svg", "src/assets/content/icons/icons/document.svg", "src/assets/content/icons/icons/dot.svg", "src/assets/content/icons/icons/edit-full.svg", "src/assets/content/icons/icons/envelope-o.svg", "src/assets/content/icons/icons/equalizer.svg", "src/assets/content/icons/icons/exchange.svg", "src/assets/content/icons/icons/external-link.svg", "src/assets/content/icons/icons/eye.svg", "src/assets/content/icons/icons/file.svg", "src/assets/content/icons/icons/filter.svg", "src/assets/content/icons/icons/fire.svg", "src/assets/content/icons/icons/flag.svg", "src/assets/content/icons/icons/forward.svg", "src/assets/content/icons/icons/gas.svg", "src/assets/content/icons/icons/gear-full.svg", "src/assets/content/icons/icons/graph.svg", "src/assets/content/icons/icons/help-circled.svg", "src/assets/content/icons/icons/helpdesk.svg", "src/assets/content/icons/icons/image-full.svg", "src/assets/content/icons/icons/info.svg", "src/assets/content/icons/icons/invest.svg", "src/assets/content/icons/icons/key.svg", "src/assets/content/icons/icons/light.svg", "src/assets/content/icons/icons/link.svg", "src/assets/content/icons/icons/location.svg", "src/assets/content/icons/icons/lock.svg", "src/assets/content/icons/icons/log.svg", "src/assets/content/icons/icons/menu-dots-straight.svg", "src/assets/content/icons/icons/menu-dots.svg", "src/assets/content/icons/icons/minimize.svg", "src/assets/content/icons/icons/minus.svg", "src/assets/content/icons/icons/mpc-badge.svg", "src/assets/content/icons/icons/network.svg", "src/assets/content/icons/icons/nftstore.svg", "src/assets/content/icons/icons/paperclip-1.svg", "src/assets/content/icons/icons/passport.svg", "src/assets/content/icons/icons/payees.svg", "src/assets/content/icons/icons/pdf.svg", "src/assets/content/icons/icons/pencil-square-o.svg", "src/assets/content/icons/icons/percentage.svg", "src/assets/content/icons/icons/phone.svg", "src/assets/content/icons/icons/pin-code.svg", "src/assets/content/icons/icons/pin-set.svg", "src/assets/content/icons/icons/pin-unset.svg", "src/assets/content/icons/icons/pin.svg", "src/assets/content/icons/icons/plug.svg", "src/assets/content/icons/icons/power-off.svg", "src/assets/content/icons/icons/refresh.svg", "src/assets/content/icons/icons/screwdriver.svg", "src/assets/content/icons/icons/search-find.svg", "src/assets/content/icons/icons/server.svg", "src/assets/content/icons/icons/settings.svg", "src/assets/content/icons/icons/shield.svg", "src/assets/content/icons/icons/snowflake.svg", "src/assets/content/icons/icons/sort-amount-asc.svg", "src/assets/content/icons/icons/sort-amount-desc.svg", "src/assets/content/icons/icons/sort-down.svg", "src/assets/content/icons/icons/sort.svg", "src/assets/content/icons/icons/split.svg", "src/assets/content/icons/icons/spritz.svg", "src/assets/content/icons/icons/support.svg", "src/assets/content/icons/icons/table.svg", "src/assets/content/icons/icons/tag.svg", "src/assets/content/icons/icons/terms.svg", "src/assets/content/icons/icons/thin-plus.svg", "src/assets/content/icons/icons/thumbs-o-up.svg", "src/assets/content/icons/icons/time-left.svg", "src/assets/content/icons/icons/time.svg", "src/assets/content/icons/icons/transfer.svg", "src/assets/content/icons/icons/trash-o.svg", "src/assets/content/icons/icons/unlock-alt.svg", "src/assets/content/icons/icons/upload.svg", "src/assets/content/icons/icons/user-add.svg", "src/assets/content/icons/icons/user-full.svg", "src/assets/content/icons/icons/user-mini.svg", "src/assets/content/icons/icons/wallet.svg", "src/assets/content/icons/icons/warning-black.svg", "src/assets/content/icons/icons/warning-red.svg", "src/assets/content/icons/icons/withdrawal.svg", "src/assets/content/icons/nopack/animated-error.svg", "src/assets/content/icons/nopack/animated-fixed-loader.svg", "src/assets/content/icons/nopack/animated-loader.svg", "src/assets/content/icons/nopack/animated-success.svg", "src/assets/content/icons/nopack/animated-warning.svg", "src/assets/content/icons/nopack/asana.svg", "src/assets/content/icons/nopack/badflag.svg", "src/assets/content/icons/nopack/bill-animated.svg", "src/assets/content/icons/app/devices/android.svg", "src/assets/content/icons/app/devices/apple.svg", "src/assets/content/icons/app/devices/unknown.svg", "src/assets/content/icons/app/devices/windows.svg", "src/assets/content/icons/icons/app/2fa-icon.svg", "src/assets/content/icons/icons/app/accounts.svg", "src/assets/content/icons/icons/app/bill.svg", "src/assets/content/icons/icons/app/cactus.svg", "src/assets/content/icons/icons/app/confirmation.svg", "src/assets/content/icons/icons/app/gift-card.svg", "src/assets/content/icons/icons/app/gift.svg", "src/assets/content/icons/icons/app/pay-bill.svg", "src/assets/content/icons/icons/app/phone-ver.svg", "src/assets/content/icons/icons/app/plug-app.svg", "src/assets/content/icons/icons/app/qr.svg", "src/assets/content/icons/icons/app/saving2.svg", "src/assets/content/icons/icons/app/stats.svg", "src/assets/content/icons/icons/app/transfer-icon.svg", "src/assets/content/icons/icons/app/trends.svg", "src/assets/content/icons/icons/app/wallet2.svg", "src/assets/content/icons/icons/crypto/$pac.svg", "src/assets/content/icons/icons/crypto/0xbtc.svg", "src/assets/content/icons/icons/crypto/1inch.svg", "src/assets/content/icons/icons/crypto/2give.svg", "src/assets/content/icons/icons/crypto/aave.svg", "src/assets/content/icons/icons/crypto/abt.svg", "src/assets/content/icons/icons/crypto/act.svg", "src/assets/content/icons/icons/crypto/actn.svg", "src/assets/content/icons/icons/crypto/ada.svg", "src/assets/content/icons/icons/crypto/add.svg", "src/assets/content/icons/icons/crypto/adx.svg", "src/assets/content/icons/icons/crypto/ae.svg", "src/assets/content/icons/icons/crypto/aeon.svg", "src/assets/content/icons/icons/crypto/aeur.svg", "src/assets/content/icons/icons/crypto/agi.svg", "src/assets/content/icons/icons/crypto/agrs.svg", "src/assets/content/icons/icons/crypto/aion.svg", "src/assets/content/icons/icons/crypto/algo.svg", "src/assets/content/icons/icons/crypto/amb.svg", "src/assets/content/icons/icons/crypto/amp.svg", "src/assets/content/icons/icons/crypto/ampl.svg", "src/assets/content/icons/icons/crypto/ankr.svg", "src/assets/content/icons/icons/crypto/ant.svg", "src/assets/content/icons/icons/crypto/ape.svg", "src/assets/content/icons/icons/crypto/apex.svg", "src/assets/content/icons/icons/crypto/appc.svg", "src/assets/content/icons/icons/crypto/arb.svg", "src/assets/content/icons/icons/crypto/arbevm.svg", "src/assets/content/icons/icons/crypto/ardr.svg", "src/assets/content/icons/icons/crypto/arg.svg", "src/assets/content/icons/icons/crypto/ark.svg", "src/assets/content/icons/icons/crypto/arn.svg", "src/assets/content/icons/icons/crypto/arnx.svg", "src/assets/content/icons/icons/crypto/ary.svg", "src/assets/content/icons/icons/crypto/ast.svg", "src/assets/content/icons/icons/crypto/atlas.svg", "src/assets/content/icons/icons/crypto/atm.svg", "src/assets/content/icons/icons/crypto/atom.svg", "src/assets/content/icons/icons/crypto/audr.svg", "src/assets/content/icons/icons/crypto/aury.svg", "src/assets/content/icons/icons/crypto/auto.svg", "src/assets/content/icons/icons/crypto/avax.svg", "src/assets/content/icons/icons/crypto/aywa.svg", "src/assets/content/icons/icons/crypto/bab.svg", "src/assets/content/icons/icons/crypto/bal.svg", "src/assets/content/icons/icons/crypto/band.svg", "src/assets/content/icons/icons/crypto/base.svg", "src/assets/content/icons/icons/crypto/baseevm.svg", "src/assets/content/icons/icons/crypto/bat.svg", "src/assets/content/icons/icons/crypto/bay.svg", "src/assets/content/icons/icons/crypto/bbbtc.svg", "src/assets/content/icons/icons/crypto/bbeth.svg", "src/assets/content/icons/icons/crypto/bbusdc.svg", "src/assets/content/icons/icons/crypto/bbusdt.svg", "src/assets/content/icons/icons/crypto/bcbc.svg", "src/assets/content/icons/icons/crypto/bcc.svg", "src/assets/content/icons/icons/crypto/bcd.svg", "src/assets/content/icons/icons/crypto/bch.svg", "src/assets/content/icons/icons/crypto/bcio.svg", "src/assets/content/icons/icons/crypto/bcn.svg", "src/assets/content/icons/icons/crypto/bco.svg", "src/assets/content/icons/icons/crypto/bcpt.svg", "src/assets/content/icons/icons/crypto/bdl.svg", "src/assets/content/icons/icons/crypto/beam.svg", "src/assets/content/icons/icons/crypto/bel.svg", "src/assets/content/icons/icons/crypto/bela.svg", "src/assets/content/icons/icons/crypto/bell.svg", "src/assets/content/icons/icons/crypto/bix.svg", "src/assets/content/icons/icons/crypto/blcn.svg", "src/assets/content/icons/icons/crypto/blk.svg", "src/assets/content/icons/icons/crypto/block.svg", "src/assets/content/icons/icons/crypto/blz.svg", "src/assets/content/icons/icons/crypto/bnana.svg", "src/assets/content/icons/icons/crypto/bnb.svg", "src/assets/content/icons/icons/crypto/bnt.svg", "src/assets/content/icons/icons/crypto/bnty.svg", "src/assets/content/icons/icons/crypto/booty.svg", "src/assets/content/icons/icons/crypto/bos.svg", "src/assets/content/icons/icons/crypto/bpt.svg", "src/assets/content/icons/icons/crypto/bq.svg", "src/assets/content/icons/icons/crypto/brd.svg", "src/assets/content/icons/icons/crypto/bsd.svg", "src/assets/content/icons/icons/crypto/bsv.svg", "src/assets/content/icons/icons/crypto/btc.svg", "src/assets/content/icons/icons/crypto/btcd.svg", "src/assets/content/icons/icons/crypto/btch.svg", "src/assets/content/icons/icons/crypto/btcp.svg", "src/assets/content/icons/icons/crypto/btcz.svg", "src/assets/content/icons/icons/crypto/btdx.svg", "src/assets/content/icons/icons/crypto/btg.svg", "src/assets/content/icons/icons/crypto/btm.svg", "src/assets/content/icons/icons/crypto/bts.svg", "src/assets/content/icons/icons/crypto/btt.svg", "src/assets/content/icons/icons/crypto/btx.svg", "src/assets/content/icons/icons/crypto/burst.svg", "src/assets/content/icons/icons/crypto/bze.svg", "src/assets/content/icons/icons/crypto/call.svg", "src/assets/content/icons/icons/crypto/cc.svg", "src/assets/content/icons/icons/crypto/cdn.svg", "src/assets/content/icons/icons/crypto/cdt.svg", "src/assets/content/icons/icons/crypto/cenz.svg", "src/assets/content/icons/icons/crypto/chain.svg", "src/assets/content/icons/icons/crypto/chat.svg", "src/assets/content/icons/icons/crypto/chips.svg", "src/assets/content/icons/icons/crypto/chsb.svg", "src/assets/content/icons/icons/crypto/chz.svg", "src/assets/content/icons/icons/crypto/cix.svg", "src/assets/content/icons/icons/crypto/clam.svg", "src/assets/content/icons/icons/crypto/cloak.svg", "src/assets/content/icons/icons/crypto/cmm.svg", "src/assets/content/icons/icons/crypto/cmt.svg", "src/assets/content/icons/icons/crypto/cnd.svg", "src/assets/content/icons/icons/crypto/cnx.svg", "src/assets/content/icons/icons/crypto/cny.svg", "src/assets/content/icons/icons/crypto/cob.svg", "src/assets/content/icons/icons/crypto/colx.svg", "src/assets/content/icons/icons/crypto/comp.svg", "src/assets/content/icons/icons/crypto/coqui.svg", "src/assets/content/icons/icons/crypto/cred.svg", "src/assets/content/icons/icons/crypto/crpt.svg", "src/assets/content/icons/icons/crypto/crv.svg", "src/assets/content/icons/icons/crypto/crw.svg", "src/assets/content/icons/icons/crypto/cs.svg", "src/assets/content/icons/icons/crypto/ctr.svg", "src/assets/content/icons/icons/crypto/ctxc.svg", "src/assets/content/icons/icons/crypto/cvc.svg", "src/assets/content/icons/icons/crypto/d.svg", "src/assets/content/icons/icons/crypto/dai.svg", "src/assets/content/icons/icons/crypto/dash.svg", "src/assets/content/icons/icons/crypto/dat.svg", "src/assets/content/icons/icons/crypto/data.svg", "src/assets/content/icons/icons/crypto/dbc.svg", "src/assets/content/icons/icons/crypto/dcn.svg", "src/assets/content/icons/icons/crypto/dcr.svg", "src/assets/content/icons/icons/crypto/deez.svg", "src/assets/content/icons/icons/crypto/dent.svg", "src/assets/content/icons/icons/crypto/dew.svg", "src/assets/content/icons/icons/crypto/dgb.svg", "src/assets/content/icons/icons/crypto/dgd.svg", "src/assets/content/icons/icons/crypto/dlt.svg", "src/assets/content/icons/icons/crypto/dnt.svg", "src/assets/content/icons/icons/crypto/dock.svg", "src/assets/content/icons/icons/crypto/doge.svg", "src/assets/content/icons/icons/crypto/dot.svg", "src/assets/content/icons/icons/crypto/drgn.svg", "src/assets/content/icons/icons/crypto/drop.svg", "src/assets/content/icons/icons/crypto/dta.svg", "src/assets/content/icons/icons/crypto/dth.svg", "src/assets/content/icons/icons/crypto/dtr.svg", "src/assets/content/icons/icons/crypto/ebst.svg", "src/assets/content/icons/icons/crypto/eca.svg", "src/assets/content/icons/icons/crypto/edg.svg", "src/assets/content/icons/icons/crypto/edo.svg", "src/assets/content/icons/icons/crypto/edoge.svg", "src/assets/content/icons/icons/crypto/ela.svg", "src/assets/content/icons/icons/crypto/elec.svg", "src/assets/content/icons/icons/crypto/elf.svg", "src/assets/content/icons/icons/crypto/elix.svg", "src/assets/content/icons/icons/crypto/ella.svg", "src/assets/content/icons/icons/crypto/emb.svg", "src/assets/content/icons/icons/crypto/emc.svg", "src/assets/content/icons/icons/crypto/emc2.svg", "src/assets/content/icons/icons/crypto/eng.svg", "src/assets/content/icons/icons/crypto/enj.svg", "src/assets/content/icons/icons/crypto/entrp.svg", "src/assets/content/icons/icons/crypto/eon.svg", "src/assets/content/icons/icons/crypto/eop.svg", "src/assets/content/icons/icons/crypto/eos.svg", "src/assets/content/icons/icons/crypto/eqli.svg", "src/assets/content/icons/icons/crypto/equa.svg", "src/assets/content/icons/icons/crypto/etc.svg", "src/assets/content/icons/icons/crypto/eth.svg", "src/assets/content/icons/icons/crypto/ethfi.svg", "src/assets/content/icons/icons/crypto/ethos.svg", "src/assets/content/icons/icons/crypto/etn.svg", "src/assets/content/icons/icons/crypto/etp.svg", "src/assets/content/icons/icons/crypto/eur.svg", "src/assets/content/icons/icons/crypto/eurc.svg", "src/assets/content/icons/icons/crypto/eurt.svg", "src/assets/content/icons/icons/crypto/evx.svg", "src/assets/content/icons/icons/crypto/exmo.svg", "src/assets/content/icons/icons/crypto/exp.svg", "src/assets/content/icons/icons/crypto/fair.svg", "src/assets/content/icons/icons/crypto/fct.svg", "src/assets/content/icons/icons/crypto/fida.svg", "src/assets/content/icons/icons/crypto/fil.svg", "src/assets/content/icons/icons/crypto/fjc.svg", "src/assets/content/icons/icons/crypto/fldc.svg", "src/assets/content/icons/icons/crypto/flo.svg", "src/assets/content/icons/icons/crypto/floki.svg", "src/assets/content/icons/icons/crypto/flux.svg", "src/assets/content/icons/icons/crypto/fsn.svg", "src/assets/content/icons/icons/crypto/ftc.svg", "src/assets/content/icons/icons/crypto/fuel.svg", "src/assets/content/icons/icons/crypto/fun.svg", "src/assets/content/icons/icons/crypto/game.svg", "src/assets/content/icons/icons/crypto/gas.svg", "src/assets/content/icons/icons/crypto/gbp.svg", "src/assets/content/icons/icons/crypto/gbx.svg", "src/assets/content/icons/icons/crypto/gbyte.svg", "src/assets/content/icons/icons/crypto/generic.svg", "src/assets/content/icons/icons/crypto/gin.svg", "src/assets/content/icons/icons/crypto/glxt.svg", "src/assets/content/icons/icons/crypto/gmr.svg", "src/assets/content/icons/icons/crypto/gmt.svg", "src/assets/content/icons/icons/crypto/gno.svg", "src/assets/content/icons/icons/crypto/gnt.svg", "src/assets/content/icons/icons/crypto/gold.svg", "src/assets/content/icons/icons/crypto/grc.svg", "src/assets/content/icons/icons/crypto/grin.svg", "src/assets/content/icons/icons/crypto/grs.svg", "src/assets/content/icons/icons/crypto/grt.svg", "src/assets/content/icons/icons/crypto/gsc.svg", "src/assets/content/icons/icons/crypto/gto.svg", "src/assets/content/icons/icons/crypto/gup.svg", "src/assets/content/icons/icons/crypto/gusd.svg", "src/assets/content/icons/icons/crypto/gvt.svg", "src/assets/content/icons/icons/crypto/gxs.svg", "src/assets/content/icons/icons/crypto/gzr.svg", "src/assets/content/icons/icons/crypto/hight.svg", "src/assets/content/icons/icons/crypto/hns.svg", "src/assets/content/icons/icons/crypto/hodl.svg", "src/assets/content/icons/icons/crypto/hot.svg", "src/assets/content/icons/icons/crypto/hpb.svg", "src/assets/content/icons/icons/crypto/hsr.svg", "src/assets/content/icons/icons/crypto/ht.svg", "src/assets/content/icons/icons/crypto/html.svg", "src/assets/content/icons/icons/crypto/huc.svg", "src/assets/content/icons/icons/crypto/husd.svg", "src/assets/content/icons/icons/crypto/hush.svg", "src/assets/content/icons/icons/crypto/icn.svg", "src/assets/content/icons/icons/crypto/icp.svg", "src/assets/content/icons/icons/crypto/icx.svg", "src/assets/content/icons/icons/crypto/ignis.svg", "src/assets/content/icons/icons/crypto/ilk.svg", "src/assets/content/icons/icons/crypto/ink.svg", "src/assets/content/icons/icons/crypto/ins.svg", "src/assets/content/icons/icons/crypto/ion.svg", "src/assets/content/icons/icons/crypto/iop.svg", "src/assets/content/icons/icons/crypto/iost.svg", "src/assets/content/icons/icons/crypto/iotx.svg", "src/assets/content/icons/icons/crypto/iq.svg", "src/assets/content/icons/icons/crypto/itc.svg", "src/assets/content/icons/icons/crypto/jkc.svg", "src/assets/content/icons/icons/crypto/jnt.svg", "src/assets/content/icons/icons/crypto/jpy.svg", "src/assets/content/icons/icons/crypto/kas.svg", "src/assets/content/icons/icons/crypto/kcs.svg", "src/assets/content/icons/icons/crypto/kda.svg", "src/assets/content/icons/icons/crypto/kin.svg", "src/assets/content/icons/icons/crypto/klown.svg", "src/assets/content/icons/icons/crypto/kmd.svg", "src/assets/content/icons/icons/crypto/knc.svg", "src/assets/content/icons/icons/crypto/krb.svg", "src/assets/content/icons/icons/crypto/ksm.svg", "src/assets/content/icons/icons/crypto/lbc.svg", "src/assets/content/icons/icons/crypto/lend.svg", "src/assets/content/icons/icons/crypto/leo.svg", "src/assets/content/icons/icons/crypto/link.svg", "src/assets/content/icons/icons/crypto/lkk.svg", "src/assets/content/icons/icons/crypto/lky.svg", "src/assets/content/icons/icons/crypto/loom.svg", "src/assets/content/icons/icons/crypto/lpt.svg", "src/assets/content/icons/icons/crypto/lrc.svg", "src/assets/content/icons/icons/crypto/lsk.svg", "src/assets/content/icons/icons/crypto/ltc.svg", "src/assets/content/icons/icons/crypto/lun.svg", "src/assets/content/icons/icons/crypto/maid.svg", "src/assets/content/icons/icons/crypto/mana.svg", "src/assets/content/icons/icons/crypto/matic.svg", "src/assets/content/icons/icons/crypto/max.svg", "src/assets/content/icons/icons/crypto/mcap.svg", "src/assets/content/icons/icons/crypto/mco.svg", "src/assets/content/icons/icons/crypto/mda.svg", "src/assets/content/icons/icons/crypto/mds.svg", "src/assets/content/icons/icons/crypto/med.svg", "src/assets/content/icons/icons/crypto/meetone.svg", "src/assets/content/icons/icons/crypto/mft.svg", "src/assets/content/icons/icons/crypto/miota.svg", "src/assets/content/icons/icons/crypto/mith.svg", "src/assets/content/icons/icons/crypto/mkr.svg", "src/assets/content/icons/icons/crypto/mln.svg", "src/assets/content/icons/icons/crypto/mnx.svg", "src/assets/content/icons/icons/crypto/mnz.svg", "src/assets/content/icons/icons/crypto/moac.svg", "src/assets/content/icons/icons/crypto/mod.svg", "src/assets/content/icons/icons/crypto/mona.svg", "src/assets/content/icons/icons/crypto/msr.svg", "src/assets/content/icons/icons/crypto/mth.svg", "src/assets/content/icons/icons/crypto/mtl.svg", "src/assets/content/icons/icons/crypto/music.svg", "src/assets/content/icons/icons/crypto/mzc.svg", "src/assets/content/icons/icons/crypto/nano.svg", "src/assets/content/icons/icons/crypto/nas.svg", "src/assets/content/icons/icons/crypto/nav.svg", "src/assets/content/icons/icons/crypto/ncash.svg", "src/assets/content/icons/icons/crypto/ndz.svg", "src/assets/content/icons/icons/crypto/nebl.svg", "src/assets/content/icons/icons/crypto/neo.svg", "src/assets/content/icons/icons/crypto/neos.svg", "src/assets/content/icons/icons/crypto/neu.svg", "src/assets/content/icons/icons/crypto/nexo.svg", "src/assets/content/icons/icons/crypto/ngc.svg", "src/assets/content/icons/icons/crypto/nio.svg", "src/assets/content/icons/icons/crypto/nkn.svg", "src/assets/content/icons/icons/crypto/nlc2.svg", "src/assets/content/icons/icons/crypto/nlg.svg", "src/assets/content/icons/icons/crypto/nmc.svg", "src/assets/content/icons/icons/crypto/nmr.svg", "src/assets/content/icons/icons/crypto/npxs.svg", "src/assets/content/icons/icons/crypto/ntbc.svg", "src/assets/content/icons/icons/crypto/nuls.svg", "src/assets/content/icons/icons/crypto/nxs.svg", "src/assets/content/icons/icons/crypto/nxt.svg", "src/assets/content/icons/icons/crypto/oax.svg", "src/assets/content/icons/icons/crypto/ok.svg", "src/assets/content/icons/icons/crypto/omg.svg", "src/assets/content/icons/icons/crypto/omni.svg", "src/assets/content/icons/icons/crypto/one.svg", "src/assets/content/icons/icons/crypto/ong.svg", "src/assets/content/icons/icons/crypto/ont.svg", "src/assets/content/icons/icons/crypto/oot.svg", "src/assets/content/icons/icons/crypto/op.svg", "src/assets/content/icons/icons/crypto/opevm.svg", "src/assets/content/icons/icons/crypto/ost.svg", "src/assets/content/icons/icons/crypto/ox.svg", "src/assets/content/icons/icons/crypto/oxt.svg", "src/assets/content/icons/icons/crypto/oxy.svg", "src/assets/content/icons/icons/crypto/part.svg", "src/assets/content/icons/icons/crypto/pasc.svg", "src/assets/content/icons/icons/crypto/pasl.svg", "src/assets/content/icons/icons/crypto/pax.svg", "src/assets/content/icons/icons/crypto/paxg.svg", "src/assets/content/icons/icons/crypto/pay.svg", "src/assets/content/icons/icons/crypto/payx.svg", "src/assets/content/icons/icons/crypto/pep.svg", "src/assets/content/icons/icons/crypto/pepe.svg", "src/assets/content/icons/icons/crypto/pink.svg", "src/assets/content/icons/icons/crypto/pirl.svg", "src/assets/content/icons/icons/crypto/pivx.svg", "src/assets/content/icons/icons/crypto/plr.svg", "src/assets/content/icons/icons/crypto/poa.svg", "src/assets/content/icons/icons/crypto/poe.svg", "src/assets/content/icons/icons/crypto/polis.svg", "src/assets/content/icons/icons/crypto/poly.svg", "src/assets/content/icons/icons/crypto/pot.svg", "src/assets/content/icons/icons/crypto/powr.svg", "src/assets/content/icons/icons/crypto/ppc.svg", "src/assets/content/icons/icons/crypto/ppp.svg", "src/assets/content/icons/icons/crypto/ppt.svg", "src/assets/content/icons/icons/crypto/pre.svg", "src/assets/content/icons/icons/crypto/prl.svg", "src/assets/content/icons/icons/crypto/pungo.svg", "src/assets/content/icons/icons/crypto/pura.svg", "src/assets/content/icons/icons/crypto/pyusd.svg", "src/assets/content/icons/icons/crypto/qash.svg", "src/assets/content/icons/icons/crypto/qiwi.svg", "src/assets/content/icons/icons/crypto/qlc.svg", "src/assets/content/icons/icons/crypto/qnt.svg", "src/assets/content/icons/icons/crypto/qrl.svg", "src/assets/content/icons/icons/crypto/qsp.svg", "src/assets/content/icons/icons/crypto/qtum.svg", "src/assets/content/icons/icons/crypto/r.svg", "src/assets/content/icons/icons/crypto/rads.svg", "src/assets/content/icons/icons/crypto/rap.svg", "src/assets/content/icons/icons/crypto/ray.svg", "src/assets/content/icons/icons/crypto/rcn.svg", "src/assets/content/icons/icons/crypto/rdd.svg", "src/assets/content/icons/icons/crypto/rdn.svg", "src/assets/content/icons/icons/crypto/ren.svg", "src/assets/content/icons/icons/crypto/rep.svg", "src/assets/content/icons/icons/crypto/repv2.svg", "src/assets/content/icons/icons/crypto/req.svg", "src/assets/content/icons/icons/crypto/rhoc.svg", "src/assets/content/icons/icons/crypto/ric.svg", "src/assets/content/icons/icons/crypto/rise.svg", "src/assets/content/icons/icons/crypto/rlc.svg", "src/assets/content/icons/icons/crypto/rpx.svg", "src/assets/content/icons/icons/crypto/rub.svg", "src/assets/content/icons/icons/crypto/rvn.svg", "src/assets/content/icons/icons/crypto/ryo.svg", "src/assets/content/icons/icons/crypto/safe.svg", "src/assets/content/icons/icons/crypto/safemoon.svg", "src/assets/content/icons/icons/crypto/sai.svg", "src/assets/content/icons/icons/crypto/salt.svg", "src/assets/content/icons/icons/crypto/san.svg", "src/assets/content/icons/icons/crypto/sand.svg", "src/assets/content/icons/icons/crypto/sbd.svg", "src/assets/content/icons/icons/crypto/sberbank.svg", "src/assets/content/icons/icons/crypto/sc.svg", "src/assets/content/icons/icons/crypto/ser.svg", "src/assets/content/icons/icons/crypto/shift.svg", "src/assets/content/icons/icons/crypto/sib.svg", "src/assets/content/icons/icons/crypto/sin.svg", "src/assets/content/icons/icons/crypto/skl.svg", "src/assets/content/icons/icons/crypto/sky.svg", "src/assets/content/icons/icons/crypto/slr.svg", "src/assets/content/icons/icons/crypto/sls.svg", "src/assets/content/icons/icons/crypto/smart.svg", "src/assets/content/icons/icons/crypto/sngls.svg", "src/assets/content/icons/icons/crypto/snm.svg", "src/assets/content/icons/icons/crypto/snt.svg", "src/assets/content/icons/icons/crypto/snx.svg", "src/assets/content/icons/icons/crypto/soc.svg", "src/assets/content/icons/icons/crypto/sol.svg", "src/assets/content/icons/icons/crypto/spacehbit.svg", "src/assets/content/icons/icons/crypto/spank.svg", "src/assets/content/icons/icons/crypto/sphtx.svg", "src/assets/content/icons/icons/crypto/srn.svg", "src/assets/content/icons/icons/crypto/stak.svg", "src/assets/content/icons/icons/crypto/start.svg", "src/assets/content/icons/icons/crypto/steem.svg", "src/assets/content/icons/icons/crypto/storj.svg", "src/assets/content/icons/icons/crypto/storm.svg", "src/assets/content/icons/icons/crypto/stox.svg", "src/assets/content/icons/icons/crypto/stq.svg", "src/assets/content/icons/icons/crypto/strat.svg", "src/assets/content/icons/icons/crypto/stx.svg", "src/assets/content/icons/icons/crypto/sub.svg", "src/assets/content/icons/icons/crypto/sui.svg", "src/assets/content/icons/icons/crypto/sumo.svg", "src/assets/content/icons/icons/crypto/sushi.svg", "src/assets/content/icons/icons/crypto/syn.svg", "src/assets/content/icons/icons/crypto/sys.svg", "src/assets/content/icons/icons/crypto/taas.svg", "src/assets/content/icons/icons/crypto/tau.svg", "src/assets/content/icons/icons/crypto/tbx.svg", "src/assets/content/icons/icons/crypto/tel.svg", "src/assets/content/icons/icons/crypto/ten.svg", "src/assets/content/icons/icons/crypto/tern.svg", "src/assets/content/icons/icons/crypto/tgch.svg", "src/assets/content/icons/icons/crypto/theta.svg", "src/assets/content/icons/icons/crypto/tix.svg", "src/assets/content/icons/icons/crypto/tkn.svg", "src/assets/content/icons/icons/crypto/tks.svg", "src/assets/content/icons/icons/crypto/tnb.svg", "src/assets/content/icons/icons/crypto/tnc.svg", "src/assets/content/icons/icons/crypto/tnt.svg", "src/assets/content/icons/icons/crypto/tomo.svg", "src/assets/content/icons/icons/crypto/tpay.svg", "src/assets/content/icons/icons/crypto/trig.svg", "src/assets/content/icons/icons/crypto/trtl.svg", "src/assets/content/icons/icons/crypto/tru.svg", "src/assets/content/icons/icons/crypto/trx.svg", "src/assets/content/icons/icons/crypto/tusd.svg", "src/assets/content/icons/icons/crypto/tzc.svg", "src/assets/content/icons/icons/crypto/ubq.svg", "src/assets/content/icons/icons/crypto/uma.svg", "src/assets/content/icons/icons/crypto/uni.svg", "src/assets/content/icons/icons/crypto/unity.svg", "src/assets/content/icons/icons/crypto/usd.svg", "src/assets/content/icons/icons/crypto/usdc.svg", "src/assets/content/icons/icons/crypto/usdt.svg", "src/assets/content/icons/icons/crypto/utk.svg", "src/assets/content/icons/icons/crypto/veri.svg", "src/assets/content/icons/icons/crypto/vet.svg", "src/assets/content/icons/icons/crypto/via.svg", "src/assets/content/icons/icons/crypto/vib.svg", "src/assets/content/icons/icons/crypto/vibe.svg", "src/assets/content/icons/icons/crypto/vivo.svg", "src/assets/content/icons/icons/crypto/vrc.svg", "src/assets/content/icons/icons/crypto/vrsc.svg", "src/assets/content/icons/icons/crypto/vtc.svg", "src/assets/content/icons/icons/crypto/vtho.svg", "src/assets/content/icons/icons/crypto/wabi.svg", "src/assets/content/icons/icons/crypto/wan.svg", "src/assets/content/icons/icons/crypto/waves.svg", "src/assets/content/icons/icons/crypto/wax.svg", "src/assets/content/icons/icons/crypto/wbtc.svg", "src/assets/content/icons/icons/crypto/wcp.svg", "src/assets/content/icons/icons/crypto/wcr.svg", "src/assets/content/icons/icons/crypto/wgr.svg", "src/assets/content/icons/icons/crypto/wicc.svg", "src/assets/content/icons/icons/crypto/wings.svg", "src/assets/content/icons/icons/crypto/wpr.svg", "src/assets/content/icons/icons/crypto/wtc.svg", "src/assets/content/icons/icons/crypto/x.svg", "src/assets/content/icons/icons/crypto/xas.svg", "src/assets/content/icons/icons/crypto/xbc.svg", "src/assets/content/icons/icons/crypto/xbp.svg", "src/assets/content/icons/icons/crypto/xby.svg", "src/assets/content/icons/icons/crypto/xcp.svg", "src/assets/content/icons/icons/crypto/xdn.svg", "src/assets/content/icons/icons/crypto/xem.svg", "src/assets/content/icons/icons/crypto/xin.svg", "src/assets/content/icons/icons/crypto/xlm.svg", "src/assets/content/icons/icons/crypto/xmcc.svg", "src/assets/content/icons/icons/crypto/xmg.svg", "src/assets/content/icons/icons/crypto/xmo.svg", "src/assets/content/icons/icons/crypto/xmr.svg", "src/assets/content/icons/icons/crypto/xmy.svg", "src/assets/content/icons/icons/crypto/xp.svg", "src/assets/content/icons/icons/crypto/xpa.svg", "src/assets/content/icons/icons/crypto/xpm.svg", "src/assets/content/icons/icons/crypto/xpr.svg", "src/assets/content/icons/icons/crypto/xrp.svg", "src/assets/content/icons/icons/crypto/xsg.svg", "src/assets/content/icons/icons/crypto/xtz.svg", "src/assets/content/icons/icons/crypto/xuc.svg", "src/assets/content/icons/icons/crypto/xvc.svg", "src/assets/content/icons/icons/crypto/xvg.svg", "src/assets/content/icons/icons/crypto/xzc.svg", "src/assets/content/icons/icons/crypto/yfi.svg", "src/assets/content/icons/icons/crypto/yoyow.svg", "src/assets/content/icons/icons/crypto/zcl.svg", "src/assets/content/icons/icons/crypto/zec.svg", "src/assets/content/icons/icons/crypto/zel.svg", "src/assets/content/icons/icons/crypto/zen.svg", "src/assets/content/icons/icons/crypto/zest.svg", "src/assets/content/icons/icons/crypto/zil.svg", "src/assets/content/icons/icons/crypto/zilla.svg", "src/assets/content/icons/icons/crypto/zrx.svg", "src/assets/content/icons/icons/filled/bolt.svg", "src/assets/content/icons/icons/outline/activity-heartbeat.svg", "src/assets/content/icons/icons/outline/activity.svg", "src/assets/content/icons/icons/outline/address-book.svg", "src/assets/content/icons/icons/outline/adjustments.svg", "src/assets/content/icons/icons/outline/api-app-off.svg", "src/assets/content/icons/icons/outline/api-app.svg", "src/assets/content/icons/icons/outline/api-off.svg", "src/assets/content/icons/icons/outline/api.svg", "src/assets/content/icons/icons/outline/arrows-split-2.svg", "src/assets/content/icons/icons/outline/blocks.svg", "src/assets/content/icons/icons/outline/book-2.svg", "src/assets/content/icons/icons/outline/caret-up-down.svg", "src/assets/content/icons/icons/outline/chart-histogram.svg", "src/assets/content/icons/icons/outline/click.svg", "src/assets/content/icons/icons/outline/coin.svg", "src/assets/content/icons/icons/outline/coins.svg", "src/assets/content/icons/icons/outline/cpu.svg", "src/assets/content/icons/icons/outline/credit-card-pay.svg", "src/assets/content/icons/icons/outline/file-download.svg", "src/assets/content/icons/icons/outline/file-invoice.svg", "src/assets/content/icons/icons/outline/file-upload.svg", "src/assets/content/icons/icons/outline/filter-plus.svg", "src/assets/content/icons/icons/outline/filter.svg", "src/assets/content/icons/icons/outline/gas-station.svg", "src/assets/content/icons/icons/outline/info.svg", "src/assets/content/icons/icons/outline/invoice.svg", "src/assets/content/icons/icons/outline/key.svg", "src/assets/content/icons/icons/outline/layers.svg", "src/assets/content/icons/icons/outline/login-2.svg", "src/assets/content/icons/icons/outline/login.svg", "src/assets/content/icons/icons/outline/logout-2.svg", "src/assets/content/icons/icons/outline/logout.svg", "src/assets/content/icons/icons/outline/notification-off.svg", "src/assets/content/icons/icons/outline/notification.svg", "src/assets/content/icons/icons/outline/plug-connected.svg", "src/assets/content/icons/icons/outline/plug.svg", "src/assets/content/icons/icons/outline/receipt.svg", "src/assets/content/icons/icons/outline/sandbox.svg", "src/assets/content/icons/icons/outline/settings.svg", "src/assets/content/icons/icons/outline/shield-checkered.svg", "src/assets/content/icons/icons/outline/shield.svg", "src/assets/content/icons/icons/outline/shopping-cart.svg", "src/assets/content/icons/icons/outline/square-arrow-down.svg", "src/assets/content/icons/icons/outline/square-arrow-left.svg", "src/assets/content/icons/icons/outline/square-arrow-right.svg", "src/assets/content/icons/icons/outline/square-arrow-up.svg", "src/assets/content/icons/icons/outline/square-rounded-arrow-down.svg", "src/assets/content/icons/icons/outline/square-rounded-arrow-left.svg", "src/assets/content/icons/icons/outline/square-rounded-arrow-right.svg", "src/assets/content/icons/icons/outline/square-rounded-arrow-up.svg", "src/assets/content/icons/icons/outline/square-rounded-check.svg", "src/assets/content/icons/icons/outline/trending-down.svg", "src/assets/content/icons/icons/outline/trending-up.svg", "src/assets/content/icons/icons/outline/user-check.svg", "src/assets/content/icons/icons/outline/user-plus.svg", "src/assets/content/icons/icons/outline/user-share.svg", "src/assets/content/icons/icons/outline/user-sort.svg", "src/assets/content/icons/icons/outline/user-square.svg", "src/assets/content/icons/icons/outline/users.svg", "src/assets/content/icons/icons/outline/viewport-narrow.svg", "src/assets/content/icons/icons/outline/viewport-short.svg", "src/assets/content/icons/icons/outline/viewport-tall.svg", "src/assets/content/icons/icons/outline/viewport-wide.svg", "src/assets/content/icons/icons/outline/wallet-add.svg", "src/assets/content/icons/icons/outline/wallet.svg", "src/assets/content/icons/icons/outline/wand.svg", "src/assets/content/icons/icons/outline/whale.svg", "src/assets/content/icons/nopack/multicolor/mc-accounts.svg", "src/assets/content/icons/nopack/multicolor/mc-deposit.svg", "src/assets/content/icons/nopack/multicolor/mc-exchanges.svg", "src/assets/content/icons/nopack/multicolor/mc-giftcards.svg", "src/assets/content/icons/nopack/multicolor/mc-logoff.svg", "src/assets/content/icons/nopack/multicolor/mc-newcustomer.svg", "src/assets/content/icons/nopack/multicolor/mc-paybills.svg", "src/assets/content/icons/nopack/multicolor/mc-proxies.svg", "src/assets/content/icons/nopack/multicolor/mc-recipients.svg", "src/assets/content/icons/nopack/multicolor/mc-recurringdeposit.svg", "src/assets/content/icons/nopack/multicolor/mc-scheduledpay.svg", "src/assets/content/icons/nopack/multicolor/mc-settings.svg", "src/assets/content/icons/nopack/multicolor/mc-switch.svg", "src/assets/content/icons/nopack/multicolor/mc-transfer.svg", "src/assets/content/icons/nopack/multicolor/mc-users.svg", "src/assets/content/icons/nopack/multicolor/mc-wallet.svg", "src/assets/content/icons/nopack/multicolor/mc-wire.svg", "src/assets/content/icons/nopack/multicolor/mc-withdraw.svg", "src/assets/content/icons/icons/app/devices/android.svg", "src/assets/content/icons/icons/app/devices/apple.svg", "src/assets/content/icons/icons/app/devices/unknown.svg", "src/assets/content/icons/icons/app/devices/windows.svg"];
function zs(s, c, t) {
  const n = s.slice();
  return n[11] = c[t], n;
}
function wc(s) {
  let c, t = (
    /*filteredIcons*/
    s[2].length + ""
  ), n, i;
  return {
    c() {
      c = T("p"), n = P(t), i = P(" icons found"), k(c, "class", "results-count svelte-5kc3lu");
    },
    m(o, e) {
      O(o, c, e), w(c, n), w(c, i);
    },
    p(o, e) {
      e & /*filteredIcons*/
      4 && t !== (t = /*filteredIcons*/
      o[2].length + "") && ls(n, t);
    },
    d(o) {
      o && S(c);
    }
  };
}
function kc(s) {
  let c, t, n, i;
  return {
    c() {
      c = T("p"), t = P('No icons found matching "'), n = P(
        /*searchQuery*/
        s[1]
      ), i = P('"'), k(c, "class", "no-results svelte-5kc3lu");
    },
    m(o, e) {
      O(o, c, e), w(c, t), w(c, n), w(c, i);
    },
    p(o, e) {
      e & /*searchQuery*/
      2 && ls(
        n,
        /*searchQuery*/
        o[1]
      );
    },
    d(o) {
      o && S(c);
    }
  };
}
function qs(s, c) {
  let t, n, i, o, e, r, u = ts(
    /*iconFile*/
    c[11]
  ) + "", v, y, l, d;
  function a() {
    return (
      /*click_handler*/
      c[7](
        /*iconFile*/
        c[11]
      )
    );
  }
  return {
    key: s,
    first: null,
    c() {
      t = T("div"), n = T("img"), e = A(), r = T("span"), v = P(u), y = A(), k(n, "class", "icon-image svelte-5kc3lu"), ds(n.src, i = `${Hs}/${/*iconFile*/
      c[11]}`) || k(n, "src", i), k(n, "alt", o = ts(
        /*iconFile*/
        c[11]
      )), k(n, "loading", "lazy"), k(r, "class", "wb-all svelte-5kc3lu"), k(t, "class", "icon-results__cell svelte-5kc3lu"), this.first = t;
    },
    m(p, g) {
      O(p, t, g), w(t, n), w(t, e), w(t, r), w(r, v), w(t, y), l || (d = [
        V(t, "click", a),
        V(t, "mouseover", Tc),
        V(t, "mouseleave", Ic)
      ], l = !0);
    },
    p(p, g) {
      c = p, g & /*row*/
      1024 && !ds(n.src, i = `${Hs}/${/*iconFile*/
      c[11]}`) && k(n, "src", i), g & /*row*/
      1024 && o !== (o = ts(
        /*iconFile*/
        c[11]
      )) && k(n, "alt", o), g & /*row*/
      1024 && u !== (u = ts(
        /*iconFile*/
        c[11]
      ) + "") && ls(v, u);
    },
    d(p) {
      p && S(t), l = !1, R(d);
    }
  };
}
function xc(s) {
  let c, t = [], n = /* @__PURE__ */ new Map(), i = es(
    /*row*/
    s[10]
  );
  const o = (e) => (
    /*iconFile*/
    e[11]
  );
  for (let e = 0; e < i.length; e += 1) {
    let r = zs(s, i, e), u = o(r);
    n.set(u, t[e] = qs(u, r));
  }
  return {
    c() {
      c = T("div");
      for (let e = 0; e < t.length; e += 1)
        t[e].c();
      k(c, "slot", "item"), k(c, "class", "icon-row svelte-5kc3lu"), x(c, "height", Rs + "px");
    },
    m(e, r) {
      O(e, c, r);
      for (let u = 0; u < t.length; u += 1)
        t[u] && t[u].m(c, null);
    },
    p(e, r) {
      r & /*handleClick, row, handleMouseOver, handleMouseLeave, getIconName, LOCALHOST*/
      1024 && (i = es(
        /*row*/
        e[10]
      ), t = pc(t, r, o, 1, e, i, n, c, gc, qs, null, zs));
    },
    d(e) {
      e && S(c);
      for (let r = 0; r < t.length; r += 1)
        t[r].d();
    }
  };
}
function zc(s) {
  let c, t, n, i, o, e, r, u, v, y, l, d, a, p, g, m, _, E;
  function C(b, h) {
    return (
      /*filteredIcons*/
      b[2].length === 0 ? kc : wc
    );
  }
  let q = C(s), H = q(s);
  return p = new _c({
    props: {
      items: (
        /*rows*/
        s[3]
      ),
      itemHeight: Rs,
      $$slots: {
        item: [
          xc,
          ({ item: b }) => ({ 10: b }),
          ({ item: b }) => b ? 1024 : 0
        ]
      },
      $$scope: { ctx: s }
    }
  }), {
    c() {
      c = T("div"), c.innerHTML = "<span>Copied to clipboard successfully.</span>", t = A(), n = T("div"), i = T("div"), o = T("h1"), o.textContent = "BBA Icons Package", e = A(), r = T("p"), r.textContent = `Click on icons to copy path and name for use in BBA's "SvgIcon" components.`, u = A(), v = T("div"), y = T("input"), l = A(), H.c(), d = A(), a = T("div"), vc(p.$$.fragment), k(c, "id", "note"), x(c, "display", "none"), x(c, "position", "fixed"), x(c, "top", "0"), x(c, "left", "0"), x(c, "width", "100%"), x(c, "background", "green"), x(c, "color", "white"), x(c, "text-align", "center"), x(c, "padding", "10px"), x(c, "font-size", "15px"), x(c, "font-weight", "bold"), k(r, "class", "lead"), k(y, "type", "text"), k(y, "placeholder", "Search icons..."), k(y, "class", "search-input svelte-5kc3lu"), k(y, "aria-label", "Search icons"), k(v, "class", "search-container svelte-5kc3lu"), k(i, "class", "desc"), k(a, "class", "icon-list svelte-5kc3lu"), U(() => (
        /*div3_elementresize_handler*/
        s[8].call(a)
      )), k(n, "class", "content svelte-5kc3lu");
    },
    m(b, h) {
      O(b, c, h), O(b, t, h), O(b, n, h), w(n, i), w(i, o), w(i, e), w(i, r), w(i, u), w(i, v), w(v, y), hs(
        y,
        /*searchQuery*/
        s[1]
      ), w(v, l), H.m(v, null), w(n, d), w(n, a), Ws(p, a, null), g = ps(
        a,
        /*div3_elementresize_handler*/
        s[8].bind(a)
      ), m = !0, _ || (E = V(
        y,
        "input",
        /*input_input_handler*/
        s[6]
      ), _ = !0);
    },
    p(b, [h]) {
      h & /*searchQuery*/
      2 && y.value !== /*searchQuery*/
      b[1] && hs(
        y,
        /*searchQuery*/
        b[1]
      ), q === (q = C(b)) && H ? H.p(b, h) : (H.d(1), H = q(b), H && (H.c(), H.m(v, null)));
      const I = {};
      h & /*rows*/
      8 && (I.items = /*rows*/
      b[3]), h & /*$$scope, row*/
      17408 && (I.$$scope = { dirty: h, ctx: b }), p.$set(I);
    },
    i(b) {
      m || (N(p.$$.fragment, b), m = !0);
    },
    o(b) {
      Z(p.$$.fragment, b), m = !1;
    },
    d(b) {
      b && (S(c), S(t), S(n)), H.d(), Ds(p), g(), _ = !1, E();
    }
  };
}
const Hs = "http://localhost:5555", qc = 75, Rs = 130;
function Hc(s, c) {
  if (!s.trim()) return c;
  const t = s.toLowerCase().trim().split(/\s+/);
  return c.filter((n) => {
    const i = n.toLowerCase();
    return t.every((o) => i.includes(o));
  });
}
function Tc(s) {
  s.currentTarget.classList.remove("mouseOff"), s.currentTarget.classList.add("mouseOver");
}
function Ic(s) {
  s.currentTarget.classList.remove("mouseOver"), s.currentTarget.classList.add("mouseOff");
}
function Lc(s) {
  const c = s.replace("src/assets/content/icons/", "").replace(".svg", "");
  if (navigator.clipboard) {
    let t = document.getElementById("note");
    if (!t) return;
    navigator.clipboard.writeText(c).then(
      () => {
        t && (t.style.display = "");
      },
      () => {
        t && (t.style.display = "");
      }
    ), setTimeout(
      () => {
        t && (t.style.display = "none");
      },
      3e3
    );
  } else
    alert("Browser doesn't support clipboard");
}
function ts(s) {
  return s.replace("src/assets/content/icons/", "");
}
function Ec(s, c, t) {
  const n = bc;
  let i, o, e = "", r = [], u, v = [];
  As(() => (t(2, r = n), () => {
    u && clearTimeout(u);
  }));
  function y() {
    e = this.value, t(1, e);
  }
  const l = (a) => Lc(a);
  function d() {
    i = this.clientHeight, o = this.clientWidth, t(4, i), t(0, o);
  }
  return s.$$.update = () => {
    if (s.$$.dirty & /*searchTimeout, searchQuery*/
    34 && (u && clearTimeout(u), t(5, u = setTimeout(
      () => {
        t(2, r = Hc(e, n));
      },
      300
    ))), s.$$.dirty & /*containerWidth, filteredIcons, rows*/
    13 && o) {
      const a = Math.max(1, Math.floor((o - 40) / qc));
      t(3, v = []);
      for (let p = 0; p < r.length; p += a)
        v.push(r.slice(p, p + a));
    }
  }, [
    o,
    e,
    r,
    v,
    i,
    u,
    y,
    l,
    d
  ];
}
class Sc extends Vs {
  constructor(c) {
    super(), Fs(this, c, Ec, zc, Ls, {});
  }
}
const Mc = new Sc({
  target: document.body
});
export {
  Mc as default
};
