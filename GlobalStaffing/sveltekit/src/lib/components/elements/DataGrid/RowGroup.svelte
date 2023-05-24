<script lang="ts">
	import { onMount } from 'svelte';

	export let name: string = '';
	export let className: string = '';
	export let onClick: VoidFunction | undefined = undefined;
	export let pin: boolean = false;
	export let height: number = 40;

	let ref;
	onMount(async () => {});
</script>

<div bind:this={ref} class="bb_rowGroup_pre align-vm ai-c g-r p-r {className}" {...$$restProps} on:click={onClick || undefined} style={`height:${height}px;`}>
	<div class="bb_rowGroup_preinner align-vm ai-c d-flex ai-c p-a g-c fs85" class:p-s={pin} class:l-l={pin} style={`height:${height}px;`}>
		{name}
	</div>
</div>
<slot />

<style>
	.bb_rowGroup_pre {
		height: 40px;
	}
	.bb_rowGroup_preinner {
		z-index: 2;
		width: 100%;
		left: 0;
		padding-top: 0 !important;
		padding-bottom: 0 !important;
		border: none !important;
		font-weight: 600 !important;
	}
</style>
