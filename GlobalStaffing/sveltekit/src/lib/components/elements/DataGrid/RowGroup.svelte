<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';

	export let name: string = '';
	export let className: string = '';
	export let onClick: VoidFunction | undefined = undefined;
	export let pin: boolean = false;
	export let height: number | false = 40;
	export let cellCount: number = 1;
	export let indentLevel: number = 0;
	export let toggle: boolean = false;
	export let open: boolean = false;
	export let hideCellsOnToggle: boolean = false;
	export let borderless: boolean = false;

	let ref;
	$: toggled = open;
	let cellsSlot;

	onMount(async () => {});

	const handleToggle = (event) => {
		// Only toggle if no text is selected
		if (!window.getSelection()?.toString()) {
			toggled = !toggled;
		}
	};
</script>

<div
	bind:this={ref}
	class="bb_rowGroup_pre align-vm ai-c g-r position-relative {className} {indentLevel ? `bbgp_indnt bbgp_indnt_${indentLevel}` : ''} {height === false || !height ? 'bb_rowGroup_pre_nhs' : ''}"
	{...$$restProps}
	on:click={onClick || undefined}
	on:click={toggle ? handleToggle : undefined}
	role="cell"
	tabindex="0"
	style={`height:${height}px;`}
	class:active={toggled}
	class:borderless
	class:c-p={toggle}
	class:hideCellsOnToggle
>
	{#if cellCount <= 1 && !$$slots.cells}
		<div
			class="bb_rowGroup_preinner align-vm ai-c d-flex ai-c position-absolute g-c flex-1 jc-between"
			class:position-sticky={pin}
			class:l-l={pin}
			style={height !== false && height ? `height:${height}px;` : ''}
		>
			<div class="d-flex gap-1 ai-c flex-1 jc-between">
				{name}
				{#if toggle}
					<SvgIcon icon="arrow-down" className="transform-animate {toggled ? 'r180' : ''}" size={12} />
				{/if}
			</div>
		</div>
	{:else if $$slots.cells}
		{#if toggle}
			<div class="g-c" class:position-sticky={pin} class:l-l={pin}>
				<div class="bb_rowGroup_preinner align-vm ai-c d-flex ai-c flex-1 jc-between">
					<div class="d-flex gap-1 ai-s flex-1 jc-between">
						{name}
						{#if toggle}
							<SvgIcon icon="arrow-down" className="mt-1 transform-animate {toggled ? 'r180' : ''}" size={12} />
						{/if}
					</div>
				</div>
			</div>
		{/if}
		<!-- IF TOGGLE YOU SHOULD CUT FIRST CELL FROM SLOTTED DATA-->
		<slot name="cells" />
	{:else}
		{#each Array.from(Array(cellCount).keys()) as e, i}
			{#if i === 0}
				<div class="g-c" class:position-sticky={pin} class:l-l={pin}>
					<div class="bb_rowGroup_preinner align-vm ai-c flex-1 jc-between d-flex">
						<div class="d-flex gap-1 ai-c flex-1 jc-between">
							{name}
							{#if toggle}
								<SvgIcon icon="arrow-down" className="transform-animate {toggled ? 'r180' : ''}" size={12} />
							{/if}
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
	.bb_rowGroup_pre:not(.bb_rowGroup_pre_nhs) {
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

	/* @media (min-width: 992px) {
		:global(.bb_rowGroup_pre > .g-c) {
			border-top: 2px solid var(--border-color) !important;
		}
		:global(.bb_rowGroup_pre > .g-c:first-child) {
			border-left: 2px solid var(--border-color) !important;
		}
		:global(.bb_rowGroup_pre > .g-c:last-child) {
			border-right: 2px solid var(--border-color) !important;
		}
	} */

	:global(.bbgp_indnt_1 .bb_rowGroup_preinner) {
		padding-left: 15px !important;
	}
	:global(.bbgp_indnt_2 > .g-c.l-l) {
		padding-left: 30px !important;
	}
	:global(.g-r.active .g-c.l-l) {
		border-bottom: none !important;
	}
	:global(.hideCellsOnToggle.active .g-c:not(:first-child)) {
		color: transparent;
		font-size: 0 !important;
		user-select: none !important;
	}
	:global(.hideCellsOnToggle.active .g-c:not(:first-child) *) {
		display: none;
	}
</style>
