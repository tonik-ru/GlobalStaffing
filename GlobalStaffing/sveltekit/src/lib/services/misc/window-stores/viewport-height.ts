import { browser } from '$app/environment';
import { onMount } from 'svelte';
import { writable } from 'svelte/store';

// Create a writable store for the viewport height
const viewportHeight = writable('100vh');

if (browser) {
    // Function to update viewport height
    const updateHeight = () => {
        const vh = window.innerHeight * 0.01;
        document.documentElement.style.setProperty('--app-height', `${vh}px`);
    };

    // Initial update
    updateHeight();

    // Update on resize and orientation change
    window.addEventListener('resize', updateHeight);
    window.addEventListener('orientationchange', () => setTimeout(updateHeight, 100));
}

export { viewportHeight }; 