<script lang="ts">
	import { onMount } from 'svelte';
	import { Modal } from '../../services/elements';
	import _ from '../../services/utilities/languages';
	import { createEventDispatcher } from 'svelte';
	import Helpdesk from '../Helpdesk/Helpdesk.svelte';
	import { Helpdesk as HD, HelpdeskInterface } from '../Helpdesk/services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	export let open = false;
	export let taskID = 0; // *see IDs binding below
	export let title = '';
	export let text = '';
	export let addonData = undefined;

	const dispatch = createEventDispatcher();
	const core = new HD();
	let loaded = false;
	let type = 'sce';
	let subtype = undefined;
	let viewTicket = undefined;
	let hidePrimaryButton = true;

	onMount(async () => {
		// let data = await core.loadTickets();
		// let tasks = data && data.boards[0] ? data.boards[0].tasks : [];
		// for (let task of tasks) {
		// 	let taskName = task.Value.toLowerCase().trim();
		// 	if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
		// 		taskID = task.ID;
		// 		break;
		// 	}
		// }

		if (addonData.zammad !== undefined && addonData.zammad.type == 'viewTicket') {
			let data = await core.loadTickets();
			let tasks = data && data.boards[0] ? data.boards[0].tasks : [];
			for (let task of tasks) {
				let taskName = task.Value.toLowerCase().trim();
				if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
					taskID = task.ID;
					break;
				}
			}
			let i = data.tickets.findIndex((e) => {
				return e.assetID === addonData.zammad.id;
			});
			if (i >= 0) {
				viewTicket = await core.viewTicket(i);
				// msg = $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() !== 'resolved' ? false : true;
				title = 'Ticket ID: ' + $HelpdeskInterface.objects.ticket.id;
				hidePrimaryButton = true;
				// console.log(msg);
			}
		} else {
			let data = await core.getBoards();
			let tasks = data && data.boards[0] ? data.boards[0].tasks : [];
			title = 'New Support Request';
			hidePrimaryButton = false;
			for (let task of tasks) {
				let taskName = task.Value.toLowerCase().trim();
				if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
					taskID = task.ID;
					break;
				}
			}
		}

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
		actionText={addonData.zammad !== undefined && addonData.zammad.type == 'viewTicket'
			? $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'
				? 'Mark Resolved'
				: 'Close'
			: 'Submit'}
		actionKind={addonData.zammad !== undefined && addonData.zammad.type == 'viewTicket'
			? $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'
				? 'success round'
				: 'primary round'
			: 'primary round'}
		kind={addonData.zammad !== undefined && addonData.zammad !== undefined && addonData.zammad.type == 'viewTicket' ? 'crystal' : ''}
		{hidePrimaryButton}
		validate="sup_ticket"
		{text}
		on:submit={() => {
			addonData.zammad !== undefined && addonData.zammad.type == 'viewTicket' ? core.resolveTicket($HelpdeskInterface.objects.ticket) : (core.submitTicket(), dispatch('submit'));
		}}
		on:close={handleClose}
		on:close={() => {
			dispatch('close');
		}}
		on:clickclose={() => dispatch('clickclose')}>
		{#if loaded}
			<Helpdesk {taskID} isModal {addonData} on:close={handleClose} />
		{:else}
			<ActivityLoader />
		{/if}
	</svelte:component>
{/if}
