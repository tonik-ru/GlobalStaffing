<script lang="ts">
	import { viewportSize, scrollY } from '$lib/services/misc/window-stores/viewport';
	import { onMount, tick, createEventDispatcher, onDestroy } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbVL-' + randomN;
	export let items: any = [];

	export let rowHeight: number = 25;

	export let className: string = '';
	export let topElementClass: string = '';
	export let bottomElementClass: string = '';

	export let start = 0;
	export let end = 0;

	// export let wrapTag = true;
	export let itemClass: string = '';
	export let activeItemClass: string = '';
	export let activeTriggerItemClass: string = 'active';

	const dispatch = createEventDispatcher();

	let rows: any;
	let activeRows: any;
	let contents: any;
	let visible: any[];

	let top = 0;
	let bottom = 0;

	let isMounted = false;

	let frameStartPosition = 0;
	$: viewportHeight = $viewportSize.height;
	$: if (contents) {
		frameStartPosition = contentsPosition();
		calculate();
	}
	$: if ($scrollY || !$scrollY) {
		calculate();
	}
	$: frameHeight = viewportHeight - frameStartPosition + $scrollY - top;

	onMount(() => {
		isMounted = true;
	});

	const calculateTop = () => {
		top = $scrollY < frameStartPosition ? 0 : $scrollY - frameStartPosition;
	};

	const calculateBottom = () => {
		const expectedHeight = items.length * rowHeight;
		bottom = expectedHeight - frameHeight - top;
	};

	const calculate = () => {
		calculateTop();
		calculateBottom();

		calculateVisibleRows();
		assignIndexVisible();
	};

	const calculateVisibleRows = () => {
		const expectedRowsFit = frameHeight / rowHeight;
		const startRow = Math.ceil(top / rowHeight);
		const expectedHeight = items.length * rowHeight;

		const endRows = $scrollY >= expectedHeight ? items.length : Math.ceil($scrollY / rowHeight);

		// console.log(top, startRow);
		start = startRow;
		end = expectedRowsFit + endRows;
	};

	const assignIndexVisible = () => {
		visible = items.slice(start, end).map((data: any, i: number) => {
			return { index: i + start, data };
		});
		return visible;
	};

	const contentsPosition = () => {
		const startPosition = contents.getBoundingClientRect().top;
		return startPosition;
	};

	const getRows = async () => {
		if (!itemClass) {
			rows = document.getElementsByTagName('svelte-virtual-list-row');
		} else {
			let topPad = document.getElementById('t-' + id);
			let bottomPad = document.getElementById('b-' + id);
			if (topPad && bottomPad) {
				rows = document.getElementsByClassName(itemClass);
				activeRows = document.getElementsByClassName(activeItemClass);
			}
		}
	};
</script>

<div id={'t-' + id} class={topElementClass} bind:this={contents} style="height:{top}px;" />
{#if isMounted}
	{#each visible as row (row.index)}
		{#if !itemClass}
			<svelte-virtual-list-row class={className}>
				<slot item={row.data} index={row.index}>Missing template</slot>
			</svelte-virtual-list-row>
		{:else}
			<slot item={row.data} index={row.index}>Missing template</slot>
		{/if}
	{/each}
{/if}
<div id={'b-' + id} class={bottomElementClass} style="height:{bottom}px;" />

<style>
	svelte-virtual-list-row {
		overflow: hidden;
	}
</style>
