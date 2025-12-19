<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import _ from '$lib/services/utilities/languages';
	import { HelpdeskInterface, Helpdesk, maxFileSize, maxFileCount } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { SvgIcon, Button, TextArea, Dropdown, ColorCircle, ModalHandler, Input, Modal, SectionReveal, Dropzone } from '$lib/services/elements';
	import PageTitle from '../PageTitle.svelte';
	import MissingData from '../MissingData.svelte';
	import { accountInformation, themeID } from '$lib/services/utilities/stores';
	import { isProduction, device } from '$lib/services/utilities/general';
	import Ticket from '../elements/Ticket.svelte';
	import { fade } from 'svelte/transition';

	export let isModal = false;
	export let taskID = 0;
	export let addonData = undefined;

	const dispatch = createEventDispatcher();
	const core = new Helpdesk();
	let loadingTickets = false;
	let showReplyForm = false;

	// const acc = $accountInformation;

	let isMounted = false;
	onMount(async () => {
		loadingTickets = true;

		$HelpdeskInterface.states.isModal = isModal ? true : false;

		await core.init();

		if (!isModal) {
			await core.loadTickets();
		}
		loadingTickets = false;

		isMounted = true;
	});

	let filterTickets = 2;
	let sortTickets = 2;

	if (isModal && taskID) {
		$HelpdeskInterface.ticket.taskID = $HelpdeskInterface.states.zammadPopup !== true ? taskID : $HelpdeskInterface.ticket.taskID;
		$HelpdeskInterface.ticket.addonData = addonData;
	}

	// const categoryItems = [
	// 	{text: "Transaction Issue", value: "Data", selected: true},
	// 	{text: "Test category", value: "Test Category"},
	// 	{text: "Test category 2", value: "Test Category 2"}
	// ];

	const customerName = (e: string) => {
		if (e == 'Customer') {
			return String($accountInformation.customerName);
		} else {
			if (e.includes($accountInformation.customerName)) {
				return String($accountInformation.customerName);
			} else {
				return String(e);
			}
		}
		return String(e);
	};

	const handleClose = async (e = 'default') => {
		if (e == 'updateTicket') {
			core.viewTicket($HelpdeskInterface.objects.ticket.index);
		} else {
			let c = 'default';
			if (isModal) {
				c = 'modal';
			}
			await core.exitTicket(c);
			showReplyForm = false;
			if (isModal) {
				dispatch('close');
			}
		}
		// core.deleteURL('ticket');
	};

	const getSummary = (e: string) => {
		if (e.length >= 246) {
			return e.substr(0, 246) + '...';
		}
		return e;
	};

	const getTaskValue = (index: number, ticket: any) => {
		return $HelpdeskInterface.objects.boards[index].tasks.filter((i: any) => i.ID == ticket.boardID)[0]['Value'];
	};

	const handleDrop = (e: any) => {
		core.handleFilesSelect(e);
	};

	const handleClick = (i: number) => {
		core.handleRemoveFile(i);
	};
</script>

