<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eTestingLevel } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, ToggleButton, Input, Dropdown, SectionReveal, Label, Button, Ticket, TicketsGroup, RegexMatch, Tip, ToggleSwitch } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { NewRecipient, NewProfile, SpritzApp, eSpritzUI } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import RecipientInformation from './RecipientInformation.svelte';
	import { runA11yKeyup, device } from '$lib/services/utilities/general';
	import { PaymentsInterface } from './services';
	import TransactionSuccessMessage from './Components/TransactionSuccessMessage.svelte';
	import Destination from './Components/Destination.svelte';
	import EditDestination from './Components/EditDestination.svelte';
	import SpritzConfig from './Components/SpritzConfig.svelte';
	import SpritzAppDestination from './Components/SpritzAppDestination.svelte';
	import type { Payments } from './services';
	import { Dates } from '$lib/services/utilities/dates';
	import PaymentWizardLoader from '../loaders/components/PaymentWizardLoader.svelte';
	import { Validate } from '$lib/services/utilities/validate';

	export let payments: Payments;
	export let startingSourceID: number = 0;

	const dispatch = createEventDispatcher();

	let isMounted = false;
	let acMobileModalOpen = false;

	$: sourceAccounts = handleSourceAccounts();
	$: recentPayees = [] as iAddress[];
	$: showRecentPayees = false;

	onMount(async () => {
		handleSourceAccounts();
		if (startingSourceID) {
			$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
			startingSourceID = 0;
		}

		// if ($PaymentsInterface.ui.isInvoice) {
		// 	await payments.wizardLoading(true, true);
		// 	await payments.handleType($PaymentsInterface.ui.wizardType, true);
		// }

		dispatch('load');
		isMounted = true;
	});

	$: handleSourceAccounts = () => {
		return $PaymentsInterface.objects.fromAccounts.filter((i: Partial<iAccountView3>) => i.type == 1 || i.type == 2);
	};

	$: {
		recentPayees = $PaymentsInterface.objects.recipients.filter((i) => !i.lastTransactionDt.startsWith('000'));
		// filter out recipients that have profiles with  lastTransactionDt starting with 000

		recentPayees = recentPayees.filter((i) => {
			i.profilesFull = i.profilesFull.filter((j) => !j.lastTransaction.startsWith('000'));
			if (i.profilesFull.length) {
				return i;
			}
		});
		recentPayees = recentPayees.sort((a, b) => (a.lastTransactionDt < b.lastTransactionDt ? 1 : -1));
		recentPayees = recentPayees.slice(0, 5);
		recentPayees.forEach((i) => {
			i.profilesFull = i.profilesFull.sort((a, b) => (a.lastTransaction < b.lastTransaction ? 1 : -1));
		});
	}

	const handleKeyUp = (e: any) => {
		runA11yKeyup(e, payments.paySomeoneNew);
	};

	const handleRecentPayeeSelect = async (recipient) => {
		debugger;
		$PaymentsInterface.recipient.id = recipient.id;
		$PaymentsInterface.recipient.name = recipient.name;
		const valid = Validate('wiz_transfer');
		if (valid) {
			await payments.navigate(true);
		} else {
			showRecentPayees = false;
		}
	};
</script>

