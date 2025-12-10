<script lang="ts">
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';

	type ColSpreads = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12;
	type SpreadBySize = {
		sm?: ColSpreads;
		md?: ColSpreads;
		lg?: ColSpreads;
		xl?: ColSpreads;
		xxl?: ColSpreads;
	};

	export let spread: ColSpreads = 12;
	export let spreadBySize: SpreadBySize = {} as SpreadBySize;
	export let className = '';
	export let align: 'start' | 'end' | 'center' | undefined = undefined;

	let ref: HTMLDivElement;
	let colSpread: string[] = [];
	let isMounted = false;
	let gridMode: 'flex' | 'col' | 'table' = 'table';
	$: visible = true;
	$: deviceSize = $device.deviceSize;

	$: if (deviceSize) {
		handleCols();
	}

	const handleCols = () => {
		colSpread = [];
		isMounted = false;
		visible = true;

		if (ref) {
			gridMode = ref.closest('.dataGrid')?.classList.contains('mode-flex') ? 'flex' : ref.closest('.dataGrid')?.classList.contains('mode-col') ? 'col' : 'table';
		}

		if (gridMode === 'col') {
			if (spread) {
				colSpread.push(`col-${spread}`);
			} else if (spread === 0) {
				visible = false;
			}
			if (spreadBySize.sm) {
				colSpread.push(`col-sm-${spreadBySize.sm}`);
				if (deviceSize === 'sm' || deviceSize === 'md' || deviceSize === 'lg' || deviceSize === 'xl' || deviceSize === 'xxl') visible = true;
			} else if (spreadBySize.sm === 0 && deviceSize === 'sm') {
				visible = false;
			}
			if (spreadBySize.md) {
				colSpread.push(`col-md-${spreadBySize.md}`);
				if (deviceSize === 'md' || deviceSize === 'lg' || deviceSize === 'xl' || deviceSize === 'xxl') visible = true;
			} else if (spreadBySize.md === 0 && deviceSize === 'md') {
				visible = false;
			}
			if (spreadBySize.lg) {
				colSpread.push(`col-lg-${spreadBySize.lg}`);
				if (deviceSize === 'lg' || deviceSize === 'xl' || deviceSize === 'xxl') visible = true;
			} else if (spreadBySize.lg === 0 && deviceSize === 'lg') {
				visible = false;
			}
			if (spreadBySize.xl) {
				colSpread.push(`col-xl-${spreadBySize.xl}`);
				if (deviceSize === 'xl' || deviceSize === 'xxl') visible = true;
			} else if (spreadBySize.xl === 0 && deviceSize === 'xl') {
				visible = false;
			}
			if (spreadBySize.xxl) {
				colSpread.push(`col-xxl-${spreadBySize.xxl}`);
				if (deviceSize === 'xxl') visible = true;
			} else if (spreadBySize.xxl === 0 && deviceSize === 'xxl') {
				visible = false;
			}
		} else if (gridMode === 'flex') {
			className += '';
		} else if (gridMode === 'table') {
			className += ' g-c';
		}

		isMounted = true;
	};
</script>

{#if isMounted && visible}
	<div
		bind:this={ref}
		class="{colSpread.length ? colSpread.join(' ') : ' '} {className} "
		class:text-right={align === 'end'}
		class:text-left={align === 'start'}
		class:text-center={align === 'center'}
	>
		<slot />
	</div>
{/if}
