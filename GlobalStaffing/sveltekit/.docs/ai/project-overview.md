When to use: Project structure and coding standards for TEA (Globalstaffing, BBA) SvelteKit app

# GlobalStaffing SvelteKit rules

## What this is

SvelteKit + TypeScript wallet app (web + mobile via Capacitor/PWA). Deploys to Cloudflare Pages or static build (IIS). Sentry enabled.

## Stack basics

- SvelteKit 2.x, Svelte 4.x, TypeScript strict
- Tailwind + legacy Bootstrap + global CSS in `$lib/css/` (component `<style>` last resort)
- Testing: Vitest + Playwright
- Dev server port: 5555

## Use these path aliases

- `$components` -> `src/lib/components`
- `$elements` -> `src/lib/components/elements`
- `$services` -> `src/lib/services`

## Project structure

- `src/routes/(dashboard)` protected
- `src/routes/(login)` auth
- `src/routes/(public)` public
- `src/routes/+layout.ts` app init
- `src/lib/components/` feature components by domain
- `src/lib/components/elements/` shared UI elements - AI should reuse these as much as possible instead of writing new components code!
- `src/lib/services/utilities/` shared utilities - AI should reuse these as much as possible instead of writing new utility code!
- `src/lib/services/misc/` types, themes, boundary helpers
- `src/lib/services/mpcWallet/` mpc wallets. generally AI should not change anything in this folders!

## Core rule: services.ts pattern

- Business logic lives in `services.ts` inside each feature folder.
- UI stays in `.svelte`. Keep UI logic and business logic separate.
- Mobile and web reuse the same `services.ts` logic.

## Utilities you should prefer (import, do not rewrite)

- Stores/state: `$services/utilities/stores` (use `storeUpdate`, avoid direct mutation patterns that bypass updates)
- API: `$services/utilities/fetch` (POSTJSON, POSTJSONSILENT, caching, cancel, purge)
- General UI helpers: `$services/utilities/general` (device, debounce, sleep, scroll, downloads, a11y, actions)
- Storage: `$services/utilities/storage` (localStorage, cookies, localForage, user scoped)
- Format: `$services/utilities/format` (currency, numbers, rounding, parsing)
- Dates: `$services/utilities/dates` (UTC conversions, time ago helpers)
- URLs: `$services/utilities/urls` (gotoAdvanced, query params helpers)
- Validate: `$services/utilities/validate` (form validation)
- Permissions: `$services/utilities/permissions` (check before actions)

## UI conventions

- Build features using `$components` and `$elements` (Input, Button, Modal, GridVirtual, etc).
- For large lists use virtual grid component (GridVirtual).

## Common gotchas

- Prefer `storeUpdate()` or `store.update()` for store changes.
- Always use aliases for imports.
- Use `$device` store for device (desktop/mobile) checks.
- API base URL is handled by fetch utility.
- Form validation uses `required={true}` props + `Validate(containerId)`.
- Prefer BBALoader for blocking, topPageLoader for non blocking.
- Use dates utilities for UTC.

## When implementing features

- Look for an existing feature with the same flow and copy the pattern.
- Put business logic in `services.ts`, keep pages/components thin.
- Reuse utilities and elements before adding new ones.
- Respect permissions before actions.
- Handle loading + errors consistently (custom error handler where needed).
