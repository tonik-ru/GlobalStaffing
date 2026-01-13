<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { FormatString } from '$lib/services/utilities/format';
	import { Dropdown, Input, TextArea, Button, Link, Label, ToggleSwitch, SvgIcon } from '$lib/services/elements';
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import { Invoices, Recipient, InvoicesInterface, itemsTotal } from './services';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { onMount, onDestroy } from 'svelte';
	import { Regex } from '$lib/services/utilities/regex';
	import { goto } from '$app/navigation';
	import { getParam } from '$lib/services/utilities/urls';
	import { device } from '$lib/services/utilities/general';

	export let edit = false;

	$: recipient = {} as iAddress;
	let modalComponent: any,
		modalOpen = false,
		passData: any;

	const coreInvoices = new Invoices(),
		coreRecipient = new Recipient();

	let isMounted = false;
	onMount(async () => {
		let response: iGetInvoicesResult | iInvoiceV2 | undefined;
		let invoice: iInvoiceV2 | undefined;
		if (edit) {
			const id = getParam('id');
			response = await coreInvoices.loadInvoice(Number(id));
			invoice = response;
			if (invoice && invoice.markPaidDate && !invoice.markPaidDate.startsWith('000')) {
				await coreInvoices.invoiceInitiatedWarning(undefined, true);
			}
		} else {
			response = await coreInvoices.loadNewInvoice();
			invoice = response?.invoices[0];
			// if (response) {
			// 	recipient = response?.recipient?.[0];
			// }
		}
		isMounted = true;
	});

	const recipientSelect = async () => {
		await coreRecipient.recipientSelect($InvoicesInterface.data.selectedClient);
		recipient = $InvoicesInterface.data.recipient;
	};

	const addNewRecipient = (id = 0) => {
		import('./RecipientModal.svelte').then((component) => {
			modalComponent = component.default;
			modalOpen = true;
			passData = (id && id) || '';
		});
	};

	const handleRecipientSave = async () => {
		const saved = await coreRecipient.reloadRecipients();
		console.log('%csrclibcomponentsInvoicesInvoice.svelte:53 saved', 'color: #007acc;', saved);
		await recipientSelect();
	};

	const fillExpirationDate = () => {
		let invoice = $InvoicesInterface.data.workingData && $InvoicesInterface.data.workingData['invoices'][0];
		if (!invoice) return;

		const dueDate = invoice.dueDate,
			expirationDate = invoice.expirationDate;

		if (!expirationDate || expirationDate.startsWith('000') || new Date(dueDate).getTime() > new Date(expirationDate).getTime()) {
			invoice.expirationDate = dueDate;
		}
	};

	const handleCancel = async () => {
		await coreInvoices.closeInvoice();
		await goto('/invoices');
	};

	onDestroy(async () => {
		recipient = {} as iAddress;
		await coreInvoices.closeInvoice();
	});

	const handleResetInvoice = async () => {
		await coreInvoices.payInvoicePayment($InvoicesInterface.data.workingData as iGetInvoicesResult, true);
		window.location.reload();
	};
</script>

