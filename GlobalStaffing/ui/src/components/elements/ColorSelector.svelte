<!--
    BBA Color Selector | Predefined Colors
    Developer: Kawsar Ahmed
    Example of use:
    <ColorSelector bind:selectedColor  />

-->
<script lang="ts">
	export let className: string = '';
	export let size: number = 30;
	export let selectedColor: string = '#e6194b';

	let open = false;
	let colors = [
		// list of 20 colors of hex code
		'#e6194b',
		'#3cb44b',
		'#ffe119',
		'#4363d8',
		'#f58231',
		'#911eb4',
		'#46f0f0',
		'#f032e6',
		'#bcf60c',
		'#fabebe',
		'#008080',
		'#e6beff',
		'#9a6324',
		'#fffac8',
		'#800000',
		'#aaffc3',
		'#808000',
		'#ffd8b1',
		'#000075',
		'#808080',
		'#ffffff',
		'#000000',
	];

	const selecColor = (color) => {
		selectedColor = color;
	};
</script>

<div on:click={() => (open = !open)} class="color m-1 br-100" style="background-color:{selectedColor}; width:{size}px; height:{size}px;" />
{#if open}
	<div class="bbCS d-flex flex-wrap">
		{#each colors as color}
			<div on:click={() => selecColor(color)} class="color m-1 br-100 {className}" style="background-color:{color}; width:{size}px; height:{size}px;" />
		{/each}
	</div>
{/if}

<style>
	.bbCS {
		width: 325px;
		padding: 10px;
		border-radius: 20px;
		background-color: dimgrey;
		position: absolute;
	}
	.color {
		cursor: pointer;
	}
</style>
