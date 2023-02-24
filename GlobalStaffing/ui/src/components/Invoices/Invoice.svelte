<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { FormatString } from '../../services/utilities/format';
	import { Dropdown, Input, TextArea, Button, Link, Label, ToggleSwitch, SvgIcon } from './../../services/elements';
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import { Invoices, Recipient, InvoicesInterface, itemsTotal } from './services';
	import { onMount } from 'svelte';
	import { Regex } from '../../services/utilities/regex';
	import { RecurringModals } from '../modals/recurringModals';

	let recipient = null,
		modalComponent,
		modalOpen = false,
		passData;

	const coreInvoices = new Invoices(),
		coreRecipient = new Recipient();

	onMount(async () => {
		let invoice = await coreInvoices.loadNewInvoice();
		if (invoice.invoices[0]) {
			invoice = invoice.invoices[0];
			if (invoice.recipient) recipient = invoice.recipient;
		}
	});

	const recipientSelect = async () => {
		await coreRecipient.recipientSelect($InvoicesInterface.data.selectedClient);
		recipient = $InvoicesInterface.data.recipient;

		if ($InvoicesInterface.objects.modal && $InvoicesInterface.objects.modal.selectCustomerModal) {
			import('./SelectCustomerModal.svelte').then((component) => {
				modalComponent = component.default;
				modalOpen = true;
				passData = $InvoicesInterface.objects.modal.passData;
			});
		}
	};

	const addNewRecipient = (id = null) => {
		import('./NewCustomerModal.svelte').then((component) => {
			modalComponent = component.default;
			modalOpen = true;
			passData = (id && id) || '';
		});
	};

	const fillExpirationDate = () => {
		let invoice = $InvoicesInterface.data.workingData['invoices'][0];
		if (!invoice) return;

		const dueDate = invoice.dueDate,
			expirationDate = invoice.expirationDate;

		if (!expirationDate || expirationDate.startsWith('000') || new Date(dueDate).getTime() > new Date(expirationDate).getTime()) {
			invoice.expirationDate = dueDate;
		}
	};

	const removeLinkedCustomer = async () => {
		let rec = recipient;
		rec['status'] = 3;
		rec['linkedCustomerID'] = 0;
		let save = await coreRecipient.saveRecipient(rec);
		let modal = new RecurringModals();
		if (save) {
			modal.success();
		}
		await coreRecipient.reloadRecipients();
	};
</script>