{#if isMounted}
	<div id="wiz_transfer" class="row g-4 g-lg-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<!-- <div class="col-12">
					<ToggleButton label="Type of payment" buttonClass="nowrap" iconSize={15} spread items={$PaymentsInterface.ui.wizardStepsBar.payOptions} />
				</div> -->
				<div class="col-12">
					<Dropdown
						size="xl"
						search
						required
						placeholder={sourceAccounts.length ? 'Select Source' : 'No Funded Accounts Available'}
						accounts={sourceAccounts}
						label="Source of payment"
						bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
						disabled={!sourceAccounts.length}
					/>
					<!-- PAY only allowed to be made from income and storage wallets! type 1 and 2-->
				</div>

				<div class="col-12">
					<div class="d-flex jc-between gap-3">
						<div class="d-flex flex-column">
							<span class="d-flex flex-row gap-2 ai-c">
								<Label text="Who are you paying?" className="m0 p0" />
								<Tip title="Recipients" tooltip="Give a name/tag to your recipient's destination (wallet, bank etc.) in order to find transactions easier." />
							</span>
							<span class="db fs80 text-muted lh-sm mb-2">Type a new recipient's name or select existing from the list</span>
						</div>
						{#if recentPayees.length && !$PaymentsInterface.ui.isInvoice}
							<div>
								<Button
									kind="white"
									icon="addressbook"
									size={$device.desktop ? 'xs' : 'md'}
									className={showRecentPayees ? 'active' : ''}
									text="Recent"
									onClick={() => (showRecentPayees = !showRecentPayees)}
								/>
							</div>
						{/if}
					</div>

					{#if showRecentPayees}
						<div class="d-flex flex-column b-1 p-2 b-r mt-1 mb-3">
							<Label text="Recent Paid Addresses" className="px-2 pt-1" />
							<div class="d-flex flex-column gap-2 gap-lg-1">
								{#each recentPayees as recipient}
									<div
										class="d-flex jc-between ai-c h-default p-2 b-r c-p recentPayee m-b-1"
										on:click={() => handleRecentPayeeSelect(recipient)}
										on:keypress={() => handleRecentPayeeSelect(recipient)}
										role="button"
										tabindex="0"
									>
										<div class="d-flex flex-column gap-1 fs90">
											<span class="t-6 lh-sm d-flex gap-1 ai-c jc-s">
												{recipient.name}
												{#if recipient.tag}
													<span class="bg-default br-100 fs80 lh-1 p-1 tt-c">{recipient.tag}</span>
												{/if}
											</span>
											<div class="d-flex gap-1 fs90 lh-1">
												<span class="">Last paid {Dates.TimeAgo(recipient.lastTransactionDt)}</span>
												<span class="text-muted-light">|</span>
												<span class="">{FormatString.Currency(recipient.profilesFull[0].lastAmount)}</span>
											</div>
										</div>
										<div class="d-flex opacity-0">
											<Button kind="white" text="Pay Again" size="xs" />
										</div>
									</div>
								{/each}
							</div>
						</div>
					{/if}

					<div class="d-flex flex-row gap-1">
						<Input
							id="wizardRecipient"
							className="flex-1"
							size="xl"
							required="silent"
							max="1"
							placeholder="Existing or new recipient's name..."
							disabled={$PaymentsInterface.ui.ignoreRecipient}
							bind:value={$PaymentsInterface.recipient.name}
							bind:acItemNoMatch={$PaymentsInterface.ui.newRecipient}
							bind:acSelect={$PaymentsInterface.recipient.id}
							bind:acMobileModalOpen
							icon={$PaymentsInterface.ui.newRecipient ? 'user-add' : 'user-full'}
							iconSize={16}
							on:enterKey={() => payments.navigate(true)}
							autoComplete={$PaymentsInterface.objects.recipients.filter((i) => !i._hidden)}
							acItem2OptionIcon="trash-o"
							acItem2OptionText="Remove"
							on:acItem2OptionClick={(i) => payments.recipientRemove(i.detail)}
							acItem1OptionIcon="pencil-square-o"
							acItem1OptionText="Edit"
							on:acItem1OptionClick={(i) => payments.recipientEdit(i.detail.id)}
							acConstructor="text:name,value:id,value2:_addresses,tag:tag"
							acItemsLabel="Recipients in your address book"
							acItemDetailsShow="toggle"
							acItemDetailsArrayKey="profilesFull"
							acItemDetailsKey="toAddress"
							acItemDetailsMaxLength={4}
							acItemDetailsMaxLengthReverse
							acItemDetailsWrapClass="fs80 bg-default px-1 py-1 br-100 lh-1"
							acItemDetailsCoinCodeKey="toCoinCode"
							actItemDetailsArrayMaxLength={7}
						>
							<svelte:fragment slot="acTop">
								{#if $PaymentsInterface.recipient.name}
									<RegexMatch regexReject={/^(?=.*[0-9])(?=.*[a-zA-Z])([a-zA-Z0-9]+)$/gi} value={$PaymentsInterface.recipient.name}>
										<div
											class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p"
											role="button"
											tabindex="0"
											on:keyup={handleKeyUp}
											on:click={() => {
												payments.paySomeoneNew();
												acMobileModalOpen = false;
											}}
										>
											<SvgIcon icon="user-add" size={20} />
											<span class="fs110">
												Pay someone new: <b>{$PaymentsInterface.recipient.name}</b>
											</span>
										</div>
									</RegexMatch>
								{/if}
							</svelte:fragment>
						</Input>
						{#if $permissions.recipients && $PaymentsInterface.recipient.name && $PaymentsInterface.recipient.id && $PaymentsInterface.recipient.id != -1 && !$PaymentsInterface.ui.newRecipient}
							<Button text="Edit" kind="default" icon="pencil-square-o" size="xl" onClick={() => payments.recipientEdit($PaymentsInterface.recipient.id)} />
						{/if}
					</div>
				</div>
				{#if !$PaymentsInterface.ui.isInvoice}
					<div class="col-12">
						<ToggleSwitch
							label="Skip Recipient (Quick Pay)"
							subText="Fast one-time crypto payments"
							bind:checked={$PaymentsInterface.ui.ignoreRecipient}
							on:change={() => {
								$PaymentsInterface.ui.newRecipient = false;
								$PaymentsInterface.recipient.name = '';
							}}
						/>
					</div>
				{/if}
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<!-- NEW RECIPIENT -->
				{#if $PaymentsInterface.ui.newRecipient || $PaymentsInterface.ui.editRecipient}
					<RecipientInformation bind:NewRecipient={$NewRecipient} bind:payments />
				{:else if !$PaymentsInterface.ui.wizardSkipSteps.includes(2)}
					<div class="col-12">
						{#if $PaymentsInterface.ui.isSpritz}
							{#if $SpritzApp.ui.step === eSpritzUI.SelectApp}
								<EditDestination bind:profile={$NewProfile} bind:NewRecipient={$NewRecipient} />
							{:else if $SpritzApp.ui.step === eSpritzUI.SelectProfile}
								<SpritzAppDestination bind:spritzData={$SpritzApp.spritzApps} {payments} type="profile" />
							{:else}
								<SpritzConfig />
							{/if}
						{:else}
							{#if ($PaymentsInterface.ui.newProfile || $PaymentsInterface.ui.editProfile) && !$PaymentsInterface.ui.selectDestination}
								<!-- NEW PROFILE AND EDIT PROFILE-->
								<div id="profileEdit" class="row g-3">
									<!-- {#if !$PaymentsInterface.ui.editProfile && !$PaymentsInterface.ui.ignoreRecipient && $PaymentsInterface.recipient?.data?.recipients?.length && $PaymentsInterface.recipient?.data?.recipients[0]?.tag !== 'spritz'}
										<div class="col-12">
											<ToggleButton
												size="lg"
												required
												preselectItem={true}
												className="mb-2"
												items={[
													{ text: 'Crypto Wallet', value: eDestinationTypes.Wallet },
													{ text: 'Wire Transfer', value: eDestinationTypes.Wire, disabled: true },
													{ text: 'Spritz Connector', value: eDestinationTypes._SpritzUniversal, disabled: true }
													// { text: 'Bank Withdrawal', value: eDestinationTypes.Withdraw }
													// { text: 'Bitpay', value: eDestinationTypes.BitPay, disabled: true }
												]}
												bind:selectedValue={$NewProfile.type}
												on:select={() => payments.initCreateNewDestination()}
											/>
										</div>
									{/if} -->

									<EditDestination bind:profile={$NewProfile} bind:NewRecipient={$NewRecipient} />

									{#if !$PaymentsInterface.ui.ignoreRecipient && $PaymentsInterface.recipient?.data?.recipients?.length && $PaymentsInterface.recipient?.data?.recipients[0]?.tag !== 'spritz'}
										<SectionReveal text="Advanced Options" size="lg" className="mt-3" bind:reveal={$PaymentsInterface.ui.newProfileAdvanced}>
											<div class="row g-3">
												<div class="col-12">
													<Input
														label="Description"
														tip="Optional description information for your own bookkeeping, which will be visible on transaction detail."
														bind:value={$NewProfile.description}
													/>
												</div>
												<!-- {#if $NewProfile.type == eDestinationTypes.Wire && $PaymentsInterface.objects.wireApps.length == 1}
													<div class="col-12">
														<Label text="API Connector" className="m0" />
														<span class="db lh-1 fs80 text-muted mb-2">Wire transfer will be sent through selected API Connector</span>
														<Dropdown
															placeholder="Select App"
															preselectItem
															items={$PaymentsInterface.objects.wireApps}
															itemsConstructor="text:name,value:id"
															bind:selectedValue={$PaymentsInterface.objects.withdrawAppID}
														/>
													</div>
												{/if} -->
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
								</div>
							{:else if $PaymentsInterface.ui.selectDestination}
								<Label text="Recipient's payment destinations" />
								{#if $PaymentsInterface.recipient.data && Array.isArray($PaymentsInterface.recipient.data.recipients)}
									<TicketsGroup
										required={$PaymentsInterface.recipient.data.recipients[0].profilesFull?.length > 0}
										group={String($PaymentsInterface.recipient.id)}
										bind:value={$PaymentsInterface.profile.id}
										className="d-flex flex-column gap-2 ns"
										on:select={() => payments.navigate(true)}
									>
										{#each $PaymentsInterface.recipient.data.recipients[0].profilesFull as profile}
											<!-- {#if profile.active && profile.type !== eDestinationTypes.Withdraw && profile.segment !== eProfileSegments.Bank} -->
											{#if profile.active}
												<Destination
													selectable
													bind:recipient={$PaymentsInterface.recipient.data.recipients[0]}
													bind:profile
													bind:selectedProfileID={$PaymentsInterface.profile.id}
													editProfileFunction={() => payments.wizardEditProfile(profile.id)}
													removeProfileFunction={() => payments.wizardRemoveProfile(profile)}
													archiveProfileFunction={() => payments.wizardArchiveProfile(profile)}
												/>
											{/if}
										{/each}
									</TicketsGroup>
								{/if}
							{:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
								<Input label="Wallet Address *" required clearValueOnDisable bind:value={$PaymentsInterface.ui.dynamicWalletAddress} />
							{:else}
								<PaymentWizardLoader />
							{/if}

							{#if !$PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile && !$PaymentsInterface.ui.enterDynamicWalletAddress}
								<Button
									text={$PaymentsInterface.ui.newProfile ? 'Select Existing Destintation' : 'Add Another Destination'}
									kind="default"
									icon={$PaymentsInterface.ui.newProfile ? 'arrow-left' : 'add-plus'}
									iconSize={20}
									className="w100 mt-3"
									size="xl"
									onClick={() => {
										payments.addAnotherDestination();
									}}
								/>
							{/if}
						{/if}
					</div>
				{/if}
			{:else if $PaymentsInterface.ui.wizardStep == 3}
				<AmountScreen {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 4}
				<Estimates {payments} />
			{/if}
		{:else}
			<TransactionSuccessMessage />
		{/if}
	</div>
{/if}

<style>
	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	:global(.wiz_cc_dd) {
		top: 0px;
		right: 0;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.recentPayee:hover > div {
			opacity: 1 !important;
		}
	}
</style>
