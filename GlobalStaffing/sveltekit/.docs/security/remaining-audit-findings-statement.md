# Remaining Audit Findings – Statement and 1-3-1 Assignments

## Scope

This document applies to the npm audit findings listed below. **Elliptic** is documented separately in `elliptic-dependency-statement.md`.

---

## 1. @sveltejs/kit – XSS via tracked search_params

**Status: Remediated.** Project uses `@sveltejs/kit@2.53.0` (patched).

**Statement**

- **Package:** `@sveltejs/kit` (versions 2.0.0 – 2.20.5 were vulnerable).
- **Advisory:** [GHSA-6q87-84jw-cjhp](https://github.com/advisories/GHSA-6q87-84jw-cjhp) – Cross-site Scripting via tracked `search_params`.
- **Fix:** Upgrade to `@sveltejs/kit@2.20.6` or later. **Applied:** upgraded to 2.53.0 (Svelte 4 retained).
- **Svelte 4 compatibility:** All SvelteKit 2.x releases, including 2.53.0, support Svelte 4 via peer dependency `svelte: ^4.0.0 || ^5.0.0-next.0`.

**1-3-1**

- **1 – Problem:** Kit versions 2.0.0–2.20.5 allowed XSS when `search_params` were reflected unsafely.
- **3 – Options:** Upgrade to 2.20.6+ | Mitigate (sanitize/avoid raw params) | Accept risk.
- **1 – Recommended:** Upgrade to patched Kit 2.x. **Done:** 2.53.0 installed.

---

## 2. Svelte – SSR-related XSS advisories

**Statement**

- **Package:** `svelte` (e.g. ≤ 5.51.4 in advisory; this project uses **Svelte 4**).
- **Advisories:**  
  - [GHSA-m56q-vw4c-c2cp](https://github.com/advisories/GHSA-m56q-vw4c-c2cp) – `<svelte:element>` dynamic tag names not validated in SSR.  
  - [GHSA-f7gr-6p89-r883](https://github.com/advisories/GHSA-f7gr-6p89-r883) – XSS via spread attributes in Svelte SSR.  
  - [GHSA-crpf-4hrx-3jrp](https://github.com/advisories/GHSA-crpf-4hrx-3jrp) – SSR attribute spreading includes inherited prototype properties.
- **Fix (per audit):** Upgrade to `svelte@5.53.3`, which is a **breaking change** (Svelte 5).
- **Project context:** This application **does not use SSR** (e.g. adapter is static/Cloudflare with prerender or similar; no Node/server-side Svelte rendering of user content). We **cannot** upgrade to Svelte 5 at this time due to ecosystem and effort constraints.

**1-3-1**

- **1 – Problem:** Svelte versions in scope have SSR-related XSS issues. We are on Svelte 4; the only fixed version in the advisory is Svelte 5, which we are not adopting yet. Our app does not use SSR.
- **3 – Options:**  
  1. **Upgrade to Svelte 5** – Not feasible at this time; breaking change and large migration.  
  2. **Accept risk with documentation** – Document that we do not use SSR; the vulnerable code paths (SSR `svelte:element`, SSR spread attributes, SSR prototype spreading) are not exercised in our deployment.  
  3. **Monitor** – Track Svelte 4 backports or Svelte 5 migration plan and revisit.
- **1 – Recommended:** **Option 2 – Accept risk with documentation.** We do not use SSR; the reported issues apply to SSR only. Document this in the audit trail and treat as risk-accepted until we migrate to Svelte 5 or a Svelte 4 patch appears.

---

## 3. undici / @sveltejs/adapter-cloudflare – Resource exhaustion

**Statement**

- **Package:** `undici` (&lt; 6.23.0), pulled in via `miniflare` → `wrangler` → `@sveltejs/adapter-cloudflare`.
- **Advisory:** [GHSA-g9mf-h72j-4rw9](https://github.com/advisories/GHSA-g9mf-h72j-4rw9) – Unbounded decompression chain in Node Fetch (Content-Encoding) leading to resource exhaustion.
- **Fix (per audit):** Upgrade to `@sveltejs/adapter-cloudflare@7.2.8`, which is a **breaking change** (major version bump).

**1-3-1**

- **1 – Problem:** Current Cloudflare adapter stack uses an older `undici` that is vulnerable to decompression-based resource exhaustion when handling certain HTTP responses. Impact is mainly in dev/local or serverless environments that use this stack.
- **3 – Options:**  
  1. **Upgrade** – Move to `@sveltejs/adapter-cloudflare@7.x` (e.g. 7.2.8). Requires migration and full regression (build, deploy, Cloudflare bindings).  
  2. **Mitigate** – Limit request sizes or run adapter in constrained environments; document as operational mitigation.  
  3. **Accept risk** – Document that the finding is in the adapter’s transitive Node/undici layer; accept until major upgrade is planned.
- **1 – Recommended:** **Option 3 – Accept risk** for now, with a clear plan to move to **Option 1** when doing the next major adapter upgrade. Document the finding and that remediation is planned via adapter 7.x. If Cloudflare Workers/dev are exposed to untrusted HTTP responses, prioritize Option 1 in the next cycle.

---

## Summary

| Finding | Status |
|--------|--------|
| @sveltejs/kit XSS (search_params) | **Remediated** – upgraded to 2.53.0 |
| Svelte SSR XSS | Accept risk – we do not use SSR; cannot move to Svelte 5 yet |
| undici / adapter-cloudflare | Accept risk for now; plan upgrade to adapter 7.x |

Elliptic is covered in `elliptic-dependency-statement.md`.
