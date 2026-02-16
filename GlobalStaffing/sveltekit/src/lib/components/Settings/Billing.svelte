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
	import GridLoader from '$components/loaders/components/GridLoader.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	const coreSettings = new Billing();
	// const payments = new Payments();

	// export let permissions: any = undefined;
	export let activeComponent: any = 'History';

	let tabs = ['History', 'Details'],
		amount: number,
		fromAccountID: number,
		fromAccountBalanceFiat: any,
		fromAccounts: any,
		gasAmount: number,
		gasFromAccountID: number,
		gasFromAccountBalanceFiat: any,
		gasCustomAmount: any = null,
		df: any,
		de: any;

	$: !$SettingsInterface.modal.open ? ((amount = 0), (fromAccountID = 0), (gasAmount = 0), (gasFromAccountID = 0)) : '';
	$: customAmount = null;

	let primaryAccount: any;

	onMount(async () => {
		$SettingsInterface.states.loadingTransactions = true;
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

	let gasTmr: NodeJS.Timeout;
	const selectGasAmount = (_amount: number | null) => {
		gasAmount = _amount ?? 0;
		clearTimeout(gasTmr);
		gasTmr = setTimeout(() => {
			if (gasCustomAmount) {
				gasAmount = gasCustomAmount;
			}
		}, 500);
	};

	const handleFundPrimaryAccount = (id: string) => {
		let _Accounts = new Accounts();
		_Accounts.transferToAccount(id);
	};

	const handleClickWeb = (e: any) => {
		if (!e) return;
		const fullTR = e.fullTR;
		const transactionID = fullTR.querySelector('#transactionID').textContent;

		if ($SettingsInterface.data.transactionID === transactionID) {
			coreSettings.clearTransactionID();
		} else {
			coreSettings.getTransactionFeeDetails(e);
		}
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
					{#if $permissions.settingsData.customer.allowGasReplenish}
						<div class="z2 relative flex w-full! flex-col items-start" style="z-index: 2;">
							<div class="flex flex-col items-start gap-1">
								<span class="h5 t-6 t-5 lh-1 mb-0">
									<span>{FormatString.Currency(number($escrow))}</span>
								</span>
								<span class="fs75 t-5 lh-1 flex flex-row items-center gap-2">Fee Wallet Balance </span>
							</div>
						</div>

						<div class="z2 relative flex w-full! flex-col gap-2">
							<div class="relative flex flex-row items-end gap-6">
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
							</div>
						</div>
					{:else}
						<div class="z2 relative flex w-full! flex-row items-center justify-between gap-2" style="z-index: 2;">
							<div class="flex flex-col items-start gap-1">
								<span class="h5 t-6 t-5 lh-1 mb-0">
									<span>{FormatString.Currency(number($escrow))}</span>
								</span>
								<span class="fs75 t-5 lh-1 flex flex-row items-center gap-2">Fee Wallet Balance </span>
							</div>
							<Button text="Fund Fees Wallet" icon="outline/wallet" iconSize={12} className="fs80 t-6 px-3 shrink-0" kind="blur" size="sm" onClick={() => coreSettings.openModal('fundManual')} />
						</div>
					{/if}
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
									<span>{FormatString.Currency(number($accountInformation.replenishGasWalletBalanceFiat))}</span>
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

	<div class="mb-3 flex w-full! flex-row items-center justify-between gap-2">
		<h6 class="mb-0">Transaction History</h6>
		<Button text="Download" iconSize={12} size="sm" kind="default" className="fs80 t-6 px-3" onClick={() => coreSettings.openModal('download')} />
	</div>

	{#if $SettingsInterface.states.loadingTransactions}
		<GridLoader columns={7} rows={8} cellHeight="40px" />
	{:else if $device.desktop}
		<div class="b-r ss overflow-hidden bg-white">
			<table class="w-full!">
				<thead class="bg-frame">
					<tr>
						<th class="t-6 fs85 p-3 text-left" style="width: 30px;"></th>
						<th class="t-6 fs85 p-3 text-left">Fee Date</th>
						<th class="t-6 fs85 p-3 text-left">Transaction ID</th>
						<th class="t-6 fs85 p-3 text-left">Type</th>
						<th class="t-6 fs85 p-3 text-left">Recipient</th>
						<th class="t-6 fs85 p-3 text-right">Transaction Amount</th>
						<th class="t-6 fs85 p-3 text-right">Fee</th>
					</tr>
				</thead>
				{#if $SettingsInterface.data.transactions && $SettingsInterface.data.transactions.length > 0}
					<tbody>
						{#each $SettingsInterface.data.transactions as item, i}
							<tr class="bb-1 b-light c-p h-default-hover" on:click={(e) => handleClickWeb({ fullTR: e.currentTarget })}>
								<td class="p-3 text-center">
									<SvgIcon icon={$SettingsInterface.data.transactionID == item.transactionID ? 'arrow-up' : 'arrow-down'} size={9} className="t-4" />
								</td>
								<td class="t-5 fs85 p-3">{FormatString.Date(item.createDate)}</td>
								<td class="t-5 fs85 p-3" id="transactionID">{item.transactionID}</td>
								<td class="t-5 fs85 p-3">{item.type}</td>
								<td class="t-5 fs85 p-3">
									{#if item.description}
										To <span class="bg-default b-r t-6 fs80 px-2 py-1">{item.description}</span>
									{:else}
										{item.name}
									{/if}
								</td>
								<td class="t-5 fs85 p-3 text-right">{item.transAmount ? FormatString.Currency(item.transAmount) : '--'}</td>
								<td class="t-6 fs85 p-3 text-right">{formatFee(item.amount)}</td>
							</tr>
							{#if $SettingsInterface.data.transactionID == item.transactionID && $SettingsInterface.data.singleTransaction}
								<tr class="bg-light">
									<td colspan="7" class="p-4">
										<div class="t-6 mb-2 font-semibold">Transaction Details</div>
										<div class="b-r overflow-hidden bg-white">
											<table class="w-full!">
												<thead class="bg-frame">
													<tr>
														<th class="t-6 fs80 p-2 text-left">Type</th>
														<th class="t-6 fs80 p-2 text-left">Cost</th>
														<th class="t-6 fs80 p-2 text-left">From</th>
														<th class="t-6 fs80 p-2 text-left">To</th>
													</tr>
												</thead>
												<tbody>
													{#each $SettingsInterface.data.singleTransaction.transactions as singleItem}
														<tr class="bb-1 b-light">
															<td class="t-5 fs80 p-2">{singleItem.Type}</td>
															<td class="t-5 fs80 p-2">{singleItem.Cost}</td>
															<td class="t-5 fs80 p-2">{singleItem.From || '--'}</td>
															<td class="t-5 fs80 p-2">{singleItem.To || '--'}</td>
														</tr>
													{/each}
												</tbody>
											</table>
										</div>
									</td>
								</tr>
							{/if}
						{/each}
					</tbody>
				{:else}
					<tbody>
						<tr>
							<td colspan="7" class="t-5 p-4 text-center">No transactions found</td>
						</tr>
					</tbody>
				{/if}
			</table>
		</div>
	{:else}
		<div class="flex flex-col gap-2">
			{#if $SettingsInterface.states.loadingTransactions}
				{#each Array.from({ length: 5 }) as _, index}
					<div class="b-r ss bg-white p-3">
						<ContentLoader width="100%" height="80">
							<rect x="0" y="10" rx="3" ry="3" width="30%" height="10" />
							<rect x="0" y="30" rx="3" ry="3" width="40%" height="12" />
							<rect x="70%" y="10" rx="3" ry="3" width="28%" height="12" />
							<rect x="0" y="60" rx="3" ry="3" width="100%" height="8" />
						</ContentLoader>
					</div>
				{/each}
			{:else if $SettingsInterface.data.transactions && $SettingsInterface.data.transactions.length > 0}
				{#each $SettingsInterface.data.transactions as item, i}
					<div
						class="b-r ss c-p bg-white p-3"
						role="button"
						tabindex="0"
						on:click={(e) => handleClickWeb({ fullTR: { querySelector: () => ({ textContent: item.transactionID }) } })}
						on:keydown={(e) => {
							if (e.key === 'Enter') handleClickWeb({ fullTR: { querySelector: () => ({ textContent: item.transactionID }) } });
						}}
					>
						<div class="mb-2 flex items-start justify-between gap-2">
							<div class="flex flex-1 flex-col gap-1">
								<span class="fs80 t-5">{FormatString.Date(item.createDate)}</span>
								<span class="fs90 t-6 font-semibold">{item.type}</span>
							</div>
							<div class="flex shrink-0 items-center gap-2">
								<span class="fs90 t-6 font-semibold">{formatFee(item.amount)}</span>
								<SvgIcon icon={$SettingsInterface.data.transactionID == item.transactionID ? 'arrow-up' : 'arrow-down'} size={14} className="t-4" />
							</div>
						</div>
						<div class="mb-1 flex items-start justify-between gap-2">
							<span class="fs80 t-5">ID:</span>
							<span class="fs80 t-5 text-right" id="transactionID">{item.transactionID}</span>
						</div>
						{#if item.description || item.name}
							<div class="mb-1 flex items-start justify-between gap-2">
								<span class="fs80 t-5">Recipient:</span>
								<span class="fs80 t-5 text-right">
									{#if item.description}
										To <span class="bg-default b-r t-6 px-1 py-0.5">{item.description}</span>
									{:else}
										{item.name}
									{/if}
								</span>
							</div>
						{/if}
						{#if item.transAmount}
							<div class="flex items-start justify-between gap-2">
								<span class="fs80 t-5">Amount:</span>
								<span class="fs80 t-5 text-right">{FormatString.Currency(item.transAmount)}</span>
							</div>
						{/if}
						{#if $SettingsInterface.data.transactionID == item.transactionID && $SettingsInterface.data.singleTransaction}
							<div class="bt-1 b-light mt-3 pt-3">
								<div class="t-6 fs85 mb-2 font-semibold">Transaction Details</div>
								<div class="flex flex-col gap-2">
									{#each $SettingsInterface.data.singleTransaction.transactions as singleItem}
										<div class="bg-frame b-r p-2">
											<div class="mb-1 flex justify-between">
												<span class="fs75 t-5">Type:</span>
												<span class="fs75 t-6">{singleItem.Type}</span>
											</div>
											<div class="mb-1 flex justify-between">
												<span class="fs75 t-5">Cost:</span>
												<span class="fs75 t-6">{singleItem.Cost}</span>
											</div>
											{#if singleItem.From}
												<div class="mb-1 flex justify-between">
													<span class="fs75 t-5">From:</span>
													<span class="fs75 t-6">{singleItem.From}</span>
												</div>
											{/if}
											{#if singleItem.To}
												<div class="flex justify-between">
													<span class="fs75 t-5">To:</span>
													<span class="fs75 t-6">{singleItem.To}</span>
												</div>
											{/if}
										</div>
									{/each}
								</div>
							</div>
						{/if}
					</div>
				{/each}
			{:else}
				<div class="b-r t-5 ss bg-white p-4 text-center">No transactions found</div>
			{/if}
		</div>
	{/if}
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
		actionText="Fund Fees Wallet"
	>
		{#if $accountInformation.incomingGasWallet}
			<div class="bg-default b-r relative mb-4 p-4">
				<div class="mb-3 flex items-center gap-2">
					<div class="bg-primary-soft b-r flex shrink-0 items-center justify-center p-2">
						<SvgIcon icon="outline/wallet" size={18} className="text-primary" />
					</div>
					<div class="flex flex-col">
						<span class="t-6 font-semibold">Direct Deposit</span>
					</div>
				</div>

				<div class="bg-frame b-r mb-3 p-3">
					<span class="fs80 t-5 db mb-2">Deposit Address</span>
					<div class="flex min-w-0 items-center gap-1.5">
						<SvgIcon coinCode="USDC" size={18} className="text-primary shrink-0" showCoinCode={false} />
						<div class="min-w-0 flex-1">
							<WalletAddress address={$accountInformation.incomingGasWallet} coinCode="USDC" network="ETH" className="fs100 t-6" iconSize={14} />
						</div>
					</div>
				</div>

				<div class="bg-warning-soft b-r flex items-start gap-2 p-2">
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
				accounts={fromAccounts.filter((i) => i.coins?.[0]?.coinCode === 'USDC' && i.coins?.[0]?.network === 'ETH' && i.balanceFiat > 0)}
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
						Current balance: <span class="font-bold">{FormatString.Currency(number($escrow))}</span>
					</p>
					<p>
						After replenishment: <span class="font-bold">{FormatString.Currency(number($escrow) + number(amount))}</span>
					</p>
				</span>
			{/if}
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name == 'fundGas'}
	<ModalHandler
		title="Fund Gas Wallet"
		kind="crystal"
		keepOpen
		validate
		on:submit={() => coreSettings.saveReplenishGasAmount(gasAmount, gasFromAccountID, gasFromAccountBalanceFiat, $accountInformation.replenishGasWallet)}
		bind:open={$SettingsInterface.modal.open}
		on:close={() => {
			gasCustomAmount = null;
			gasAmount = 0;
		}}
		actionText="Fund Gas Wallet"
	>
		<div class="bg-default b-r relative mb-4 p-4">
			<div class="mb-3 flex items-center gap-2">
				<div class="bg-primary-soft b-r flex shrink-0 items-center justify-center p-2">
					<SvgIcon icon="outline/wallet" size={18} className="text-primary" />
				</div>
				<div class="flex flex-col">
					<span class="t-6 font-semibold">Direct Deposit</span>
					<span class="fs75 t-4">Send ETH to your gas wallet</span>
				</div>
			</div>

			<div class="bg-frame b-r mb-3 p-3">
				<span class="fs80 t-5 db mb-2">Deposit Address</span>
				<div class="flex min-w-0 items-center gap-1.5">
					<SvgIcon coinCode="ETH" size={18} className="text-primary shrink-0" showCoinCode={false} />
					<div class="min-w-0 flex-1">
						<WalletAddress address={$accountInformation.replenishGasWallet} coinCode="ETH" network="ETH" className="fs100 t-6" iconSize={14} />
					</div>
				</div>
			</div>

			<div class="bg-warning-soft b-r flex items-start gap-2 p-2">
				<SvgIcon icon="warning-black" size={14} className="text-warning mt-0.5 shrink-0" />
				<span class="fs75 t-5 lh-sm">
					Only send <span class="t-6 font-semibold">ETH</span> on the <span class="t-6 font-semibold">Ethereum</span> network. Sending other assets may result in permanent loss.
				</span>
			</div>
		</div>
		<span class="horizontal-separator mb-4"><span>OR</span></span>
		<div class="col-12" id="replenishGasModal">
			<span class="db t-6 mb-2">Source Wallet:</span>
			<Dropdown
				size="lg"
				search
				required
				className="mb-3"
				placeholder="Select Source"
				itemsConstructor="value2:balanceFiat"
				accounts={fromAccounts.filter((i) => i.coins?.[0]?.coinCode === 'ETH' && i.coins?.[0]?.network === 'ETH' && i.balanceFiat > 0)}
				bind:selectedValue={gasFromAccountID}
				bind:selectedValue2={gasFromAccountBalanceFiat}
			/>

			<span class="db t-6 mb-2">Amount:</span>

			<div class="mb-3 flex flex-col justify-center gap-2 md:flex-row">
				<Ticket
					disabled={gasCustomAmount ? true : false}
					disabledUnselect
					title="$25"
					className="flex-1 text-center"
					value="25"
					selectable
					group="gas1"
					on:select={() => selectGasAmount(25)}
					on:unselect={() => (gasAmount = 0)}
				/>
				<Ticket
					disabled={gasCustomAmount ? true : false}
					disabledUnselect
					title="$50"
					className="flex-1 text-center"
					value="50"
					selectable
					group="gas1"
					on:select={() => selectGasAmount(50)}
					on:unselect={() => (gasAmount = 0)}
				/>
				<Ticket
					disabled={gasCustomAmount ? true : false}
					disabledUnselect
					title="$100"
					className="flex-1 text-center"
					value="100"
					selectable
					group="gas1"
					on:select={() => selectGasAmount(100)}
					on:unselect={() => (gasAmount = 0)}
				/>
				<Ticket
					disabled={gasCustomAmount ? true : false}
					disabledUnselect
					title="$500"
					className="flex-1 text-center"
					value="500"
					selectable
					group="gas1"
					on:select={() => selectGasAmount(500)}
					on:unselect={() => (gasAmount = 0)}
				/>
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
					bind:valueUnmasked={gasCustomAmount}
					onInput={() => selectGasAmount(null)}
				/>
			</div>
			<p>Above amount will be deducted from your ETH wallet right away. It will appear in your gas wallet within few minutes.</p>
			<p>Gas wallet is used to pay for network fees and doesn't expire.</p>
			{#if gasAmount}
				<span class="flex justify-between">
					<p>
						Current balance: <span class="font-bold">{FormatString.Currency(number($accountInformation.replenishGasWalletBalanceFiat))}</span>
					</p>
					<p>
						After funding: <span class="font-bold">{FormatString.Currency(number($accountInformation.replenishGasWalletBalanceFiat) + number(gasAmount))}</span>
					</p>
				</span>
			{/if}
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
