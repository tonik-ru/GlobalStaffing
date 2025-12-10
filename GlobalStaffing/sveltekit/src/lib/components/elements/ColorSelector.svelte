<!--
    BBA Color Selector | Predefined Colors
    Developer: , Nejc 
    Example of use:
    <ColorSelector bind:selectedColor  />

-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { colors } from '$lib/services/misc/tagsColors';
	export let className: string = '',
		size: number = 20,
		selectedColor: string = '',
		selectedTextColor: string = '';

	const dispatch = createEventDispatcher();

	let open = false;
	let bgColors = colors.map((i) => i.bg);

	const selectColor = (index: string | number) => {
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
	class="color br-100 m-1 {className}"
	style="{selectedColor ? `background-color:${selectedColor};` : 'border:1px solid var(--border-color);'} width:{size}px; height:{size}px;"
/>
{#if open}
	<div class="bbCS flex flex-wrap">
		<div on:click={() => selectColor('')} class="color br-100 m-1 flex items-center justify-center" style="border:1px solid #a1a1a1; width:{size}px; height:{size}px;">
			<SvgIcon icon="close" size={size - 10} fill="#fff" />
		</div>

		<div on:click={() => selectColor('0')} class="color br-100 m-1 flex items-center justify-center" style="border:1px solid #a1a1a1; width:{size}px; height:{size}px;" />

		{#each bgColors as color, index}
			<div on:click={() => selectColor(index)} class="color br-100 m-1" style="background-color:{color}; width:{size}px; height:{size}px;" />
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
		z-index: 4;
	}
	.color {
		cursor: pointer;
	}
</style>
