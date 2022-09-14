<script lang="ts">
	import { SvgIcon, Link, ToggleButton, Input, Dropdown, SectionReveal, Label, Phone, Button, Ticket, TicketsGroup, RegexMatch, Boundary, Tip, ToggleSwitch } from '../../../services/elements';
	import { publicTokens, accountInformation, publicTokensConsolidated, menus } from '../../../services/utilities/stores';

	export let PaymentsInterface;
	export let NewProfile;
	export let payments;
</script>

<div class="col-12">
	<ToggleButton
		coins
		label="Coin *"
		disabled={PaymentsInterface.ui.editProfile}
		required
		preselectItem={false}
		items={$publicTokensConsolidated}
		forceInitialRun
		itemsConstructor="text:coinCode,value:coinCode,value2:network"
		bind:selectedValue={NewProfile.toCoinCode}
		on:select={() => payments.availableNetworks(NewProfile.toCoinCode)} />
</div>
{#if NewProfile.toCoinCode && PaymentsInterface.ui.profileAvailableNetworks.length}
	<div class="col-12">
		<ToggleButton
			required
			disabled={PaymentsInterface.ui.editProfile}
			label="Preferred Network *"
			items={PaymentsInterface.ui.profileAvailableNetworks}
			itemsConstructor="text:title,value:network,sub:network"
			preselectItem
			maxShowItems={1}
			itemSelectedKey="isDefault"
			moreItemsText="Show more networks"
			lessItemsText="Show less networks"
			moreItemsTop
			ticket
			bind:selectedValue={NewProfile.preferredNetwork} />
	</div>
{/if}
<div class="col-12">
	<span class="d-flex flex-row gap-1 justify-content-between align-items-center">
		<Label text="Wallet Address{!NewProfile._dynamicWallet ? ' *' : ''}" />
		{#if !PaymentsInterface.ui.ignoreRecipient}
			<ToggleSwitch
				disabled={PaymentsInterface.ui.editProfile}
				label="Dynamic Wallet"
				size="sm"
				tip="Enter wallet address at the time of each transfer."
				bind:checked={NewProfile._dynamicWallet} />
		{/if}
	</span>
	<Input
		required={!NewProfile._dynamicWallet}
		clearValueOnDisable={!PaymentsInterface.ui.editProfile}
		disabled={NewProfile._dynamicWallet || PaymentsInterface.ui.editProfile}
		bind:value={NewProfile.toAddress} />
</div>
{#if !PaymentsInterface.ui.ignoreRecipient}
	<div class="col-12">
		<Input label="Name" bind:value={NewProfile.name} />
	</div>
{/if}

<!-- {#if NewProfile.type == 1}
    <div class="col-12">
        <Label text="Limit" />
        <div class="d-flex flex-row gap-1">
            <Dropdown
                className={PaymentsInterface.ui.profileLimitType === 0 ? '' : 'w25 mw35'}
                items={[
                    { text: 'No Limit', value: 0 },
                    { text: 'Weekly', value: 1 },
                    { text: 'Monthly', value: 2 },
                ]}
                bind:selectedValue={PaymentsInterface.ui.profileLimitType} />

            {#if PaymentsInterface.ui.profileLimitType == 1}
                <Input bind:value={NewProfile.fiatLimit7Day} format="currency" className="flex-1" autoFocus />
            {:else if PaymentsInterface.ui.profileLimitType == 2}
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