{#if isMounted}
	<div id="invoice" class="container">
		{#if $InvoicesInterface.data.workingData && $InvoicesInterface.data.workingData.invoices[0]}
			{#if $InvoicesInterface.data.workingData.invoices[0].invoiceStatus === 6}
				<div class="b-1 b-light b-r bg-default mb-4 flex w-full! flex-col items-center justify-start gap-6 justify-self-start p-3 md:gap-1 lg:flex-row">
					<div class="flex items-start gap-1">
						<SvgIcon icon="warning-black" className="text-warning" size={22} />
						<span class="t-6 db lh-sm">Payment actions are disabled because a payment request was already initiated and is awaiting completion.</span>
					</div>
					<Button text="Reset Invoice" size={$device.desktop ? 'xs' : 'md'} kind="primary wire mw100" className="ms-auto " onClick={handleResetInvoice} />
				</div>
			{/if}
			{#if $InvoicesInterface.states.invoiceID > -1}
				<div class="row mb-5 flex-col items-end justify-end">
					<span class="db fr cb wa invoiceStatus t-6 mb-2"> <InvoiceStatus status={$InvoicesInterface.data.workingData.invoices[0].invoiceStatus} /></span>
					{#if $InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 4}
						<span class="db fr cb wa text-success fs110"><span class="muted">Paid Amount:</span> <b>{FormatString.Currency($InvoicesInterface.data.workingData.invoices[0].totalPaid)}</b></span>
					{/if}
					<span class="db fr cb wa fs110"
						><span class="muted">
							{#if $InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 7}
								Loss:
							{:else}
								Due Amount:
							{/if}
						</span>
						<b>{FormatString.Currency(Number($InvoicesInterface.data.workingData.invoices[0].totalValue) - $InvoicesInterface.data.workingData.invoices[0].totalPaid)}</b></span
					>
				</div>
			{/if}

			<div class="row g-4 mb-3">
				<div class="col-lg-6">
					<div class="mb-3 flex items-end gap-1">
						<Dropdown
							id="invoiceRecipient"
							search
							items={$InvoicesInterface.data.workingData['recipient']}
							disabled={$InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 6}
							required
							placeholder="Select {_.GetLabel('Recipient')}"
							label="Bill To *"
							itemsConstructor="text:name,value:id"
							bind:selectedValue={$InvoicesInterface.data.selectedClient}
							on:select={() => recipientSelect()}
						/>
						<div class="df gap-1">
							{#if recipient != null}
								<Button kind="default" icon="pencil-square-o" size="lg" text={_.GetLabel('Edit')} onClick={() => addNewRecipient(recipient.id)} />
							{/if}
							<Button kind="default" icon="add-plus" size="lg" text={_.GetLabel('add')} onClick={() => addNewRecipient()} />
						</div>
					</div>
					{#if recipient?.id > 0}
						<Label text="Client Information" />
						<div class="flex items-center gap-1">
							{recipient.company ?? ''}
							{#if recipient.linkedCustomerID}
								<SvgIcon icon="link" size={13} className="text-muted" data-tip="Linked Customer" />
							{/if}
						</div>
						<div>{recipient.address1 ?? ''}</div>
						{#if recipient.state}
							<div>{recipient.city} {recipient.state} {recipient.zip}</div>
						{/if}
						<div>{recipient.country ?? ''}</div>
						<!-- <div>{recipient.email}</div> -->
					{/if}
				</div>
				<div class="col-lg-6">
					{#each $InvoicesInterface.data.workingData['invoices'] as invoice}
						<div class="mb-4 flex gap-1">
							<Input required label={_.GetLabel('Invoice Date') + '*'} size="sm" type="date" placeholder="Invoice Date..." bind:value={invoice['invoiceDate']} />
							<Input required label={_.GetLabel('Due Date') + '*'} size="sm" type="date" placeholder="Due Date..." bind:value={invoice['dueDate']} onInput={fillExpirationDate} />
							<Input required label={_.GetLabel('Expiration Date') + '*'} size="sm" type="date" min={invoice['invoiceDate']} placeholder="Expiration Date..." bind:value={invoice['expirationDate']} />
						</div>
						<Dropdown
							id="toAccountDD"
							disabled={invoice.invoiceStatus == 6}
							required
							search
							items={$accountsIncludingSub}
							className="mb-4"
							label={_.GetLabel('RecAcc') + '*'}
							itemsConstructor="text:displayNameShort,value:id"
							bind:selectedValue={invoice.toAccountID}
						/>
					{/each}
				</div>
			</div>
			<div class="bg-frame b-1 b-r p-3">
				<div class="row mb-4">
					<div class="col-12">
						{#each $InvoicesInterface.data?.workingData?.invoices as invoice}
							{#each invoice.items as item, i}
								{#if item && item.status != 4}
									<!--4 means deleted-->
									<div class="bg-frame b-r mb-3 flex flex-row gap-0">
										<div class="flex w-full!">
											<div class="flex-1">
												<div class="row g-0">
													<div class="col-md-8">
														<Input required label={_.GetLabel('ItmN') + '*'} className="w-full!" componentClass="bbl0 btr0 bbr0 relative focus-z3" bind:value={item.item} />
													</div>
													<div class="col-md-2">
														<Input
															inputmode="numeric"
															required
															label={_.GetLabel('Quantity') + '*'}
															className="w-full!"
															componentClass="btr0 bbr0 btl0 bbl0 relative focus-z3"
															type="number"
															preventPattern={Regex.digitsOnly()}
															bind:value={item.qty}
															onInput={() => coreInvoices.calcTotalAll()}
														/>
													</div>
													<div class="col-md-2">
														<Input
															inputmode="decimal"
															required
															format="currency"
															label={_.GetLabel('Amount') + '*'}
															className="w-full!"
															componentClass="btl0 bbl0 bbr0 relative focus-z3"
															bind:valueUnmasked={item.price}
															on:maskUpdated={async () => {
																// await coreInvoices.calcItemTotal(item.qty, item.price);
																await coreInvoices.calcTotalAll();
															}}
															on:input={() => coreInvoices.calcTotalAll()}
														/>
													</div>
												</div>
												<div class="flex flex-row">
													<TextArea placeholder={_.GetLabel('Description')} className="w-full!" componentClass="btl0 btr0 bt-0 relative focus-z3" bind:value={item.description} />
												</div>
											</div>

											<div class="w20 flex flex-col">
												<span class="form-label db text-right">{_.GetLabel('ItmT')}</span>
												<div class="bg-lightgrey b-r-t-r b-r-b-r !h-full p-3">
													{#key item.qty && item.price}
														<span class="t-6 float-end text-right">
															{FormatString.Currency(item.qty * Number(item.price))}
														</span>
													{/key}
													{#if i > 0}
														<Link
															className="cb float-end"
															kind="danger"
															iconSize="xxxs"
															icon="trash-o"
															iconClass="text-danger"
															text="Delete Item"
															onClick={() => (invoice['items'][i]['status'] = 4)}
														/>
													{/if}
												</div>
											</div>
										</div>
									</div>
								{/if}
							{/each}
							<Button
								icon="add-plus"
								text={_.GetLabel('add') + ' ' + _.GetLabel('item')}
								size="md"
								kind="primary light"
								onClick={() => {
									invoice['items'].push({ id: -1, status: 2, price: '0', qty: 1, description: '', groupName: '', item: '', _total: 0 });
									$InvoicesInterface.data.workingData = $InvoicesInterface.data.workingData;
								}}
							/>
						{/each}
					</div>
				</div>

				<div class="row">
					<div class="col-md-5 col-12">
						<TextArea label={_.GetLabel('AddiNts')} multiline bind:value={$InvoicesInterface.data.workingData['invoices'][0]['memo']} />
					</div>
					<div class="col-md-7 col-12">
						<div class="row">
							<div class="col-12">
								<!-- <table class="ms-auto w-[250px]">
									<tr>
										<td class="label"> Discount: </td>
										<td class="value">
											<Input placeholder="Discount" format="currency" bind:valueUnmasked={$InvoicesInterface.data.workingData['invoices'][0]['discount']} size="xs" />
										</td>
									</tr>
									<tr>
										<td class="label">{_.GetLabel('Total')}:</td>
										<td class="value t-6 fs110">{$itemsTotal}</td>
									</tr>
								</table> -->
								<span class="fr cr t-6">{_.GetLabel('Total')}: {$itemsTotal}</span>
								<span class="muted f-i fr cr fs80">Total excluding possible fees.</span>
								{#if $InvoicesInterface.states.warnEditAwaitPayment}
									<div class="alert alert-warning fs80 fr cb p5 mt-2" style="max-width: 250px;">Invoice payment processing. Changing amount won't show on recipients' invoice.</div>
								{/if}
							</div>

							{#if $InvoicesInterface?.data?.workingData?.paymentMapping?.length && ($InvoicesInterface.states.isNewInvoice || (edit && $InvoicesInterface.forcePayment))}
								<div class="col-12 mt-3 flex flex-col items-end gap-1" class:disabled={!$InvoicesInterface.states.isNewInvoice}>
									<ToggleSwitch label="Force Payment" size="sm" on:check={() => ($InvoicesInterface.forcePayment = true)} on:uncheck={() => ($InvoicesInterface.forcePayment = false)} />
									{#if $InvoicesInterface.forcePayment}
										<Input
											destroyCleanupValue=""
											size="sm"
											className="mb-4"
											disabled={!$InvoicesInterface.states.isNewInvoice}
											wrapperStyle="max-width:350px"
											placeholder="Reason"
											required
											bind:value={$InvoicesInterface.clientNote}
										/>
									{/if}
								</div>
							{/if}
						</div>
					</div>
				</div>
			</div>

			<!-- <div class="invoicePM mb-5">
			{#if $InvoicesInterface.data.workingData["invoices"][0].invoiceStatus != 3 && $InvoicesInterface.data.workingData["invoices"][0].invoiceStatus != 5} 

			{/if}
		</div> -->

			<div class="mt-3 flex gap-2">
				<!-- <Button
				size="lg"
				text="Save Invoice"
				validate="invoice"
				postURL={'transactionsSaveInvoiceV2'}
				postJSON={[$InvoicesInterface.data.workingData['invoices'][0], $InvoicesInterface.data.initialData['invoices'][0]]}
				on:submit={invoiceSaved} /> -->
				<Button size="lg" text="Send Invoice" validate="invoice" on:submit={() => coreInvoices.saveInvoice()} />
				<Button size="lg" kind="default" text={_.GetLabel('cancel')} onClick={handleCancel} />
			</div>

			{#if modalOpen}
				<svelte:component this={modalComponent} bind:open={modalOpen} data={passData} on:newRecipient={() => addNewRecipient()} on:save={handleRecipientSave} />
			{/if}
		{:else}
			<InvoiceLoader />
		{/if}
	</div>
{:else}
	<InvoiceLoader />
	<InvoiceLoader />
{/if}

<style>
	table tr td {
		padding: 5px;
	}

	.label {
		width: 100px;
		font-weight: 600;
		font-size: 14px;
	}

	:global(.invoiceStatus) {
		font-size: 18px;
		line-height: 18px;
	}
	:global(.invoiceStatus svg) {
		width: 22px !important;
		height: 22px !important;
	}
</style>
