<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';

	export let name: string = '';
	export let className: string = '';
	export let onClick: VoidFunction | undefined = undefined;
	export let pin: boolean = false;
	export let toggle: boolean = false;
	export let height: number = 40;
	export let cellCount: number = 1;

	let ref;
	let toggled = false;
	onMount(async () => {});

	const handleToggle = () => {
		toggled = !toggled;
	};
</script>

<div
	bind:this={ref}
	class="bb_rowGroup_pre align-vm ai-c g-r p-r {className}"
	{...$$restProps}
	on:click={onClick || undefined}
	on:click={toggle ? handleToggle : undefined}
	style={`height:${height}px;`}
	class:active={toggled}
	class:c-p={toggle}
>
	{#if cellCount <= 1}
		<div class="bb_rowGroup_preinner align-vm ai-c d-flex ai-c p-a g-c fs85 ns" class:p-s={pin} class:l-l={pin} style={`height:${height}px;`}>
			<div class="d-flex gap-1 ai-c">
				{#if toggle}
					<SvgIcon icon="arrow-down" className="transform-animate {toggled ? 'r180' : ''}" size={12} />
				{/if}
				{name}
			</div>
		</div>
	{:else}
		{#each Array.from(Array(cellCount).keys()) as e, i}
			{#if i === 0}
				<div class="g-c" class:p-s={pin} class:l-l={pin}>
					<div class="bb_rowGroup_preinner align-vm ai-c d-flex ai-c fs85 ns">
						<div class="d-flex gap-1 ai-c">
							{#if toggle}
								<SvgIcon icon="arrow-down" className="transform-animate {toggled ? 'r180' : ''}" size={12} />
							{/if}
							{name}
						</div>
					</div>
				</div>
			{:else}
				<div class="g-c" />
			{/if}
		{/each}
	{/if}
</div>
{#if !toggle || (toggle && toggled)}
	<slot />
{/if}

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
