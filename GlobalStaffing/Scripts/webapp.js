/*! @license DOMPurify 2.3.5 | (c) Cure53 and other contributors | Released under the Apache license 2.0 and Mozilla Public License 2.0 | github.com/cure53/DOMPurify/blob/2.3.5/LICENSE */
!function (e, t) { "object" == typeof exports && "undefined" != typeof module ? module.exports = t() : "function" == typeof define && define.amd ? define(t) : (e = e || self).DOMPurify = t() }(this, (function () { "use strict"; var e = Object.hasOwnProperty, t = Object.setPrototypeOf, n = Object.isFrozen, r = Object.getPrototypeOf, o = Object.getOwnPropertyDescriptor, i = Object.freeze, a = Object.seal, l = Object.create, c = "undefined" != typeof Reflect && Reflect, s = c.apply, u = c.construct; s || (s = function (e, t, n) { return e.apply(t, n) }), i || (i = function (e) { return e }), a || (a = function (e) { return e }), u || (u = function (e, t) { return new (Function.prototype.bind.apply(e, [null].concat(function (e) { if (Array.isArray(e)) { for (var t = 0, n = Array(e.length); t < e.length; t++)n[t] = e[t]; return n } return Array.from(e) }(t)))) }); var m, f = A(Array.prototype.forEach), d = A(Array.prototype.pop), p = A(Array.prototype.push), h = A(String.prototype.toLowerCase), g = A(String.prototype.match), y = A(String.prototype.replace), v = A(String.prototype.indexOf), b = A(String.prototype.trim), T = A(RegExp.prototype.test), N = (m = TypeError, function () { for (var e = arguments.length, t = Array(e), n = 0; n < e; n++)t[n] = arguments[n]; return u(m, t) }); function A(e) { return function (t) { for (var n = arguments.length, r = Array(n > 1 ? n - 1 : 0), o = 1; o < n; o++)r[o - 1] = arguments[o]; return s(e, t, r) } } function E(e, r) { t && t(e, null); for (var o = r.length; o--;) { var i = r[o]; if ("string" == typeof i) { var a = h(i); a !== i && (n(r) || (r[o] = a), i = a) } e[i] = !0 } return e } function x(t) { var n = l(null), r = void 0; for (r in t) s(e, t, [r]) && (n[r] = t[r]); return n } function k(e, t) { for (; null !== e;) { var n = o(e, t); if (n) { if (n.get) return A(n.get); if ("function" == typeof n.value) return A(n.value) } e = r(e) } return function (e) { return console.warn("fallback value for", e), null } } var S = i(["a", "abbr", "acronym", "address", "area", "article", "aside", "audio", "b", "bdi", "bdo", "big", "blink", "blockquote", "body", "br", "button", "canvas", "caption", "center", "cite", "code", "col", "colgroup", "content", "data", "datalist", "dd", "decorator", "del", "details", "dfn", "dialog", "dir", "div", "dl", "dt", "element", "em", "fieldset", "figcaption", "figure", "font", "footer", "form", "h1", "h2", "h3", "h4", "h5", "h6", "head", "header", "hgroup", "hr", "html", "i", "img", "input", "ins", "kbd", "label", "legend", "li", "main", "map", "mark", "marquee", "menu", "menuitem", "meter", "nav", "nobr", "ol", "optgroup", "option", "output", "p", "picture", "pre", "progress", "q", "rp", "rt", "ruby", "s", "samp", "section", "select", "shadow", "small", "source", "spacer", "span", "strike", "strong", "style", "sub", "summary", "sup", "table", "tbody", "td", "template", "textarea", "tfoot", "th", "thead", "time", "tr", "track", "tt", "u", "ul", "var", "video", "wbr"]), w = i(["svg", "a", "altglyph", "altglyphdef", "altglyphitem", "animatecolor", "animatemotion", "animatetransform", "circle", "clippath", "defs", "desc", "ellipse", "filter", "font", "g", "glyph", "glyphref", "hkern", "image", "line", "lineargradient", "marker", "mask", "metadata", "mpath", "path", "pattern", "polygon", "polyline", "radialgradient", "rect", "stop", "style", "switch", "symbol", "text", "textpath", "title", "tref", "tspan", "view", "vkern"]), _ = i(["feBlend", "feColorMatrix", "feComponentTransfer", "feComposite", "feConvolveMatrix", "feDiffuseLighting", "feDisplacementMap", "feDistantLight", "feFlood", "feFuncA", "feFuncB", "feFuncG", "feFuncR", "feGaussianBlur", "feImage", "feMerge", "feMergeNode", "feMorphology", "feOffset", "fePointLight", "feSpecularLighting", "feSpotLight", "feTile", "feTurbulence"]), O = i(["animate", "color-profile", "cursor", "discard", "fedropshadow", "font-face", "font-face-format", "font-face-name", "font-face-src", "font-face-uri", "foreignobject", "hatch", "hatchpath", "mesh", "meshgradient", "meshpatch", "meshrow", "missing-glyph", "script", "set", "solidcolor", "unknown", "use"]), D = i(["math", "menclose", "merror", "mfenced", "mfrac", "mglyph", "mi", "mlabeledtr", "mmultiscripts", "mn", "mo", "mover", "mpadded", "mphantom", "mroot", "mrow", "ms", "mspace", "msqrt", "mstyle", "msub", "msup", "msubsup", "mtable", "mtd", "mtext", "mtr", "munder", "munderover"]), M = i(["maction", "maligngroup", "malignmark", "mlongdiv", "mscarries", "mscarry", "msgroup", "mstack", "msline", "msrow", "semantics", "annotation", "annotation-xml", "mprescripts", "none"]), C = i(["#text"]), L = i(["accept", "action", "align", "alt", "autocapitalize", "autocomplete", "autopictureinpicture", "autoplay", "background", "bgcolor", "border", "capture", "cellpadding", "cellspacing", "checked", "cite", "class", "clear", "color", "cols", "colspan", "controls", "controlslist", "coords", "crossorigin", "datetime", "decoding", "default", "dir", "disabled", "disablepictureinpicture", "disableremoteplayback", "download", "draggable", "enctype", "enterkeyhint", "face", "for", "headers", "height", "hidden", "high", "href", "hreflang", "id", "inputmode", "integrity", "ismap", "kind", "label", "lang", "list", "loading", "loop", "low", "max", "maxlength", "media", "method", "min", "minlength", "multiple", "muted", "name", "nonce", "noshade", "novalidate", "nowrap", "open", "optimum", "pattern", "placeholder", "playsinline", "poster", "preload", "pubdate", "radiogroup", "readonly", "rel", "required", "rev", "reversed", "role", "rows", "rowspan", "spellcheck", "scope", "selected", "shape", "size", "sizes", "span", "srclang", "start", "src", "srcset", "step", "style", "summary", "tabindex", "title", "translate", "type", "usemap", "valign", "value", "width", "xmlns", "slot"]), R = i(["accent-height", "accumulate", "additive", "alignment-baseline", "ascent", "attributename", "attributetype", "azimuth", "basefrequency", "baseline-shift", "begin", "bias", "by", "class", "clip", "clippathunits", "clip-path", "clip-rule", "color", "color-interpolation", "color-interpolation-filters", "color-profile", "color-rendering", "cx", "cy", "d", "dx", "dy", "diffuseconstant", "direction", "display", "divisor", "dur", "edgemode", "elevation", "end", "fill", "fill-opacity", "fill-rule", "filter", "filterunits", "flood-color", "flood-opacity", "font-family", "font-size", "font-size-adjust", "font-stretch", "font-style", "font-variant", "font-weight", "fx", "fy", "g1", "g2", "glyph-name", "glyphref", "gradientunits", "gradienttransform", "height", "href", "id", "image-rendering", "in", "in2", "k", "k1", "k2", "k3", "k4", "kerning", "keypoints", "keysplines", "keytimes", "lang", "lengthadjust", "letter-spacing", "kernelmatrix", "kernelunitlength", "lighting-color", "local", "marker-end", "marker-mid", "marker-start", "markerheight", "markerunits", "markerwidth", "maskcontentunits", "maskunits", "max", "mask", "media", "method", "mode", "min", "name", "numoctaves", "offset", "operator", "opacity", "order", "orient", "orientation", "origin", "overflow", "paint-order", "path", "pathlength", "patterncontentunits", "patterntransform", "patternunits", "points", "preservealpha", "preserveaspectratio", "primitiveunits", "r", "rx", "ry", "radius", "refx", "refy", "repeatcount", "repeatdur", "restart", "result", "rotate", "scale", "seed", "shape-rendering", "specularconstant", "specularexponent", "spreadmethod", "startoffset", "stddeviation", "stitchtiles", "stop-color", "stop-opacity", "stroke-dasharray", "stroke-dashoffset", "stroke-linecap", "stroke-linejoin", "stroke-miterlimit", "stroke-opacity", "stroke", "stroke-width", "style", "surfacescale", "systemlanguage", "tabindex", "targetx", "targety", "transform", "transform-origin", "text-anchor", "text-decoration", "text-rendering", "textlength", "type", "u1", "u2", "unicode", "values", "viewbox", "visibility", "version", "vert-adv-y", "vert-origin-x", "vert-origin-y", "width", "word-spacing", "wrap", "writing-mode", "xchannelselector", "ychannelselector", "x", "x1", "x2", "xmlns", "y", "y1", "y2", "z", "zoomandpan"]), I = i(["accent", "accentunder", "align", "bevelled", "close", "columnsalign", "columnlines", "columnspan", "denomalign", "depth", "dir", "display", "displaystyle", "encoding", "fence", "frame", "height", "href", "id", "largeop", "length", "linethickness", "lspace", "lquote", "mathbackground", "mathcolor", "mathsize", "mathvariant", "maxsize", "minsize", "movablelimits", "notation", "numalign", "open", "rowalign", "rowlines", "rowspacing", "rowspan", "rspace", "rquote", "scriptlevel", "scriptminsize", "scriptsizemultiplier", "selection", "separator", "separators", "stretchy", "subscriptshift", "supscriptshift", "symmetric", "voffset", "width", "xmlns"]), F = i(["xlink:href", "xml:id", "xlink:title", "xml:space", "xmlns:xlink"]), H = a(/\{\{[\s\S]*|[\s\S]*\}\}/gm), U = a(/<%[\s\S]*|[\s\S]*%>/gm), z = a(/^data-[\-\w.\u00B7-\uFFFF]/), B = a(/^aria-[\-\w]+$/), j = a(/^(?:(?:(?:f|ht)tps?|mailto|tel|callto|cid|xmpp):|[^a-z]|[a-z+.\-]+(?:[^a-z+.\-:]|$))/i), P = a(/^(?:\w+script|data):/i), G = a(/[\u0000-\u0020\u00A0\u1680\u180E\u2000-\u2029\u205F\u3000]/g), W = "function" == typeof Symbol && "symbol" == typeof Symbol.iterator ? function (e) { return typeof e } : function (e) { return e && "function" == typeof Symbol && e.constructor === Symbol && e !== Symbol.prototype ? "symbol" : typeof e }; function q(e) { if (Array.isArray(e)) { for (var t = 0, n = Array(e.length); t < e.length; t++)n[t] = e[t]; return n } return Array.from(e) } var Y = function () { return "undefined" == typeof window ? null : window }, K = function (e, t) { if ("object" !== (void 0 === e ? "undefined" : W(e)) || "function" != typeof e.createPolicy) return null; var n = null, r = "data-tt-policy-suffix"; t.currentScript && t.currentScript.hasAttribute(r) && (n = t.currentScript.getAttribute(r)); var o = "dompurify" + (n ? "#" + n : ""); try { return e.createPolicy(o, { createHTML: function (e) { return e } }) } catch (e) { return console.warn("TrustedTypes policy " + o + " could not be created."), null } }; return function e() { var t = arguments.length > 0 && void 0 !== arguments[0] ? arguments[0] : Y(), n = function (t) { return e(t) }; if (n.version = "2.3.5", n.removed = [], !t || !t.document || 9 !== t.document.nodeType) return n.isSupported = !1, n; var r = t.document, o = t.document, a = t.DocumentFragment, l = t.HTMLTemplateElement, c = t.Node, s = t.Element, u = t.NodeFilter, m = t.NamedNodeMap, A = void 0 === m ? t.NamedNodeMap || t.MozNamedAttrMap : m, V = t.HTMLFormElement, X = t.DOMParser, $ = t.trustedTypes, Z = s.prototype, J = k(Z, "cloneNode"), Q = k(Z, "nextSibling"), ee = k(Z, "childNodes"), te = k(Z, "parentNode"); if ("function" == typeof l) { var ne = o.createElement("template"); ne.content && ne.content.ownerDocument && (o = ne.content.ownerDocument) } var re = K($, r), oe = re ? re.createHTML("") : "", ie = o, ae = ie.implementation, le = ie.createNodeIterator, ce = ie.createDocumentFragment, se = ie.getElementsByTagName, ue = r.importNode, me = {}; try { me = x(o).documentMode ? o.documentMode : {} } catch (e) { } var fe = {}; n.isSupported = "function" == typeof te && ae && void 0 !== ae.createHTMLDocument && 9 !== me; var de = H, pe = U, he = z, ge = B, ye = P, ve = G, be = j, Te = null, Ne = E({}, [].concat(q(S), q(w), q(_), q(D), q(C))), Ae = null, Ee = E({}, [].concat(q(L), q(R), q(I), q(F))), xe = Object.seal(Object.create(null, { tagNameCheck: { writable: !0, configurable: !1, enumerable: !0, value: null }, attributeNameCheck: { writable: !0, configurable: !1, enumerable: !0, value: null }, allowCustomizedBuiltInElements: { writable: !0, configurable: !1, enumerable: !0, value: !1 } })), ke = null, Se = null, we = !0, _e = !0, Oe = !1, De = !1, Me = !1, Ce = !1, Le = !1, Re = !1, Ie = !1, Fe = !1, He = !0, Ue = !0, ze = !1, Be = {}, je = null, Pe = E({}, ["annotation-xml", "audio", "colgroup", "desc", "foreignobject", "head", "iframe", "math", "mi", "mn", "mo", "ms", "mtext", "noembed", "noframes", "noscript", "plaintext", "script", "style", "svg", "template", "thead", "title", "video", "xmp"]), Ge = null, We = E({}, ["audio", "video", "img", "source", "image", "track"]), qe = null, Ye = E({}, ["alt", "class", "for", "id", "label", "name", "pattern", "placeholder", "role", "summary", "title", "value", "style", "xmlns"]), Ke = "http://www.w3.org/1998/Math/MathML", Ve = "http://www.w3.org/2000/svg", Xe = "http://www.w3.org/1999/xhtml", $e = Xe, Ze = !1, Je = void 0, Qe = ["application/xhtml+xml", "text/html"], et = "text/html", tt = void 0, nt = null, rt = o.createElement("form"), ot = function (e) { return e instanceof RegExp || e instanceof Function }, it = function (e) { nt && nt === e || (e && "object" === (void 0 === e ? "undefined" : W(e)) || (e = {}), e = x(e), Te = "ALLOWED_TAGS" in e ? E({}, e.ALLOWED_TAGS) : Ne, Ae = "ALLOWED_ATTR" in e ? E({}, e.ALLOWED_ATTR) : Ee, qe = "ADD_URI_SAFE_ATTR" in e ? E(x(Ye), e.ADD_URI_SAFE_ATTR) : Ye, Ge = "ADD_DATA_URI_TAGS" in e ? E(x(We), e.ADD_DATA_URI_TAGS) : We, je = "FORBID_CONTENTS" in e ? E({}, e.FORBID_CONTENTS) : Pe, ke = "FORBID_TAGS" in e ? E({}, e.FORBID_TAGS) : {}, Se = "FORBID_ATTR" in e ? E({}, e.FORBID_ATTR) : {}, Be = "USE_PROFILES" in e && e.USE_PROFILES, we = !1 !== e.ALLOW_ARIA_ATTR, _e = !1 !== e.ALLOW_DATA_ATTR, Oe = e.ALLOW_UNKNOWN_PROTOCOLS || !1, De = e.SAFE_FOR_TEMPLATES || !1, Me = e.WHOLE_DOCUMENT || !1, Re = e.RETURN_DOM || !1, Ie = e.RETURN_DOM_FRAGMENT || !1, Fe = e.RETURN_TRUSTED_TYPE || !1, Le = e.FORCE_BODY || !1, He = !1 !== e.SANITIZE_DOM, Ue = !1 !== e.KEEP_CONTENT, ze = e.IN_PLACE || !1, be = e.ALLOWED_URI_REGEXP || be, $e = e.NAMESPACE || Xe, e.CUSTOM_ELEMENT_HANDLING && ot(e.CUSTOM_ELEMENT_HANDLING.tagNameCheck) && (xe.tagNameCheck = e.CUSTOM_ELEMENT_HANDLING.tagNameCheck), e.CUSTOM_ELEMENT_HANDLING && ot(e.CUSTOM_ELEMENT_HANDLING.attributeNameCheck) && (xe.attributeNameCheck = e.CUSTOM_ELEMENT_HANDLING.attributeNameCheck), e.CUSTOM_ELEMENT_HANDLING && "boolean" == typeof e.CUSTOM_ELEMENT_HANDLING.allowCustomizedBuiltInElements && (xe.allowCustomizedBuiltInElements = e.CUSTOM_ELEMENT_HANDLING.allowCustomizedBuiltInElements), Je = Je = -1 === Qe.indexOf(e.PARSER_MEDIA_TYPE) ? et : e.PARSER_MEDIA_TYPE, tt = "application/xhtml+xml" === Je ? function (e) { return e } : h, De && (_e = !1), Ie && (Re = !0), Be && (Te = E({}, [].concat(q(C))), Ae = [], !0 === Be.html && (E(Te, S), E(Ae, L)), !0 === Be.svg && (E(Te, w), E(Ae, R), E(Ae, F)), !0 === Be.svgFilters && (E(Te, _), E(Ae, R), E(Ae, F)), !0 === Be.mathMl && (E(Te, D), E(Ae, I), E(Ae, F))), e.ADD_TAGS && (Te === Ne && (Te = x(Te)), E(Te, e.ADD_TAGS)), e.ADD_ATTR && (Ae === Ee && (Ae = x(Ae)), E(Ae, e.ADD_ATTR)), e.ADD_URI_SAFE_ATTR && E(qe, e.ADD_URI_SAFE_ATTR), e.FORBID_CONTENTS && (je === Pe && (je = x(je)), E(je, e.FORBID_CONTENTS)), Ue && (Te["#text"] = !0), Me && E(Te, ["html", "head", "body"]), Te.table && (E(Te, ["tbody"]), delete ke.tbody), i && i(e), nt = e) }, at = E({}, ["mi", "mo", "mn", "ms", "mtext"]), lt = E({}, ["foreignobject", "desc", "title", "annotation-xml"]), ct = E({}, w); E(ct, _), E(ct, O); var st = E({}, D); E(st, M); var ut = function (e) { var t = te(e); t && t.tagName || (t = { namespaceURI: Xe, tagName: "template" }); var n = h(e.tagName), r = h(t.tagName); if (e.namespaceURI === Ve) return t.namespaceURI === Xe ? "svg" === n : t.namespaceURI === Ke ? "svg" === n && ("annotation-xml" === r || at[r]) : Boolean(ct[n]); if (e.namespaceURI === Ke) return t.namespaceURI === Xe ? "math" === n : t.namespaceURI === Ve ? "math" === n && lt[r] : Boolean(st[n]); if (e.namespaceURI === Xe) { if (t.namespaceURI === Ve && !lt[r]) return !1; if (t.namespaceURI === Ke && !at[r]) return !1; var o = E({}, ["title", "style", "font", "a", "script"]); return !st[n] && (o[n] || !ct[n]) } return !1 }, mt = function (e) { p(n.removed, { element: e }); try { e.parentNode.removeChild(e) } catch (t) { try { e.outerHTML = oe } catch (t) { e.remove() } } }, ft = function (e, t) { try { p(n.removed, { attribute: t.getAttributeNode(e), from: t }) } catch (e) { p(n.removed, { attribute: null, from: t }) } if (t.removeAttribute(e), "is" === e && !Ae[e]) if (Re || Ie) try { mt(t) } catch (e) { } else try { t.setAttribute(e, "") } catch (e) { } }, dt = function (e) { var t = void 0, n = void 0; if (Le) e = "<remove></remove>" + e; else { var r = g(e, /^[\r\n\t ]+/); n = r && r[0] } "application/xhtml+xml" === Je && (e = '<html xmlns="http://www.w3.org/1999/xhtml"><head></head><body>' + e + "</body></html>"); var i = re ? re.createHTML(e) : e; if ($e === Xe) try { t = (new X).parseFromString(i, Je) } catch (e) { } if (!t || !t.documentElement) { t = ae.createDocument($e, "template", null); try { t.documentElement.innerHTML = Ze ? "" : i } catch (e) { } } var a = t.body || t.documentElement; return e && n && a.insertBefore(o.createTextNode(n), a.childNodes[0] || null), $e === Xe ? se.call(t, Me ? "html" : "body")[0] : Me ? t.documentElement : a }, pt = function (e) { return le.call(e.ownerDocument || e, e, u.SHOW_ELEMENT | u.SHOW_COMMENT | u.SHOW_TEXT, null, !1) }, ht = function (e) { return e instanceof V && ("string" != typeof e.nodeName || "string" != typeof e.textContent || "function" != typeof e.removeChild || !(e.attributes instanceof A) || "function" != typeof e.removeAttribute || "function" != typeof e.setAttribute || "string" != typeof e.namespaceURI || "function" != typeof e.insertBefore) }, gt = function (e) { return "object" === (void 0 === c ? "undefined" : W(c)) ? e instanceof c : e && "object" === (void 0 === e ? "undefined" : W(e)) && "number" == typeof e.nodeType && "string" == typeof e.nodeName }, yt = function (e, t, r) { fe[e] && f(fe[e], (function (e) { e.call(n, t, r, nt) })) }, vt = function (e) { var t = void 0; if (yt("beforeSanitizeElements", e, null), ht(e)) return mt(e), !0; if (g(e.nodeName, /[\u0080-\uFFFF]/)) return mt(e), !0; var r = tt(e.nodeName); if (yt("uponSanitizeElement", e, { tagName: r, allowedTags: Te }), !gt(e.firstElementChild) && (!gt(e.content) || !gt(e.content.firstElementChild)) && T(/<[/\w]/g, e.innerHTML) && T(/<[/\w]/g, e.textContent)) return mt(e), !0; if ("select" === r && T(/<template/i, e.innerHTML)) return mt(e), !0; if (!Te[r] || ke[r]) { if (Ue && !je[r]) { var o = te(e) || e.parentNode, i = ee(e) || e.childNodes; if (i && o) for (var a = i.length - 1; a >= 0; --a)o.insertBefore(J(i[a], !0), Q(e)) } if (!ke[r] && Tt(r)) { if (xe.tagNameCheck instanceof RegExp && T(xe.tagNameCheck, r)) return !1; if (xe.tagNameCheck instanceof Function && xe.tagNameCheck(r)) return !1 } return mt(e), !0 } return e instanceof s && !ut(e) ? (mt(e), !0) : "noscript" !== r && "noembed" !== r || !T(/<\/no(script|embed)/i, e.innerHTML) ? (De && 3 === e.nodeType && (t = e.textContent, t = y(t, de, " "), t = y(t, pe, " "), e.textContent !== t && (p(n.removed, { element: e.cloneNode() }), e.textContent = t)), yt("afterSanitizeElements", e, null), !1) : (mt(e), !0) }, bt = function (e, t, n) { if (He && ("id" === t || "name" === t) && (n in o || n in rt)) return !1; if (_e && !Se[t] && T(he, t)); else if (we && T(ge, t)); else if (!Ae[t] || Se[t]) { if (!(Tt(e) && (xe.tagNameCheck instanceof RegExp && T(xe.tagNameCheck, e) || xe.tagNameCheck instanceof Function && xe.tagNameCheck(e)) && (xe.attributeNameCheck instanceof RegExp && T(xe.attributeNameCheck, t) || xe.attributeNameCheck instanceof Function && xe.attributeNameCheck(t)) || "is" === t && xe.allowCustomizedBuiltInElements && (xe.tagNameCheck instanceof RegExp && T(xe.tagNameCheck, n) || xe.tagNameCheck instanceof Function && xe.tagNameCheck(n)))) return !1 } else if (qe[t]); else if (T(be, y(n, ve, ""))); else if ("src" !== t && "xlink:href" !== t && "href" !== t || "script" === e || 0 !== v(n, "data:") || !Ge[e]) { if (Oe && !T(ye, y(n, ve, ""))); else if (n) return !1 } else; return !0 }, Tt = function (e) { return e.indexOf("-") > 0 }, Nt = function (e) { var t = void 0, r = void 0, o = void 0, i = void 0; yt("beforeSanitizeAttributes", e, null); var a = e.attributes; if (a) { var l = { attrName: "", attrValue: "", keepAttr: !0, allowedAttributes: Ae }; for (i = a.length; i--;) { var c = t = a[i], s = c.name, u = c.namespaceURI; if (r = b(t.value), o = tt(s), l.attrName = o, l.attrValue = r, l.keepAttr = !0, l.forceKeepAttr = void 0, yt("uponSanitizeAttribute", e, l), r = l.attrValue, !l.forceKeepAttr && (ft(s, e), l.keepAttr)) if (T(/\/>/i, r)) ft(s, e); else { De && (r = y(r, de, " "), r = y(r, pe, " ")); var m = tt(e.nodeName); if (bt(m, o, r)) try { u ? e.setAttributeNS(u, s, r) : e.setAttribute(s, r), d(n.removed) } catch (e) { } } } yt("afterSanitizeAttributes", e, null) } }, At = function e(t) { var n = void 0, r = pt(t); for (yt("beforeSanitizeShadowDOM", t, null); n = r.nextNode();)yt("uponSanitizeShadowNode", n, null), vt(n) || (n.content instanceof a && e(n.content), Nt(n)); yt("afterSanitizeShadowDOM", t, null) }; return n.sanitize = function (e, o) { var i = void 0, l = void 0, s = void 0, u = void 0, m = void 0; if ((Ze = !e) && (e = "\x3c!--\x3e"), "string" != typeof e && !gt(e)) { if ("function" != typeof e.toString) throw N("toString is not a function"); if ("string" != typeof (e = e.toString())) throw N("dirty is not a string, aborting") } if (!n.isSupported) { if ("object" === W(t.toStaticHTML) || "function" == typeof t.toStaticHTML) { if ("string" == typeof e) return t.toStaticHTML(e); if (gt(e)) return t.toStaticHTML(e.outerHTML) } return e } if (Ce || it(o), n.removed = [], "string" == typeof e && (ze = !1), ze) { if (e.nodeName) { var f = tt(e.nodeName); if (!Te[f] || ke[f]) throw N("root node is forbidden and cannot be sanitized in-place") } } else if (e instanceof c) 1 === (l = (i = dt("\x3c!----\x3e")).ownerDocument.importNode(e, !0)).nodeType && "BODY" === l.nodeName || "HTML" === l.nodeName ? i = l : i.appendChild(l); else { if (!Re && !De && !Me && -1 === e.indexOf("<")) return re && Fe ? re.createHTML(e) : e; if (!(i = dt(e))) return Re ? null : Fe ? oe : "" } i && Le && mt(i.firstChild); for (var d = pt(ze ? e : i); s = d.nextNode();)3 === s.nodeType && s === u || vt(s) || (s.content instanceof a && At(s.content), Nt(s), u = s); if (u = null, ze) return e; if (Re) { if (Ie) for (m = ce.call(i.ownerDocument); i.firstChild;)m.appendChild(i.firstChild); else m = i; return Ae.shadowroot && (m = ue.call(r, m, !0)), m } var p = Me ? i.outerHTML : i.innerHTML; return De && (p = y(p, de, " "), p = y(p, pe, " ")), re && Fe ? re.createHTML(p) : p }, n.setConfig = function (e) { it(e), Ce = !0 }, n.clearConfig = function () { nt = null, Ce = !1 }, n.isValidAttribute = function (e, t, n) { nt || it({}); var r = tt(e), o = tt(t); return bt(r, o, n) }, n.addHook = function (e, t) { "function" == typeof t && (fe[e] = fe[e] || [], p(fe[e], t)) }, n.removeHook = function (e) { fe[e] && d(fe[e]) }, n.removeHooks = function (e) { fe[e] && (fe[e] = []) }, n.removeAllHooks = function () { fe = {} }, n }() }));
//# sourceMappingURL=purify.min.js.map

function hClean(h) {
    if (h && h.startsWith("<tr")) return h;
    return DOMPurify.sanitize(h, { ADD_ATTR: ['onClick'] }, { ALLOW_DATA_ATTR: true });
}

var loading = x0(".loadingAnimation");
var txtAmountWrap = x0(".txtAmountWrap");
var contentFrame = x0("#contentFrame");

var isMouseDown = false;

/* predefined selectors */
var Selector = {
    DISMISS: '[data-dismiss="alert"]',
    DATAFLY: '[data-fly]',
    DATAUPDATE: '[data-update]',
    DATACB: '[data-cb]'
};

Math.fixRounding = function fixRounding(value, precision) {
    var power = Math.pow(10, precision || 0);
    return Math.round(value * power) / power;
}

function formatter(number, abbr, decimals) {
    let f2 = abbr || currencyAbbr;
    if (f2 != "" && f2.endsWith("-")) {
        f2 = f2.replace("-", "")
    }
    let f3 = decimals || 2;
    let f = new Intl.NumberFormat(hLocale, {
        style: 'decimal',
        currency: f2,
        minimumFractionDigits: f3
    });
    return currencyFormat.replace("x", f.format(Math.fixRounding(number, f3)));
}

function formatterCrypto(number, abbr, decimals) {
    let f2 = abbr || hCryptoDefault;
    if (f2.indexOf("-") > -1) {
        f2 = f2.split("-")[0];
    }
    let f3 = decimals || 2;
    if (decimals == false) { // put decimals to false to avoid rounding
        return number + " " + f2;
    }
    let n = Math.fixRounding(number, f3);
    return n + " " + f2;
}

function removeParams(sParam) {
    var url = window.location.href.split('?')[0] + '?';
    var sPageURL = decodeURIComponent(window.location.search.substring(1)),
        sURLVariables = sPageURL.split('&'),
        sParameterName,
        i;

    for (i = 0; i < sURLVariables.length; i++) {
        sParameterName = sURLVariables[i].split('=');
        if (sParameterName[0] != sParam) {
            url = url + sParameterName[0] + '=' + sParameterName[1] + '&'
        }
    }
    return url.substring(0, url.length - 1);
}

function selectOptionByValue(element, value) {
    head.ready(["jquery"], function () {
        let el = $(element);
        let selOption = el.find("option[value='" + value + "']");
        if (selOption.length > 0) {
            selOption.prop('selected', true);
            selOption.attr("selected", "selected");
            return true;
        } else {
            return false;
        }
    });
}

function dispatchEvent(eventtype, element, destroy) {
    let dspEvent = new Event(eventtype);
    if (element) {
        element.dispatchEvent(dspEvent);
    } else {
        document.dispatchEvent(dspEvent);
        if (destroy == true || destroy == "true") {
            document.removeEventListener(dspEvent, arguments.callee);
        }
    }
}

function wrap(object, wraptype, wrapid, wrapclass) {
    let wt = wraptype || "div";
    let wid = wrapid || "";
    let newDiv = document.createElement(wt);
    newDiv.setAttribute("id", wid);
    newDiv.setAttribute("class", wrapclass);
    object.before(newDiv);
    newDiv.appendChild(object);
}

function unwrap(object) {
    var el = object;
    var parent = el.parentNode;
    while (el.firstChild) parent.insertBefore(el.firstChild, el);
    parent.removeChild(el);
}

// example truncText("STRINGxxx",10,5)
function truncText(str, firstCharCount = str.length, endCharCount = 0, dotCount = 3) {
    var convertedStr = "";
    convertedStr += str.substring(0, firstCharCount);
    convertedStr += ".".repeat(dotCount);
    convertedStr += str.substring(str.length - endCharCount, str.length);
    return convertedStr;
}

function pageReload() {
    location.reload();
}

function generateFormData(element) {
    var frm = document.createElement("FORM");
    let frmClone = element.cloneNode(true);
    frm.appendChild(frmClone);
    let frmData = serialize(frm);
    delete frm;
    return frmData;
}

function serialize(form) {
    'use strict';
    var i, j, len, jLen, formElement, q = [];
    function urlencode(str) {
        // http://kevin.vanzonneveld.net
        // Tilde should be allowed unescaped in future versions of PHP (as reflected below), but if you want to reflect current
        // PHP behavior, you would need to add ".replace(/~/g, '%7E');" to the following.
        //return encodeURIComponent(str).replace(/!/g, '%21').replace(/'/g, '%27').replace(/\(/g, '%28').
        //    replace(/\)/g, '%29').replace(/\*/g, '%2A').replace(/%20/g, '+');
        return str;
    }
    function addNameValue(name, value) {
        q.push(urlencode(name) + '=' + urlencode(value));
    }
    if (!form || !form.nodeName || form.nodeName.toLowerCase() !== 'form') {
        throw 'You must supply a form element';
    }
    for (i = 0, len = form.elements.length; i < len; i++) {
        formElement = form.elements[i];
        if (formElement.name === '' || formElement.disabled) {
            continue;
        }
        switch (formElement.nodeName.toLowerCase()) {
            case 'input':
                switch (formElement.type) {
                    case 'text':
                    case 'hidden':
                    case 'password':
                    case 'button': // Not submitted when submitting form manually, though jQuery does serialize this and it can be an HTML4 successful control
                    case 'submit':
                        addNameValue(formElement.name, hClean(formElement.value));
                        break;
                    case 'checkbox':
                    case 'radio':
                        if (formElement.checked) {
                            addNameValue(formElement.name, formElement.value);
                        }
                        break;
                    case 'file':
                        // addNameValue(formElement.name, formElement.value); // Will work and part of HTML4 "successful controls", but not used in jQuery
                        break;
                    case 'reset':
                        break;

                }
                break;
            case 'textarea':
                addNameValue(formElement.name, hClean(formElement.value));
                break;
            case 'select':
                switch (formElement.type) {
                    case 'select-one':
                        addNameValue(formElement.name, hClean(formElement.value));
                        break;
                    case 'select-multiple':
                        for (j = 0, jLen = formElement.options.length; j < jLen; j++) {
                            if (formElement.options[j].selected) {
                                addNameValue(formElement.name, hClean(formElement.options[j].value));
                            }
                        }
                        break;
                }
                break;
            case 'button': // jQuery does not submit these, though it is an HTML4 successful control
                switch (formElement.type) {
                    case 'reset':
                    case 'submit':
                    case 'button':
                        addNameValue(formElement.name, hClean(formElement.value));
                        break;
                }
                break;
        }
    }
    return q.join('&');
}

var getAJAXRequests = (function () {
    var oldSend = XMLHttpRequest.prototype.send,
        currentRequests = [];

    XMLHttpRequest.prototype.send = function () {
        currentRequests.push(this); // add this request to the stack
        oldSend.apply(this, arguments); // run the original function

        // add an event listener to remove the object from the array
        // when the request is complete
        this.addEventListener('readystatechange', function () {
            var idx;

            if (this.readyState === XMLHttpRequest.DONE) {
                idx = currentRequests.indexOf(this);
                if (idx > -1) {
                    currentRequests.splice(idx, 1);
                }
            }
        }, false);
    };

    return function () {
        return currentRequests;
    }
}());

function postAjax(url, data, success, error) {
    var params = typeof data == 'string' ? data : Object.keys(data).map(
        function (k) { return encodeURIComponent(k) + '=' + encodeURIComponent(data[k]) }
    ).join('&');

    var xhr = window.XMLHttpRequest ? new XMLHttpRequest() : new ActiveXObject("Microsoft.XMLHTTP");
    xhr.open('POST', url);
    xhr.onreadystatechange = function () {
        if (xhr.readyState > 3 && xhr.status == 200) { if (success != null) success(xhr.responseText); } else if (xhr.readyState > 3 && xhr.status > 200 && error != undefined && error != null) { error(xhr.responseText); }
    };
    xhr.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
    xhr.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded');
    xhr.send(params);
    //var event = new CustomEvent("ajaxComplete");
    //document.dispatchEvent(event);
    return xhr;
}
// example request
//postAjax('http://foo.bar/', 'p1=1&p2=Hello+World', function (data) { console.log(data); });
// example request with data object
//postAjax('http://foo.bar/', { p1: 1, p2: 'Hello World' }, function (data) { console.log(data); });

function execute(event) {
    if (typeof event != "undefined") {
        var element = "";
        var dataF = "";
        var dataP = "";
        if (event.srcElement != undefined || event.target != undefined) {
            // is DOM element
            if (event.srcElement != undefined) {
                element = event.srcElement;
                if (element.getAttribute("data-f") == null) {
                    if (element.closest("[data-f]")) {
                        element = element.closest("[data-f]");
                    }
                }
            } else if (event.target != undefined) {
                element = event.target;
                if (element.getAttribute("data-f") == null) {
                    if (element.closest("[data-f]")) {
                        element = element.closest("[data-f]");
                    }
                }
            }
            //element.classList.add("ex__targcls");
            dataF = element.getAttribute("data-f");
            dataP = element.getAttribute("data-p");
        } else {
            // object parameters
            dataF = event.dataF;
            if (event.dataP != undefined) {
                dataP = event.dataP;
                /* prevent fail by checking for function() and remove () leaving function name only otherwise function will return undefined when executed */
                if (dataF.indexOf("(") > -1) {
                    ndataF = dataF.split("(")[0];
                    dataF = ndataF;
                }
            } else {
                dataP = "";
                if (dataF.indexOf("(") > -1) {
                    //function('asdasd')
                    ndataF = dataF.split("(")[0];
                    ndataP = dataF.split("(")[1].split(")")[0];
                    dataF = ndataF;
                    dataP = ndataP;
                }
            }
        }
        var fnstring = dataF;
        var fn = window[fnstring];

        var fnparams = "";

        if (Array.isArray(dataP)) {
            fnparams = dataP;
        } else {
            if (typeof dataP == "object") {
                fnparams = dataP;
            }else if (dataP.toString().indexOf(",") > -1) {
                /* split by comma ONLY OUTSIDE parenthesis */
                fnparams = dataP.split(/\,\s?(?![^\(]*\))/);
            } else {
                fnparams = [dataP];
            }
        }

        if (fnparams == null) {
            fnparams = "";
        }

        // replaces !!~!! with comma from executePost data to avoid comma parameter split issue
        for (var i = 0; i < fnparams.length; i++) {
            if (typeof fnparams[i] == "string") {
                fnparams[i] = fnparams[i].replace(/!!~!!/g, ',');
            }
        }
        /* auto convert "this" from onclick to DOM object, will only convert it you pass "this" as a part of parameters */
        if (Array.isArray(fnparams)) {
            //fnparams = fnparams.map(string => string.trim());
            fnparams = fnparams.map(function (e) {
                if (typeof e == "string") {
                    return e.trim();
                } else {
                    return e;
                }
            });
            for (var i = 0; i < fnparams.length; i++) {
                if (fnparams[i] == "this") {
                    fnparams[i] = event.srcElement;
                }
            }
        } else if (typeof fnparams == "object") {
            Object.keys(fnparams).forEach(function (key) {
                if (fnparams[key] == "this") {
                    fnparams[key] = event.srcElement;
                }
            });
            fnparams = [fnparams]
        }
        // is object a function?
        let fnpass = fnparams;
        // groups array of arrays into a single object with arrays inside (otherwise function apply won't pass proplery all the arrays)
        // example usage: country dropdown on kyc to populate states
        // example of single object where it doesn't group: new wallet create
        if (fnparams.length > 1 && typeof fnparams[0] == 'object' && fnparams[0].constructor == Object ) { fnpass = [fnparams] }
        if (typeof fn === "function") fn.apply(null, fnpass);
    }
}

