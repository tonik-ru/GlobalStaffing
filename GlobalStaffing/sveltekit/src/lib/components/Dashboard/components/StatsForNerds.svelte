<script lang="ts">
	import { accountInformation, themeID } from '$lib/services/utilities/stores';
	import { isProduction, device } from '$lib/services/utilities/general';
	import { version } from '$app/environment';
	import { assets } from '$lib/services/utilities/general';
	import Storage from '$lib/services/utilities/storage';
	import { onMount, onDestroy } from 'svelte';
	import { eTestingLevel } from '$lib/services/misc/types';

	const storage = new Storage();
	let nerdsBoxActive = false;
	let nerdsBoxPosition = { x: 0, y: 0 };
	let nerdsBoxRotation = 0;
	let nerdsBoxScale = 1;
	let nerdsBoxTimer: NodeJS.Timeout;
	let nerdsBoxMessage = '';
	let mousePosition = { x: 0, y: 0 };
	let hasPlayedBefore = false;

	const COOKIE_NAME = 'nerds_box_played';

	const messages = [
		"Peek-a-boo! 👀",
		"Over here! 🎭",
		"Miss me? 😄",
		"*giggles* 🤭",
		"Catch me if you can! 🦋",
		"Whoosh! ✨",
		"Na na na na na! 🎵"
	];

	onMount(() => {
		if ($device.desktop) {
			hasPlayedBefore = storage.getCookie(COOKIE_NAME) === 'true';
			if (!hasPlayedBefore) {
				window.addEventListener('mouseup', clearSelection);
			}
		}
	});

	onDestroy(() => {
		window.removeEventListener('mouseup', clearSelection);
		if (nerdsBoxTimer) clearTimeout(nerdsBoxTimer);
	});

	const getNextPosition = () => {
		const box = document.getElementById('neeerds');
		if (!box) return { x: 0, y: 0 };

		const boxRect = box.getBoundingClientRect();
		const viewportWidth = window.innerWidth;
		const viewportHeight = window.innerHeight;
		
		// Get original box position (before any transforms)
		const originalLeft = boxRect.left - nerdsBoxPosition.x;
		const originalTop = boxRect.top - nerdsBoxPosition.y;
		
		// Maximum movement radius
		const maxRadius = 500;
		
		// Get random angle and distance within radius
		const angle = Math.random() * Math.PI * 2;
		const distance = Math.random() * maxRadius;
		
		// Calculate new position relative to original position
		let newX = distance * Math.cos(angle);
		let newY = distance * Math.sin(angle);
		
		// Ensure we stay in viewport (keep 80% of box visible)
		const minVisible = Math.min(boxRect.width * 0.8, boxRect.height * 0.8);
		newX = Math.max(-originalLeft + minVisible, Math.min(viewportWidth - originalLeft - minVisible, newX));
		newY = Math.max(-originalTop + minVisible, Math.min(viewportHeight - originalTop - minVisible, newY));
		
		return { x: newX, y: newY };
	};

	let moveTimeout: NodeJS.Timeout;
	const playPeekaboo = () => {
		if (!nerdsBoxActive) return;

		// Change position
		nerdsBoxPosition = getNextPosition();
		
		// Add gentle rotation and scaling
		const randomRotation = (Math.random() - 0.5) * 10;
		nerdsBoxRotation = randomRotation;
		nerdsBoxScale = 1 + Math.random() * 0.1;
		
		// Show new message
		nerdsBoxMessage = messages[Math.floor(Math.random() * messages.length)];

		// Schedule next move
		moveTimeout = setTimeout(playPeekaboo, 800);
	};

	const handleSelectionStart = (event: Event) => {
		// If they've played before, allow normal selection
		if (hasPlayedBefore) {
			return true;
		}

		// Only prevent default and clear selection if game hasn't been played
		event.preventDefault();
		
		if (!nerdsBoxActive) {
			nerdsBoxActive = true;
			nerdsBoxMessage = "Let's play peek-a-boo! 🎮";
			clearSelection();
			
			// Start the game
			playPeekaboo();
			
			// Stop after 6 seconds
			if (nerdsBoxTimer) clearTimeout(nerdsBoxTimer);
			nerdsBoxTimer = setTimeout(() => {
				nerdsBoxActive = false;
				nerdsBoxMessage = 'Ok, Ok...that was fun...go ahead 🐞';
				nerdsBoxPosition = { x: 0, y: 0 };
				nerdsBoxRotation = 0;
				nerdsBoxScale = 1;
				if (moveTimeout) clearTimeout(moveTimeout);
				
				// Set the cookie so they don't have to play again
				storage.setCookie(COOKIE_NAME, 'true', 60 * 60 * 24 * 30);
				hasPlayedBefore = true;
			}, 6000);
		}
		return false;
	};

	const clearSelection = () => {
		if (hasPlayedBefore) return;
		if (window.getSelection) {
			window.getSelection()?.removeAllRanges();
		}
		return false;
	};
</script>

{#if !isProduction || window?.location.host.startsWith('stage.') || window?.location.host.indexOf('globaltest') > -1 || $accountInformation.testingLevel === eTestingLevel.Alpha}
	<div
		id="neeerds"
		class="bg-white p-3 ss b-r statsfornerds {nerdsBoxActive ? 'playing' : ''}"
		style="background:url({assets}/content/images/nocache/circuit.gif) white !important;background-size: cover !important;background-position-x: 285px !important;{nerdsBoxActive ? `transform: translate(${nerdsBoxPosition.x}px, ${nerdsBoxPosition.y}px) rotate(${nerdsBoxRotation}deg) scale(${nerdsBoxScale});` : ''}"
		on:mousedown={handleSelectionStart}
		on:selectstart={handleSelectionStart}
		on:select|preventDefault
		on:mouseup|preventDefault
	>
		<span class="t-6 fs100 db lh-sm ns">Stats For Nerds</span>
		<span class="t-6 fs80 db lh-1 mb-2 ns">Not visible to others</span>
		{#if nerdsBoxMessage}
			<span class="t-6 fs90 db lh-1 mb-2 text-primary ns">{nerdsBoxMessage}</span>
		{/if}
		<div class="d-flex flex-column fs80">
			<span>Version: {process.env.__AppVersionView__ ?? process.env.__AppVersion__} | {version}</span>
			<span>{$accountInformation.customerName} ({$accountInformation.cid})</span>
			<span>{$accountInformation.firstName} ({$accountInformation.uid})</span>
			<span>ThemeID: {$themeID}</span>
			<span>IconsHash: {process.env.__ICONSVERSION__}</span>
		</div>
	</div>
{/if}

<style>
	:global(html[data-theme='dark'] .statsfornerds) {
		filter: invert(0.95);
		box-shadow: none !important;
	}
	:global(html[data-theme='dark'] .statsfornerds > *) {
		filter: invert(1);
		color: white !important;
		opacity: 1;
	}

	:global(#neeerds) {
		position: relative;
		transform-origin: center center;
		transition: transform 0.1s ease-out;
	}

	:global(#neeerds.playing) {
		position: relative;
		z-index: 1000;
	}
</style> 