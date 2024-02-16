<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher, onDestroy } from 'svelte';
	import type { ModalChoices } from './modalHandler';
	import { Label, Ticket, TicketsGroup } from '$lib/services/elements';

	export let id = 0;
	export let open = false;
	export let title = '';
	export let text = '';
	export let kind: 'warning' = 'warning';
	export let choiceLabel: string = '';
	export let choices: ModalChoices[] = [];
	const dispatch = createEventDispatcher();

	$: choiceValue = undefined;

	onDestroy(() => {
		choiceValue = undefined;
	});
</script>

{#if open}
	<svelte:component this={Modal} bind:open {title} {...$$restProps} {kind} {text} on:close={() => dispatch('close')} on:clickclose={() => dispatch('clickclose')} on:submit>
		<slot />
		{#if choiceLabel && choices?.length}
			<div class="d-flex ai-c flex-column">
				<Label text={choiceLabel} />
				<TicketsGroup group="warningChoice{id}" required bind:value={choiceValue}>
					{#each choices as choice}
						<Ticket group="warningChoice{id}" value={choice.value} selectable bind:groupSelectedValue={choiceValue}>
							{choice.text}
							{choice.value}
						</Ticket>
					{/each}
				</TicketsGroup>
			</div>
		{/if}
	</svelte:component>
{/if}
