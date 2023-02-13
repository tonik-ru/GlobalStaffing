function m() {
}
function V(s) {
  return s();
}
function C() {
  return /* @__PURE__ */ Object.create(null);
}
function x(s) {
  s.forEach(V);
}
function F(s) {
  return typeof s == "function";
}
function G(s, t) {
  return s != s ? t == t : s !== t || s && typeof s == "object" || typeof s == "function";
}
let $;
function R(s, t) {
  return $ || ($ = document.createElement("a")), $.href = t, s === $.href;
}
function U(s) {
  return Object.keys(s).length === 0;
}
function W(s, ...t) {
  if (s == null)
    return m;
  const n = s.subscribe(...t);
  return n.unsubscribe ? () => n.unsubscribe() : n;
}
function X(s) {
  let t;
  return W(s, (n) => t = n)(), t;
}
function f(s, t) {
  s.appendChild(t);
}
function q(s, t, n) {
  s.insertBefore(t, n || null);
}
function _(s) {
  s.parentNode.removeChild(s);
}
function Y(s, t) {
  for (let n = 0; n < s.length; n += 1)
    s[n] && s[n].d(t);
}
function b(s) {
  return document.createElement(s);
}
function J(s) {
  return document.createTextNode(s);
}
function L() {
  return J(" ");
}
function M(s, t, n, c) {
  return s.addEventListener(t, n, c), () => s.removeEventListener(t, n, c);
}
function p(s, t, n) {
  n == null ? s.removeAttribute(t) : s.getAttribute(t) !== n && s.setAttribute(t, n);
}
function Z(s) {
  return Array.from(s.childNodes);
}
function d(s, t, n, c) {
  n === null ? s.style.removeProperty(t) : s.style.setProperty(t, n, c ? "important" : "");
}
let z;
function y(s) {
  z = s;
}
const w = [], A = [], T = [], N = [], ss = Promise.resolve();
let j = !1;
function ts() {
  j || (j = !0, ss.then(K));
}
function I(s) {
  T.push(s);
}
const O = /* @__PURE__ */ new Set();
let E = 0;
function K() {
  const s = z;
  do {
    for (; E < w.length; ) {
      const t = w[E];
      E++, y(t), ns(t.$$);
    }
    for (y(null), w.length = 0, E = 0; A.length; )
      A.pop()();
    for (let t = 0; t < T.length; t += 1) {
      const n = T[t];
      O.has(n) || (O.add(n), n());
    }
    T.length = 0;
  } while (w.length);
  for (; N.length; )
    N.pop()();
  j = !1, O.clear(), y(s);
}
function ns(s) {
  if (s.fragment !== null) {
    s.update(), x(s.before_update);
    const t = s.dirty;
    s.dirty = [-1], s.fragment && s.fragment.p(s.ctx, t), s.after_update.forEach(I);
  }
}
const es = /* @__PURE__ */ new Set();
function cs(s, t) {
  s && s.i && (es.delete(s), s.i(t));
}
function os(s, t, n, c) {
  const { fragment: i, after_update: u } = s.$$;
  i && i.m(t, n), c || I(() => {
    const v = s.$$.on_mount.map(V).filter(F);
    s.$$.on_destroy ? s.$$.on_destroy.push(...v) : x(v), s.$$.on_mount = [];
  }), u.forEach(I);
}
function as(s, t) {
  const n = s.$$;
  n.fragment !== null && (x(n.on_destroy), n.fragment && n.fragment.d(t), n.on_destroy = n.fragment = null, n.ctx = []);
}
function is(s, t) {
  s.$$.dirty[0] === -1 && (w.push(s), ts(), s.$$.dirty.fill(0)), s.$$.dirty[t / 31 | 0] |= 1 << t % 31;
}
function rs(s, t, n, c, i, u, v, r = [-1]) {
  const l = z;
  y(s);
  const e = s.$$ = {
    fragment: null,
    ctx: [],
    props: u,
    update: m,
    not_equal: i,
    bound: C(),
    on_mount: [],
    on_destroy: [],
    on_disconnect: [],
    before_update: [],
    after_update: [],
    context: new Map(t.context || (l ? l.$$.context : [])),
    callbacks: C(),
    dirty: r,
    skip_bound: !1,
    root: t.target || l.$$.root
  };
  v && v(e.root);
  let o = !1;
  if (e.ctx = n ? n(s, t.props || {}, (g, a, ...h) => {
    const B = h.length ? h[0] : a;
    return e.ctx && i(e.ctx[g], e.ctx[g] = B) && (!e.skip_bound && e.bound[g] && e.bound[g](B), o && is(s, g)), a;
  }) : [], e.update(), o = !0, x(e.before_update), e.fragment = c ? c(e.ctx) : !1, t.target) {
    if (t.hydrate) {
      const g = Z(t.target);
      e.fragment && e.fragment.l(g), g.forEach(_);
    } else
      e.fragment && e.fragment.c();
    t.intro && cs(s.$$.fragment), os(s, t.target, t.anchor, t.customElement), K();
  }
  y(l);
}
class ls {
  $destroy() {
    as(this, 1), this.$destroy = m;
  }
  $on(t, n) {
    if (!F(n))
      return m;
    const c = this.$$.callbacks[t] || (this.$$.callbacks[t] = []);
    return c.push(n), () => {
      const i = c.indexOf(n);
      i !== -1 && c.splice(i, 1);
    };
  }
  $set(t) {
    this.$$set && !U(t) && (this.$$.skip_bound = !0, this.$$set(t), this.$$.skip_bound = !1);
  }
}
const k = [];
function gs(s, t = m) {
  let n;
  const c = /* @__PURE__ */ new Set();
  function i(r) {
    if (G(s, r) && (s = r, n)) {
      const l = !k.length;
      for (const e of c)
        e[1](), k.push(e, s);
      if (l) {
        for (let e = 0; e < k.length; e += 2)
          k[e][0](k[e + 1]);
        k.length = 0;
      }
    }
  }
  function u(r) {
    i(r(s));
  }
  function v(r, l = m) {
    const e = [r, l];
    return c.add(e), c.size === 1 && (n = t(i) || m), r(s), () => {
      c.delete(e), c.size === 0 && (n(), n = null);
    };
  }
  return { set: i, update: u, subscribe: v };
}
const vs = {
  mobile: !1,
  tablet: !1,
  desktop: !1,
  change: !1
}, S = gs(vs), us = (s, t = 100) => {
  let n;
  return (c) => {
    n && clearTimeout(n), n = setTimeout(s, t, c);
  };
}, Q = () => {
  let s = X(S);
  window.matchMedia("only screen and (max-width: 767px)").matches ? (s.mobile ? s.change = !1 : s.change = !0, s.mobile = !0, s.tablet = !1, s.desktop = !1) : window.matchMedia("only screen and (min-width: 768px) and (max-width: 991px)").matches ? (s.tablet ? s.change = !1 : s.change = !0, s.tablet = !0, s.mobile = !1, s.desktop = !1) : window.matchMedia("(min-width: 992px)").matches && (s.desktop ? s.change = !1 : s.change = !0, s.desktop = !0, s.mobile = !1, s.tablet = !1), S.update((t) => s);
};
Q();
window && window.addEventListener(
  "resize",
  us(() => {
    Q();
  }, 1)
);
const H = new IntersectionObserver((s) => s.forEach((t) => t.target.dispatchEvent(new CustomEvent("intersect", { detail: t }))));
new MutationObserver(
  (s) => s.forEach((t) => {
    t.addedNodes.forEach((n) => {
      n instanceof HTMLElement && n.dataset.intersect != null && n.dataset.intersectInitialized == null && (H.observe(n), n.dataset.intersectInitialized = "true");
    }), t.removedNodes.forEach((n) => {
      n instanceof HTMLElement && H.unobserve(n);
    });
  })
);
const ds = "http://localhost:5555";
function P(s, t, n) {
  const c = s.slice();
  return c[2] = t[n], c;
}
function D(s) {
  let t, n, c, i, u, v = s[2].replace("assets/content/icons/", "") + "", r, l, e, o;
  function g() {
    return s[1](s[2]);
  }
  return {
    c() {
      t = b("span"), n = b("img"), i = L(), u = b("span"), r = J(v), l = L(), R(n.src, c = `${ds}/${s[2]}`) || p(n, "src", c), p(n, "alt", `${s[2].replace("assets/content/icons/", "")}`), p(n, "class", "svelte-187mjq9"), p(u, "class", "wb-all svelte-187mjq9"), p(t, "class", "icon-results__cell svelte-187mjq9");
    },
    m(a, h) {
      q(a, t, h), f(t, n), f(t, i), f(t, u), f(u, r), f(t, l), e || (o = [
        M(t, "click", g),
        M(t, "mouseover", fs),
        M(t, "mouseleave", ms)
      ], e = !0);
    },
    p(a, h) {
      s = a;
    },
    d(a) {
      a && _(t), e = !1, x(o);
    }
  };
}
function ps(s) {
  let t, n, c, i, u, v, r, l = s[0], e = [];
  for (let o = 0; o < l.length; o += 1)
    e[o] = D(P(s, l, o));
  return {
    c() {
      t = b("div"), t.innerHTML = "<span>Copied to clipboard successfully.</span>", n = L(), c = b("div"), i = b("div"), i.innerHTML = `<h1>BBA Icons Package</h1> 
		<p class="lead">Click on icons to copy path and name for use in BBA&#39;s &quot;SvgIcon&quot; components.</p>`, u = L(), v = b("div"), r = b("div");
      for (let o = 0; o < e.length; o += 1)
        e[o].c();
      p(t, "id", "note"), d(t, "display", "none"), d(t, "position", "fixed"), d(t, "top", "0"), d(t, "left", "0"), d(t, "width", "100%"), d(t, "background", "green"), d(t, "color", "white"), d(t, "text-align", "center"), d(t, "padding", "10px"), d(t, "font-size", "15px"), d(t, "font-weight", "bold"), p(i, "class", "desc"), p(r, "class", "icon-results svelte-187mjq9"), p(v, "class", "icon-list svelte-187mjq9"), p(c, "class", "content svelte-187mjq9");
    },
    m(o, g) {
      q(o, t, g), q(o, n, g), q(o, c, g), f(c, i), f(c, u), f(c, v), f(v, r);
      for (let a = 0; a < e.length; a += 1)
        e[a].m(r, null);
    },
    p(o, [g]) {
      if (g & 1) {
        l = o[0];
        let a;
        for (a = 0; a < l.length; a += 1) {
          const h = P(o, l, a);
          e[a] ? e[a].p(h, g) : (e[a] = D(h), e[a].c(), e[a].m(r, null));
        }
        for (; a < e.length; a += 1)
          e[a].d(1);
        e.length = l.length;
      }
    },
    i: m,
    o: m,
    d(o) {
      o && _(t), o && _(n), o && _(c), Y(e, o);
    }
  };
}
function fs(s) {
  s.currentTarget.classList.remove("mouseOff"), s.currentTarget.classList.add("mouseOver");
}
function ms(s) {
  s.currentTarget.classList.remove("mouseOver"), s.currentTarget.classList.add("mouseOff");
}
function hs(s) {
  const t = s.replace("assets/content/icons/", "").replace(".svg", "");
  navigator.clipboard ? (navigator.clipboard.writeText(t).then(
    () => {
      document.getElementById("note").style.display = "";
    },
    (n) => {
      document.getElementById("note").style.display = "";
    }
  ), setTimeout(
    () => {
      document.getElementById("note").style.display = "none";
    },
    3e3
  )) : alert("Browser doesn't support clipboard");
}
function bs(s) {
  return [["assets/content/icons/account.svg", "assets/content/icons/add-plus.svg", "assets/content/icons/amazon.svg", "assets/content/icons/angle-double-down.svg", "assets/content/icons/apart.svg", "assets/content/icons/arrow-down-white.svg", "assets/content/icons/arrow-down.svg", "assets/content/icons/arrow-full-left.svg", "assets/content/icons/arrow-left.svg", "assets/content/icons/arrow-point-right.svg", "assets/content/icons/arrow-right.svg", "assets/content/icons/arrow-up.svg", "assets/content/icons/at.svg", "assets/content/icons/bank.svg", "assets/content/icons/bars.svg", "assets/content/icons/bb-confirmed.svg", "assets/content/icons/bell-o.svg", "assets/content/icons/bolt.svg", "assets/content/icons/braille.svg", "assets/content/icons/calendar.svg", "assets/content/icons/card.svg", "assets/content/icons/caret-down.svg", "assets/content/icons/carnival-mask-black-rounded-shape.svg", "assets/content/icons/cart.svg", "assets/content/icons/ccw.svg", "assets/content/icons/check-black.svg", "assets/content/icons/check-circle-green.svg", "assets/content/icons/check-square-o.svg", "assets/content/icons/check-white.svg", "assets/content/icons/check.svg", "assets/content/icons/checkbox-empty.svg", "assets/content/icons/checkbox-full.svg", "assets/content/icons/checking.svg", "assets/content/icons/checkmark-round.svg", "assets/content/icons/circle-thin.svg", "assets/content/icons/circle.svg", "assets/content/icons/clipboard.svg", "assets/content/icons/clone.svg", "assets/content/icons/close-thin.svg", "assets/content/icons/close-white.svg", "assets/content/icons/close.svg", "assets/content/icons/commenting-o.svg", "assets/content/icons/connector.svg", "assets/content/icons/credit-card.svg", "assets/content/icons/credit.svg", "assets/content/icons/cross-mark.svg", "assets/content/icons/cross.svg", "assets/content/icons/cube.svg", "assets/content/icons/customer.svg", "assets/content/icons/cw.svg", "assets/content/icons/darkmode.svg", "assets/content/icons/debitcard.svg", "assets/content/icons/deposit-full.svg", "assets/content/icons/document.svg", "assets/content/icons/dot-3.svg", "assets/content/icons/edit-full.svg", "assets/content/icons/envelope-o.svg", "assets/content/icons/equal.svg", "assets/content/icons/equalizer.svg", "assets/content/icons/exchange.svg", "assets/content/icons/exclamation-triangle.svg", "assets/content/icons/external-link.svg", "assets/content/icons/eye.svg", "assets/content/icons/file-o.svg", "assets/content/icons/files.svg", "assets/content/icons/filter.svg", "assets/content/icons/fire.svg", "assets/content/icons/flag.svg", "assets/content/icons/folder-o.svg", "assets/content/icons/gas.svg", "assets/content/icons/gear-full.svg", "assets/content/icons/gift-full.svg", "assets/content/icons/giftcards.svg", "assets/content/icons/graph.svg", "assets/content/icons/heart-o.svg", "assets/content/icons/heart.svg", "assets/content/icons/help-circled.svg", "assets/content/icons/help.svg", "assets/content/icons/helpdesk.svg", "assets/content/icons/history.svg", "assets/content/icons/icons.svg", "assets/content/icons/image-full.svg", "assets/content/icons/info.svg", "assets/content/icons/invest.svg", "assets/content/icons/ios-circle-filled.svg", "assets/content/icons/ios-circle-outline.svg", "assets/content/icons/key.svg", "assets/content/icons/layers-outline.svg", "assets/content/icons/link.svg", "assets/content/icons/list-alt.svg", "assets/content/icons/location.svg", "assets/content/icons/lock.svg", "assets/content/icons/log.svg", "assets/content/icons/login.svg", "assets/content/icons/mask.svg", "assets/content/icons/menu-dots-straight.svg", "assets/content/icons/menu-dots.svg", "assets/content/icons/minimize.svg", "assets/content/icons/mining.svg", "assets/content/icons/minus-1.svg", "assets/content/icons/minus.svg", "assets/content/icons/move-updown.svg", "assets/content/icons/network.svg", "assets/content/icons/nftstore.svg", "assets/content/icons/paper-airplane.svg", "assets/content/icons/paper-clip.svg", "assets/content/icons/paper-plane.svg", "assets/content/icons/paperclip-1.svg", "assets/content/icons/passport.svg", "assets/content/icons/payees.svg", "assets/content/icons/pdf.svg", "assets/content/icons/pencil-square-o.svg", "assets/content/icons/phone.svg", "assets/content/icons/pin-code.svg", "assets/content/icons/pin-set.svg", "assets/content/icons/pin-unset.svg", "assets/content/icons/pin.svg", "assets/content/icons/plug.svg", "assets/content/icons/plus-circle.svg", "assets/content/icons/power-off.svg", "assets/content/icons/print.svg", "assets/content/icons/recent-changes.svg", "assets/content/icons/refresh.svg", "assets/content/icons/rewardsaccount.svg", "assets/content/icons/saving-1.svg", "assets/content/icons/saving.svg", "assets/content/icons/screwdriver.svg", "assets/content/icons/search-find.svg", "assets/content/icons/server.svg", "assets/content/icons/settings.svg", "assets/content/icons/shield.svg", "assets/content/icons/sign-in.svg", "assets/content/icons/sort-amount-asc.svg", "assets/content/icons/sort-amount-desc.svg", "assets/content/icons/sort-down.svg", "assets/content/icons/sort.svg", "assets/content/icons/speed-average.svg", "assets/content/icons/speed-fast.svg", "assets/content/icons/speed-slow.svg", "assets/content/icons/speed-veryfast.svg", "assets/content/icons/support.svg", "assets/content/icons/table.svg", "assets/content/icons/tag.svg", "assets/content/icons/thumbs-o-down.svg", "assets/content/icons/thumbs-o-up.svg", "assets/content/icons/time-left.svg", "assets/content/icons/time.svg", "assets/content/icons/transaction.svg", "assets/content/icons/transfer-1.svg", "assets/content/icons/transfer.svg", "assets/content/icons/trash-o.svg", "assets/content/icons/unlock-alt.svg", "assets/content/icons/upload.svg", "assets/content/icons/usd-symbol.svg", "assets/content/icons/user-add.svg", "assets/content/icons/user-full.svg", "assets/content/icons/user-mini.svg", "assets/content/icons/wallet.svg", "assets/content/icons/warning-black.svg", "assets/content/icons/warning-red.svg", "assets/content/icons/withdrawal.svg", "assets/content/icons/app/2fa-icon.svg", "assets/content/icons/app/accounts.svg", "assets/content/icons/app/bill.svg", "assets/content/icons/app/cactus.svg", "assets/content/icons/app/confirmation.svg", "assets/content/icons/app/email-ver.svg", "assets/content/icons/app/gift-card.svg", "assets/content/icons/app/gift.svg", "assets/content/icons/app/pay-bill.svg", "assets/content/icons/app/phone-ver.svg", "assets/content/icons/app/plug-app.svg", "assets/content/icons/app/qr.svg", "assets/content/icons/app/saving2.svg", "assets/content/icons/app/stats.svg", "assets/content/icons/app/transfer-icon.svg", "assets/content/icons/app/trends.svg", "assets/content/icons/app/wallet2.svg", "assets/content/icons/crypto/bbbtc.svg", "assets/content/icons/crypto/bbeth.svg", "assets/content/icons/crypto/bbusdc.svg", "assets/content/icons/crypto/bbusdt.svg", "assets/content/icons/crypto/bch.svg", "assets/content/icons/crypto/bnana.svg", "assets/content/icons/crypto/btc.svg", "assets/content/icons/crypto/dash.svg", "assets/content/icons/crypto/eth.svg", "assets/content/icons/crypto/eur.svg", "assets/content/icons/crypto/ltc.svg", "assets/content/icons/crypto/trx.svg", "assets/content/icons/crypto/usd.svg", "assets/content/icons/crypto/usdc.svg", "assets/content/icons/crypto/usdt.svg", "assets/content/icons/crypto/wcp.svg", "assets/content/icons/crypto/wcr.svg", "assets/content/icons/crypto/xrp.svg", "assets/content/icons/nopack/animated-error.svg", "assets/content/icons/nopack/animated-fixed-loader.svg", "assets/content/icons/nopack/animated-loader.svg", "assets/content/icons/nopack/animated-success.svg", "assets/content/icons/nopack/animated-warning.svg", "assets/content/icons/nopack/asana.svg", "assets/content/icons/nopack/badflag.svg", "assets/content/icons/nopack/bill-animated.svg", "assets/content/icons/app/devices/android.svg", "assets/content/icons/app/devices/apple.svg", "assets/content/icons/app/devices/unknown.svg", "assets/content/icons/app/devices/windows.svg", "assets/content/icons/nopack/multicolor/mc-accounts.svg", "assets/content/icons/nopack/multicolor/mc-deposit.svg", "assets/content/icons/nopack/multicolor/mc-exchanges.svg", "assets/content/icons/nopack/multicolor/mc-giftcards.svg", "assets/content/icons/nopack/multicolor/mc-logoff.svg", "assets/content/icons/nopack/multicolor/mc-newcustomer.svg", "assets/content/icons/nopack/multicolor/mc-paybills.svg", "assets/content/icons/nopack/multicolor/mc-proxies.svg", "assets/content/icons/nopack/multicolor/mc-recipients.svg", "assets/content/icons/nopack/multicolor/mc-recurringdeposit.svg", "assets/content/icons/nopack/multicolor/mc-scheduledpay.svg", "assets/content/icons/nopack/multicolor/mc-settings.svg", "assets/content/icons/nopack/multicolor/mc-switch.svg", "assets/content/icons/nopack/multicolor/mc-transfer.svg", "assets/content/icons/nopack/multicolor/mc-users.svg", "assets/content/icons/nopack/multicolor/mc-wallet.svg", "assets/content/icons/nopack/multicolor/mc-wire.svg", "assets/content/icons/nopack/multicolor/mc-withdraw.svg"], (c) => hs(c)];
}
class ks extends ls {
  constructor(t) {
    super(), rs(this, t, bs, ps, G, {});
  }
}
const ws = new ks({
  target: document.body
});
export {
  ws as default
};
