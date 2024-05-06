function _() {
}
function H(s) {
  return s();
}
function B() {
  return /* @__PURE__ */ Object.create(null);
}
function $(s) {
  s.forEach(H);
}
function V(s) {
  return typeof s == "function";
}
function R(s, t) {
  return s != s ? t == t : s !== t || s && typeof s == "object" || typeof s == "function";
}
let q;
function U(s, t) {
  return s === t ? !0 : (q || (q = document.createElement("a")), q.href = t, s === q.href);
}
function D(s) {
  return Object.keys(s).length === 0;
}
function f(s, t) {
  s.appendChild(t);
}
function j(s, t, c) {
  s.insertBefore(t, c || null);
}
function x(s) {
  s.parentNode && s.parentNode.removeChild(s);
}
function G(s, t) {
  for (let c = 0; c < s.length; c += 1)
    s[c] && s[c].d(t);
}
function d(s) {
  return document.createElement(s);
}
function J(s) {
  return document.createTextNode(s);
}
function E() {
  return J(" ");
}
function z(s, t, c, n) {
  return s.addEventListener(t, c, n), () => s.removeEventListener(t, c, n);
}
function u(s, t, c) {
  c == null ? s.removeAttribute(t) : s.getAttribute(t) !== c && s.setAttribute(t, c);
}
function K(s) {
  return Array.from(s.childNodes);
}
function y(s, t, c, n) {
  c == null ? s.style.removeProperty(t) : s.style.setProperty(t, c, n ? "important" : "");
}
let T;
function w(s) {
  T = s;
}
function Q(s, t) {
  const c = s.$$.callbacks[t.type];
  c && c.slice().forEach((n) => n.call(this, t));
}
const k = [], I = [];
let h = [];
const S = [], W = /* @__PURE__ */ Promise.resolve();
let O = !1;
function X() {
  O || (O = !0, W.then(F));
}
function C(s) {
  h.push(s);
}
const L = /* @__PURE__ */ new Set();
let m = 0;
function F() {
  if (m !== 0)
    return;
  const s = T;
  do {
    try {
      for (; m < k.length; ) {
        const t = k[m];
        m++, w(t), Y(t.$$);
      }
    } catch (t) {
      throw k.length = 0, m = 0, t;
    }
    for (w(null), k.length = 0, m = 0; I.length; )
      I.pop()();
    for (let t = 0; t < h.length; t += 1) {
      const c = h[t];
      L.has(c) || (L.add(c), c());
    }
    h.length = 0;
  } while (k.length);
  for (; S.length; )
    S.pop()();
  O = !1, L.clear(), w(s);
}
function Y(s) {
  if (s.fragment !== null) {
    s.update(), $(s.before_update);
    const t = s.dirty;
    s.dirty = [-1], s.fragment && s.fragment.p(s.ctx, t), s.after_update.forEach(C);
  }
}
function Z(s) {
  const t = [], c = [];
  h.forEach((n) => s.indexOf(n) === -1 ? t.push(n) : c.push(n)), c.forEach((n) => n()), h = t;
}
const ss = /* @__PURE__ */ new Set();
function ts(s, t) {
  s && s.i && (ss.delete(s), s.i(t));
}
function N(s) {
  return s?.length !== void 0 ? s : Array.from(s);
}
function cs(s, t, c) {
  const { fragment: n, after_update: a } = s.$$;
  n && n.m(t, c), C(() => {
    const p = s.$$.on_mount.map(H).filter(V);
    s.$$.on_destroy ? s.$$.on_destroy.push(...p) : $(p), s.$$.on_mount = [];
  }), a.forEach(C);
}
function ns(s, t) {
  const c = s.$$;
  c.fragment !== null && (Z(c.after_update), $(c.on_destroy), c.fragment && c.fragment.d(t), c.on_destroy = c.fragment = null, c.ctx = []);
}
function os(s, t) {
  s.$$.dirty[0] === -1 && (k.push(s), X(), s.$$.dirty.fill(0)), s.$$.dirty[t / 31 | 0] |= 1 << t % 31;
}
function es(s, t, c, n, a, p, l = null, v = [-1]) {
  const g = T;
  w(s);
  const o = s.$$ = {
    fragment: null,
    ctx: [],
    // state
    props: p,
    update: _,
    not_equal: a,
    bound: B(),
    // lifecycle
    on_mount: [],
    on_destroy: [],
    on_disconnect: [],
    before_update: [],
    after_update: [],
    context: new Map(t.context || (g ? g.$$.context : [])),
    // everything else
    callbacks: B(),
    dirty: v,
    skip_bound: !1,
    root: t.target || g.$$.root
  };
  l && l(o.root);
  let e = !1;
  if (o.ctx = c ? c(s, t.props || {}, (i, r, ...b) => {
    const A = b.length ? b[0] : r;
    return o.ctx && a(o.ctx[i], o.ctx[i] = A) && (!o.skip_bound && o.bound[i] && o.bound[i](A), e && os(s, i)), r;
  }) : [], o.update(), e = !0, $(o.before_update), o.fragment = n ? n(o.ctx) : !1, t.target) {
    if (t.hydrate) {
      const i = K(t.target);
      o.fragment && o.fragment.l(i), i.forEach(x);
    } else
      o.fragment && o.fragment.c();
    t.intro && ts(s.$$.fragment), cs(s, t.target, t.anchor), F();
  }
  w(g);
}
class rs {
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
    ns(this, 1), this.$destroy = _;
  }
  /**
   * @template {Extract<keyof Events, string>} K
   * @param {K} type
   * @param {((e: Events[K]) => void) | null | undefined} callback
   * @returns {() => void}
   */
  $on(t, c) {
    if (!V(c))
      return _;
    const n = this.$$.callbacks[t] || (this.$$.callbacks[t] = []);
    return n.push(c), () => {
      const a = n.indexOf(c);
      a !== -1 && n.splice(a, 1);
    };
  }
  /**
   * @param {Partial<Props>} props
   * @returns {void}
   */
  $set(t) {
    this.$$set && !D(t) && (this.$$.skip_bound = !0, this.$$set(t), this.$$.skip_bound = !1);
  }
}
const as = "4";
typeof window < "u" && (window.__svelte || (window.__svelte = { v: /* @__PURE__ */ new Set() })).v.add(as);
var is = ["src/assets/content/icons/add-plus.svg", "src/assets/content/icons/apart.svg", "src/assets/content/icons/archive.svg", "src/assets/content/icons/arrow-down.svg", "src/assets/content/icons/arrow-full-left.svg", "src/assets/content/icons/arrow-left.svg", "src/assets/content/icons/arrow-point-right.svg", "src/assets/content/icons/arrow-right.svg", "src/assets/content/icons/arrow-up.svg", "src/assets/content/icons/bank.svg", "src/assets/content/icons/bars.svg", "src/assets/content/icons/bell-o.svg", "src/assets/content/icons/biometric.svg", "src/assets/content/icons/bolt.svg", "src/assets/content/icons/braille.svg", "src/assets/content/icons/card.svg", "src/assets/content/icons/cart.svg", "src/assets/content/icons/ccw.svg", "src/assets/content/icons/check-black.svg", "src/assets/content/icons/check-circle-green.svg", "src/assets/content/icons/check-white.svg", "src/assets/content/icons/check.svg", "src/assets/content/icons/checkbox-empty.svg", "src/assets/content/icons/checkbox-full.svg", "src/assets/content/icons/checking.svg", "src/assets/content/icons/clipboard.svg", "src/assets/content/icons/close-white.svg", "src/assets/content/icons/close.svg", "src/assets/content/icons/commenting-o.svg", "src/assets/content/icons/credit.svg", "src/assets/content/icons/cross.svg", "src/assets/content/icons/cube.svg", "src/assets/content/icons/dark.svg", "src/assets/content/icons/document.svg", "src/assets/content/icons/dot.svg", "src/assets/content/icons/edit-full.svg", "src/assets/content/icons/envelope-o.svg", "src/assets/content/icons/equalizer.svg", "src/assets/content/icons/exchange.svg", "src/assets/content/icons/external-link.svg", "src/assets/content/icons/eye.svg", "src/assets/content/icons/filter.svg", "src/assets/content/icons/fire.svg", "src/assets/content/icons/flag.svg", "src/assets/content/icons/forward.svg", "src/assets/content/icons/gas.svg", "src/assets/content/icons/gear-full.svg", "src/assets/content/icons/graph.svg", "src/assets/content/icons/help-circled.svg", "src/assets/content/icons/helpdesk.svg", "src/assets/content/icons/image-full.svg", "src/assets/content/icons/info.svg", "src/assets/content/icons/invest.svg", "src/assets/content/icons/light.svg", "src/assets/content/icons/link.svg", "src/assets/content/icons/location.svg", "src/assets/content/icons/lock.svg", "src/assets/content/icons/log.svg", "src/assets/content/icons/menu-dots-straight.svg", "src/assets/content/icons/menu-dots.svg", "src/assets/content/icons/minimize.svg", "src/assets/content/icons/minus.svg", "src/assets/content/icons/network.svg", "src/assets/content/icons/nftstore.svg", "src/assets/content/icons/paperclip-1.svg", "src/assets/content/icons/passport.svg", "src/assets/content/icons/payees.svg", "src/assets/content/icons/pdf.svg", "src/assets/content/icons/pencil-square-o.svg", "src/assets/content/icons/percentage.svg", "src/assets/content/icons/phone.svg", "src/assets/content/icons/pin-code.svg", "src/assets/content/icons/pin-set.svg", "src/assets/content/icons/pin-unset.svg", "src/assets/content/icons/pin.svg", "src/assets/content/icons/plug.svg", "src/assets/content/icons/power-off.svg", "src/assets/content/icons/refresh.svg", "src/assets/content/icons/screwdriver.svg", "src/assets/content/icons/search-find.svg", "src/assets/content/icons/server.svg", "src/assets/content/icons/settings.svg", "src/assets/content/icons/shield.svg", "src/assets/content/icons/sort-amount-asc.svg", "src/assets/content/icons/sort-amount-desc.svg", "src/assets/content/icons/sort-down.svg", "src/assets/content/icons/split.svg", "src/assets/content/icons/spritz.svg", "src/assets/content/icons/table.svg", "src/assets/content/icons/tag.svg", "src/assets/content/icons/thumbs-o-up.svg", "src/assets/content/icons/time-left.svg", "src/assets/content/icons/time.svg", "src/assets/content/icons/transfer.svg", "src/assets/content/icons/trash-o.svg", "src/assets/content/icons/unlock-alt.svg", "src/assets/content/icons/upload.svg", "src/assets/content/icons/user-add.svg", "src/assets/content/icons/user-full.svg", "src/assets/content/icons/user-mini.svg", "src/assets/content/icons/wallet.svg", "src/assets/content/icons/warning-black.svg", "src/assets/content/icons/warning-red.svg", "src/assets/content/icons/withdrawal.svg", "src/assets/content/icons/app/2fa-icon.svg", "src/assets/content/icons/app/accounts.svg", "src/assets/content/icons/app/bill.svg", "src/assets/content/icons/app/cactus.svg", "src/assets/content/icons/app/confirmation.svg", "src/assets/content/icons/app/gift-card.svg", "src/assets/content/icons/app/gift.svg", "src/assets/content/icons/app/pay-bill.svg", "src/assets/content/icons/app/phone-ver.svg", "src/assets/content/icons/app/plug-app.svg", "src/assets/content/icons/app/qr.svg", "src/assets/content/icons/app/saving2.svg", "src/assets/content/icons/app/stats.svg", "src/assets/content/icons/app/transfer-icon.svg", "src/assets/content/icons/app/trends.svg", "src/assets/content/icons/app/wallet2.svg", "src/assets/content/icons/crypto/$pac.svg", "src/assets/content/icons/crypto/0xbtc.svg", "src/assets/content/icons/crypto/1inch.svg", "src/assets/content/icons/crypto/2give.svg", "src/assets/content/icons/crypto/aave.svg", "src/assets/content/icons/crypto/abt.svg", "src/assets/content/icons/crypto/act.svg", "src/assets/content/icons/crypto/actn.svg", "src/assets/content/icons/crypto/ada.svg", "src/assets/content/icons/crypto/add.svg", "src/assets/content/icons/crypto/adx.svg", "src/assets/content/icons/crypto/ae.svg", "src/assets/content/icons/crypto/aeon.svg", "src/assets/content/icons/crypto/aeur.svg", "src/assets/content/icons/crypto/agi.svg", "src/assets/content/icons/crypto/agrs.svg", "src/assets/content/icons/crypto/aion.svg", "src/assets/content/icons/crypto/algo.svg", "src/assets/content/icons/crypto/amb.svg", "src/assets/content/icons/crypto/amp.svg", "src/assets/content/icons/crypto/ampl.svg", "src/assets/content/icons/crypto/ankr.svg", "src/assets/content/icons/crypto/ant.svg", "src/assets/content/icons/crypto/ape.svg", "src/assets/content/icons/crypto/apex.svg", "src/assets/content/icons/crypto/appc.svg", "src/assets/content/icons/crypto/ardr.svg", "src/assets/content/icons/crypto/arg.svg", "src/assets/content/icons/crypto/ark.svg", "src/assets/content/icons/crypto/arn.svg", "src/assets/content/icons/crypto/arnx.svg", "src/assets/content/icons/crypto/ary.svg", "src/assets/content/icons/crypto/ast.svg", "src/assets/content/icons/crypto/atlas.svg", "src/assets/content/icons/crypto/atm.svg", "src/assets/content/icons/crypto/atom.svg", "src/assets/content/icons/crypto/audr.svg", "src/assets/content/icons/crypto/aury.svg", "src/assets/content/icons/crypto/auto.svg", "src/assets/content/icons/crypto/avax.svg", "src/assets/content/icons/crypto/aywa.svg", "src/assets/content/icons/crypto/bab.svg", "src/assets/content/icons/crypto/bal.svg", "src/assets/content/icons/crypto/band.svg", "src/assets/content/icons/crypto/bat.svg", "src/assets/content/icons/crypto/bay.svg", "src/assets/content/icons/crypto/bbbtc.svg", "src/assets/content/icons/crypto/bbeth.svg", "src/assets/content/icons/crypto/bbusdc.svg", "src/assets/content/icons/crypto/bbusdt.svg", "src/assets/content/icons/crypto/bcbc.svg", "src/assets/content/icons/crypto/bcc.svg", "src/assets/content/icons/crypto/bcd.svg", "src/assets/content/icons/crypto/bch.svg", "src/assets/content/icons/crypto/bcio.svg", "src/assets/content/icons/crypto/bcn.svg", "src/assets/content/icons/crypto/bco.svg", "src/assets/content/icons/crypto/bcpt.svg", "src/assets/content/icons/crypto/bdl.svg", "src/assets/content/icons/crypto/beam.svg", "src/assets/content/icons/crypto/bela.svg", "src/assets/content/icons/crypto/bix.svg", "src/assets/content/icons/crypto/blcn.svg", "src/assets/content/icons/crypto/blk.svg", "src/assets/content/icons/crypto/block.svg", "src/assets/content/icons/crypto/blz.svg", "src/assets/content/icons/crypto/bnana.svg", "src/assets/content/icons/crypto/bnb.svg", "src/assets/content/icons/crypto/bnt.svg", "src/assets/content/icons/crypto/bnty.svg", "src/assets/content/icons/crypto/booty.svg", "src/assets/content/icons/crypto/bos.svg", "src/assets/content/icons/crypto/bpt.svg", "src/assets/content/icons/crypto/bq.svg", "src/assets/content/icons/crypto/brd.svg", "src/assets/content/icons/crypto/bsd.svg", "src/assets/content/icons/crypto/bsv.svg", "src/assets/content/icons/crypto/btc.svg", "src/assets/content/icons/crypto/btcd.svg", "src/assets/content/icons/crypto/btch.svg", "src/assets/content/icons/crypto/btcp.svg", "src/assets/content/icons/crypto/btcz.svg", "src/assets/content/icons/crypto/btdx.svg", "src/assets/content/icons/crypto/btg.svg", "src/assets/content/icons/crypto/btm.svg", "src/assets/content/icons/crypto/bts.svg", "src/assets/content/icons/crypto/btt.svg", "src/assets/content/icons/crypto/btx.svg", "src/assets/content/icons/crypto/burst.svg", "src/assets/content/icons/crypto/bze.svg", "src/assets/content/icons/crypto/call.svg", "src/assets/content/icons/crypto/cc.svg", "src/assets/content/icons/crypto/cdn.svg", "src/assets/content/icons/crypto/cdt.svg", "src/assets/content/icons/crypto/cenz.svg", "src/assets/content/icons/crypto/chain.svg", "src/assets/content/icons/crypto/chat.svg", "src/assets/content/icons/crypto/chips.svg", "src/assets/content/icons/crypto/chsb.svg", "src/assets/content/icons/crypto/chz.svg", "src/assets/content/icons/crypto/cix.svg", "src/assets/content/icons/crypto/clam.svg", "src/assets/content/icons/crypto/cloak.svg", "src/assets/content/icons/crypto/cmm.svg", "src/assets/content/icons/crypto/cmt.svg", "src/assets/content/icons/crypto/cnd.svg", "src/assets/content/icons/crypto/cnx.svg", "src/assets/content/icons/crypto/cny.svg", "src/assets/content/icons/crypto/cob.svg", "src/assets/content/icons/crypto/colx.svg", "src/assets/content/icons/crypto/comp.svg", "src/assets/content/icons/crypto/coqui.svg", "src/assets/content/icons/crypto/cred.svg", "src/assets/content/icons/crypto/crpt.svg", "src/assets/content/icons/crypto/crv.svg", "src/assets/content/icons/crypto/crw.svg", "src/assets/content/icons/crypto/cs.svg", "src/assets/content/icons/crypto/ctr.svg", "src/assets/content/icons/crypto/ctxc.svg", "src/assets/content/icons/crypto/cvc.svg", "src/assets/content/icons/crypto/d.svg", "src/assets/content/icons/crypto/dai.svg", "src/assets/content/icons/crypto/dash.svg", "src/assets/content/icons/crypto/dat.svg", "src/assets/content/icons/crypto/data.svg", "src/assets/content/icons/crypto/dbc.svg", "src/assets/content/icons/crypto/dcn.svg", "src/assets/content/icons/crypto/dcr.svg", "src/assets/content/icons/crypto/deez.svg", "src/assets/content/icons/crypto/dent.svg", "src/assets/content/icons/crypto/dew.svg", "src/assets/content/icons/crypto/dgb.svg", "src/assets/content/icons/crypto/dgd.svg", "src/assets/content/icons/crypto/dlt.svg", "src/assets/content/icons/crypto/dnt.svg", "src/assets/content/icons/crypto/dock.svg", "src/assets/content/icons/crypto/doge.svg", "src/assets/content/icons/crypto/dot.svg", "src/assets/content/icons/crypto/drgn.svg", "src/assets/content/icons/crypto/drop.svg", "src/assets/content/icons/crypto/dta.svg", "src/assets/content/icons/crypto/dth.svg", "src/assets/content/icons/crypto/dtr.svg", "src/assets/content/icons/crypto/ebst.svg", "src/assets/content/icons/crypto/eca.svg", "src/assets/content/icons/crypto/edg.svg", "src/assets/content/icons/crypto/edo.svg", "src/assets/content/icons/crypto/edoge.svg", "src/assets/content/icons/crypto/ela.svg", "src/assets/content/icons/crypto/elec.svg", "src/assets/content/icons/crypto/elf.svg", "src/assets/content/icons/crypto/elix.svg", "src/assets/content/icons/crypto/ella.svg", "src/assets/content/icons/crypto/emb.svg", "src/assets/content/icons/crypto/emc.svg", "src/assets/content/icons/crypto/emc2.svg", "src/assets/content/icons/crypto/eng.svg", "src/assets/content/icons/crypto/enj.svg", "src/assets/content/icons/crypto/entrp.svg", "src/assets/content/icons/crypto/eon.svg", "src/assets/content/icons/crypto/eop.svg", "src/assets/content/icons/crypto/eos.svg", "src/assets/content/icons/crypto/eqli.svg", "src/assets/content/icons/crypto/equa.svg", "src/assets/content/icons/crypto/etc.svg", "src/assets/content/icons/crypto/eth.svg", "src/assets/content/icons/crypto/ethfi.svg", "src/assets/content/icons/crypto/ethos.svg", "src/assets/content/icons/crypto/etn.svg", "src/assets/content/icons/crypto/etp.svg", "src/assets/content/icons/crypto/eur.svg", "src/assets/content/icons/crypto/evx.svg", "src/assets/content/icons/crypto/exmo.svg", "src/assets/content/icons/crypto/exp.svg", "src/assets/content/icons/crypto/fair.svg", "src/assets/content/icons/crypto/fct.svg", "src/assets/content/icons/crypto/fida.svg", "src/assets/content/icons/crypto/fil.svg", "src/assets/content/icons/crypto/fjc.svg", "src/assets/content/icons/crypto/fldc.svg", "src/assets/content/icons/crypto/flo.svg", "src/assets/content/icons/crypto/floki.svg", "src/assets/content/icons/crypto/flux.svg", "src/assets/content/icons/crypto/fsn.svg", "src/assets/content/icons/crypto/ftc.svg", "src/assets/content/icons/crypto/fuel.svg", "src/assets/content/icons/crypto/fun.svg", "src/assets/content/icons/crypto/game.svg", "src/assets/content/icons/crypto/gas.svg", "src/assets/content/icons/crypto/gbp.svg", "src/assets/content/icons/crypto/gbx.svg", "src/assets/content/icons/crypto/gbyte.svg", "src/assets/content/icons/crypto/generic.svg", "src/assets/content/icons/crypto/gin.svg", "src/assets/content/icons/crypto/glxt.svg", "src/assets/content/icons/crypto/gmr.svg", "src/assets/content/icons/crypto/gmt.svg", "src/assets/content/icons/crypto/gno.svg", "src/assets/content/icons/crypto/gnt.svg", "src/assets/content/icons/crypto/gold.svg", "src/assets/content/icons/crypto/grc.svg", "src/assets/content/icons/crypto/grin.svg", "src/assets/content/icons/crypto/grs.svg", "src/assets/content/icons/crypto/grt.svg", "src/assets/content/icons/crypto/gsc.svg", "src/assets/content/icons/crypto/gto.svg", "src/assets/content/icons/crypto/gup.svg", "src/assets/content/icons/crypto/gusd.svg", "src/assets/content/icons/crypto/gvt.svg", "src/assets/content/icons/crypto/gxs.svg", "src/assets/content/icons/crypto/gzr.svg", "src/assets/content/icons/crypto/hight.svg", "src/assets/content/icons/crypto/hns.svg", "src/assets/content/icons/crypto/hodl.svg", "src/assets/content/icons/crypto/hot.svg", "src/assets/content/icons/crypto/hpb.svg", "src/assets/content/icons/crypto/hsr.svg", "src/assets/content/icons/crypto/ht.svg", "src/assets/content/icons/crypto/html.svg", "src/assets/content/icons/crypto/huc.svg", "src/assets/content/icons/crypto/husd.svg", "src/assets/content/icons/crypto/hush.svg", "src/assets/content/icons/crypto/icn.svg", "src/assets/content/icons/crypto/icp.svg", "src/assets/content/icons/crypto/icx.svg", "src/assets/content/icons/crypto/ignis.svg", "src/assets/content/icons/crypto/ilk.svg", "src/assets/content/icons/crypto/ink.svg", "src/assets/content/icons/crypto/ins.svg", "src/assets/content/icons/crypto/ion.svg", "src/assets/content/icons/crypto/iop.svg", "src/assets/content/icons/crypto/iost.svg", "src/assets/content/icons/crypto/iotx.svg", "src/assets/content/icons/crypto/iq.svg", "src/assets/content/icons/crypto/itc.svg", "src/assets/content/icons/crypto/jnt.svg", "src/assets/content/icons/crypto/jpy.svg", "src/assets/content/icons/crypto/kcs.svg", "src/assets/content/icons/crypto/kda.svg", "src/assets/content/icons/crypto/kin.svg", "src/assets/content/icons/crypto/klown.svg", "src/assets/content/icons/crypto/kmd.svg", "src/assets/content/icons/crypto/knc.svg", "src/assets/content/icons/crypto/krb.svg", "src/assets/content/icons/crypto/ksm.svg", "src/assets/content/icons/crypto/lbc.svg", "src/assets/content/icons/crypto/lend.svg", "src/assets/content/icons/crypto/leo.svg", "src/assets/content/icons/crypto/link.svg", "src/assets/content/icons/crypto/lkk.svg", "src/assets/content/icons/crypto/loom.svg", "src/assets/content/icons/crypto/lpt.svg", "src/assets/content/icons/crypto/lrc.svg", "src/assets/content/icons/crypto/lsk.svg", "src/assets/content/icons/crypto/ltc.svg", "src/assets/content/icons/crypto/lun.svg", "src/assets/content/icons/crypto/maid.svg", "src/assets/content/icons/crypto/mana.svg", "src/assets/content/icons/crypto/matic.svg", "src/assets/content/icons/crypto/max.svg", "src/assets/content/icons/crypto/mcap.svg", "src/assets/content/icons/crypto/mco.svg", "src/assets/content/icons/crypto/mda.svg", "src/assets/content/icons/crypto/mds.svg", "src/assets/content/icons/crypto/med.svg", "src/assets/content/icons/crypto/meetone.svg", "src/assets/content/icons/crypto/mft.svg", "src/assets/content/icons/crypto/miota.svg", "src/assets/content/icons/crypto/mith.svg", "src/assets/content/icons/crypto/mkr.svg", "src/assets/content/icons/crypto/mln.svg", "src/assets/content/icons/crypto/mnx.svg", "src/assets/content/icons/crypto/mnz.svg", "src/assets/content/icons/crypto/moac.svg", "src/assets/content/icons/crypto/mod.svg", "src/assets/content/icons/crypto/mona.svg", "src/assets/content/icons/crypto/msr.svg", "src/assets/content/icons/crypto/mth.svg", "src/assets/content/icons/crypto/mtl.svg", "src/assets/content/icons/crypto/music.svg", "src/assets/content/icons/crypto/mzc.svg", "src/assets/content/icons/crypto/nano.svg", "src/assets/content/icons/crypto/nas.svg", "src/assets/content/icons/crypto/nav.svg", "src/assets/content/icons/crypto/ncash.svg", "src/assets/content/icons/crypto/ndz.svg", "src/assets/content/icons/crypto/nebl.svg", "src/assets/content/icons/crypto/neo.svg", "src/assets/content/icons/crypto/neos.svg", "src/assets/content/icons/crypto/neu.svg", "src/assets/content/icons/crypto/nexo.svg", "src/assets/content/icons/crypto/ngc.svg", "src/assets/content/icons/crypto/nio.svg", "src/assets/content/icons/crypto/nkn.svg", "src/assets/content/icons/crypto/nlc2.svg", "src/assets/content/icons/crypto/nlg.svg", "src/assets/content/icons/crypto/nmc.svg", "src/assets/content/icons/crypto/nmr.svg", "src/assets/content/icons/crypto/npxs.svg", "src/assets/content/icons/crypto/ntbc.svg", "src/assets/content/icons/crypto/nuls.svg", "src/assets/content/icons/crypto/nxs.svg", "src/assets/content/icons/crypto/nxt.svg", "src/assets/content/icons/crypto/oax.svg", "src/assets/content/icons/crypto/ok.svg", "src/assets/content/icons/crypto/omg.svg", "src/assets/content/icons/crypto/omni.svg", "src/assets/content/icons/crypto/one.svg", "src/assets/content/icons/crypto/ong.svg", "src/assets/content/icons/crypto/ont.svg", "src/assets/content/icons/crypto/oot.svg", "src/assets/content/icons/crypto/ost.svg", "src/assets/content/icons/crypto/ox.svg", "src/assets/content/icons/crypto/oxt.svg", "src/assets/content/icons/crypto/oxy.svg", "src/assets/content/icons/crypto/part.svg", "src/assets/content/icons/crypto/pasc.svg", "src/assets/content/icons/crypto/pasl.svg", "src/assets/content/icons/crypto/pax.svg", "src/assets/content/icons/crypto/paxg.svg", "src/assets/content/icons/crypto/pay.svg", "src/assets/content/icons/crypto/payx.svg", "src/assets/content/icons/crypto/pepe.svg", "src/assets/content/icons/crypto/pink.svg", "src/assets/content/icons/crypto/pirl.svg", "src/assets/content/icons/crypto/pivx.svg", "src/assets/content/icons/crypto/plr.svg", "src/assets/content/icons/crypto/poa.svg", "src/assets/content/icons/crypto/poe.svg", "src/assets/content/icons/crypto/polis.svg", "src/assets/content/icons/crypto/poly.svg", "src/assets/content/icons/crypto/pot.svg", "src/assets/content/icons/crypto/powr.svg", "src/assets/content/icons/crypto/ppc.svg", "src/assets/content/icons/crypto/ppp.svg", "src/assets/content/icons/crypto/ppt.svg", "src/assets/content/icons/crypto/pre.svg", "src/assets/content/icons/crypto/prl.svg", "src/assets/content/icons/crypto/pungo.svg", "src/assets/content/icons/crypto/pura.svg", "src/assets/content/icons/crypto/qash.svg", "src/assets/content/icons/crypto/qiwi.svg", "src/assets/content/icons/crypto/qlc.svg", "src/assets/content/icons/crypto/qnt.svg", "src/assets/content/icons/crypto/qrl.svg", "src/assets/content/icons/crypto/qsp.svg", "src/assets/content/icons/crypto/qtum.svg", "src/assets/content/icons/crypto/r.svg", "src/assets/content/icons/crypto/rads.svg", "src/assets/content/icons/crypto/rap.svg", "src/assets/content/icons/crypto/ray.svg", "src/assets/content/icons/crypto/rcn.svg", "src/assets/content/icons/crypto/rdd.svg", "src/assets/content/icons/crypto/rdn.svg", "src/assets/content/icons/crypto/ren.svg", "src/assets/content/icons/crypto/rep.svg", "src/assets/content/icons/crypto/repv2.svg", "src/assets/content/icons/crypto/req.svg", "src/assets/content/icons/crypto/rhoc.svg", "src/assets/content/icons/crypto/ric.svg", "src/assets/content/icons/crypto/rise.svg", "src/assets/content/icons/crypto/rlc.svg", "src/assets/content/icons/crypto/rpx.svg", "src/assets/content/icons/crypto/rub.svg", "src/assets/content/icons/crypto/rvn.svg", "src/assets/content/icons/crypto/ryo.svg", "src/assets/content/icons/crypto/safe.svg", "src/assets/content/icons/crypto/safemoon.svg", "src/assets/content/icons/crypto/sai.svg", "src/assets/content/icons/crypto/salt.svg", "src/assets/content/icons/crypto/san.svg", "src/assets/content/icons/crypto/sand.svg", "src/assets/content/icons/crypto/sbd.svg", "src/assets/content/icons/crypto/sberbank.svg", "src/assets/content/icons/crypto/sc.svg", "src/assets/content/icons/crypto/ser.svg", "src/assets/content/icons/crypto/shift.svg", "src/assets/content/icons/crypto/sib.svg", "src/assets/content/icons/crypto/sin.svg", "src/assets/content/icons/crypto/skl.svg", "src/assets/content/icons/crypto/sky.svg", "src/assets/content/icons/crypto/slr.svg", "src/assets/content/icons/crypto/sls.svg", "src/assets/content/icons/crypto/smart.svg", "src/assets/content/icons/crypto/sngls.svg", "src/assets/content/icons/crypto/snm.svg", "src/assets/content/icons/crypto/snt.svg", "src/assets/content/icons/crypto/snx.svg", "src/assets/content/icons/crypto/soc.svg", "src/assets/content/icons/crypto/sol.svg", "src/assets/content/icons/crypto/spacehbit.svg", "src/assets/content/icons/crypto/spank.svg", "src/assets/content/icons/crypto/sphtx.svg", "src/assets/content/icons/crypto/srn.svg", "src/assets/content/icons/crypto/stak.svg", "src/assets/content/icons/crypto/start.svg", "src/assets/content/icons/crypto/steem.svg", "src/assets/content/icons/crypto/storj.svg", "src/assets/content/icons/crypto/storm.svg", "src/assets/content/icons/crypto/stox.svg", "src/assets/content/icons/crypto/stq.svg", "src/assets/content/icons/crypto/strat.svg", "src/assets/content/icons/crypto/stx.svg", "src/assets/content/icons/crypto/sub.svg", "src/assets/content/icons/crypto/sumo.svg", "src/assets/content/icons/crypto/sushi.svg", "src/assets/content/icons/crypto/syn.svg", "src/assets/content/icons/crypto/sys.svg", "src/assets/content/icons/crypto/taas.svg", "src/assets/content/icons/crypto/tau.svg", "src/assets/content/icons/crypto/tbx.svg", "src/assets/content/icons/crypto/tel.svg", "src/assets/content/icons/crypto/ten.svg", "src/assets/content/icons/crypto/tern.svg", "src/assets/content/icons/crypto/tgch.svg", "src/assets/content/icons/crypto/theta.svg", "src/assets/content/icons/crypto/tix.svg", "src/assets/content/icons/crypto/tkn.svg", "src/assets/content/icons/crypto/tks.svg", "src/assets/content/icons/crypto/tnb.svg", "src/assets/content/icons/crypto/tnc.svg", "src/assets/content/icons/crypto/tnt.svg", "src/assets/content/icons/crypto/tomo.svg", "src/assets/content/icons/crypto/tpay.svg", "src/assets/content/icons/crypto/trig.svg", "src/assets/content/icons/crypto/trtl.svg", "src/assets/content/icons/crypto/tru.svg", "src/assets/content/icons/crypto/trx.svg", "src/assets/content/icons/crypto/tusd.svg", "src/assets/content/icons/crypto/tzc.svg", "src/assets/content/icons/crypto/ubq.svg", "src/assets/content/icons/crypto/uma.svg", "src/assets/content/icons/crypto/uni.svg", "src/assets/content/icons/crypto/unity.svg", "src/assets/content/icons/crypto/usd.svg", "src/assets/content/icons/crypto/usdc.svg", "src/assets/content/icons/crypto/usdt.svg", "src/assets/content/icons/crypto/utk.svg", "src/assets/content/icons/crypto/veri.svg", "src/assets/content/icons/crypto/vet.svg", "src/assets/content/icons/crypto/via.svg", "src/assets/content/icons/crypto/vib.svg", "src/assets/content/icons/crypto/vibe.svg", "src/assets/content/icons/crypto/vivo.svg", "src/assets/content/icons/crypto/vrc.svg", "src/assets/content/icons/crypto/vrsc.svg", "src/assets/content/icons/crypto/vtc.svg", "src/assets/content/icons/crypto/vtho.svg", "src/assets/content/icons/crypto/wabi.svg", "src/assets/content/icons/crypto/wan.svg", "src/assets/content/icons/crypto/waves.svg", "src/assets/content/icons/crypto/wax.svg", "src/assets/content/icons/crypto/wbtc.svg", "src/assets/content/icons/crypto/wcp.svg", "src/assets/content/icons/crypto/wcr.svg", "src/assets/content/icons/crypto/wgr.svg", "src/assets/content/icons/crypto/wicc.svg", "src/assets/content/icons/crypto/wings.svg", "src/assets/content/icons/crypto/wpr.svg", "src/assets/content/icons/crypto/wtc.svg", "src/assets/content/icons/crypto/x.svg", "src/assets/content/icons/crypto/xas.svg", "src/assets/content/icons/crypto/xbc.svg", "src/assets/content/icons/crypto/xbp.svg", "src/assets/content/icons/crypto/xby.svg", "src/assets/content/icons/crypto/xcp.svg", "src/assets/content/icons/crypto/xdn.svg", "src/assets/content/icons/crypto/xem.svg", "src/assets/content/icons/crypto/xin.svg", "src/assets/content/icons/crypto/xlm.svg", "src/assets/content/icons/crypto/xmcc.svg", "src/assets/content/icons/crypto/xmg.svg", "src/assets/content/icons/crypto/xmo.svg", "src/assets/content/icons/crypto/xmr.svg", "src/assets/content/icons/crypto/xmy.svg", "src/assets/content/icons/crypto/xp.svg", "src/assets/content/icons/crypto/xpa.svg", "src/assets/content/icons/crypto/xpm.svg", "src/assets/content/icons/crypto/xpr.svg", "src/assets/content/icons/crypto/xrp.svg", "src/assets/content/icons/crypto/xsg.svg", "src/assets/content/icons/crypto/xtz.svg", "src/assets/content/icons/crypto/xuc.svg", "src/assets/content/icons/crypto/xvc.svg", "src/assets/content/icons/crypto/xvg.svg", "src/assets/content/icons/crypto/xzc.svg", "src/assets/content/icons/crypto/yfi.svg", "src/assets/content/icons/crypto/yoyow.svg", "src/assets/content/icons/crypto/zcl.svg", "src/assets/content/icons/crypto/zec.svg", "src/assets/content/icons/crypto/zel.svg", "src/assets/content/icons/crypto/zen.svg", "src/assets/content/icons/crypto/zest.svg", "src/assets/content/icons/crypto/zil.svg", "src/assets/content/icons/crypto/zilla.svg", "src/assets/content/icons/crypto/zrx.svg", "src/assets/content/icons/nopack/animated-error.svg", "src/assets/content/icons/nopack/animated-fixed-loader.svg", "src/assets/content/icons/nopack/animated-loader.svg", "src/assets/content/icons/nopack/animated-success.svg", "src/assets/content/icons/nopack/animated-warning.svg", "src/assets/content/icons/nopack/asana.svg", "src/assets/content/icons/nopack/badflag.svg", "src/assets/content/icons/nopack/bill-animated.svg", "src/assets/content/icons/app/devices/android.svg", "src/assets/content/icons/app/devices/apple.svg", "src/assets/content/icons/app/devices/unknown.svg", "src/assets/content/icons/app/devices/windows.svg", "src/assets/content/icons/nopack/multicolor/mc-accounts.svg", "src/assets/content/icons/nopack/multicolor/mc-deposit.svg", "src/assets/content/icons/nopack/multicolor/mc-exchanges.svg", "src/assets/content/icons/nopack/multicolor/mc-giftcards.svg", "src/assets/content/icons/nopack/multicolor/mc-logoff.svg", "src/assets/content/icons/nopack/multicolor/mc-newcustomer.svg", "src/assets/content/icons/nopack/multicolor/mc-paybills.svg", "src/assets/content/icons/nopack/multicolor/mc-proxies.svg", "src/assets/content/icons/nopack/multicolor/mc-recipients.svg", "src/assets/content/icons/nopack/multicolor/mc-recurringdeposit.svg", "src/assets/content/icons/nopack/multicolor/mc-scheduledpay.svg", "src/assets/content/icons/nopack/multicolor/mc-settings.svg", "src/assets/content/icons/nopack/multicolor/mc-switch.svg", "src/assets/content/icons/nopack/multicolor/mc-transfer.svg", "src/assets/content/icons/nopack/multicolor/mc-users.svg", "src/assets/content/icons/nopack/multicolor/mc-wallet.svg", "src/assets/content/icons/nopack/multicolor/mc-wire.svg", "src/assets/content/icons/nopack/multicolor/mc-withdraw.svg", "src/assets/content/icons/nopack/unused/account.svg", "src/assets/content/icons/nopack/unused/amazon.svg", "src/assets/content/icons/nopack/unused/angle-double-down.svg", "src/assets/content/icons/nopack/unused/arrow-down-white.svg", "src/assets/content/icons/nopack/unused/at.svg", "src/assets/content/icons/nopack/unused/bb-confirmed.svg", "src/assets/content/icons/nopack/unused/calendar.svg", "src/assets/content/icons/nopack/unused/caret-down.svg", "src/assets/content/icons/nopack/unused/carnival-mask-black-rounded-shape.svg", "src/assets/content/icons/nopack/unused/check-square-o.svg", "src/assets/content/icons/nopack/unused/checkmark-round.svg", "src/assets/content/icons/nopack/unused/circle-thin.svg", "src/assets/content/icons/nopack/unused/circle.svg", "src/assets/content/icons/nopack/unused/clone.svg", "src/assets/content/icons/nopack/unused/close-thin.svg", "src/assets/content/icons/nopack/unused/connector.svg", "src/assets/content/icons/nopack/unused/credit-card.svg", "src/assets/content/icons/nopack/unused/cross-mark.svg", "src/assets/content/icons/nopack/unused/customer.svg", "src/assets/content/icons/nopack/unused/cw.svg", "src/assets/content/icons/nopack/unused/debitcard.svg", "src/assets/content/icons/nopack/unused/deposit-full.svg", "src/assets/content/icons/nopack/unused/dot-3.svg", "src/assets/content/icons/nopack/unused/email-ver.svg", "src/assets/content/icons/nopack/unused/equal.svg", "src/assets/content/icons/nopack/unused/exclamation-triangle.svg", "src/assets/content/icons/nopack/unused/file-o.svg", "src/assets/content/icons/nopack/unused/files.svg", "src/assets/content/icons/nopack/unused/folder-o.svg", "src/assets/content/icons/nopack/unused/gift-full.svg", "src/assets/content/icons/nopack/unused/giftcards.svg", "src/assets/content/icons/nopack/unused/heart-o.svg", "src/assets/content/icons/nopack/unused/heart.svg", "src/assets/content/icons/nopack/unused/help.svg", "src/assets/content/icons/nopack/unused/history.svg", "src/assets/content/icons/nopack/unused/icons.svg", "src/assets/content/icons/nopack/unused/ios-circle-filled.svg", "src/assets/content/icons/nopack/unused/ios-circle-outline.svg", "src/assets/content/icons/nopack/unused/key.svg", "src/assets/content/icons/nopack/unused/layers-outline.svg", "src/assets/content/icons/nopack/unused/list-alt.svg", "src/assets/content/icons/nopack/unused/login.svg", "src/assets/content/icons/nopack/unused/mask.svg", "src/assets/content/icons/nopack/unused/mining.svg", "src/assets/content/icons/nopack/unused/minus-1.svg", "src/assets/content/icons/nopack/unused/move-updown.svg", "src/assets/content/icons/nopack/unused/paper-airplane.svg", "src/assets/content/icons/nopack/unused/paper-clip.svg", "src/assets/content/icons/nopack/unused/paper-plane.svg", "src/assets/content/icons/nopack/unused/plus-circle.svg", "src/assets/content/icons/nopack/unused/print.svg", "src/assets/content/icons/nopack/unused/recent-changes.svg", "src/assets/content/icons/nopack/unused/rewardsaccount.svg", "src/assets/content/icons/nopack/unused/saving-1.svg", "src/assets/content/icons/nopack/unused/saving.svg", "src/assets/content/icons/nopack/unused/sign-in.svg", "src/assets/content/icons/nopack/unused/sort.svg", "src/assets/content/icons/nopack/unused/speed-average.svg", "src/assets/content/icons/nopack/unused/speed-fast.svg", "src/assets/content/icons/nopack/unused/speed-slow.svg", "src/assets/content/icons/nopack/unused/speed-veryfast.svg", "src/assets/content/icons/nopack/unused/support.svg", "src/assets/content/icons/nopack/unused/thumbs-o-down.svg", "src/assets/content/icons/nopack/unused/transaction.svg", "src/assets/content/icons/nopack/unused/transfer-1.svg", "src/assets/content/icons/nopack/unused/usd-symbol.svg"];
function M(s, t, c) {
  const n = s.slice();
  return n[3] = t[c], n;
}
function P(s) {
  let t, c, n, a, p, l, v, g;
  function o() {
    return (
      /*click_handler*/
      s[2](
        /*iconFile*/
        s[3]
      )
    );
  }
  return {
    c() {
      t = d("span"), c = d("img"), a = E(), p = d("span"), p.textContent = `${/*iconFile*/
      s[3].replace("src/assets/content/icons/", "")}`, l = E(), U(c.src, n = `${ps}/${/*iconFile*/
      s[3].replace("src/", "")}`) || u(c, "src", n), u(c, "alt", `${/*iconFile*/
      s[3].replace("src/assets/content/icons/", "")}`), u(c, "class", "svelte-187mjq9"), u(p, "class", "wb-all svelte-187mjq9"), u(t, "class", "icon-results__cell svelte-187mjq9");
    },
    m(e, i) {
      j(e, t, i), f(t, c), f(t, a), f(t, p), f(t, l), v || (g = [
        z(t, "click", o),
        z(t, "mouseover", vs),
        z(t, "mouseleave", ys),
        z(
          t,
          "keyup",
          /*keyup_handler*/
          s[1]
        )
      ], v = !0);
    },
    p(e, i) {
      s = e;
    },
    d(e) {
      e && x(t), v = !1, $(g);
    }
  };
}
function gs(s) {
  let t, c, n, a, p, l, v, g = N(
    /*iconFiles*/
    s[0]
  ), o = [];
  for (let e = 0; e < g.length; e += 1)
    o[e] = P(M(s, g, e));
  return {
    c() {
      t = d("div"), t.innerHTML = "<span>Copied to clipboard successfully.</span>", c = E(), n = d("div"), a = d("div"), a.innerHTML = '<h1>BBA Icons Package</h1> <p class="lead">Click on icons to copy path and name for use in BBA&#39;s &quot;SvgIcon&quot; components.</p> <img src="http://127.0.0.1:5557/build/external-link.svg" alt=""/>', p = E(), l = d("div"), v = d("div");
      for (let e = 0; e < o.length; e += 1)
        o[e].c();
      u(t, "id", "note"), y(t, "display", "none"), y(t, "position", "fixed"), y(t, "top", "0"), y(t, "left", "0"), y(t, "width", "100%"), y(t, "background", "green"), y(t, "color", "white"), y(t, "text-align", "center"), y(t, "padding", "10px"), y(t, "font-size", "15px"), y(t, "font-weight", "bold"), u(a, "class", "desc"), u(v, "class", "icon-results svelte-187mjq9"), u(l, "class", "icon-list svelte-187mjq9"), u(n, "class", "content svelte-187mjq9");
    },
    m(e, i) {
      j(e, t, i), j(e, c, i), j(e, n, i), f(n, a), f(n, p), f(n, l), f(l, v);
      for (let r = 0; r < o.length; r += 1)
        o[r] && o[r].m(v, null);
    },
    p(e, [i]) {
      if (i & /*handleClick, iconFiles, handleMouseOver, handleMouseLeave, LOCALHOST*/
      1) {
        g = N(
          /*iconFiles*/
          e[0]
        );
        let r;
        for (r = 0; r < g.length; r += 1) {
          const b = M(e, g, r);
          o[r] ? o[r].p(b, i) : (o[r] = P(b), o[r].c(), o[r].m(v, null));
        }
        for (; r < o.length; r += 1)
          o[r].d(1);
        o.length = g.length;
      }
    },
    i: _,
    o: _,
    d(e) {
      e && (x(t), x(c), x(n)), G(o, e);
    }
  };
}
const ps = "https://www.globaltest.com";
function vs(s) {
  s.currentTarget.classList.remove("mouseOff"), s.currentTarget.classList.add("mouseOver");
}
function ys(s) {
  s.currentTarget.classList.remove("mouseOver"), s.currentTarget.classList.add("mouseOff");
}
function ls(s) {
  const t = s.replace("src/assets/content/icons/", "").replace(".svg", "");
  if (navigator.clipboard) {
    let c = document.getElementById("note");
    if (!c)
      return;
    navigator.clipboard.writeText(t).then(
      () => {
        c.style.display = "";
      },
      (n) => {
        c.style.display = "";
      }
    ), setTimeout(
      () => {
        c.style.display = "none";
      },
      3e3
    );
  } else
    alert("Browser doesn't support clipboard");
}
function us(s) {
  const t = is;
  function c(a) {
    Q.call(this, s, a);
  }
  return [t, c, (a) => ls(a)];
}
class ds extends rs {
  constructor(t) {
    super(), es(this, t, us, gs, R, {});
  }
}
const fs = new ds({
  target: document.body
});
export {
  fs as default
};
