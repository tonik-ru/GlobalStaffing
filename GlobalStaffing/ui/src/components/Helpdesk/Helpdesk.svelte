<script lang="ts">
	import { onMount } from 'svelte';
	import _ from '../../services/utilities/languages';
	import Dropzone from "svelte-file-dropzone";
	import {HelpdeskInterface, Helpdesk} from './services'
	import ActivityLoader from '../loaders/ActivityLoader.svelte'
	import {FormatString} from '../../services/utilities/format'
	import {SvgIcon, Button, TextArea, Dropdown, Checkbox} from '../../services/elements'
	import PageTitle from '../PageTitle.svelte'
	import MissingData from '../MissingData.svelte'

	const core = new Helpdesk
	let loadingTickets = false;

	onMount(async ()=> {
		loadingTickets = true;
		await core.loadTickets();
		loadingTickets = false;
	});

	let newTicket = false;

	// const categoryItems = [
	// 	{text: "Transaction Issue", value: "Data", selected: true},
	// 	{text: "Test category", value: "Test Category"},
	// 	{text: "Test category 2", value: "Test Category 2"}
	// ];

	const switchNewTicket = () => newTicket = !newTicket;

	const handleClose = () => {
		core.cancelCreate();
		newTicket = false;
	}

</script>


<PageTitle title={newTicket ? "New Ticket" : "Help desk" }>
	<svelte:fragment slot="button">
		{#if !newTicket}
			<Button text="Open New Tickets" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={switchNewTicket}/>
		{/if}
	</svelte:fragment>
</PageTitle>


<div class="container mainContainer">
	<div class="row g-3 g-lg-4 g-xl-5 pb-5">
		<div id="sup_ticket" class="col col-12">

			{#if !newTicket}
				{#if loadingTickets}
					<ActivityLoader />
				{:else if $HelpdeskInterface.objects.tickets && $HelpdeskInterface.objects.tickets.length > 0}
					<div class="tickets d-flex flex-column gap-4">
						<h6 class="mb-3">My Tickets</h6>
						{#each $HelpdeskInterface.objects.tickets as ticket}
							<div class="ticket d-flex bg-white b-r ss h-shadow-ticket p-4 flex-row align-items-center c-p w100 gap-2" data-ticket={ticket.id}>
								<div class="d-flex flex-column flex-1">
									<div class="summary">
										<span>{ticket.summary}</span>
									</div>
									<div class="d-flex w100 flex-row align-items-center fs90 gap-3 mt-2">
										<span class="category text-muted">Technical Support</span>
										<span class="date text-muted">Ticket Date: {FormatString.Date(ticket.createDate)}</span>
										<span class="date text-muted">Last Updated: {FormatString.Date(ticket.lastUpdateDate)}</span>
										<span class="id text-muted">ID: {ticket.id}</span>
										<span class="status t-6 {ticket.status.toString().toLowerCase()}">{ticket.status}</span>
									</div>
								</div>
								<SvgIcon icon="arrow-right" />
							</div>
							<!-- <TextArea label="Write a response" />
							<Button text="Submit" onClick={()=>core.submitTicket(ticket.id)} /> -->
						{/each}
					</div>
				{:else if $HelpdeskInterface.objects.tickets.length == 0}
				<MissingData title="You have no tickets" buttonText="Open New Ticket" onClick={switchNewTicket} />
				{/if}
			{:else}
				<!-- new ticket -->
				<Dropdown 
					bind:selectedValue={$HelpdeskInterface.ticket.TaskID}
				  label={"Issue category"} 
				  items={$HelpdeskInterface.objects.boards[0].tasks}
				  itemsConstructor="text:Value,value:ID"
				  className={"mb-3"}
				/>
				<TextArea bind:value={$HelpdeskInterface.ticket.summary} label="Describe your problem in detail" required className={"mb-3"} />
				<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4 mb-3" accept={['image/png', 'image/jpeg']} on:drop={e=>core.handleFilesSelect(e)}>
					<div class="p-2 d-flex gap-2 align-items-center ns ni">
						<SvgIcon icon="upload" className="text-default" size="sm" />
						<span class="db text-start t-6 text-default">Drag & drop here or <a href='javascript:void(0)'>click</a> to upload (JPG/PNG)</span>
					</div>
				</Dropzone>

				{#if $HelpdeskInterface.objects.ticketAttachment}
				<ol>
				{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
					{#if item.Value2}
						<li class="d-flex align-items-center justify-content-between gap-2">
							<span class="text-muted">{item.Value2}</span>
							{#if item.Value3 == "True"}
								<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
							{:else}
								<SvgIcon icon="animated-loader" size="xxs" data-tip="Pending Verification" />
							{/if}
						</li>
					{:else}
						<li class="d-flex align-items-center justify-content-between gap-2"><span>{item.name}</span>
							<Button icon="trash-o" kind="danger" size="xs" onClick={e => core.handleRemoveFile(e, i)} />
						</li>
					{/if}
				{/each}
				</ol>
			{/if}
				<Button
				size="lg"
				text="Submit a ticket"
				validate="sup_ticket"
				on:submit={()=>core.submitTicket()}
				/>
				<Button size="lg" kind="default" text="{_.GetLabel("cancel")}" onClick={handleClose} />
			{/if}

		</div>
	</div>
</div>

<style>
	.status.resolved {color:var(--color-success);}
</style>



