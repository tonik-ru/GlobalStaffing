<script lang="ts">
	import * as introJs from 'intro.js';
	import 'intro.js/introjs.css';
	import { onMount } from 'svelte';
	// import 'intro.js/themes/introjs-flattener.css';
	// we can make our own themes by coping that file and change them

	interface introSteps {
		element: string;
		intro?: string;
		title?: string;
		position?: string;
	}
	export let steps: Array<introSteps> = [];

	onMount(() => {
		let _introJs = introJs.default;
		// _introJs().start();

		_introJs()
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
				autoPosition: true,
				scrollTo: 'tooltip',
				buttonClass: 'btn btn-warning btn-md px-4',
			})
			.start();
	});
</script>

<style>
	:global(.introjs-prevbutton) {
		background-color: blueviolet !important;
		color: white !important;
	}
	:global(.introjs-helperLayer) {
		box-shadow: none;
		outline: 2px solid var(--color-warning) !important;
	}
</style>
