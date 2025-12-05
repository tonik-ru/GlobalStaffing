import { changeColorMode } from '$lib/components/Settings/Personal/Appearance.svelte';
import Storage from './storage';

const HANDLER_KEY = '__themeShortcutHandler';

export class GlobalCommands {
	private storage = new Storage();

	async initialize() {
		this.allowThemeSwitchShortcuts();
	}

	async allowThemeSwitchShortcuts() {
		// Remove existing handler if present (HMR support)
		const existingHandler = (window as any)[HANDLER_KEY];
		if (existingHandler) {
			document.removeEventListener('keydown', existingHandler);
		}

		let lastPress = 0;
		const handler = (e: KeyboardEvent) => {
			if (e.key === 'Shift' && !e.repeat) {
				const now = Date.now();
				if (lastPress && now - lastPress < 500) {
					lastPress = 0;
					const currentMode = this.storage.getCookie('dark');
					console.log('Escape pressed');
					if (currentMode === 'light') {
						changeColorMode('dark');
					} else if (currentMode === 'dark') {
						changeColorMode('system');
					} else {
						changeColorMode('light');
					}
				} else {
					lastPress = now;
				}
			}
		};

		(window as any)[HANDLER_KEY] = handler;
		document.addEventListener('keydown', handler, { passive: true });
	}
}
