<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher } from 'svelte';

	export let open = false;
	export let title = '';
	export let text = '';
	export let kind: '' | 'success' | 'form' | 'iframe' | 'warning' | 'error' | 'crystal' | 'full' | 'page' | 'message' | 'noaction' | undefined = '';
	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component this={Modal} bind:open {title} {...$$restProps} {kind} {text} on:close={() => dispatch('close')} on:clickclose={() => dispatch('clickclose')} on:submit>
		{#if $$slots.aboveTitle}
			<slot name="aboveTitle" />
		{/if}
		{#if $$slots.subtitle}
			<slot name="subtitle" />
		{/if}
		{#if $$slots.aboveContent}
			<slot name="aboveContent" />
		{/if}
		<slot />
		{#if $$slots.footSlot}
			<slot name="footSlot" />
		{/if}
	</svelte:component>
{/if}
