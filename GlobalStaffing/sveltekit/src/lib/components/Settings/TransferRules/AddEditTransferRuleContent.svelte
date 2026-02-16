<script lang="ts">
	import { Modal, Label, TicketsGroup, Ticket, SvgIcon, Dropdown, Button, Input, Progress } from '$lib/services/elements';
	import { TransferRulesInterface } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import { device } from '$lib/services/utilities/general';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { eTransferRulesMode } from './services';
	import { onMount } from 'svelte';
	import RecipientsTab from '$lib/components/AddressBook/RecipientsTab.svelte';
	import { AddressBook, ProfileInterface, recipientsGet, profileRemove } from '$lib/components/AddressBook/services';
	import { NewProfile } from '$lib/components/Payments3/services';
	// import EditDestination from '$lib/components/Payments3/Components/EditDestination.svelte';
	import { RecurringModals } from '$lib/components/modals/recurringModals';
	import { eFrequency, eExchangeProviderType } from '$lib/services/misc/types';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import ContentLoader from '$lib/components/loaders/ContentLoader.svelte';

	let isMounted = false;
	let addressBook = new AddressBook();
	let recurringModals = new RecurringModals();
	let confirmProfileRemove = false;

	onMount(async () => {
		await TransferRulesClass.createAppsDictionary(true);
		isMounted = true;
	});

	const switchDestinationTypes = (type) => {
		$TransferRulesInterface.ui.Distributions.forEach((distribution) => {
			distribution._destinationType = type;
		});
	};

	const handleRecipientEditClose = async () => {
		await TransferRulesClass.createAppsDictionary(true);
	};

	const handleProfileEdit = async (item: iProfileViewFull) => {
		const recipientID = item.addressID;
		const profileID = item.id;
		const recipients = await recipientsGet();
		const recipient = recipients?.recipients.find((i) => i.id === recipientID);
		if (!recipient) {
			return;
		}
		addressBook.editProfile(profileID, recipient, false);
	};

	const handleProfileRemove = async (item: iProfileViewFull) => {
		recurringModals.confirmAction({
			title: 'Remove Profile',
			text: 'Are you sure you want to remove this profile?',
			OnSubmitRun: async () => {
				await profileRemove(item);
				await addressBook.loadRecipients();
				await handleRecipientEditClose();
				recurringModals.hellobar_success({ open: true, title: 'Profile Removed', type: 'success' });
			}
		});
	};
</script>