function executePost(options) {
    const send = options.send || "";
    const data = options.data || "";
    const ev = options.pass || "";
    const successful = options.success || "";
    var sendData = "";
    var apiPoint = "";

    returnevent = options.answer ? options.answer : "";
    tempEvent = "";

    if (typeof send == "object") {
        var a = send[0];
        for (var key in a) {
            if (key == 'action') {
                apiPoint = "/api/Site/" + a[key];
                tempEvent = a[key];
            } else {
                if (sendData != '')
                    sendData += "&" + key + "=" + a[key];
                else
                    sendData += key + "=" + a[key];
            }
        }
    } else {
        sendData = options.send
    }
    
    if (apiPoint != '') {
        sendData = apiPoint + "?" + sendData;
    } else if (window.location.search == "") {
        sendData = window.location.pathname + "?" + sendData;
    } else {
        sendData = window.location.href + "&" + sendData;
    }
    if (ev != "hideloading") {
        loading ? loading.classList.add("visible") : void 0;
    }
    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: sendData ,       //?action=getBitPayCode&key=" + encodeURIComponent(url),
            data: data,
            success: function (data) {
                // replace commas with !!~!! to avoid comma parameter split issue
                if (typeof data == "string") {
                    data = data.replace(/,/g, '!!~!!')
                }
                loading ? loading.classList.remove("visible") : void 0;
                if (typeof successful == "object") {
                    for (var i = 0; i < successful.length; i++) {
                        var a = successful[i];
                        for (var key in a) {
                            var b = a[key];
                            if (b != "") {
                                if (b.indexOf(",") > -1) {
                                    /* split by comma ONLY OUTSIDE parenthesis */
                                    b = b.split(/\,\s?(?![^\(]*\))/);
                                    b = b.map(string => string.trim());

                                    for (var i = 0; i < b.length; i++) {
                                        if (b[i] == "data") {
                                            b[i] = data;
                                        }
                                    }
                                }
                                else if (b == "data") {
                                    b = data;
                                }
                            }
                            execute({ dataF: key, dataP: b });
                        }
                    }
                } else {
                }
                if (returnevent == true) {
                    if (tempEvent != "") {
                        dispatchEvent(tempEvent, "", true);
                    }
                }
                delete tempEvent;
                delete returnevent;

            },
            error: function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            }
        });
    });
}

function executeStoreEl(element) {
    x(".ex__rememberbtn").forEach(elem => elem.classList.remove("ex__rememberbtn"));
    element.classList.add("ex__rememberbtn");
}

function requestAjaxSaveUrl() {
    /* global variable rajaxSaveURL carries action name for sitecontroller posts */
    let action = "";
    if (typeof rajaxSaveURL != "undefined") {
        action = rajaxSaveURL;
    }
    return action
}
function requestAjaxEditUrl() {
    /* global variable rajaxSaveURL carries action name for sitecontroller posts */
    let action = "";
    if (typeof rajaxEditURL != "undefined") {
        action = rajaxEditURL;
    }
    return action
}
function requestAjaxRemoveUrl() {
    /* global variable rajaxSaveURL carries action name for sitecontroller posts */
    let action = "";
    if (typeof rajaxRemoveURL != "undefined") {
        action = rajaxRemoveURL;
    }
    return action
}

async function gridEditRow(element, id, cloneFromId, size, chainFunctionCall, customTitle, redirectAfterSave) {
    loading ? loading.classList.add("visible") : void 0;
    var el = "";
    if (element) {
        el = element;
    }
    if (el == "ex__rememberbtn") {
        el = x0(".ex__rememberbtn");
    }
    var title = "";
    var content = "";
    var redirect = null;
    if (redirectAfterSave && redirectAfterSave != null) {
        redirect = redirectAfterSave.toString();
    }
    var popSize = 600;
    if (size != undefined && size != null) {
        popSize = size;
    }

    if (id && typeof id == "string" && id.startsWith("wire")) {
        // temporary - remove once moved to svelte
        let wyre = await postAjax("/api/Site/createWyreUser", {});
        await new Promise(resolve => setTimeout(resolve, 2000));
        if (wyre && wyre.status != 200) {
            loading ? loading.classList.remove("visible") : void 0;
            return;
        };
    }

    if (el != "") {
        if (!el.toString().endsWith("-1")) {
            if (id != null && id != -1 && id.toString().indexOf("-1") <= -1) {
                if (el.closest(".gridRow")) {
                    el.closest(".gridRow").classList.add("editing");
                } else if (el.closest(".tempTR")) {
                    el.closest(".tempTR").previousSibling.classList.add("editing");
                }
                let tbl = el.closest("table");
                if (tbl && tbl.classList.contains("d-none")) {
                    tbl.classList.remove("d-none");
                }
            } else {
                if (el.closest(".grid_regular")) {
                    let tbl = el.closest(".grid_regular").querySelector("table");
                    if (tbl) {
                        tbl.classList.add("editing");
                        if (tbl.classList.contains("d-none")) {
                            tbl.classList.remove("d-none");
                        }
                    }
                } else {
                    head.ready(["jquery"], function () {
                        let tbl = $(".grid_regular:visible").find("table");
                        tbl.addClass("editing");
                        if (tbl.hasClass("d-none")) {
                            tbl.removeClass("d-none");
                        }
                    });
                }
            }
        } else {
            head.ready(["jquery"], function () {
                let tbl = $(".grid_regular:visible").find("table");
                tbl.addClass("editing");
                if (tbl.hasClass("d-none")) {
                    tbl.removeClass("d-none");
                }
            });
        }
    }

    if (!customTitle) {
        title = "Edit";
        if (id == -1 || id.toString().indexOf("-1") > -1) {
            title = "Add";
        }
        const attrTitle = el.getAttribute("data-title") || "";
        if (attrTitle != "") {
            title = attrTitle;
        }
    } else {
        title = customTitle;
    }

    await postAjax("/api/Site/" + requestAjaxEditUrl(), { id: id, cloneFromId: cloneFromId }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        let d = data;
        var error = "";
        let bodyContent = "";
        
        if (typeof d == "string" && d.startsWith("{")) {
            d = JSON.parse(data);
            if (typeof d.errors != "undefined") {
                error = d.errors;
            }
            if (typeof d.content != "undefined") {
                bodyContent = d.content;
            }
        } else {
            bodyContent = data;
        }
        content = "<div class='editModuleBody'><h2 class='mSleek_title'>" + title + "</h2>" + bodyContent + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='execute(event)' data-f='gridEditSave' data-p='this," + id + ",null," + requestAjaxSaveUrl() + "," + chainFunctionCall + "," + redirect + "' class='btn btn-primary'>" + langdict.gl_Save + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel +"</a> </div>";
        overlayBox.setup({
            content: content,
            width: popSize,
            customclass: "editModule gridEdit widget-form",
            modal: true,
            hideX: true,
            mobileSleek: true,
            onOpen: function () {
                if (error != "") {
                    ajaxErrorMulti(error);
                }
                
                if (el != "" && !el.toString().endsWith("-1")) {
                    var load = el.getAttribute("data-load");
                    if (load != undefined && load != null) {
                        execute({ dataF: load });
                    }
                }
                qTipLoad();
                document.querySelector(".OverlayBox").click()
            },
            onClose: function () {
                if (document.querySelector(".gridRow.editing")) {
                    document.querySelector(".gridRow.editing").classList.remove("editing");
                }
                if (document.querySelector("table.editing")) {
                    document.querySelector("table.editing").classList.remove("editing");
                }
            }
        });
    }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        ajaxErrorMulti(data, true);
    });
}

function gridEditSave(x, id, formID, action, chainFunctionCall, redirectAfterSave) {
    var popupLoading = "<div class='loadingAnimation popup d-block'></div>";
    var popup = document.querySelector(".OverlayBoxWrapper");
    var passArgs = ["gridEditSave", x, id, formID, action, chainFunctionCall, redirectAfterSave]; // first is object is function name, parse it out for execute function name
    
    var isGrid = true;
    if ((formID != undefined && formID != "" && formID != null && formID != "null") || (action != undefined && action != "" && action != null && action != "null")) {
        isGrid = false;
    }
    if (requestAjaxEditUrl() != "") {
        isGrid = true;
    }


    var redirect = "";
    if (redirectAfterSave && redirectAfterSave != null && redirectAfterSave != "null") {
        redirect = redirectAfterSave.toString();
    }

    var isNew = false;
    if (id.toString().endsWith("-1")) {
        isNew = true;
    }

    if (!formID || formID == undefined || formID == "null" || formID == null) {
        formID = 'frmEdit';
    }
    if (!action || action == undefined || action == "null" || action == null)
        action = '';

    var frm = document.forms[formID];
    var pos = document.querySelector("table.editing tbody");

    if (frm) {
        frm.querySelectorAll(".form-control").forEach((el) => el.classList.remove("error"));
        
        if (validateForm(frm)) {
            head.ready(["jquery"], function () {
                $.ajax({
                    type: "POST",
                    url: "/api/Site/" + action +"?id=" + id,
                    data: serialize(document.forms[formID]),
                    beforeSend: function () {
                        if (popup) {
                            $(popup).append(popupLoading);
                        }
                    },
                    success: function (data) {
                        /* redirect back to a previous page also get rowid if present */
                        var rowID = "";
                        if (typeof data == "string" && data.match(/data-rowid="(\d+)/)) {
                            rowID = data.match(/data-rowid="(\d+)/)[1];
                        }
                        if (redirect != "") {
                            loading ? loading.classList.add("visible") : void 0;
                            window.location.replace(redirect + rowID);
                            return true;
                        }

                        /* reopen previous popup */
                        var popLoad = "";
                        if (popup) {
                            popLoad = popup.querySelector(".loadingAnimation");
                        }
                        var r = false;

                        if (chainFunctionCall != "undefined" && chainFunctionCall != null && chainFunctionCall != "null" && chainFunctionCall != "") {
                            //chainFunctionCall opens additional popup | scheduled deposits links add
                            execute({ dataF: chainFunctionCall });

                            //eval(chainFunctionCall.replace(/~/g, '"'));
                            if (popLoad != "") {
                                popLoad.remove();
                            }
                            r = true;
                        }

                        if (isNew) {
                            if ($(".missingDataMessage:visible").length > 0 && !r) {
                                window.location.reload();
                                return true;
                            }
                        }

                        if (data != null && data[0] != undefined && data[0].ID != undefined) {
                            popIt("message", "success", "400", data[0].Value, data[0].Value2);
                            return true;
                        }

                        if (action && action == "2fa") {
                            popIt("message", "success", 400, langdict.gl_2faRestarted);
                            return true;
                        }

                        /* accounts id */
                        if (id.toString().endsWith("-1")) {
                            id = "-1";
                        }
                    
                        if (isGrid && !r) {
                            if (id != null && id != "null" && id != -1 && id != "-1") {
                                var trOrig = document.querySelector(".gridRow.editing");
                                if (trOrig) {
                                    trOrig.innerHTML = hClean(data);
                                    flashRow(trOrig);
                                }
                            } else {
                                if (pos) {
                                    let ch = pos.innerHTML;
                                    pos.innerHTML = hClean(data + ch);
                                } else {
                                    window.location.reload();
                                }
                            }
                        }
                        if (!r) {
                            var runAfter = document.querySelector("[data-runafter]");
                            if (runAfter && runAfter.checked) {
                                eval(runAfter.getAttribute("data-runafter"));
                            }
                            if (popLoad != "") {
                                popLoad.remove();
                            }
                            if (popup) {
                                overlayBox.setsize();
                                overlayBoxClose();
                            }
                        }
                        qTipLoad();
                    },
                    error: function (data) {
                        if (popup && popup.querySelector(".loadingAnimation")) {
                            popup.querySelector(".loadingAnimation").remove();
                        }
                        //ajaxErrorMulti(data, true);
                        paErrorResponse(data, this, passArgs);
                        return false;
                        overlayBox.setsize();
                    }
                });
            });
        }
    }
}

function gridRowRemove(element, id, arg1, arg2, ttl) {
    mark = element;
    let dataName = "";
    if (element) {
        if (element.getAttribute("data-name") != null && element.getAttribute("data-name") != "") {
            dataName = "<span class='h6 bg-lightgrey p5 px-3 borderRadius t-6 dt AlignCenter fs100 mb-3 mt--2'>" + element.getAttribute("data-name") + "</span>";
        }
    }

    if (arg1 == undefined)
        var arg1 = '';
    if (arg2 == undefined)
        var arg2 = '';
    
    var title = langdict.gl_removeWalletTitle;
    if (id && id.toString().startsWith("app")) {
        title = langdict.gl_removeAppTitle;
    } else if (id && id.toString().startsWith("link")) {
        title = langdict.gl_removeBankTitle;
    }
    if (ttl != undefined && ttl != "" && ttl != null) {
        title = ttl;
    }

    let content = "<div class='editModuleBody'><h2 class='mSleek_title'>" + title + "</h2> " + dataName + " <span class='h6 db'>" + langdict.gl_removeAccount + "</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='gridRowRemoveCall(\"" + id + "\", \"" + arg1 + "\", \"" + arg2 + "\")' class='btn btn-danger danger'>" + langdict.gl_Remove + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel +"</a> </div>";
    overlayBox.setup({
        content: content,
        width: 500,
        customclass: "widget-form text-center",
        modal: false,
        hideX: true,
        mobileSleek: true
    });
}

function gridRowRemoveCall(id, arg1, arg2) {
    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: "/api/Site/" + requestAjaxRemoveUrl() + "?id=" + id,
            data: { arg1: arg1, arg2: arg2 },
            success: function (data) {
                var tbl = mark.closest("table");
                mark.closest("tr.gridRow").remove();
                if (tbl && tbl.querySelectorAll("tr.gridRow").length <= 0) {
                    tbl.style.display = "none";
                }
                overlayBoxClose();
            },
            error: function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            }
        });
    });
}

function removePayee(context, id) {
    mark = $(context).closest('.payeeBox').parent();
    var content = "<div class='editModuleBody'><h2 class='mSleek_title'>" + langdict.gl_payeeRemoval +"</h2><span class='h6 mt-3 db'>" + langdict.gl_proceedQuestion + "</span></div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='removePayeeCall(\"" + id + "\")' class='btn btn-danger danger'>" + langdict.gl_Remove + "</a> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
    overlayBox.setup({
        content: content,
        width: 500,
        customclass: "editModule text-center widget-form",
        title: langdict.gl_payeeRemoval,
        modal: false,
        mobileSleek: true,
        hideX: true
    });
    //$("body, html").removeClass("hideScrollBar contextOpen");
    $("body, html").removeClass("contextOpen");
}

function removePayeeCall(id) {
    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: "/api/Site/profilesRemove?id=" + id,
            success: function () {
                if(mark.prev().is('.payeeGroupL') && (mark.next().is('.payeeGroupL') || mark.next().length === 0)) {
                    mark.prev().remove();
                }
                mark.remove();
                overlayBoxClose();
            },
            error: function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            }
        });
    });
}


function flashRow(x) {
    x.classList.add("flash");
    setTimeout(function () { x.classList.remove("flash"); }, 2000);
}


function profilesEditXtra(x) {

    var cboType = document.getElementById("cboType");
    var txtWallet = document.getElementById("txtWallet");
    var cboCoin = document.getElementById("cboCoin");
    let el_cboCoinCM = x0(".gsContextMenu[data-update='cboCoin']");
    let el_cboNetworkCM = x0(".gsContextMenu[data-update='cboNetwork']");
    let cboAnonymous = document.getElementById("cboAnonymous");
    let exDelay = document.getElementById("txtExchangeDelay");
    let exSplit = document.getElementById("txtExchangeSplit");
    let cboLimitType = x0("#cboLimitType");
    let clicked = x || "";

    if (cboLimitType) {
        if (cboLimitType.value == "0") {
            let txtLimit = x0("#txtLimit");
            txtLimit.value = "";
            txtLimit.setAttribute("readonly", "readonly");
        } else {
            txtLimit.removeAttribute("readonly");
        }
    }

    if (el_cboCoinCM && cboCoin.value != "" && x == "") {
        el_cboCoinCM.classList.add("disabled");
        if (el_cboNetworkCM) {
            el_cboNetworkCM.classList.add("disabled");
            x0("#cboNetwork").setAttribute("readonly", "readonly");
        }
    }

    if (cboType) {
        if (cboType.nodeName == "SELECT") {
            // payee type is select, withdrawal to bank is input hidden
            var selType = cboType.options[cboType.selectedIndex].value;
            let cboDynamicWallet = x0("#cboDynamicWallet");

            if (selType == "1") {
                if (typeof clicked == "object" && clicked.id == "cboType") {
                    if (cboDynamicWallet) {
                        if (cboDynamicWallet.value == "1") {
                            txtWallet.setAttribute("placeholder", "< " + langdict.gl_pWalletDynamic +" >");
                            txtWallet.setAttribute("readonly", "readonly");
                        } else {
                            txtWallet.setAttribute("placeholder", langdict.gl_pWalletAddress);
                            txtWallet.removeAttribute("readonly");
                            txtWallet.value = "";
                        }
                    }
                } else {
                    if (txtWallet.value != "") {
                        txtWallet.setAttribute("readonly", "readonly");
                    }
                }
            }
            else if (selType == "5") {
                txtWallet.setAttribute("placeholder", "< " + langdict.gl_notapplicable +" >");
                txtWallet.setAttribute("readonly", "readonly");
            } else if (selType == "4") {
                /* Bitpay */
                txtWallet.setAttribute("readonly", "readonly");
                if (typeof x != "undefined") {
                    // means call was on click not load and should clear a field
                    txtWallet.setAttribute("placeholder", "< " + langdict.gl_pWalletBitpay +" >");
                }
            } else {
                txtWallet.removeAttribute("readonly");
            }
        }
    }

    if (cboAnonymous && exDelay && exSplit) {
        let aType = cboAnonymous.options[cboAnonymous.selectedIndex].value;
        if (aType > 0) {
            exDelay.removeAttribute("disabled");
            exSplit.removeAttribute("disabled");
        } else {
            exDelay.setAttribute("disabled", "disabled");
            exSplit.setAttribute("disabled", "disabled");
            exDelay.value = "0";
            exSplit.value = "0";
        }
    }

    overlayBox.setsize();
}

function depositsTo(x) {
    var cboTo = document.getElementById("cboTo");
    var txtWallet = document.getElementById("txtWallet");
    var radioChoice = document.querySelector(".depo_to_choice:checked").value;
    if (radioChoice == "sendwyre") {
        cboTo.setAttribute("disabled", "disabled");
        cboTo.style.display = "";
        txtWallet.style.display = "none";
        txtWallet.setAttribute("disabled", "disabled");
    } else if (radioChoice == "wallet") {
        cboTo.setAttribute("disabled", "disabled");
        cboTo.style.display = "none";
        txtWallet.style.display = "";
        txtWallet.removeAttribute("disabled");
    } else if (radioChoice == "bank") {
        cboTo.removeAttribute("disabled");
        cboTo.style.display = "";
        txtWallet.style.display = "none";
        txtWallet.setAttribute("disabled", "disabled");

        /* reload bank select dropdown */
        var dynamicLoad = document.querySelector(".dynamicLoad");
        var dyLoader = document.querySelector(".dynamicContentLoader");
        if (dynamicLoad && dyLoader) { dynamicLoad.style.display = "none"; dyLoader.style.display = "table"; }
        var id = document.getElementById("cboSendWyre").options[document.getElementById("cboSendWyre").selectedIndex].value;
        getProfileBankAccounts(id, 'cboTo', function () {
            if (dynamicLoad && dyLoader) { dynamicLoad.style.display = "block"; dyLoader.style.display = "none"; }
        });
    }
}

function gridToggleRow(x) {
    if (isMobile || isTablet) {
        head.ready(["jquery"], function () {
            let row = $(x);
            let tbl = row.closest("table");
            if (row.hasClass("gridRowToggled")) {
                row.removeClass("gridRowToggled");
                tbl.removeClass("tbl_row_focused");
                $("tr.tempTR").remove();
            } else {
                var mTable = row.closest("table");
                let thCount = mTable.find("thead th:visible").length || 99;
                mTable.find("tr").removeClass("gridRowToggled");
                $("tr.tempTR").remove();
                row.addClass("gridRowToggled");
                tbl.addClass("tbl_row_focused");
                let con = "<table class='grid_extraFieldsWrap'>";
                let hid = row.parents("table").find("th");
                let act = row.find("td.action");
                hid.each(function (index) {
                    let a = $(this);
                    if (a.is(":hidden")) {
                        con += "<tr class='grid_extra_line'>";
                        con += "<td><b>" + a.html() +": </b></td>";
                        con += "<td><span>" + row.find("td").eq(index).html() + "</span></td>";
                        con += "</tr>";
                    }
                });
                con += "</table>";

                row.after("<tr class='tempTR'> <td colspan='" + thCount +"'>" + con +"</td> </tr>");
            }
        });
    }
}

function overlayBoxInnerPopup(text, title, hideClose, minHeight, hideOriginal, style) {
    /* run before / clear */
    $(".qtip").hide();

    var o = $(".OverlayBox");
    let isOB = true;
    if (o.length <= 0 || $(".s2fa_box").is(":visible")) {
        isOB = false;
        o = $(".s2fa_box");
    }
    let cTopP = ""
    if (isOB) {
        cTopP = $(".OverlayBoxWrapper").position().top;
    } else {
        cTopP = o.position().top;
    }

    var boxC = o.find(".innerPopup").length;
    var box = "";
    var noTitle = "noTitle";
    var hideO = false
    if (hideOriginal && hideOriginal == true) {
        hideO = true
    }

    if (hideO) {
        o.contents().wrapAll("<div class='tempHide d-none'></div>");
        if (isOB) {
            overlayBox.resize();
            overlayBox.setsize();
        } else {
            show2faPopup.resize();
            show2faPopup.setsize();
        }
    }

    if (minHeight != undefined && minHeight != "" && minHeight > 0) {
        o.addClass("animHeight");
        setTimeout(function () {
            if (isOB) {
                o.css({ "minHeight": minHeight + "px" });
                $(".OverlayBoxWrapper").css({"transition": "top 0.2s ease", "top": cTopP});
            } else {
                o.css({ "minHeight": minHeight + "px", "top": cTopP });
            }
        }, 1);
    }

    setTimeout(function () {
        if (isOB) {
            overlayBox.setsize();
        } else {
            show2faPopup.setsize();
        }
    }, 200);

    let animStyle = "innerPopup animated animated-medium slideInLeft";
    if (style == "bottom") {
        animStyle = "innerPopup ip-bottom ha minH_40 animated animated-medium slideInUp";
    }

    if (boxC <= 0) {
        o.prepend("<div class='" + animStyle +"'></div>");
    }
    if (isOB) {
        o.closest(".OverlayBoxWrapper").addClass("inrPop");
    } else {
        o.addClass("inrPop");
    }

    if (hideO) {
        if (isOB) {
            o.closest(".OverlayBoxWrapper").addClass("hideOrig");
        } else {
            o.addClass("hideOrig");
        }
    }
    box = o.find(".innerPopup");
    box.html("");
    if (title != undefined && title != null && title != "") {
        box.append("<div class='inr_pop_title'>" + title + "</div>");
        noTitle = "";
    }

    box.append("<div id='innerPopupErrorBox' class='innerPopupErrorBox'></div>");

    if (hideClose == undefined || hideClose == false) {
        let closeBtn = "<a href='javascript:void(0)' class='gc-info-close b-primary h-primary " + noTitle + "' onclick='overlayBoxInnerPopupClose()'><svg class='icon-angle-down r90'><use xlink:href='/ui/src/content/icons/icons.svg#icon-angle-down'></use></svg> " + langdict.gl_Close + "</a>";
        if (style == "bottom") {
            closeBtn = "<a href='javascript:void(0)' class='gc-info-close " + noTitle + "' onclick='overlayBoxInnerPopupClose()'><img class='db img-18' src='/ui/src/content/icons/close.svg' /></a>";
        }
        box.prepend(closeBtn);
    }
    if (text != "" && text.indexOf("%3Cp%3") > - 1) {
        text = unescape(text);
    }
    box.append("<div class='inr_pop_content'>" + text + "</div>");
    setTimeout(function () {
        box.addClass("d-flex");
    }, 10);
}

function overlayBoxInnerPopupClose() {

    var o = $(".OverlayBox");
    let isOB = true;
    if (o.length <= 0 || $(".s2fa_box").is(":visible")) {
        isOB = false;
        o = $(".s2fa_box");
    }

    if ($(".tempHide").length > 0) {
        $(".tempHide").contents().unwrap();
        if (isOB) {
            overlayBox.resize();
            overlayBox.setsize();
        } else {
            show2faPopup.resize();
            show2faPopup.setsize();
        }
    }

    var cardInstBox = $(".innerPopup");
    if (cardInstBox.hasClass("ip-bottom")) {
        cardInstBox.removeClass("slideInUp");
        cardInstBox.addClass("slideOutDown");
    } else {
        cardInstBox.removeClass("slideInLeft");
        cardInstBox.addClass("slideOutLeft");
    }
    o.css({ "minHeight": "" });


    setTimeout(function () {
        o.removeClass("animHeight");
        if (isOB) {
            overlayBox.setsize();
        } else {
            show2faPopup.setsize();
        }
    }, 250);

    setTimeout(function () {
        if (cardInstBox.hasClass("ip-bottom")) {
            cardInstBox.removeClass("slideOutDown");
            cardInstBox.addClass("slideInUp");
        } else {
            cardInstBox.removeClass("slideOutLeft");
            cardInstBox.addClass("slideInLeft");
        }
        cardInstBox.removeClass("d-flex");
        cardInstBox.remove();
        if (isOB) {
            $(".OverlayBoxWrapper").removeClass("inrPop hideOrig");
        } else {
            $(".s2fa_box").removeClass("inrPop hideOrig");
        }
    }, 500);
}

function ajaxErrorMulti(data, scroll) {
    var errorData = data;
    var overlaybox = document.querySelector(".OverlayBox");
    var innerPopup = document.querySelector(".innerPopup");
    var s2fapop = document.querySelector(".s2fa_box");
    var isPopup = false;
    var appPop = document.querySelector(".app_pop_wrap");

    var isOverlaybox = overlaybox && overlaybox.offsetWidth > 0 && overlaybox.offsetHeight > 0;
    var is2fapop = s2fapop && s2fapop.offsetWidth > 0 && s2fapop.offsetHeight > 0
    var isAppPop = appPop && appPop.offsetWidth > 0 && appPop.offsetHeight > 0

    if (isOverlaybox || is2fapop) {
        isPopup = true;
        let popType = 0;
        if (isOverlaybox) {
            var prevErFields = overlaybox.querySelectorAll(".error");
            var errorBox = overlaybox.querySelector("#popupProfileEditError");
            popType = 1;
        } else {
            var prevErFields = s2fapop.querySelectorAll(".error");
            var errorBox = s2fapop.querySelector("#popupProfileEditError");
            popType = 2;
        }
        
        if (innerPopup && innerPopup.offsetWidth > 0 && innerPopup.offsetHeight > 0) {
            var errorBox = document.getElementById("innerPopupErrorBox");
            var prevErFields = overlaybox.querySelectorAll(".error");
            popType = 3;
        }

        if (!errorBox) {
            let eb = "<div id='popupProfileEditError' class='popupError' style='display:none'></div>";
            switch (popType) {
                case 1:
                    let form = x0(".OverlayBox");
                    let oedit = x0(".OverlayBox .editModuleBody");
                    if (isAppPop) {
                        /* if app pop always append errorbox inside app_pop_wrap */
                        let appPopWrap = x0(".app_pop_wrap");
                        appPopWrap.insertAdjacentHTML('afterbegin', eb);
                        errorBox = appPop.querySelector("#popupProfileEditError");
                    } else {
                        if (form.length > 0) {
                            form.insertAdjacentHTML('afterbegin', eb);
                            errorBox = overlaybox.querySelector("#popupProfileEditError");
                        } else if (oedit.length > 0) {
                            oedit.prepend(eb);
                            oedit.insertAdjacentHTML('afterbegin', eb);
                            errorBox = overlaybox.querySelector("#popupProfileEditError");
                        } else {
                            form.insertAdjacentHTML('afterbegin', eb);
                            errorBox = overlaybox.querySelector("#popupProfileEditError");
                        }
                    }
                    break;
                case 2:
                    x0(".s2fa_content").insertAdjacentHTML('beforebegin', eb);
                    errorBox = s2fapop.querySelector("#popupProfileEditError");
                    break;
                case 3:
                    x0(".inr_pop_content").insertAdjacentHTML('beforebegin', '<div id="innerPopupErrorBox" class="innerPopupErrorBox"></div>');
                    errorBox = document.getElementById("innerPopupErrorBox");
                    break;
            }
        }
    } else {
        var errorBox = document.querySelectorAll(".divError");
        if (errorBox && errorBox.length == 2) {
            errorBox = errorBox[1];
        }
        var prevErFields = document.querySelectorAll(".error");
    }
    //prevErFields.forEach((el) => {
    //    el.classList.remove("error");
    //});

    if (errorBox) {
        if (errorBox.length > 0) {
            errorBox = errorBox[0];
        }
        var text = "";
        if (errorData.toString().indexOf("[") > -1 && errorData.length > 0 && errorData[0].ID != undefined) {
            if (prevErFields.length > 0) {
                prevErFields.forEach((el) => {
                    el.classList.remove("error");
                });
            }
            for (let i = 0; i < errorData.length; i++) {
                text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                var eID = errorData[i].ID;
                if (eID != null && eID != "critical") {
                    if (document.getElementsByName(eID)[0]) {
                        document.getElementsByName(eID)[0].classList.add("error");
                    }
                }
            }
        } else {
            if (errorData.responseText != undefined && errorData.responseText.toString().startsWith("[") && errorData.responseJSON.Message == undefined) {
                errorData = data.responseJSON;
                if (prevErFields.length > 0) {
                    prevErFields.forEach((el) => {
                        el.classList.remove("error");
                    });
                }
                for (let i = 0; i < errorData.length; i++) {
                    text += "<span class='errorBoxLine'>" + errorData[i].Value + "</span>";
                    var eID = errorData[i].ID;
                    if (eID != null && eID != "critical") {
                        if (document.getElementsByName(eID)[0]) {
                            document.getElementsByName(eID)[0].classList.add("error");
                        }
                    }
                }
            } else if (errorData.responseText != undefined && errorData.responseJSON.Message != undefined) {
                text += "<span class='errorBoxLine'>" + errorData.responseJSON.Message + "</span>";
            } else if (errorData.responseText != undefined && errorData.responseJSON != undefined) {
                text += "<span class='errorBoxLine'>" + errorData.responseJSON + "</span>";
            } else if (typeof errorData == "string" && errorData.startsWith('{"Message"')) {
                let d = JSON.parse(errorData);
                text += "<span class='errorBoxLine'>" + d.Message + "</span>";
            } else if (errorData.responseText != undefined && errorData.responseText.toString().startsWith("[")) {
                text = errorData.responseText.toString();
            } else {
                text = errorData.toString();
            } 
        }
        errorBox.innerHTML = hClean("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + text + "<button type='button' class='btn-close' data-dismiss='alert' aria-label='Close'></button></div>");
        if (isPopup) {
            errorBox.style.display = 'block';
            if (isOverlaybox) {
                overlayBox.setsize();
                if (typeof jQuery != "undefined") {
                    $('.popupError .alert').on('closed.bs.alert', function () {
                        overlayBox.setsize();
                    });
                }
            }
            if (is2fapop) {
                show2faPopup.setsize();
                if (typeof jQuery != "undefined") {
                    $('.popupError .alert').on('closed.bs.alert', function () {
                        show2faPopup.setsize();
                    });
                }
            }
        }
        if (scroll && !isPopup) {
            setTimeout(function () {
                errorBox.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }, 100);
        }
    }
}

function ajaxErrorHide() {
    head.ready(["jquery"], function () {
        $(".alert:visible").hide();
    });
}

function transferInvoiceAddLine(x) {
    var parent = x.closest(".tra_invoice");
    head.ready(["jquery"], function () {
        let btn = $(x);
        var fields = btn.parent().find(".tra_invoice_fields");
        let line = fields.first();
        var count = fields.length;
        line.clone().addClass("new").insertBefore(btn);
        var lineNew = btn.parent().find(".tra_invoice_fields.new");

        lineNew.find(".tra_invoice_item input").val("").attr("id", lineNew.find(".tra_invoice_item input").attr("id").split(".")[0] + "." + (count + 1)).attr("name", lineNew.find(".tra_invoice_item input").attr("id"));
        lineNew.find(".tra_invoice_price input").val("").attr("id", lineNew.find(".tra_invoice_price input").attr("id").split(".")[0] + "." + (count + 1)).attr("name", lineNew.find(".tra_invoice_price input").attr("id"));
        lineNew.find(".tra_invoice_qty input").val("").attr("id", lineNew.find(".tra_invoice_qty input").attr("id").split(".")[0] + "." + (count + 1)).attr("name", lineNew.find(".tra_invoice_qty input").attr("id"));
        lineNew.find(".tra_invoice_desc").val("").attr("id", lineNew.find(".tra_invoice_desc").attr("id").split(".")[0] + "." + (count + 1)).attr("name", lineNew.find(".tra_invoice_desc").attr("id"));
        lineNew.find(".tra_invoice_fields_right span").html("--");
        lineNew.append("<a href='javascript:void(0)' class='tra_invoiceRemoveItem' onclick='invoiceRemoveItem(this)'>Remove</a>");
        lineNew.removeClass("new");
    });
    hRowCount(parent);
    if (x0(".OverlayBoxWrapper")) {
        overlayBox.setsize();
    }
}

function hRowCount(x) {
    var hrow = x.querySelector(".hrows");
    var fields = x.querySelectorAll(".tra_invoice_fields").length;
    hrow.value = fields;
}

function getQBLookup(x) {
    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: "/api/Site/recipientsGetQBlookup",
            data: { type: x.value },
            success: function (data) {
                var d = JSON.parse(data);
                var v = document.getElementById("cboVendor");
                var c = document.getElementById("cboCategory");
                var count = 0;
                //v.options.length = 0;
                //c.options.length = 0;

                d.forEach((a) => {
                    count += 1;
                    if (a == null) {
                        if (count == 1) {
                            v.innerHTML = "";
                        } else if (count == 2) {
                            c.innerHTML = "";
                        }
                    } else {
                        a.forEach((i) => {
                            var opt = document.createElement('option');
                            opt.value = i.ID;
                            opt.innerHTML = hClean(i.Value);
                            if (count == 1) {
                                v.appendChild(opt);
                            } else if (count == 2) {
                                c.appendChild(opt);
                            }
                        });
                    }
                });
            },
            error: function (data) {

            }
        });
    });
}

function bridgeNewWallet() {
    localStorage.removeItem("switchTabsClick");
    localStorage.setItem("newWallet", "1");
    redirectStorage('/Accounts', 'search', '4');
}

function bridgeNewAccount() {
    localStorage.removeItem("switchTabsClick");
    localStorage.setItem("newAccount", "1");
    redirectStorage('/Accounts', 'search', '1');
}

function quickDeposit(account) {
    loading ? loading.classList.add("visible") : void 0;
    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: "/api/Site/depositsRenderhtml?wallet=" + account,
            data: "",
            success: function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                var content = "<div class='editModuleBody widget text-center'>" +
                    "<div id='popupProfileEditError' class='popupError' style='display:none'></div>" +
                    "<h2>Onetime Deposit</h2>" + 
                    data + 
                    "</div><div class='editModuleFooter widget'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-primary'>Close</a> </div>";

                overlayBox.setup({
                    content: content,
                    width: 480,
                    customclass: "quickDeposit",
                    title: "",
                    modal: true,
                    hideX: true,
                    mobileSleek: true,
                    onOpen: function () {
                        
                    }
                });
            },
            error: function (data) {
                console.log(data)
                if (data.responseText == "Session Expired" || data.responseText == '{"Message":"Session Expired"}') {
                    if (isMobile) {
                        window.location.href = "/?logoff=1";
                    } else {
                        window.location.href = "/Login?timeout=1";
                    }
                }
            }
        });
    });
}

