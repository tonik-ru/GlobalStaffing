<script lang="ts">
	import { onMount } from 'svelte';
	import { ModalHandler, Dropdown, Table, Tabs, Label, Input, Ticket, Button, SvgIcon, WalletAddress } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { Billing, SettingsInterface } from './services';
	import { FormatString, number } from '$lib/services/utilities/format';
	import { escrow, accounts, accountInformation, accountsIncludingSub } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { reportsGasExternalDownload } from '$lib/components/Reports/services';
	import { getSessionSettings } from '$lib/main-shared';
	import { Accounts } from '../Dashboard/services';
	// import { Payments, PaymentsStore } from '../Payments3/services';
	import { device } from '$lib/services/utilities/general';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	const coreSettings = new Billing();
	// const payments = new Payments();

	// export let permissions: any = undefined;
	export let activeComponent: any = 'History';

	let tabs = ['History', 'Details'],
		amount: number,
		fromAccountID: number,
		fromAccountBalanceFiat: any,
		fromAccounts: any,
		df: any,
		de: any;

	$: !$SettingsInterface.modal.open ? ((amount = 0), (fromAccountID = 0)) : '';
	$: customAmount = null;

	let primaryAccount: any;

	onMount(async () => {
		await getSessionSettings({ escrow: true });
		await coreSettings.getTransactionFees();
		// await payments.wizardAccounts();

		fromAccounts = $accountsIncludingSub.filter((i: AddressBook.account) => i.type == 1 || i.type == 2);

		if (!tabs.includes(activeComponent)) {
			activeComponent = 'History';
		}

		if (!primaryAccount) {
			primaryAccount = $accounts.find((i: any) => i.isDefault);
		}
	});

	const downloadHistory = async () => {
		if (df && de) {
			await reportsGasExternalDownload(df, de);
		}
	};

	const formatFee = (value: number) => {
		return value < 0 ? '(' + FormatString.Currency(Math.abs(value)) + ')' : FormatString.Currency(Math.abs(value));
	};

	let cTmr: NodeJS.Timeout;
	const selectAmount = (_amount: number | null) => {
		amount = _amount ?? 0;
		clearTimeout(cTmr);
		cTmr = setTimeout(() => {
			if (customAmount) {
				amount = customAmount;
			}
		}, 500);
	};

	const handleFundPrimaryAccount = (id: string) => {
		let _Accounts = new Accounts();
		_Accounts.transferToAccount(id);
	};

	const handleClickWeb = (e: any) => {
		coreSettings.getTransactionFeeDetails(e);
	};

	$: warningAutoReplenish =
		$accountInformation.settingsData.customer.allowGasReplenish &&
		primaryAccount &&
		$SettingsInterface.data.customer.feeReplenishAmount &&
		primaryAccount.balanceFiat < $SettingsInterface.data.customer.feeReplenishAmount;
</script>

