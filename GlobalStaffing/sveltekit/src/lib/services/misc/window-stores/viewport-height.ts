import { browser } from '$app/environment';
import { onMount } from 'svelte';
import { writable } from 'svelte/store';

// Create a writable store for the viewport height
const viewportHeight = writable('100vh');

export const initViewportHeight = () => {
    if (browser) {
        // Function to update viewport height
        const updateHeight = () => {
            console.log('%csrc\lib\services\misc\window-stores\viewport-height.ts:11 "update"', 'color: #007acc;', "update");
            let headerHeight = 0;
            let header:HTMLDivElement | null = document.querySelector('#bbHeader');
            if (header) {
                headerHeight = header.offsetHeight;
            }
            const vh =window.innerHeight * 0.01;
            const vhcotent = (window.innerHeight - headerHeight) * 0.01;
    console.log(headerHeight)
            document.documentElement.style.setProperty('--app-height', `${vh}px`);
            document.documentElement.style.setProperty('--app-content-height', `${vhcotent}px`);
        };

        // Initial update
        updateHeight();
        setTimeout(() => {
            updateHeight();
        }, 300);

        // Update on resize and orientation change
        window.addEventListener('resize', updateHeight);
        window.addEventListener('orientationchange', () => setTimeout(updateHeight, 100));
    }
}
export { viewportHeight }; 