/* TOGGLE ACTIVE TOGGLEACTIVE CLASS */
function toggleActive(el, parnt, closeonblur, run, slidetoview) {
    head.ready(["jquery"], function () {
        var element = $(el);
        var elVani = el;
        var parent = parnt;
        var showArrow = false;
        var closeOnBlur = closeonblur;
        var runFunction = run;
        let group = false;
        let slideIntoView = false;
        let groupEl = "";
        if (elVani.getAttribute("data-group") && elVani.getAttribute("data-group") != "") {
            group = true;
            groupEl = document.querySelectorAll("[data-group='" + elVani.getAttribute("data-group") + "']");
        }
        if (slidetoview != undefined && slidetoview == true) {
            slideIntoView = true;
        }

        if (elVani && elVani.getAttribute("data-ta-arrow") != null) {
            showArrow = true;
        }

        if (parent != null && parent != "") {
            if (parent.startsWith("-")) {
                if (parent == "-1") {
                    element = element.parent();
                } else if (parent == "-2") {
                    element = element.parent().parent();
                } else if (parent == "-3") {
                    element = element.parent().parent().parent();
                } else if (parent == "-4") {
                    element = element.parent().parent().parent().parent();
                } else if (parent == "-5") {
                    element = element.parent().parent().parent().parent().parent();
                } else if (parent == "-6") {
                    element = element.parent().parent().parent().parent().parent().parent();
                } else {
                    element = element;
                }
            } else {
                /* where trigger button is not a part of the same wrapper, parent lookup not possible */
                element = $("#" + parent);
                if (!element) {
                    element = $("." + parent);
                }
                $(el).addClass("active");
            }
        }
        if (group) {
            groupEl.forEach(function (gel) {
                if (parent != null && parent != "") {
                    if (parent.startsWith("-")) {
                        if (parent == "-1") {
                            $(gel).parent().removeClass("active");
                        } else if (parent == "-2") {
                            $(gel).parent().parent().removeClass("active");
                        } else if (parent == "-3") {
                            $(gel).parent().parent().removeClass("active");
                        } else if (parent == "-4") {
                            $(gel).parent().parent().parent().removeClass("active");
                        } else if (parent == "-5") {
                            $(gel).parent().parent().parent().parent().removeClass("active");
                        } else if (parent == "-6") {
                            $(gel).parent().parent().parent().parent().parent().removeClass("active");
                        }
                    } else {
                        element.removeClass("active");
                        $(el).removeClass("active");
                    }
                } else {
                    gel.classList.remove("active");
                    if (showArrow) {
                        $(el).removeClass("active");
                    }
                }
            });
            element.addClass("active");
            if (showArrow) {
                $(el).addClass("active");
            }
        } else {
            if (parent != null && parent != "") {
                if (parent.startsWith("-")) {
                    if (element.hasClass("active")) {
                        element.removeClass("active");
                        if (showArrow) {
                            $(el).removeClass("active");
                        }
                    } else {
                        element.addClass("active");
                        if (showArrow) {
                            $(el).addClass("active");
                        }
                    }
                } else {
                    if (element.hasClass("active")) {
                        element.removeClass("active");
                        $(el).removeClass("active");
                    } else {
                        element.addClass("active");
                        $(el).add("active");
                    }
                }
            } else {
                if (element.hasClass("active")) {
                    element.removeClass("active");
                    if (showArrow) {
                        $(el).removeClass("active");
                    }
                } else {
                    element.addClass("active");
                    if (showArrow) {
                        $(el).addClass("active");
                    }
                }
            }
        }

        if (slideIntoView) {
            $('html, body').animate({
                scrollTop: element.offset().top
            }, 100);
            //element[0].scrollIntoView({ behavior: "smooth", block: "start", inline: "nearest" });
        } 

        if (closeOnBlur) {
            setTimeout(function () {
                $("body").unbind("click.toggleActiveFunction").bind("click.toggleActiveFunction", function (e) {
                    var target = $(e.target);
                    if (target != element && target.closest(element).length <= 0) {
                        if (parent != null && parent != "") {
                            if (parent.startsWith("-")) {
                                element.removeClass("active");
                                if (showArrow) {
                                    $(el).removeClass("active");
                                }
                            } else {
                                element.removeClass("active");
                                $(el).removeClass("active");
                            }
                        } else {
                            element.removeClass("active");
                            if (showArrow) {
                                $(el).removeClass("active");
                            }
                        }
                        $("body").unbind("click.toggleActiveFunction");
                        //$("body").unbind("resize.contextmenu");
                    }
                });
            }, 0);
        }
    });

}


/* CONTEXT MENU */
var acTmr;
var gsCTmr;
var cMoutTmr;
var hoverContextTmr;
function gsContextMenu(element, event, option) {
    // prevents page refresh on input enter key in some cases, will unbind after context menu is closed
    $(document).bind("keydown.gscontext", "form", function (event) {
        return event.key != "Enter";
    });
    clearTimeout(gsCTmr);
    gsCTmr = setTimeout(function () {
        head.ready(["jquery"], function () {  
        var t = $(event.target);
        var cb = $(element);
        if (cb.hasClass("c_c_ac_tmp")) { return false; } // prevents context reopen on closing second click / class removes after 70ms so component can be reopen
        var context = cb.find(".gs_cmw");
        var isDropDown = false;
        var runUpdate = false;
        var isHover = false;    
        var isSearch = false;
        let navigating = false;
        let enter = false;
        let allowClick = true;
        var isPopup = false;
        const cusCount = cb.attr('data-customers-count') ? parseInt(cb.attr('data-customers-count'), 10) : 0;

        var opt = [];
        if (option != null && option != "") {
            if (option.indexOf(",") <= 0) {
                opt = opt.push(option);
            } else {
                opt = option.split(",");
            }
        } 

        if (cb.closest(".OverlayBox").length > 0) {
            isPopup = true;
        } else if (cb.closest(".s2fa_box").length > 0) {
            isPopup = true;
        }

        if (event != null && (event.code == "ArrowLeft" || event.code == "ArrowRight")) { return false; }
            if (event != null && event.code == "Enter") {
            enter = true;
            let focusedItem = $(".gs_cm_item.focus");
            if (focusedItem.length > 0) {
                focusedItem.click();
                return false;
            }
        }
        if (event != null && (event.code == "ArrowDown" || event.code == "ArrowUp")) {
            event.preventDefault();
            navigating = true;
            var navDirection = event.code;
        }

        if (t.hasClass("gs_cmw") || t.hasClass("gs_cm_ni") || t.closest(".gs_cm_ni").length > 0 || t.hasClass("gs_cm_title") || t.closest(".gs_cm_title").length > 0 || t.closest(".gs_cmw").length > 0) {
            return false;
        }

        if (typeof cb.attr("data-dropdown") != "undefined") {
            isDropDown = true;
        }

        if (typeof cb.attr("data-update") != "undefined") {
            runUpdate = true;
        }

        /* closes search autocomplete popup, because it interferes with hover menu */
        $(".ac_wrap_tmp .gs_cmw, .gs_sub_cmw").remove();
        $(".ac_wrap_tmp").contents().unwrap();
        $("body").unbind("click.toggleActiveFunction");

        if (typeof cb.attr("data-hover") != "undefined") {
            isHover = true;
            cb.wrap("<div class='ac_wrap_tmp contextHover'></div>");
            $(".ac_wrap_tmp").append("<div class='gs_cmw'><div id='ac_popBox' class='ac_popupInr'>" + (cusCount > 1 ? "<div class='inlineLoader-small'></div>": "") + "</div></div>");
            context = $(".ac_wrap_tmp").find(".gs_cmw");
            if (cusCount > 1) {
                head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
                    var Scrollbar = window.Scrollbar;
                    if (context.length > 0) {
                        context.addClass("wScroll");
                        contextScrollbar = Scrollbar.init(context[0]);
                    }
                });    
            }    
        }
        
        if (typeof cb.attr("data-search") != "undefined") {
            isSearch = true;
            let cbwrp = cb.closest(".ac_wrap_tmp");
            if (cbwrp.length <= 0 && cb.val() != "" && !navigating) {
                cb.wrap("<div class='ac_wrap_tmp'></div>");
                cb.focus();
                $(".ac_wrap_tmp").append("<div class='gs_cmw' data-type='search'><div id='ac_popBox' class='ac_popupInr'><div class='inlineLoader-small'></div></div></div>");
                context = $(".ac_wrap_tmp").find(".gs_cmw");
                head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
                    var Scrollbar = window.Scrollbar;
                    if (context.length > 0) {
                        context.addClass("wScroll");
                        contextScrollbar = Scrollbar.init(context[0]);
                    }
                });
            } else if (cbwrp.length > 0 && cbwrp.find(".inlineLoader-small").length <= 0 && !navigating) {
                $(".ac_popupInr").html("<div class='inlineLoader-small'></div>");
            }
        }

        //reset
        context.removeClass("left top bottom right");
        context.css({"top": ""});

        if (cb.hasClass("active") && !isSearch) {
            cb.removeClass("active");
            cb.blur();
            if (isMobile) {
                $("#gs_mob_close").remove();
                $('.mBar').show();
            }
            jQuery.event.trigger('gsContextMenuClose');
            let bodyhtml = $("body, html");

            //if (bodyhtml.hasClass("hideScrollBar")) {
            //    bodyhtml.removeClass("hideScrollBar");
            //}
            bodyhtml.removeClass("contextOpen");

            $("body").unbind("click.toggleActiveFunction");
            //$("body").unbind("resize.contextmenu");
            $(document).unbind("keydown.gscontext");
        } else {
            if (!isSearch) {
                $(".gsContextMenu.active").removeClass("active");
                $("body").unbind("click.toggleActiveFunction");
                //$("body").unbind("resize.contextmenu");
                $(document).unbind("keydown.gscontext");
                // context.append("<div id='gs_mob_close'></div>");
                if (isMobile && cb.is('.funds_show')) {
                    $('.editModuleFooter').hide();
                }
                const isMobilePopup = isMobile && cb.closest(".s2fa_box").length > 0;
                let popupMenu = cb.find(".gs_cmw")[0];
                if (isMobilePopup) {
                    popupMenu.classList.remove("m-slideInUp");
                }

                cb.addClass("active");

                /* fix mobile context menu because of transform change on screen swipes */
                //if (isMobile && !isPopup && opt.includes("in-fixed") == false) {
                //    if (window.innerWidth < 768) {
                //        context[0].style.cssText = `left: ${x0('.Settings_content') ? '200' : '100'}vw !important;`;
                //    }
                //} else if (isMobilePopup) {
                //    const { height, top, left } = popupMenu.getBoundingClientRect();
                //    const bottomMenuPosition = height + top - window.innerHeight;
                //    const bottomStyle = bottomMenuPosition != 0 ? `bottom: ${bottomMenuPosition}px !important; ` : '';
                //    const leftStyle = left > 0 ? `left: -${ left + 1 }px !important; `: '';
                //    popupMenu.style.cssText += `${bottomStyle}${leftStyle}`;    

                //}
                
                if (opt.includes("mbar-keep") == false && isMobile) {
                    $('.mBar').hide();
                }
            }
            if (!isMobile && !isDropDown && !isSearch && !isHover) {
                setTimeout(function () {
                    if (context.offset().left < 0 || context.offset().left <= 150) {
                        context.addClass("right");
                    }
                    //let headerH = document.querySelector(".main_hdr").clientHeight;
                    function setMenuTopPosition(topPos) {
                        context.css({ "top": topPos + "px" });
                        
                        //if (context.offset().top < headerH) {
                        //    context.css({ "top": (topPos - context.offset().top) + headerH + "px" });
                        //}                      
                    }

                    const openPos = context.attr("data-open-pos") || "";

                    if (openPos.includes("top-right")) {
                        const menuParentRight = context.closest('.gsContextMenu').offset().left + context.closest('.gsContextMenu').innerWidth();
                        let menuRightPosition = menuParentRight - context.innerWidth() < 0 ?
                                                menuParentRight - context.innerWidth() : 0;

                        setMenuTopPosition("-" + context.outerHeight());
                        context.css({ "right": menuRightPosition });
                    } else if (openPos.includes("top-left")) {
                        const menuParentLeft = context.closest('.gsContextMenu').offset().left;
                        let menuLeftPosition = menuParentLeft + context.innerWidth() > document.body.offsetWidth ?
                                                document.body.offsetWidth - (menuParentLeft + context.innerWidth()) : 0;
                        setMenuTopPosition("-" + context.outerHeight());
                        context.css({ "left": menuLeftPosition + 'px' });
                        
                    } else if ((window.innerHeight + window.scrollY) < context.offset().top + context.outerHeight()) {
                        let topPosition = (window.innerHeight + window.scrollY) - (context.offset().top + context.outerHeight());
                        setMenuTopPosition(topPosition);
                    }
                }, 0);
            } else {
                if (isSearch) {
                    let url = cb.attr("data-url") || "";
                    let fetch = cb.attr("data-fetch") || "";
                    let time = 500;
                    if (cb.val() == "") {
                        time = 50;
                    }
                    if (url == "" && fetch== "") {
                        return false;
                    } else if (navigating) {
                        let dd = $(".gs_cmw:visible");
                        let ddi = dd.find(".gs_cm_item");
                        if (ddi.length > 0) {
                            if (ddi.hasClass("focus")) {
                                let curFoc = dd.find(".gs_cm_item.focus");
                                if (navDirection == "ArrowDown") {
                                    if (curFoc.is(":last-child")) {
                                        return false;
                                    }
                                    ddi.removeClass("focus");
                                    curFoc.next().addClass("focus");
                                } else {
                                    if (curFoc.is(":first-child")) {
                                        return false;
                                    }
                                    ddi.removeClass("focus");
                                    curFoc.prev().addClass("focus");
                                }

                                if (typeof contextScrollbar != "undefined") {
                                    let d = $(contextScrollbar.containerEl);
                                    let dt = d.offset().top;
                                    let db = dt + d.outerHeight(true);

                                    if (curFoc.offset().top - 50 < dt) {
                                        contextScrollbar.setPosition(0, contextScrollbar.offset.y - curFoc.outerHeight(true) - 50);
                                    } else if ((curFoc.offset().top + curFoc.outerHeight(true) + 50) > db) {
                                        contextScrollbar.setPosition(0, contextScrollbar.offset.y + curFoc.outerHeight(true) + 50);
                                    }
                                }

                            } else {
                                ddi.first().addClass("focus");
                            }
                        }
                        return false;
                    } else {
                        clearTimeout(acTmr);
                        acTmr = setTimeout(function () {
                        /* DATA URL PROCESS */
                            if (url != "") {
                                let val = cb.val();
                                if (val == "") {
                                    $(".ac_wrap_tmp .gs_cmw, .gs_sub_cmw").remove();
                                    $(".ac_wrap_tmp").contents().unwrap();
                                    $("body").unbind("click.toggleActiveFunction");
                                    if (runUpdate) {
                                        // clear control
                                        var generic = cb.attr("data-update");
                                        var gControl = $("#" + generic);
                                        if (gControl[0] && gControl[0].nodeName == "SELECT") {
                                            gControl.val("");
                                        } else {
                                            gControl.val("");
                                        }
                                    }
                                    cb.focus();
                                } else {
                                    cb.focus();
                                    $.ajax({
                                        type: "POST",
                                        url: url,
                                        data: { text: val },
                                        success: function (data) {
                                            if (data != "") {
                                                $(".ac_popupInr").html(data);
                                                /* focus on item if only one */
                                                let dd = $(".gs_cmw:visible");
                                                let ddi = dd.find(".gs_cm_item");
                                                if (ddi.length == 1) {
                                                    ddi.addClass("focus");
                                                }
                                            } else {
                                                $(".ac_wrap_tmp .gs_cmw, .gs_sub_cmw").remove();
                                                $(".ac_wrap_tmp").contents().unwrap();
                                                $("body").unbind("click.toggleActiveFunction");
                                                cb.focus();
                                            }
                                        },
                                        error: function (data) {
                                            ajaxErrorMulti(data, true);
                                        }
                                    });
                                }
                            }
                            /* DATA FETCH PROCESS A FUNCTION */
                            let dd = $(".gs_cmw:visible");
                            if (fetch != "") {
                                let val = cb.val();
                                if (val == "") {
                                    $(".ac_wrap_tmp .gs_cmw, .gs_sub_cmw").remove();
                                    $(".ac_wrap_tmp").contents().unwrap();
                                    $("body").unbind("click.toggleActiveFunction");
                                    cb.focus();
                                } else {
                                    execute({ dataF: fetch, dataP: { value: val, element: dd } });
                                    cb.focus();
                                }
                            }
                        }, time);
                    }
                } else if (isHover) {
                    
                    // is hover context menu
                    let contextPh = context.find(".ac_popupInr");
                    let url = cb.attr("data-url") || "";
                    let pos = cb.attr("data-open-pos") || "";
                    let search = false; if (cb.attr("data-hover-search") != undefined) search = true;
                    let maxw = cb.attr("data-width") || "";

                    const customerName = $('.companySwitchTitle > span').first().text();
                    const companyTitle = $('.cstmrName').first().text();
                    const gsMenuHeader = `<div class='w100 df flex-sb menuCompanyTitle bg-blur z6'>
                                            <div class="company df flex-dc flex-vm">
                                                <span class="title">${customerName}</span>
                                                ${companyTitle ? `<span class="subTitle">${ companyTitle }</span>`: ''}
                                            </div>
                                            <div class='df flex-hc'>
                                                <a class="menu-header-icon settings df flex-hc flex-vm" href='/settings' style="margin-right: 5px;" data-tooltip='` + langdict.gl_Settings +`'><svg class='icon-settings'><use xlink:href='/ui/src/content/icons/icons.svg#icon-settings'></use></svg></a>
                                                <a class="menu-header-icon logoff df flex-hc flex-vm"href='/?logoff=1' data-tooltip='` + langdict.gl_Signout + `'><svg class='icon-power-off'><use xlink:href='/ui/src/content/icons/icons.svg#icon-power-off'></use></svg></a>
                                            </div>    
                                        </div>`;

                    if (cusCount <= 1) {
                        context.prepend(`
                            ${gsMenuHeader}
                            <div class='w100 menuSwitchCompanyActions df flex-dc'>
                                <a class='db link' href='/settings'>` + langdict.gl_Settings +`</a>
                                <a class='db link' href='/Billing'>` + langdict.gl_Billing + `</a>
                                <a class='db link logoff' href='/?logoff=1'>` + langdict.gl_Signout + `</a>
                            </div>`);

                        context.find('.menuCompanyTitle, .menuSwitchCompanyActions').css({'position': 'relative', 'top': 0});
                    } else {
                        context.prepend(gsMenuHeader);
                    }

                    qTipLoad();

                    if (maxw != "" && !isMobile) {
                        context.css({"maxWidth": maxw + "px"});
                    }
                    if (pos != "") {
                        context.addClass(pos);
                    }
                    if (url != "") {
                        if(cusCount > 1) {
                            var scrollCont = contextPh[0].parentNode;
                            scrollCont.classList.add('company-load');
                            contextPh.html("<div class='inlineLoader-small company-load'></div>");
                        }
                        
                        $.ajax({
                            type: "POST",
                            url: url,
                            success: function (data) { 
                                if (data != "" && cusCount > 1) {
                                    // render company list
                                    if (data.unpinned != undefined || data.pinned != undefined) {
                                        let p1 = data.pinned || "";
                                        let p2 = data.unpinned || "";
                                        let recent = [];
                                        let groups = [];
                                        let h = "<div class='hdr_companyList_mod'> " +
                                            "<ul class='hdr_c_l_pin m0 p0 db text-left'>" +
                                            p1 +
                                            "</ul>" +
                                            "<ul class='hdr_c_l_unpin m0 p0 db text-left'>" +
                                            p2 +
                                            "</ul>" +
                                            "</div >";
                                        scrollCont.classList.remove('company-load');
                                        contextPh.html(h);
                                        contextPh[0].querySelectorAll('.log_cmpt_comp').forEach(function (group) {
                                            if (groups.findIndex(function (el) { return el.indexOf(group.innerText) > -1 }) === -1) {
                                                groups.push('<div class="gsSubMenuItem"  onclick="filterGroup(this)"  data-group="' + group.innerText + '">' + group.innerText + '</div>');
                                            }
                                        });
                                                                                
                                        let lr1 = p1.split("<li") || "";
                                        let lr2 = p2.split("<li") || "";
                                        let c = 0;
                                        if (lr1 != "") {
                                            c = lr1.length;
                                        }
                                        if (lr2 != "") {
                                            c += lr2.length;
                                        }

                                        if (c > 10) {
                                            let companyStore = localStorage.getItem('cSwitch');
                                            if (companyStore) {
                                                let csAr = companyStore.split(",");
                                                csAr.forEach(function (ar) {
                                                    // p1.split("/<li[\s\S]*?<\/li>/gm")
                                                    // /<li +data-id='40'+[\s\S]+value='40'[\s\S]*?<\/li>/igm
                                                    if (p1.indexOf("value='" + ar + "'") > -1) {
                                                        let a = new RegExp("<li data-id='"+ ar +"'+[\\s\\S]+value='" + ar + "'[\\s\\S]*?<\\/li>", "igm");
                                                        let t = p1.match(a)[0];
                                                        recent.push(t);
                                                    }
                                                    if (p2.indexOf("value='" + ar + "'") > -1) {
                                                        let a = new RegExp("<li data-id='" + ar + "'+[\\s\\S]+value='" + ar + "'[\\s\\S]*?<\\/li>", "igm");
                                                        let t = p2.match(a)[0];
                                                        recent.push(t);
                                                    }
                                                });       

                                            }
                                            if (recent.length > 0) {
                                                $(".hdr_companyList_mod").prepend("<span id='cSwitchListTtl' class='hdr_c_l_ttl dt w100 text-default text-left'>" + langdict.gl_AllAccounts +"</span>");
                                                contextPh.prepend("<div class='dt w100 hdr_companyList_mod recent'><span class='hdr_c_l_ttl fl cl text-default'>" + langdict.gl_RecentAccounts + "</span><a href='javascript:void(0)' onclick='cSwitchClearRecent()' class='cSwitchClear'>" + langdict.gl_ClearAll +"</a> <ul id='hdrCompRcnt' class='hdr_c_l_recent m0 p0 dt w100 text-left'></ul> </div>");
                                                recent.forEach(function (rar) {
                                                    $("#hdrCompRcnt").append(rar);
                                                });
                                            } else {
                                                $(".hdr_companyList_mod").prepend("<span id='cSwitchListTtl' class='hdr_c_l_ttl dt w100 text-default text-left'>" + langdict.gl_AllAccounts +"</span>");
                                            }

                                        }

                                        if (search) {
                                            if (groups.length > 1) {
                                                groups.unshift('<div class="gsSubMenuItem"  onclick="filterGroup(this)"  data-group="">' + langdict.gl_All +'</div>');
                                                context.prepend('<div class="p-a df p15 w100 bg-blur z2 shadow_m recSearchBlock">' +
                                                '<div class="recGroupWrp w20">' +
                                                '<div class="gsSubMenu p5 w100" onclick="toggleSubMenu(this)">' +
                                                '<span><svg class=\'icon-filter\'><use xlink:href=\'/ui/src/content/icons/icons.svg#icon-filter\'></use></svg></span>' +
                                                '</div>'+
                                                '</div>'+
                                                
                                                '<div class="recSearchWrp p-r w80">' +
                                                '<span data-icon="<svg class=\'icon-search-find\'><use xlink:href=\'/ui/src/content/icons/icons.svg#icon-search-find\'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/src/content/icons/icons.svg#icon-search-find"></use></svg></span>' +
                                                    '<input type="text" id="recSearch" autocomplete="off" class="recSearch form-control small-text" onkeyup="contextHoverMenuSearch(this)" onpaste="contextHoverMenuSearch(this)" placeholder="' + langdict.gl_Search + ' ' + langdict.gl_Accounts +'..." autocomplete="off">' +
                                                    "<a href='/?switchcompany=1' title='" + langdict.gl_Leaveaccount +"' class='leave-account fr cn text-danger'><svg class='icon-sign-in'><use xlink:href='/ui/src/content/icons/icons.svg#icon-sign-in'></use></svg></a>" +
                                                '</div>' +
                                                '</div>');

                                                context.parent().append('<div class="gs_sub_cmw animated fadeIn animated-fast">'+ groups.join("") + '</div>');
                                                var cSubTmr
                                                context.parent().find('.gs_sub_cmw').unbind('mouseover').bind('mouseover', function() {
                                                    clearTimeout(cMoutTmr); 
                                                    clearTimeout(cSubTmr); 
                                                });
                                                
                                                context.parent().find('.gs_sub_cmw, .gsSubMenu').unbind('mouseleave').bind('mouseleave', function() {
                                                    if($('.gs_sub_cmw').is('.active')) {
                                                        var el = this;
                                                        clearTimeout(cSubTmr);
                                                        cSubTmr = setTimeout(function() {
                                                            toggleSubMenu();
                                                        }, 400)    
                                                    }
                                                });
                                            } else {
                                                context.prepend('<div class="p-a p15 df w100 bg-blur z2 shadow_m recSearchBlock"><div class="recSearchWrp w100 p-r p0">' +
                                                    '<span data-icon="<svg class=\'icon-search-find\'><use xlink:href=\'/ui/src/content/icons/icons.svg#icon-search-find\'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/src/content/icons/icons.svg#icon-search-find"></use></svg></span>' +
                                                    '<input type="text" id="recSearch" autocomplete="off" class="recSearch form-control small-text" onkeyup="contextHoverMenuSearch(this)" onpaste="contextHoverMenuSearch(this)" placeholder="' + langdict.gl_Search +'..." autocomplete="off">' +
                                                    '</div></div>');
                                            }
                                        }


                                        if (typeof contextScrollbar != "undefined") {
                                            contextScrollbar.update();
                                        }

                                    } else {
                                        // render data directly into context/contextPh
                                        contextPh.html(data);
                                    }

                                    setTimeout(function () {
                                        $(".contextHover #recSearch").click();
                                        $(".contextHover #recSearch").focus();
                                    }, 150);
                                }
                            },
                            error: function (data) {
                                ajaxErrorMulti(data, true);
                            }
                        });
                    } else {
                        if (search) {
                            context.prepend('<div id="hdrAccSrch" class="recSearchWrp shadow-popup">' +
                                '<span data-icon="<svg class=\'icon-search-find\'><use xlink:href=\'/ui/src/content/icons/icons.svg#icon-search-find\'></use></svg>"><svg class="icon-search-find"><use xlink:href="/ui/src/content/icons/icons.svg#icon-search-find"></use></svg></span>' +
                                '<input type="text" id="recSearch" autocomplete="off" class="recSearch form-control small-text" onkeyup="contextHoverMenuSearch(this)" onpaste="contextHoverMenuSearch(this)" placeholder="' + langdict.gl_Search +'..." autocomplete="off">' +
                                '</div>');
                        }
                    }

                    setTimeout(function () {
                        $(".contextHover #recSearch").click();
                        $(".contextHover #recSearch").focus();
                        $(".contextHover #recSearch").keydown(function(e) {
                            if(e.keyCode === 13) {
                                e.preventDefault();
                            }
                        });
                    }, 150);

                    context.unbind("mouseleave").bind("mouseleave", function (event) {
                        clearTimeout(cMoutTmr);
                        cMoutTmr = setTimeout(function () {
                            gsContextMenuClose();
                        }, 400);
                        if (isMouseDown) {
                            $(document).off("mouseup").on('mouseup', function (e) {
                                if ($(e.target).closest('.ac_wrap_tmp.contextHover').length === 0) {
                                    isMouseDown = false;
                                    $(document).off("mouseup");
                                    clearTimeout(cMoutTmr);
                                    cMoutTmr = setTimeout(function () {
                                        gsContextMenuClose();
                                    }, 400);
                                }
                            })
                        }
                        
                    });
                    context.unbind("mouseover").bind("mouseover", function () {
                        clearTimeout(cMoutTmr);
                        this.addEventListener('mousedown', function () {
                            isMouseDown = true;
                            this.addEventListener('mouseup', function () {
                                isMouseDown = false;
                            })
                        });
                    });
                    cb.unbind("mouseout").bind("mouseout", function (event) {
                        if (typeof event.toElement != "undefined" && !event.toElement.closest('.userHdr_switch')) {
                            clearTimeout(hoverContextTmr);
                        }
                        
                        clearTimeout(cMoutTmr);
                        cMoutTmr = setTimeout(function () {
                            gsContextMenuClose();
                        }, 400);
                    });                    
                    cb.unbind("mouseover").bind("mouseover", function () {
                        clearTimeout(cMoutTmr);
                    });
                } else {
                    // is not search or hover
                    if (isMobile && window.screen.width < 768) {
                        /* context menu mobile open */
                        //$("body, html").addClass("hideScrollBar contextOpen");
                        $("body, html").addClass("contextOpen");
                    } else {
                        if (isDropDown) {
                            const position = cb.attr("data-open-pos") || "";
                            if (position == "right middle") {
                                context.css({ "left": "calc(100% - 15px)", "top": "-" + ((context.outerHeight() / 2) - (cb.outerHeight() / 2)) + "px" })
                            } else if (position == "right") {
                                context.css({ "left": "auto", "right": "0px" });
                            } else if (position == "left middle") {
                                context.css({ "right": "27px", "top": "-" + ((context.outerHeight() / 2) - (cb.outerHeight() / 2)) + "px", "left": "auto" });
                            }
                        }
                        if (typeof cb.attr("data-scrollto") != "undefined") {
                            $('html, body').animate({
                                scrollTop: cb.offset().top - 30
                            }, 200);
                        }
                        head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
                            var Scrollbar = window.Scrollbar;
                            var gsCont = cb[0].querySelector('.gs_cmw');
                            if (gsCont) {
                                gsCont.classList.add("wScroll");
                                Scrollbar.init(gsCont);
                            }
                        });
                    }
                }
            }
            jQuery.event.trigger('gsContextMenuOpen');
        }

        setTimeout(function () {
            $("body").unbind("click.toggleActiveFunction").bind("click.toggleActiveFunction", function (e) {
                var target = $(e.target);
                
                let selectclose = false;
                let keepOriginalLabel = false; // will not change select placeholder/original label with option text
                if (cb.attr("data-selectclose") != undefined) {
                    selectclose = true;
                }
                if (cb.attr("data-disable-click") != undefined) {
                    allowClick = false;
                }
                if (cb.attr("data-keeplabel") != undefined) {
                    keepOriginalLabel = true;
                }

                if (!allowClick && (target.closest(cb).length > 0 || target == cb)) {
                    return false;
                }

                if ((target.attr("id") == "gs_mob_close") || (
                    (target.closest(cb).length > 0 && target.closest(".gs_cmw").length <= 0) ||
                    (selectclose && target.hasClass("gs_cm_item")) ||
                    (selectclose && (!target.hasClass("gs_cm_item") && target.closest(".gs_cm_item").length > 0)) ||
                    (selectclose && (!target.hasClass("gs_cmw") && target.closest(".gs_cmw").length <= 0)) ||
                    (!selectclose && (!target.hasClass("gs_cmw") && target.closest(".gs_cmw").length <= 0 && !target.hasClass("gsSubMenuItem"))) ||
                    (!selectclose && target.hasClass("gs_cm_item") && cb.attr("data-keepopen") === undefined)
                )) {
                    if (isMobile && cb.is('.funds_show')) {
                        $('.editModuleFooter').show();
                    }    
                    cb.removeClass("active");
                    $("#gs_mob_close").remove();
                    /* clear - fix mobile context menu because of transform change on screen swipes */
                    if (isMobile) {
                        context.removeAttr('style');
                        $('.mBar').show();
                    }
                    $("body").unbind("click.toggleActiveFunction");
                    //$("body").unbind("resize.contextmenu");
                    $(document).unbind("keydown.gscontext");
                    jQuery.event.trigger('gsContextMenuClose');
                    let bodyhtml = $("body, html");
                    let overlaybox = $(".OverlayBoxWrapper");
                    //if (bodyhtml.hasClass("hideScrollBar") && !overlaybox.is(":visible")) {
                    //    bodyhtml.removeClass("hideScrollBar");
                    //}
                    bodyhtml.removeClass("contextOpen");

                    if (cb.closest(".ac_wrap_tmp").length > 0) {
                        clearTimeout(cMoutTmr);
                        cMoutTmr = setTimeout(function () {
                            $(".ac_wrap_tmp .gs_cmw, .gs_sub_cmw ").remove();
                            $(".ac_wrap_tmp").contents().unwrap();
                        }, 400);
                    }
                    cb.addClass("c_c_ac_tmp");
                    setTimeout(function () { cb.removeClass("c_c_ac_tmp") }, 70); 
                }

                if (runUpdate) {

                    var value = "";
                    let passTarget = "";
                    if (target.hasClass("gs_cm_item")) {
                        value = target.attr("value");
                        passTarget = target;

                        /* reset selected */
                        context.find(".gs_cm_item").removeAttr("selected");
                        context.find(".gs_cm_item").removeClass("active");

                        target.attr("selected", "selected");
                        target.addClass("active");
                    } else if (target.closest(".gs_cm_item").length > 0) {
                        value = target.closest(".gs_cm_item").attr("value");
                        passTarget = target.closest(".gs_cm_item");

                        /* reset selected */
                        context.find(".gs_cm_item").removeAttr("selected");
                        context.find(".gs_cm_item").removeClass("active");

                        target.closest(".gs_cm_item").attr("selected", "selected");
                        target.closest(".gs_cm_item").addClass("active");
                    }                    

                    if (value != "") {
                        var generic = cb.attr("data-update");
                        let updateAlso = cb.attr("data-update2") || "";

                        /* update a single element */
                        if (generic.indexOf("(") <= 0) {
                            var gControl = $("#" + generic);
                            if (gControl[0] && gControl[0].nodeName == "SELECT") {
                                let selOption = gControl.find("option[value='" + value + "']");
                                let fancyOption = cb.find(".gs_cm_item[value='" + value + "']");
                                if (!keepOriginalLabel) {
                                    cb.children("span").html(fancyOption.html());
                                }
                                gControl.find("option").prop('selected', false).removeAttr("selected");
                                gControl.val(value);
                                selOption.prop('selected', true);
                                selOption.attr("selected", "selected");
                                gControl.change();
                                gControl.click();
                            } else {
                                gControl.val(value);
                                if (isSearch) {
                                    let t = "";
                                    if (target.hasClass("gs_cm_item")) {
                                        if (target.attr("data-name") != "") {
                                            t = target.attr("data-name");
                                        } else {
                                            t = target.text();
                                        }
                                    } else if (target.closest(".gs_cm_item").length > 0) {
                                        if (target.attr("data-name") != "") {
                                            t = target.closest(".gs_cm_item").attr("data-name");
                                        } else {
                                            t = target.closest(".gs_cm_item").text();
                                        }
                                    }
                                    cb.val(t.trim());
                                } else {
                                    let fOpt = cb.find(".gs_cm_item[value='" + value + "']");
                                    if (!keepOriginalLabel) {
                                        cb.children("span").html(fOpt.html());
                                    }
                                    if (gControl[0]) {
                                        let newEvent = new Event('change');
                                        gControl[0].dispatchEvent(newEvent);
                                    }
                                }
                            }

                            if (updateAlso != "") {
                                var gControl = $("#" + updateAlso);
                                if (gControl[0] && gControl[0].nodeName == "SELECT") {
                                    let selOption = gControl.find("option[value='" + value + "']");
                                    gControl.find("option").prop('selected', false).removeAttr("selected");
                                    gControl.val(value);
                                    selOption.prop('selected', true);
                                    selOption.attr("selected", "selected");
                                    gControl.change();
                                    gControl.click();
                                } else {
                                    gControl.val(value);
                                }
                            }

                        } else {
                            /* update run function */
                            execute({ dataF: generic, dataP: passTarget });
                        }
                    }
                }
            });
            $(window).bind("orientationchange.context", function () {
                gsContextMenuClose();
            });
            //$(window).bind("resize.contextmenu", function () {
            //    setTimeout(function () {
            //        if (isMobile && window.screen.width < 768) {
            //            let ct = context.position().top - 40;
            //            $("#gs_mob_close").css({ "top": ct + "px" });
            //        }
            //    }, 300);
            //});
        }, 0);
    });
    }, 50);
}

/* update styled context with real control values */
function updateContextMenu(eID, value) {
    let disabled = "";
    if (typeof eID == "object") {
        if (eID.disabled)
            disabled = "disabled";
        if (value == null || value == "")
            value = eID.value;
        eID = eID.id;
    }

    let matchContext1 = x0(".gsContextMenu[data-update='" + eID + "']");
    let matchContext2 = x0(".gsContextMenu[data-update2='" + eID + "']");
    
    if (matchContext1) {
        /* Dropdown */
        if (matchContext1.getAttribute("data-dropdown") != null) {
            if (disabled != "")
                matchContext1.classList.add(disabled);
            else
                matchContext1.classList.remove("disabled");
            let ddLabelSpan = matchContext1.querySelectorAll("span")[0];
            let ddOptAll = matchContext1.querySelectorAll(".gs_cm_item");
            let ddOpt = matchContext1.querySelector(".gs_cm_item[value='" + value + "']");
            if (ddLabelSpan && ddOpt) {
                ddLabelSpan.innerHTML = hClean(ddOpt.innerHTML);
            }
            ddOptAll.forEach(function (ddopt) { ddopt.classList.remove("active") });
            if (ddOpt) {
                ddOpt.classList.add("active");
            }
        }
    } else if (matchContext2) {
        /* Dropdown */
        if (matchContext2.getAttribute("data-dropdown") != null) {
            if (disabled != "")
                matchContext2.classList.add(disabled);
            else
                matchContext2.classList.remove("disabled");
            let ddLabelSpan = matchContext2.querySelectorAll("span")[0];
            let ddOptAll = matchContext2.querySelectorAll(".gs_cm_item");
            let ddOpt = matchContext2.querySelector(".gs_cm_item[value='" + value + "']");
            if (ddLabelSpan && ddOpt ) {
                ddLabelSpan.innerHTML = hClean(ddOpt.innerHTML);
            }
            ddOptAll.forEach(function (ddopt) { ddopt.classList.remove("active") });
            if (ddOpt) {
                ddOpt.classList.add("active");
            }
        }
    }
}

function autoCM() {
    let acm = x("[data-acm]") || ""; // auto context menu
    
    if (typeof acm == "object") {
        acm.forEach(function (li) {
            let icon = false;
            if (li.getAttribute("data-acm") == "icon")
                icon = true;
            if (li.getAttribute("data-acm") != "auto") { // auto value is added after parsing to prevent double parse
                generateContextMenu(li, icon);
                li.setAttribute("data-acm", "auto");
            }
        });
    }
}


