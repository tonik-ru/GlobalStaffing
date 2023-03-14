<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, ToggleButton, Input, Dropdown, SectionReveal, Label, Button, Ticket, TicketsGroup, RegexMatch, Tip, ToggleSwitch } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { NewRecipient, NewProfile } from './services';
	import WalletConfig from './Components/WalletConfig.svelte';
	import WireConfig from './Components/WireConfig.svelte';
	import WithdrawConfig from './Components/WithdrawConfig.svelte';
	import ExchangeConfig from './Components/ExchangeConfig.svelte';
	import { permissions } from '../../services/utilities/permissions';
	import RecipientInformation from './RecipientInformation.svelte';
	import { runA11yKeyup } from '../../services/utilities/general';
	import { gotoAdvanced } from '../../services/utilities/urls';
	import { eDestinationTypes, eProfileSegments } from '../../services/misc/types';
	// import { getAccounts } from '../Dashboard/services';

	export let PaymentsInterface: Writable<any>;
	export let payments: any = [];
	export let startingSourceID: string | undefined = undefined;

	const dispatch = createEventDispatcher();

	let isMounted = false;

	$: sourceAccounts = $PaymentsInterface.objects.fromAccounts.filter((i: Partial<iAccountView3>) => i.type == 1 || i.type == 2);

	onMount(() => {
		if (startingSourceID) {
			$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
			startingSourceID = undefined;
		}
		dispatch('load');
		isMounted = true;
	});

	const getAccounts = () => {
		const accounts = $PaymentsInterface.objects.fromAccounts.filter((i: any) => i.type == 1 || i.type == 2);
		console.log(accounts);
		return accounts;
	};

	const getAutoComplete = () => {
		return $PaymentsInterface.objects.recipients.filter((i: any) => i.name !== 'Generic') || [];
	};

	const handleKeyUp = (e: any) => {
		runA11yKeyup(e, payments.paySomeoneNew);
	};

	const handleKeyUp2 = (arg1: any, arg2: any) => (e: any) => {
		runA11yKeyup(e, arg1, arg2);
	};
</script>