{#if isMounted}
	<div class="row" id="newAutoRules">
		{#if $TransferRulesInterface.ui.addRule}
			<div class="col-12">
				<Label text="Rule Type" />
				<TicketsGroup group="rule" bind:value={$TransferRulesInterface.ui.mode} className="flex flex-col gap-6" on:select={() => TransferRulesClass.handleMode()}>
					{#each $TransferRulesInterface.ui.modes as mode}
						<div class="flex items-center gap-6">
							<Ticket value={mode.value} group="rule" className="flex-1" selectable bind:groupSelectedValue={$TransferRulesInterface.ui.mode}>
								<div class="flex items-center justify-start gap-2">
									<span class="">
										<SvgIcon icon="split" size={14} />
									</span>
									<span class="t-6">
										{mode.text}
									</span>
								</div>
							</Ticket>
							<span class="fs80 flex-12">
								{mode.description}
							</span>
						</div>
					{/each}
				</TicketsGroup>
			</div>
		{/if}
		{#if $TransferRulesInterface.ui.mode}
			{#if $TransferRulesInterface.ui.addRule}
				<div class="col-12 mt-2">
					<div class="bt-1 mt-4 block w-full! pt-4" />
				</div>
			{/if}

			<div class="col-12">
				<Dropdown
					required
					search
					disabled={$TransferRulesInterface.ui.editRule}
					group="rules"
					accounts={$accountsIncludingSub}
					placeholder="Select Source Wallet"
					className="mb-4"
					label="Source *"
					itemsConstructor="text:displayNameShort,value:GroupID,value2:id"
					bind:selectedValue={$TransferRulesInterface.ui.sourceGroupID}
					bind:selectedValue2={$TransferRulesInterface.ui.sourceID}
					on:select={() => TransferRulesClass.fetchAvailableExchangeProvidersForRule()}
				/>
			</div>
			<div class="col-12">
				<Label text={$TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage ? 'Destinations Distribution *' : 'Destination *'} />
				{#if $TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage}
					{#key $TransferRulesInterface.ui._distributionsCount}
						{#each $TransferRulesInterface.ui.Distributions as distribution, i}
							<div class="mb-1 flex gap-1">
								<Dropdown
									className="w20 minw20 maxw20"
									disabled={i > 0}
									hideArrow={!$device.desktop}
									items={[
										{ text: 'Account', value: 1 },
										{ text: 'Profile', value: 2 }
									]}
									bind:selectedValue={distribution._destinationType}
									on:select={() => {
										switchDestinationTypes(distribution._destinationType);
										distribution.appGroupID = undefined;
										distribution.profileID = undefined;
										TransferRulesClass.fetchAvailableExchangeProvidersForRule();
									}}
								/>
								{#if distribution._destinationType === 1}
									<Dropdown
										required
										search
										dropdownMinWidth={600}
										placeholder="Select Destination Wallet"
										accounts={$accountsIncludingSub}
										hideArrow={!$device.desktop}
										className={$TransferRulesInterface.ui.Distributions.length > 1 ? 'w55 minW55 maxW55' : ''}
										itemsConstructor="text:displayNameShort,value:GroupID"
										bind:selectedValue={distribution.appGroupID}
										on:select={() => TransferRulesClass.fetchAvailableExchangeProvidersForRule()}
									/>
								{:else}
									<Dropdown
										required
										search
										placeholder="Select Destination Profile"
										items={$TransferRulesInterface.dictionary.profiles}
										className={$TransferRulesInterface.ui.Distributions.length > 1 ? 'w55 minW55 maxW55' : ''}
										dropdownMinWidth={600}
										hideArrow={!$device.desktop}
										itemsConstructor="text:mergedName,value:id"
										itemAddonSubText="toAddress"
										itemFunction1Icon="pencil-square-o"
										itemFunction1IconSize={14}
										on:itemFunction1Click={(node) => handleProfileEdit(node.detail)}
										itemFunction2Icon="trash-o"
										itemFunction2IconSize={14}
										itemFunction2ClassName="text-danger"
										on:itemFunction2Click={(node) => handleProfileRemove(node.detail)}
										bind:selectedValue={distribution.profileID}
									/>
								{/if}

								{#if $TransferRulesInterface.ui._distributionsCount > 1}
									<Input
										placeholder="Amount"
										className={$device.desktop ? 'w15 minW15 maxW15' : 'w18 minW18 maxW18 '}
										componentClass="t-6"
										format="%"
										max={100}
										disabled={$TransferRulesInterface.ui.Distributions.length === 1}
										bind:valueUnmasked={distribution.percentage}
										onInput={() => TransferRulesClass.checkDistributionPercentages(true)}
									/>
								{/if}
								{#if i > 0}
									<Button kind="default" className="text-danger" icon="trash-o" onClick={() => TransferRulesClass.removeDistribution(i)} style="width:45px" />
								{/if}
								{#if i === 0 && $TransferRulesInterface.ui._distributionsCount > 1}
									<div class="block" style="width:45px;" />
								{/if}
							</div>
						{/each}

						<Button text="Add Another Distribution" kind="default" className="round mt-3" size="xs" icon="add-plus" onClick={() => TransferRulesClass.addDistribution()} />
						{#if $TransferRulesInterface.ui._distributionsCount > 1}
							<div class="b-1 br-100 mt-2 mb-2 p-1">
								<Progress
									animated={false}
									height={5}
									required
									minRequiredAmount={100}
									progress={$TransferRulesInterface.ui._totalPercentage}
									kind={$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100 ? 'danger' : 'success'}
								/>
							</div>
							<div class="fs90 t-6 mb-2 block" class:text-danger={$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100}>
								{$TransferRulesInterface.ui._totalPercentage} of 100% allocated. {$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100
									? 'Total allocated must equal a 100%.'
									: ''}
							</div>
						{/if}
					{/key}
					<div class="col-12 mt-2 mb-0">
						<div class="bt-1 mt-4 block w-full! pt-4" />
					</div>
				{:else}
					<Dropdown
						required
						search
						group="rules"
						placeholder="Select Destination Wallet"
						accounts={$accountsIncludingSub}
						className="flex-1 mb-4"
						itemsConstructor="text:displayNameShort,value:GroupID,value2:id"
						bind:selectedValue={$TransferRulesInterface.ui.destinationGroupID}
						bind:selectedValue2={$TransferRulesInterface.ui.destinationID}
						on:select={() => TransferRulesClass.fetchAvailableExchangeProvidersForRule()}
					/>
				{/if}
			</div>

			{#if $TransferRulesInterface.ui.mode !== eTransferRulesMode.DistributeByPercentage || $TransferRulesInterface.ui.Distributions[0]?._destinationType === 1}
				{#if $TransferRulesInterface.ui.availableExchangeProvidersLoading}
					<div class="col-12 mb-4">
						<ContentLoader height={35} />
					</div>
				{:else if $TransferRulesInterface.ui.availableExchangeTypes?.length}
					<div class="col-12">
						<Dropdown
							required
							label="Exchange Type *"
							className="mb-4"
							items={$TransferRulesInterface.ui.availableExchangeTypes}
							itemsConstructor="text:Value,value:ID"
							bind:selectedValue={$TransferRulesInterface.ui.exchangeProviderType}
							placeholder="Select Exchange Type"
						/>
					</div>
					{#if $TransferRulesInterface.ui.exchangeProviderType === eExchangeProviderType.UserExchange && $TransferRulesInterface.ui.availableExchangeProviders?.length}
						<div class="col-12">
							<Dropdown
								required
								label="Exchange App *"
								className="mb-4"
								items={$TransferRulesInterface.ui.availableExchangeProviders}
								itemsConstructor="text:Value,value:ID"
								bind:selectedValue={$TransferRulesInterface.ui.exchangeProviderAppID}
								placeholder="Select Exchange App"
							/>
						</div>
					{/if}
				{/if}
			{/if}

			{#if $TransferRulesInterface.ui.mode === eTransferRulesMode.MaintainBalance}
				<div class="col-12">
					<Input label="Target Balance *" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.minBalanceFiat} selectAll />
				</div>
				<div class="col-12">
					<Input label="Transfer Amount" className="mb-4" format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
				</div>
			{:else if $TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage}
				{#key $TransferRulesInterface.ui._distributionsCount}
					<div class="col-12 mb-4">
						<Label text="Frequency" />
						<Dropdown
							className=""
							items={[
								{ text: 'Per-Transaction', value: eFrequency.PerTransaction },
								{ text: 'Daily', value: eFrequency.Daily },
								{ text: 'Monthly', value: eFrequency.Monthly },
								{ text: 'Semi-Monthly', value: eFrequency.SemiMonthly },
								{ text: 'End of Month', value: eFrequency.EndOfMonth }
							]}
							bind:selectedValue={$TransferRulesInterface.ui.frequencyID}
						/>
						{#if $TransferRulesInterface.ui.frequencyID === eFrequency.EndOfMonth}
							<span class="fs90 db t-4 mt-2 flex items-center gap-1">
								<SvgIcon icon="info" size={14} />
								The rule triggers at the 12th hour of the last day of the month.</span
							>
						{/if}
					</div>
					<div class="col-12">
						<Label
							text="Trigger Balance {$TransferRulesInterface.ui._distributionsCount === 1 ? '' : ''}"
							subText={$TransferRulesInterface.ui._distributionsCount > 1
								? 'The trigger balance can be set only when there is a single distribution.'
								: 'The trigger balance is a minumum balance reached to trigger the transfer.'}
						/>
						<Input disabled={$TransferRulesInterface.ui._distributionsCount > 1} className="mb-4" format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.maxBalanceFiat} selectAll />
					</div>
					<div class="col-12">
						<Label
							text="Transfer Amount {$TransferRulesInterface.ui._distributionsCount === 1 ? '' : ''}"
							subText={$TransferRulesInterface.ui._distributionsCount > 1
								? 'The transfer amount can be set only when there is a single distribution.'
								: 'A specified amount to be transferred, likely leaving some balance in the source account.'}
						/>
						<Input disabled={$TransferRulesInterface.ui._distributionsCount > 1} className="mb-4" format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
					</div>
				{/key}
			{/if}
			{#if $TransferRulesInterface.ui.mode !== eTransferRulesMode.MaintainBalance && $TransferRulesInterface.ui.mode !== eTransferRulesMode.KeepZeroBalance}
				<div class="col-12">
					<Input label="Invoice Description. Leave blank if invoice is not required." bind:value={$TransferRulesInterface.ui.invoiceLine} />
				</div>
			{/if}
		{/if}
	</div>
{:else}
	<ActivityLoader height={290} />
{/if}

<!-- <Modal bind:open={recipientEdit} kind="crystal" title="Edit Recipient" on:close={handleRecipientEditClose}>
	<RecipientsTab />
</Modal> -->
<!-- {#if $ProfileInterface.ui.editProfile}
	<Modal
		bind:open={$ProfileInterface.ui.editProfile}
		kind="crystal"
		title="Edit Profile"
		on:submit={async () => {
			await addressBook.saveProfile($NewProfile);
			await addressBook.loadRecipients();
			await handleRecipientEditClose();
		}}
		keepOpen={false}
	>
		<div class="row">
			<EditDestination
				bind:profile={$ProfileInterface.profile}
				bind:NewRecipient={$ProfileInterface.recipient}
				reinitializePayments
				reinitializePaymentsType={$ProfileInterface.ui.newProfile ? 'new' : 'edit'}
			/>
		</div>
	</Modal>
{/if} -->
