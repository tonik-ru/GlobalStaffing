<!--
    BBA Color Selector | Predefined Colors
    Developer: Kawsar Ahmed, Nejc Fleimisch Bezlaj
    Example of use:
    <ColorSelector bind:selectedColor  />

-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { SvgIcon } from '../../services/elements';
	import { colors } from '../../services/misc/tagsColors';
	export let className: string = '',
		size: number = 20,
		selectedColor: string = '',
		selectedTextColor: string = '';

	const dispatch = createEventDispatcher();

	let open = false;
	let bgColors = colors.map((i) => i.bg);

	const selectColor = (index) => {
		if (!colors[index]) {
			open = false;
			return;
		} else if (index === '0') {
			selectedColor = '';
			selectedTextColor = '';
			open = false;

			dispatch('select');
			return;
		}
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

		<div on:click={() => selectColor('0')} class="color m-1 br-100 d-flex align-items-center justify-content-center" style="border:1px solid #a1a1a1; width:{size}px; height:{size}px;" />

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
