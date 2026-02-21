**Always Apply**

- Focus on coding; keep chat responses minimal unless asked for detail.
- No code comments; let code syntax speak for itself. Do not create documentation files (`README`, `.md`) unless explicitly requested.
- Reuse existing components/utilities and project patterns; scan for similar features before coding; do not reinvent the wheel.
- Keep code minimal; avoid duplicate utilities; prefer extending existing utilities; new utilities belong in `$services/utilities/` and must be exported.
- Keep business logic out of `.svelte` files; `.svelte` should wire UI, stores, and events; business logic belongs in `services.ts`.
- Keep state changes predictable; use `storeUpdate` or existing store helpers, not ad hoc mutation.
- Make the smallest safe change; avoid broad refactors; don’t change unrelated code in the same file.
- Add basic guards and types when touching shared code; avoid `any` unless already used and unavoidable.
- Update shared types in `src/global.d.ts` and enums in `src/lib/services/misc/types.ts` when needed.
- Never use `:hover` styles on mobile; wrap `:hover` in `@media (min-width: 992px) {}`.
- Prefer Tailwind classes or existing `webapp.css` utilities for simple layout; use `<style>` (avoid in general) only for complex custom styles!!!
- For device-specific rendering, prefer `{#if $device.desktop}` / `{#if !$device.desktop}` over Tailwind responsive `hidden lg:*`.
- Avoid inline JS in markup; use named functions in `<script>` for UI-only logic and keep larger logic in `services.ts`.
- Prefer minimal file access; avoid repo-wide searches or opening unrelated files unless clearly needed for the task. If broader search is necessary, keep it targeted and minimal.

**Utility Reuse**

- Search for existing utilities by filename and function name before writing helper code.
- If a utility is missing a small feature, extend the closest module with a new export; keep API consistent; prefer pure functions; add types/guards.
- Only keep helpers local when truly component-specific.
- Reusable logic lives in `$services/utilities/`; pages/components should import utilities and wire UI.
- Common utility areas to check first: API/networking (`fetch.ts`, `data.ts`, `log.ts`), storage/routing (`storage.ts`, `urls.ts`), formatting/dates/math/regex (`format.ts`, `dates.ts`, `math.ts`, `regex.ts`), UI/DOM/UX helpers (`general.ts`, `validate.ts`, `browsersupport.ts`, `mobileUX.ts`, `global.ts`, `notifications.ts`, `tablehandler.ts`, `jsonViewer.js`, `execute.ts`), conversion/crypto (`converter.ts`, `encryptor.ts`), language (`languages.ts`).

**Topic Index**

- When editing any `**/services.ts`, consult `.docs/ai/services-ts.md`.
- When editing any `**/*.svelte`, consult `.docs/ai/svelte-files.md`.
- When adding/modifying Input fields or address autocomplete, consult `.docs/ai/input-component.md`.
- When adding/modifying/styling Button usage, consult `.docs/ai/button-component.md`.
- When implementing mobile slider/wizard UIs, consult `.docs/ai/mobile-slider-wizard.md`.
- When working with scroll behavior, sticky/fixed positioning, or `allowScroll`, consult `.docs/ai/base-shell-containers-scrolling.md`.
- When working on styles, classes, or CSS usage, consult `.docs/ai/styling.md`.
- When needing project structure, stack, or conventions, consult `.docs/ai/project-overview.md`.
