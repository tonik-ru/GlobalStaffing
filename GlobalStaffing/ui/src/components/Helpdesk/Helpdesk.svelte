<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import _ from '../../services/utilities/languages';
	import Dropzone from 'svelte-file-dropzone';
	import { HelpdeskInterface, Helpdesk } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { FormatString } from '../../services/utilities/format';
	import { SvgIcon, Button, TextArea, Dropdown, ColorCircle, ModalHandler, Input } from '../../services/elements';
	import PageTitle from '../PageTitle.svelte';
	import MissingData from '../MissingData.svelte';
	import { accountInformation, themeID } from '../../services/utilities/stores';
	import { isProduction } from '../../services/utilities/general';
	import Ticket from '../elements/Ticket.svelte';

	export let isModal = false;
	//export let data = undefined;
	export let taskID = 0;
	export let addonData = undefined;
	export let zammadGroup = false;
	export let zammadPopup = false;

	const dispatch = createEventDispatcher();
	const core = new Helpdesk();
	let loadingTickets = false;

	onMount(async () => {
		// zammadGroup = false;
		loadingTickets = true;
		if (!isModal) {
			await core.loadTickets();
		}
		// if ($themeID == 5 && !isProduction) {
		// await core.zammadGroups();
		// }
		let query = new URLSearchParams(window.location.search);
		let params = Object.fromEntries(query.entries());
		if (Object.keys(params).length > 0) {
			if (params['aID'] !== undefined) {
				let i = $HelpdeskInterface.objects.tickets.findIndex((e) => {
					return e.assetID === Number(params['aID']);
				});
				if (i >= 0) {
					handleViewTicket(i);
				}
			}
		}
		loadingTickets = false;
	});

	if (isModal && taskID) {
		$HelpdeskInterface.ticket.TaskID = taskID;
		$HelpdeskInterface.ticket.addonData = addonData;

		if ($HelpdeskInterface.ticket.addonData.zammad !== undefined) {
			zammadGroup = true;
			zammadPopup = true;
			$HelpdeskInterface.ticket.TaskID = 4;
			$HelpdeskInterface.ticket.assetID = $HelpdeskInterface.ticket.addonData.zammad.id;
			if ($HelpdeskInterface.ticket.addonData.zammad.type == 'Repairs') {
				$HelpdeskInterface.ticket.zammadSubCategory = 4;
			}
			$HelpdeskInterface.ticket.platform = 'Zammad';
			$HelpdeskInterface.ticket.minerInformation = $HelpdeskInterface.ticket.addonData.zammad.name + ', S/N: ' + $HelpdeskInterface.ticket.addonData.zammad.serial;
		}
	}

	let newTicket = false;
	let viewTicket = undefined;
	let filterTickets = 2;

	// const categoryItems = [
	// 	{text: "Transaction Issue", value: "Data", selected: true},
	// 	{text: "Test category", value: "Test Category"},
	// 	{text: "Test category 2", value: "Test Category 2"}
	// ];

	const switchNewTicket = () => {
		// zammadGroup = false;
		newTicket = !newTicket;
		viewTicket = undefined;
		// core.setURL({ option: 'ticket', value: 'New' });
	};

	const handleClose = () => {
		core.exitTicket();
		newTicket = false;
		zammadGroup = false;
		zammadPopup = false;
		viewTicket = false;

		$HelpdeskInterface.ticket.TaskID = 1;
		$HelpdeskInterface.ticket.platform = 'SCE';
		$HelpdeskInterface.ticket.summary = '';
		$HelpdeskInterface.ticket.minerInformation = '';
		$HelpdeskInterface.ticket.zammadSubCategory = 1;
		$HelpdeskInterface.ticket.assetID = 0;

		if (isModal) {
			dispatch('close');
		}
		// core.deleteURL('ticket');
	};

	const handleViewTicket = (i) => {
		viewTicket = $HelpdeskInterface.objects.tickets[i];
		// core.setURL({ option: 'ticket', value: $HelpdeskInterface.objects.tickets[i].id });
	};

	const handleZammadFeildClick = (e) => {
		if ($themeID != 5 && isProduction) return;

		if (e == 4) {
			$HelpdeskInterface.ticket.platform = 'Zammad';
			if ($HelpdeskInterface.objects.boards.length > 0) {
				return (zammadGroup = true);
			}
			$HelpdeskInterface.ticket.zammadSubCategory = 1;
			return (zammadGroup = false);
		}
		$HelpdeskInterface.ticket.platform = 'SCE';
		$HelpdeskInterface.ticket.zammadSubCategory = 1;
		return (zammadGroup = false);
	};

	const getSummary = (e) => {
		if (e.length >= 246) {
			return e.substr(0, 246) + '...';
		}
		return e;
	};
