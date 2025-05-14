<script lang="ts">
	import { eDestinationTypes } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { Dates } from '$services/utilities/dates';
	import { device } from '$services/utilities/general';
	import { ToggleButton, Input, Dropdown, Label, ToggleSwitch, Note, SectionReveal } from '$lib/services/elements';
	import { FormatString } from '$services/utilities/format';
	import { publicTokensConsolidated } from '$lib/services/utilities/stores';
	import { PaymentsStore, NewProfile, Payments, eDestinationsWizard, PaymentsUIMicroStore, walletDetailsListStore, walletDetailsListOpen, walletDetailsListClose } from '../services';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Toggle from '$components/elements/Toggle.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$components/elements/Button.svelte';
	import SideModal from '$components/elements/SideModal.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';

	export let mode: 'addressbook' | 'quickpay' = 'addressbook';

	const PaymentsService = new Payments();
	let walletAddrPattern: any;
	let nameInputUserTyped = false;
	let patternMatches = false;

	const getNetworksPattern = async (getNetworks = true) => {
		walletAddrPattern = null;
		if ($NewProfile.toCoinCode && getNetworks) {
			$NewProfile.preferredNetwork = '';
			await PaymentsService.availableNetworks($NewProfile.toCoinCode);
		}
		if ($PaymentsStore.uiData.availableNetworks?.length && $NewProfile.preferredNetwork) {
			$PaymentsStore.uiData.availableNetworks.forEach((element: any) => {
				if (element.network === $NewProfile.preferredNetwork) walletAddrPattern = element.regex;
			});
		}
	};

	const getAvailableExchangeProviders = async () => {
		if ($NewProfile.toCoinCode && $NewProfile.preferredNetwork) {
			console.log($PaymentsStore.transaction.fromCoin.coinCode);
			await PaymentsService.availableExchangeProviders();
		}
	};

	let isMounted = false;
	onMount(async () => {
		isMounted = true;
		getNetworksPattern();
		getAvailableExchangeProviders();
	});

	let hwaTMR: NodeJS.Timeout | undefined = undefined;
	let lastPassedValue: string | undefined = undefined;
	let handleWalletAddressInputLoading = false;
	$: if ($NewProfile.toAddress === '') {
		lastPassedValue = undefined;
	}
	const handleWalletAddressInput = async () => {
		clearTimeout(hwaTMR);
		hwaTMR = setTimeout(async () => {
			handleWalletAddressInputLoading = true;
			if ($PaymentsStore.ui.settings.paymentWizard.ignoreRecipient && lastPassedValue !== $NewProfile.toAddress && $NewProfile.toAddress && $NewProfile._toAddressRegexMatch) {
				await PaymentsService.recipientDestinationGenericInit();
				lastPassedValue = structuredClone($NewProfile.toAddress);
			} else if (mode === 'addressbook' && lastPassedValue !== $NewProfile.toAddress && $NewProfile.toAddress && $NewProfile._toAddressRegexMatch) {
				PaymentsService.recipientDestinationSafeCheck();
				lastPassedValue = structuredClone($NewProfile.toAddress);
			} else if (!$NewProfile.toAddress) {
				await clearWalletInfo(false);
			}
			handleWalletAddressInputLoading = false;
		}, 300);
	};

	const handleWalletAddressInputSafeCheckFast = async () => {
		if ($NewProfile.toAddress && $NewProfile._toAddressRegexMatch) {
			PaymentsService.recipientDestinationSafeCheck();
		}
	};

	const handleWalletNameInput = () => {
		if ($PaymentsStore.ui.settings.paymentWizard.ignoreRecipient) {
			PaymentsService.payInit();
		}
	};
	const clearWalletInfo = async (clearAddress = true) => {
		if ($PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit) {
			if (clearAddress) {
				$NewProfile.toAddress = '';
			}
			$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile = undefined;
			$PaymentsStore.transaction.fromAmount = null;
			await PaymentsService.payInit();
		}
	};

	const checkWalletAddressRegexMatch = () => {
		if ($NewProfile.toAddress && walletAddrPattern) {
			const regex = new RegExp(walletAddrPattern);
			const test = regex.test($NewProfile.toAddress);
			$NewProfile._toAddressRegexMatch = test;
		}
	};

	const handleSelectCoin = async (loadNetworks = true) => {
		await clearWalletInfo();
		await getNetworksPattern(loadNetworks);
		await getAvailableExchangeProviders();

		setTimeout(async () => {
			checkWalletAddressRegexMatch();
			console.log($NewProfile.toAddress, $NewProfile._toAddressRegexMatch);
			if ($NewProfile.toAddress && $NewProfile._toAddressRegexMatch) {
				await handleWalletAddressInput();
			}
		}, 300);
	};