<!-- ##################### -->
<div id="invoice" class="container" on:dragstart|preventDefault={() => null}>
	{#if $InvoicesInterface.data.workingData && $InvoicesInterface.data.workingData.invoices[0] && $InvoicesInterface?.states?.editInvoice}
		{#if $InvoicesInterface.states?.invoiceID > -1}
			<div class="row jc-e ai-e flex-column mb-5">
				<span class="db fr cb wa invoiceStatus t-6 mb-2"><InvoiceStatus status={$InvoicesInterface.data.workingData.invoices[0].invoiceStatus} /></span>
				{#if $InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 4}
					<span class="db fr cb wa text-success fs110">
						<span class="muted">Paid Amount:</span>
						<b>{FormatString.Currency($InvoicesInterface.data.workingData.invoices[0].totalPaid)}</b>
					</span>
				{/if}
				<span class="db fr cb wa fs110">
					<span class="muted">
						{#if $InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 7}
							Loss:
						{:else}
							Due Amount:
						{/if}
					</span>
					<b>{FormatString.Currency(Number($InvoicesInterface.data.workingData.invoices[0].totalValue) - $InvoicesInterface.data.workingData.invoices[0].totalPaid)}</b>
				</span>
			</div>
		{/if}

		<div class="row mb-3 g-4">
			<div class="col-lg-6">
				<div class="d-flex ai-e mb-3 gap-1">
					<Dropdown
						id="invoiceRecipient"
						search
						items={$InvoicesInterface.data.workingData['recipient']}
						disabled={$InvoicesInterface.data.workingData.invoices[0].invoiceStatus == 6}
						required
						placeholder="Select {_.GetLabel('Recipient')}"
						label={_.GetLabel('Recipient') + '*'}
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
				{#if recipient != null}
					<Label text="Client Information" />
					{#if recipient.company}
						<div>{recipient.company}</div>
					{/if}
					{#if recipient.address1}
						<div>{recipient.address1}</div>
					{/if}
					{#if recipient.state}
						<div>{recipient.city} {recipient.state} {recipient.zip}</div>
					{/if}
					{#if recipient.country}
						<div>{recipient.country}</div>
					{/if}
					{#if recipient.email}
						<div>{recipient.email}</div>
					{/if}

					{#if recipient.linkedCustomerID}
					<div class="d-flex flex-row ai-c">
						Linked Customer ID: {recipient.linkedCustomerID}
						<Button size="xxs" kind="transparent" icon="trash-o" className="ms-1" iconSize={16} onClick={removeLinkedCustomer} />
					</div>
					{/if}
				{/if}
			</div>
			<div class="col-lg-6">
				{#each $InvoicesInterface.data.workingData['invoices'] as invoice}
					<div class="d-flex gap-3 mb-4">
						<Input required label={_.GetLabel('Invoice Date') + '*'} size="lg" type="date" placeholder="Invoice Date..." bind:value={invoice['invoiceDate']} />
						<Input required label={_.GetLabel('Due Date') + '*'} size="lg" type="date" placeholder="Due Date..." bind:value={invoice['dueDate']} onInput={fillExpirationDate} />
						<Input
							required
							label={_.GetLabel('Expiration Date') + '*'}
							size="lg"
							type="date"
							min={invoice['invoiceDate']}
							placeholder="Expiration Date..."
							bind:value={invoice['expirationDate']}
						/>
					</div>
					<Dropdown
						id="toAccountDD"
						disabled={invoice.invoiceStatus == 6}
						required
						search
						items={$InvoicesInterface.data.workingData['accounts']}
						className="mb-4"
						label={_.GetLabel('RecAcc') + '*'}
						itemsConstructor="text:name,value:id"
						bind:selectedValue={invoice.toAccountID}
					/>
				{/each}
			</div>
		</div>
		<div class="bg-white p-3 ss">
			<div class="row mb-4">
				<div class="col-12">
					{#each $InvoicesInterface.data.workingData['invoices'] as invoice}
						{#each invoice['items'] as item, i}
							{#if item && item['status'] != 4}
								<!--4 means deleted-->
								<div class="d-flex flex-row gap-0 bg-white mb-3 b-r">
									<div class="d-flex w100">
										<div class="flex-1">
											<div class="row g-0">
												<div class="col-md-8">
													<Input required label={_.GetLabel('ItmN') + '*'} className="w100" componentClass="bbl0 btr0 bbr0 p-r focus-z3" bind:value={item['item']} />
												</div>
												<div class="col-md-2">
													<Input
														required
														label={_.GetLabel('Quantity') + '*'}
														className="w100"
														componentClass="btr0 bbr0 btl0 bbl0 p-r focus-z3"
														type="number"
														preventPattern={Regex.digitsOnly()}
														bind:value={item['qty']}
														onInput={() => coreInvoices.calcTotalAll()}
													/>
												</div>
												<div class="col-md-2">
													<Input
														required
														format="currency"
														label={_.GetLabel('Amount') + '*'}
														className="w100"
														componentClass="btl0 bbl0 bbr0 p-r focus-z3"
														bind:valueUnmasked={item['price']}
														on:maskUpdated={() => {
															coreInvoices.calcTotalAll();
															coreInvoices.calcItemTotal(item['qty'], item['price']);
														}}
													/>
												</div>
											</div>
											<div class="d-flex flex-row">
												<TextArea placeholder={_.GetLabel('Description')} className="w100" componentClass="btl0 btr0 bt-0 p-r focus-z3" bind:value={item['description']} />
											</div>
										</div>

										<div class="w20 d-flex flex-column">
											<span class="form-label db text-end">{_.GetLabel('ItmT')}</span>
											<div class="bg-lightgrey h-100 p-3 b-r-t-r b-r-b-r">
												<span class="t-6 float-end text-end">{item['total'] ? item['total'] : coreInvoices.calcItemTotal(item['qty'], item['price'])}</span>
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
								invoice['items'].push({ id: -1, status: 2, price: 0, qty: 1 });
								$InvoicesInterface.data.workingData = $InvoicesInterface.data.workingData;
							}}
						/>
					{/each}
				</div>
			</div>

			<div class="row">
				<div class="col-12 col-md-5">
					<TextArea label={_.GetLabel('AddiNts')} multiline bind:value={$InvoicesInterface.data.workingData['invoices'][0]['memo']} />
				</div>
				<div class="col-12 col-md-7">
					<div class="row">
						<div class="col-12">
							<span class="fr cr t-6">{_.GetLabel('Total')}: {$itemsTotal}</span>
							<span class="muted f-i fr cr fs80">Total excluding possible fees.</span>
							{#if $InvoicesInterface.states?.warnEditAwaitPayment}
								<div class="alert alert-warning fs80 fr cb p5 mt-2" style="max-width: 250px;">Invoice payment processing. Changing amount won't show on recipients' invoice.</div>
							{/if}
						</div>

						{#if $InvoicesInterface && $InvoicesInterface.states}
							{#if $InvoicesInterface?.data?.workingData?.paymentMapping?.length && ($InvoicesInterface?.states?.isNewInvoice || ($InvoicesInterface?.states?.editInvoice && $InvoicesInterface?.forcePayment))}
								<div class="col-12 d-flex ai-e flex-column gap-1 mt-3" class:disabled={!$InvoicesInterface.states?.isNewInvoice}>
									<ToggleSwitch label="Force Payment" size="sm" on:check={() => ($InvoicesInterface.forcePayment = true)} on:uncheck={() => ($InvoicesInterface.forcePayment = false)} />
									{#if $InvoicesInterface.forcePayment}
										<Input
											destroyCleanupValue=""
											size="sm"
											className="mb-4"
											disabled={!$InvoicesInterface.states?.isNewInvoice}
											wrapperStyle="max-width:350px"
											placeholder="Reason"
											required
											bind:value={$InvoicesInterface.clientNote}
										/>
									{/if}
								</div>
							{/if}
						{/if}
					</div>
				</div>
			</div>
		</div>

		<!-- <div class="invoicePM mb-5">
			{#if $InvoicesInterface.data.workingData["invoices"][0].invoiceStatus != 3 && $InvoicesInterface.data.workingData["invoices"][0].invoiceStatus != 5} 

			{/if}
		</div> -->

		<div class="d-flex gap-2 mt-3">
			<!-- <Button
				size="lg"
				text="Save Invoice"
				validate="invoice"
				postURL={'transactionsSaveInvoiceV2'}
				postJSON={[$InvoicesInterface.data.workingData['invoices'][0], $InvoicesInterface.data.initialData['invoices'][0]]}
				on:submit={invoiceSaved} /> -->
			<Button size="lg" text="Save Request" validate="invoice" on:submit={() => coreInvoices.saveInvoice()} />
			<Button size="lg" kind="default" text={_.GetLabel('cancel')} onClick={() => coreInvoices.closeInvoice()} />
		</div>

		{#if modalOpen}
			<svelte:component this={modalComponent} bind:open={modalOpen} data={passData} on:newRecipient={() => addNewRecipient()} on:save={() => coreRecipient.reloadRecipients()} />
		{/if}
	{:else}
		<InvoiceLoader />
	{/if}
</div>

<style>
	:global(.invoiceStatus) {
		font-size: 18px;
		line-height: 18px;
	}
	:global(.invoiceStatus svg) {
		width: 22px !important;
		height: 22px !important;
	}
</style>