{#if !isModal}
	<!-- <PageTitle type={'all'} title={$HelpdeskInterface.states.newTicket ? 'New Ticket' : 'Help desk'}>
		<svelte:fragment slot="button">
			{#if !$HelpdeskInterface.states.newTicket}
				<Button text="Open New Ticket" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => core.switchNewTicket()} />
			{/if}
		</svelte:fragment>
	</PageTitle> -->
{/if}

{#if isMounted}
	<div class="container">
		<div class="row g-3 g-lg-4 g-xl-5" class:pb-5={!isModal}>
			<div id="sup_ticket" class="col col-12">
				{#if !isModal}
					{#if loadingTickets}
						<ActivityLoader />
					{:else if $HelpdeskInterface.objects.tickets && $HelpdeskInterface.objects.tickets.length > 0}
						<div class="tickets flex flex-col gap-6">
							<div class="w-full! flex flex-row items-center justify-between">
								<h5 class="mb-3">My Tickets</h5>
								<div class="flex">
									<!-- <Dropdown
									bind:selectedValue={sortTickets}
									on:select={() => core.sortTickets(sortTickets)}
									items={[
										{ text: 'By Created Date', value: 1 },
										{ text: 'By Updated Date', value: 2 },
									]} /> -->
									<Dropdown
										bind:selectedValue={filterTickets}
										items={[
											{ text: 'All Tickets', value: 1 },
											{ text: 'Open Tickets', value: 2 },
											{ text: 'Resolved Tickets', value: 3 }
										]}
									/>
								</div>
							</div>
							{#each $HelpdeskInterface.objects.tickets as ticket, i}
								{#if filterTickets == 1 || (filterTickets == 2 && !ticket.isClosed) || (filterTickets == 3 && ticket.isClosed)}
									<div class="ticket b-r ss h-shadow-ticket c-p w-full! flex flex-row items-center gap-6 bg-white p-4" data-ticket={ticket.id} on:click={() => core.viewTicket(i)}>
										<div class="flex flex-1 flex-col">
											<div class="summary">
												<span>{getSummary(ticket.summary)}</span>
											</div>
											<div class="w-full! fs90 mt-2 flex flex-row items-center gap-6">
												<span class="category text-muted">
													{#if ticket.platform == 3}
														{$HelpdeskInterface.objects.boards[1].tasks.length ? getTaskValue(1, ticket) : 'Customer Support'}
													{:else}
														{$HelpdeskInterface.objects.boards[0].tasks.length ? getTaskValue(0, ticket) : 'Customer Support'}
													{/if}
												</span>
												<span class="date text-muted">Ticket Date: {FormatString.Date(ticket.createDate)}</span>
												<span class="date text-muted">Last Updated: {FormatString.Date(ticket.lastUpdateDate)}</span>
												<span class="id text-muted">ID: {ticket.id}</span>
												<span class="text-muted">
													Status: <span class="t-6 status {ticket.isClosed ? 'resolved' : 'open'}">{ticket.isClosed ? 'Resolved' : 'Open'}</span>
												</span>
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
						<MissingData title="You have no tickets" buttonText="Open New Ticket" onClick={() => core.switchNewTicket()} />
					{/if}
				{/if}
				{#if $HelpdeskInterface.states.viewTicket && isModal}
					<div id="viewTicket2">
						<div class="nav-tabs w-full! mb-4 flex flex-row items-center justify-center pb-3">
							<div class="flex flex-col gap-1">
								<!-- <h5 class="mb-1">Ticket ID: {viewTicket.id}</h5> -->
								<div class="flex flex-row gap-2">
									<span class="date text-muted">
										Ticket Date: <span class="t-6">
											{#if $HelpdeskInterface.objects.ticket.createDate !== ''}
												{FormatString.Date($HelpdeskInterface.objects.ticket.createDate)}
											{/if}
										</span>
									</span>
									<span class="text-muted">|</span>
									<span class="date text-muted">
										{$HelpdeskInterface.objects.ticket.isClosed ? 'Closed: ' : 'Last Updated: '}
										<span class="t-6">
											{#if $HelpdeskInterface.objects.ticket.lastUpdateDate !== ''}
												{FormatString.Date($HelpdeskInterface.objects.ticket.lastUpdateDate)}
											{/if}
										</span>
									</span>
									{#if $HelpdeskInterface.objects.ticket.statusName !== 0}
										<span class="text-muted">|</span>
										<span class="text-muted">
											Status: <span class="status t-6 fs110 {$HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase()}">
												{$HelpdeskInterface.objects.ticket.statusName}
											</span>
										</span>
									{/if}
								</div>
							</div>
						</div>

						<div class="flex flex-col gap-6">
							<div class="ticket b-r ss w-full! flex flex-col items-start gap-2 bg-white p-4">
								<div class="w-full! mb-3 flex flex-row items-center justify-between">
									<div class="flex flex-row items-center gap-2">
										<ColorCircle text={$accountInformation.customerName} size={40} />
										<span class="t-6 fs110">{$accountInformation.customerName}</span>
									</div>
									<div class="text-muted flex flex-col items-end justify-end">
										<span class="fs70">Post date</span>
										{#if $HelpdeskInterface.objects.ticket.createDate !== ''}
											{FormatString.Date($HelpdeskInterface.objects.ticket.createDate)}
										{/if}
									</div>
								</div>
								<div>
									{@html $HelpdeskInterface.objects.ticket.summary}
								</div>
								{#if $HelpdeskInterface.objects.ticket.attachments.length > 0}
									<div class="w-full! mb-3 flex flex-row items-center justify-between pt-4">
										<ol class="pl0 f001 mb-0">
											{#each $HelpdeskInterface.objects.ticket.attachments as itemAttach}
												{#if Math.abs(new Date($HelpdeskInterface.objects.ticket.createDate).getTime() - new Date(itemAttach['createDate']).getTime()) < 1500}
													<li class="mb-1 flex items-center justify-between gap-2">
														<span class="text-muted">
															<SvgIcon icon="paperclip-1" size={18} className="mr-1" />
															{itemAttach['name']}
														</span>
													</li>
												{/if}
											{/each}
										</ol>
									</div>
								{/if}
							</div>

							{#each $HelpdeskInterface.objects.ticket.notes as note}
								{#if note.subject != 'Customer Information' && note.note !== ''}
									<div class="ticket b-r ss w-full! flex flex-col items-start gap-2 bg-white p-4">
										<div class="w-full! mb-3 flex flex-row items-center justify-between">
											<div class="flex flex-row items-center gap-2">
												{#if note.createBy || note.subject}
													<ColorCircle text={note.createBy ? customerName(note.createBy) : note.subject ? customerName(note.subject) : 'User'} size={40} />
												{/if}
												<span class="t-6 fs110">{note.createBy ? customerName(note.createBy) : note.subject ? customerName(note.subject) : 'User'}</span>
											</div>
											<div class="text-muted flex flex-col items-end justify-end">
												<span class="fs70">Post date</span>
												{FormatString.Date(note.createDate)}
											</div>
										</div>
										{@html note.note}
										{#if $HelpdeskInterface.objects.ticket.attachments.length > 0}
											<div class="w-full! mb-0 flex flex-row items-center justify-between pt-0">
												<ol class="pl0 f001 mb-0">
													{#each $HelpdeskInterface.objects.ticket.attachments as itemAttach}
														{#if Math.abs(new Date(note.createDate).getTime() - new Date(itemAttach['createDate']).getTime()) < 1500}
															<li class="mb-1 flex items-center justify-between gap-2">
																<span class="text-muted">
																	<SvgIcon icon="paperclip-1" size={18} className="mr-1" />
																	{itemAttach['name']}
																</span>
															</li>
														{/if}
													{/each}
												</ol>
											</div>
										{/if}
									</div>
								{/if}
							{/each}

							{#if $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'}
								{#if $HelpdeskInterface.objects.zammadTicketData !== undefined && !$HelpdeskInterface.objects.zammadTicketData.hideReply}
									<SectionReveal bind:reveal={showReplyForm} text="Add Reply">
										<div class="mt-3 flex flex-row flex-wrap gap-2" transition:fade>
											{#if $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'}
												<TextArea bind:value={$HelpdeskInterface.ticket.notes[0].note} required label="Write your reply" className="w-full!" />
												<span class="flex-break" />
												{#if $HelpdeskInterface.objects.ticketAttachment == undefined || ($HelpdeskInterface.objects.ticketAttachment !== undefined && $HelpdeskInterface.objects.ticketAttachment.accepted.length < maxFileCount)}
													<Dropzone multiple={false} containerClasses="b-r-i bg-lightgrey c-p p-1 mb-2 w-full!" accept={['image/png', 'image/jpeg']} on:drop={handleDrop}>
														<div class="ns ni flex items-center gap-2 p-2">
															<SvgIcon icon="upload" className="text-default" size="sm" />
															<span class="db t-6 text-default text-left">
																Drag & drop here or <span class="link">click</span>
																to upload (JPG/PNG)
																<span class="text-muted block">(Max File Size {maxFileSize}MB)</span>
															</span>
														</div>
													</Dropzone>
												{/if}
												{#if $HelpdeskInterface.objects.ticketAttachment}
													<ol class="f001">
														{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
															{#if item.Value2}
																<li class="mb-1 flex items-center justify-between gap-2">
																	<span class="text-muted">{item.Value2}</span>
																	{#if item.Value3 == 'True'}
																		<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
																	{:else}
																		<SvgIcon icon="/nopack/animated-loader" size="xxs" data-tip="Pending Verification" />
																	{/if}
																</li>
															{:else}
																<li class="mb-1 flex items-center justify-between gap-2">
																	<span>{item.name}</span>
																	<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleClick(i)} />
																</li>
															{/if}
														{/each}
													</ol>
												{/if}
												<span class="flex-break" />
												<div class="w-full! flex items-center justify-center">
													<Button
														size="lg"
														kind="primary round"
														className="btn-w2"
														text={_.GetLabel('Send')}
														validate="viewTicket2"
														onClick={() => core.submitTicket($HelpdeskInterface.objects.ticket, isModal ? 'modal' : 'default')}
													/>
												</div>
											{/if}
											<!-- <Button size="lg" kind="default" text={_.GetLabel('close')} onClick={handleClose} /> -->
											<!-- <div class="ms-auto">
                                    {#if viewTicket.statusName.toString().toLowerCase() != 'resolved'}
                                        <Button kind="success" size="xs" className="" text="Mark Resolved" onClick={() => core.resolveTicket(viewTicket)} />
                                    {/if}
                                </div> -->
										</div>
									</SectionReveal>
								{/if}
							{/if}
						</div>
					</div>
				{/if}
				{#if $HelpdeskInterface.states.viewTicket && !isModal && $HelpdeskInterface.states.viewTicketLoaded}
					<Modal
						bind:open={$HelpdeskInterface.states.viewTicket}
						title={!$HelpdeskInterface.objects.ticket.isClosed ? '' : 'Ticket ID: ' + $HelpdeskInterface.objects.ticket.id}
						kind="crystal"
						message={true}
						on:close={() => handleClose('fromView')}
					>
						<div slot="subtitle" class="w-full! mt-4">
							{#if !$HelpdeskInterface.objects.ticket.isClosed}
								<div class="w-full! flex flex-col flex-row gap-1 md:flex-row">
									<div class="w-full! flex items-center justify-between gap-1">
										<div class="jc-start w-full! md:p-0 flex flex-col items-center gap-6 p-4 md:flex-row">
											<div class="mw100 gap-1" class:text-center={!$device.desktop}>
												<h5 class="mb-1">{'Ticket ID: ' + ($HelpdeskInterface.objects.ticket.id > 0 ? $HelpdeskInterface.objects.ticket.id : '')}</h5>
											</div>
										</div>
									</div>
									<div class="md:p-0 md:px-0 flex flex-col justify-center gap-2 px-4">
										<Button
											text="Mark Resolved"
											size="md"
											className="btn-md-sm"
											kind="default round btn-w1"
											onClick={() => core.resolveTicket($HelpdeskInterface.objects.ticket, isModal ? 'modal' : 'default')}
										/>
									</div>
								</div>
							{/if}
						</div>
						{#if $HelpdeskInterface.states.viewTicketUpdated}
							<div id="viewTicket">
								<div class="nav-tabs w-full! mb-4 flex flex-row items-center justify-center pb-3">
									<div class="flex flex-col gap-1">
										<!-- <h5 class="mb-1">Ticket ID: {viewTicket.id}</h5> -->
										<div class="flex flex-row gap-2">
											<span class="date text-muted">
												Ticket Date: <span class="t-6">
													{#if $HelpdeskInterface.objects.ticket.createDate !== ''}
														{FormatString.Date($HelpdeskInterface.objects.ticket.createDate)}
													{/if}
												</span>
											</span>
											<span class="text-muted">|</span>
											<span class="date text-muted">
												{$HelpdeskInterface.objects.ticket.isClosed ? 'Closed: ' : 'Last Updated: '}
												<span class="t-6">
													{#if $HelpdeskInterface.objects.ticket.lastUpdateDate !== ''}
														{FormatString.Date($HelpdeskInterface.objects.ticket.lastUpdateDate)}
													{/if}
												</span>
											</span>
											{#if $HelpdeskInterface.objects.ticket.statusName !== 0}
												<span class="text-muted">|</span>
												<span class="text-muted">
													Status: <span class="status t-6 fs110 {$HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase()}">
														{$HelpdeskInterface.objects.ticket.statusName}
													</span>
												</span>
											{/if}
										</div>
									</div>
								</div>

								<div class="flex flex-col gap-6">
									<div class="ticket b-r ss w-full! flex flex-col items-start gap-2 bg-white p-4">
										<div class="w-full! mb-3 flex flex-row items-center justify-between">
											<div class="flex flex-row items-center gap-2">
												<ColorCircle text={$accountInformation.customerName} size={40} />
												<span class="t-6 fs110">{$accountInformation.customerName}</span>
											</div>
											<div class="text-muted flex flex-col items-end justify-end">
												<span class="fs70">Post date</span>
												{#if $HelpdeskInterface.objects.ticket.createDate !== ''}
													{FormatString.Date($HelpdeskInterface.objects.ticket.createDate)}
												{/if}
											</div>
										</div>
										<div>
											{@html $HelpdeskInterface.objects.ticket.summary}
										</div>
										{#if $HelpdeskInterface.objects.ticket.attachments.length > 0}
											<div class="w-full! mb-0 flex flex-row items-center justify-between pt-0">
												<ol class="pl0 f001 mb-0">
													{#each $HelpdeskInterface.objects.ticket.attachments as itemAttach}
														{#if Math.abs(new Date($HelpdeskInterface.objects.ticket.createDate).getTime() - new Date(itemAttach['createDate']).getTime()) < 1500}
															<li class="mb-1 flex items-center justify-between gap-2">
																<span class="text-muted">
																	<SvgIcon icon="paperclip-1" size={18} className="mr-1" />
																	{itemAttach['name']}
																</span>
															</li>
														{/if}
													{/each}
												</ol>
											</div>
										{/if}
									</div>

									{#each $HelpdeskInterface.objects.ticket.notes as note}
										{#if note.subject != 'Customer Information' && note.note !== ''}
											<div class="ticket b-r ss w-full! flex flex-col items-start gap-2 bg-white p-4">
												<div class="w-full! mb-3 flex flex-row items-center justify-between">
													<div class="flex flex-row items-center gap-2">
														{#if note.createBy || note.subject}
															<ColorCircle text={note.createBy ? customerName(note.createBy) : note.subject ? customerName(note.subject) : 'User'} size={40} />
														{/if}
														<span class="t-6 fs110">{note.createBy ? customerName(note.createBy) : note.subject ? customerName(note.subject) : 'User'}</span>
													</div>
													<div class="text-muted flex flex-col items-end justify-end">
														<span class="fs70">Post date</span>
														{FormatString.Date(note.createDate)}
													</div>
												</div>
												{@html note.note}
												{#if $HelpdeskInterface.objects.ticket.attachments.length > 0}
													<div class="w-full! mb-0 flex flex-row items-center justify-between pt-0">
														<ol class="pl0 f001 mb-0">
															{#each $HelpdeskInterface.objects.ticket.attachments as itemAttach}
																{#if Math.abs(new Date(note.createDate).getTime() - new Date(itemAttach['createDate']).getTime()) < 1500}
																	<li class="mb-1 flex items-center justify-between gap-2">
																		<span class="text-muted">
																			<SvgIcon icon="paperclip-1" size={18} className="mr-1" />
																			{itemAttach['name']}
																		</span>
																	</li>
																{/if}
															{/each}
														</ol>
													</div>
												{/if}
											</div>
										{/if}
									{/each}

									{#if $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'}
										<SectionReveal bind:reveal={showReplyForm} text="Add Reply">
											<div class="mt-3 flex flex-row flex-wrap gap-2" transition:fade>
												{#if $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() != 'resolved'}
													<TextArea bind:value={$HelpdeskInterface.ticket.notes[0].note} required label="Write your reply" className="w-full!" />
													<span class="flex-break" />
													{#if $HelpdeskInterface.objects.ticketAttachment == undefined || ($HelpdeskInterface.objects.ticketAttachment !== undefined && $HelpdeskInterface.objects.ticketAttachment.accepted.length < maxFileCount)}
														<Dropzone multiple={false} containerClasses="b-r-i bg-lightgrey c-p p-1 mb-2 w-full!" accept={['image/png', 'image/jpeg']} on:drop={handleDrop}>
															<div class="ns ni flex items-center gap-2 p-2">
																<SvgIcon icon="upload" className="text-default" size="sm" />
																<span class="db t-6 text-default text-left">
																	Drag & drop here or <span class="link">click</span>
																	to upload (JPG/PNG)
																	<span class="text-muted block">(Max File Size {maxFileSize}MB)</span>
																</span>
															</div>
														</Dropzone>
													{/if}
													{#if $HelpdeskInterface.objects.ticketAttachment}
														<ol class="f001">
															{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
																{#if item.Value2}
																	<li class="mb-1 flex items-center justify-between gap-2">
																		<span class="text-muted">{item.Value2}</span>
																		{#if item.Value3 == 'True'}
																			<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
																		{:else}
																			<SvgIcon icon="/nopack/animated-loader" size="xxs" data-tip="Pending Verification" />
																		{/if}
																	</li>
																{:else}
																	<li class="mb-1 flex items-center justify-between gap-2">
																		<span>{item.name}</span>
																		<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleClick(i)} />
																	</li>
																{/if}
															{/each}
														</ol>
													{/if}
													<span class="flex-break" />
													<div class="w-full! flex items-center justify-center">
														<Button
															size="lg"
															kind="primary round"
															className="btn-w2"
															text={_.GetLabel('Send')}
															validate="viewTicket"
															onClick={() => core.submitTicket($HelpdeskInterface.objects.ticket, isModal ? 'modal' : 'default')}
														/>
													</div>
												{/if}
												<!-- <Button size="lg" kind="default" text={_.GetLabel('close')} onClick={handleClose} /> -->
												<!-- <div class="ms-auto">
                                                {#if viewTicket.statusName.toString().toLowerCase() != 'resolved'}
                                                    <Button kind="success" size="xs" className="" text="Mark Resolved" onClick={() => core.resolveTicket(viewTicket)} />
                                                {/if}
                                            </div> -->
											</div>
										</SectionReveal>
									{/if}
								</div>
							</div>
						{:else}
							<ActivityLoader />
						{/if}
					</Modal>
				{/if}
				{#if !$HelpdeskInterface.states.zammadPopup && !isModal && $HelpdeskInterface.states.newTicket}
					<Modal
						bind:open={$HelpdeskInterface.states.newTicket}
						actionText="Submit a ticket"
						title={'New Ticket'}
						validate
						width={450}
						kind="crystal"
						on:submit={() => core.submitTicket(false, isModal ? 'modal' : 'default')}
						on:close={() => handleClose()}
					>
						<Dropdown
							bind:selectedValue={$HelpdeskInterface.ticket.taskID}
							on:select={() => core.handleZammadFeildClick($HelpdeskInterface.ticket.taskID)}
							label={'Issue category'}
							items={$HelpdeskInterface.objects.boards[0].tasks}
							itemsConstructor="text:Value,value:ID"
							className={'mb-3'}
						/>
						{#if $HelpdeskInterface.states.zammadGroup}
							<Dropdown
								bind:selectedValue={$HelpdeskInterface.ticket.zammadSubCategory}
								label={'Issue type'}
								items={$HelpdeskInterface.objects.boards[1].tasks}
								itemsConstructor="text:Value,value:ID"
								className={'mb-3'}
							/>
						{/if}
						<TextArea bind:value={$HelpdeskInterface.ticket.summary} label="Describe your problem in detail" required className={'mb-3'} />
						{#if $HelpdeskInterface.objects.ticketAttachment == undefined || ($HelpdeskInterface.objects.ticketAttachment !== undefined && $HelpdeskInterface.objects.ticketAttachment.accepted.length < maxFileCount)}
							<Dropzone multiple={false} containerClasses="b-r-i bg-lightgrey c-p p-3 mb-3" accept={['image/png', 'image/jpeg']} on:drop={handleDrop}>
								<div class="ns ni flex items-center gap-2 p-2">
									<SvgIcon icon="upload" className="text-default" size="sm" />
									<span class="db t-6 text-default text-left">
										Drag & drop here or <span class="link">click</span>
										to upload (JPG/PNG)
										<span class="text-muted block">(Max File Size {maxFileSize}MB)</span>
									</span>
								</div>
							</Dropzone>
						{/if}
						{#if $HelpdeskInterface.objects.ticketAttachment}
							<ol class="f001">
								{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
									{#if item.Value2}
										<li class="mb-1 flex items-center justify-between gap-2">
											<span class="text-muted">{item.Value2}</span>
											{#if item.Value3 == 'True'}
												<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
											{:else}
												<SvgIcon icon="/nopack/animated-loader" size="xxs" data-tip="Pending Verification" />
											{/if}
										</li>
									{:else}
										<li class="mb-1 flex items-center justify-between gap-2">
											<span>{item.name}</span>
											<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleClick(i)} />
										</li>
									{/if}
								{/each}
							</ol>
						{/if}
					</Modal>
				{/if}
				{#if isModal && $HelpdeskInterface.states.newTicket && !$HelpdeskInterface.states.zammadPopup}
					{#if $HelpdeskInterface.objects.embeddedData.subtitle !== undefined}
						<p class="mSleek_title wrap mb-3 text-center">
							<SvgIcon size={24} icon="warning-red" className={'me-2'} />
							{$HelpdeskInterface.objects.embeddedData.subtitle}
						</p>
					{/if}
					{#if $HelpdeskInterface.ticket.taskID == 2}
						<Input label="Transaction Information" bind:value={$HelpdeskInterface.ticket.minerInformation} disabled={true} className={'mb-3'} />
					{/if}
					<Input bind:value={$HelpdeskInterface.ticket.summary} placeholder="Comment (optional)" className={'mb-3'} />

					<!-- <TextArea bind:value={$HelpdeskInterface.ticket.summary} label="Comment" placeholder="Describe your problem in detail" required className={'mb-3'} />
				<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-3 mb-3" accept={['image/png', 'image/jpeg']} on:drop={(e) => core.handleFilesSelect(e)}>
					<div class="p-2 flex gap-2 items-center ns ni">
						<SvgIcon icon="upload" className="text-default" size="sm" />
						<span class="db text-left t-6 text-default">Drag & drop here or <span class="link">click</span> to upload (JPG/PNG)</span>
					</div>
				</Dropzone> -->
					{#if $HelpdeskInterface.objects.ticketAttachment}
						<ol>
							{#each $HelpdeskInterface.objects.ticketAttachment.accepted as item, i}
								{#if item.Value2}
									<li class="mb-1 flex items-center justify-between gap-2">
										<span class="text-muted">{item.Value2}</span>
										{#if item.Value3 == 'True'}
											<SvgIcon icon="check-circle-green" size="xxs" data-tip="Verified" />
										{:else}
											<SvgIcon icon="/nopack/animated-loader" size="xxs" data-tip="Pending Verification" />
										{/if}
									</li>
								{:else}
									<li class="mb-1 flex items-center justify-between gap-2">
										<span>{item.name}</span>
										<Button icon="trash-o" kind="danger" size="xs" onClick={() => handleClick(i)} />
									</li>
								{/if}
							{/each}
						</ol>
					{/if}
				{/if}
				<!-- new ticket -->

				{#if $HelpdeskInterface.states.zammadPopup && $HelpdeskInterface.states.newTicket}
					{#if $HelpdeskInterface.objects.zammadTicketData.reason !== undefined}
						<p class="mSleek_title wrap mb-3 text-center">
							<SvgIcon size={24} icon="warning-red" className={'me-2'} />
							{$HelpdeskInterface.objects.zammadTicketData.reason}
						</p>
					{/if}
					<Input label="Miner Information" bind:value={$HelpdeskInterface.ticket.minerInformation} disabled={true} className={'mb-3'} />
					<Input bind:value={$HelpdeskInterface.ticket.summary} placeholder="Comment (optional)" className={'mb-3'} />
				{/if}

				<!-- {#if !isModal}
					<Button size="lg" text="Submit a ticket" validate="sup_ticket" on:submit={() => core.submitTicket()} />
					<Button size="lg" kind="default" text={_.GetLabel('cancel')} onClick={handleClose} /> 
				{/if} -->
			</div>
		</div>
	</div>
{:else}
	<div class="container">
		<ActivityLoader />
	</div>
{/if}

<style>
	.status.resolved {
		color: var(--color-success);
	}
	.f001 {
		flex: 0 0 100%;
	}
</style>
