<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import { createEventDispatcher } from 'svelte';

	export let open = false;
	export let title = '';
	export let text = '';
	export let width = 900;
	export let actionText = '';
	export let kind: 'crystal' | 'full' | 'page' | 'message' | 'warning' | 'form' | 'noaction' | 'success' | 'error' | 'iframe' | '' = 'full';

	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{text}
		{title}
		{width}
		{kind}
		actionText={actionText ? actionText : undefined}
		message={!actionText ? true : undefined}
		singleAction={!actionText ? true : undefined}
		on:close={() => dispatch('close')}
		on:clickclose={() => dispatch('clickclose')}
	>
		<div slot="subtitle" class="w100" class:dn-i={!$$slots.subtitle}><slot name="subtitle" /></div>
		<slot />
		<!-- <slot name="footSlot" /> -->
	</svelte:component>
{/if}

<style>
</style>