function generateContextMenu(eID, icon) {
    let id = eID;
    let itemAction = "";
    if (typeof id == "object") {
        id = eID.id || "";
        itemAction = eID.getAttribute("data-item") || "";
    }
    var matchContext1 = "";
    if (id != "") {
        matchContext1 = x0(".gsContextMenu[data-update='" + id + "']") || "";
    }

    let rndID = '_' + Math.random().toString(36).substr(2, 9);
    // first time creating cm
    if (matchContext1 == "") {
        let addClass = "";
        if (eID.classList.length > 0) {
            addClass = eID.getAttribute("class");
        }
        let selectedText = "";
        let selectDisabled = "";
        if (eID.nodeName == "SELECT") {
            let selOpt = eID.querySelector("option[selected]");
            if (!selOpt) {
                selOpt = eID.querySelector("option"); // first
            }
            if (!selOpt) {
                selectedText = "<span></span>";
            } else {
                selectedText = "<span>" + selOpt.innerText + "</span>";
            }
            if (icon) selectedText = "";
            if (eID.disabled)
                selectDisabled = "disabled";
        }
        
        let multi = "";
        if (eID.getAttribute("multi") != null) {
            multi = "multi";
        }
        let label = ""
        if (eID.getAttribute("data-lbl") != null && eID.getAttribute("data-lbl") != "") {
            label = `<span class="muted w100 fs80 db mb-2">` + eID.getAttribute("data-lbl") + `</span>`;
        }
        let dupdate = "data-update='" + id + "'";
        if (eID.getAttribute("data-update") == "false" || eID.getAttribute("data-update") == false)
            dupdate = "";

        let dropdown = "data-dropdown"
        if (icon == true)
            dropdown = "";

        eID.insertAdjacentHTML('afterEnd', `<div class="autocm w100">` + label + `<div id="` + rndID + `" class="gsContextMenu ` + addClass + " " + selectDisabled + `" ` + multi + ` ` + dropdown +` ` + dupdate +` onclick='gsContextMenu(this,event)'>
                                                `+ selectedText +`
                                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'></div>
                                            </div></div>`);
    }

    if (id != "") {
        matchContext1 = x0(".gsContextMenu[data-update='" + id + "']");
    }
    if (matchContext1 == "") {
        matchContext1 = x0("#" + rndID);
    }
    if (matchContext1 == "" && typeof eID == "object") {
        matchContext1 = eID;
    }
    if (matchContext1 == "") return;

    let cmgs_cmw = matchContext1.querySelector(".gs_cmw");
    if (cmgs_cmw.querySelector(".scroll-content")) cmgs_cmw = cmgs_cmw.querySelector(".scroll-content");
    cmgs_cmw.innerHTML = "";
    let gOptions = eID.querySelectorAll("option");
    if (gOptions.length > 0) {
        gOptions.forEach(function (op) {
            if (op.hidden)
                return;
            //let defCls = "";
            //let defAttr = "";
            //if (op.Value == defaultv) {
            //    defCls = "active";
            //    defAttr = "selected=\"selected\"";
            //}
            let itemSelected = "";
            if (op.selected && op.parentNode.dataset.withouttitle === undefined) {
                itemSelected = "active";
                matchContext1.children[0].innerHTML = hClean(op.text);
            }
            if (op.getAttribute("data-item") != "")
                itemAction = op.getAttribute("data-item");
            let itemActionAdd = "";
            if (itemAction != "")
                itemActionAdd = `onclick="` + itemAction + `"`;
            let disp = "";
            if (op.style.display == "none")
                disp = "style='display:none;'"
            cmgs_cmw.insertAdjacentHTML('beforeend', `<span class="gs_cm_item ` + itemSelected +`" ` + disp +` value="` + op.value + `" ` + itemActionAdd + `>` + op.innerHTML + `</span> </span>`);
        });
    }
}

function gsContextMenuClose() {
    $(".gsContextMenu").removeClass("active");
    $(".gsContextMenu").blur();
    $("#gs_mob_close").remove();
    if (isMobile) {
        $('.mBar').show();
    }
    jQuery.event.trigger('gsContextMenuClose');
    let bodyhtml = $("body, html");
    let overlaybox = $(".OverlayBoxWrapper");
    //if (bodyhtml.hasClass("hideScrollBar") && !overlaybox.is(":visible")) {
    //    bodyhtml.removeClass("hideScrollBar");
    //}
    bodyhtml.removeClass("contextOpen");

    if ($(".ac_wrap_tmp.contextHover").length > 0 && !isMouseDown) {
        $(".ac_wrap_tmp.contextHover .gs_cmw, .gs_sub_cmw").remove();
        $(".ac_wrap_tmp.contextHover").contents().unwrap();
    }
    $("*[data-hover].active").removeClass("active");
    $("body").unbind("click.toggleActiveFunction");
    //$("body").unbind("resize.contextmenu");
    $(window).unbind("orientationchange.context");
    $(document).unbind("keydown.gscontext");
}

function showMoreRecentTransactions(btn) {
    const tBodyEl = x0('.grid_regular.w_recenttbl table tbody');
    delete tBodyEl.dataset.showAll;
    btn.parentNode.remove();
}

function toggleSubMenu() {
    document.querySelector('.gs_sub_cmw').classList.toggle("active");
}

function filterGroup(x) {
    clearTimeout(cMoutTmr);
    let group = (x.value || x.dataset.group).toString().toLocaleLowerCase();
    let li = document.querySelectorAll(".hdr_companyList_mod li, .loginCompanyList li");
    let recSearch = document.getElementById("recSearch");
    let recent = x0(".hdr_companyList_mod.recent");
    let listTitle = x0("#cSwitchListTtl");
    recSearch.value = "";

    if (group != 0 && group != "") {
        if (recent) {
            recent.style.display = "none";
        }
        
        listTitle.innerText = "\"" + group.toUpperCase() + "\" Accounts";
        li.forEach(function (ele) {
            ele.style.display = "none";
            if (ele.querySelector(".log_cmpt_comp") && ele.querySelector(".log_cmpt_comp").innerText.toString().toLowerCase() == group) {
                ele.style.display = "";
            }
        });
    } else {
        if (recent) {
            recent.style.display = "";
        }
        listTitle.innerText = langdict.gl_AllAccounts;
        li.forEach(function (ele) {
            ele.style.display = "";
        });
    }

    if (typeof contextScrollbar !== 'undefined') { 
        contextScrollbar.scrollTop = 0;
    }
    var menu = x0('.gsSubMenu'); 
    if(!!menu) {
        toggleSubMenu();
    }
}

//function ham() {
//    if (isMobile && typeof goToSlide == "function") {
//        let el_hamTgl = x0(".hamTgl");
//        if (el_hamTgl.classList.contains("active")) {
//            el_hamTgl.classList.remove("active")
//            goToSlide(1);
//        } else {
//            el_hamTgl.classList.add("active")
//            goToSlide(0);
//        }
//    } else {
//        head.ready(["jquery"], function () {
//            let hamTgl = $(".hamTgl");
//            let page = $(".pageWrap");
//            let hamM = $(".hamM");
//            let hamO = $(".hamOverlay");
//            if (hamTgl.hasClass("active")) {
//                //hamM.removeClass("slideInLeft")
//                hamM.addClass("slideOutLeft");
//                setTimeout(function () {
//                    hamTgl.removeClass("active");
//                    hamM.hide();
//                    if (!isMobile) {
//                        hamO.hide();
//                    }
//                    hamM.removeClass("slideOutLeft");
                
//                   // document.body.removeEventListener('touchmove', hamScrollHandle, false);
//                    document.body.removeEventListener('click', hamHandleClick);
//                    $("body, html").removeClass("hideScrollBar");
//                }, 300);

//            } else {
//                hamTgl.addClass("active");
//                hamM.show();
//                if (!isMobile) {
//                    hamO.show();
//                }
//                //document.addEventListener('touchmove', function (ev) { ev.preventDefault(); }, { passive: false });
//                // Listen for scroll events
//                //document.body.addEventListener('touchmove', hamScrollHandle, { passive: false });
//                setTimeout(function () {
//                    document.body.addEventListener('click', hamHandleClick);
//                }, 50);
//                $("body, html").addClass("hideScrollBar");
//            }
//        });
//    }
//}

//var hamHandleClick = function (e2) {
//    var t = $(e2.target);
//    if (t && (t.hasClass("hamM") || t.closest(".hamM").length > 0)) {
//    } else {
//        document.body.removeEventListener('click', hamHandleClick);
//        ham();
//    }
//};

function redirectStorage(url, key, val) {
    localStorage.setItem(key, val);
    window.location.replace(url);
}

//function refreshHeadAmount() {
//    if (hLoggedIn != "") {
//        $.ajax({
//            type: "POST",
//            url: "/api/Site/availbalance?escrow=1&gas=1",
//            data: "",
//            success: function (data) {

//                let d_avbal = data.availableBalanceHTML;
//                var newAmount = 0;
//                if (d_avbal.match(/data-amount="(\d+)/)) {
//                    newAmount = d_avbal.match(/data-amount="(\d+)/)[1];
//                }
                
//                var prevAmount = 0;
//                var extData = document.querySelector(".span_hdr_funds");
//                if (extData != undefined && extData.innerHTML.match(/data-amount="(\d+)/)) {
//                    prevAmount = extData.innerHTML.match(/data-amount="(\d+)/)[1];
//                }

//                document.querySelectorAll(".span_hdr_funds").forEach(function (el) { el.innerHTML = d_avbal });

//                if (parseFloat(prevAmount) > 0 && parseFloat(newAmount) > parseFloat(prevAmount)) {
//                    head.load({ gs: "/Scripts/growl/growl-notification.min.js" }, { gc: "/Scripts/growl/light-theme.min.css" }, function () {
//                        GrowlNotification.notify({
//                            title: langdict.gl_BalanceUpdated,
//                            description: langdict.gl_balancenew + ': <b>' + formatter(newAmount) + "</b>.<br/><span class='smaller'>" + langdict.gl_balanceold +": " + formatter.format(prevAmount) + "</span>",
//                            type: 'alert',
//                            image: {
//                                visible: true,
//                                customImage: '/Scripts/growl/img/warning-outline.svg'
//                            },
//                            position: 'top-right',
//                            closeTimeout: 4500,
//                        });
//                        let src = '/ui/src/content/money.mp3';
//                        let audio = new Audio(src);
//                        audio.volume = 0.5;
//                        audio.play();
//                    });

//                }

//                if (data.escrowBalanceHTML && window.location.pathname.indexOf("wallets") > -1) {
//                    gasPrices(data);
//                }

//                // check for approval requests
//                if (data.transactionApprovals.length > 0) {
//                    appRulesNotice();
//                }
//                //prevAmount = newAmount

//            },
//            error: function (data) {
//                if (data.responseText == "Session Expired" || data.responseText == '{"Message":"Session Expired"}') {
//                    if (isMobile) {
//                        window.location.href = "/?logoff=1";
//                    } else {
//                        window.location.href = "/Login?timeout=1";
//                    }
//                }
//            }
//        });
//    }
//}

function appendPendingStatus() {
    $("#transactionsView .gridRow").each(function(idx, row) {
        if ($(row).find(".tStatus[data-pending-status]").length > 0) {
            const status = $(row).find(".tStatus[data-pending-status]").attr('data-pending-status');
            $(row).addClass('pending');
            row.insertAdjacentHTML('beforeend', "<span class='pending-status'><span class='inlineLoader-small'></span>"+status+"</span>")
        }
    });
}

function appRulesNotice() {
    let el_topNotice = x0(".topNotice");
    if (el_topNotice) {
        el_topNotice.innerHTML = `<a href='javascript:void(0)' onclick="approveRules()" class='tn_msg'>
            <div class='dt align-vt'>
                <div class='dtc align-vt'><p>There are transaction requests waiting for your approval</p></div>
                <div class='dtc align-vt'><span class='btn btn-default btn-xs'>See Transactions</span></div>
            </div>
            </a>`;
    }
}

function approveRules() {
    loading ? loading.classList.add("visible") : void 0;
    postAjax('/api/Site/usersTransactionApproval', {}, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        let approvals = "";
        if (JSON.parse(data).length <= 0)
            return
        JSON.parse(data).forEach(function (appRule) {
            approvals += `<div data-aid="` + appRule.transactionID + `" class="appReqID p20 shadow_m mb-2 b-r row g-1 flex-column flex-md-row">
                                <div class="transactionApprovalOption col">
                                    <div class="row g-0">
                                    <span class="mAlignLeft col-5 col-md-12"><b>Transaction ID:</b></span>
                                    <span class="mAlignLeft col-7 col-md-12"> `+ appRule.transactionID + `</span>
                                </div>
                                </div>
                                <div class="transactionApprovalOption col">
                                    <div class="row g-0">
                                        <span class="mAlignLeft col-5 col-md-12"><b>Amount:</b></span>
                                        <span class="mAlignLeft col-7 col-md-12"> `+ formatter(appRule.amountFiat) + `</span>
                                    </div>
                                </div>
                                <div class="transactionApprovalOption col">
                                    <div class="row g-0">
                                        <span class="mAlignLeft col-5 col-md-12"><b>Customer:</b></span>
                                        <span class="mAlignLeft col-7 col-md-12"> `+ appRule.customer + `</span>
                                    </div>
                                </div>
                                <div class="transactionApprovalOption col">
                                    <div class="row g-0">
                                        <span class="mAlignLeft col-5 col-md-12"><b>Detail:</b></span>
                                        <span class="mAlignLeft col-7 col-md-12"> `+ appRule.detail + `</span>
                                    </div>
                                </div>
                                <div class="transactionApprovalOption col">
                                    <div class="row g-0">
                                        <span class="mAlignLeft col-5 col-md-12"><b>Trigger by:</b></span>
                                        <span class="mAlignLeft col-7 col-md-12"> `+ appRule.triggerBy + `</span>
                                    </div>
                                </div>
                                <div class="transactionApprovalOption col mmb-2">
                                    <div class="row g-0">
                                        <span class="mAlignLeft col-5 col-md-12"><b>Type:</b></span>
                                        <span class="mAlignLeft col-7 col-md-12"> `+ appRule.type + `</span>
                                    </div>
                                </div>
                                <div class="col">
                                    <a href="javascript:void(0)" onclick="approveRule('`+ appRule.transactionID +`', 1)" class="btn btn-success btn-xxs">Approve</a>
                                    <a href="javascript:void(0)" onclick="approveRule('`+ appRule.transactionID +`', 0)" class="btn btn-danger btn-xxs">Reject</a>
                                </div>
                            </div>`;
        });
        content = "<div class='editModuleBody'><h2 class='mSleek_title'>Transactions Approval</h2>" + approvals + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-primary'>" + langdict.gl_Cancel + "</a> </div>";
        overlayBox.setup({
            content: content,
            width: 900,
            customclass: "widget-form text-center",
            modal: false
        });
    }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        ajaxErrorMulti(data, true);
    });    
}

function checkWaitingApprovals() {
    if (hLoggedIn != "") {
        let el_topNotice = x0(".topNotice");
        if (el_topNotice.innerHTML.trim() == "") {
            setTimeout(() => {
                postAjax('/api/Site/usersTransactionApproval', {}, function (data) {
                    if (JSON.parse(data).length > 0) {
                        appRulesNotice();
                    }
                });
            }, 1000)
        }
    }
}

function approveRule(id, arg) {
    loading ? loading.classList.add("visible") : void 0;
    postAjax('/api/Site/usersSaveTransactionApproval', { transactionID: id, confirmed: arg}, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        let el_appReqIDList = x(".appReqID");
        let el_appReqID = x0(".appReqID[data-aid='" + id + "']");
        if (el_appReqID) {
            el_appReqID.remove();
            el_appReqIDList = x(".appReqID");
        }
        if (el_appReqIDList.length <= 0) {
            overlayBoxClose();
            let el_topNotice = x0(".topNotice");
            el_topNotice.innerHTML = "";
        }
    }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        ajaxErrorMulti(data, true);
    });  
}

function gasPrices(data) {
    let el_w_escrowBalance = x0("#w_escrowBalance") || "";
    let el_gases = x("[data-gasid]");

    el_w_escrowBalance != "" ? el_w_escrowBalance.innerHTML = data.escrowBalanceHTML : "";
    el_gases.forEach(function (gasi) {
        switch (gasi.getAttribute("data-gasid")) {
            case "ETH":
                gasi.querySelector("b").innerHTML = hClean(data.gasPriceERC20usdc);
                gasi.querySelector("i").innerHTML = hClean(data.gasPriceERC20unit);
                break;
            case "BTC":
                gasi.querySelector("b").innerHTML = hClean(data.gasPriceBTCusdc);
                gasi.querySelector("i").innerHTML = hClean(data.gasPriceBTCunit);
                break;
        }
    });
}


/* mobile bottom bar linking */
function mBarGo(page) {
    switch (page) {
        case "dash":
            window.location.replace("/");
            break;
        case "gc":
            window.location.replace("/GiftCards");
            break;
        case "trans":
            
            break;
        case "depo":
            window.location.replace("/Deposits");
            break;
        case "set":
            window.location.replace("/settings");
            break;
    }
}

//function appendHamburgerToSlide() {
//    let hamLoc = x0("#pnlHam");
//    if (hamLoc.children.length == 0) {
//        hamLoc.insertAdjacentHTML('beforeend', x0(".hamM").outerHTML);
//    }
//}

/* mobile switch pages pan // switchpage */
//function mPageSwitch(slide, optional, isSlideChanged) {
//    let s = slide.toString().toLowerCase() || "";
//    let hideBar = false;
//    let bBar = x0("#mBar");
//    let eWrp = x0("#contentFrame");
//    let el_bgEl1 = x0(".bgEl1");
//    //let el_bgEl2 = x0(".bgEl2");
//    const extraTab = x0("#pnlExtraC");
//    let eWrpCh = eWrp.children;
//    let exPost = "";
//    let extraTitle = "";
//    let controlName = "";
//    if (typeof optional == "object" || typeof optional == "string") {
//        extraTitle = optional;
//    }

//    switch (s) {
//        case "0":
//            controlName = "Hamburger";
//            appendHamburgerToSlide();
//            hideBar = true;
//            //if (eWrp.children[slide].querySelector(".hamMid")) {
//            //    eWrp.children[slide].querySelector(".hamMid").scroll(0, 0);
//            //}
//            requestAnimationFrame(function (timestamp) {
//                if (el_bgEl1) {
//                    el_bgEl1.classList.add("formHamBG");
//                }
//                //el_bgEl2.classList.add("formHamBG");
//            });
//            break;
//        case "2":
//            const settingsContent = x0('.Settings_content');
//            if (window.location.pathname.toLowerCase().startsWith("/settings")
//            || window.location.pathname.toLowerCase().startsWith("/users")
//            || window.location.pathname.toLowerCase().startsWith("/billing")) {
//                controlName = "Settings";
//                extraTab.innerHTML = "";
//                //extraTab.insertAdjacentHTML('beforeend', settingsContent.outerHTML);
//                extraTab.appendChild(settingsContent);
//                //settingsContent.remove();
//            } else if (window.location.pathname.toLowerCase().startsWith("/wallets")) {
//                controlName = "Dashboard";
//                exPost = isSlideChanged ? "walletGetRecent" : "";
//                collectIDs = true;
//            }
//            //if (extraTab.children.length === 0) {
//            //}
//            break;
//        default:
//            requestAnimationFrame(function (timestamp) {
//                if (el_bgEl1) {
//                    el_bgEl1.classList.remove("formHamBG");
//                }
//                //el_bgEl2.classList.remove("formHamBG");
//                if (controlName == "Settings") {
//                    let setCont = x0(".Settings_content");
//                    if (setCont) {
//                        x0(".Settings_wrp").insertAdjacentHTML('beforeend', setCont.outerHTML);
//                    }
//                    localStorage.removeItem("switchTabsClick");
//                }
//            });
//    }

//    requestAnimationFrame(function (timestamp) {
//        for (var i = 0; i < eWrpCh.length; ++i) {
//            eWrpCh[i].classList.remove("pg_active");
//        }
//        eWrp.children[slide].classList.add("pg_active");

//        let exTSpan = eWrp.children[slide].querySelector(".hdr_dynamic span");
//        if (exTSpan) {
//            if (typeof extraTitle == "object") {
//                exTSpan.innerHTML = extraTitle.innerText;
//            } else if (extraTitle != "") {
//                exTSpan.innerHTML = extraTitle;
//            }

//        }

//        if (exPost != "") {
//            gc(exPost, "", "pnlExtraC");
//        }
//    });

//    if (hideBar) {
//        bBar.classList.add("hide");
//    } else {
//        bBar.classList.remove("hide");
//    }
//}

function gc(command, event, element) {
    let e1 = event || "";
    let e2 = element || "";
    generalProcess.match(command, e1, e2);
}

gcTmr = "";
var generalProcess = {
    match: function (command, event, element) {
        let ev = event || "";
        /* COMMAND PROCESS -- ADD NEW SCREENS HERE */
        switch (command) {
            case "walletGetRecent":
                carryCase = command;
                generalProcess.setup({
                    action: "walletGetRecent",
                    limitRequest: 10000,
                    element: element,
                    event: ev
                    //precheck: "",
                    //form: "frmEdit",
                    //execute: "tcPopulate",
                    //executeArg: "data",
                    //isSwitch: isSwitch,
                    //reFocusInput: reFocusInput,
                });
                break;
        }
    }, setup: function (options) {
        gcSettings = $.extend({
            action: "",
            limitRequest: "",
            data: "",
            element: "",
            event: ""
            //precheck: "",
            //form: "",
            //execute: "",
            //executeArg: "",
            //isSwitch: false,
            //reFocusInput: true,
        }, options);
        if (gcSettings.limitRequest != "") {
            if (gcTmr == "") {
                gcTmr = new Date().getTime();
            } else {
                let limitTime = new Date().getTime() - gcTmr;
                if (limitTime < gcSettings.limitRequest) {
                    if (gcSettings.action == "walletGetRecent") {
                        collectSeenRTID();
                    }
                    return
                } else {
                    gcTmr = new Date().getTime();
                }
            }
        }

        let el = "";
        if (gcSettings.element != "") {
            el = x0("." + gcSettings.element);
            if (!el) { el = x0("#" + gcSettings.element);}
        }

        if (gcSettings.action != "") {
            if (el) {
                gcPassElement = el;
            }
            executePost({
                send: [{ action: gcSettings.action }],
                data: gcSettings.data,
                pass: gcSettings.event,
                success: [{ "gcReturn": "data" }]
            });
        }
    }
}

function gcReturn(data) {
    let element = "";
    let getCase = "";
    if (typeof gcPassElement != "undefined") {
        element = gcPassElement;
        delete gcPassElement;
    }
    if (typeof carryCase != "undefined") {
        getCase = carryCase;
        delete carryCase;
    }

    if (data != null && data != "") {
        switch (getCase) {
            case "walletGetRecent":
                element.innerHTML = hClean(data.html);
                if (data.list) {
                    renderRecentCount(data.list);
                }
                break;
            default:
                if (typeof data == "object") {
                    if (data.length <= 1) {
                        element.innerHTML = hClean(data);
                    } else {

                    }
                }
                break;
        }
    }
}

function collectSeenRTID() {
    let seenID = [];
    let rTbl = x0("#rTransTbl");
    let collect = false;
    if (typeof collectIDs != "undefined") {
        rTbl.querySelectorAll("tr[data-id]").forEach(function (tr) {
            collect = true;
            seenID.push(tr.getAttribute("data-id"));
        });
        if (collect) {
            localStorage.setItem("recentTr", seenID.join(","));
        }
        delete collectIDs;
    }

}

function renderRecentCount(list) {
    let rDate = "";
    let rID = "";
    let recentCount = 0;
    let pendingCount = 0;
    let now = new Date().getTime();
    let timeLimit = 1000 * 60 * 60 * 24; // a day
    let seenIDs = localStorage.getItem("recentTr") != null ? localStorage.getItem("recentTr").split(",") : void "";

    for (let i = 0; i < list.length; i++) {
        rDate = Date.parse(list[i].Value);
        if ((now - rDate) < timeLimit) {
            if (seenIDs != undefined) {
                if (seenIDs.includes(list[i].ID)) {
                    continue;
                }
            }
            recentCount += 1;
            if (list[i].Value2 == "pending") {
                pendingCount += 1;
            }
        }
    }

    if (recentCount > 0) {
        collectSeenRTID();
        document.addEventListener('mPage-1', function (e) { recentIndicatorClear() });
        let rcLbl = x0(".m_trans_bbl");
        let rcText2 = x0(".m_rtrans_l2");
        if (rcLbl) {
            rcLbl.innerText = recentCount;
            rcLbl.style.display = "block";
        }
        if (rcText2) {
            rcText2.innerText = recentCount + " new";
            if (pendingCount > 0) {
                rcText2.innerText = rcText2.innerText + " (" + pendingCount + " " + langdict.gl_Pending +")";
            }
            rcText2.style.display = "block";
        }
    }
}

function recentIndicatorClear() {
    document.removeEventListener("mPage-1", arguments.callee);
    let rcLbl = x0(".m_trans_bbl");
    let rcText2 = x0(".m_rtrans_l2");
    if (rcLbl) {
        rcLbl.style.display = "";
    }
    if (rcText2) {
        rcText2.style.display = "";
    }
}




var iACTmr;
function qTipLoad() {
    head.ready(["qtip"], function () {
        $('[data-tooltip!=""]').qtip({ // Grab all elements with a non-blank data-tooltip attr.
            events: {
                render: function (event, api) {
                    let $el = $(api.elements.target[0]);
                    const fixed = $($el[0]).attr("data-tfixed") || true;
                    if (fixed == "false") {
                        $el.qtip().set({
                            'hide.fixed': false,
                            'hide.delay': 0
                        });
                    }
                }
            },
            content: {
                attr: 'data-tooltip' // Tell qTip2 to look inside this attr for its content
            },
            position: {
                my: 'bottom center',  // Position my top left...
                at: 'top center', // at the bottom right of...
                viewport: $(window)
            },
            style: {
                classes: 'qtip-bootstrap'
            },
            hide: {
                fixed: true,
                delay: 100
            }
        });

        $('[data-fw!=""]').qtip({
            events: {
                render: function (event, api) {
                    let $el = $(api.elements.target[0]);
                    const fixed = $($el[0]).attr("data-tfixed") || true;
                    if (fixed == "false") {
                        $el.qtip().set({
                            'hide.fixed': false,
                            'hide.delay': 0
                        });
                    }
                }
            },
            content: {
                attr: 'data-fw' // Tell qTip2 to look inside this attr for its content
            },
            position: {
                my: 'bottom center',  // Position my top left...
                at: 'top center', // at the bottom right of...
                viewport: $(window)
            },
            style: {
                classes: 'qtip-bootstrap'
            },
            hide: {
                fixed: true,
                delay: 100
            }
        });        

    });
}


function inputNumCheck(x) {
    var input = x;
    var inVal = parseFloat(input.value);
    var max = parseFloat(input.getAttribute("max"));
    var min = parseFloat(input.getAttribute("min"));

    if (input.getAttribute("max")) {
        if (inVal > max) {
            input.value = max;
        }
    }
    if (min) {
        if (inVal < min) {
            input.value = min;
        }
    } 

}

function tableCollapseRow(element, command) {
    if (typeof jQuery != "undefined") {
        let t = "";
        if (typeof event != "undefined") {
            let ev = event;
            if (typeof ev.target == "object") {
                if (typeof ev.target.classList != "undefined") {
                    if (ev.target.classList.contains("gsContextMenu") || ev.target.closest(".gsContextMenu") || ev.target.classList.contains("btn")) {
                        /* prevent collapse if table action button was clicked */
                        return false;
                    }
                }
            }
            t = event.target || "";
        }

        let trig = element || "";
        let com = command || "";
        let pass = true;
        if (t != "" && typeof t == "object") {
            if (t.nodeName == "A") { pass = false;}
        }
        if (trig != "" && pass) {
            if (x0("#TRColTempTR")) {
                x0("#TRColTempTR").remove();
            }
            if (trig.classList.contains("active")) {
                trig.classList.remove("active");
                trig.closest("table").classList.remove("colActive");
                if (com == "next") {
                    let n = trig.nextElementSibling;
                    n.classList.remove("active");
                } else if (com != "" && com != "next") {
                    let n = x("[data-parentid='" + com + "']");
                    n.forEach(function (a) { a.classList.remove("active"); });
                }
                $(window).off("resize.tcolrow");
            } else {
                let tbl = trig.closest("table");
                tbl.querySelectorAll(".active").forEach(function (ele) { ele.classList.remove("active") });
                tbl.classList.add("colActive");
                trig.classList.add("active");
                if (com == "next") {
                    let n = trig.nextElementSibling;
                    n.classList.add("active");
                } else if (com != "" && com != "next") {
                    let n = x("[data-parentid='" + com + "']");
                    n.forEach(function (a) { a.classList.add("active"); });
                } else {
                    let n = trig.nextElementSibling;
                    if (n.getAttribute("onclick") != null || n.getAttribute("onclick") != "") {
                        let newTR = document.createElement("tr");
                        let newTD = document.createElement("td");
                        let colspan = $(tbl).find("th:visible").length || 1;
                        newTR.setAttribute("id", "TRColTempTR");
                        newTR.setAttribute("class", "tempTR active");
                        newTD.setAttribute("id", "TRColTempTD");
                        newTD.setAttribute("class", "tempTD");
                        newTD.setAttribute("colspan", "" + colspan + "");
                        newTR.append(newTD);
                        n.before(newTR);
                        let trcTmp = x0("#TRColTempTD");
                        $(window).off("resize.tcolrow").on("resize.tcolrow", function () {
                            colspan = $(tbl).find("th:visible").length;
                            trcTmp.setAttribute("colspan", colspan);
                        });
                        return newTD
                    } else {
                        n.classList.add("active");
                    }
                }
            }
        }
    }
}

//function mobileHeaderPopulate(element) {
//    let hdr = x0(".main_hdr");
//    if (hdr) {
//        if (hdr.classList.contains("dynamic")) {
//            //hdr.classList.add("dynamic_closing");
//            //hdr.classList.remove("dynamic");
//            //document.body.classList.add("m_tabsSide_closing");
//            //document.body.classList.remove("m_tabsSide_open");
//        } else {
//            document.body.classList.add("m_tabsSide_open");
//            //if (element != null) {
//            //    let dHdr = x(".hdr_dynamic");
//            //    if (dHdr) {
//            //        dHdr.forEach(function (dh) { dh.remove(); });
//            //    }
//            //    let node = document.createElement("DIV");
//            //    node.className = "hdr_dynamic";
//            //    node.innerHTML = '<svg class="icon-angle-down hdr_dynamic_back r90"><use xlink:href="/ui/src/content/icons/icons.svg#icon-angle-down"></use></svg>' + element.innerHTML;
//            //    hdr.appendChild(node);
//            //    node.addEventListener('click', mobileHeaderDynamicClose);
//            //}
//            //setTimeout(function () {
//            //    hdr.classList.add("dynamic");
//            //}, 50);
//        }    
//    }
//}

//function mobileHeaderDynamicClose(event) {
//    event.preventDefault();
//    let hdr = x0(".main_hdr");
//    let dHdr = x0(".hdr_dynamic");
//    hdr.classList.add("dynamic_closing");
//    hdr.classList.remove("dynamic");
//    document.body.classList.add("m_tabsSide_closing");
//    document.body.classList.remove("m_tabsSide_open");

//    window.scrollTo({
//        top: 0,
//        behavior: "instant"
//    });

//    /* close switchtab */
//    let swTabActive = x(".switch_tab.active");
//    let swTabActiveBox = x(".switch_tab_box.active");
//    swTabActive.forEach(function (tb) { tb.classList.remove("active") });
//    localStorage.removeItem("switchTabsClick");

//    setTimeout(function () {
//        document.body.classList.remove("m_tabsSide_closing");
//        hdr.classList.remove("dynamic_closing");
//        dHdr.remove();
//        swTabActiveBox.forEach(function (tbox) { tbox.classList.remove("active") });
//    }, 600);

//    dHdr.removeEventListener('click', mobileHeaderDynamicClose);
//}

