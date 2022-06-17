<script lang="ts">
	import { onMount } from 'svelte';
	import { Modal } from '../../services/elements';
	import _ from '../../services/utilities/languages';
	import { createEventDispatcher } from 'svelte';
	import Helpdesk from '../Helpdesk/Helpdesk.svelte';
	import { Helpdesk as HD } from '../Helpdesk/services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	export let open = false;
	export let taskID = 0; // *see IDs binding below
	export let title = 'New Support Request';
	export let text = '';
	export let addonData = undefined;

	const dispatch = createEventDispatcher();
	const core = new HD();
	let loaded = false;
	let type = 'sce';
	let subtype = undefined;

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

		let data = await core.getBoards();
		let tasks = data && data.boards[0] ? data.boards[0].tasks : [];
		for (let task of tasks) {
			let taskName = task.Value.toLowerCase().trim();
			if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
				taskID = task.ID;
				break;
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
		actionText="Submit a Ticket"
		validate="sup_ticket"
		{text}
		on:submit={() => {
			core.submitTicket();
			dispatch('submit');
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
