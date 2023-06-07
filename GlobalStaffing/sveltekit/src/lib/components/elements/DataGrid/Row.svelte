<script lang="ts">
	import { onMount } from 'svelte';

	export let className: string = '';
	export let onClick: VoidFunction | undefined = undefined;
	export let pinCellIndexes: number[] = [];
	export let pinLastCell: boolean = false;
	export let indentLevel: number = 0;
	export let borderless: boolean = false;

	let ref;
	onMount(async () => {
		if (ref) {
			pinCellIndexes.forEach((cellIndex) => {
				const cell = ref.querySelector(`.g-c:nth-child(${cellIndex + 1})`);
				if (cell) {
					cell.classList.add('p-s');
					cell.classList.add('l-l');
				}
			});
			if (pinLastCell) {
				const cell = ref.querySelector(`.g-c:last-child`);
				if (cell) {
					cell.classList.add('p-s');
					cell.classList.add('l-r');
				}
			}
		}
	});
</script>

<div bind:this={ref} class="g-r {className} {indentLevel ? `bbgp_indnt_${indentLevel}` : ''}" {...$$restProps} class:borderless on:click={onClick || undefined}>
	<slot />
</div>

<style>
	:global(.bbgp_indnt_1 .g-c:first-child) {
		padding-left: 15px !important;
	}
	:global(.bbgp_indnt_2 .g-c:first-child) {
		padding-left: 30px !important;
	}
	:global(.bbgp_indnt_3 .g-c:first-child) {
		padding-left: 45px !important;
	}
	:global(.g-r.borderless .g-c) {
		border-top: none !important;
		border-bottom: none !important;
	}
</style>
