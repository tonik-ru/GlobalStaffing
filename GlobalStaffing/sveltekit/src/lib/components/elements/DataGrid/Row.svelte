<script lang="ts">
	import { onMount } from 'svelte';
	import { validateClickableTargets } from '$services/utilities/validate';
	export let className: string = '';
	export let onClick: VoidFunction | undefined = undefined;
	export let pinCellIndexes: number[] = [];
	export let pinLastCell: boolean = false;
	export let indentLevel: number = 0;
	export let borderless: boolean = false;
	export let singleCell: boolean = false;
	export let singleCellWidth: number = 0;
	export let active: boolean = false;
	export let isHeader: boolean = false;

	let gridMode: 'flex' | 'col' | 'table' = 'table';

	let ref;
	onMount(async () => {
		if (ref) {
			gridMode = ref.closest('.dataGrid')?.classList.contains('mode-flex') ? 'flex' : ref.closest('.dataGrid')?.classList.contains('mode-col') ? 'col' : 'table';
			pinCellIndexes.forEach((cellIndex) => {
				const cell = ref.querySelector(`.g-c:nth-child(${cellIndex + 1})`);
				if (cell) {
					cell.classList.add('position-sticky');
					cell.classList.add('l-l');
				}
			});
			if (pinLastCell) {
				const cell = ref.querySelector(`.g-c:last-child`);
				if (cell) {
					cell.classList.add('position-sticky');
					cell.classList.add('l-r');
				}
			}
		}
	});

	const handleClick = (e: MouseEvent) => {
		if (onClick && validateClickableTargets(e)) {
			onClick();
		} else {
			e.preventDefault();
		}
	};
</script>

<div
	bind:this={ref}
	class=" g-r {isHeader ? 'g-h' : ''} {className} {indentLevel ? `pog bbgp_indnt_${indentLevel}` : ''} mode-{gridMode} "
	{...$$restProps}
	class:borderless
	class:singleCell
	data-active={active}
	class:row={gridMode === 'col'}
	on:click={handleClick}
	role="cell"
	tabindex="0"
>
	{#if singleCell}
		<div class=" col-12">
			<div class="g-c_singleCell g-c d-flex flex-column flex-1 bg-frame gap-1" style={singleCellWidth ? `width:${singleCellWidth - 15}px` : ''}>
				<slot />
			</div>
		</div>
	{:else}
		<slot />
	{/if}
</div>

<style>
	:global(.bbgp_indnt_1 .g-c:first-child) {
		padding-left: 15px !important;
	}
	:global(.bbgp_indnt_2 .g-c:first-child) {
		padding-left: 25px !important;
	}
	:global(.bbgp_indnt_3 .g-c:first-child) {
		padding-left: 45px !important;
	}
	:global(.g-r.borderless .g-c) {
		border-top: none !important;
		border-bottom: none !important;
	}

	:global(.g-r_singleCellWrap) {
		max-width: 0px !important;
		width: 0px !important;
		overflow: visible !important;
	}
	.g-c_singleCell {
		border-bottom: 1px solid var(--border-color);
	}

	.g-r[data-active='true'] {
		background-color: var(--table-tr-active);
	}
</style>