<div class={activeComponent == 'History' ? '' : 'dn'}>
	{#if $permissions.payment}
		<div class="relative mb-10 flex w-full! flex-col gap-6 md:flex-row">
			<!-- {#if warningAutoReplenish}
					<div
						class="bg-default b-r c-p h-default-hover relative flex flex-row items-center justify-center gap-1 p-2 text-center"
						on:click={() => handleFundPrimaryAccount(primaryAccount.id)}
						on:keydown={(e) => {
							if (e.key === 'Enter') {
								handleFundPrimaryAccount(primaryAccount.id);
							}
						}}
						role="button"
						tabindex={0}
					>
						<SvgIcon icon="warning-black" size={16} className="text-warning" />
						<span class="fs85 t-4 lh-sm t-4"
							><span class="text-default t-6 text-decoration-underline c-p h-primary-text" on:click={() => handleFundPrimaryAccount(primaryAccount.id)}>Fund Primary Wallet</span> to enable auto replenishment
							feature.</span
						>
					</div>
				{/if} -->

			<div class="ss b-r bg-frame relative flex w-full! flex-1 flex-col overflow-hidden" style={$device.desktop ? 'max-width:50%' : ''}>
				<div
					class="bb-1 b-light z2 bg-blur-thin ss relative flex w-full! items-center justify-between gap-1 p-3
					"
				>
					<span class="fs110 t-6">Fees</span>
					<div class="flex">
						<Button
							text="What is fee wallet?"
							tip="In order not to delay settlement of transactions, system needs to have available funds in Fees Wallet. Otherwise your transaction will take longer to complete."
							size={20}
							kind="default"
							className="round px-2 py-1 ha lh-lg fs70"
							iconSize={10}
							icon="info"
						/>
					</div>
				</div>

				<div class="flex w-full! flex-col items-center justify-between gap-6 p-3 py-5 md:flex-row md:gap-1">
					<div class="z2 relative flex w-full! flex-col items-start" style="z-index: 2;">
						<div class="flex flex-col items-start gap-1">
							<span class="h5 t-6 t-5 lh-1 mb-0">
								<span>{FormatString.Currency($escrow)}</span>
							</span>
							<span class="fs75 t-5 lh-1 flex flex-row items-center gap-2">Fee Wallet Balance </span>
						</div>
					</div>

					<div class="z2 relative flex w-full! flex-col gap-2">
						<div class="relative flex flex-row items-end gap-6">
							{#if $permissions.settingsData.customer.allowGasReplenish}
								<div class="flex w-full! flex-col gap-2">
									{#if $SettingsInterface.data.customer}
										<Dropdown
											portalToBody
											label="Auto Replenish"
											labelClass="fs70 t-6 mb-1"
											tip="Auto Replenish will replenish your fee account with the amount you specify. This will help you avoid delays in settlement of transactions."
											tipSize={14}
											minWidth={140}
											size="sm"
											items={[
												{ text: 'Off', value: 0 },
												{ text: '$20.00', value: 20 },
												{ text: '$30.00', value: 30 },
												{ text: '$40.00', value: 40 },
												{ text: '$50.00', value: 50 },
												{ text: '$100.00', value: 100 }
											]}
											on:select={() => coreSettings.saveReplenishAmount()}
											bind:selectedValue={$SettingsInterface.data.customer.feeReplenishAmount}
										/>
									{/if}
								</div>
								<div class="separator-vertical mx-1" style="height:41px;"><span class="text-neutral">OR</span></div>
								<Button text="Fund Manually" icon="outline/wallet" iconSize={12} className="fs80 t-6 px-3" kind="blur" size="sm" onClick={() => coreSettings.openModal('fundManual')} />
							{:else}
								<Button text="Fund Fees Wallet" icon="outline/wallet" iconSize={12} className="fs80 t-6 px-3 ms-auto" kind="blur" size="sm" onClick={() => coreSettings.openModal('fundManual')} />
							{/if}
						</div>
					</div>
				</div>
				<CanvasBlobBackground blur={4} speed={0.35} className="w-full! !h-full absolute z1" width="100%" height="100%" opacity={0.2} color1="#0025ff" color2="#fff" color3="#0025ff" />
			</div>

			{#if $accountInformation.replenishGasWallet}
				<div class="ss b-r bg-frame relative flex w-full! flex-1 flex-col overflow-hidden" style={$device.desktop ? 'max-width:50%' : ''}>
					<div
						class="bb-1 b-light z2 bg-blur-thin ss relative flex w-full! items-center justify-between gap-1 p-3
				"
					>
						<span class="fs110 t-6">Gas</span>
						<div class="flex">
							<!-- <Button
								text="What is gas wallet?"
								tip="In order not to delay settlement of transactions, system needs to have available funds in Gas Wallet. Otherwise your transaction will take longer to complete."
								size={20}
								kind="default"
								className="round px-2 py-1 ha lh-lg fs70"
								iconSize={10}
								icon="info"
							/> -->
						</div>
					</div>

					<div class="flex h-full! w-full! flex-row items-center justify-end p-3">
						<div class="z2 relative flex w-full! flex-col items-start" style="z-index: 2;">
							<div class="flex flex-col items-start gap-1">
								<span class="h5 t-6 t-5 lh-1 mb-0">
									<span>{FormatString.Currency($accountInformation.replenishGasWalletBalanceFiat)}</span>
								</span>
								<span class="fs75 t-5 lh-1 flex flex-row items-center gap-2">Gas Wallet Balance </span>
							</div>
						</div>

						<div class="z2 relative flex w-full! flex-col justify-end gap-2">
							<div class="flex flex-row items-center justify-end gap-6">
								<Button text="Fund Gas Wallet" icon="outline/wallet" iconSize={12} className="fs80 t-6 px-3 ms-auto" kind="blur" size="sm" onClick={() => coreSettings.openModal('fundGas')} />
							</div>
						</div>
					</div>
					<CanvasBlobBackground blur={4} speed={0.35} className="w-full! !h-full absolute z1" width="100%" height="100%" opacity={0.2} color1="#5831b8" color2="#fff" color3="#5831b8" />
				</div>
			{/if}
		</div>
	{/if}

	<div class=" mb-2 flex w-full! flex-row justify-between gap-1">
		<h6 class="mh5 mfl mmt-1 mh5 mb-0">Transaction History</h6>
		<div class="float-end">
			<button
				type="button"
				value="Download"
				class="btn btn-default btn-xxs round"
				on:click={() => {
					coreSettings.openModal('download');
				}}
			>
				Download
			</button>
		</div>
	</div>

	<Table id="transactionHistory" className="bg-white b-r p-3 ss" clickable onClickWeb={handleClickWeb} clearStoreWeb={() => coreSettings.clearTransactionID()} mobileColumnsIndex="0,1,2,3">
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
						<td>{@html item.description ? `To <span class="bg-default p-1 b-r lh-1 t-5">${item.description}</span>` : item.name}</td>
						<td>{item.transAmount ? FormatString.Currency(item.transAmount) : ''}</td>
						<td>{formatFee(item.amount)}</td>
					</tr>
					<!-- {#if $SettingsInterface.data.singleTransaction && $SettingsInterface.data.transactionID == item.transactionID} -->
					<tr class="tempWeb" class:dn={$SettingsInterface.data.transactionID != item.transactionID}>
						<td colspan="6" class="bg-light">
							<p class="font-bold">Transaction Details</p>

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
													<span class="font-bold">{singleItem.Cost}</span>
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

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'fundManual'}
	<ModalHandler
		title="Manual Fee Replenishment"
		kind="crystal"
		keepOpen
		on:submit={() => coreSettings.saveReplenishFeeAmount(amount, fromAccountID, fromAccountBalanceFiat)}
		bind:open={$SettingsInterface.modal.open}
		on:close={() => {
			customAmount = null;
			amount = 0;
		}}
		actionText="Replenish"
	>
		{#if $accountInformation.incomingGasWallet}
			<div class="bg-default b-r relative mb-4 overflow-hidden p-4">
				<div class="mb-3 flex items-center gap-2">
					<div class="bg-primary-soft b-r flex items-center justify-center p-2">
						<SvgIcon icon="outline/wallet" size={18} className="text-primary" />
					</div>
					<div class="flex flex-col">
						<span class="t-6 font-semibold">Direct Deposit</span>
					</div>
				</div>

				<div class="bg-frame b-r mb-3 p-3">
					<span class="fs80 t-5 db mb-2">Deposit Address</span>
					<div class="flex items-center gap-1.5">
						<SvgIcon coinCode="USDC" size={18} className="text-primary" showCoinCode={false} />
						<WalletAddress address={$accountInformation.incomingGasWallet} coinCode="USDC" network="ETH" className="fs100 t-6" iconSize={14} />
					</div>
				</div>

				<div class="bg-warning-soft b-r flex items-center gap-2 p-2">
					<SvgIcon icon="warning-black" size={14} className="text-warning mt-0.5 shrink-0" />
					<span class="fs75 t-5 lh-sm">
						Only send <span class="t-6 font-semibold">USDC</span> on the <span class="t-6 font-semibold">Ethereum</span> network. Sending other assets may result in permanent loss.
					</span>
				</div>
			</div>
			<span class="horizontal-separator mb-4"><span>OR</span></span>
		{/if}
		<div class="col-12" id="replenishModal">
			<span class="db t-6 mb-2">Source Wallet:</span>
			<Dropdown
				size="lg"
				search
				required
				className="mb-3"
				placeholder="Select Source"
				itemsConstructor="value2:balanceFiat"
				accounts={fromAccounts}
				bind:selectedValue={fromAccountID}
				bind:selectedValue2={fromAccountBalanceFiat}
			/>

			<span class="db t-6 mb-2">Available Replenish Packages:</span>

			<div class="mb-3 flex flex-col justify-center gap-2 md:flex-row">
				<Ticket
					disabled={customAmount ? true : false}
					disabledUnselect
					title="$25"
					className="flex-1 text-center"
					value="25"
					selectable
					group="a1"
					on:select={() => selectAmount(25)}
					on:unselect={() => (amount = 0)}
				/>
				<Ticket
					disabled={customAmount ? true : false}
					disabledUnselect
					title="$50"
					className="flex-1 text-center"
					value="50"
					selectable
					group="a1"
					on:select={() => selectAmount(50)}
					on:unselect={() => (amount = 0)}
				/>
				<Ticket
					disabled={customAmount ? true : false}
					disabledUnselect
					title="$100"
					className="flex-1 text-center"
					value="100"
					selectable
					group="a1"
					on:select={() => selectAmount(100)}
					on:unselect={() => (amount = 0)}
				/>
				<Ticket
					disabled={customAmount ? true : false}
					disabledUnselect
					title="$500"
					className="flex-1 text-center"
					value="500"
					selectable
					group="a1"
					on:select={() => selectAmount(500)}
					on:unselect={() => (amount = 0)}
				>
					<!-- <span>+$10 free</span> -->
				</Ticket>
				<Input
					size="xl"
					format="currency"
					className="flex-1"
					style="min-width: 140px;"
					elementClass="!h-full"
					selectAll
					componentClass="{$device.desktop ? '!h-full' : ''} t-6"
					inputmode="decimal"
					placeholder="Custom"
					bind:valueUnmasked={customAmount}
					onInput={() => selectAmount(null)}
				/>
				<!-- <Ticket title="$1000" className="mb-3" value="1000" selectable group="a1" on:select={() => selectAmount(1000)} on:unselect={() => (amount = 0)}>
				</Ticket> -->
			</div>
			<p>Above amount will be deducted from your account right away. It will appear in your fees wallet within few minutes.</p>
			<p>Fees wallet is used to pay for future transactions and doesn't expire.</p>
			{#if amount}
				<span class="flex justify-between">
					<p>
						Current balance: <span class="font-bold">{FormatString.Currency($escrow)}</span>
					</p>
					<p>
						After replenishment: <span class="font-bold">{FormatString.Currency($escrow + number(amount))}</span>
					</p>
				</span>
			{/if}
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'fundGas'}
	<ModalHandler title="Fund Gas Wallet" kind="crystal" message bind:open={$SettingsInterface.modal.open}>
		<div class="flex flex-col gap-6">
			<!-- Option 1: Direct Deposit -->
			<div class="bg-default b-r relative overflow-hidden p-4">
				<div class="mb-3 flex items-center gap-2">
					<div class="bg-primary-soft b-r flex items-center justify-center p-2">
						<SvgIcon icon="outline/wallet" size={18} className="text-primary" />
					</div>
					<div class="flex flex-col">
						<span class="t-6 font-semibold">Direct Deposit</span>
						<span class="fs75 t-4">Send ETH to your gas wallet</span>
					</div>
				</div>

				<div class="bg-frame b-r mb-3 p-3">
					<span class="fs80 t-5 db mb-2">Deposit Address</span>
					<div class="flex items-center gap-1.5">
						<SvgIcon coinCode="ETH" size={18} className="text-primary" showCoinCode={false} />
						<WalletAddress address={$accountInformation.replenishGasWallet} coinCode="ETH" network="ETH" className="fs100 t-6" iconSize={14} />
					</div>
				</div>

				<div class="bg-warning-soft b-r flex items-center gap-2 p-2">
					<SvgIcon icon="warning-black" size={14} className="text-warning mt-0.5 shrink-0" />
					<span class="fs75 t-5 lh-sm">
						Only send <span class="t-6 font-semibold">ETH</span> on the <span class="t-6 font-semibold">Ethereum</span> network. Sending other assets may result in permanent loss.
					</span>
				</div>
			</div>

			<span class="horizontal-separator"><span class="fs80 t-4">OR</span></span>

			<!-- Option 2: Fund via Payments -->
			<div class="bg-default b-r p-4 opacity-60">
				<div class="mb-3 flex items-center gap-2">
					<div class="bg-neutral-soft b-r flex items-center justify-center p-2">
						<SvgIcon icon="bolt" size={18} className="t-4" />
					</div>
					<div class="flex flex-col">
						<span class="t-6 font-semibold">Fund via Payments</span>
						<span class="fs75 t-4">Transfer from your existing wallets</span>
					</div>
				</div>

				<Button text="Fund from Wallets" icon="outline/arrow-right" iconSize={12} className="w-full! justify-center" kind="default" size="md" disabled={true} />
				<span class="fs70 t-4 db mt-2 text-center">Coming soon</span>
			</div>
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'download'}
	<ModalHandler title="Download Your Transaction History" kind="crystal" on:submit={downloadHistory} bind:open={$SettingsInterface.modal.open} actionText="Download">
		<Input label="From Date" type="date" className="mx-auto w-[50%] mb-4" bind:value={df} />
		<Input label="To Date" type="date" className="mx-auto w-[50%]" min={df && df} bind:value={de} />
	</ModalHandler>
{/if}

{#if $SettingsInterface.states.saveReplenish}
	<ModalHandler
		title="Transaction was submitted successfully"
		kind="success"
		message
		bind:open={$SettingsInterface.states.saveReplenish}
		text={$SettingsInterface.data.customer.feeReplenishAmount === 0 && !amount ? 'Account will not be funded shortly.' : 'Account will be funded shortly.'}
		on:close={() => ($SettingsInterface.modal.open = false)}
	/>
{/if}

{#if $SettingsInterface.modal.error && $SettingsInterface.modal.open && $SettingsInterface.modal.type == 'error'}
	<ModalHandler text={$SettingsInterface.modal.text} type="error" bind:open={$SettingsInterface.modal.error} />
{/if}

<style>
	:global(.badge) {
		color: #000;
	}
</style>
