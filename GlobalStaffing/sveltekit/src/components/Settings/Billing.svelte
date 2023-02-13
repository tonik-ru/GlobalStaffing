<script lang="ts">
	import { onMount } from 'svelte';
	import { ModalHandler, Dropdown, Table, Tabs, Label, Input, Ticket, Button, SvgIcon } from '../../services/elements';
	import _ from '../../services/utilities/languages';
	import { Billing, SettingsInterface } from './services';
	import { FormatString } from '../../services/utilities/format';
	import { escrow, accounts } from '../../services/utilities/stores';
	import { LOCATION_ORIGIN } from '../../services/utilities/urls';
	import { getSessionSettings } from '../../main-shared';
	import { Accounts } from '../Dashboard/services';
	import { Payments, PaymentsInterface } from '../Payments/services';

	const coreSettings = new Billing();
	const payments = new Payments();

	export let permissions: any = undefined;
	export let activeComponent: any = 'History';

	let tabs = ['History', 'Details'],
		amount: number | null,
		fromAccountID: string | number | null,
		fromAccountBalanceFiat: any,
		fromAccounts: any,
		df: any,
		de: any;

	$: !$SettingsInterface.modal.open ? ((amount = null), (fromAccountID = null)) : '';

	let primaryAccount: any;

	onMount(async () => {
		await getSessionSettings({ escrow: true });
		await coreSettings.getTransactionFees();
		await payments.wizardAccounts();

		fromAccounts = $PaymentsInterface.objects.fromAccounts.filter((i: any) => i.type == 1 || i.type == 2);

		if (!tabs.includes(activeComponent)) {
			activeComponent = 'History';
		}

		if (!primaryAccount) {
			primaryAccount = $accounts.find((i: any) => i.isDefault);
		}
	});

	const downloadHistory = async () => {
		if (df && de) {
			let date = df + '-' + de;
			// let url = window.location.href + "?date=" + date;
			let url = LOCATION_ORIGIN + '/v0/Billing?date=' + encodeURIComponent(date);
			window.open(url, '_blank');
		}
	};

	const formatFee = (value: number) => {
		return value < 0 ? '(' + FormatString.Currency(Math.abs(value)) + ')' : FormatString.Currency(Math.abs(value));
	};

	const selectAmount = (_amount?: number) => {
		amount = _amount || null;
	};

	const handleFundPrimaryAccount = (id: string) => {
		let _Accounts = new Accounts();
		_Accounts.transferToAccount(id);
	};

	const handleClickWeb = (e: any) => {
		coreSettings.getTransactionFeeDetails(e);
	}
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Gas Account</h4>
	<Tabs
		sub
		full={false}
		tabs={[
			{ name: 'History', title: 'History' },
			{ name: 'Details', title: 'Details' },
		]}
		on:select
		bind:activeComponent
	/>

	<div class={activeComponent == 'History' ? '' : 'dn'}>
		<div class="AlignCenter w100" style="max-width: 400px;">
			<div class="billing_acc_info my-4">
				<div class="mb-0 b-r shadow-normal p-r p-4 w100" style="z-index: 2;">
					<span class="h2 t-6 db mb-0 text-center">
						<span>{FormatString.Currency($escrow)}</span>
					</span>
					<span class="db text-center">{_.GetLabel('Gas Account Balance')}</span>
				</div>

				{#if !permissions || (permissions && permissions['Transfer Funds'])}
					<div class="mt-0 b-r shadow-normal p-4 mb-4 bg-lightgrey w100">
						<div class="form-row ai-c jc-c">
							<div class="col-auto">
								<Label text="Auto Replenish" />
							</div>
							<div class="col-auto">
								{#if $SettingsInterface.data.customer}
									<Dropdown
										items={[
											{ text: 'Off', value: 0 },
											{ text: '$20.00', value: 20 },
											{ text: '$30.00', value: 30 },
											{ text: '$40.00', value: 40 },
											{ text: '$50.00', value: 50 },
											{ text: '$100.00', value: 100 },
										]}
										on:select={() => coreSettings.saveReplenishAmount()}
										bind:selectedValue={$SettingsInterface.data.customer.feeReplenishAmount}
									/>
								{/if}
							</div>
						</div>
					</div>

					<div class="w100 dt AlignCenter text-center" style="max-width:340px;">
						{#if primaryAccount && $SettingsInterface.data.customer.feeReplenishAmount && primaryAccount.balanceFiat < $SettingsInterface.data.customer.feeReplenishAmount}
							<span class="d-flex flex-column ai-c lh-sm t-6 mb-4">
								<SvgIcon icon="warning-black" size={26} className="text-warning mb-2" />
								Auto Replenishment will not activate due to lack of funds in your primary wallet!
								<Button text="Fund Primary Account" size="xs" kind="default" className="round mt-3" icon="exchange" onClick={() => handleFundPrimaryAccount(primaryAccount.id)} />
							</span>
						{/if}
						<p class="smaller">
							In order not to delay settlement of transactions, system needs to have available funds in Gas Account. Otherwise your transaction will take longer to complete.
						</p>
						<Button text="Fund Manually" className="round btn-w1" size="md" onClick={() => coreSettings.openModal('fundManual')} />
					</div>
				{/if}
			</div>
		</div>
		<div class="form_regular w100 maxW100 b-r shadow-normal mb-0 mp0 mmb-2">
			<div class="float-end">
				<button
					type="button"
					value="Download"
					class="btn btn-default btn-xxs round mt-2 mmt-0"
					on:click={() => {
						coreSettings.openModal('download');
					}}
				>
					Download
				</button>
			</div>
			<h3 class="mb-0 mh5 mfl mmt-1 mh5">Transaction History</h3>
		</div>

		<Table id="transactionHistory" clickable onClickWeb={handleClickWeb} clearStoreWeb={() => coreSettings.clearTransactionID()} mobileColumnsIndex="0,1,2,3">
			<thead>
				<tr>
					<th>Fee Date</th>
					<th>Transaction ID</th>
					<th>Type</th>
					<th>Recipient</th>
					<th>Transaction Amount</th>
					<th>Fee</th>
				</tr>
			</thead>
			{#if $SettingsInterface.data.transactions}
				<tbody>
					{#each $SettingsInterface.data.transactions as item, i}
						<tr class="gridRow clickable">
							<td>{FormatString.Date(item.createDate)}</td>
							<td id="transactionID">{item.transactionID}</td>
							<td>{item.type}</td>
							<td>{@html item.description ? `To <span class="badge bg-default">${item.description}</span>` : item.name}</td>
							<td>{item.transAmount ? FormatString.Currency(item.transAmount) : ''}</td>
							<td>{formatFee(item.amount)}</td>
						</tr>
						<!-- {#if $SettingsInterface.data.singleTransaction && $SettingsInterface.data.transactionID == item.transactionID} -->
						<tr class="tempWeb" class:dn={$SettingsInterface.data.transactionID != item.transactionID}>
							<td colspan="6" class="bg-light">
								<p class="fw-bold">Transaction Details</p>

								<table class="bg-white">
									<tr>
										<td>Type</td>
										<td>Cost</td>
										<td>From</td>
										<td>To</td>
									</tr>
									{#if $SettingsInterface.data.singleTransaction}
										{#each $SettingsInterface.data.singleTransaction.transactions as singleItem}
											<tr class="grid_extra_line">
												<td>{singleItem.Type}</td>
												<td>{singleItem.Cost}</td>
												<td>{singleItem.From || '--'}</td>
												<td>{singleItem.To || '--'}</td>
											</tr>
										{/each}
										<tr>
											<!-- <td>{$SettingsInterface.data.transactionID}</td> -->
										</tr>
									{/if}
								</table>

								<!-- <div class="row mt-2">
									{#if $SettingsInterface.data.singleTransaction}
										{#each $SettingsInterface.data.singleTransaction.fees as singleItem}
											{#if !['Service Fee', 'Network Transfer'].includes(singleItem.Type)}
												<div class="col-3">
													<span>{singleItem.Type}</span> <br />
													<span class="fw-bold">{singleItem.Cost}</span>
												</div>
											{/if}
										{/each}
									{/if}
								</div> -->
							</td>
						</tr>
						<!-- {/if} -->
					{/each}
				</tbody>
			{/if}
		</Table>
	</div>

	<div class={activeComponent == 'Details' ? '' : 'dn'}>
		<div class="p-4">
			<Table id="detailsTable">
				<thead>
					<tr>
						<th>Type</th>
						<th>Fee</th>
					</tr>
				</thead>
				{#if $SettingsInterface.data.transactionFees}
					<tbody>
						{#each $SettingsInterface.data.transactionFees as item}
							<tr class="gridRow">
								<td>{_.GetLabel(item.ID)}</td>
								<td>{item.Value}</td>
							</tr>
						{/each}
					</tbody>
				{/if}
			</Table>
		</div>
	</div>

	{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'fundManual'}
		<ModalHandler
			title="Manual Fee Replenishment"
			type="Modal"
			keepOpen
			on:submit={() => coreSettings.saveReplenishFeeAmount(amount, fromAccountID, fromAccountBalanceFiat)}
			bind:open={$SettingsInterface.modal.open}
			actionText="Replenish"
		>
			<div class="col-12" id="replenishModal">
				<span class="db mb-2 t-6">From Account:</span>
				<Dropdown
					size="md"
					search
					required
					className="mb-3"
					placeholder="Select Source"
					itemsConstructor="value2:balanceFiat"
					accounts={fromAccounts}
					bind:selectedValue={fromAccountID}
					bind:selectedValue2={fromAccountBalanceFiat}
				/>

				<span class="db mb-2 t-6">Available Replenish Packages:</span>

				<div class="d-flex jc-c gap-2">
					<Ticket title="$25" className="mb-3" value="25" selectable group="a1" on:select={() => selectAmount(25)} on:unselect={() => (amount = null)} />
					<Ticket title="$50" className="mb-3" value="50" selectable group="a1" on:select={() => selectAmount(50)} on:unselect={() => (amount = null)} />
					<Ticket title="$100" className="mb-3" value="100" selectable group="a1" on:select={() => selectAmount(100)} on:unselect={() => (amount = null)} />
					<Ticket title="$500" className="mb-3" value="500" selectable group="a1" on:select={() => selectAmount(500)} on:unselect={() => (amount = null)}>
						<!-- <span>+$10 free</span> -->
					</Ticket>
					<Ticket title="$1000" className="mb-3" value="1000" selectable group="a1" on:select={() => selectAmount(1000)} on:unselect={() => (amount = null)}>
						<!-- <span>+$30 free</span> -->
					</Ticket>
				</div>
				<p>Above amount will be deducted from your account right away. It will appear in your Gas Account within few min</p>
				<p>Gas Account is used to pay for future transactions and doesn't expire</p>
				{#if amount}
					<span class="d-flex jc-between">
						<p>
							Current balance: <span class="fw-bold">{FormatString.Currency($escrow)}</span>
						</p>
						<p>
							After replenishment: <span class="fw-bold">{FormatString.Currency($escrow + amount)}</span>
						</p>
					</span>
				{/if}
			</div>
		</ModalHandler>
	{/if}

	{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'download'}
		<ModalHandler title="Download Your Transaction History" type="Modal" on:submit={downloadHistory} bind:open={$SettingsInterface.modal.open} actionText="Download">
			<Input label="From Date" type="date" className="mx-auto w-50 mb-4" bind:value={df} />
			<Input label="To Date" type="date" className="mx-auto w-50" min={df && df} bind:value={de} />
		</ModalHandler>
	{/if}

	{#if $SettingsInterface.states.saveReplenish}
		<ModalHandler
			title="Transaction was submitted successfully"
			type="Modal"
			kind="success"
			message
			bind:open={$SettingsInterface.states.saveReplenish}
			text={$SettingsInterface.data.customer.feeReplenishAmount == '0' && !amount ? 'Account will not be funded shortly.' : 'Account will be funded shortly.'}
			on:close={() => ($SettingsInterface.modal.open = false)}
		/>
	{/if}

	{#if $SettingsInterface.modal.error && $SettingsInterface.modal.open && $SettingsInterface.modal.type == 'error'}
		<ModalHandler text={$SettingsInterface.modal.text} type="error" bind:open={$SettingsInterface.modal.error} />
	{/if}
</div>

<style>
	:global(.badge) {
		color: #000 !important;
	}
</style>
