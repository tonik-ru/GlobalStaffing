<script lang="ts">
	import { eDestinationTypes } from '$lib/services/misc/types';
	import { ToggleButton, Input, Dropdown, Label, ToggleSwitch, Note, SectionReveal } from '$lib/services/elements';
	import { publicTokensConsolidated } from '$lib/services/utilities/stores';
	import { PaymentsInterface, NewProfile, Payments } from '../services';
	import { onMount } from 'svelte';
	import PaymentWizardLoader from '$lib/components/loaders/components/PaymentWizardLoader.svelte';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	
	let payments = new Payments();
	let walletAddrPattern: any;
	let nameInputUserTyped = false;

	const getNetworksPattern = async (getNetworks = true) => {
		walletAddrPattern = null;
		if ($NewProfile.toCoinCode && getNetworks) {
			await payments.availableNetworks($NewProfile.toCoinCode);
		}
		if ($PaymentsInterface.ui.profileAvailableNetworks.length && $NewProfile.preferredNetwork) {
			$PaymentsInterface.ui.profileAvailableNetworks.forEach((element: any) => {
				if (element.network === $NewProfile.preferredNetwork) walletAddrPattern = element.regex;
			});
		}
	};

	const getAvailableExchangeProviders = async (forceFetch=false) => {
		if (($NewProfile.toCoinCode && $NewProfile.preferredNetwork) || forceFetch) {
			console.log($PaymentsInterface.transactionInput.fromCoin.coinCode);
			await payments.availableExchangeProviders({
				fromCoinCode: $PaymentsInterface.transactionInput.fromCoin.coinCode,
				fromNetwork: $PaymentsInterface.transactionInput.fromCoin.network,
				toCoinCode: $NewProfile.toCoinCode,
				toNetwork: $NewProfile.preferredNetwork,
				profileID: $NewProfile.id ?? undefined
			});
			if (!nameInputUserTyped && !$PaymentsInterface.ui.editProfile) {
				$NewProfile.name = await payments.defaultDestinationName($NewProfile);
			}
		}
	};

	let isMounted = false;
	onMount(async () => {
		await payments.getDestinationWalletOrigins();
		if (!$PaymentsInterface.objects.exchangeTypes.exchangeTypes.length) {
			await getAvailableExchangeProviders(true);
		}
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="col-12">
		<ToggleButton
			coins
			label="Coin *"
			disabled={$PaymentsInterface.ui.editProfile}
			required
			preselectItem={false}
			items={$publicTokensConsolidated}
			forceInitialRun
			forceInitialRunIfDisabled
			itemsConstructor="text:coinCode,value:coinCode,value2:network"
			bind:selectedValue={$NewProfile.toCoinCode}
			on:select={() => {
				// if (!$PaymentsInterface.ui.editProfile) {
				// 	$NewProfile.preferredNetwork = '';
				// }
				getNetworksPattern();
				getAvailableExchangeProviders();
			}}
		/>
	</div>
	{#if $NewProfile.toCoinCode && $PaymentsInterface.ui.profileAvailableNetworks.length}
		<div class="col-12">
			<ToggleButton
				required
				disabled={$PaymentsInterface.ui.editProfile}
				label="Preferred Network *"
				items={$PaymentsInterface.ui.profileAvailableNetworks}
				itemsConstructor="text:title,value:network,sub:network"
				preselectItem
				maxShowItems={1}
				itemSelectedKey="isDefault"
				moreItemsText="Show more networks"
				lessItemsText="Show less networks"
				moreItemsTop
				ticket
				on:select={() => {
					getNetworksPattern(false);
					getAvailableExchangeProviders();
				}}
				bind:selectedValue={$NewProfile.preferredNetwork}
			/>
		</div>
	{/if}
	<div class="col-12">
		<span class="flex flex-row items-center justify-between gap-1">
			<Label text="Wallet Address{!$NewProfile._dynamicWallet ? ' *' : ''}" />
			{#if !$PaymentsInterface.ui.ignoreRecipient}
				<ToggleSwitch
					disabled={$PaymentsInterface.ui.editProfile || $NewProfile.toCoinCode === 'XRP'}
					label="Dynamic Wallet"
					size="sm"
					tip="Enter wallet address at the time of each transfer."
					bind:checked={$NewProfile._dynamicWallet}
				/>
			{/if}
		</span>
		<Input
			pattern={walletAddrPattern}
			required={!$NewProfile._dynamicWallet}
			clearValueOnDisable={!$PaymentsInterface.ui.editProfile}
			disabled={$NewProfile._dynamicWallet || $PaymentsInterface.ui.editProfile}
			bind:value={$NewProfile.toAddress}
			allowClipboard={$PaymentsInterface.ui.editProfile}
		/>
	</div>

	{#if $NewProfile.toCoinCode === 'XRP'}
		<div class="col-12">
			<span class="flex flex-row items-center justify-between gap-1">
				<Label
					text="Destination Tag"
					tip="Exchanges require a destination tag to accurately identify your transaction. However, if you're transferring to a ledger, this tag isn't necessary. In all other cases, it's essential to include it."
				/>
			</span>
			<Input disabled={$NewProfile._dynamicWallet || $PaymentsInterface.ui.editProfile} bind:value={$NewProfile.destinationTransactionNote} />
		</div>
		<div class="col-12">
			<Note
				title="Destination Tag Note"
				text="Exchanges need a destination tag for transaction identification. If transferring to a ledger, it's not needed. Otherwise, it's required."
				kind="warning"
			/>
		</div>
	{/if}

	{#if !$PaymentsInterface.ui.ignoreRecipient}
		<div class="col-12">
			<Input label="Destination Name *" required bind:value={$NewProfile.name} onKeyUp={!nameInputUserTyped ? () => (nameInputUserTyped = true) : null} />
		</div>
		<div class="col-12">
			<Dropdown
				required
				label="Preferred Exchange Provider"
				tip="Choose your preferred exchange to use with this destination. Note, if sending and receiving coins are the same, your preferred exchange will be ignored and no exchange will be used."
				placeholder={$PaymentsInterface.objects.exchangeTypes.exchangeTypes.length ? 'Select Exchange Provider' : 'No Exchange Providers Available'}
				placeholderRemoveIfSingleItem
				disabled={!$PaymentsInterface.objects.exchangeTypes.exchangeTypes.length}
				items={$PaymentsInterface.objects.exchangeTypes.exchangeTypes}
				itemsConstructor="text:Value,value:ID"
				bind:selectedValue={$NewProfile.preferredExchangeProviderType}
			/>
		</div>
	{/if}

	{#if $NewProfile.preferredExchangeProviderType == 3}
		<Dropdown
			label="Preferred User Exchange Apps"
			placeholder="Select User Exchange App"
			required
			items={$PaymentsInterface.objects.exchangeTypes.exchangeProviders}
			disabled={!$PaymentsInterface.objects.exchangeTypes.exchangeProviders.length}
			itemsConstructor="text:Value,value:ID"
			bind:selectedValue={$NewProfile.preferredExchangeProviderAppID}
		/>
	{/if}

	<Dropdown
		label="Classification"
		tip="Withdrawal: Movement of funds, not recorded in P&L. Expense: Recorded in P&L as a cost."
		items={[
			{ text: 'Expense', value: 1 },
			{ text: 'Withdrawal', value: 5 }
		]}
		bind:selectedValue={$NewProfile.type}
	/>

	{#if !$PaymentsInterface.ui.ignoreRecipient}
		<SectionReveal text="Advanced Options" size="lg" className="mt-3" bind:reveal={$PaymentsInterface.ui.newProfileAdvanced}>
			<div class="row g-3">
				<div class="col-12">
					<Input label="Description" tip="Optional description information for your own bookkeeping, which will be visible on transaction detail." bind:value={$NewProfile.description} />
				</div>
				{#if $NewProfile.type === eDestinationTypes.Wallet || $NewProfile.type === eDestinationTypes.Withdraw}
					<div class="col-12">
						<Label text="Destination Address Origin (optional)" className="" />

						<Dropdown
							placeholder="Address Origin"
							items={$PaymentsInterface.objects.destinationWalletOrigins}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={$NewProfile.destinationWalletOriginID}
						/>
					</div>
				{/if}
			</div>
		</SectionReveal>
	{/if}
	{:else}
		<PaymentWizardLoader height="100" />
		<ActivityLoader height="240" />
{/if}

<!-- {#if NewProfile.type == 1}
    <div class="col-12">
        <Label text="Limit" />
        <div class="flex flex-row gap-1">
            <Dropdown
                className={$PaymentsInterface.ui.profileLimitType === 0 ? '' : 'w25 mw35'}
                items={[
                    { text: 'No Limit', value: 0 },
                    { text: 'Weekly', value: 1 },
                    { text: 'Monthly', value: 2 },
                ]}
                bind:selectedValue={$PaymentsInterface.ui.profileLimitType} />

            {#if $PaymentsInterface.ui.profileLimitType == 1}
                <Input bind:value={NewProfile.fiatLimit7Day} format="currency" className="flex-1" autoFocus />
            {:else if $PaymentsInterface.ui.profileLimitType == 2}
                <Input bind:value={NewProfile.fiatLimit30Day} format="currency" className="flex-1" autoFocus />
            {/if}
        </div>
    </div>
{/if}
<div class="col-12">
    <Dropdown
        label="Anonymous"
        items={[
            { text: 'Off', value: 0 },
            { text: 'Exchange', value: 1 },
            { text: 'Monero', value: 2 },
        ]}
        bind:selectedValue={NewProfile.Anonymous} />
</div>

{#if NewProfile.type == 1}
    <div class="col-6">
        <Label text="Split Transfers" />
        <Input bind:value={NewProfile.exchangeSplit} />
    </div>
    <div class="col-6">
        <Label text="Split Delay (seconds)" />
        <Input bind:value={NewProfile.exchangeDelay} />
    </div>
{/if} -->
