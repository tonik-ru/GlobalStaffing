<!--
    BBA Section Reveal
    Developer: Nejc 
    Example of use:
        
-->
<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { scale, fly } from 'svelte/transition';

	export let text: string = 'Other Settings';
	export let textOnShow: string = '';
	export let className: string = '';
	export let size: string = 'sm'; //sm,lg

	export let reveal = false;
	export let preventHide = false;
	export let displayMode = false;
</script>

<div class="BBSR d-flex flex-column ac-c jc-c gap-3 w100 {className} size-{size}">
	{#if reveal || displayMode}
		<div in:fly={{ y: -50, duration: 250 }} class="w100 {displayMode && !reveal ? 'dn-i' : ''}">
			<slot />
		</div>
	{/if}
	<!-- {#if !reveal} -->
	<!-- hide reveal button once revealed // see how public reacts to this feature, if complains bring back option to hide again by removing this IF-->
	{#if !preventHide || (!reveal && preventHide)}
		<span
			class="BBSR_trig c-p text-center ns position-relative"
			on:click={() => (reveal = !reveal)}
			class:active={reveal}
			role="button"
			tabindex="0"
			on:keydown={(e) => e.key == 'Enter' && (reveal = !reveal)}
		>
			<span class="AlignCenter br-100 position-relative t-6 z2 lh-1 d-inline-flex align-self-center flex-row ai-c jc-c gap-2">
				<span class="lh-1">{reveal ? textOnShow || text : text}</span>
				<SvgIcon icon="arrow-down" className={reveal ? 'r180' : ''} size={13} />
			</span>
		</span>
	{/if}
	<!-- {/if} -->
</div>

<style>
	.BBSR_trig > span {
		background: var(--bg-default);
		font-size: 12px;
		padding: 9px 12px;
	}
	.BBSR_trig.size.sm {
		font-size: 11px;
		padding: 6px 12px;
	}
	.BBSR_trig.size.lg {
		font-size: 13px;
		padding: 12px 12px;
	}
	.BBSR_trig:hover > span {
		background: var(--bg-default-hover);
	}
</style>
