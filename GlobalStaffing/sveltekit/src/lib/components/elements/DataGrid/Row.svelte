<script lang="ts">
	import { onMount } from 'svelte';

	export let className: string = '';
	export let onClick: VoidFunction | undefined;
	export let pinCellIndexes: number[] = [];
	export let pinLastCell: boolean = false;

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

<div bind:this={ref} class="g-r {className}" {...$$restProps} on:click={onClick || undefined}>
	<slot />
</div>
