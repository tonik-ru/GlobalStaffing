<script lang="ts">
	import { eDestinationTypes } from '$lib/services/misc/types';
	import { onMount } from 'svelte';
	import { Dates } from '$services/utilities/dates';
	import { ToggleButton, Input, Dropdown, Label, ToggleSwitch, Note, SectionReveal } from '$lib/services/elements';
	import { publicTokensConsolidated } from '$lib/services/utilities/stores';
	import { PaymentsInterface, NewProfile, Payments, eDestinationsWizard, PaymentsUIMicro } from '../services';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Toggle from '$components/elements/Toggle.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$components/elements/Button.svelte';

	let payments = new Payments();
	let walletAddrPattern: any;
	let nameInputUserTyped = false;

	const getNetworksPattern = async (getNetworks = true) => {
		walletAddrPattern = null;
		if ($NewProfile.toCoinCode && getNetworks) {
			$NewProfile.preferredNetwork = '';
			await payments.availableNetworks($NewProfile.toCoinCode);
		}
		if ($PaymentsInterface.uiData.availableNetworks?.length && $NewProfile.preferredNetwork) {
			$PaymentsInterface.uiData.availableNetworks.forEach((element: any) => {
				if (element.network === $NewProfile.preferredNetwork) walletAddrPattern = element.regex;
			});
		}
	};

	const getAvailableExchangeProviders = async () => {
		if ($NewProfile.toCoinCode && $NewProfile.preferredNetwork) {
			console.log($PaymentsInterface.transaction.fromCoin.coinCode);
			await payments.availableExchangeProviders();
			// if (!nameInputUserTyped && !$PaymentsInterface.ui.editProfile) {
			// 	$NewProfile.name = await payments.defaultDestinationName($NewProfile);
			// }
		}
	};

	let isMounted = false;
	onMount(async () => {
		// await payments.getDestinationWalletOrigins();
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
			if ($PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient && lastPassedValue !== $NewProfile.toAddress) {
				await payments.recipientDestinationGenericInit();
				lastPassedValue = structuredClone($NewProfile.toAddress);
			}
			handleWalletAddressInputLoading = false;
		}, 300);
	};
	const handleWalletNameInput = () => {
		if ($PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient) {
			payments.payInit();
		}
	};
	const clearWalletInfo = () => {
		if ($PaymentsInterface.ui.settings.destinations.mode !== eDestinationsWizard.Edit) {
			$NewProfile.toAddress = '';
			$PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile = undefined;
			$PaymentsInterface.transaction.fromAmount = null;
			payments.payInit();
		}
	};
</script>

