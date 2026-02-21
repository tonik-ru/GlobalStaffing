When to use: Scroll and layout container rules - read when working with scroll events, scroll listeners, position sticky/fixed, allowScroll settings, or bbAppShellMain container

# Scroll and Layout Container Architecture

## Body scroll behavior

- `document.body` is NOT scrollable by default
- Body scroll is only enabled on mobile web browsers (non-PWA)
- PWA standalone mode disables body scroll (check `device.pwa_standalone`)
- Desktop always uses container-based scrolling

## Main scroll container

The primary scroll container is `#bbAppShellMain` in `AppShell.svelte`.

```ts
// Scroll target for most pages
const scrollContainer = document.getElementById('bbAppShellMain');
```

## allowScroll / allowScrollMobile route settings

Each route can control scrolling via `+page.ts` or `+layout.ts`:

```ts
return {
  allowScroll: true,        // desktop scroll on bbAppShellMain
  allowScrollMobile: false, // mobile scroll on bbAppShellMain
};
```

- When `allowScroll: true` â†’ bbAppShellMain scrolls on desktop
- When `allowScrollMobile: true` â†’ bbAppShellMain scrolls on mobile
- When both are false â†’ the page component handles its own scroll (virtual lists, custom scroll areas)

## Pages with custom scroll handling

When `allowScroll: false`, the page itself manages scrolling internally:

- Virtual grids/lists with their own scroll containers
- Split-pane layouts where panels scroll independently
- Infinite scroll implementations

Do NOT attach scroll listeners to `window` or `body` on these pages. Attach to the specific scrolling element inside the component.

## Correct scroll listener patterns

### For pages using AppShell scroll (allowScroll: true)

```ts
import { scrollY } from '$lib/stores'; // use the store
// or
const container = document.getElementById('bbAppShellMain');
container?.addEventListener('scroll', handler);
```

### For pages with custom scroll (allowScroll: false)

```ts
// Attach to your specific scroll container
const myScrollArea = document.querySelector('.my-virtual-list');
myScrollArea?.addEventListener('scroll', handler);
```

### Never do this

```ts
// WRONG - body doesn't scroll on desktop/PWA
window.addEventListener('scroll', handler);
document.body.addEventListener('scroll', handler);
```

## Position fixed/sticky considerations

- `position: fixed` elements position relative to viewport (works normally)
- `position: sticky` must be inside the scroll container to work
- For sticky inside bbAppShellMain, element must be direct/near child of scroll container
- For pages with `allowScroll: false`, sticky elements go inside that page's scroll container

## Checking device context

```ts
import { device } from '$lib/services/utilities/general';

if (device.pwa_standalone) {
  // PWA mode - no body scroll
}
if (device.mobile && !device.pwa_standalone) {
  // Mobile browser - body may scroll
}
```

## Store for scroll position

Use `$scrollY` store from AppShell for current scroll position when `allowScroll: true`.
