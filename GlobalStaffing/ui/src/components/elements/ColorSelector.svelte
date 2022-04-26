<!--
    BBA Color Selector | Predefined Colors
    Developer: Kawsar Ahmed, Nejc Fleimisch Bezlaj
    Example of use:
    <ColorSelector bind:selectedColor  />

-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { SvgIcon } from '../../services/elements';
	export let className: string = '';
	export let size: number = 20;
	export let selectedColor: string = '';

	const dispatch = createEventDispatcher();

	let open = false;
	let colors = [
		// list of 20 colors of hex code
		'#ec407a',
		'#ab47bc',
		'#7e57c2',
		'#5c6bc0',
		'#42a5f5',
		'#29b6f6',
		'#26a69a',
		'#66bb6a',
		'#9ccc65',
		'#d4e157',
		'#ffee58',
		'#ffca28',
		'#ffa726',
		'#ff7043',
		'#8d6e63',
		'#bdbdbd',
		'#78909c',
	];

	const selectColor = (color) => {
		selectedColor = color;
		open = false;

		dispatch('select');
	};
</script>

<div
	on:click={() => (open = !open)}
	class="color m-1 br-100"
	style="{selectedColor ? `background-color:${selectedColor};` : 'border:1px solid var(--border-color);'} width:{size}px; height:{size}px;" />
{#if open}
	<div class="bbCS d-flex flex-wrap">
		<div on:click={() => selectColor('')} class="color m-1 br-100 d-flex align-items-center justify-content-center {className}" style="border:1px solid #a1a1a1; width:{size}px; height:{size}px;">
			<SvgIcon icon="close" size={size - 10} fill="#fff" />
		</div>

		{#each colors as color}
			<div on:click={() => selectColor(color)} class="color m-1 br-100 {className}" style="background-color:{color}; width:{size}px; height:{size}px;" />
		{/each}
	</div>
{/if}

<style>
	.bbCS {
		max-width: 300px;
		padding: 10px;
		border-radius: 5px;
		background-color: #31333a;
		position: absolute;
		z-index: 100;
	}
	.color {
		cursor: pointer;
	}
</style>
