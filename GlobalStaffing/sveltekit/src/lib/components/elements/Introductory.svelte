<script lang="ts">
	import * as introJs from 'intro.js';
	// import 'intro.js/introjs.css';
	import { onMount } from 'svelte';
	import Storage from '$lib/services/utilities/storage';
	// import 'intro.js/themes/introjs-flattener.css';
	// we can make our own themes by coping that file and change them

	interface introSteps {
		element?: string; // element id or class must be unique for expecting work fine
		intro?: string;
		title?: string;
		position?: string;
	}
	export let id: string,
		steps: Array<introSteps> = [];

	const storage = new Storage(),
		showAgainCookie = 'introjs-' + id;

	onMount(() => {
		let _introJs = introJs.default,
			tour = _introJs()
				.setOptions({
					// steps: [
					// 	{
					// 		title: 'Welcome',
					// 		intro: 'Hello World! 👋',
					// 	},
					// 	{
					// 		element: document.querySelector('.card-demo'),
					// 		intro: 'This step focuses on an image',
					// 	},
					// 	{
					// 		title: 'Farewell!',
					// 		element: document.querySelector('.card__image'),
					// 		intro: 'And this is our final step!',
					// 	},
					// ],
					steps: steps,
					exitOnEsc: true,
					showBullets: false,
					showStepNumbers: true,
					autoPosition: true,
					scrollTo: 'tooltip',
					doneLabel: 'Complete',
					dontShowAgainCookie: showAgainCookie, // their dontShowAgainCookie isn't working, it marks as bug
					buttonClass: 'btn btn-warning btn-md px-4'
				})
				.oncomplete(() => {
					// _introJs().setDontShowAgain(true);
					showAgainCookie && storage.setCookie(showAgainCookie, true, 60 * 60 * 24 * 365); // so setting cookie ourself to check its show again condition
				})
				.onexit(() => {
					showAgainCookie && storage.setCookie(showAgainCookie, true, 60 * 60 * 24 * 365);
				});
		if (!storage.getCookie(showAgainCookie)) {
			tour.start();
		}
	});
</script>

<style>
	:global(.introjs-prevbutton) {
		background-color: blueviolet !important;
		color: white !important;
	}
	:global(.introjs-disabled) {
		opacity: 0.5;
		cursor: not-allowed !important;
	}
	:global(.introjs-helperLayer) {
		box-shadow: none;
		outline: 2px solid var(--color-warning) !important;
	}
	:global(.introjs-helperNumberLayer) {
		padding: 0 !important;
	}
</style>
