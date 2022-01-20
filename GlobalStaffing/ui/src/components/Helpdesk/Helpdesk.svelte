<script lang="ts">
import { onMount } from 'svelte';
	
	import {HelpdeskInterface, Helpdesk} from './services'
	import ActivityLoader from '../loaders/ActivityLoader.svelte'
	import {FormatString} from '../../services/utilities/format'
	import {SvgIcon, Button, TextArea} from '../../services/elements'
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

</script>


<PageTitle title="Helpdesk">
	<svelte:fragment slot="button">
		<Button text="Open New Ticket" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={()=>newTicket = true}/>
	</svelte:fragment>
</PageTitle>


<div class="container mainContainer">
	<div class="row g-3 g-lg-4 g-xl-5 pb-5">
		<div class="col col-12 col-sm-12 col-md-12 col-lg-3 col-xl-3 col-xxl-3">asdadas</div>
		<div class="col col-12 col-sm-12 col-md-12 col-lg-9 col-xl-9 col-xxl-9">

			{#if !newTicket}
				{#if loadingTickets}
					<ActivityLoader />
				{:else if $HelpdeskInterface.objects.tickets && $HelpdeskInterface.objects.tickets.length > 0}
					<div class="tickets d-flex flex-column gap-4">
						{#each $HelpdeskInterface.objects.tickets as ticket}
							<div class="ticket d-flex bg-white b-r ss h-shadow-ticket p-4 flex-row align-items-center c-p w100 gap-2">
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
							<TextArea label="Write a response" />
							<Button text="Submit" onClick={()=>core.submitTicket(ticket.id)} />
						{/each}
					</div>
				{:else if $HelpdeskInterface.objects.tickets == null}
				<MissingData title="You have no tickets" buttonText="Open New Ticket" />
				{/if}
			{:else}
				<!-- new ticket -->
				new ticket
			{/if}

		</div>
	</div>
</div>

<style>
	.status.resolved {color:var(--color-success);}
</style>



