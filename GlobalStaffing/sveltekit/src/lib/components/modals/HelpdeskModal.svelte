<script lang="ts">
	import { onMount } from 'svelte';
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher } from 'svelte';
	import Helpdesk from '../Helpdesk/Helpdesk.svelte';
	import { Helpdesk as HD, HelpdeskInterface } from '../Helpdesk/services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	export let open = false;
	export let taskID = 0; // *see IDs binding below
	export let priorityID = 3;
	export let title = '';
	export let text = '';
	export let addonData: any = undefined;
	export let kind = '';

	const dispatch = createEventDispatcher();
	const core = new HD();
	let loaded = false;
	let type = 'sce';
	let subtype = undefined;
	let viewTicket = undefined;
	let hidePrimaryButton = true;

	onMount(async () => {
		$HelpdeskInterface.ticket.taskID = taskID;
		$HelpdeskInterface.ticket.priorityID = priorityID;

		await core.embeddedHelpDesk();
		title = $HelpdeskInterface.objects.embeddedData.title;
		hidePrimaryButton = $HelpdeskInterface.objects.embeddedData.hidePrimaryButton;
		kind = $HelpdeskInterface.objects.embeddedData.kind;
		loaded = true;

		// * handle TASK ID
		// 1 = Account Issue
		// 2 = Transaction Issue
		// 3 = General Issue
	});

	const handleClose = () => {
		core.exitTicket('modal');
		open = false;
	};
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{title}
		widget
		actionText={$HelpdeskInterface.objects.zammadTicketData !== undefined && $HelpdeskInterface.objects.zammadTicketData.type == 'viewTicket'
			? $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'
				? 'Mark Resolved'
				: 'Close'
			: 'Submit'}
		actionKind={$HelpdeskInterface.objects.zammadTicketData !== undefined && $HelpdeskInterface.objects.zammadTicketData.type == 'viewTicket'
			? $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'
				? 'success round'
				: 'primary round'
			: 'primary round'}
		{hidePrimaryButton}
		{kind}
		validate="sup_ticket"
		{text}
		on:submit={() => {
			$HelpdeskInterface.objects.zammadTicketData !== undefined && $HelpdeskInterface.objects.zammadTicketData.type == 'viewTicket'
				? core.resolveTicket($HelpdeskInterface.objects.ticket)
				: (core.submitTicket(), dispatch('submit'));
		}}
		on:close={handleClose}
		on:close={() => {
			dispatch('close');
		}}
		on:clickclose={() => dispatch('clickclose')}
	>
		{#if loaded}
			<Helpdesk {taskID} isModal {addonData} on:close={handleClose} />
		{:else}
			<ActivityLoader />
		{/if}
	</svelte:component>
{/if}
