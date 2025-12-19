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
	import WalletSafeCheck from './WalletSafeCheck.svelte';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';

	export let mode: 'addressbook' | 'quickpay' = 'addressbook';

	const PaymentsService = new Payments();
	let walletAddrPattern: any;
	let nameInputUserTyped = false;
	let patternMatches = false;

	const getNetworksPattern = async (getNetworks = true) => {
		walletAddrPattern = null;
		if ($NewProfile.toCoinCode && getNetworks) {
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
			await PaymentsService.availableExchangeProviders({ newProfile: true });
		}
	};

	let isMounted = false;
	onMount(async () => {
		isMounted = true;
		getNetworksPattern();
		getAvailableExchangeProviders();
		if ($PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit) {
			PaymentsService.recipientDestinationSafeCheck();
		}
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
				await PaymentsService.recipientDestinationCheckExisting();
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
		await PaymentsService.recipientDestinationCheckExisting();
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

	$: allowWalletSafeCheck =
		$NewProfile.toAddress &&
		($NewProfile._toAddressRegexMatch || $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit) &&
		$walletDetailsListStore?.list?.[$NewProfile.toAddress] &&
		$walletDetailsListStore?.list?.[$NewProfile.toAddress].isSuccess &&
		!handleWalletAddressInputLoading &&
		!$walletDetailsListStore?.loading;
</script>

{#if isMounted}
	{#if $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
		<Input label="Coin *" disabled bind:value={$NewProfile.toCoinCode} />
	{:else}
		<Dropdown
			label="Coin *"
			coins
			required
			search
			preselectItem={0}
			items={$publicTokensConsolidated}
			placeholder="Select Coin"
			itemsConstructor="text:coinCode,value:coinCode,value2:network"
			bind:selectedValue={$NewProfile.toCoinCode}
			on:select={() => handleSelectCoin(true)}
		/>
	{/if}
	{#if $NewProfile.toCoinCode}
		{#if $PaymentsStore.uiData._availableNetworksLoading}
			<ContentLoader width="40%" height="14" />
			<ContentLoader width="100%" height="40" />
		{:else if $PaymentsStore.uiData.availableNetworks.length}
			{#if $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				<Input label="Preferred Network *" disabled bind:value={$NewProfile.preferredNetwork} />
			{:else}
				<Dropdown
					required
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
	{/if}

	<div class="flex flex-col items-start justify-start gap-2">
		<div class="w-full! flex flex-row items-center justify-between gap-1">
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

		<div class="w-full! relative flex-1">
			<Input
				pattern={walletAddrPattern}
				componentClass="fs95 mfs85 {allowWalletSafeCheck ? ($device.desktop ? 'pe-[4.5rem]' : 'pe-4') : ''} "
				required={!$NewProfile._dynamicWallet}
				clearValueOnDisable={$PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
				disabled={$NewProfile._dynamicWallet || $PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit || !$NewProfile.toCoinCode || !$NewProfile.preferredNetwork}
				bind:value={$NewProfile.toAddress}
				bind:valueRegexMatch={$NewProfile._toAddressRegexMatch}
				on:enterKey={handleWalletAddressInput}
				onInput={handleWalletAddressInputSafeCheckFast}
				onBlur={handleWalletAddressInput}
				allowClipboard={$PaymentsStore.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				loading={handleWalletAddressInputLoading || $walletDetailsListStore?.loading}
			/>
			{#if allowWalletSafeCheck}
				<WalletSafeCheck />
			{/if}
		</div>

		{#if $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile && $PaymentsStore.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
			<div class="w-full! uedesbg b-r b-r relative flex flex-1 flex-row items-center justify-between gap-2 overflow-hidden p-3">
				<div class="w-full! wb-all flex flex-1 flex-col items-start justify-center gap-1">
					<span class="fs90 t-5 flex flex-row items-start justify-center gap-1">Destination with this address already exists. Use this instead?</span>
					<span class="fs90 t-4 t-6 flex flex-col items-center justify-center gap-0">
						<span class="db w-full!">
							{$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.name}
						</span>
						{#if $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.name !== $PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.toAddress}
							<span class="t-6 db w-full!">({$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.toAddress})</span>
						{/if}
					</span>
					{#if !$PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.lastTransaction?.startsWith('000')}
						<span class="fs80 t-4 flex flex-row items-center justify-center gap-1">Last Used: {Dates.TimeAgo($PaymentsStore.ui.settings.paymentWizard.offerExistingProfile.lastTransaction)}</span>
					{/if}
				</div>
				<div class="flex flex-row items-center justify-center gap-1">
					<Button text="Use" kind="default b-1" size="md" onClick={() => PaymentsService.recipientDestinationGenericSwitchToExisting($PaymentsStore.ui.settings.paymentWizard.offerExistingProfile)} />
				</div>
				<CanvasBlobBackground width="600" height="200" className="absolute top-0 left-0 w-full! !h-full" opacity={0.35} />
			</div>
		{/if}
	</div>

	{#if $NewProfile.toCoinCode === 'XRP'}
		<div>
			<span class="flex flex-row items-center justify-between gap-1">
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
				($PaymentsStore.transaction.fromCoin.coinCode &&
					$PaymentsStore.transaction.fromCoin.coinCode === $PaymentsStore.transaction.toCoin.coinCode &&
					$PaymentsStore.transaction.fromCoin.network === $PaymentsStore.transaction.toCoin.network) ||
				false}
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

<style>
	/* .uedesbg {
		background: linear-gradient(173deg, var(--bg-primary) -150%, var(--bg-frame) 90%);
		box-shadow: 0 0 5px 0 rgba(0, 0, 0, 0.1);
	} */
</style>
