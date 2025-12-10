<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import Label from '$lib/components/elements/Label.svelte';
	// import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import Checkbox from '$lib/components/elements/Checkbox.svelte';
	// import MutliSelect from '$lib/components/elements/MultiSelect.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Button from '$lib/components/elements/Button.svelte';

	import { FormatString } from '$lib/services/utilities/format';
	import { fly } from 'svelte/transition';

	export let text: string = 'More';
	export let icon: string = 'outline/filter';
	export let iconSize: number = 10;
	export let size: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' = 'sm';
	export let buttonClass: string = '';
	export let buttonKind: 'default' | 'primary' | 'secondary' | 'success' | 'danger' | 'warning' | 'info' | 'light' | 'dark' | 'link' | 'default wire' = 'default wire';
	export let width: number = 600;

	// export let paneWidth: number;

	let randomN = Math.floor(Math.random() * 10000);
	let id = 'buttonDrawerBtn' + randomN;
	let open = false;
	let filtersWidth = 900;
	let filtersContainer: HTMLElement | null = null;
	let filtersBtn: HTMLElement | null = null;
	let position: { left: number; top: number } = { left: 0, top: 0 };
	onMount(async () => {
		recalc();
		window.addEventListener('resize', recalc);
		window.addEventListener('click', documentClick);
	});

	onDestroy(async () => {
		open = false;
		window.removeEventListener('resize', recalc);
		window.removeEventListener('click', documentClick);
	});

	// $: if (paneWidth) {
	// 	recalc();
	// }

	const recalc = () => {
		filtersBtn = document.getElementById(id);
		let calculatedLeft = filtersBtn?.offsetLeft ?? 0;

		// Ensure the container doesn't go beyond the left edge
		position.left = Math.max(0, calculatedLeft);
		position.top = (filtersBtn?.offsetTop ?? 0) + (filtersBtn?.offsetHeight ?? 0);
	};

	const isInside = (element: HTMLElement, target: HTMLElement) => {
		let current: HTMLElement | null = target;
		let parent = current.parentElement?.parentElement ?? null;
		console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsFilters.svelte:43 parent', 'color: #007acc;', parent);
		while (current) {
			if (current === element) return true;
			if (current.closest('#filtersContainer') || parent?.closest('#filtersContainer') || parent === null) return true;
			current = current.parentElement;
		}
		return false;
	};

	const documentClick = (e: MouseEvent) => {
		if (filtersContainer && !isInside(filtersContainer, e.target as HTMLElement) && filtersBtn && !filtersBtn.contains(e.target as Node)) {
			open = false;
		}
	};
</script>

<Button {id} {text} {icon} kind={buttonKind} className={buttonClass} {size} {iconSize} onClick={() => (open = !open)} />

{#if open}
	<div
		id="filtersContainer"
		bind:this={filtersContainer}
		class="z5 bg-frame b-r shadow-ticket b-1 absolute mt-0 mb-3 flex flex-col gap-2 p-3"
		in:fly={{ y: -50, duration: 150, opacity: 0 }}
		bind:offsetWidth={filtersWidth}
		style="width: {width}px; right:auto; bottom:auto; left:{position.left}px; top:{position.top}px;"
	>
		<div class="mb-1 flex items-center justify-between">
			<h6 class="t-6 m-0 p-0">Filters</h6>
			<div>
				<slot name="buttons" />
				<Button icon="close" kind="white wire" size="xxs" iconSize={12} onClick={() => (open = false)} />
			</div>
		</div>
		<div class="bg-whitesmoke flex flex-row items-center gap-2 p-3">
			<div class="row g-2">
				<slot />
			</div>
		</div>
	</div>
{/if}

<style>
</style>