{#if isMounted}
	<Dropdown
		label="Coin *"
		coins
		disabled={$PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit}
		required
		search
		preselectItem={0}
		items={$publicTokensConsolidated}
		allowInitialRun
		itemsConstructor="text:coinCode,value:coinCode,value2:network"
		bind:selectedValue={$NewProfile.toCoinCode}
		on:select={() => {
			clearWalletInfo();
			getNetworksPattern();
			getAvailableExchangeProviders();
		}}
	/>
	{#if $NewProfile.toCoinCode}
		{#if $PaymentsInterface.uiData._availableNetworksLoading}
			<ContentLoader width="40%" height="14" />
			<ContentLoader width="100%" height="40" />
		{:else if $PaymentsInterface.uiData.availableNetworks.length}
			<ToggleButton
				required
				disabled={$PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				label="Preferred Network *"
				items={$PaymentsInterface.uiData.availableNetworks}
				itemsConstructor="text:title,value:network"
				preselectItem
				maxShowItems={1}
				itemSelectedKey="isDefault"
				moreItemsText="Show more networks"
				lessItemsText="Show less networks"
				moreItemsTop
				ticket
				on:select={() => {
					clearWalletInfo();
					getNetworksPattern(false);
					getAvailableExchangeProviders();
				}}
				bind:selectedValue={$NewProfile.preferredNetwork}
			/>
		{/if}
	{/if}

	<div class="d-flex flex-column gap-2 jc-s ai-s">
		<div class="d-flex flex-row gap-1 jc-between ai-c w100">
			<Label text="Wallet Address{!$NewProfile._dynamicWallet ? ' *' : ''}" className="m0 p0" />
			{#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
				<ToggleSwitch
					disabled={$PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit || $NewProfile.toCoinCode === 'XRP'}
					label="Dynamic Wallet"
					size="sm"
					tip="Enter wallet address at the time of each transfer."
					bind:checked={$NewProfile._dynamicWallet}
				/>
			{/if}
		</div>

		<div class="flex-1 w100">
			<Input
				pattern={walletAddrPattern}
				required={!$NewProfile._dynamicWallet}
				clearValueOnDisable={$PaymentsInterface.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
				disabled={$NewProfile._dynamicWallet || $PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit}
				bind:value={$NewProfile.toAddress}
				on:enterKey={handleWalletAddressInput}
				onBlur={handleWalletAddressInput}
				loading={handleWalletAddressInputLoading}
			/>
		</div>

		{#if $PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile}
			<div class="flex-1 w100 uedesbg p-3 b-r d-flex flex-row gap-2 jc-between ai-c">
				<div class="flex-1 w100 d-flex flex-column gap-1 jc-c ai-s break-all">
					<span class="fs90 t-5 d-flex flex-row gap-1 jc-c ai-c"><SvgIcon icon="outline/users" size={14} /> Destination with this address found. Would you like to use this instead?</span>
					<span class="fs90 t-4 d-flex flex-row gap-1 jc-c ai-c">
						{$PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.name}
						{#if $PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.name !== $PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.toAddress}
							{$PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.toAddress}
						{/if}
					</span>
					{#if !$PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.lastTransaction?.startsWith('000')}
						<span class="fs80 t-4 d-flex flex-row gap-1 jc-c ai-c">Last Used: {Dates.TimeAgo($PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile.lastTransaction)}</span>
					{/if}
				</div>
				<div class="d-flex flex-row gap-1 jc-c ai-c">
					<Button text="Use" kind="primary wire" size="md" onClick={() => payments.recipientDestinationGenericSwitchToExisting($PaymentsInterface.ui.settings.paymentWizard.offerExistingProfile)} />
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
			<Input disabled={$NewProfile._dynamicWallet || $PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit} bind:value={$NewProfile.destinationTransactionNote} />
			<Note
				title="Destination Tag Note"
				text="Exchanges need a destination tag for transaction identification. If transferring to a ledger, it's not needed. Otherwise, it's required."
				kind="warning"
			/>
		</div>
	{/if}

	{#if $PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
		<Input
			label="Destination Name *"
			disabled={!$PaymentsUIMicro.quickPay.allowEnterDestinationName || !$NewProfile.toAddress}
			required
			bind:value={$NewProfile.name}
			onKeyUp={!nameInputUserTyped ? () => (nameInputUserTyped = true) : null}
			onInput={handleWalletNameInput}
		/>
	{:else}
		<Input label="Destination Name *" required bind:value={$NewProfile.name} onKeyUp={!nameInputUserTyped ? () => (nameInputUserTyped = true) : null} onInput={handleWalletNameInput} />
	{/if}

	{#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
		<Dropdown
			required
			label="Preferred Exchange Provider"
			tip="Choose your preferred exchange to use with this destination. Note, if sending and receiving coins are the same, your preferred exchange will be ignored and no exchange will be used."
			placeholder={$PaymentsInterface.uiData.exchange.exchangeTypes.length ? 'Select Exchange Provider' : 'No Exchange Providers Available'}
			placeholderRemoveIfSingleItem
			disabled={!$PaymentsInterface.uiData.exchange.exchangeTypes.length ||
				($PaymentsInterface.transaction.fromCoin.coinCode === $PaymentsInterface.transaction.toCoin.coinCode &&
					$PaymentsInterface.transaction.fromCoin.network === $PaymentsInterface.transaction.toCoin.network)}
			items={$PaymentsInterface.uiData.exchange.exchangeTypes}
			itemsConstructor="text:Value,value:ID"
			bind:selectedValue={$NewProfile.preferredExchangeProviderType}
		/>
	{/if}

	{#if $NewProfile.preferredExchangeProviderType == 3}
		<Dropdown
			label="Preferred User Exchange Apps"
			placeholder="Select User Exchange App"
			required
			items={$PaymentsInterface.uiData.exchange.exchangeProviders}
			disabled={!$PaymentsInterface.uiData.exchange.exchangeProviders.length}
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

	{#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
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
							items={$PaymentsInterface.uiData.destinationWalletOrigins}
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
	.uedesbg {
		background: linear-gradient(173deg, var(--bg-primary) -150%, var(--bg-frame) 90%);
		box-shadow: 0 0 5px 0 rgba(0, 0, 0, 0.1);
	}
</style>