</script>

{#if isMounted}
	<Dropdown
		label="Coin *"
		coins
		disabled={$PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
		required
		search
		preselectItem={0}
		items={$publicTokensConsolidated}
		placeholder="Select Coin"
		itemsConstructor="text:coinCode,value:coinCode,value2:network"
		bind:selectedValue={$NewProfile.toCoinCode}
		on:select={() => handleSelectCoin(true)}
	/>
	{#if $NewProfile.toCoinCode}
		{#if $PaymentsStore.uiData._availableNetworksLoading}
			<ContentLoader width="40%" height="14" />
			<ContentLoader width="100%" height="40" />
		{:else if $PaymentsStore.uiData.availableNetworks.length}
			<Dropdown
				required
				disabled={$PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				label="Preferred Network *"
				items={$PaymentsStore.uiData.availableNetworks}
				placeholder="Select Network"
				itemsConstructor="text:title,value:network"
				itemSelectedKey="isDefault"
				on:select={() => handleSelectCoin(false)}
				bind:selectedValue={$NewProfile.preferredNetwork}
			/>
		{/if}
	{/if}

	<div class="d-flex flex-column gap-2 jc-s ai-s">
		<div class="d-flex flex-row gap-1 jc-between ai-c w100">
			<Label text="Wallet Address{!$NewProfile._dynamicWallet ? ' *' : ''}" className="m0 p0" />
			{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
				<ToggleSwitch
					disabled={$PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit || $NewProfile.toCoinCode === 'XRP'}
					label="Dynamic Wallet"
					size="sm"
					tip="Enter wallet address at the time of each transfer."
					bind:checked={$NewProfile._dynamicWallet}
				/>
			{/if}
		</div>

		<div class="flex-1 w100 p-r">
			<Input
				pattern={walletAddrPattern}
				required={!$NewProfile._dynamicWallet}
				clearValueOnDisable={$PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
				disabled={$NewProfile._dynamicWallet || $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				bind:value={$NewProfile.toAddress}
				bind:valueRegexMatch={$NewProfile._toAddressRegexMatch}
				on:enterKey={handleWalletAddressInput}
				onInput={handleWalletAddressInputSafeCheckFast}
				onBlur={handleWalletAddressInput}
				loading={handleWalletAddressInputLoading || $walletDetailsListStore?.loading}
			/>
			{#if $NewProfile.toAddress && $NewProfile._toAddressRegexMatch && $walletDetailsListStore?.list?.[$NewProfile.toAddress] && $walletDetailsListStore?.list?.[$NewProfile.toAddress].isSuccess && !handleWalletAddressInputLoading && !$walletDetailsListStore?.loading}
				<span
					class="fs90 t-4 d-flex flex-row gap-1 jc-c ai-c p-a c-p h-100 px-2 walletShield b-r"
					data-tippy="See Wallet Address Details"
					class:walletShieldSafe={$walletDetailsListStore?.shieldSafe}
					style="position: absolute; right: 0; top: 0; bottom: 0;"
					on:click={() => walletDetailsListOpen($NewProfile.toAddress)}
					on:keydown={(e) => {
						if (e.key === 'Enter') {
							walletDetailsListOpen($NewProfile.toAddress);
						}
					}}
					role="button"
					tabindex="0"
				>
					{#if $device.desktop}
						<div class="btn {$walletDetailsListStore?.shieldSafe ? 'btn-success' : 'btn-warning'} btn-xxxs fs85 p-a p-1 lh-1" style="right:35px">
							{#if $walletDetailsListStore?.shieldSafe}
								Safe
							{:else if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract}
								Contract
							{:else}
								Unknown
							{/if}
						</div>
					{/if}
					<SvgIcon
						icon={$walletDetailsListStore?.shieldSafe ? 'outline/shield-checkered' : 'warning-black'}
						size={16}
						className="{$walletDetailsListStore?.shieldSafe ? 'text-success' : 'text-warning'} me-1"
					/>
				</span>
			{/if}
		</div>

		{#if $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile}
			<div class="flex-1 w100 uedesbg p-3 b-r d-flex flex-row gap-2 jc-between ai-c">
				<div class="flex-1 w100 d-flex flex-column gap-1 jc-c ai-s break-all">
					<span class="fs90 t-5 d-flex flex-row gap-1 jc-c ai-c"><SvgIcon icon="outline/users" size={14} /> Destination with this address found. Would you like to use this instead?</span>
					<span class="fs90 t-4 d-flex flex-row gap-1 jc-c ai-c">
						{$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.name}
						{#if $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.name !== $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.toAddress}
							{$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.toAddress}
						{/if}
					</span>
					{#if !$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.lastTransaction?.startsWith('000')}
						<span class="fs80 t-4 d-flex flex-row gap-1 jc-c ai-c">Last Used: {Dates.TimeAgo($PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.lastTransaction)}</span>
					{/if}
				</div>
				<div class="d-flex flex-row gap-1 jc-c ai-c">
					<Button text="Use" kind="primary wire" size="md" onClick={() => PaymentsService.recipientDestinationGenericSwitchToExisting($PaymentsStore.ui.settings.paymentWizard.offerExistingProfile)} />
				</div>
			</div>
		{/if}
	</div>

	{#if $NewProfile.toCoinCode === 'XRP'}
		<div>
			<span class="d-flex flex-row gap-1 jc-between ai-c">
				<Label
					text="Destination Tag"
					tip="Exchanges require a destination tag to accurately identify your transaction. However, if you're transferring to a ledger, this tag isn't necessary. In all other cases, it's essential to include it."
				/>
			</span>
			<Input disabled={$NewProfile._dynamicWallet || $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit} bind:value={$NewProfile.destinationTransactionNote} />
			<Note
				title="Destination Tag Note"
				text="Exchanges need a destination tag for transaction identification. If transferring to a ledger, it's not needed. Otherwise, it's required."
				kind="warning"
			/>
		</div>
	{/if}

	{#if $PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
		<Input label="Destination Name *" required bind:value={$NewProfile.name} onKeyUp={!nameInputUserTyped ? () => (nameInputUserTyped = true) : null} onInput={handleWalletNameInput} />
	{:else}
		<Input label="Destination Name *" required bind:value={$NewProfile.name} onKeyUp={!nameInputUserTyped ? () => (nameInputUserTyped = true) : null} onInput={handleWalletNameInput} />
	{/if}

	{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
		<Dropdown
			required
			label="Preferred Exchange Provider"
			tip="Choose your preferred exchange to use with this destination. Note, if sending and receiving coins are the same, your preferred exchange will be ignored and no exchange will be used."
			placeholder={$PaymentsStore.uiData.exchange.exchangeTypes.length ? 'Select Exchange Provider' : 'No Exchange Providers Available'}
			placeholderRemoveIfSingleItem
			disabled={!$PaymentsStore.uiData.exchange.exchangeTypes.length ||
				($PaymentsStore.transaction.fromCoin.coinCode === $PaymentsStore.transaction.toCoin.coinCode && $PaymentsStore.transaction.fromCoin.network === $PaymentsStore.transaction.toCoin.network)}
			items={$PaymentsStore.uiData.exchange.exchangeTypes}
			itemsConstructor="text:Value,value:ID"
			bind:selectedValue={$NewProfile.preferredExchangeProviderType}
		/>
	{/if}

	{#if $NewProfile.preferredExchangeProviderType == 3}
		<Dropdown
			label="Preferred User Exchange Apps"
			placeholder="Select User Exchange App"
			required
			items={$PaymentsStore.uiData.exchange.exchangeProviders}
			disabled={!$PaymentsStore.uiData.exchange.exchangeProviders.length}
			itemsConstructor="text:Value,value:ID"
			bind:selectedValue={$NewProfile.preferredExchangeProviderAppID}
		/>
	{/if}
	<Dropdown
		label="Classification"
		tip="Withdrawal: Movement of funds, not recorded in P&L.\nExpense: Recorded in P&L as a cost."
		items={[
			{ text: 'Expense', value: 1 },
			{ text: 'Withdrawal', value: 5 }
		]}
		bind:selectedValue={$NewProfile.type}
	/>

	{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
		<SectionReveal text="Advanced Options" size="lg" className="mt-3">
			<div class="row g-3">
				<div class="col-12">
					<Input label="Description" tip="Optional description information for your own bookkeeping, which will be visible on transaction detail." bind:value={$NewProfile.description} />
				</div>
				{#if $NewProfile.type === eDestinationTypes.Wallet || $NewProfile.type === eDestinationTypes.Withdraw}
					<div class="col-12">
						<Label text="Destination Address Origin (optional)" className="" />

						<Dropdown
							placeholder="Address Origin"
							items={$PaymentsStore.uiData.destinationWalletOrigins}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={$NewProfile.destinationWalletOriginID}
						/>
					</div>
				{/if}
			</div>
		</SectionReveal>
	{/if}
{/if}

{#if $walletDetailsListStore?.open}
	<SideModal bind:open={$walletDetailsListStore.open} title="Wallet Details" on:close={walletDetailsListClose} action={false}>
		<div class="d-flex flex-column gap-2 jc-s ai-s">
			<div class="d-flex flex-column gap-1 jc-s ai-s w100">
				{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]}
					<span class="fs110 t-6 mb-3">
						<WalletAddress shortenMobile address={$NewProfile.toAddress} coinCode={$NewProfile.toCoinCode} network={$NewProfile.preferredNetwork} />
					</span>

					<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
						<table class="w100 confirmTable fs90">
							<tr>
								<td class="text-neutral">Associated Account</td>
								<td class="t-6">
									{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.knownAccountName}
										{$walletDetailsListStore.list[$NewProfile.toAddress].knownAccountName}
									{:else}
										N/A
									{/if}
								</td>
							</tr>
							<tr>
								<td class="text-neutral">First Transaction Date</td>
								<td class="t-6"
									>{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.firstTxDate?.startsWith('000')
										? 'N/A'
										: FormatString.Date($walletDetailsListStore?.list?.[$NewProfile.toAddress]?.firstTxDate)}</td
								>
							</tr>
							<tr>
								<td class="text-neutral">Incoming Transactions</td>
								<td class="t-6">{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.incomingTransactionCount}</td>
							</tr>
							<tr>
								<td class="text-neutral">Outgoing Transactions</td>
								<td class="t-6">{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.outcomingTransactionCount}</td>
							</tr>

							<tr>
								<td class="text-neutral">Is Contract</td>
								<td class="t-6" class:text-danger={$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract}
									>{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract ? 'Yes' : 'No'}</td
								>
							</tr>

							<tr>
								<td class="text-neutral">Blockchain</td>
								<td class="t-6">
									<a href={$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.explorerURL} target="_blank">Explorer Link</a>
								</td>
							</tr>
						</table>
					</div>

					{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins.filter((coin) => coin.Balance > 0)?.length}
						<span class="fs90 t-6 text-neutral mt-3">Balances</span>

						<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
							<table class="w100 confirmTable fs90 tlf">
								<tr>
									<th class="w30">Coin</th>
									<!-- <th>Network</th> -->
									<th>Balance</th>
								</tr>
								{#each $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins.filter((coin) => coin.Balance > 0).sort((a, b) => b.Balance - a.Balance) as coin}
									<tr>
										<td class="">{coin.Coin.CoinCode}</td>
										<!-- <td class="">{coin.Coin.Network}</td> -->
										<td class="">{coin.Balance}</td>
									</tr>
								{/each}
							</table>
						</div>
					{:else}
						<span class="fs90 t-6 text-neutral mt-3">No coins found in this wallet</span>
					{/if}
				{:else}
					<span>Failed to load wallet details</span>
				{/if}
			</div>
		</div>
	</SideModal>
{/if}

<style>
	.confirmTable tr td,
	.confirmTable tr th {
		padding: 10px 10px;
	}
	.confirmTable tr:not(:last-child) td,
	.confirmTable tr th {
		border-bottom: 1px solid var(--border-color);
	}
	.confirmTable tr td:first-child {
		max-width: 150px;
		width: 150px;
		font-weight: 500;
		font-size: 0.7rem;
	}
	.uedesbg {
		background: linear-gradient(173deg, var(--bg-primary) -150%, var(--bg-frame) 90%);
		box-shadow: 0 0 5px 0 rgba(0, 0, 0, 0.1);
	}

	.walletShield {
		cursor: pointer;
		background: linear-gradient(-90deg, rgba(224, 185, 8, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
	.walletShield.walletShieldSafe {
		background: linear-gradient(-90deg, rgba(11, 179, 5, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
</style>
