<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { createEventDispatcher, onMount } from 'svelte';
	let randomN = Math.floor(Math.random() * 10000);

	export let id = 'bbEach-' + randomN;
	export let items: any[] = [];
	export let scrollObservingElement: Object | String = window;
	export let itemsPerPage = 50;

	let scrollY;
	let scrollHeight;
	let observerH = 0;
	let observe: any;
	let item: any;
	let isMounted = false;
	let observer;
	let heightEstimate = 0;
	let refTop: any;
	let refBottom;

	let initialItemsPerPage = itemsPerPage;
	let calcV = 0;

	$: if (items && isMounted) {
		itemsPerPage = initialItemsPerPage;
		// update if items array changed (used with search etc)
		handleViewport(0);
	}

	onMount(() => {
		isMounted = true;
		handleObservation();
		handleViewport(0);
	});

	let scrollTmr: NodeJS.Timeout;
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

	let hvTmr;
	const handleViewport = (type: number) => {
		// 1 = scroll, 2 = resize
		hvTmr = setTimeout(() => {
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

			if (refTop) {
				observerH = observerH - refTop.offsetTop;
			}

			if (itemsPerPage > items.length) {
				itemsPerPage = items.length;
				heightEstimate = 0;
			} else {
				let m = (itemsPerPage / items.length) * 100;
				let p = Math.round(items.length / m);
				console.log(m);
				heightEstimate = observerH * p;

				if (scrollY >= Math.abs((scrollHeight - observerH - heightEstimate) * 0.8)) {
					itemsPerPage += initialItemsPerPage;
				}
			}
			calcV += 1;
		}, 0);
	};
</script>

{#key calcV}
	{#if isMounted}
		<span class="db hv_obstop" style="padding-top:{0}px" bind:this={refTop} />
		{#each items as item, index}
			{#if index < itemsPerPage}
				<slot {item} />
			{/if}
		{/each}
		<span class="db hv_obsbtm" style="padding-bottom:{heightEstimate}px" bind:this={refBottom} />
	{/if}
{/key}