</script>

{#if !isModal}
	<PageTitle type={'all'} title={newTicket ? 'New Ticket' : 'Help desk'}>
		<svelte:fragment slot="button">
			{#if !newTicket}
				<Button text="Open New Tickets" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={switchNewTicket} />
			{/if}
		</svelte:fragment>
	</PageTitle>
{/if}

<div class="container mainContainer">
	<div class="row g-3 g-lg-4 g-xl-5" class:pb-5={!isModal}>
		<div id="sup_ticket" class="col col-12">
			{#if !newTicket && !viewTicket && !isModal}
				{#if loadingTickets}
					<ActivityLoader />
				{:else if $HelpdeskInterface.objects.tickets && $HelpdeskInterface.objects.tickets.length > 0}
					<div class="tickets d-flex flex-column gap-4">
						<div class="d-flex flex-row justify-content-between align-items-center w100">
							<h5 class="mb-3">My Tickets</h5>
							<div>
								<Dropdown
									bind:selectedValue={filterTickets}
									items={[
										{ text: 'All Tickets', value: 1 },
										{ text: 'Open Tickets', value: 2 },
										{ text: 'Resolved Tickets', value: 3 },
									]} />
							</div>
						</div>
						{#each $HelpdeskInterface.objects.tickets as ticket, i}
							{#if filterTickets == 1 || (filterTickets == 2 && ticket.statusName.toLowerCase() != 'resolved') || (filterTickets == 3 && ticket.statusName.toLowerCase() == 'resolved')}
								<div
									class="ticket d-flex bg-white b-r ss h-shadow-ticket msn p-4 flex-row align-items-center c-p w100 gap-3"
									data-ticket={ticket.id}
									on:click={() => handleViewTicket(i)}>
									<div class="d-flex flex-column flex-1">
										<div class="summary">
											<span>{getSummary(ticket.summary)}</span>
										</div>
										<div class="d-flex w100 flex-row align-items-center fs90 gap-3 mt-2">
											<span class="category text-muted">
												{#if ticket.platform == 3}
													{$HelpdeskInterface.objects.boards[1].tasks.length
														? $HelpdeskInterface.objects.boards[1].tasks.filter((i) => i.ID == ticket.boardID)[0]['Value']
														: 'Customer Support'}
												{:else}
													{$HelpdeskInterface.objects.boards[0].tasks.length
														? $HelpdeskInterface.objects.boards[0].tasks.filter((i) => i.ID == ticket.taskID)[0]['Value']
														: 'Customer Support'}
												{/if}
											</span>
											<span class="date text-muted">Ticket Date: {FormatString.Date(ticket.createDate)}</span>
											<span class="date text-muted">Last Updated: {FormatString.Date(ticket.lastUpdateDate)} - {ticket.lastUpdateDate}</span>
											<span class="id text-muted">ID: {ticket.id}</span>
											<span class="status t-6 {ticket.statusName.toString().toLowerCase()}">{ticket.statusName}</span>
										</div>
									</div>
									<SvgIcon icon="arrow-right" />
								</div>
							{/if}

							<!-- <TextArea label="Write a response" />
							<Button text="Submit" onClick={()=>core.submitTicket(ticket.id)} /> -->
						{/each}
					</div>
				{:else if $HelpdeskInterface.objects.tickets.length == 0}
					<MissingData title="You have no tickets" buttonText="Open New Ticket" onClick={switchNewTicket} />
				{/if}
			{:else if viewTicket && !newTicket && !isModal}
				<div id="viewTicket">
					<div class="d-flex flex-row justify-content-between align-items-center w100 mb-4">
						<div class="d-flex flex-column gap-1">
							<h5 class="mb-1">Ticket ID: {viewTicket.id}</h5>
							<div class="d-flex flex-row gap-2">
								<span class="date text-muted">Ticket Date: <span class="t-6">{FormatString.Date(viewTicket.createDate)}</span></span>
								<span class="text-muted">|</span>
								<span class="date text-muted">Last Updated: <span class="t-6">{FormatString.Date(viewTicket.lastUpdateDate)}</span></span>
							</div>
						</div>

						<div class="d-flex flex-column gap-1 align-items-end">
							<span class="status t-6 fs110 {viewTicket.statusName.toString().toLowerCase()}">{viewTicket.statusName}</span>
							<div>
								{#if viewTicket.statusName.toString().toLowerCase() != 'resolved'}
									<Button kind="success" size="xs" className="" text="Mark Resolved" onClick={() => core.resolveTicket(viewTicket)} />
								{/if}
							</div>
						</div>
					</div>

					<div class="d-flex flex-column gap-4">
						<div class="ticket d-flex bg-white b-r ss p-4 flex-column align-items-start w100 gap-2">
							<div class="d-flex flex-row justify-content-between align-items-center w100 mb-3">
								<div class="d-flex flex-row gap-2 align-items-center">
									<ColorCircle text={$accountInformation.customerName} size={40} />
									<span class="t-6 fs110">{$accountInformation.customerName}</span>
								</div>
								<div class="text-muted d-flex flex-column justify-content-end align-items-end">
									<span class="fs70">Post date</span>
									{FormatString.Date(viewTicket.createDate)}
								</div>
							</div>
							{viewTicket.summary}
						</div>

						{#each viewTicket.notes as note}
							{#if note.subject != 'Customer Information'}
								<div class="ticket d-flex bg-white b-r ss p-4 flex-column align-items-start w100 gap-2">
									<div class="d-flex flex-row justify-content-between align-items-center w100 mb-3">
										<div class="d-flex flex-row gap-2 align-items-center">
											<ColorCircle text={note.createBy ? note.createBy : note.subject ? note.subject : 'User'} size={40} />
											<span class="t-6 fs110">{note.createBy ? note.createBy : note.subject ? note.subject : 'User'}</span>
										</div>
										<div class="text-muted d-flex flex-column justify-content-end align-items-end">
											<span class="fs70">Post date</span>
											{FormatString.Date(note.createDate)}
										</div>
									</div>
									{@html note.note}
								</div>
							{/if}
						{/each}

						<div class="d-flex flex-row gap-2 flex-wrap mt-3">
							{#if viewTicket.statusName.toString().toLowerCase() != 'resolved'}
								<TextArea bind:value={$HelpdeskInterface.ticket.notes[0].note} required label="Write your reply" className="w100" />
								<span class="flex-break" />
								<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-1 mb-2 w100" accept={['image/png', 'image/jpeg']} on:drop={(e) => core.handleFilesSelect(e)}>
									<div class="p-2 d-flex gap-2 align-items-center ns ni">
										<SvgIcon icon="upload" className="text-default" size="sm" />
										<span class="db text-start t-6 text-default">Drag & drop here or <span class="link">click</span> to upload (JPG/PNG)</span>
									</div>
								</Dropzone>
								<span class="flex-break" />
								<Button size="lg" kind="primary" className="btn-w2" text={_.GetLabel('Send')} validate="viewTicket" onClick={() => core.submitTicket(viewTicket)} />
							{/if}
							<Button size="lg" kind="default" text={_.GetLabel('close')} onClick={handleClose} />
							<div class="ms-auto">
								{#if viewTicket.statusName.toString().toLowerCase() != 'resolved'}
									<Button kind="success" size="xs" className="" text="Mark Resolved" onClick={() => core.resolveTicket(viewTicket)} />
								{/if}
							</div>
						</div>
					</div>
				</div>
			{:else}
				<!-- new ticket -->
				{#if !zammadPopup}
					<Dropdown
						bind:selectedValue={$HelpdeskInterface.ticket.TaskID}
						on:select={() => handleZammadFeildClick($HelpdeskInterface.ticket.TaskID)}
						label={'Issue category'}
						items={$HelpdeskInterface.objects.boards[0].tasks}
						itemsConstructor="text:Value,value:ID"
						className={'mb-3'} />
					{#if zammadGroup}
						<Dropdown
							bind:selectedValue={$HelpdeskInterface.ticket.zammadSubCategory}
							label={'Issue type'}
							items={$HelpdeskInterface.objects.boards[1].tasks}
							itemsConstructor="text:Value,value:ID"
							className={'mb-3'} />
					{/if}
				{/if}
				{#if zammadPopup}
					{#if $HelpdeskInterface.ticket.addonData.zammad.reason != undefined}
						<p class="mSleek_title text-center wrap mb-3">
							<SvgIcon size={24} icon="warning-red" className={'me-2'} />
							{$HelpdeskInterface.ticket.addonData.zammad.reason}
						</p>
					{/if}
					<Input label="Miner Information" bind:value={$HelpdeskInterface.ticket.minerInformation} disabled={true} className={'mb-3'} />
					<Input bind:value={$HelpdeskInterface.ticket.summary} placeholder="Comment (not required)" className={'mb-3'} />
				{/if}

				{#if !zammadPopup}
					<TextArea bind:value={$HelpdeskInterface.ticket.summary} label="Describe your problem in detail" required className={'mb-3'} />
					<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4 mb-3" accept={['image/png', 'image/jpeg']} on:drop={(e) => core.handleFilesSelect(e)}>
						<div class="p-2 d-flex gap-2 align-items-center ns ni">
							<SvgIcon icon="upload" className="text-default" size="sm" />
							<span class="db text-start t-6 text-default">Drag & drop here or <span class="link">click</span> to upload (JPG/PNG)</span>
						</div>
					</Dropzone>
				{/if}

				{#if $HelpdeskInterface.objects.ticketAttachment}
					<ol>
						{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
							{#if item.Value2}
								<li class="d-flex align-items-center justify-content-between gap-2">
									<span class="text-muted">{item.Value2}</span>
									{#if item.Value3 == 'True'}
										<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
									{:else}
										<SvgIcon icon="animated-loader" size="xxs" data-tip="Pending Verification" />
									{/if}
								</li>
							{:else}
								<li class="d-flex align-items-center justify-content-between gap-2">
									<span>{item.name}</span>
									<Button icon="trash-o" kind="danger" size="xs" onClick={(e) => core.handleRemoveFile(e, i)} />
								</li>
							{/if}
						{/each}
					</ol>
				{/if}

				{#if !isModal}
					<Button size="lg" text="Submit a ticket" validate="sup_ticket" on:submit={() => core.submitTicket()} />
					<Button size="lg" kind="default" text={_.GetLabel('cancel')} onClick={handleClose} />
				{/if}
			{/if}
		</div>
	</div>
</div>

{#if $HelpdeskInterface.objects.modal && $HelpdeskInterface.objects.modal.open}
	<ModalHandler
		bind:open={$HelpdeskInterface.objects.modal.open}
		type={$HelpdeskInterface.objects.modal.type ? $HelpdeskInterface.objects.modal.type : 'success'}
		title={$HelpdeskInterface.objects.modal.title}
		text={$HelpdeskInterface.objects.modal.text}
		on:close={handleClose} />
{/if}

<style>
	.status.resolved {
		color: var(--color-success);
	}
</style>