document.addEventListener('click', function (e) {
    /* close BS alerts (removed bs scripts, extending this manually) */
    if (e.target && (e.target.matches(Selector.DISMISS) || e.target.closest(Selector.DISMISS))) {
        e.target.closest(".alert").remove();
    }

    /* SWITCH TABS */
    let OverlayBox = x0(".OverlayBox");
    let settingsScreen = window.location.pathname.toLowerCase().startsWith("/settings") || window.location.pathname.toLowerCase().startsWith("/users")|| window.location.pathname.toLowerCase().startsWith("/billing")
    if (!isMobile || (isMobile && ((OverlayBox && !settingsScreen) || (window.innerWidth > 767 && e.target.classList.contains("switch_tab"))))) {
        if (e.target.classList.contains("switch_tab") && !e.target.classList.contains("active")) {
            if (e.target.getAttribute("onclick") || (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0)) {
                if (e.target.getAttribute("onclick") && e.target.getAttribute("onclick").indexOf("switchTabsClick") > -1) { return false; }
                if (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0) { return false; }
            }
            switchTabsClick(e.target);
        }
    } else {
        /* mobile switch tabs dropdown style */
        if (e.target.classList.contains("switch_tab") || e.target.classList.contains("switch_tabs") || (e.target.id && e.target.id == "mobTabsDDClose") || e.target.classList.contains("switch_tab_sub_mobTitle")) {

            if (e.target.getAttribute("onclick") || (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0)) {
                if (e.target.getAttribute("onclick") && e.target.getAttribute("onclick").indexOf("switchTabsClick") > -1) { return false; }
                if (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0) { return false; }
            }

            let tabs = "";
            var isSide = false;
            let target = e.target;
            if (target.classList.contains("switch_tab")) {
                tabs = target.closest(".switch_tabs");
            } else if (target.classList.contains("switch_tabs")) {
                tabs = target;
            } else if (target.classList.contains("switch_tab_sub_mobTitle")) {
                /* mobile accordion sub menus */
                let subID = target.closest(".switch_tab_box").id || "";
                let a = target.closest(".switch_tab_box");
                let parentBox = a.parentNode.closest(".switch_tab_box");
                let parentID = parentBox ? (parentBox.id || "") : "";
                if (parentID != "" && subID != "") {
                    let tabTarget = parentBox.querySelector(".switch_tabs a[data-id='" + parentID + ":" + (subID === "MainContent_divSettingsFees" ? "fee" : subID) + "']");
                    if (tabTarget.classList.contains("active") && a.classList.contains("active")) {
                        /* mobile display of subs is in accordion style, this allows active toggle on click show/hide and is an exception */
                        tabTarget.classList.remove("active");
                        x0("#" + subID).classList.remove("active");
                        window.scrollTo({
                            top: 0,
                            behavior: "instant"
                        });
                        return false;
                    } else {
                        switchTabsClick(tabTarget, "", true);
                        return false;
                    }
                }
                
            }
            head.ready(["jquery"], function () {
                if (tabs) {
                    if (tabs.classList.contains("side")) {
                        isSide = true;
                    }
                }

                jtabs = $(tabs);
                /* show mobile dropdown popover if not side (side is used for settings, etc) */
                if (!isSide) {
                    if (jtabs.hasClass("mobDDActive") || target.id == "mobTabsDDClose") {

                        if (target.nodeName == "A") {
                            if (target.getAttribute("onclick") || (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0)) {
                                if (target.getAttribute("onclick").indexOf("switchTabsClick") > -1) { return false; }
                                if (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0) { return false; }
                            }

                            let jTarget = $(target);
                            let tabIndex = jTarget.index() - 1;

                            switchTabsClick(jTarget.closest(".switch_tabs").children("*:eq(" + tabIndex + ")")[0]);
                        }

                        setTimeout(function () {
                            $(window).unbind("scroll.mobTabsDD");
                            $("#swTabsMobile_dd").remove();
                            $(".mobDDActive").removeClass("mobDDActive");

                        }, 0);
                    } else {
                        e.preventDefault();
                        $(window).bind("scroll.mobTabsDD", function () {
                            $("#swTabsMobile_dd").height(window.innerHeight);
                        });
                        jtabs.addClass("mobDDActive");
                        let tc = jtabs.html();
                        jtabs.append("<div id='swTabsMobile_dd' class='animated fadeIn animated-medium'><div id='swTabsMobile_dd_i' class='animated animated-fast zoomIn'></div></div>");
                        $("#swTabsMobile_dd_i").html("<div id='mobTabsDDClose'></div>" + tc);
                        $("#swTabsMobile_dd_i").find(".switch_tab").addClass("animated fadeIn zoomIn animated-fast");
                        $("#swTabsMobile_dd").height(window.innerHeight);
                    }
                } else {

                    if (e.target.classList.contains("switch_tab")) {
                        if (e.target.getAttribute("onclick") || (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0)) {
                            if (e.target.getAttribute("onclick") && e.target.getAttribute("onclick").indexOf("switchTabsClick") > -1) { return false; }
                            if (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") > -1 && e.target.getAttribute("href").indexOf("javascript:void(0") < 0) { return false; }
                        }
                        /* case where fake tab (direct link) and fake tab button has void 0 on href which will trigger nothing, but tab wasnt triggered correctly to add active class and side slide animation didn't run*/
                        if (isMobile && isSide && !e.target.getAttribute("onclick") && (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(0") > -1)) {
                            let tabBtn = e.target;
                            if (tabBtn.classList.contains("switch_tab") && !tabBtn.classList.contains("active")) {
                                /* open first tab if non are open (can happen if server sending void 0 on tab link that on desktop prevents page reloading on same tab button click) */
                                let tabBox = x(".switch_tab_box");
                                if (tabBox) {
                                    let isActive = false;
                                    for (var i = 0; i < tabBox.length; ++i) {
                                        if (!tabBox[i].parentElement.closest(".switch_tab_box") && tabBox[i].classList.contains("active")) {
                                            isActive = true;
                                            break;
                                        }
                                    }
                                    if (!isActive) {
                                        x(".switch_tab_box")[0].classList.add("active");
                                    }
                                }

                                //mobileHeaderPopulate(tabBtn);
                                goToExtraSlide(tabBtn);
                            }
                        }
                        if (e.target.getAttribute("href") && e.target.getAttribute("href").indexOf("javascript:void(") <= 0) {
                            if (isMobile && e.target.classList.contains('active')) {
                                goToExtraSlide(e.target);
                            } 
                         } else {
                            switchTabsClick(e.target);
                        }
                    }
                }
            });
        }

    }
});

function goToExtraSlide(parentTab) {
    if (typeof goToSlide == "function") {
        let el_pnlExtra = x0("#pnlExtra");
        if (el_pnlExtra && !el_pnlExtra.classList.contains("pg_active")) {
            goToSlide(2, parentTab);
        }
    }

}

/* SWITCH TABS ON LOAD */
document.addEventListener("DOMContentLoaded", function (event) {
    /* precheck for bad storage id */
    if (localStorage.switchTabsClick) {
        let swVal = localStorage.switchTabsClick;
        if (swVal.indexOf("#") > -1) {
            swVal = swVal.split("#")[0];
        }
        if (swVal.indexOf(":") > -1) {
            swVal = swVal.split(":")[0];
        }

        let tab = document.querySelector("[data-id='" + swVal + "']");
        if (!tab || location.hash) {
            localStorage.removeItem("switchTabsClick");
        }
    }



    if (localStorage.switchTabsClick || !!location.hash) {
        let swVal = localStorage.switchTabsClick ? localStorage.switchTabsClick : location.href.match(/\/([a-zA-Z_\-#]+$)/)[1].replace('#', ":");

       /* extract anchor that will scroll the page to and ID element */
        let anchor = "";
        let sub = "";
        if (swVal.indexOf("#") > -1) {
            anchor = swVal.split("#")[1];
            swVal = swVal.split("#")[0];
            localStorage.switchTabsClick = swVal;
        }

        if (swVal.indexOf(":") > -1) {
            sub = swVal.split(":")[1];
            swVal = swVal.split(":")[0];
            localStorage.switchTabsClick = swVal + ":" + sub;
        }

        let tab = document.querySelector("[data-id='" + swVal + "']");
        if ( tab ) {
            
            if (!tab.classList.contains("active")) {
                if (anchor != "") {
                    switchTabsClick(swVal + "#" + anchor);
                } else if (sub != "") {
                    switchTabsClick(swVal + ":" + sub);
                } else {
                    switchTabsClick(swVal);
                }
            } else if (sub != "") {
                switchTabsClick(swVal + ":" + sub);
            }
    
        } else if ( sub ) {
            tab = document.querySelector("[data-id='" + sub + "']");
            if ( tab ) {
                switchTabsClick(tab);
            }
        }
    }

    /* isSide mode check for linked pages that load as a fake tab (switchtab function doesnt run active class is hardcoded for those pages) */
    let swTabSide = x0(".switch_tabs.side");
    if (isMobile && swTabSide) {
        let aParentTab = swTabSide.querySelector(".switch_tab.active");
        let stCompSide = x0(".switch_tabs_component.side > .switch_tabs_content > .switch_tab_box.active");
        if (aParentTab && stCompSide) {
            // CUPERTINO
            head.ready(["jquery"], function () {
                openSettingsPanel()
            });
        }
    }

    /* try opening a first tab box if non open (issue happens on browser back or if there is nothing in storage)*/
    if (!localStorage.switchTabsClick && !isMobile) {
        let comp = x0(".switch_tabs_component");
        if (!comp) { return false; }
        let tabBox = comp.querySelectorAll(".switch_tab_box");
        if (comp && tabBox) {
            let aTB = false;

            for (var i = 0; i < tabBox.length; ++i) {
                if (!tabBox[i].parentElement.closest(".switch_tab_box") && tabBox[i].classList.contains("active")) {
                    aTB = true;
                    break;
                }
            }

            if (!aTB) {
                let dID = tabBox[0].getAttribute("id");
                tabBox[0].classList.add("active");
                if (x0(".switch_tab[data-id=" + dID + "]")) {
                    x0(".switch_tab[data-id=" + dID + "]").classList.add("active");
                }
            }
        }
    }

    /* mobile isside remove active classes on sub tab boxes to collapse all subs */
    if (isMobile && swTabSide) {
        let subComp = x0(".switch_tabs_component.sub");
        if (subComp) {
            let subCompAcTabs = subComp.querySelectorAll(".switch_tab_box");
            if (subCompAcTabs.length > 1) {
                subCompAcTabs.forEach(function (scat) { scat.classList.remove("active") });
            }
        }
    }

});

function switchTabsClick(a, parent, scroll) {
    
    var targetNotString = a && typeof a != "string";
    var sub = "";
    let switchRun = "";
    let p = parent || "";
    var tab = targetNotString ? a : document.querySelector("[data-id='" + ( !!p ? p + ":" : p ) + a + "']");    
    let scr = scroll || "";
    var pTab = !!p ? document.querySelector("[data-id='" + p + "']") : p;
    var isSide = false;
    var tabBox = targetNotString ? a.getAttribute("data-id") : a;
    var anchor = "";

    var tabs = targetNotString ? a.closest(".switch_tabs") : tab ? tab.closest(".switch_tabs") : tab;
    
    if (!tab || tab.getAttribute("disabled") || !tabs) {
        return false;
    }
    
    localStorage.removeItem("switchTabsClick");
    
    var colonSplitter = ":";
    var anchorSplitter = "#";

    function setTabBoxOnSplitting(tab, splitter) {
        tabBox = tab.split(splitter)[0];
    }
    
    function splitTabBoxDataIdAttributebyColon(targetTab) {
        if (targetTab != null && targetTab.indexOf(colonSplitter) > -1) {
            sub = targetTab.split(colonSplitter)[1];
            setTabBoxOnSplitting(targetTab, colonSplitter);
        }
    }

    function splitTabBoxDataIdAttributebyAnchor(targetTab) {
        if (targetTab != null && targetTab.indexOf(anchorSplitter) > -1) {
            anchor = targetTab.split(anchorSplitter)[1];
            setTabBoxOnSplitting(targetTab, anchorSplitter);
        }
    }

    function setSwitchrun(target) {
        if (!target.classList.contains('active')) {
            switchRun = target.dataset.switchrun || switchRun;
        }
    }

    function scrollToAnchor() {
        setTimeout(function () {
            var anchorElement = document.getElementById(anchor);
            if (anchorElement) {
                anchorElement.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }
        }, 300);
    }

    function activateFirstTabIfBlank() {
        if (sub === "") {
            let activeTabBoxComponent = $(component).find(".switch_tab_box.active .switch_tabs_component");
            if (activeTabBoxComponent.length > 0) {
                let contentBoxes = activeTabBoxComponent.find(".switch_tab_box");
                let activeContentBox = activeTabBoxComponent.find(".switch_tab_box.active");
                
                if (isSide && isMobile && activeContentBox.length > 0 && contentBoxes.length > 1) {
                    activeContentBox.removeClass("active");
                }

                if (contentBoxes.length > 0 && activeContentBox.length === 0) {
                    if (isSide && isMobile && contentBoxes.length > 1) {
                        //add additional 
                    } else {
                        contentBoxes.first().addClass("active");
                    }
                }
            }
        }
    }

    function scrollToSubTab() {
        if (scr == true) {
            if (typeof sub != "undefined" && sub != "") {
                let elP = document.getElementById(sub).offsetTop;
                //let headerH = x0(".main_hdr").offsetHeight || 0;
                window.scrollTo({
                    top: elP - 76,
                    behavior: "instant"
                });
            }
        }
    }

    function removeClassActiveOnAllSwitchTabs() {
        tabs.querySelectorAll(".switch_tab.active").forEach((el) => { el.classList.remove("active") });
    }

    function resizeOverlayboxOnClickWithinPopup() {
        var overlaybox = document.querySelector(".OverlayBox");
        if (overlaybox && overlaybox.offsetWidth > 0 && overlaybox.offsetHeight > 0) {
            overlayBox.setsize();
        }
    }
    
    splitTabBoxDataIdAttributebyAnchor(tabBox);
    splitTabBoxDataIdAttributebyColon(tabBox);
    setSwitchrun(targetNotString ? a : tab);

    var component = targetNotString ? a.closest(".switch_tabs_component") : tabs.closest(".switch_tabs_component");
    if (!component) {
        var tbc = document.getElementById(tabBox);
        if (tbc) {
            component = tbc.closest(".switch_tabs_content");
        }
        if (!component) {
            return false;
        }
    }

    localStorage.setItem("switchTabsClick", targetNotString ? tabBox + (sub != "" ? ":" + sub : sub) : (p == "" ? p : p + ":") + a);

    isSide = tabs.classList.contains("side");

    removeClassActiveOnAllSwitchTabs();
    
    if (typeof pTab == "object") {
        pTab.classList.add("active");
    }
    
    tab.classList.add("active");

    head.ready(["jquery"], function () {
        
        let cTab = component.querySelector("#" + tabBox);

        component.querySelectorAll(".switch_tab_box").forEach((el) => {
            const elParentsCount = $(el).parents(".switch_tab_box").length;
            if (elParentsCount <= 0 || !!sub) {
                el.classList.remove("active");
            }
        });

        cTab.classList.add("active");
        
        if (p != "") {
            component.closest(".switch_tabs_component").querySelector("#" + p).classList.add("active");
        }

        /* sub components */
        if (!!sub) {
            let inComp = component.querySelector(".switch_tab_box.active").querySelector(".switch_tabs_component");
            if (inComp) {
                inComp.querySelectorAll(".switch_tab_box").forEach((el) => {
                    el.classList.remove("active");
                });
            }
        }

        activateFirstTabIfBlank();
        
        if (isSide && isMobile) {
            let parentTab = x0("[data-id='" + tabBox + "']");
            /* TEMPORARY SETTINGS SCREEN FIX FOR MOBILE - REMOVE THE WHOLE LOGIC AFTER SVELTE CONVERSION */
            // CUPERTINO
            head.ready(["jquery"], function () {
                openSettingsPanel()
            });
        }

        if (switchRun != "") {
            execute({ dataF: switchRun });
        }

        resizeOverlayboxOnClickWithinPopup();
        
    });

    if (typeof sub != "undefined" && sub != "") {
        switchTabsClick(sub, tabBox, "test");
    }

    scrollToAnchor();

    scrollToSubTab();
}

function openSettingsPanel() {
    let c = "<div class='editModuleBody transfers_ob widget ns no-edge'> <div class='app_pop_wrap'>" +
        "<div class='app_pop_hdr d-none mdb p-r'><a href='javascript:void(0)' class='p-a' onClick='overlayBoxClose(true)'><svg class='icon-angle-down r90 svg-30'><use xlink:href='/ui/src/content/icons/icons.svg#icon-angle-down'></use></svg></a><h2 class='mSleek_title'>Settings</h2></div>" +
        "<div class='app_pop_content p-3'></div>" +
        "</div>" +
        "</div>";
    overlayBox.setup({
        content: c,
        width: 480,
        padding: '0px',
        customclass: "settings",
        mobileSleek: true,
        format: "mobilefull",
        hideX: false,
        onOpen: function () {
            let settingsContent = x0('.Settings_content');
            let cuperPane = x0(".OverlayBox .app_pop_content");
            if (window.location.pathname.toLowerCase().startsWith("/settings")
                || window.location.pathname.toLowerCase().startsWith("/users")
                || window.location.pathname.toLowerCase().startsWith("/billing")) {
                cuperPane.innerHTML = "";
                cuperPane.appendChild(settingsContent);
            }
            overlayBox.setsize();
        },
        onBeforeClose: function () {
            let settingsContent = x0('.Settings_content');
            let setWrp = x0(".Settings_wrp");
            if (window.location.pathname.toLowerCase().startsWith("/settings")
                || window.location.pathname.toLowerCase().startsWith("/users")
                || window.location.pathname.toLowerCase().startsWith("/billing")) {
                //settingsContent.innerHTML = "";
                setWrp.appendChild(settingsContent);
            }
        }
    });
}

function showAddressQR(address, url, displayname) {
    loading ? loading.classList.add("visible") : void 0;
    var dn = "Address Information";
    if (displayname != "") {
        dn = displayname;
    }
    var content = '<div class="editModuleBody widget text-center"><div class="depoQRPopup">' +
        '   <h2>' + dn +'</h2>' +
        '    <div runat="server" id="divQRCode" class="divQRCode"><img id="cQi" src="/api/Site/qrimg?wallet=' + address +'" width="205" height="205"/></div>' +
        '        <div class="qrDepoInfo">' +
        '            <span class="qrDepoInst d-none">' + langdict.gh_hScanDepositToFund +'</span>' +
        '            <span class="qrDepoAddressTtl">' +
        '               <b id="pAddLbl" data-text="Wallet Address">' + langdict.gl_pWalletAddress +'</b>' +
        '               <a href="' + url + '" class="link-icon" target="_blank"><svg class="icon-wallet-money"><use xlink:href="/ui/src/content/icons/icons.svg#icon-wallet-money"></use></svg>' + langdict.gl_ViewBlockchain +'</a>' +
        '            </span>' +
        '            <div class="qrinput_clip_wrp"><input id="divAddress" class="qrDepoAddress mfs70" value="' + address + '" onclick="selectAll()" readonly /><a href="javascript:void(0)" onclick="copyTextToClipboard(this,\'' + address +'\')"><svg class="icon-files"><use xlink:href="/ui/src/content/icons/icons.svg#icon-files"></use></svg></a></div>' +
        '    </div>' +
        '</div></div>' +
        '<div class="editModuleFooter widget"> <a href="/Transactions?w=' + address + '" class="btn btn-primary minw40">' + langdict.gl_AccountActivity + '</a> <a href="javascript:void(0)" onclick="overlayBoxClose()" class="btn btn-danger">' + langdict.gl_Cancel +'</a> </div>';

    overlayBox.setup({
        content: content,
        width: 480,
        padding: '0px',
        customclass: "editModule shpwAddressQR",
        mobileSleek: true,
        hideX: false,
        onOpen: function () {
            loading ? loading.classList.remove("visible") : void 0;
            overlayBox.setsize();
        }
    });

    return false
}

function feeValidateV2(data) {
    head.ready(["jquery"], function () {
        let d1 = "";
        let d2 = "";
        if (typeof data == "object") {
            d1 = data[0] || ""; // response data
            d2 = data[1] || ""; // pass command
        } else {
            d1 = data;
        }

        let hFeeReplenish = "";
        let needed = "";
        let result = "";
        let message = "";
        let pass = "";

        if ((typeof d1.confirmMessage != "undefined" && d1.confirmMessage != "") || d1 == "confirmedMessage") {
            if (d1 == "confirmedMessage") { /* after confirmed recipient continue fee confirmation */
                let s = JSON.parse(localStorage.getItem("confirmMessage"));
                needed = s.needed;
                result = s.result;
                if (typeof s.message != "undefined") {
                    message = s.message;
                }
                pass = s.pass;
                localStorage.removeItem("confirmMessage");
            } else {
                let msg = d1.message || "";
                let cStore = {
                    needed: d1.needed,
                    result: d1.result,
                    message: msg,
                    pass: d2
                }
                localStorage.setItem("confirmMessage", JSON.stringify(cStore));

                popIt("form", "single", 420, langdict.gl_RecipientConfirmation, {
                    icon: "<svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>",
                    text: "<span class='db text-center'>" + d1.confirmMessage + "</span>",
                    footlink: [{ name: langdict.gl_Confirm, onclick: "feeValidateV2(\"confirmedMessage\")" }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }]
                }, "", true);

                return false;
            }
        }

        if (d1 != "confirmedMessage") {
            needed = d1.needed;
            result = d1.result;
            if (typeof d1.message != "undefined") {
                message = d1.message;
            }
            pass = d2;
        }

        hFeeReplenish = document.getElementById("hFeeReplenish");
        hFeeReplenish.value = needed;

        if (result == "success") {
            pa(pass, true);
            return true;
        } else if (result == "fail") {
            if (message != "")
                popIt("message", "danger", 430, langdict.gl_TransferFailed, langdict.ge_transferReqFailed + " " + message);
            else
                popIt("message", "danger", 430, langdict.gl_TransferFailed, langdict.ge_transferReqFailed + ". " + langdict.ge_NotEnoughFunds + ".");
        } else if (result == "confirm") {
            popIt("form", "single", 440, langdict.gl_feeChargeConfirm, {
                icon: "<svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>",
                text: "<span class='db text-center'>" + langdict.gh_hConfirmChargePT1 + " <b>" + formatter(needed) + "</b> " + langdict.gh_hConfirmChargePT2 +"</span>",
                footlink: [{ name: langdict.gl_Confirm, onclick: "pa(\"" + pass + "\", true)" }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }]
            }, "", true);
        }

    });
}



function feeValidate(a) {
    head.ready(["jquery"], function () {

        if (typeof tmpfeeBtn == "undefined") {
            tmpfeeBtn = $("*[onclick^='show2fa']:visible")[0];
        }
        let btnDataset = "";
        let hFeeReplenish = "";
        let needed = "";
        let result = "";

        if ((typeof a.confirmMessage != "undefined" && a.confirmMessage != "") || a == "confirmedMessage") {
            if (a == "confirmedMessage") { /* after confirmed recipient continue fee confirmation */
                let s = JSON.parse(localStorage.getItem("confirmMessage"));
                btnDataset = s.btnDataset;
                needed = s.needed;
                result = s.result;
                localStorage.removeItem("confirmMessage");
            } else {
                let cStore = {
                    btnDataset: $("*[onclick^='show2fa']:visible")[0].dataset,
                    needed: a.needed,
                    result: a.result
                }
                localStorage.setItem("confirmMessage", JSON.stringify(cStore));

                popIt("form", "single", 440, langdict.gl_RecipientConfirmation, {
                    icon: "<svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>",
                    text: "<span class='db text-center'>" + a.confirmMessage + "</span>",
                    footlink: [{ name: langdict.gl_Confirm, onclick: "feeValidate(\"confirmedMessage\")" }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }]
                }, "", true);

                return false;
            }
        }

        if (a != "confirmedMessage") {
            btnDataset = tmpfeeBtn.dataset;
            needed = a.needed;
            result = a.result;
        }

        hFeeReplenish = document.getElementById("hFeeReplenish");
        hFeeReplenish.value = needed;

        if (result == "success") {
            show2fa(tmpfeeBtn, "success");
            return true;
        } else if (result == "fail") {
            if (a.message != "")
                popIt("message", "danger", 430, langdict.gl_TransferFailed, langdict.ge_transferReqFailed + ". " + a.message);
            else
                popIt("message", "danger", 430, langdict.gl_TransferFailed, langdict.ge_transferReqFailed + ". " + langdict.ge_NotEnoughFunds);
        } else if (result == "confirm") {
            popIt("form", "single", 440, langdict.gl_feeChargeConfirm, {
                icon: "<svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg>",
                text: "<span class='db text-center'>" + hConfirmChargePT1 + " <b>" + formatter(needed) + "</b> " + hConfirmChargePT2 + "</span>",
                footlink: [{ name: langdict.gl_Confirm, onclick: "show2fa(\"popItPassObject\")" }, { name: langdict.gl_Cancel, onclick: "close2fa()", class: "btn btn-danger" }],
                passObject: btnDataset
            }, "", true);
        }

        delete tmpfeeBtn;

    });
}

function validateForm(element) {
    let pass = true;
    let countFailPass = 0;
    let frm = "";
    let firstErrorEl = "";
    if (typeof element == "object") {
        frm = element;
    } else {
        frm = x0("#" + element);
        if (!frm) {
            frm = x0("." + element);
        }
    }

    if (frm) {
        let frmFields = frm.querySelectorAll(".req");
        
        if (frmFields) {
            frmFields.forEach(function (req) {
                pass = true;
                if ((req.nodeName == "SELECT" || req.nodeName == "INPUT") && req.value == "" && req.getAttribute("readonly") == null && req.getAttribute("disabled") == null) {
                    req.classList.add("error");
                    let findCM = x0(".gsContextMenu[data-update='" + req.id + "']");
                    if (findCM) {
                        findCM.classList.add("req");
                        findCM.classList.add("error");
                    }
                    pass = false;
                } else if (req.type == "checkbox") { /* if html version checkbox */
                    if (req.parentElement.classList.contains("custom-checkbox")) {
                        pass = false;
                        if (req.checked == true) {
                            req.parentElement.classList.remove("error");
                            pass = true;
                        } else {
                            req.parentElement.classList.add("error");
                        }
                    } else {
                        if (req.checked == true) {
                            req.classList.remove("error");
                            pass = true;
                        } else {
                            req.classList.add("error");
                        }
                    }
                } else if (req.classList.contains("custom-checkbox")) { /* if asp.net version checkbox */
                    let inputs = req.querySelectorAll("input[type='checkbox']");
                    pass = false;
                    inputs.forEach(function (checkbox) {
                        if (checkbox.checked == true) {
                            pass = true;
                        }
                    });
                    if (!pass) {
                        req.classList.add("error");
                    } else {
                        req.classList.remove("error");
                    }
                } else if (req.nodeName == "DIV" && req.getAttribute("data-req") != undefined) { /* non-form elements - like DIVS, etc */
                    if (req.getAttribute("data-req") == "pass") {
                        pass = true;
                        req.classList.remove("error");
                    } else {
                        pass = false;
                        req.classList.add("error");
                    }
                } else if (req.classList.contains("gsContextMenu") && req.getAttribute("data-update") != null) {
                    let gmOrigComp = x0("[id='" + req.getAttribute("data-update") + "']");
                    if (gmOrigComp.value == "") {
                        pass = false;
                        req.classList.add("error");
                    }
                }

                if (pass) {
                    req.classList.remove("error");
                } else {
                    countFailPass += 1;
                }
            });

            if (frm.querySelector(".req.error")) {
                frm.querySelector(".req.error").scrollIntoView({ behavior: 'smooth', block: 'center' });
            }
        }

    }
    if (countFailPass == 0) {
        return true;
    } else {
        return false;
    }
}

/* PROCESS ACTION */
var s2fatmr;
function pa(command, feeCheckPass) {
    clearTimeout(s2fatmr);
    s2fatmr = setTimeout(function () {
        processAction.match(command, feeCheckPass);
    }, 100);
}

var processAction = {
    match: function (command, feeCheckPass) {
        /* FEE Validation if first run */
        if (typeof feeCheckPass == "undefined" || feeCheckPass == null || feeCheckPass == false || feeCheckPass == "") {
            let ob = x0(".OverlayBox");
            let isPopup = true;
            let el_hFee = "";
            if (x0(".txtAmountInvoice") && !ob) {isPopup = false;}
            if (isPopup) {
                el_hFee = x0(".OverlayBox #hFee");
            } else {
                el_hFee = x0(".pageWrap #hFee");
            }
            let hFeeV = "";
            if (el_hFee) {
                hFeeV = el_hFee.value;
            }
            if (hFeeV != "" && hFeeV != "0") {
                let amount = "";
                let fromID = "";
                let toID = "";
                let CoinFrom = "";
                let CoinTo = "";
                let CoinCurrency = "";
                if (isPopup) {
                    amount = x0(".OverlayBox #hTransactionAmount").value;
                    fromID = x0(".OverlayBox #fromID").value;
                    toID = x0(".OverlayBox #toID").value;
                    CoinFrom = x0(".OverlayBox #CoinFrom").value;
                    CoinTo = x0(".OverlayBox #CoinTo").value;
                    CoinCurrency = x0(".OverlayBox #CoinCurrency").value;
                } else {
                    amount = x0(".pageWrap #hTransactionAmount").value;
                    fromID = x0(".pageWrap #fromID").value;
                    toID = x0(".pageWrap #toID").value;
                    CoinFrom = x0(".pageWrap #CoinFrom").value;
                    CoinTo = x0(".pageWrap #CoinTo").value;
                    CoinCurrency = x0(".pageWrap #CoinCurrency").value;
                }
                let hProfileID = document.getElementById("hProfileID");
                let profID = "";
                if (hProfileID) {
                    profID = hProfileID.value;
                }
                executePost({
                    send: [{ action: "availableFee" }],
                    data: "fees=" + hFeeV + "&amount=" + amount + "&fromID=" + fromID + "&toID=" + toID + "&CoinFrom=" + CoinFrom + "&CoinTo=" + CoinTo + "&CoinCurrency=" + CoinCurrency + "&hProfileID=" + profID,
                    success: [{ "feeValidateV2": "data, "+ command +"" }]
                });
                return false;
            }
        }

        /* COMMAND PROCESS -- ADD NEW SCREENS HERE */
        switch (command) {
            case "quickpay":

                let proceedBtn = x0("[onclick='pa(\"quickpay\")']");
                if (proceedBtn && proceedBtn.classList.contains("disabled")) {
                    return false;
                }

                processAction.setup({
                    action: "transferInitiateQuickPay",
                    precheck: "frmEditQP",
                    form: "frmEditQP",
                    execute: "paymentConfirmation",
                    executeArg: "data"
                });
                break;

            case "invoicepay":
                processAction.setup({
                    action: "transferInitiate",
                    form: "page", // page/master main form
                    execute: "paymentConfirmation",
                    executeArg: "data"
                });
                break;

            case "transfer":
                processAction.setup({
                    action: "walletStartTransfer",
                    precheck: "frmEdit",
                    form: "frmEdit",
                    execute: "confirmTransfer"
                });
                break;

            case "fundcard":
                processAction.setup({
                    action: "walletInitiateFundCard",
                    precheck: "frmEdit",
                    form: "frmEdit",
                    execute: "confirmTransfer"
                });
                break;

            case "creategc":
                processAction.setup({
                    action: "giftCardInititate",
                    precheck: "frmEdit",
                    form: "frmEdit",
                    execute: "confirmGC"
                });
                break;

            case "accountsexport":
                processAction.setup({
                    action: "accountsExport",
                    id: [{ "wid": feeCheckPass}], // can be a string or object
                    execute: "confirmExport",
                    executeArg: "data"
                });
                break;

            case "resetq":
                processAction.setup({
                    action: "usersResetQuestions",
                    execute: "confirmResetQ"
                });
                break;
            case "reset2fa":
                processAction.setup({
                    action: "usersReset2fa",
                    id: "-1",
                    execute: "confirmReset2fa"
                });
                break;
            case "resetpass":
                let po = x0("#txtPassOld").value || "";
                let pn = x0("#txtPassNew").value || "" ;
                let pc = x0("#txtPassConfirm").value || "";
                processAction.setup({
                    action: "usersPassword",
                    id: [{ "txtPasswordOld": po, "txtPassword": pn, "txtPasswordC": pc, "id": -1  }],
                    precheck: "rstPass",
                    execute: "genericReturn",
                    executeArg: "data"
                });
                break;
            case "resetpin":
                let pino = x0("#txtPinOld").value || "";
                let pinn = x0("#txtPinNew").value || "";
                let pinc = x0("#txtPinConfirm").value || "";

                processAction.setup({
                    action: "usersResetPin",
                    id: [{ "txtPinOld": pino }, { "txtPinNew": pinn }, {"txtPinConfirm": pinc }],
                    precheck: "rstPin",
                    execute: "genericReturn",
                    executeArg: "data"
                });
                break;
            case "changenotify":
                let notifyObj = [];
                let cbs = x0(".divNotify").querySelectorAll("input[type='checkbox']");
                cbs.forEach(function (c) {
                    if (!c.disabled) {
                        let obj = {};
                        let val = 0;
                        if (c.checked) { val = 1; }
                        obj[c.id] = val;
                        notifyObj.push(obj);
                    }
                });
                processAction.setup({
                    action: "usersSaveNotifications",
                    id: notifyObj,
                    execute: "genericReturn",
                    executeArg: "data"
                });
                break;
        }
    }, setup: function (options) {
        processActionSettings = $.extend({
            action: "",
            precheck: "",
            form: "",
            execute: "",
            executeArg: "",
            id: ""
        }, options);

        loading ? loading.classList.add("visible") : void 0;

        /* ///// PRECHECK ////// */
        if (processActionSettings.precheck != "") {
            let frm = $("#" + processActionSettings.precheck);
            if (frm.length <= 0) {
                frm = $("." + processActionSettings.precheck);
            }
            if (frm.length > 0) {
                let frmFields = frm.find(".req");
                let pass = true;
                frmFields.each(function () {
                    let f = $(this);
                    let fjs = f[0];
                    let fnt = fjs.nodeName;
                    if (fnt == "INPUT") {
                        if (fjs.id == "txtAmount" || fjs.classList.contains("txtAmount") || fjs.id == "txtAmountInvoice" || fjs.classList.contains("txtAmountInvoice")) {
                            // is one of the amounts boxes
                            if (fjs.value == "" || (typeof parseFloat(fjs.value) == "number") && parseFloat(fjs.value) == 0) {
                                f.addClass("error");
                                pass = false;
                                eventListeners(f[0], "error");
                            }
                        }
                        else if (f.val() == "" && !f[0].disabled) {
                            f.addClass("error");
                            pass = false;
                            eventListeners(f[0], "error");
                        }
                    } else if (fnt == "SELECT" && !f[0].disabled) {
                        let fSelOpt = f[0].options[f[0].selectedIndex];
                        if (fSelOpt) {
                            let valAttr = fSelOpt.getAttribute("value") || "";
                            if (valAttr == "" || valAttr == "0" || valAttr == 0) {
                                f.addClass("error");
                                if (!f.is("visible")) {
                                    let fID = f.attr("ID");
                                    // also check for alternative dropdown (gscontextmenu) and mark error
                                    let alterDD = x0("[data-update='" + fID + "']");
                                    if (alterDD) {
                                        alterDD.classList.add("req");
                                        alterDD.classList.add("error");
                                    }
                                }
                                eventListeners(f[0], "error");
                                pass = false;
                            }  
                        }
                    }
                });

                if (!pass) {
                    loading ? loading.classList.remove("visible") : void 0;
                    return false;
                }
            }
        }
        /* ///// END PRECHECK ///// */
        
        /* ///// ACTION ///// */
        if (processActionSettings.action != "") {
            var valData = "";

            if (processActionSettings.form != "") {
                var validateO = "";
                if (processActionSettings.form == "page") {
                    validateO = $("form");
                } else {
                    validateO = $("#" + processActionSettings.form);
                    if (validateO.length <= 0) {
                        validateO = $("." + processActionSettings.form);
                    }
                }
                if (validateO.length > 0) {
                    if (validateO[0].tagName == "FORM") {
                        valData = validateO.serialize();
                    }
                }
            }

            if (processActionSettings.id != "") {
                if (typeof processActionSettings.id == "object") {

                    processActionSettings.id.forEach(function (a) {
                        let key = Object.keys(a)[0] || "id";
                        let value = a[key];
                        
                        if (valData == "") {
                            valData = key + "=" + value;
                        } else {
                            valData += "&" + key + "=" + value;
                        }

                    });
                    
                } else {
                    if (valData == "") {
                        valData = processActionSettings.id;
                    } else {
                        valData += "&" + processActionSettings.id;
                    }
                }
            }

            $.ajax({
                type: "POST",
                url: "/api/Site/" + processActionSettings.action,
                data: valData,
                success: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    genericReturn(data);
                },
                error: function (data) {
                    loading ? loading.classList.remove("visible") : void 0;
                    paErrorResponse(data, this);
                }
            });
        }
        /* ///// END ACTION ///// */
    }
}

function paErrorResponse(data, ajax, pass) {
    let response = data.responseJSON || "";
    let pValidatePass = pass || "";
    if (typeof ajax != "undefined" || ajax != null) {
        paEResStoreAjax = ajax;
    }

    ajaxErrorHide();

    if (typeof response == "object") {

        if (typeof response.length != "undefined") {
            for (let i = 0; i < response.length; i++) {

                let eType = response[i].ID || "";
                let value1 = response[i].Value || "";
                let value2 = response[i].Value2 || "";
                let value3 = response[i].Value3 || "";
                let value4 = response[i].Value4 || "";
                let eMessage = response[i].Message || "";

                if (eType == "critical") {
                    ajaxErrorMulti(value1, false);
                    break;
                    // break to show error on that popup because new validation popup would reset the html and hide error box
                } else if (eType == "validation") {
                    let ex1 = "";
                    let ex2 = "";
                    let closeOrigPopup = false;
                    if (pValidatePass == "") {
                        ex1 = processActionSettings.execute;
                        ex2 = processActionSettings.executeArg;
                    } else {
                        ex1 = "";
                        ex2 = "";
                        closeOrigPopup = true;
                    }
                    
                    show2faPopup.setup({
                        header: value2,
                        fields: value1,
                        passObject: paEResStoreAjax,
                        execute: ex1,
                        executeArg: ex2,
                        closeOriginalPopup: closeOrigPopup
                    });
                } else {
                    ajaxErrorMulti(value1, false);
                    break;
                }


            }
        } else {
            let eMessage = response.Message || "";
            if (eMessage != "") {
                ajaxErrorMulti(response.Message, true);
            }
        }
    }
    return false;
}

/* TRANSFERS CALCULATIONS - ESTIMATES */
var transCalcTmr;
var serverTimer = 800;
function tc(command, event, element) {
    let e1 = event || "";
    let e2 = element || "";
    transfersCalculate.match(command, e1, e2);
    //clearTimeout(transCalcTmr);
    //transCalcTmr = setTimeout(function () {
        
    //}, 100);
}

var calcRunning = 0;
var transfersCalculate = {
    match: function (command, event, element) {
        if (typeof event != "undefined" && event.type == "change") { return false; } //prevent input blur to retrigger this function
        var reFocusInput = true;
        var isSwitch = false;
        let ob = x0(".OverlayBox");
        let isPopup = true;
        if (x0(".txtAmountInvoice") && !ob) {
            isPopup = false;
        }
        let el_fromID = "";
        let el_toID = "";
        let AMOUNT = "";
        let CoinFromV = "";
        let el_coinFrom = "";
        let el_coinTo = "";
        let CoinToV = "";
        let el_cboCurrency = "";
        let el_CoinCurrency = "";
        let el_hProfileID = "";
        let el_hProfileIDV = "";
        let el_error = "";
        let el_hFeeType = "";
        let proceedBtn = x0("[onclick='pa(\"quickpay\")']");

        if (isPopup) {
            el_fromID = x0(".OverlayBox #fromID");
            el_toID = x0(".OverlayBox #toID");
            AMOUNT = x0(".OverlayBox #txtAmount");
            el_coinTo = x0(".OverlayBox #CoinTo");
            CoinToV = x0(".OverlayBox #CoinTo").value;
            el_coinFrom = x0(".OverlayBox #CoinFrom");
            CoinFromV = x0(".OverlayBox #CoinFrom").value;
            el_cboCurrency = x0(".OverlayBox #cboCurrency");
            el_CoinCurrency = x0(".OverlayBox #CoinCurrency");
            el_hProfileID = x0(".OverlayBox #hProfileID");
            el_error = x0(".OverlayBox .popupError");
            el_hFeeType = x0(".OverlayBox #hFeeType");
        } else {
            el_fromID = x0(".pageWrap #fromID");
            el_toID = x0(".pageWrap #toID");
            AMOUNT = x0(".pageWrap .txtAmountInvoice");
            el_coinTo = x0(".pageWrap #CoinTo");
            CoinToV = x0(".pageWrap #CoinTo").value;
            el_coinFrom = x0(".pageWrap #CoinFrom");
            CoinFromV = x0(".pageWrap #CoinFrom").value;
            el_cboCurrency = x0(".pageWrap #cboCurrency");
            el_CoinCurrency = x0(".pageWrap #CoinCurrency");
            el_hProfileID = x0(".pageWrap #hProfileID");
            el_error = x0(".pageWrap .divError");
            el_hFeeType = x0(".pageWrap #hFeeType");
        }

        if (el_error && command != "loading" && command != "resetEstimate") {
            el_error.style.display = "none";
            
            if (proceedBtn) {
                proceedBtn.classList.remove("disabled");
            }
        }

        if (el_hProfileID) {
            el_hProfileIDV = el_hProfileID.value;
        }

        let assetDDItems = "";
        let assetArray = "";
        let assetDD = x0("[data-update='cboCurrency']");
        let hSendType = x0("#hSendType").value || "1";
        let transfers_sendFiat = x0(".transfers_send_est_fiat");
        let transfers_sendCoin = x0(".transfers_send_est_coin");
        let transfers_receiveFiat = x0(".transfers_receive_est_fiat");
        let transfers_receiveCoin = x0(".transfers_receive_est_coin");
        let transfers_send_fee = x0(".transfers_send_fee");
        let transfers_receive_fee = x0(".transfers_receive_fee");

        let dataDecimals = "2";

        if (isMobile) {
            reFocusInput = false;
            if (event instanceof KeyboardEvent) {
                reFocusInput = true;
            }
        }

        if (event == "switch") {
            isSwitch = true;
        }

        /* COMMAND PROCESS -- ADD NEW SCREENS HERE */
        switch (command) {
            case "transferfunds":
                transfersCalculate.setup({
                    action: "walletCalcTransferAmount",
                    precheck: "",
                    form: "frmEdit",
                    execute: "tcPopulate",
                    executeArg: "data",
                    isSwitch: isSwitch,
                    event: event,
                    reFocusInput: reFocusInput,
                    element: element
                });
                break;
            case "paybill":
                transfersCalculate.setup({
                    action: "transferTransferETA",
                    precheck: "",
                    form: "frmEditQP",
                    execute: "tcPopulate",
                    executeArg: "data",
                    isSwitch: isSwitch,
                    event: event,
                    reFocusInput: reFocusInput,
                    element: element
                });
                break;

            case "giftcard":
                transfersCalculate.setup({
                    action: "giftCardGetFees",
                    precheck: "",
                    form: "frmEdit",
                    execute: "tcPopulate",
                    executeArg: "data",
                    isSwitch: isSwitch,
                    event: event,
                    reFocusInput: reFocusInput,
                    element: element
                });
                break;

            case "fromaccount":
                let cboFrom = x0("#cboFrom");
                var cboFromSelected = cboFrom.options[cboFrom.selectedIndex];
                // Update Server Fields

                el_coinFrom.value = cboFromSelected.getAttribute("data-asset");
                el_fromID.value = cboFromSelected.value;
                tc("clearamount");
                tc("matchassets", "switch", "fromaccount");
                tc("setmaximums");
                tc("enableform");

                break;

            case "toaccount":
                let cboTo = x0("#cboTo");
                let cboToSelected = cboTo.options[cboTo.selectedIndex];
                let viewOnly = cboToSelected.getAttribute("data-view");
                let voWarn = x0(".viewOnlyWarning");
                // Update Server Fields
                el_coinTo.value = cboToSelected.getAttribute("data-asset");
                el_toID.value = cboToSelected.value;

                // transfer into read only wallet warning
                if (voWarn) {
                    if (viewOnly == "view") {
                        voWarn.classList.remove("dn");
                        voWarn.classList.add("df");
                    } else {
                        voWarn.classList.remove("df");
                        voWarn.classList.add("dn");
                    }
                }

                tc("clearamount");
                tc("matchassets", "switch", "toaccount");
                tc("setmaximums");
                tc("enableform");

                if (ob) {
                    overlayBox.resize();
                    overlayBox.setsize();
                }

                break;

            case "clearamount":
                if (!AMOUNT) { AMOUNT = x0(".txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0("#txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0(".txtAmountInvoice"); }
                if (!AMOUNT) { AMOUNT = x0("input[onkeyup^='tc']"); }
                if (AMOUNT) {
                    AMOUNT.value = "";
                    AMOUNT.setAttribute("data-val", "");
                }

                let el_hPrefill = x0("#hPrefill");
                if (el_hPrefill) {
                    el_hPrefill.value = "";
                }

                break;

            case "matchassets":
                // match available assets
                assetDDItems = assetDD.querySelectorAll(".gs_cm_item");
                assetArray = [CoinFromV, CoinToV, hCryptoDefault, currencyAbbr];
                hSendType = x0("#hSendType").value || "1";
                let avAssetsList = [];
                let activeAsset = "";
                assetDDItems.forEach(function (asset) {
                    let assetType = asset.getAttribute("data-assettype");
                    var assetV = asset.getAttribute("value");
                    if (assetArray.includes(assetV)) {
                        if ((assetType == "fiat" && hSendType == "2") ||
                            (hSendType == "1" && assetType == "fiat" && assetV == currencyAbbr && (CoinFromV == hCryptoDefault || CoinToV == hCryptoDefault))) {
                            asset.style.display = "none";
                        } else {
                            asset.style.display = "";
                            avAssetsList.push(assetV)
                        }
                    } else {
                        asset.style.display = "none";
                    }
                });

                /* remove crypto coin when fiat default 1:1 to crypto */
                if (avAssetsList.includes(currencyAbbr) && avAssetsList.includes(hCryptoDefault)) {
                    assetDDItems.forEach(function (asset) {
                        var assetV = asset.getAttribute("value");
                        if (assetV == hCryptoDefault) {
                            asset.style.display = "none";
                        }
                    });
                }

                /* clear bad asset from previous selected accounts if not in the new list of assets */
                if (!avAssetsList.includes(el_cboCurrency.value)) {
                    let firstAsset = assetDD.querySelector(".gs_cm_item[value='" + CoinFromV + "']");
                    if (firstAsset) {
                        el_cboCurrency.value = CoinFromV;
                        if (assetDD.children[0]) {
                            assetDD.children[0].innerText = CoinFromV;
                        }
                        if (el_CoinCurrency) {
                            el_CoinCurrency.value = CoinFromV;
                        }
                        tc("transferfunds", "switch", firstAsset);
                    }
                }

                /* default asset to TO account if receiving method */
                if (hSendType == "2" && CoinToV != "") {
                    if (el_cboCurrency) {
                        el_cboCurrency.value = CoinToV;
                        updateContextMenu(el_cboCurrency.id, el_cboCurrency.value)
                    }
                    if (el_CoinCurrency) {
                        el_CoinCurrency.value = CoinToV;
                        updateContextMenu(el_CoinCurrency.id, el_CoinCurrency.value)
                    }
                    // populate dataDecimals to be applied to cboCurrency for later rounding
                    if (CoinToV != "") {
                        activeAsset = assetDD.querySelector(".gs_cm_item[value='" + CoinToV + "']");
                        if (activeAsset) {
                            dataDecimals = activeAsset.getAttribute("data-decimals");
                        }
                    }
                } else if (hSendType == "1" && CoinFromV != "") {
                    if (el_cboCurrency) {
                        el_cboCurrency.value = CoinFromV;
                        updateContextMenu(el_cboCurrency.id, el_cboCurrency.value)
                    }
                    if (el_CoinCurrency) {
                        el_CoinCurrency.value = CoinFromV;
                        updateContextMenu(el_CoinCurrency.id, el_CoinCurrency.value)
                    }
                    // populate dataDecimals to be applied to cboCurrency for later rounding
                    if (CoinFromV != "") {
                        activeAsset = assetDD.querySelector(".gs_cm_item[value='" + CoinFromV + "']");
                        if (activeAsset) {
                            dataDecimals = activeAsset.getAttribute("data-decimals");
                        }
                    }
                }
                if (el_cboCurrency) {
                    el_cboCurrency.setAttribute("data-decimals", dataDecimals);
                }

                /* include/exclude compatible accounts */
                /* types:    IncomeWallet = 1
                            StorageWallet = 2
                            InterestWalet = 3
                            Bank = 4
                            Exchange = 5
                            DebitCard = 6
                */
                let fID = el_fromID.value || "";
                let tID = el_toID.value || "";

                /* hide selected fromID item from toID dropdown */
                let xTo = x0(".gsContextMenu[data-update='cboTo']");
                if (xTo) {
                    let xFrom = x0(".gsContextMenu[data-update='cboFrom']");
                    let xToItems = xTo.querySelectorAll(".gs_cm_item");
                    let xFromItems = xFrom.querySelectorAll(".gs_cm_item");

                    let el_cboFrom = x0("#cboFrom");
                    let cboFromSelected2 = el_cboFrom.options[el_cboFrom.selectedIndex];
                    let selType = cboFromSelected2.getAttribute("data-type");

                    xToItems.forEach(function (xToI) {
                        let xType = xToI.getAttribute("data-type");
                        if (selType == "3") {
                            if (xType == "1" || xType == "2") {
                                xToI.style.display = "";
                            } else {
                                xToI.style.display = "none";
                            }
                        } else {
                            if ((selType != "1" && selType != "2") && xType == "3") {
                                xToI.style.display = "none";
                            } else {
                                xToI.style.display = "";
                            }
                        }
                    });

                    xFromItems.forEach(function (xFromI) {
                        xFromI.style.display = "";
                    });

                    /* clear toID selected dropdown if previosuly selected */
                    if (element == "fromaccount" || (fID != "" && fID != "0" && tID == "")) {

                        let el_cboTo = x0("#cboTo");
                        let cboToSelected2 = el_cboTo.options[el_cboTo.selectedIndex];
                        let selTypeTo = cboToSelected2.getAttribute("data-type");

                        if (xTo) {
                            let xToItem = xTo.querySelector(".gs_cm_item[value='" + fID + "']");
                            if (xToItem) { xToItem.style.display = "none" }
                        }
                        if (fID == tID) {
                            el_toID.value = "";
                            xTo.querySelector(".gs_cm_item.active").classList.remove("active");
                            xTo.querySelector("span[data-label]").innerHTML = hClean(xTo.querySelector("span[data-label]").getAttribute("data-label"));
                        } else if (selTypeTo == "3" && selType != "1" && selType != "2") {
                            el_cboTo.value = "";
                            xTo.querySelector(".gs_cm_item.active").classList.remove("active");
                            xTo.querySelector("span[data-label]").innerHTML = hClean(xTo.querySelector("span[data-label]").getAttribute("data-label"));
                        }
                    } else if (element == "toaccount") {
                        //if (xFrom) {
                        //    let xFromItem = xFrom.querySelector(".gs_cm_item[value='" + tID + "']");
                        //    if (xFromItem) { xFromItem.style.display = "none" }
                        //}
                    
                        if (fID == tID) {
                            el_fromID.value = "";
                            xFrom.querySelector(".gs_cm_item.active").classList.remove("active");
                            xFrom.querySelector("span[data-label]").innerHTML = hClean(xFrom.querySelector("span[data-label]").getAttribute("data-label"));
                        }
                    }           
                }


                break;
            case "sendamounttype":
                assetDDItems = assetDD.querySelectorAll(".gs_cm_item");
                hSendType = x0("#hSendType").value || "1";
                assetArray = [CoinFromV, CoinToV, hCryptoDefault, currencyAbbr];
                let transferFunds_afill = x0(".transferFunds_afill");
                if (transferFunds_afill) {
                    if (hSendType == 1) {
                        transferFunds_afill.style.display = "";
                    } else {
                        transferFunds_afill.style.display = "none";
                    }
                }

                tc("clearamount");
                tc("resetEstimate");
                tc("matchassets");
                break;

            case "resetEstimate":
                let hfee = x("#hFee");
                let hTransactionAmount = x("#hTransactionAmount");
                hfee.forEach(function (hfe) { hfe.value = "0"; });
                hTransactionAmount.forEach(function (hta) { hta.value = "0"; });

                if (el_hFeeType) {
                    el_hFeeType.value = "";
                }

                if (transfers_sendFiat) { transfers_sendFiat.innerText = "0.00"; }
                if (transfers_sendCoin) { transfers_sendCoin.innerText = "0.00"; transfers_sendCoin.style.display = "none";}
                if (transfers_receiveFiat) { transfers_receiveFiat.innerText = "0.00"; }
                if (transfers_receiveCoin) { transfers_receiveCoin.innerText = "0.00"; transfers_receiveCoin.style.display = "none"; }
                if (transfers_send_fee) { transfers_send_fee.innerText = "--"; transfers_send_fee.style.display = "none"; }
                if (transfers_receive_fee) { transfers_receive_fee.innerText = "--"; transfers_receive_fee.style.display = "none"; }
                break;

            case "setmaximums":
                if (!AMOUNT) { AMOUNT = x0(".txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0("#txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0(".txtAmountInvoice"); }
                if (!AMOUNT) { AMOUNT = x0("input[onkeyup^='tc']"); }
                if (AMOUNT) {
                    let cboCV = el_cboCurrency.value;
                    let fIDV = el_fromID.value;
                    let aToID = el_toID.value;
                    if (aToID == "") { aToID = fIDV; }
                    let vCoinFrom = el_coinFrom.value;
                    if (vCoinFrom.indexOf("-") > -1) {
                        vCoinFrom = vCoinFrom.split("-")[0];
                    }

                    let hprofID = "";
                    if (el_hProfileID) {
                        hprofID = el_hProfileID.value;
                        aToID = ""; // cboTo pass to pay bill and others blank because to dropdown doesn't exist, instead hProfileID needs to be passed
                    }

                    if (vCoinFrom.toLowerCase() == "btc" || vCoinFrom.toLowerCase() == "eth") {
                        x(".caseDust").forEach(function (cd) {
                            cd.classList.add("dib-i");
                        });
                        let c100 = x0(".case100");
                        if (c100)
                            c100.classList.add("dn-i");
                    } else {
                        x(".caseDust").forEach(function (cd) {
                            cd.classList.remove("dib-i");
                        });
                        let c100 = x0(".case100");
                        if (c100)
                            c100.classList.remove("dn-i");
                    }

                    if (cboCV != "" && fIDV != "" && el_toID.value != "") {
                        $.ajax({
                            type: "POST",
                            url: "/api/Site/walletCalcTransferAmount",
                            data: "cboCurrency=" + cboCV + "&cboFrom=" + fIDV + "&cboTo=" + aToID + "&hProfileID=" + hprofID,
                            success: function (data) {
                                let dMax = data["maxCoinCurrency"] || "";
                                if (dMax != "") {
                                    AMOUNT.setAttribute("data-max", dMax);
                                }                                
                            },
                            error: function (data) {
                            },
                            beforeSend: function () {
                                calcRunning += 1;
                                tc("loading", true);
                            },
                            complete: function (cstat) {
                                calcRunning -= 1;
                                tc("loading", false);
                            }
                        });
                    }

                }                
                break;

            case "fillamount":
                passAmount = event;
                if (!AMOUNT) { AMOUNT = x0(".txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0("#txtAmount"); }
                if (!AMOUNT) { AMOUNT = x0(".txtAmountInvoice"); }
                if (!AMOUNT) { AMOUNT = x0("input[onkeyup^='tc']"); }
                if (AMOUNT) {
                    let cboCV = el_cboCurrency.value;
                    let fIDV = el_fromID.value;
                    let aToID = el_toID.value;
                    if (aToID == "") { aToID = fIDV; }

                    let hprofID = "";
                    if (el_hProfileID) {
                        hprofID = el_hProfileID.value;
                        aToID = "";
                    }

                    let el_hPrefill = x0("#hPrefill");
                    if (el_hPrefill) {
                        // -100 indicates DUSTING. Only in this case we fill hprefill field to let server know it's a 100% dust, otherwise keep blank and it uses amount box
                        if (passAmount == "-100") {
                            el_hPrefill.value = "100";
                        }
                        //else {
                        //    el_hPrefill.value = "";
                        //}
                    }

                    $.ajax({
                        type: "POST",
                        url: "/api/Site/walletCalcTransferAmount",
                        data: "cboCurrency=" + cboCV + "&cboFrom=" + fIDV + "&cboTo=" + aToID + "&hProfileID=" + hprofID + "&hPrefill=" + passAmount ,
                        success: function (data) {
                            let dMax = data["maxCoinCurrency"] || "";
                            let dLength = el_cboCurrency.getAttribute("data-decimals") || 8;
                            if (dMax != "" && passAmount) {
                                if (passAmount == "-100") { // DUST type, abs number to +100 so calculation is positive and server will still get -100 for dusting purposes
                                    passAmount = "100";
                                    dMax = data["totalCoinCurrency"] || "";
                                }
                                let number = dMax * parseInt(passAmount) / 100
                                AMOUNT.value = Math.fixRounding(number, dLength);
                                AMOUNT.setAttribute("data-prefill", "true");
                                let newEvent = new Event('input');
                                AMOUNT.dispatchEvent(newEvent);
                            }
                        },
                        error: function (data) {
                        },
                        beforeSend: function () {
                            calcRunning += 1;
                            tc("loading", true);
                        },
                        complete: function (cstat) {
                            calcRunning -= 1;
                            tc("loading", false);

                        }
                    });
                }            
                break;

            case "enableform":
                let appContent = x0(".app_pop_content");
                let disFields = appContent.querySelectorAll(".disabled");
                if (el_toID && el_fromID) {
                    if (el_toID.value != "" && el_fromID.value != "") {
                        disFields.forEach(function (dis) {
                            dis.classList.remove("disabled");
                        });
                    }
                } else {
                    disFields.forEach(function (dis) {
                        dis.classList.remove("disabled");
                    });
                }
                break;

            case "preventcontinue":
                if (proceedBtn) {
                    proceedBtn.classList.add("disabled");
                }
                break;

            case "destintionaddress":
                let el_hNetwork = x0(".OverlayBox #hNetwork");
                if (el_hNetwork) el_hNetwork.value = "";
                transfersCalculate.setup({
                    action: "transferTransferETA",
                    precheck: "",
                    form: "frmEditQP",
                    execute: "tcPopulate",
                    executeArg: "data",
                    event: event,
                    error: "preventcontinue",
                    errorElement: "txtToAddress",
                    reFocusInput: reFocusInput,
                    element: element
                });

                break;

            case "loading":
                let flag = event;

                if (flag != "full") {
                    if (element == "") {
                        txtAmountWrap = x0(".txtAmountWrap");
                    } else {
                        if (flag == true) {
                            wrap(element, "span", "destAddrTmpW", "db w100");
                        }
                        txtAmountWrap = x0("#destAddrTmpW");
                    }
                }

                if (flag == true) {
                    txtAmountWrap ? txtAmountWrap.classList.add("inlineLoading") : void 0;
                    body.classList.add("pc");
                } else if (flag == "full") {
                    loading ? loading.classList.add("visible") : void 0;
                    body.classList.add("pc");
                } else if (flag == false && calcRunning <= 0) {
                    txtAmountWrap ? txtAmountWrap.classList.remove("inlineLoading") : void 0;
                    loading ? loading.classList.remove("visible") : void 0;
                    //body.classList.remove("pca");
                    body.classList.remove("pc");

                    let tmp = x0("#destAddrTmpW");
                    if (tmp) {
                        unwrap(tmp);
                    }

                    if (AMOUNT.value == "" || AMOUNT.value == "0" || el_fromID.value == "" || (el_toID.value == "" && el_hProfileIDV == "") || el_fromID.value == el_toID.value) {
                        AMOUNT.setAttribute("data-val", "") // clear previous AMOUNT amount
                        tc("resetEstimate");
                        return false; el_toID
                    }

                }
                break;
        }
    }, setup: function (options) {
        tcSettings = $.extend({
            action: "",
            precheck: "",
            form: "",
            execute: "",
            executeArg: "",
            isSwitch: false,
            event: "",
            reFocusInput: true,
            element: "",
            error: "",
            errorElement: ""
        }, options);
        
        let AMOUNT = "";
        if (!AMOUNT) { AMOUNT = x0("#txtAmount"); }
        if (!AMOUNT) { AMOUNT = x0(".txtAmount"); }
        if (!AMOUNT) { AMOUNT = x0(".txtAmountInvoice"); }
        if (!AMOUNT) { return false; }


        let ob = x0(".OverlayBox");
        let isPopup = true;
        if (x0(".txtAmountInvoice") && !ob) {
            isPopup = false;
        }
        let el_fromID = "";
        let el_toID = "";
        let CoinFromV = "";
        let el_coinTo = "";
        let CoinToV = "";
        let el_cboCurrency = "";
        let el_CoinCurrency = "";
        if (isPopup) {
            el_fromID = x0(".OverlayBox #fromID");
            el_toID = x0(".OverlayBox #toID");
            AMOUNT = x0(".OverlayBox #txtAmount");
            CoinFromV = x0(".OverlayBox #CoinFrom").value;
            el_coinTo = x0(".OverlayBox #CoinTo");
            CoinToV = x0(".OverlayBox #CoinTo").value;
            el_cboCurrency = x0(".OverlayBox #cboCurrency");
            el_CoinCurrency = x0(".OverlayBox #CoinCurrency");
        } else {
            el_fromID = x0(".pageWrap #fromID");
            el_toID = x0(".pageWrap #toID");
            AMOUNT = x0(".pageWrap .txtAmountInvoice");
            CoinFromV = x0(".pageWrap #CoinFrom").value;
            el_coinTo = x0(".pageWrap #CoinTo");
            CoinToV = x0(".pageWrap #CoinTo").value;
            el_cboCurrency = x0(".pageWrap #cboCurrency");
            el_CoinCurrency = x0(".pageWrap #CoinCurrency");
        }

        let assetDDItems = "";
        let assetArray = "";
        let assetDD = x0("[data-update='cboCurrency']");
        let hSendType = x0("#hSendType").value || "1";
        let transfers_sendFiat = x0(".transfers_send_est_fiat");
        let transfers_sendCoin = x0(".transfers_send_est_coin");
        let transfers_receiveFiat = x0(".transfers_receive_est_fiat");
        let transfers_receiveCoin = x0(".transfers_receive_est_coin");
        let transfers_send_fee = x0(".transfers_send_fee");
        let transfers_receive_fee = x0(".transfers_receive_fee");


        /* ///// PRECHECK ////// */
        if (tcSettings.precheck != "") {
            let frm = $("#" + tcSettings.precheck);
            if (frm.length <= 0) {
                frm = $("." + tcSettings.precheck);
            }
            if (frm.length > 0) {
                let frmFields = frm.find(".req");
                let pass = true;
                frmFields.each(function () {
                    let f = $(this);
                    let fnt = f[0].nodeName;
                    if (fnt == "INPUT") {
                        if (f.val() == "" && !f[0].disabled) {
                            f.addClass("error");
                            pass = false;
                            eventListeners(f[0], "error");
                        }
                    } else if (fnt == "SELECT" && !f[0].disabled) {
                        let fSelOpt = f[0].options[f[0].selectedIndex];
                        if (fSelOpt) {
                            let valAttr = fSelOpt.getAttribute("value") || "";
                            if (valAttr == "" || valAttr == "0" || valAttr == 0) {
                                f.addClass("error");
                                if (!f.is("visible")) {
                                    let fID = f.attr("ID");
                                    // also check for alternative dropdown (gscontextmenu) and mark error
                                    let alterDD = x0("[data-update='" + fID + "']");
                                    if (alterDD) {
                                        alterDD.classList.add("req");
                                        alterDD.classList.add("error");
                                    }
                                }
                                eventListeners(f[0], "error");
                                pass = false;
                            }
                        }
                    }
                });

                if (!pass) {
                    loading ? loading.classList.remove("visible") : void 0;
                    return false;
                }
            }
        }
        /* ///// END PRECHECK ///// */

        /* ///// ACTION ///// */
        if (tcSettings.action != "") {
            var valData = "";
            let isSwitch = tcSettings.isSwitch;
            let element = tcSettings.element;            
            let update = false;
            let additionalPass = "";
            let passedEvent = tcSettings.event;

            let elCV = AMOUNT.getAttribute("data-val") || "";
            let decimals = 2;
            let el_hPrefill = x0("#hPrefill");
            let loadingType = true;

            if (typeof element == "object") {
                if (element.id == "txtToAddress") {
                    update = true;
                    additionalPass = "&networkHTML=1"
                }
                /* prevent passing when input value is empty */
                if ((element.nodeName == "INPUT" || element.nodeName == "SELECT") && element.value == "" || element.value == "0") {
                    return false;
                } 
            }

            if (passedEvent == "update" && (AMOUNT.value != "" && AMOUNT.value != "0") ) {
                update = true;
                loadingType = "full";
            }

            if (!update) { /* update runs when something else changed other than amount // for example destination address enter */
                tc("loading", loadingType);
                /* set decimals of currency - element - clicked asset change */
                if (isSwitch && el_cboCurrency && element != "") {
                    if (element.getAttribute("data-decimals")) {
                        el_cboCurrency.setAttribute("data-decimals", element.getAttribute("data-decimals"))
                    }
                    let transferFunds_afill = x0(".transferFunds_afill");
                    let selectedAsset = element.getAttribute("value");

                    if (transferFunds_afill) {
                        if (CoinFromV == selectedAsset && hSendType == "1") {
                            transferFunds_afill.style.display = "";
                        } else {
                            transferFunds_afill.style.display = "none";
                        }
                    }

                    if (el_hPrefill) {
                        let hPrefVal = el_hPrefill.value;
                        if (hPrefVal != "" && CoinFromV != selectedAsset) {
                            tc("clearamount");
                        }
                    }
                }

                /* include decimals on amount */
                if (el_cboCurrency && el_cboCurrency.getAttribute("data-decimals")) {
                    decimals = parseInt(el_cboCurrency.getAttribute("data-decimals"));
                }
                let amountInclDecimal = Math.fixRounding(parseFloat(AMOUNT.value).toFixed(decimals), decimals);
                if ( AMOUNT.value == "" || AMOUNT.value == "0" || el_fromID.value == "" || (el_toID.value == "" && el_hProfileIDV == "") || el_fromID.value == el_toID.value) {
                    AMOUNT.setAttribute("data-val", "") // clear previous AMOUNT amount
                
                    if (el_hPrefill) {
                        el_hPrefill.value = "";
                    }
                    tc("resetEstimate");
                    tc("loading", false);
                    return false;
                }

                /* if amount didn't change don't go to server */
                
                if (elCV != "" && !isSwitch && passedEvent != "update") {
                    if (elCV == amountInclDecimal) {
                        tc("loading", false);
                        return false;
                    }
                }

                AMOUNT.setAttribute("data-val", amountInclDecimal);

                // place calculating labels in summary
                transfers_sendFiat ? transfers_sendFiat.innerHTML = hClean("<span class='small'>" + langdict.gl_calculating +"...</span>") : void 0;
                transfers_sendCoin ? transfers_sendCoin.style.display = "none" : void 0;
                transfers_receiveFiat ? transfers_receiveFiat.innerHTML = hClean("<span class='small'>" + langdict.gl_calculating +"...</span>") : void 0;
                transfers_receiveCoin ? transfers_receiveCoin.style.display = "none" : void 0;
                transfers_send_fee ? transfers_send_fee.style.display = "none" : void 0;
                transfers_receive_fee ? transfers_receive_fee.style.display = "none" : void 0;

            }

            clearTimeout(transCalcTmr);
            transCalcTmr = setTimeout(function () {
                if (tcSettings.form != "") {
                    var validateO = "";
                    if (tcSettings.form == "page") {
                        validateO = $("form");
                    } else {
                        validateO = $("#" + tcSettings.form);
                        if (validateO.length <= 0) {
                            validateO = $("." + tcSettings.form);
                        }
                    }
                    if (validateO.length > 0) {
                        if (validateO[0].tagName == "FORM") {
                            valData = validateO.serialize();
                        }
                    }
                }

                if (isSwitch) {
                    serverTimer = 300;
                    //tc("setmaximums");
                }

                if (additionalPass != "") {
                    valData = valData + additionalPass;
                }

                $.ajax({
                    type: "POST",
                    url: "/api/Site/" + tcSettings.action,
                    data: valData,
                    success: function (data) {
                        tcPopulate(data);
                    },
                    error: function (data) {
                        tc("resetEstimate");
                        if (tcSettings.error == "preventcontinue") {
                            tc("preventcontinue");
                        }
                        if (tcSettings.errorElement != "") {
                            let errEl = x0("#" + tcSettings.errorElement);
                            if (!errEl) { errEl = x0("." + tcSettings.errorElement); }
                            if (errEl) {
                                errEl.classList.add("req");
                                errEl.classList.add("error");
                            }
                        }
                        paErrorResponse(data, this, tcSettings.error);
                    },
                    beforeSend: function () {
                        calcRunning += 1;
                        tc("loading", loadingType, element);
                    },
                    complete: function (cstat) {
                        calcRunning -= 1;
                        tc("loading", false, element);
                    }
                });
            }, serverTimer);

        }
        /* ///// END ACTION ///// */
    }
}


var gas_switchCount = 0;

function tcPopulate(data) {
    let fromFees = data['fromFees'] || "";
    let toFees = data['toFees'] || "";
    let feeType = data['feeType'] || "";
    let fromIDdata = data['fromID'] || "";
    let toID = data['toID'] || "";
    let CoinFrom = data['CoinFrom'] || "";
    let CoinTo = data['CoinTo'] || "";
    let CoinCurrency = data['CoinCurrency'] || "";
    let fromAmountFiatTotal = data['fromAmountFiatTotal'] || "";
    let fromAmountFiat = data['fromAmountFiat'] || "";
    let fromAmount = data['fromAmount'] || "";
    let toAmountFiat = data['toAmountFiat'] || "";
    let toAmountFiatTotal = data['toAmountFiatTotal'] || "";
    let toAmount = data['toAmount'] || "";
    let decimalLength = 2; 
    let AMOUNT = "";
    let networks = data['networks'] || "";
    let networksHTML = data['networkHTML'] || "";
    let el_error = "";

    let gasTreshold = data['gasThreshold'] || 0;

    let ob = x0(".OverlayBox");
    let isPopup = true;
    if (x0(".txtAmountInvoice") && !ob) {
        isPopup = false;
    }
    
    let el_fromID = "";
    let el_toID = "";
    let el_coinFrom = "";
    let el_coinTo = "";
    let el_cboCurrency = "";
    let el_CoinCurrency = "";
    let el_transAmount = "";
    let el_hFee = "";
    let el_hFeeType = "";
    let el_hNetwork = "";
    let el_hPrefill = "";
    let el_cboSpeed = "";
    let context_cboSpeed = "";
    let context_hGuarantee = "";

    if (isPopup) {
        el_fromID = x0(".OverlayBox #fromID");
        el_toID = x0(".OverlayBox #toID");
        el_coinTo = x0(".OverlayBox #CoinTo");
        el_coinFrom = x0(".OverlayBox #CoinFrom");
        el_cboCurrency = x0(".OverlayBox #cboCurrency");
        el_CoinCurrency = x0(".OverlayBox #CoinCurrency");
        el_transAmount = x0(".OverlayBox #hTransactionAmount");
        el_hFee = x0(".OverlayBox #hFee");
        el_hFeeType = x0(".OverlayBox #hFeeType");
        el_hPrefill = x0(".OverlayBox #hPrefill");
        AMOUNT = x0(".OverlayBox #txtAmount");
        el_hNetwork = x0(".OverlayBox #hNetwork"); 
        el_error = x0(".OverlayBox .popupError");
        el_cboSpeed = x0(".OverlayBox #cboSpeed");
        context_cboSpeed = x0(".OverlayBox .gsContextMenu[data-update='cboSpeed']");
        context_hGuarantee = x0(".OverlayBox .gsContextMenu[data-update='hGuarantee']");
    } else {
        el_fromID = x0(".pageWrap #fromID");
        el_toID = x0(".pageWrap #toID");
        el_coinTo = x0(".pageWrap #CoinTo");
        el_coinFrom = x0(".pageWrap #CoinFrom");
        el_cboCurrency = x0(".pageWrap #cboCurrency");
        el_CoinCurrency = x0(".pageWrap #CoinCurrency");
        el_transAmount = x0(".pageWrap #hTransactionAmount");
        el_hFee = x0(".pageWrap #hFee");
        el_hFeeType = x0(".pageWrap #hFeeType");
        el_hPrefill = x0(".pageWrap #hPrefill");
        AMOUNT = x0(".pageWrap .txtAmountInvoice");
        el_error = x0(".pageWrap .divError");
        el_cboSpeed = x0(".pageWrap #cboSpeed");
        context_cboSpeed = x0(".pageWrap .gsContextMenu[data-update='cboSpeed']");
        context_hGuarantee = x0(".pageWrap .gsContextMenu[data-update='hGuarantee']");
    }

    if (el_cboCurrency) {
        decimalLength = cboCurrency.getAttribute("data-decimals");
    }

    if (el_error) {
        el_error.style.display = "none";
    }

    let prevErFields = document.querySelectorAll(".error");
    if (prevErFields.length > 0) {
        prevErFields.forEach((el) => {
            el.classList.remove("error");
        });
    }

    if (!AMOUNT) { AMOUNT = x0(".txtAmount"); }
    if (!AMOUNT) { AMOUNT = x0("#txtAmount"); }
    if (!AMOUNT) { AMOUNT = x0(".txtAmountInvoice"); }
    if (!AMOUNT) { AMOUNT = x0("input[onkeyup^='tc']"); }
    if (AMOUNT) {
        if (AMOUNT.getAttribute("data-prefill") != "true") {
            let el_hPrefill = x0("#hPrefill");
            if (el_hPrefill) {
                el_hPrefill.value = "";
            }
        } 
        AMOUNT.removeAttribute("data-prefill");
    }

    if (el_hFeeType) {
        el_hFeeType.value = feeType;
    }

    /* save amount in local storage for confirmation/2fa */
    localStorage.setItem("sendAmount", fromAmountFiat);

    if (fromFees != "" && el_hFee) {
        el_hFee.value = fromFees;
    }

    el_fromID.value = fromIDdata;
    el_toID.value = toID;
    el_coinFrom.value = CoinFrom;
    el_coinTo.value = CoinTo;
    el_CoinCurrency.value = CoinCurrency;
    el_transAmount.value = fromAmountFiat;

    /* Render Summary Box */
    let el_transfers_summary = x0(".transfers_summary");
    let transfers_send_est = x0(".transfers_send_est");
    let transfers_send_fee = x0(".transfers_send_fee");
    let transfers_receive_est = x0(".transfers_receive_est");
    let transfers_receive_fee = x0(".transfers_receive_fee");
    let ncPnl = x0("#networkChoice");


    /* render network choices */
    if (networksHTML != "") {
        if (ncPnl) {
            ncPnl.innerHTML = hClean(networksHTML);
        }
    }

    if (typeof networks == "object") {
        let selNet = networks[0].ID || "";
        if (el_hNetwork) {
            el_hNetwork.value = selNet;
        }

    }
    if (typeof networks == "object" && networks.length > 1 && ncPnl && ncPnl.children.length > 0) {
        // el_transfers_summary.append("<a href='' class='btn round btn-xxxs btn-success animate fadeIn feesTipBtn p-a'><svg class='icon-network'><use xlink:href='/ui/src/content/icons/icons.svg#icon-network'></use></svg> Get Lower Fees</a>");
        let netHTML = "<p>" + langdict.gh_feesTipText + "<br><br> <b class='muted'>" + langdict.gh_feesTipText2 +"</b></p>";
        netHTML += "<table class='styled mt-4'><thead><tr><th class='fs90 nowrap'>" + langdict.gl_Network + "</th><th class='fs90 nowrap'>" + langdict.gl_Discount + "</th><th class='fs90 nowrap'>" + langdict.gl_YourFee + "</th><th class='fs90 nowrap'>" + langdict.gl_RecipientFee +"</th></tr><tbody>";
        networks.forEach(function (net) {
            netHTML += "<tr><td>" + net.ID + "</td><td><span class='text-success t-6'>" + net.Value + "% off</span></td><td>" + formatter(net.Value2) + "</td><td>" + formatter(net.Value3) + "</td></tr>";
        });
        netHTML += "</tbody></table>";
        ncPnl.insertAdjacentHTML('afterbegin', "<a href='javascript:void(0)' onclick='overlayBoxInnerPopup(\"" + escape(netHTML) + "\", \"" + langdict.gh_feesTipTitle + "\", false, 300, false, \"bottom\")' class='btn round btn-xxxs btn-success animate fadeIn feesTipBtn p-a'><svg class='icon-network svg-13 me-1'><use xlink:href='/ui/src/content/icons/icons.svg#icon-network'></use></svg>" + langdict.gl_lowerFeeAv +"</a>");
    }

    /* populate from estimate */
    if (transfers_send_est) {
        x0(".transfers_send_est_fiat").innerText = formatter(fromAmountFiatTotal);
        let transfers_send_est_coin = x0(".transfers_send_est_coin");
        /* show from coin estimate if currency is different */
        if (fromAmount == fromAmountFiat) {
            transfers_send_est_coin.style.display = "none";
        } else {
            transfers_send_est_coin.style.display = "";
            transfers_send_est_coin.innerText = formatterCrypto(fromAmount, CoinFrom, decimalLength);
        }
    }
    if (transfers_send_fee) {
        transfers_send_fee.innerText = langdict.gl_Fee + ": " + formatter(fromFees);
        transfers_send_fee.style.display = "block";
    }
    if (transfers_receive_fee) {
        transfers_receive_fee.innerText = langdict.gl_Fee + ": " + formatter(toFees);
        transfers_receive_fee.style.display = "block";
    }

    /* populate to estimate */
    if (transfers_receive_est) {
        x0(".transfers_receive_est_fiat").innerText = formatter(toAmountFiatTotal);
        x0(".transfers_receive_est_coin").innerText = formatterCrypto(toAmount, CoinTo, false);
        x0(".transfers_receive_est_coin").style.display = "";
    }    

    // IF DUSTING REPLACE ESTIMATE BOX WITH WARNING
    if (el_hPrefill && el_hPrefill.value == "100") {
        el_transfers_summary.classList.add("dn-i");
        let dustWarning = `<div class="dustWarning b-r">
            <svg class="icon-exclamation-triangle text-warning AlignCenter dt-i"><use xlink:href="/ui/src/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>
            <h5 class="AlignCenter dt-i">Wallet Dust</h5>
            <p class="text-center fs90 mb0">Please note that by dusting there is no reserved fees and your transaction might need some time to complete.</p>
        </div>`;
        el_transfers_summary.insertAdjacentHTML('afterend', dustWarning);
        if (el_cboSpeed) {
            el_cboSpeed.value = "10";
            updateContextMenu(el_cboSpeed, "10");
        }
        if (context_cboSpeed)
            context_cboSpeed.classList.add("disabled");
        if (context_hGuarantee)
            context_hGuarantee.classList.add("disabled");
    } else {
        el_transfers_summary.classList.remove("dn-i");
        let dustWarBox = x0(".dustWarning");
        if (dustWarBox)
            dustWarBox.remove();
        //if (el_cboSpeed) {
        //    el_cboSpeed.value = "3";
        //    updateContextMenu(el_cboSpeed, "3");
        //}
        if (context_cboSpeed)
            context_cboSpeed.classList.remove("disabled");
        if (context_hGuarantee)
            context_hGuarantee.classList.remove("disabled");
    }

    let el_appContent = x0(".app_pop_content");
    if (el_appContent) {
        el_appContent.scrollTop = el_appContent.scrollHeight;
    }

    let el_gasMsg = x0("#gasMsg");
    // HIGH GAS HANDLE
    if (gasTreshold > 0 && gas_switchCount == 0 && el_cboSpeed.value != 10 ) {
        let parent = x0(".col_Speed").closest(".row");
        let message = "<div class='alert alert-warning fs90 text-center p-2 mt-3 mb-0'><b>High GWEI detected.</b> We switched your transfer speed to <b>Immediate</b>. Other speeds are currently not recommended, because transactions might get delayed or canceled. </div>";
        if (!el_gasMsg && parent) {
            parent.innerHTML += "<div id='gasMsg' class='col-12'>" + message + "</div>"
        }
        el_cboSpeed.value = "10";
        updateContextMenu(el_cboSpeed, "10");
        gas_switchCount = 1
    }

    if (gasTreshold == 0) {
        gas_switchCount = 0;
        if (el_gasMsg) {
            el_gasMsg.remove();
        }
        el_cboSpeed.value = 3;

    }

    if (ob) {
        overlayBox.resize();
        overlayBox.setsize();
    }
}

//function payPopupSmartEvents(remove) {
//    let el_appContent = x0(".app_pop_content");
//    let el_app_pop_hdr = x0(".app_pop_hdr");
    
//    if (!el_appContent || !el_app_pop_hdr) return;
    
//    el_appContent.classList.add("animate");
//    el_app_pop_hdr.classList.add("animate");
//    let ticking = false;
//    let touchStartY;

//    function removeMinifyFromAppContent() {
//        el_app_pop_hdr.classList.remove("minifyUI");
//        el_appContent.classList.remove("minifyUI");
//    }

//    el_appContent.addEventListener('scroll', function (e) {
//        if (!ticking) {
//            window.requestAnimationFrame(function () {
//                if (el_appContent.scrollTop > 5 ) {
//                    el_app_pop_hdr.classList.add("minifyUI");
//                    el_appContent.classList.add("minifyUI");
//                }
//                if (el_appContent.scrollTop === 0 && el_appContent.scrollHeight > window.innerHeight) {
//                    removeMinifyFromAppContent();
//                }
//                ticking = false;
//            });
//            ticking = true;
//        }
//    });
    
//    if (el_appContent.scrollHeight <= window.innerHeight)  {
//        el_appContent.addEventListener('touchstart', function (e) {
//            touchStartY = e.touches[0].clientY;
//            el_appContent.addEventListener('touchmove', function (e) {
//                if (el_app_pop_hdr.classList.contains("minifyUI")) {
//                    const verticalDifference = e.changedTouches[0].clientY - touchStartY;
//                    window.requestAnimationFrame(function () {
//                        if ((verticalDifference > 0 && verticalDifference < 15)) {
//                            removeMinifyFromAppContent();
//                        }
//                    });
//                }
//            });    
//        });    
//    }
//}

function eventListeners(element, command) {
    if (element) {
        let cmd = command || "";
        switch (cmd) {
            case "error":
                let eType = element.nodeName;
                if (eType == "INPUT") {
                    element.addEventListener('keyup', function (e) {
                        element.classList.remove("error");
                        element.removeEventListener("keyup", arguments.callee);
                    });
                } else if (eType == "SELECT") {
                    let eID = element.getAttribute("ID") || "";
                    let alterDD = x0("[data-update='" + eID + "']");
                    element.addEventListener('click', function (e) {
                        element.classList.remove("error");
                        element.removeEventListener("click", arguments.callee);
                    });
                    if (alterDD) {
                        alterDD.addEventListener('click', function (e) {
                            alterDD.classList.remove("error");
                            alterDD.removeEventListener("click", arguments.callee);
                            if (element) {
                                element.classList.remove("error");
                                element.removeEventListener("click", arguments.callee);
                            }
                        });
                    }
                } 
                break;
        }

    }
}

function genericReturn(data) {
    let d = data || "";
    if (d != "") {
        let id = d.ID || "";
        let v1 = d.Value || "";
        let v2 = d.Value2 || "";
        if (id == "" && typeof d.length != "undefined" && d.length > 0) {
            id = d[0].ID;
            v1 = d[0].Value || "";
            v2 = d[0].Value2 || "";
        }
        if (id != "") {
            switch (id) {
                case "info":
                    popIt("message", "success", 430, v1, v2);
                    break;
            }
        }
    }
}

function selectAll() {
    document.execCommand("selectall", null, false);
}

function clipBoard(x, event) {
    let copy = x;

    if (typeof x != "string") {
        copy = x.value;
    } else {
    }

    if (!navigator.clipboard) {
        fallbackCopyTextToClipboard(copy);
        return;
    }
    navigator.clipboard.writeText(copy).then(function () {
        if (typeof x != "string") {
            var saveVal = copy;
            copy = langdict.gl_clipboardSuccess;
            x.classList.add("copied");
            $(".qtip").remove();
            setTimeout(function () {
                copy = saveVal;
                x.classList.remove("copied");
            }, 1500);
        }
    }, function (err) {
        if (typeof x != "string") {
            x.classList.add("copied error");
        }
    });
}

function copyTextToClipboard(obj, text) {
    if (!navigator.clipboard) {
        fallbackCopyTextToClipboard(text);
        return;
    }
    var saveVal = obj.innerHTML;
    navigator.clipboard.writeText(text).then(function () {
        obj.setAttribute("data-cliptext", langdict.gl_clipboardSuccess)
        obj.classList.add("clipCopied");
        $(".qtip").remove();
        setTimeout(function () {
            obj.classList.remove("clipCopied");
            obj.blur();
            //obj.innerHTML = saveVal;
        }, 1500);
    }, function (err) {
        //alert('Could not copy');
    });
}

function getElementOffset(el) {
    const geoffsetElement = el.getBoundingClientRect();

    return {
        top: geoffsetElement.top + window.pageYOffset,
        left: geoffsetElement.left + window.pageXOffset,
    };
}

function isElementInViewport(el) {
    if (typeof jQuery === "function" && el instanceof jQuery) {
        el = el[0];
    }

    var rect = el.getBoundingClientRect();
    return (
        rect.top >= 0 &&
        rect.left >= 0 &&
        rect.bottom <= (window.innerHeight || document.documentElement.clientHeight) && /*or $(window).height() */
        rect.right <= (window.innerWidth || document.documentElement.clientWidth) /*or $(window).width() */
    );
}

function profTestProxy(obj, boxID) {
    var obj = obj;
    var val = document.getElementById(boxID).value;
    head.ready(["jquery"], function () {
        if (val != "") {
            obj = $(obj);
            obj.append("<div class='inlineLoader-small'></div>");
            obj.children("span").css({ "opacity": 0 });
            $.ajax({
                type: "POST",
                url: "/api/Site/checkProxy?value=" + val,
                data: null,
                success: function (data) {
                    obj.find(".inlineLoader-small").remove();
                    obj.children("span").css({ "opacity": 1 });
                    if (data == 'True') {
                        obj.find("svg").replaceWith('<svg class="icon-checkmark-round text-success"><use xlink:href="/ui/src/content/icons/icons.svg#icon-checkmark-round"></use></svg>');
                    } else {
                        obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/ui/src/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
                    }
                }, error: function (data) {
                    obj.find(".inlineLoader-small").remove();
                    obj.children("span").css({ "opacity": 1 });
                    obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/ui/src/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
                }
            });
        }
    });

}

function profTestAppApi(obj, id, formID) {
    var obj = obj;

    head.ready(["jquery"], function () {
        obj = $(obj);
        obj.append("<div class='inlineLoader-small'></div>");
        obj.children("span").css({ "opacity": 0 });
        $.ajax({
            type: "POST",
            url: "/api/Site/checkAppAPI?id=" + id,
            data: $(document.forms[formID]).serialize(),
            success: function (data) {
                obj.find(".inlineLoader-small").remove();
                obj.children("span").css({ "opacity": 1 });
                if (data == 'True') {
                    obj.find("svg").replaceWith('<svg class="icon-checkmark-round text-success"><use xlink:href="/ui/src/content/icons/icons.svg#icon-checkmark-round"></use></svg>');
                } else {
                    obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/ui/src/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
                }
            }, error: function (data) {
                obj.find(".inlineLoader-small").remove();
                obj.children("span").css({ "opacity": 1 });
                obj.find("svg").replaceWith('<svg class="icon-exclamation-triangle text-danger"><use xlink:href="/ui/src/content/icons/icons.svg#icon-exclamation-triangle"></use></svg>');
            }
        });  
    });

}

function changeActive(o, type, id, flag) {
    setTimeout(function () {
        if (document.querySelector(".grid_tbl_actions.active")) {
            document.querySelector(".grid_tbl_actions.active").classList.remove("active")
        }
    }, 200);

    loading ? loading.classList.add("visible") : void 0;

    var api;
    if (type == 'p')
        api = 'profilesActiveFlag';
    else if (type == 'd')
        api = 'depositScheduleActiveFlag';

    head.ready(["jquery"], function () {
        $.ajax({
            type: "POST",
            url: "/api/Site/" + api + "?id=" + id + '&flag=' + flag,
            data: null,
            success: function (data) {
                if (flag == 0) {
                    o.closest(".gridRow").classList.add("deactive");
                    o.textContent = langdict.gl_Activate;
                    o.setAttribute("onclick", "changeActive(this,'" + type + "', '" + id + "',1)");
                } else {
                    o.closest(".gridRow").classList.remove("deactive");
                    o.textContent = langdict.gl_Deactivate;
                    o.setAttribute("onclick", "changeActive(this,'" + type + "', '" + id + "',0)");
                }
                loading ? loading.classList.remove("visible") : void 0;
            },
            error: function (data) {
                loading ? loading.classList.remove("visible") : void 0;
                ajaxErrorMulti(data, true);
            }
        });
    });

}

function showLoading() {
    loading ? loading.classList.add("visible") : void 0;
}

function popIt(type, style, size, title, content, extra, inner) {
    var editModCls = "";
    var cc = "";
    var target = "";
    let innerPop = false;
    if (inner == true) {
        innerPop = true;
    }
    var type = 0;
    var align = "text-center";

    var modal = false;
    if (type != "message") {
        modal = true;
    }
    if (type == "form") {
        cc = "type-form";
        if (style == "single") {
            cc += " style-single"
        }
    }
    var pSize = 400;
    if (size && size != null) {
        pSize = size;
    }

    var icon = "";
    if (style == "success") {
        icon = "<div class='dt AlignCenter mb-3 mt-4'>"+ iconset.checkanim +"</div>";
    } else if (style == "warning") {
        icon = "<div class='dt AlignCenter mb-3 mt-4'><svg style='width:40px; height:40px;' class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></div>";
    } else if (style == "danger") {
        icon = "<div class='dt AlignCenter mb-3 mt-4'><svg style='width:40px; height:40px;' class='icon-exclamation-triangle text-danger'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></div>";
    } else if (style == "widget-form") {
        cc += " widget-form"
    } else {
        cc += " style-info";
    }

    var pTitle = "";
    if (title && title != "" && title != null) {
        if (type == "message") {
            pTitle = "<h4>" + title + "</h4>";
        } else {
            pTitle = "<h3>" + title + "</h3>";
        }
    }

    var pMes = "";
    var onopen = "";
    let closeAll = false;
    var selectCallFunction = false;
    if (extra == "closeAll") {
        closeAll = true;
    }
    if (content && content != "" && content != null && typeof content != "object") {
        pMes = "<p class='popIt_text'>" + content + "</p>";
    } else if (content && typeof content == "object") {
        if (content.icon && content.icon != "") {
            if (content.icon.toString().startsWith("<svg")) {
                icon = "<div class='dt AlignCenter mb-3 mt-4 popItSVGIcon'>" + content.icon.toString() +"</div>";
            } else {
                icon = "<div class='dt AlignCenter mb-3 mt-4'><img style='width:40px; height:40px;' src='" + content.icon.toString() +"' alt='icon' /></div>";
            }
        }
        if (content.text && content.text != "") {
            pMes += "<p class='popIt_text text-center'>" + content.text + "</p>";   
        }
        if (content.closeall) {
            closeAll = content.closeall
        }

        if (content.select) {
            pMes += "<div class='popIt_form'>";
            content.select.forEach(function (el) {
                let id = el.id || "";
                let cls = el.class || "form-control";
                let style = el.style || "";
                let label = el.label || "";
                let labeltop = el.labeltop || "";
                let fancy = el.fancy || false;
                let options = el.options || "";
                let col2 = "col-sm-12";
                let lbl = "";
                let fncy = "";
                if (fancy) { fncy = "s__2"; }
                if (options != "" && options.indexOf("<option") > 0) {
                    options = options;
                } else if (options != "" && options.indexOf("<option") < 0) {
                    selectCallFunction = options
                    options = "";
                }
                if (label != "") {
                    col2 = "col-sm-9";
                    lbl = "<label class='col-sm-3 col-form-label " + fncy + "'>" + label + "</label>";
                }
                if (labeltop != "") {
                    col2 = "col-sm-12";
                    lbl = "<label class='col-sm-12 col-form-label " + fncy + "'>" + labeltop + "</label>";
                }
                pMes += "<div class='fg mb-3 row flex-vm'>" + lbl + "<div class='" + col2 + "'><select id='" + id + "' class='" + cls + " " + fncy +"' style='" + style + "'>" + options + "</select> </div></div>";
            });
            pMes += "</div>";
        }

        if (content.input) {
            pMes += "<div class='popIt_form'>";
            content.input.forEach(function (el) {
                let id = el.id || "";
                let val = el.value || "";
                let ph = el.placeholder || "";
                let cls = el.class || "form-control";
                let style = el.style || "";
                let label = el.label || "";
                let labeltop = el.labeltop || "";
                let fancy = el.fancy || false;
                let col2 = "col-sm-12";
                let lbl = "";
                let fncy = "";
                if (fancy) { fncy = "s__2"; }
                if (label != "") {
                    col2 = "col-sm-9";
                    lbl = "<label class='col-sm-3 col-form-label " + fncy + "'>" + label +"</label>";
                }
                if (labeltop != "") {
                    col2 = "col-sm-12";
                    lbl = "<label class='col-sm-12 col-form-label " + fncy + "'>" + labeltop + "</label>";
                } 
                pMes += "<div class='fg mb-3 row flex-vm'>" + lbl + "<div class='" + col2 + "'><input type='text' id='" + id + "' value='" + val + "' placeholder='" + ph + "' class='" + cls + " " + fncy +"' style='"+ style +"' /></div></div>"
            });
            pMes += "</div>";
        }
        if (content.toggle) {
            pMes += "<div class='popIt_form'>";
            content.toggle.forEach(function (el) {
                let id = el.id || "";
                let cls = el.class || "form-control";
                let label = el.label || "";
                let checked = el.checked || "";
                if (checked != "") { checked = "checked" }
                let runafter = "data-runafter='" + el.runAfter + "'" || "";
                pMes += "<div class='modCheckBox " + cls + "'><input type='checkbox' id='" + id + "' name='" + id + "' value='0' " + checked + " " + runafter + "/><label class='form-label' for='" + id + "'>" + label +"</label></div>";
            });
            pMes += "</div>";
        }
        if (content.onopen) {
            onopen = content.onopen;
        }
        if (content.content) {
            pMes += "<div class='popIt_form'>" + content.content + "</div>";
        }
        if (content.type) {
            type = content.type
        }
        if (content.align) {
            if (content.align == "left") {
                align = "text-left";
            }
        }
    }

    var pFoot = "<a href='javascript:void(0)' onclick='overlayBoxClose(" + closeAll +")' class='btn btn-primary'>" + langdict.gl_Close + "</a>";
    if (content && typeof content == "object") {
        if (content.footlink) {
            pFoot = "";
            content.footlink.forEach(function (el) {
                const name = el.name || "";
                const onclick = el.onclick || "";
                const href = el.href || "javascript:void(0)";
                const cls = el.class || "btn btn-primary";
                const style = el.style || "";
                pFoot += "<a href='" + href + "' onclick='" + onclick + "' class='" + cls + "' style='" + style + "'>" + name + "</a> ";
            });
        }
        if (content.passObject) {
            popItPassObject = content.passObject;
        }
    }



    if (icon == "") {
        editModCls = "ptopadd";
    }
    let widgetCls = "widget"
    if (style == "widget-form") {
        widgetCls = "";
        if (title && title != "" && title != null) {
            pTitle = "<h2 class='mSleek_title'>" + title + "</h2>";
        }
    }

    var output = "<div id='popupProfileEditError' class='popupError' style='display:none'></div><div class='editModuleBody " + editModCls +"'>" + icon + pTitle + pMes + "</div><div class='editModuleFooter '> "+ pFoot +"</div>"; 
    let ob = x0(".OverlayBox");
    if (!innerPop && type == 0 && !ob) {
        overlayBox.setup({
            content: output,
            width: pSize,
            customclass: "editModule popIt " + align +" " + cc,
            modal: modal,
            mobileSleek: true,
            onOpen: function () {
                execute({ dataF: onopen });
                if (selectCallFunction != false) {
                    execute({ dataF: selectCallFunction });
                }
            },
            onClose: function () {
                if (extra && typeof extra == "object") {
                    const onclose = extra.onclose || "";
                    if (onclose != "") {
                        var f = new Function(onclose);
                        if (typeof f == "function") {
                            f.apply(this, []);
                        }
                    }
                }
                delete popItPassObject;
            }
        });
    } else {
        show2faPopup.setup({
            content: output,
            customclass: "editModule popIt text-center " + cc,
            width: pSize,
            onOpen2fa: function () {
                execute({ dataF: onopen });
            },
            onClose2fa: function (run) {
                if (extra && typeof extra == "object") {
                    const onclose = extra.onclose || "";
                    if (onclose != "") {
                        var f = new Function(onclose);
                        if (typeof f == "function") {
                            f.apply(this, []);
                        }
                    }
                } else {
                    show2faPopup.norun.call(this);
                }
            }
        });
    }
}

function popItGenericSave(form) {

    let fEl = x0("#" + form);
    let postAPI = "";
    if (!fEl) { fEl = x0("." + form)}

    if (fEl) {
        if (validateForm(fEl)) {
            loading ? loading.classList.add("visible") : void 0;
            postAPI = fEl.getAttribute("data-api"); // ALWAYS PUT DATA-API ON GENERIC SAVE FORMS
            if (postAPI != "") {
                head.ready(["jquery"], function () {
                    $.ajax({
                        type: "POST",
                        url: "/api/Site/" + postAPI,
                        data: $(document.forms[form]).serialize(),
                        success: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                        }, error: function (data) {
                            loading ? loading.classList.remove("visible") : void 0;
                            ajaxErrorMulti(data, true)
                        }
                    });
                });
            } else {
                console.log("MISSING postAPI");
            }
        }
    }
}

var recSearchTmr;
function searchTable(x) {
    clearTimeout(recSearchTmr);
    recSearchTmr = setTimeout(function () {
        var icon = $(".recSearchWrp:visible").find("span");
        icon.html("<div class='inlineLoader-small'></div>");
        var input, filter, table, tr, td, i, txtValue;
        input = $(".recSearch:visible");
        filter = input[0].value.toUpperCase();
        table = document.getElementById(x);
        tr = table.querySelector("tbody").getElementsByTagName("tr");

        // Loop through all table rows, and hide those who don't match the search query
        for (i = 0; i < tr.length; i++) {
            td = tr[i].querySelectorAll("td");
            var found = false;
            tdsearch: for (a = 0; a < td.length; a++) {
                if (td[a]) {
                    txtValue = td[a].textContent || td[a].innerText;
                    if (txtValue.toUpperCase().indexOf(filter) > -1) {
                        //tr[i].style.display = "";
                        found = true;
                        break tdsearch;
                    } else {
                        //tr[i].style.display = "none";
                        found = false;
                    }
                }
            }
            if (found) {
                tr[i].style.display = "";
            } else {
                tr[i].style.display = "none";
            }
        }
        setTimeout(function () {
            icon.html(icon[0].getAttribute("data-icon"));
        }, 100);
    }, 250);
}

function highlightArea(success, element) {
    let s = true;
    let e = element || "";
    if (success == false) { s = false; }
    if (e != "") {
        if (s) {
            let ex = "";
            if (e.nodeName == "TR" || "TD" || "TABLE") {
                ex = "sa_table";
            }
            element.classList.add("success-area");
            element.classList.add(ex);
            setTimeout(function () {
                element.classList.remove("success-area");
                element.classList.remove(ex);
            }, 3000);
        }
    }
}

function quickConfirm(title) {
    let t = title || "";
    popIt('message', "success", 400, t);
    setTimeout(function () {
        overlayBoxClose(true);
    }, 1800);
}

function gasHeat(coinCode) {
    loading ? loading.classList.add("visible") : void 0;
    postAjax('/api/Site/gasHeatmap', { coinCode: coinCode}, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        let d = JSON.parse(data);


        let chartH = 400;
        let bodyContent = "<div id='heatmap' style='min-height:" + chartH + "px' ></div>";
        
        let chartOptions = { title: d.title, height: chartH };
        if (!isMobile) {
            chartOptions.width = 700;
        }

        content = "<div class='editModuleBody'><h2 class='mSleek_title'>Average Transaction Price</h2>" + bodyContent + "</div><div class='editModuleFooter'> <a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>";
        overlayBox.setup({
            content: content,
            width: 800,
            customclass: "editModule gridEdit widget-form",
            mobileSleek: true,
            onOpen: function () {
                head.load("https://uicdn.toast.com/chart/latest/toastui-chart.min.css", "https://uicdn.toast.com/chart/latest/toastui-chart.min.js", function () {
                    const el = document.getElementById('heatmap');
                    const data = {
                        categories: {
                            x: d.x,
                            y: d.y,
                        },
                        series: [
                            d.series1,
                            d.series2,
                            d.series3,
                            d.series4,
                            d.series5,
                            d.series6,
                            d.series7,
                        ],
                    };
                    const theme = {
                        series: {
                            startColor: "#CCCDCF",
                            endColor: "#11181D",
                            borderWidth: 1,
                            borderColor: '#ffffff',
                            select: {
                                color: '#fff',
                                borderWidth: 2,
                                borderColor: '#80CEE1',
                            }
                        }
                    };
                    const options = {
                        chart: chartOptions,
                        xAxis: {
                            title: 'Hour',
                        },
                        yAxis: {
                            title: 'Day',
                        },
                        tooltip: {
                            formatter: (value) => `${value}`,
                        },
                        legend: {
                            align: 'bottom',
                        },
                        theme,
                        series: {
                            dataLabels: { visible: true }
                        }
                    };
                    const chart = toastui.Chart.heatmapChart({ el, data, options });
                });
            },
            onClose: function () {

            }
        });


    }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        ajaxErrorMulti(data, true);
    });

}

function maskPhone(id, country) {
    head.load("/Scripts/textMask/vanillaTextMask.js", "/Scripts/textMask/createNumberMask.js", function () {
        let c = country || "";
        let phoneMask = [/\d/, /\d/, /\d/, /\d/, /\d/, /\d/, /\d/, /\d/, /\d/, /\d/];
        let guide = false;
        if (c.toLowerCase() == "us") {
            phoneMask = ['(', /[1-9]/, /\d/, /\d/, ')', ' ', /\d/, /\d/, /\d/, '-', /\d/, /\d/, /\d/, /\d/];
            guide = true;
        }
        var maskedInputController = vanillaTextMask.maskInput({
            inputElement: x0("#" + id),
            mask: phoneMask,
            guide: guide
        })
    });
}

function formatCurrency() {
    let activeCur = "USDC";
    let inputs = x("[data-format]");
    head.load("/Scripts/textMask/vanillaTextMask.js", "/Scripts/textMask/createNumberMask.js", function () {
        inputs.forEach(function (input) {
            let type = input.getAttribute("data-format");
            switch (type) {
                case "currency":
                    var currencySymbol = "$";
                    var decimalSymbol = ".";
                    var thousandsSymbol = ",";
                    const numberMask = textMaskAddons.createNumberMask({
                        prefix: currencySymbol,
                        allowDecimal: true,
                        decimalSymbol: decimalSymbol,
                        decimalLimit: 2,
                        requireDecimal: false,
                        allowLeadingZeroes: true,
                        includeThousandsSeparator: true,
                        thousandsSeparatorSymbol: thousandsSymbol
                    })
                    var maskedInputController = vanillaTextMask.maskInput({
                        inputElement: input,
                        mask: numberMask
                    });
                    input.addEventListener('focus', (event) => {
                        setTimeout(function () { input.select(); }, 10);
                    }, true);
                    input.addEventListener('blur', (event) => {
                        let val = input.value;
                        if (val.indexOf(decimalSymbol) <= 0 && val != "" && input.getAttribute("readonly") != "readonly") {
                            input.value = val + decimalSymbol + "00";
                        } 
                    });
                    break;
            }
        });
    });
}

function activeLoad() {
    var Selector = {
        DISMISS: '[data-dismiss="alert"]',
        DATAFLY: '[data-fly]',
        DATAUPDATE: '[data-update]',
        DATACB: '[data-cb]'
    };

    /* triggers on any page load, postback end and popup open */
    let df = x(Selector.DATAFLY);
    let du = x(Selector.DATAUPDATE);
    let dcb = x(Selector.DATACB);

    if (du.length > 0) {
        du.forEach(function (dupdate, index) {
            let u = dupdate.getAttribute("data-update");
            if (u == null || u == "") return;
            let uEl = x0("#" + u);
            if (!uEl) { uEl = x0("." + u) }
            if (uEl) {
                let uVal = uEl.value;
                // for dropdowns it will select the first option if non are selected, if you want label make sure generic select first option is no value label
                if (uVal != "" && uVal != "0") {
                    let duList = dupdate.querySelector(".gs_cm_item[value='" + uVal + "']");
                    if (duList) {
                        duList.classList.add("active");
                        duList.setAttribute("selected", "selected");
                        if (dupdate.getAttribute("data-keeplabel") == null) {
                            dupdate.getElementsByTagName("span")[0].innerHTML = hClean(duList.innerHTML);
                        }
                    } else if (dupdate.querySelectorAll(".gs_cm_item").length <= 0) {
                        let ducmw = dupdate.querySelector(".gs_cmw");
                        if (ducmw) {
                            dupdate.querySelector(".gs_cmw").insertAdjacentHTML('beforeend', '<span class="gs_cm_item active" value="' + uVal + '" selected="selected">' + uVal + '</span>');
                            if (dupdate.getAttribute("data-keeplabel") == null) {
                                dupdate.getElementsByTagName("span")[0].innerHTML = hClean(uVal);
                            }
                        }
                    }
                }
            }
        });
    }
    if (dcb.length > 0) {
        dcb.forEach(function (clip, index) {
            if (!clip.parentElement.classList.contains("g-cb")) {
                let cb = clip.innerText;
                if (clip.getAttribute("data-fw") != null) {
                    cb = clip.getAttribute("data-fw");
                } else if (clip.getAttribute("data-cb") != null && clip.getAttribute("data-cb") != "") {
                    cb = clip.getAttribute("data-cb");
                }
                wrap(clip, "span", "", "g-cb");
                clip.insertAdjacentHTML('afterend', '<a href="javascript:void(0)" onclick="clipBoard(\'' + cb +'\')"><svg class="icon-clone svg-14"><use xlink:href="/ui/src/content/icons/icons.svg#icon-clone"></use></svg></a>');
            }
        });
    }
}

function filteredCustomers(usersHtml, searchField) {
    if (searchField && searchField.value) {
        const hiddenSortedMenu = document.createElement('ul');
        hiddenSortedMenu.style.display = 'none';
        document.body.insertAdjacentElement('beforeend', hiddenSortedMenu);
        hiddenSortedMenu.insertAdjacentHTML('beforeend', usersHtml);
        hiddenSortedMenu.querySelectorAll('li').forEach(elem => {
            if(elem.innerText.replace(/\n/g, '').toLowerCase().indexOf(searchField.value.toLowerCase()) === -1) {
                elem.style.display = 'none';
            }
        }); 
        const result = hiddenSortedMenu.innerHTML;
        hiddenSortedMenu.remove();
        return result;   
    }
    return usersHtml;
}

function pinCustomer(id, pin, element, popupView) {
    event.stopPropagation();
    loading ? loading.classList.add("visible") : void 0;
    let view = popupView || 0;
    postAjax('/api/Site/usersPinCustomer', { id: id, pin: pin, view: popupView }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        let d = JSON.parse(data);
        const searchField = document.querySelector('.loginCompanySelect .recSearch') !== null ? 
                                document.querySelector('.loginCompanySelect .recSearch') :
                                document.querySelector('.recSearchWrp .recSearch');

        if (typeof d.pinned != "undefined") {
            const pinnedCustomers = filteredCustomers(d.pinned, searchField)
            if (view == 0) {
                let companySelectPinned = x0(".loginCompanyListPinned");
                if (companySelectPinned === 0) {
                    document.getElementById('MainContent_divCompany').insertAdjacentHTML('afterbegin', '<ol class="loginCompanyListPinned"></ol>')
                }
                companySelectPinned = x0(".loginCompanyListPinned");
                companySelectPinned.innerHTML = hClean(pinnedCustomers);
                addClickEventForPinnedCustomers(companySelectPinned);
            } else {
                x0(".hdr_c_l_pin").innerHTML = hClean(pinnedCustomers);
            }
        } 
        
        if (typeof d.unpinned != "undefined") {
            const unpinnedCustomers = filteredCustomers(d.unpinned, searchField)
            if (view == 0) {
                x0(".loginCompanyList").innerHTML = hClean(unpinnedCustomers);
            } else {
                x0(".hdr_c_l_unpin").innerHTML = hClean(unpinnedCustomers);
            }
        }
    }, function (data) {
        loading ? loading.classList.remove("visible") : void 0;
        ajaxErrorMulti(data, true);
    });
}

function cSwitch(id, link) {
    let companyStore = localStorage.getItem('cSwitch');
    if (companyStore) {
        let c = companyStore.split(",");
        if ($.inArray(String(id), c) < 0) {
            c.unshift(id);
            if (c.length > 5) {
                c.pop();
            }
            localStorage.setItem('cSwitch', c.join(","));
        }
    } else {
        localStorage.setItem('cSwitch', id);
    }
    window.location.replace(link);
}

var recSearchTmr;
function contextHoverMenuSearch(x) {

    if (event.key == "Enter") {
        event.preventDefault();
    }

    clearTimeout(recSearchTmr);
    recSearchTmr = setTimeout(function () {
        var icon = $(".recSearchWrp:visible").find("span");
        icon.html("<div class='inlineLoader-small'></div>");
        var input, filter, table, tr, td, i, txtValue;
        input = $(".recSearch:visible");
        filter = input[0].value.toUpperCase();
        table = $(".contextHover:visible .gs_cmw")[0];
        tr = table.querySelectorAll(".gs_cm_item");

        if (x != null) {
            let t = $(table);
            let titles = t.find(".hdr_c_l_ttl");
            let recentCompanies = t.find(".hdr_companyList_mod.recent");
            if (titles.length > 0) {
                if (x.value == "") {
                    titles.removeClass("d-none");
                    if (recentCompanies.length > 0) {
                        recentCompanies.removeClass("d-none");
                    }
                } else {
                    titles.addClass("d-none");
                    if (recentCompanies.length > 0) {
                        recentCompanies.addClass("d-none");
                    }

                }
            }

            if (!!x.value) {
                let listTitle = x0("#cSwitchListTtl");
                listTitle.innerText = langdict.gl_AllAccounts;
            }
        
        }

        // Loop through all table rows, and hide those who don't match the search query
        for (i = 0; i < tr.length; i++) {
            td = tr[i].querySelectorAll("span");
            var found = false;
            tdsearch: for (a = 0; a < td.length; a++) {
                if (td[a]) {
                    txtValue = td[a].textContent || td[a].innerText;
                    if (txtValue.toUpperCase().indexOf(filter) > -1) {
                        //tr[i].style.display = "";
                        found = true;
                        break tdsearch;
                    } else {
                        //tr[i].style.display = "none";
                        found = false;
                    }
                }
            }
            if (found) {
                tr[i].style.display = "";
            } else {
                tr[i].style.display = "none";
            }
        }
        setTimeout(function () {
            icon.html(icon[0].getAttribute("data-icon"));
        }, 100);
    }, 250);
}

function cSwitchClearRecent() {
    setTimeout(function () {
        localStorage.removeItem('cSwitch');
        $(".hdr_companyList_mod.recent, .hdr_c_l_ttl").not('#cSwitchListTtl').remove();
    }, 100);
}

let centrTmr;
function catchEnterKey(f) {
    clearTimeout(centrTmr);
    centrTmr = setTimeout(function () {
        const flag = f || false;
        if (f) {
            $(document).unbind("keypress.catch").bind("keypress.catch", function (e) {
                if (typeof e.target != "undefined" && typeof e.target.tagName != "undefined") {
                    if (e.keyCode == 13 && e.target.tagName.toLowerCase() != "textarea") {
                        if (!document.body.classList.contains("pc") && !document.body.classList.contains("pca")) {
                            $(".OverlayBox, .s2fa_box, .innerPopup").find(".btn-primary:visible").click();
                        }
                        return false;
                    }
                }
            });
        } else {
            $(document).unbind("keypress.catch");
        }
    }, 300);
}

if (isMobile && window.location.pathname.toLowerCase() === "/wallets" ) {
    function colorDashboardToolbar() {
        let headerc1 = getComputedStyle(document.documentElement).getPropertyValue('--header-bg-mobile');
        let metaThemeColor = document.querySelector("meta[name=theme-color]");
        let metaThemeColor2 = document.querySelector("meta[name=msapplication-TileColor]");
        let metaThemeColor3 = document.querySelector("meta[name=msapplication-navbutton-color]");
        let metaThemeColor4 = document.querySelector("meta[name=apple-mobile-web-app-status-bar-style]");
        if (metaThemeColor) {metaThemeColor.setAttribute("content", headerc1);}
        if (metaThemeColor2) { metaThemeColor2.setAttribute("content", headerc1);}
        if (metaThemeColor3) { metaThemeColor3.setAttribute("content", headerc1);}
        if (metaThemeColor4) { metaThemeColor4.setAttribute("content", headerc1);}
    }
    colorDashboardToolbar();
}

/* DOCUMENT READY */
head.ready(["jquery"], function () {
    $(document).ready(function () {

        //if (isMobile) {
        //    var path = window.location.pathname;
        //    if (path.toLowerCase() !== "/login") {
        //        /* Mobile append hamburger into slide 1 */
        //        appendHamburgerToSlide();
        //    }

        //    if (path.toLowerCase() === "/wallets") {
        //        /* run to generate recent transactions counts and panel */

        //        gc("walletGetRecent", "hideloading", "pnlExtraC");
        //    }
        //}

        qTipLoad();

        /* TRANSFER SCREEN - LOAD A PROFILE IF URL CARRIES ID */
        if (window.location.pathname === "/Pay/Bill") {
            var wq = window.location.search;
            if (wq != null) {
                if (wq.indexOf("pid=") > -1) {
                    var pid = wq.split("pid=")[1];
                    $('.cboProfile option[value="' + pid + '"]').prop('selected', true);
                    //profileChange(document.querySelector(".cboProfile"))
                    $(".cboProfile").change();
                    $(".cboProfile").click();
                }
            }
        }

        //if (!head.touch && isDesktop) {
        //    head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
        //        var Scrollbar = window.Scrollbar;
        //        Scrollbar.init(document.querySelector('.hamMid'));
                
        //    });
        //}


        fancyScroll();
        formatCurrency();
        activeLoad();

        if (!location.pathname.toLowerCase().startsWith("/login")) {
            checkWaitingApprovals();
        }

        $(document).on("wheel", "input[type=number]", function (e) {
            $(this).blur();
        });
        $(document).on("keydown", "input[type=number]", function (e) {
            var key = e.charCode || e.keyCode;
            // Disable Up and Down Arrows on Keyboard
            if (key == 38 || key == 40) {
                e.preventDefault();
            } else {
                return;
            }
        });

        document.body.classList.remove("notReady");

        /* SWITCH TABS - TRY RUNNING ONCLICK TO LOAD TAB CONTENT IF TAB ACTIVE  */
        if ($(".switch_tab.active").length > 0) {
            let clickScript = $(".switch_tab.active").attr("onclick") || "";
            if (clickScript != "") {
                execute({ dataF: clickScript });
            }
        }
    });

    //var headAmountTmr = setInterval(function () {
    //    refreshHeadAmount();
    //}, 30 * 1000);

    hoverContextMenus();

    $(document).ajaxComplete(function () {
        qTipLoad();
        //activeLoad();
    });

});
/* Document Ready End */
//document.addEventListener('ajaxComplete', function (e) {
//    setTimeout(function () {
//        qTipLoad();
//        activeLoad();
//    }, 300);
//});


window.onbeforeunload = function () {
    let reload = false;
    if (typeof window.performance != "undefined" && typeof window.performance.navigation != "undefined") {
        if (window.performance.navigation.type == 1) { reload = true; }
    }
    if (!reload) {
        body.classList.add("leaving");
    }

};

/* POSTBACK END REQUEST */
var prm = Sys.WebForms.PageRequestManager.getInstance();
prm.add_endRequest(function (s, e) {
    if (localStorage.switchTabsClick) {
        let tab = document.querySelector("[data-id='" + localStorage.switchTabsClick + "']");
        if (tab && !tab.classList.contains("active")) {
            switchTabsClick(localStorage.switchTabsClick)
        }
    }

    fancyScroll();
    formatCurrency();
    activeLoad();
    qTipLoad();
});

function fancyScroll() {
    head.load({ jquery: "/Scripts/smooth-scrollbar.js" }, function () {
        var Scrollbar = window.Scrollbar;
        let fScroll = document.querySelectorAll(".f_scroll");
        if (fScroll) {
            fScroll.forEach(function (f) {
                Scrollbar.init(f, {
                    alwaysShowTracks:true
                });
            });
        }
    });
}

function executeHoverContextMenu(event, el) {
    if (!el.hasClass("active")) {
        let a = el.attr("data-hover");
        execute({ dataF: a, dataP: [el, event] });
    }    
}

function hoverContextMenus() {
    $("*[data-hover]").hover(function (event) {
        let t = $(this);
        const timeout = (t.hasClass('userHdr_switch') || t.closest('.userHdr_switch').length > 0) ? 250 : 0;
        clearTimeout(hoverContextTmr);
        hoverContextTmr = setTimeout(function() {
            executeHoverContextMenu(event, t);
        }, timeout);     
    })
    .mouseleave(function(event) {
        clearTimeout(hoverContextTmr);
    });
}

function getStates() {
    let cboCountry = x0(".cboCountry");
    x0("#txtAddress1").value = '';
    x0("#txtCity").value = '';
    x0("#txtZip").value = '';

    if (cboCountry.value != "") {
        executePost({
            send: [{ action: "kycCountryStates" }],
            data: "code=" + cboCountry.value,
            success: [{ "renderStates": "data" }]
        });
        autocompleteActions();
    }
}

function renderStates(data) {
    let states = data || "";
    let cboState = document.getElementById("cboState");
    if (!cboState) {
        cboState = x0(".cboState");
    }
    if (cboState) {
        cboState.innerHTML = "";

        if (states != "") {
            if (typeof states.ID != "undefined") {
                var opt = document.createElement('option');
                opt.value = states.ID;
                opt.innerHTML = hClean(states.Value);
                cboState.appendChild(opt);
                cboState.setAttribute("readonly", "readonly");
            } else {
                var opt = document.createElement('option');
                opt.value = "";
                opt.textContent = langdict.gl_pChooseState;
                cboState.appendChild(opt);
                cboState.removeAttribute("readonly");
                for (var i = 0; i < states.length; i++) {
                    if (states[i].Value != "") {
                        var opt = document.createElement('option');
                        opt.value = states[i].ID;
                        opt.innerHTML = hClean(states[i].Value);
                        cboState.appendChild(opt);
                    }
                }
            }

            let dswitch = x("div[data-switch]");
            if (dswitch.length > 0) {
                head.ready(["jquery"], function () {
                    let dsw_state = $("div[data-switch='state']");
                    let dsw_postal = $("div[data-switch='postal']");
                    let dsw_city = $("div[data-switch='city']");
                    if (typeof states.ID != "undefined") {
                        /* no state */
                        let cParent = dsw_city.parent();
                        let sParent = dsw_state.parent();
                        let pParent = dsw_postal.parent();
                        dsw_city.before(dsw_state);
                        sParent.append(dsw_postal);
                        pParent.append(dsw_city);
                        dsw_state.addClass("dn");
                    } else {
                        if (dsw_state.hasClass("dn")) {
                            dsw_state.removeClass("dn");
                            let cParent = dsw_city.parent();
                            let pParent = dsw_postal.parent();
                            dsw_state.before(dsw_city);
                            pParent.append(dsw_state);
                            cParent.append(dsw_postal);
                        }
                    }
                });
            }
        }
    }
}

function selStateUSC(element, update) {
    let e_val = element.value;
    let el_update = x0("#" + update);
    if (!el_update) {
        el_update = x0("." + update);
    }
    if (el_update) {
        el_update.value = e_val;
    }
}

function collectFingerprint() {
    //plugin list
    var x = navigator.plugins.length;
    var plugins = '';
    var fonts = '';

    for (var i = 0; i < x; i++) {
        plugins += navigator.plugins[i].name + "~";
    }

    //font list
    var strOnError, style, fonts, count, template, fragment, divs, i, font, div, body, result, e;

    strOnError = "Error";
    style = null;
    fonts = null;
    font = null;
    count = 0;
    template = null;
    divs = null;
    e = null;
    div = null;
    body = null;
    i = 0;

    try {
        style = "position: absolute; visibility: hidden; display: block !important";
        fonts = ["Abadi MT Condensed Light", "Adobe Fangsong Std", "Adobe Hebrew", "Adobe Ming Std", "Agency FB", "Aharoni", "Andalus", "Angsana New", "AngsanaUPC", "Aparajita", "Arab", "Arabic Transparent", "Arabic Typesetting", "Arial Baltic", "Arial Black", "Arial CE", "Arial CYR", "Arial Greek", "Arial TUR", "Arial", "Batang", "BatangChe", "Bauhaus 93", "Bell MT", "Bitstream Vera Serif", "Bodoni MT", "Bookman Old Style", "Braggadocio", "Broadway", "Browallia New", "BrowalliaUPC", "Calibri Light", "Calibri", "Californian FB", "Cambria Math", "Cambria", "Candara", "Castellar", "Casual", "Centaur", "Century Gothic", "Chalkduster", "Colonna MT", "Comic Sans MS", "Consolas", "Constantia", "Copperplate Gothic Light", "Corbel", "Cordia New", "CordiaUPC", "Courier New Baltic", "Courier New CE", "Courier New CYR", "Courier New Greek", "Courier New TUR", "Courier New", "DFKai-SB", "DaunPenh", "David", "DejaVu LGC Sans Mono", "Desdemona", "DilleniaUPC", "DokChampa", "Dotum", "DotumChe", "Ebrima", "Engravers MT", "Eras Bold ITC", "Estrangelo Edessa", "EucrosiaUPC", "Euphemia", "Eurostile", "FangSong", "Forte", "FrankRuehl", "Franklin Gothic Heavy", "Franklin Gothic Medium", "FreesiaUPC", "French Script MT", "Gabriola", "Gautami", "Georgia", "Gigi", "Gisha", "Goudy Old Style", "Gulim", "GulimChe", "GungSeo", "Gungsuh", "GungsuhChe", "Haettenschweiler", "Harrington", "Hei S", "HeiT", "Heisei Kaku Gothic", "Hiragino Sans GB", "Impact", "Informal Roman", "IrisUPC", "Iskoola Pota", "JasmineUPC", "KacstOne", "KaiTi", "Kalinga", "Kartika", "Khmer UI", "Kino MT", "KodchiangUPC", "Kokila", "Kozuka Gothic Pr6N", "Lao UI", "Latha", "Leelawadee", "Levenim MT", "LilyUPC", "Lohit Gujarati", "Loma", "Lucida Bright", "Lucida Console", "Lucida Fax", "Lucida Sans Unicode", "MS Gothic", "MS Mincho", "MS PGothic", "MS PMincho", "MS Reference Sans Serif", "MS UI Gothic", "MV Boli", "Magneto", "Malgun Gothic", "Mangal", "Marlett", "Matura MT Script Capitals", "Meiryo UI", "Meiryo", "Menlo", "Microsoft Himalaya", "Microsoft JhengHei", "Microsoft New Tai Lue", "Microsoft PhagsPa", "Microsoft Sans Serif", "Microsoft Tai Le", "Microsoft Uighur", "Microsoft YaHei", "Microsoft Yi Baiti", "MingLiU", "MingLiU-ExtB", "MingLiU_HKSCS", "MingLiU_HKSCS-ExtB", "Miriam Fixed", "Miriam", "Mongolian Baiti", "MoolBoran", "NSimSun", "Narkisim", "News Gothic MT", "Niagara Solid", "Nyala", "PMingLiU", "PMingLiU-ExtB", "Palace Script MT", "Palatino Linotype", "Papyrus", "Perpetua", "Plantagenet Cherokee", "Playbill", "Prelude Bold", "Prelude Condensed Bold", "Prelude Condensed Medium", "Prelude Medium", "PreludeCompressedWGL Black", "PreludeCompressedWGL Bold", "PreludeCompressedWGL Light", "PreludeCompressedWGL Medium", "PreludeCondensedWGL Black", "PreludeCondensedWGL Bold", "PreludeCondensedWGL Light", "PreludeCondensedWGL Medium", "PreludeWGL Black", "PreludeWGL Bold", "PreludeWGL Light", "PreludeWGL Medium", "Raavi", "Rachana", "Rockwell", "Rod", "Sakkal Majalla", "Sawasdee", "Script MT Bold", "Segoe Print", "Segoe Script", "Segoe UI Light", "Segoe UI Semibold", "Segoe UI Symbol", "Segoe UI", "Shonar Bangla", "Showcard Gothic", "Shruti", "SimHei", "SimSun", "SimSun-ExtB", "Simplified Arabic Fixed", "Simplified Arabic", "Snap ITC", "Sylfaen", "Symbol", "Tahoma", "Times New Roman Baltic", "Times New Roman CE", "Times New Roman CYR", "Times New Roman Greek", "Times New Roman TUR", "Times New Roman", "TlwgMono", "Traditional Arabic", "Trebuchet MS", "Tunga", "Tw Cen MT Condensed Extra Bold", "Ubuntu", "Umpush", "Univers", "Utopia", "Utsaah", "Vani", "Verdana", "Vijaya", "Vladimir Script", "Vrinda", "Webdings", "Wide Latin", "Wingdings"];
        count = fonts.length;
        template = '<b style="display:inline !important; width:auto !important; font:normal 10px/1 \'X\',sans-serif !important">ww</b>' + '<b style="display:inline !important; width:auto !important; font:normal 10px/1 \'X\',monospace !important">ww</b>';
        fragment = document.createDocumentFragment();
        divs = [];
        for (i = 0; i < count; i = i + 1) {
            font = fonts[i];
            div = document.createElement('div');
            font = font.replace(/['"<>]/g, '');
            div.innerHTML = template.replace(/X/g, font);
            div.style.cssText = style;
            fragment.appendChild(div);
            divs.push(div);
        }
        body = document.body;
        body.insertBefore(fragment, body.firstChild);
        result = [];
        for (i = 0; i < count; i = i + 1) {
            e = divs[i].getElementsByTagName('b');
            if (e[0].offsetWidth === e[1].offsetWidth) {
                result.push(fonts[i]);
            }
        }
        // do not combine these two loops, remove child will cause reflow
        // and induce severe performance hit
        for (i = 0; i < count; i = i + 1) {
            body.removeChild(divs[i]);
        }
        fonts = result.join('|');
    } catch (err) {
        fonts = strOnError;
    }

    try {
        //canvas
        var canvas = document.createElement('canvas');
        canvas.width = 330;
        canvas.height = 65;
        var context = canvas.getContext('2d');
        context.fillStyle = "blue";
        context.font = "18px FAKE";
        context.fillText("Cwm fjordbank glyphs vext quiz, \uD83D\uDE00\uD83D\uDE03", 10, 20);
        context.font = "18px Arial";
        context.fillText("Cwm fjordbank glyphs vext quiz, \uD83D\uDE00\uD83D\uDE03", 10, 50);
        var dataURL = canvas.toDataURL();

        //additional parameters
        var jscd = client();

        
        var text = 'plugins=' + plugins +
            '&fonts=' + fonts +
            '&os=' + jscd.os +
            '&osVersion=' + jscd.osVersion +
            '&browser=' + jscd.browser +
            '&browserVersion=' + jscd.browserMajorVersion +
            '&mobile=' + jscd.mobile +
            '&cookies=' + jscd.cookies +
            '&resolution=' + jscd.screen +
            '&canvas=' + dataURL;


        return text;
    }
    catch (err) {
        console.log(err);

        return '';
    }
}

function client() {
    var unknown = '-';
    
    // screen
    var screenSize = '';
    if (screen.width) {
        width = (screen.width) ? screen.width : '';
        height = (screen.height) ? screen.height : '';
        screenSize += '' + width + " x " + height;
    }

    // browser
    var nVer = navigator.appVersion;
    var nAgt = navigator.userAgent;
    var browser = navigator.appName;
    var version = '' + parseFloat(navigator.appVersion);
    var majorVersion = parseInt(navigator.appVersion, 10);
    var nameOffset, verOffset, ix;

    // Opera
    if ((verOffset = nAgt.indexOf('Opera')) != -1) {
        browser = 'Opera';
        version = nAgt.substring(verOffset + 6);
        if ((verOffset = nAgt.indexOf('Version')) != -1) {
            version = nAgt.substring(verOffset + 8);
        }
    }
    // Opera Next
    if ((verOffset = nAgt.indexOf('OPR')) != -1) {
        browser = 'Opera';
        version = nAgt.substring(verOffset + 4);
    }
    // Edge
    else if ((verOffset = nAgt.indexOf('Edge')) != -1) {
        browser = 'Microsoft Edge';
        version = nAgt.substring(verOffset + 5);
    }
    // MSIE
    else if ((verOffset = nAgt.indexOf('MSIE')) != -1) {
        browser = 'Microsoft Internet Explorer';
        version = nAgt.substring(verOffset + 5);
    }
    // Chrome
    else if ((verOffset = nAgt.indexOf('Chrome')) != -1) {
        browser = 'Chrome';
        version = nAgt.substring(verOffset + 7);
    }
    // Safari
    else if ((verOffset = nAgt.indexOf('Safari')) != -1) {
        browser = 'Safari';
        version = nAgt.substring(verOffset + 7);
        if ((verOffset = nAgt.indexOf('Version')) != -1) {
            version = nAgt.substring(verOffset + 8);
        }
    }
    // Firefox
    else if ((verOffset = nAgt.indexOf('Firefox')) != -1) {
        browser = 'Firefox';
        version = nAgt.substring(verOffset + 8);
    }
    // MSIE 11+
    else if (nAgt.indexOf('Trident/') != -1) {
        browser = 'Microsoft Internet Explorer';
        version = nAgt.substring(nAgt.indexOf('rv:') + 3);
    }
    // Other browsers
    else if ((nameOffset = nAgt.lastIndexOf(' ') + 1) < (verOffset = nAgt.lastIndexOf('/'))) {
        browser = nAgt.substring(nameOffset, verOffset);
        version = nAgt.substring(verOffset + 1);
        if (browser.toLowerCase() == browser.toUpperCase()) {
            browser = navigator.appName;
        }
    }
    // trim the version string
    if ((ix = version.indexOf(';')) != -1) version = version.substring(0, ix);
    if ((ix = version.indexOf(' ')) != -1) version = version.substring(0, ix);
    if ((ix = version.indexOf(')')) != -1) version = version.substring(0, ix);

    majorVersion = parseInt('' + version, 10);
    if (isNaN(majorVersion)) {
        version = '' + parseFloat(navigator.appVersion);
        majorVersion = parseInt(navigator.appVersion, 10);
    }

    // mobile version
    var mobile = /Mobile|mini|Fennec|Android|iP(ad|od|hone)/.test(nVer);

    // cookie
    var cookieEnabled = (navigator.cookieEnabled) ? true : false;

    if (typeof navigator.cookieEnabled == 'undefined' && !cookieEnabled) {
        document.cookie = 'testcookie';
        cookieEnabled = (document.cookie.indexOf('testcookie') != -1) ? true : false;
    }

    // system
    var os = unknown;
    var clientStrings = [
        { s: 'Windows 10', r: /(Windows 10.0|Windows NT 10.0)/ },
        { s: 'Windows 8.1', r: /(Windows 8.1|Windows NT 6.3)/ },
        { s: 'Windows 8', r: /(Windows 8|Windows NT 6.2)/ },
        { s: 'Windows 7', r: /(Windows 7|Windows NT 6.1)/ },
        { s: 'Windows Vista', r: /Windows NT 6.0/ },
        { s: 'Windows Server 2003', r: /Windows NT 5.2/ },
        { s: 'Windows XP', r: /(Windows NT 5.1|Windows XP)/ },
        { s: 'Windows 2000', r: /(Windows NT 5.0|Windows 2000)/ },
        { s: 'Windows ME', r: /(Win 9x 4.90|Windows ME)/ },
        { s: 'Windows 98', r: /(Windows 98|Win98)/ },
        { s: 'Windows 95', r: /(Windows 95|Win95|Windows_95)/ },
        { s: 'Windows NT 4.0', r: /(Windows NT 4.0|WinNT4.0|WinNT|Windows NT)/ },
        { s: 'Windows CE', r: /Windows CE/ },
        { s: 'Windows 3.11', r: /Win16/ },
        { s: 'Android', r: /Android/ },
        { s: 'Open BSD', r: /OpenBSD/ },
        { s: 'Sun OS', r: /SunOS/ },
        { s: 'Linux', r: /(Linux|X11)/ },
        { s: 'iOS', r: /(iPhone|iPad|iPod)/ },
        { s: 'Mac OS X', r: /Mac OS X/ },
        { s: 'Mac OS', r: /(MacPPC|MacIntel|Mac_PowerPC|Macintosh)/ },
        { s: 'QNX', r: /QNX/ },
        { s: 'UNIX', r: /UNIX/ },
        { s: 'BeOS', r: /BeOS/ },
        { s: 'OS/2', r: /OS\/2/ },
        { s: 'Search Bot', r: /(nuhk|Googlebot|Yammybot|Openbot|Slurp|MSNBot|Ask Jeeves\/Teoma|ia_archiver)/ }
    ];
    for (var id in clientStrings) {
        var cs = clientStrings[id];
        if (cs.r.test(nAgt)) {
            os = cs.s;
            break;
        }
    }

    var osVersion = unknown;

    if (/Windows/.test(os)) {
        osVersion = /Windows (.*)/.exec(os)[1];
        os = 'Windows';
    }

    switch (os) {
        case 'Mac OS X':
            osVersion = /Mac OS X ([\.\_\d]+)/.exec(nAgt)[1];
            break;

        case 'Android':
            osVersion = /Android ([\.\_\d]+)/.exec(nAgt)[1];
            break;

        case 'iOS':
            osVersion = /OS (\d+)_(\d+)_?(\d+)?/.exec(nVer);
            osVersion = osVersion[1] + '.' + osVersion[2] + '.' + (osVersion[3] | 0);
            break;
    }

    var cl = {
        screen: screenSize,
        browser: browser,
        browserVersion: version,
        browserMajorVersion: majorVersion,
        mobile: mobile,
        os: os,
        osVersion: osVersion,
        cookies: cookieEnabled
    };

    return cl;
}

function trackEvents() {
    if (!localStorage.rdy) {
        localStorage.setItem("rdy", "1")
        var event = new CustomEvent("Ready");
        document.dispatchEvent(event);
    }
}

/* AUTHENTIFICATION OLD // REMOVE AFTER LOGIN PAGE 2FA UPDATED */
var s2fatmr;
function show2fa(x, feeCheck) {
    clearTimeout(s2fatmr);
    s2fatmr = setTimeout(function () {
        head.ready(["jquery"], function () {

            var hash = Date.now() + Math.random();
            var el = "";
            let type = "none";
            let script = "";
            let validate = "";
            let validateBefore = "";

            feeChk = false;
            if (feeCheck != undefined && feeCheck != null) {
                feeChk = feeCheck;
            }

            if (x == "popItPassObject" && typeof popItPassObject != "undefined") {
                type = popItPassObject["2fa"] || "none";
                script = popItPassObject["2farun"] || "";
                validate = ""; // hardcoded to "" blank because it's a second run, validation should already be done
                validateBefore = "";
                delete popItPassObject;
            } else {

                if (typeof x == "object") {
                    el = x;
                } else {
                    el = $("*[onclick^='show2fa']:visible")[0];
                }
                if (typeof el != "undefined") {
                    type = el.getAttribute("data-2fa");
                    script = el.getAttribute("data-2farun");
                }

                if (feeCheck != "success") {
                    validate = el.getAttribute("data-validate") || "";
                    validateBefore = el.getAttribute("data-validateBefore") || "";
                }
            }

            if (validateBefore != "") {
                let frm = $("#" + validateBefore);
                if (frm.length <= 0) {
                    frm = $("." + validateBefore);
                }
                if (frm.length > 0) {
                    let frmFields = frm.find(".req");
                    let pass = true;
                    frmFields.each(function () {
                        let f = $(this);
                        if (f.val() == "") {
                            f.addClass("error");
                            pass = false;
                        }
                    });

                    if (!pass) {
                        return false;
                    }
                }
            }

            if (validate != "" && feeChk != "success") {
                loading ? loading.classList.add("visible") : void 0;
                var validateO = "";
                var valData = "";
                if (validate.indexOf(",") > -1) {
                    console.log("missing multi lo");
                } else {
                    validateO = $("#" + validate);
                    if (validateO.length <= 0) {
                        validateO = $("." + validate);
                    }
                    if (validateO) {
                        if (validateO[0].tagName == "FORM") {
                            valData = validateO.serialize();
                        }
                    }
                }

                $.ajax({
                    type: "POST",
                    url: "/api/Site/walletStartTransferValidate",
                    data: valData,
                    success: function () {
                        loading ? loading.classList.remove("visible") : void 0;

                        /* RUN FEE CHECK BEFORE RUNNING 2FA FUNCTION AGAIN */
                        //if (feeChk && feeChk != "success") { // LEAVE IT LIKE THIS
                        if (feeChk == true) {
                            const fee = document.getElementById("hFee").value || "";
                            const amount = document.getElementById("hTransactionAmount").value || "";
                            const fromID = document.getElementById("fromID").value || "";
                            const toID = document.getElementById("toID").value || "";
                            const CoinFrom = document.getElementById("CoinFrom").value || "";
                            const CoinTo = document.getElementById("CoinTo").value || "";
                            const CoinCurrency = document.getElementById("CoinCurrency").value || "";
                            let hProfileID = document.getElementById("hProfileID");
                            let profID = "";
                            if (hProfileID) {
                                profID = hProfileID.value;
                            }

                            if (fee != "0") {
                                executePost({
                                    send: [{ action: "availableFee" }],
                                    data: "fees=" + fee + "&amount=" + amount + "&fromID=" + fromID + "&toID=" + toID + "&CoinFrom=" + CoinFrom + "&CoinTo=" + CoinTo + "&CoinCurrency=" + CoinCurrency + "&hProfileID=" + profID,
                                    success: [{ "feeValidate": "data" }]
                                });
                            } else {
                                if (type == "none") {
                                    show2faPopup.setup({
                                        type: type
                                    });
                                } else {
                                    show2faPopup.setup({
                                        type: type,
                                        script: script,
                                        hash: hash.toString()
                                    });
                                }
                            }
                        } else {
                            if (type == "none") {
                                show2faPopup.setup({
                                    type: type
                                });
                            } else {
                                show2faPopup.setup({
                                    type: type,
                                    script: script,
                                    hash: hash.toString()
                                });
                            }
                        }


                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        ajaxErrorMulti(data, true);
                        return false;
                    }
                });
            } else {
                /* RUN FEE CHECK BEFORE RUNNING 2FA FUNCTION AGAIN */
                if (feeChk && feeChk != "success") { // LEAVE IT LIKE THIS
                    const fee = document.getElementById("hFee").value || "";
                    const amount = document.getElementById("hTransactionAmount").value || "";
                    const fromID = document.getElementById("fromID").value || "";
                    const toID = document.getElementById("toID").value || "";
                    const CoinFrom = document.getElementById("CoinFrom").value || "";
                    const CoinTo = document.getElementById("CoinTo").value || "";
                    const CoinCurrency = document.getElementById("CoinCurrency").value || "";
                    let hProfileID = document.getElementById("hProfileID");
                    let profID = "";
                    if (hProfileID) {
                        profID = hProfileID.value;
                    }

                    if (fee != "0") {
                        executePost({
                            send: [{ action: "availableFee" }],
                            data: "fees=" + fee + "&amount=" + amount + "&fromID=" + fromID + "&toID=" + toID + "&CoinFrom=" + CoinFrom + "&CoinTo=" + CoinTo + "&CoinCurrency=" + CoinCurrency + "&hProfileID=" + profID,
                            success: [{ "feeValidate": "data" }]
                        });
                    } else {
                        if (type == "none") {
                            show2faPopup.setup({
                                type: type,
                                script: script,
                                hash: hash.toString()
                            });
                        } else {
                            show2faPopup.setup({
                                type: type,
                                script: script,
                                hash: hash.toString()
                            });
                        }
                    }
                } else {
                    if (type == "none") {
                        show2faPopup.setup({
                            type: type,
                            script: script,
                            hash: hash.toString()
                        });
                    } else {
                        show2faPopup.setup({
                            type: type,
                            script: script,
                            hash: hash.toString()
                        });
                    }
                }
            }
        });
    }, 100);
}

var show2faPopup = {
    resize: function () {
        WW = $(window).width();
        WH = $(window).height();

        if (typeof contentHeight == "undefined") {
            contentHeight = $('.s2fa_boxinr').height();
        }
        $('.s2fa_box').css({ "top": (WH / 2) - (contentHeight / 2) + $(window).scrollTop(), "left": (WW / 2) - ($('.s2fa_box').width() / 2) });

        $(window).bind("resize.s2faResizing", function () {
            WW = $(window).width();
            WH = $(window).height();
            show2faPopup.setsize();
        });


    },
    setup: function (options) {
        head.ready(["jquery"], function () {
            // overlaybox will pass settings for secondary popup open / replacement
            if (typeof options.obset == "object") {
                options = options.obset;
                for (var propName in options) {
                    if (options[propName] === null || options[propName] === undefined) {
                        delete options[propName];
                    }
                }
            }
            set2fa = $.extend({
                header: "",
                fields: "",
                passObject: null,
                execute: "",
                executeArg: "",
                type: null,
                content: "",
                customclass: "",
                script: null,
                hash: '',
                data: null,
                width: 380,
                closeOriginalPopup: false,
                onOpen2fa: null,
                hideX: false,
                onClose2fa: function (run) {
                    loading ? loading.classList.add("visible") : void 0;
                    if (run && $.isFunction(show2faPopup.run)) {
                        show2faPopup.run.call(this);
                    } else if (!run && $.isFunction(show2faPopup.norun)) {
                        show2faPopup.norun.call(this);
                    }
                    /* if onClose was passed from Overlaybox - replacement, run it after 2fa onclose func */
                    if (typeof set2fa.onClose != "undefined") {
                        set2fa.onClose.call(this);
                    }
                },
            }, options);
            if (set2fa.fields != "") {

                var text = set2fa.header;
                var form = set2fa.fields;
                //var icon = "<img src='/ui/src/content/icons/app/2fa-icon.svg' class='payBill-confirm-icon' />";

                $(".s2fa_bg").remove();
                $(".s2fa_box").remove();
                /* hide overlaybox */
                $(".OverlayBoxBG").addClass("d-none");
                $(".OverlayBoxWrapper").addClass("d-none");

                var ob = "<div class='s2fa_bg'></div>";
                var obc = "<div class='s2fa_box animated zoomIn animated-fast  " + set2fa.customclass + "'>" +
                    "<div class='s2fa_boxinr'>" +
                    "<div id='popupProfileEditError' class='popupError' style='display:none'></div>" +
                    "<div class='s2fa_content text-center'>" +
                    text +
                    "<form name='frm2fa' id='frm2fa' autocomplete='off'>" +
                    form +
                    "</form>" +
                    "</div>" +
                    "<div class='s2fa_foot'> <a href='javascript:void(0)' onclick='close2fa(true)' class='btn btn-primary'>" + langdict.gl_Confirm + "</a> <a href='javascript:void(0)' onclick='close2fa(false)' class='btn btn-danger'>" + langdict.gl_Cancel + "</a> </div>" +
                    "</div>";
                "</div>";
                $("body").append(ob + obc);

                if ($.isFunction(set2fa.onOpen)) {
                    set2fa.onOpen.call(this);
                }

                setTimeout(function () {
                    show2faPopup.resize();
                    show2faPopup.setsize();
                    show2faPopup.resize();
                    show2faPopup.setsize();
                }, 0);

                $("#frm2fa").find("input").first().focus();

                catchEnterKey(true);
                qTipLoad();
                fancyScroll();
                formatCurrency();
                activeLoad();
            } else {
                let type = set2fa.type || "";
                let sendAmount = localStorage.getItem('sendAmount') || "";
                let saCnfrm = "";
                if (sendAmount != "") {
                    saCnfrm = "<span class='s2fa_amcf db text-center mb-3'>" + langdict.gl_PayingAmount +" <b class='db text-center'>" + formatter(sendAmount) + "</b></span>"
                }

                if (type != "none") {
                    $(".s2fa_bg").remove();
                    $(".s2fa_box").remove();

                    /* hide overlaybox */
                    $(".OverlayBoxBG").addClass("d-none");
                    $(".OverlayBoxWrapper").addClass("d-none");

                    if (set2fa.content != "") {
                        content = set2fa.content;
                    }

                    var ob = "<div class='s2fa_bg'></div>";
                    var obc = "<div class='s2fa_box animated zoomIn animated-fast  " + set2fa.customclass + "'>" +
                        "<div class='s2fa_boxinr'>" +
                        content +
                        "</div>";
                    "</div>";
                    $("body").append(ob + obc);

                    if ($.isFunction(set2fa.onOpen)) {
                        set2fa.onOpen.call(this);
                    }

                    setTimeout(function () {
                        show2faPopup.resize();
                        show2faPopup.setsize();
                        show2faPopup.resize();
                        show2faPopup.setsize();
                    }, 0);


                    catchEnterKey(true);
                    qTipLoad();
                    fancyScroll();
                    formatCurrency();
                    activeLoad();
                } else {
                    close2fa(true);
                }
            }


        });
    }, setsize: function () {
        contentHeight = $('.s2fa_box').outerHeight();
        contentWidth = set2fa.width;
        setWidth = set2fa.width;

        if (WW < contentWidth || WW < setWidth) {
            contentWidth = WW - 60;
            setWidth = WW - 60;
        }

        let extraTop = 40;
        if (set2fa.hideX == true) {
            if (isMobile) {
                extraTop = 10;
            } else {
                extraTop = 0;
            }
        } else {
            extraTop = 37;
        }

        $('.s2fa_box').css({ "width": contentWidth, "height": "auto" });
        if (WH > (contentHeight + (extraTop * 2))) {
            $('body, html').addClass('hideScrollBar');
            $('.s2fa_box').width(setWidth);
            $('.s2fa_box').css({ "position": "fixed", "top": (WH / 2) - (contentHeight / 2), "left": (WW / 2) - (setWidth / 2), "height": "auto" });
        } else {
            /* popup bigger than screen */
            if ($(".OverlayBoxWrapper").length == 0) {
                $('body, html').removeClass('hideScrollBar');
            }
            $('.s2fa_box').width(setWidth);
            $('.s2fa_box').css({ "position": "absolute", "top": $(window).scrollTop() + extraTop, "left": (WW / 2) - (setWidth / 2), "height": "auto" });
            if (WW <= 767) {
                $('.s2fa_box').css({ "marginBottom": "40px" });
            }
            var scrollTop = $(window).scrollTop();
            $(window).bind("scroll.s2faScroll", function () {
                if ($(window).scrollTop() < scrollTop) {
                    $(window).scrollTop(scrollTop);
                }
            });
        }
        catchEnterKey(true);
    }, run: function () {
        if ($(".OverlayBoxWrapper").length == 0) {
            $('body, html').removeClass('hideScrollBar');
        }
        $("#popupProfileEditError").html("");
        $("#popupProfileEditError").hide();

        if (set2fa.fields != "") {
            if (set2fa.passObject != null && set2fa.passObject != "") {
                let originalUrl = set2fa.passObject.url || "";
                let originalData = set2fa.passObject.data || "";
                let frm2fa = document.forms["frm2fa"];
                let newData = "";
                let sendData = originalData;
                if (frm2fa) {
                    newData = $(frm2fa).serialize();
                }

                if (sendData != "" && newData != "") {
                    sendData += "&" + newData;
                }
                $.ajax({
                    type: "POST",
                    url: originalUrl,
                    data: sendData,
                    success: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        /* run execute scripts if there */
                        if (set2fa.execute != "") {
                            let arg = "";
                            if (set2fa.executeArg == "data") {
                                arg = data;
                            } else if (set2fa.executeArg != "") {
                                arg = set2fa.executeArg;
                            }
                            execute({
                                dataF: set2fa.execute,
                                dataP: arg
                            });
                        }

                        /* close 2fa box */
                        $(".OverlayBoxBG").removeClass("d-none");
                        $(".OverlayBoxWrapper").removeClass("d-none");
                        if ($(".OverlayBox").length > 0) {
                            overlayBox.setsize();
                        }
                        $(".s2fa_bg").remove();
                        $(".s2fa_box").remove();

                        if (set2fa.closeOriginalPopup == true) {
                            overlayBoxClose();
                        }

                        $(window).unbind("resize.s2faResizing");
                        $(window).unbind("scroll.s2faScroll");
                        catchEnterKey($(".OverlayBox").length > 0);

                    },
                    error: function (data) {
                        loading ? loading.classList.remove("visible") : void 0;
                        /* parse data just like pa function did on error // to validate or show critical error, etc */
                        paErrorResponse(data);
                        return false;
                    }
                });
            }
        } else {
            executePost({
                send: [{ action: "2fa", type: set2fa.type, h: set2fa.hash.toString().replace(/'/g, '') }],
                data: $(document.forms['frm2fa']).serialize(),
                success: [{ "set2faSuccess": "" + set2fa.type + "," + set2fa.script + "," + set2fa.hash.toString().replace(/'/g, '') + "" }]
            });
        }
    }, norun: function () {
        $('body, html').removeClass('hideScrollBar');
        if ($(".OverlayBoxWrapper").length == 0) {
            //$('body, html').removeClass('hideScrollBar');
            localStorage.removeItem('sendAmount');
        }
        loading ? loading.classList.remove("visible") : void 0;
        $(".OverlayBoxBG").removeClass("d-none");
        $(".OverlayBoxWrapper").removeClass("d-none");
        if ($(".OverlayBox").length > 0) {
            overlayBox.setsize();
        }
        $(".s2fa_bg").remove();
        $(".s2fa_box").remove();

        $(window).unbind("resize.s2faResizing");
        $(window).unbind("scroll.s2faScroll");
        catchEnterKey($(".OverlayBox").length > 0);

        return false;
    }
}

function set2faSuccess(type, script, hash) {
    if (type != "none") {
        var script = script.replace(/~token~/g, "" + hash + "");
        if (script != "") {
            execute({
                dataF: script
            });
        }
        $(".OverlayBoxBG").removeClass("d-none");
        $(".OverlayBoxWrapper").removeClass("d-none");
        if ($(".OverlayBox").length > 0) {
            overlayBox.setsize();
        }
        $(".s2fa_bg").remove();
        $(".s2fa_box").remove();

        $(window).unbind("resize.s2faResizing");
        $(window).unbind("scroll.s2faScroll");
        catchEnterKey($(".OverlayBox").length > 0);

    } else {
        var script = script.replace(/~token~/g, "" + hash + "");
        if (script != "") {
            execute({
                dataF: script
            });
        }
    }

}

function close2fa(run) {
    let r = false;
    if (run == true) { r = true; }
    if ($.isFunction(set2fa.onClose2fa)) {
        set2fa.onClose2fa.call(this, r);
    }
}

function searchAdvanced(element) {
    head.ready(["jquery"], function () {
        if (element) {
            let advanced = element.dataset.advtrig || "";
            let targetAdvanced = x0("[data-adv='" + advanced + "']");
            if (targetAdvanced) {
                if (element.classList.contains("active")) {
                    element.classList.remove("active");
                    targetAdvanced.classList.remove("active");
                    $(document).unbind('deviceSwitchEvent.srchAdvanced');
                } else {
                    let j_ta = $(targetAdvanced);
                    let j_el = $(element);
                    let j_trigCol = j_el.closest("div[class*='col']");
                    let parentRow = j_el.closest(".row");
                    //let place = "";
                    //if (targetAdvanced.dataset.place != null) {
                    //    place = targetAdvanced.dataset.place;
                    //}
                    if (isDesktop) {
                        parentRow.after(j_ta);
                    } else if (isMobile || isTablet) {
                        j_trigCol.before(j_ta);
                    }
                    $(document).bind('deviceSwitchEvent.srchAdvanced', function (e) {
                        if (isDesktop) {
                            parentRow.after(j_ta);
                        } else if (isMobile || isTablet) {
                            j_trigCol.before(j_ta);
                        }
                    });
                    element.classList.add("active");
                    targetAdvanced.classList.add("active");
                }
            }
        }
    });
}

/* SHARED PAGES SCRIPTS */
function profileNetworkGet(el) {
    let coin = el.value;
    executePost({
        send: [{ action: "profilesAvailableNetwork", coinCode: coin }],
        success: [{ "profileNetworkPop": "data" }]
    });
}

function profileNetworkPop(data) {
    let el_cboNetwork = x0("#cboNetwork");
    let cm_cboNetwork = x0(".gsContextMenu[data-update='cboNetwork']");
    if (el_cboNetwork) {
        el_cboNetwork.innerHTML = "";
        if (typeof data == "object" && typeof data[0] == "undefined") {
            data = Object.values({ data });
        }
        let storeID = 0;
        if (typeof data == "object" && data.length > 0) {
            data.forEach(function (dt) {
                let select = "";
                if (dt.Value3 == "True") {
                    storeID = dt.ID;
                    el_cboNetwork.value = dt.ID;
                    select = "selected=\"selected\""
                }
                el_cboNetwork.insertAdjacentHTML('beforeend', '<option value=' + dt.ID + ' ' + select + '>' + dt.ID + '</option>');
            });
        }
        generateContextMenu(el_cboNetwork);
        //updateContextMenu(cm_cboNetwork, storeID);
    }
}
/* SHARED END PAGES SCRIPTS */

/* MISC SCRIPTS */

function autocompleteActions() {
    try {
        if (!document.getElementById("gacScript")) {
            var script = document.createElement('script');
            script.type = 'text/javascript';
            script.id = 'gacScript';
            script.src = 'https://maps.googleapis.com/maps/api/js?key=AIzaSyBgz_aGUM6ptM2A4Rhejg-XnvrVhPDDtlw&libraries=places';
            document.body.appendChild(script);
        } else {
            initAutocomplete();
        }
        var componentForm = {
            street_number: 'long_name',
            route: 'long_name',
            locality: 'long_name',
            sublocality_level_1: 'long_name',
            administrative_area_level_1: 'long_name',
            country: 'long_name',
            postal_code: 'short_name'
        };

        function initAutocomplete() {

            var country = document.getElementById('cboCountry');

            if (country) {
                var countryVal = country[country.selectedIndex].value;

                if (countryVal == "" || countryVal == undefined) { countryVal = ""; }

                var options = {
                    types: ['geocode'],
                    componentRestrictions: { country: countryVal }
                };

                var AddressFiller = document.getElementById('txtAddress1');

                if (typeof AddressFiller != "undefined" && AddressFiller.getAttribute("readonly") != "readonly" && typeof google != "undefined") {
                    autocomplete = new google.maps.places.Autocomplete(AddressFiller, options);
                    autocomplete.addListener('place_changed', fillInAddress);
                }
            }
        }

        function fillInAddress() {

            try {
                var country = document.getElementById('cboCountry');
                var address = document.getElementById('txtAddress1');
                var city = document.getElementById('txtCity');
                var zip = document.getElementById('txtZip');
                var state = document.getElementById('cboState');

                $(address).keypress(function (e) {
                    if (e.which === 13) {
                        return false;
                    }
                });

                var place = autocomplete.getPlace();
                var getAddress = address.value.split(",")[0];
                address.value = getAddress

                for (var i = 0; i < place.address_components.length; i++) {
                    var addressType = place.address_components[i].types[0];
                    if (componentForm[addressType]) {
                        var val = place.address_components[i][componentForm[addressType]];
                        if (typeof val == undefined) {
                            val = "";
                        }

                        var cSelText = country.options[country.selectedIndex].text;

                        if (cSelText == "United States") {
                            if (addressType == "sublocality_level_1") {
                                city.value = val;
                            }
                            if (addressType == "locality") {
                                city.value = val;
                            }
                        } else {
                            if (addressType == "locality") {
                                city.value = val;
                            }
                        }

                        if (addressType == "postal_code") {
                            zip.value = val;
                        }

                        if (addressType == "administrative_area_level_1") {

                            var short = place.address_components[i].short_name;
                            if (cSelText == "United States") {
                                state.querySelector('option[value=' + short + ']').selected = 'selected';
                                //$(state)
                                //    .find('option')
                                //    .filter(function () {
                                //        return this.value == short;
                                //    })
                                //    .prop('selected', true);
                            } else {
                                state.querySelector('option[value=' + short + ']').selected = 'selected';
                            }

                            var sSelText = state.options[state.selectedIndex].text;
                            if (sSelText != val) {
                                city.value = val;
                            }
                        }

                    }
                }
            } catch (ex) { console.log("Problems with Google fillInAddress function: " + ex) }

        }


        function geolocate() {
            if (navigator.geolocation) {
                navigator.geolocation.getCurrentPosition(function (position) {
                    var geolocation = {
                        lat: position.coords.latitude,
                        lng: position.coords.longitude
                    };
                    var circle = new google.maps.Circle({
                        center: geolocation,
                        radius: position.coords.accuracy
                    });
                    autocomplete.setBounds(circle.getBounds());
                });
            }
        }

        function updateAutocomplete(countryCode) {
            var options = {
                componentRestrictions: { country: countryCode }
            };
            autocomplete.setOptions(options);
        }

        document.addEventListener("DOMContentLoaded", function (event) {
            var grab = document.querySelector(".pac-item, .pac-item span");
            if (grab) {
                grab.classList.add("needsclick");
            }
        });

    } catch (ex) { console.log(ex) }
}

// Handle page visibility change events
if (document.visibilityState) {
    document.addEventListener('visibilitychange', handleVisibilityChange, false);
}
let unactTmr;
function handleVisibilityChange() {
    if (document.visibilityState == "hidden") {
        unactTmr = new Date().getTime();
    } else {
        if (typeof unactTmr == "number") {
            let inactiveTime = new Date().getTime() - unactTmr;
            if (inactiveTime > 25 * 1000 * 60) { // 25 minutes
                //window.location.href = "/Login?timeout=1";
                window.location.reload();
            }
        }
    }
}


head.load("/Scripts/fastclick.js", function () {
    if ('addEventListener' in document) {
        FastClick.attach(document.body);
    }
});


var event = new CustomEvent("WebappReady");
document.dispatchEvent(event);