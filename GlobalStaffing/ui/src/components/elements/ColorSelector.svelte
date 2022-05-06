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
	export let selectedTextColor: string = '';

	const dispatch = createEventDispatcher();

	let open = false;
	let colors = [
		// list of 20 colors of hex code
		{ bg: '#ec407a', text: '#ffffff' },
		{ bg: '#ab47bc', text: '#ffffff' },
		{ bg: '#7e57c2', text: '#ffffff' },
		{ bg: '#5c6bc0', text: '#ffffff' },
		{ bg: '#42a5f5', text: '#ffffff' },
		{ bg: '#29b6f6', text: '#ffffff' },
		{ bg: '#26a69a', text: '#ffffff' },
		{ bg: '#66bb6a', text: '#ffffff' },
		{ bg: '#9ccc65', text: '#ffffff' },
		{ bg: '#d4e157', text: '#ffffff' },
		{ bg: '#ffee58', text: '#ffffff' },
		{ bg: '#ffca28', text: '#ffffff' },
		{ bg: '#ffa726', text: '#ffffff' },
		{ bg: '#ff7043', text: '#ffffff' },
		{ bg: '#8d6e63', text: '#ffffff' },
		{ bg: '#bdbdbd', text: '#ffffff' },
		{ bg: '#78909c', text: '#ffffff' },
	];
	let bgColors = colors.map((i) => i.bg);

	const selectColor = (index) => {
		selectedColor = colors[index].bg;
		selectedTextColor = colors[index].text;
		open = false;

		dispatch('select');
	};
</script>

<div
	on:click={() => (open = !open)}
	class="color m-1 br-100 {className}"
	style="{selectedColor ? `background-color:${selectedColor};` : 'border:1px solid var(--border-color);'} width:{size}px; height:{size}px;" />
{#if open}
	<div class="bbCS d-flex flex-wrap">
		<div on:click={() => selectColor('')} class="color m-1 br-100 d-flex align-items-center justify-content-center" style="border:1px solid #a1a1a1; width:{size}px; height:{size}px;">
			<SvgIcon icon="close" size={size - 10} fill="#fff" />
		</div>

		{#each bgColors as color, index}
			<div on:click={() => selectColor(index)} class="color m-1 br-100" style="background-color:{color}; width:{size}px; height:{size}px;" />
		{/each}
	</div>
{/if}

<style>
	.bbCS {
		max-width: 275px;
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
