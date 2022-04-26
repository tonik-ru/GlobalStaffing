<!--
    BBA Color Selector | Predefined Colors
    Developer: Kawsar Ahmed
    Example of use:
    <ColorSelector bind:selectedColor  />

-->
<script lang="ts">
	export let className: string = '';
	export let size: number = 20;
	export let selectedColor: string = '#ec407a';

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
	};
</script>

<div on:click={() => (open = !open)} class="color m-1 br-100" style="background-color:{selectedColor}; width:{size}px; height:{size}px;" />
{#if open}
	<div class="bbCS d-flex flex-wrap">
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