{#if isMounted}
	<div id="wiz_transfer" class="row g-4 g-md-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<div class="col-12">
					<Dropdown size="xl" search required placeholder="Select Source" accounts={sourceAccounts} label="Source of payment" bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID} />
					<!-- PAY only allowed to be made from income and storage wallets! type 1 and 2-->
				</div>
				<div class="col-12">
					<span class="d-flex flex-row gap-2 ai-c">
						<Label text="Who are you paying?" className="m0 p0" />
						<Tip title="Recipients" tooltip="Give a name/tag to your recipient's destination (wallet, bank etc.) in order to find transactions easier." />
					</span>
					<span class="db fs80 text-muted lh-1 mb-2">Enter a new recipient's name or select existing from the list</span>
					<div class="d-flex flex-row gap-1">
						<Input
							className="flex-1"
							size="xl"
							autoComplete={getAutoComplete()}
							acItemOptionIcon="trash-o"
							acItemOptionText="Remove"
							on:acItemOptionClick={(i) => payments.recipientRemove(i.detail)}
							acConstructor="text:name,value:id,value2:_addresses"
							required="silent"
							placeholder="Recipient's name"
							disabled={$PaymentsInterface.ui.ignoreRecipient}
							bind:value={$PaymentsInterface.recipient.name}
							bind:acItemNoMatch={$PaymentsInterface.ui.newRecipient}
							bind:acSelect={$PaymentsInterface.recipient.id}
							icon={$PaymentsInterface.ui.newRecipient ? 'user-add' : 'user-full'}
							iconSize={16}
							acItemsLabel="Recipients in your address book"
						>
							<svelte:fragment slot="acTop">
								{#if $PaymentsInterface.recipient.name}
									<RegexMatch regexReject={/^(?=.*[0-9])(?=.*[a-zA-Z])([a-zA-Z0-9]+)$/gi} value={$PaymentsInterface.recipient.name}>
										<div class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p" role="button" tabindex="0" on:keyup={handleKeyUp} on:click={payments.paySomeoneNew()}>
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
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<!-- NEW RECIPIENT -->
				{#if $PaymentsInterface.ui.newRecipient || $PaymentsInterface.ui.editRecipient}
					<RecipientInformation bind:PaymentsInterface={$PaymentsInterface} bind:NewRecipient={$NewRecipient} bind:payments />
				{:else}
					<div class="col-12">
						{#if ($PaymentsInterface.ui.newProfile || $PaymentsInterface.ui.editProfile) && !$PaymentsInterface.ui.selectDestination}
							<!-- NEW PROFILE AND EDIT PROFILE-->
							<div class="row g-3">
								{#if !$PaymentsInterface.ui.editProfile && !$PaymentsInterface.ui.ignoreRecipient}
									<div class="col-12">
										<ToggleButton
											size="lg"
											required
											preselectItem={true}
											className="mb-2"
											items={[
												{ text: 'Crypto Wallet', value: eDestinationTypes.Wallet },
												{ text: 'Wire Transfer', value: eDestinationTypes.Wire },
												{ text: 'Bank Withdrawal', value: eDestinationTypes.Withdraw },
												{ text: 'Bitpay', value: eDestinationTypes.BitPay, disabled: true }
											]}
											bind:selectedValue={$NewProfile.type}
											on:select={() => payments.initCreateNewDestination()}
										/>
									</div>
								{/if}

								{#if $NewProfile.type === eDestinationTypes.Wallet}
									<!-- CRYPTO WALLET -->
									<WalletConfig bind:PaymentsInterface={$PaymentsInterface} bind:NewProfile={$NewProfile} bind:payments />
								{:else if $NewProfile.type == eDestinationTypes.Exchange}
									<!-- EXCHANGE APP -->
									<ExchangeConfig bind:PaymentsInterface={$PaymentsInterface} bind:NewProfile={$NewProfile} bind:payments bind:NewRecipient={$NewRecipient} />
								{:else if $NewProfile.type == eDestinationTypes.Wire}
									<!-- WIRE TRANSFER -->
									<WireConfig bind:PaymentsInterface={$PaymentsInterface} bind:NewProfile={$NewProfile} bind:payments bind:NewRecipient={$NewRecipient} />
								{:else if $NewProfile.type == eDestinationTypes.Withdraw}
									<!-- BANK WITHDRAWAL -->
									<WithdrawConfig bind:PaymentsInterface={$PaymentsInterface} bind:NewProfile={$NewProfile} />
								{/if}

								{#if !$PaymentsInterface.ui.ignoreRecipient && $NewProfile.type !== eDestinationTypes.Withdraw}
									<SectionReveal text="Advanced Options" size="lg" className="mt-3" bind:reveal={$PaymentsInterface.ui.newProfileAdvanced}>
										<div class="row g-3">
											<div class="col-12">
												<Input label="Description" tip="Optional description information for your own bookkeeping, which will be visible on transaction detail." bind:value={$NewProfile.description} />
											</div>
											{#if $NewProfile.type == eDestinationTypes.Wire && $PaymentsInterface.objects.wireApps.length == 1}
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
											{/if}
										</div>
									</SectionReveal>
								{/if}
							</div>
						{:else if $PaymentsInterface.ui.selectDestination}
							<Label text="Recipient's payment destinations" />
							{#if $PaymentsInterface.recipient.data && Array.isArray($PaymentsInterface.recipient.data.recipients)}
								<TicketsGroup
									required={$PaymentsInterface.recipient.data.recipients[0].profiles.length > 1}
									group={$PaymentsInterface.recipient.id}
									bind:value={$PaymentsInterface.profile.id}
									className="d-flex flex-column gap-2 ns"
									on:select={() => payments.navigate(true)}
								>
									{#each $PaymentsInterface.recipient.data.recipients[0].profiles as profile}
										<Ticket value={profile.id} selectable group={$PaymentsInterface.recipient.id} bind:groupSelectedValue={$PaymentsInterface.profile.id}>
											<div class="d-flex gap-2 ai-c">
												<!-- BANK ACCOUNT PROFILE-->
												{#if profile.type == eDestinationTypes.Wire || profile.type == eDestinationTypes.Withdraw}
													<div class="acc_i_c br-100 d-flex ai-c jc-c text-white" style="width:35px; height:35px;">
														<SvgIcon icon="bank" size={16} />
													</div>
													<div class="overflow-h">
														<span class="db fs70 lh-1 text-muted">
															{#if profile.segment == 3}
																Bank Withdrawal
															{:else if profile.segment == 4}
																Wire Transfer
															{/if}
															{#if $PaymentsInterface.recipient.data.recipients[0].bankCurrency}({$PaymentsInterface.recipient.data.recipients[0].bankCurrency}){/if}
														</span>
														<span class="db fs110 lh-1 mb-1 text-break">{profile.name}</span>
														<span class="db fs85 lh-1 nowrap">
															{$PaymentsInterface.recipient.data.recipients[0].bankAccountNum} |
															{$PaymentsInterface.recipient.data.recipients[0].bankFirstName}
															{$PaymentsInterface.recipient.data.recipients[0].bankLastName}
														</span>
													</div>
												{:else if profile.type == eDestinationTypes.Wallet}
													<!-- CRYPTO WALLET-->
													<SvgIcon coinCode={profile.toCoinCode} showCoinCode={false} size={30} />
													<div class="overflow-h">
														<span class="db fs70 lh-1 text-muted">
															{profile.toCoinCode} Wallet
															{#if profile.preferredNetwork}({profile.preferredNetwork} network){/if}
														</span>
														<span class="db fs110 lh-1 mb-1 text-break">{profile.name}</span>
														<span class="db fs85 lh-1 nowrap">
															{#if profile.toAddress}
																{profile.toAddress}
															{:else}
																DYNAMIC
															{/if}
														</span>
													</div>
												{:else if profile.type == eDestinationTypes.Exchange}
													{#if profile.segment == eProfileSegments.Bank}
														<div class="acc_i_c br-100 d-flex ai-c jc-c text-white" style="width:35px; height:35px;">
															<SvgIcon icon="bank" size={16} />
														</div>
														<div class="overflow-h">
															<span class="db fs70 lh-1 text-muted">
																Exchange Withdrawal
																{#if $PaymentsInterface.recipient.data.recipients[0].bankCurrency}({$PaymentsInterface.recipient.data.recipients[0].bankCurrency}){/if}
															</span>
															<span class="db fs110 lh-1 mb-1 text-break">{profile.name}</span>
															<span class="db fs85 lh-1 nowrap">
																{$PaymentsInterface.recipient.data.recipients[0].bankAccountNum} |
																{$PaymentsInterface.recipient.data.recipients[0].bankFirstName}
																{$PaymentsInterface.recipient.data.recipients[0].bankLastName}
															</span>
														</div>
													{:else}
														<div class="acc_i_c br-100 d-flex ai-c jc-c text-white" style="width:35px; height:35px;">
															<SvgIcon icon="plug" size={16} />
														</div>
														<div class="overflow-h">
															<span class="db fs70 lh-1 text-muted">
																API Connector {profile.toCoinCode}
																{#if profile.preferredNetwork}({profile.preferredNetwork} network){/if}
															</span>
															<span class="db fs110 lh-1 mb-1 text-break">{profile.name}</span>
															<span class="db fs85 lh-1 nowrap">
																{profile.toAddress}
															</span>
														</div>
													{/if}
												{/if}
												{#if $permissions.pay}
													<div class="d-flex ms-auto ai-c jc-c gap-1">
														<span
															data-tip="Edit Profile"
															class="c-p lh-1"
															role="button"
															tabindex="0"
															on:keyup={handleKeyUp2(payments.wizardEditProfile, profile.id)}
															on:click|preventDefault|stopPropagation={() => payments.wizardEditProfile(profile.id)}
														>
															<SvgIcon icon="pencil-square-o" size={18} />
														</span>
														<span
															data-tip="Remove Profile"
															class="c-p lh-1"
															role="button"
															tabindex="0"
															on:keyup={handleKeyUp2(payments.wizardRemoveProfile, profile)}
															on:click|preventDefault|stopPropagation={() => payments.wizardRemoveProfile(profile)}
														>
															<SvgIcon icon="trash-o" size={18} className="text-danger" />
														</span>
													</div>
												{/if}
											</div>
										</Ticket>
									{/each}
								</TicketsGroup>
							{/if}
						{:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
							<Input label="Wallet Address *" required clearValueOnDisable bind:value={$PaymentsInterface.ui.dynamicWalletAddress} />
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
					</div>
				{/if}
			{:else if $PaymentsInterface.ui.wizardStep == 3}
				<AmountScreen {PaymentsInterface} {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 4}
				<Estimates {PaymentsInterface} {payments} />
			{/if}
		{:else}
			<div class="col-12 d-flex flex-column">
				<SvgIcon icon="/nopack/animated-success" size={90} className="AlignCenter" />
				<h4 class="mt-3 mb-4 AlignCenter">Payment Successful</h4>

				<div class="AlignCenter mb-4">
					<Label text="Recipient Information" className="AlignCenter mb-0" />
					<span class="fs110 t-6 db w100 text-center">{$PaymentsInterface.recipient.data.recipients[0].name}</span>
					{#if $PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}
						<span class="fs85 t-6 db w100 text-center">{$PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}</span>
					{/if}
				</div>

				{#if $PaymentsInterface.objects.transactionConfirmationData.transferEstimate}
					<div class="mb-5 AlignCenter">
						<Label text="Total Amount" className="AlignCenter mb-0" />
						<h5 class="t-6 db w100 text-center mb-1">{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.toAmountFiat)}</h5>
						<span class="db w100 lh-1 text-center">Fees: ~{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.fromFees)}</span>
					</div>
				{/if}

				<div class="d-flex flex-column gap-2 wfc AlignCenter maxW40">
					<Button
						text="Account Activity"
						kind="default"
						className="round btn-w2"
						size="sm"
						onClick={() => gotoAdvanced(`/activity`, { id: $PaymentsInterface.objects.transactionConfirmationData.sourcewallet })}
					/>
					{#if $PaymentsInterface.objects.transactionConfirmationData.blockchain}
						<Button
							text="Blockhain Activity"
							kind="default"
							className="round btn-w2"
							size="sm"
							onClick={() => window.open($PaymentsInterface.objects.transactionConfirmationData.blockchain, '_blank')}
						/>
					{/if}
				</div>
			</div>
		{/if}
	</div>
{/if}

<style>
	.acc_i_c {
		background-color: #0d64d6;
	}

	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	:global(.wiz_cc_dd) {
		top: 0;
		right: 0;
	}
</style>
