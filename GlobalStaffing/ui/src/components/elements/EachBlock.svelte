<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { createEventDispatcher, onMount } from 'svelte';
	let randomN = Math.floor(Math.random() * 10000);

	export let id = 'bbEach-' + randomN;
	export let items = [];
	export let scrollObservingElement: Object | String = window;
	export let itemsPerPage = 50;

	let scrollY;
	let scrollHeight;
	let observerH = 0;
	let observe;
	let item;
	let isMounted = false;
	let observer;

	onMount(() => {
		isMounted = true;
		handleObservation();
		handleViewport(0);
	});

	let scrollTmr;
	const handleObservation = () => {
		if (scrollObservingElement === window) {
			observe = window;
		} else {
			observe = document.getElementById(`${scrollObservingElement}`);
			if (!observe) {
				observe = document.querySelector(`.${scrollObservingElement}`);
			}
		}

		if (observe) {
			observe.onscroll = () => {
				clearTimeout(scrollTmr);
				scrollTmr = setTimeout(() => {
					handleViewport(1);
				}, 50);
			};
			observe.onresize = () => {
				clearTimeout(scrollTmr);
				scrollTmr = setTimeout(() => {
					handleViewport(2);
				}, 50);
			};
		}
	};

	const handleViewport = (type) => {
		// 1 = scroll, 2 = resize
		if (type === 2) {
			observerH = observe.clientHeight;
			scrollY = observe.scrollTop;
			scrollHeight = observe.scrollHeight;
		} else if (type === 1) {
			scrollY = observe.scrollTop;
			scrollHeight = observe.scrollHeight;
		} else {
			observerH = observe.clientHeight;
			scrollY = observe.scrollTop;
			scrollHeight = observe.scrollHeight;
		}

		if (scrollY >= (scrollHeight - observerH) * 0.9) {
			itemsPerPage += itemsPerPage;
		}
	};
</script>

{#if isMounted}
	{#each items as item, index}
		{#if index < itemsPerPage}
			<slot {item} />
		{/if}
	{/each}
{/if}
