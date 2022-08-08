<script type="ts">
	import _ from '../../services/utilities/languages';
	import { onMount } from 'svelte';
	import { SvgIcon, Link, ToggleButton, Input, Dropdown, SectionReveal, Label, Phone, Button, Ticket, TicketsGroup, RegexMatch, Boundary, Tip } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { NewRecipient, NewProfile } from './services';
	import { Regex } from '../../services/utilities/regex';
	import { getCountries, getStates } from '../../services/misc/getCountriesStates';
	import ToggleSwitch from '../elements/ToggleSwitch.svelte';
	import { publicTokens, accountInformation, publicTokensConsolidated } from '../../services/utilities/stores';
	import BankInformation from './BankInformation.svelte';
	import { isProduction, isSafe } from '../../services/utilities/general';

	export let PaymentsInterface: any = [],
		payments: any = [];

	let countries, states;

	onMount(async () => {
		countries = await getCountries();
	});

	const requestStates = async (country) => {
		states = await getStates(country);
	};
</script>

<Boundary silent>
	<div id="wiz_transfer" class="row g-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<div class="col-12">
					<Dropdown
						size="xl"
						search
						required
						placeholder="Select Source"
						accounts={$PaymentsInterface.objects.fromAccounts}
						label="Source of payment"
						bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID} />
				</div>
				<div class="col-12">
					<span class="d-flex flex-row gap-2 mb-1 align-items-center">
						<Label text="Who are you paying?" className="m0 p0" />
						<Tip title="Recipients" tooltip="Enter a new recipient's name or select existing from the list" />
					</span>
					<div class="d-flex flex-row gap-1">
						<Input
							className="flex-1"
							size="xl"
							autoComplete={$PaymentsInterface.objects.recipients.filter((i) => i.name !== 'Generic') || []}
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
							acItemsLabel="Recipients in your address book">
							<svelte:fragment slot="acTop">
								{#if $PaymentsInterface.recipient.name}
									<RegexMatch regexReject={/^(?=.*[0-9])(?=.*[a-zA-Z])([a-zA-Z0-9]+)$/gi} value={$PaymentsInterface.recipient.name}>
										<div class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p" on:click={payments.navigate(true)}>
											<SvgIcon icon="user-add" size={20} />
											<span class="fs110">
												Pay someone new: <b>{$PaymentsInterface.recipient.name}</b>
											</span>
										</div>
									</RegexMatch>
								{/if}
							</svelte:fragment>
						</Input>
						{#if $PaymentsInterface.recipient.name && $PaymentsInterface.recipient.id && $PaymentsInterface.recipient.id != -1 && !$PaymentsInterface.ui.newRecipient}
							<Button text="Edit" kind="default" icon="pencil-square-o" onClick={() => payments.recipientEdit($PaymentsInterface.recipient.id)} />
						{/if}
					</div>
				</div>
				<div class="col-12">
					<ToggleSwitch
						label="Skip Recipient"
						subText="Fast one-time crypto payments "
						bind:checked={$PaymentsInterface.ui.ignoreRecipient}
						on:change={() => {
							$PaymentsInterface.ui.newRecipient = false;
							$PaymentsInterface.recipient.name = '';
						}} />
				</div>
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<!-- NEW RECIPIENT -->
				{#if $PaymentsInterface.ui.newRecipient || $PaymentsInterface.ui.editRecipient}
					<div class="row g-1">
						{#if !$PaymentsInterface.ui.editRecipientBank}
							<div class="col-12">
								<Input placeholder="Recipient's Name *" required bind:value={$NewRecipient.name} />
							</div>
							<div class="col-12">
								<Input placeholder="Company" bind:value={$NewRecipient.company} />
							</div>
							<div class="col-12">
								<Input
									placeholder="Email Address *"
									type="email"
									required={$PaymentsInterface.recipient.data.aggreementTrigger.length ? true : false}
									bind:value={$NewRecipient.emailAddress} />
							</div>
							<div class="col-12">
								<Phone placeholder="Phone number" bind:fullNumber={$NewRecipient.phone} />
							</div>
							<div class="col-12">
								<Input placeholder="EIN" bind:value={$NewRecipient.ein} />
							</div>

							<div class="col-12 mt-2">
								<Dropdown
									allowInitialRun
									id="kyc_country"
									addressAutocomplete={{
										addressInputID: 'kyc_address1',
										postcodeInputID: 'kyc_zip',
										stateSelectID: 'kyc_state',
										cityInputID: 'kyc_city',
									}}
									required
									items={countries}
									search
									flags
									placeholder="Choose Country *"
									itemsConstructor="text:name,value:code"
									bind:selectedValue={$NewRecipient.country}
									on:select={() => requestStates($NewRecipient.country)} />
							</div>
							<div class="col-12">
								<Input id="kyc_address1" required placeholder={_.GetLabel('Address') + ' *'} size="lg" bind:value={$NewRecipient.address1} />
							</div>

							<div class="col-12">
								<Input id="kyc_address2" placeholder={_.GetLabel('Address 2')} size="lg" bind:value={$NewRecipient.address2} />
							</div>
							<div class="col-12">
								<Input id="kyc_city" required size="lg" placeholder={_.GetLabel('City') + ' *'} bind:value={$NewRecipient.city} />
							</div>
							<!-- states && states[0] && states[0].Value != 'XX' -->

							<div class="row g-1">
								<div class="col-3">
									<Input id="kyc_zip" required placeholder={_.GetLabel('Zip') + ' *'} bind:value={$NewRecipient.zip} />
								</div>
								<div class="col-9">
									<Dropdown
										id="kyc_state"
										required
										allowProgrammaticUpdate
										preselectItem={states && states[0] && states[0].Value == 'XX' ? 0 : false}
										placeholder={_.GetLabel('State') + ' *'}
										search
										items={states}
										className={states && states[0] && states[0].Value == 'XX' ? 'dn-i' : ''}
										bind:selectedValue={$NewRecipient.state}
										itemsConstructor="text:Value,value:ID" />
								</div>
							</div>
						{/if}

						{#if $PaymentsInterface.ui.newRecipientBank || $PaymentsInterface.ui.editRecipientBank}
							<BankInformation bind:PaymentsInterface={$PaymentsInterface} bind:NewRecipient={$NewRecipient} bind:payments />
						{/if}

						{#if !$PaymentsInterface.ui.editRecipientBank}
							{#if $PaymentsInterface.ui.newRecipientAccounting}
								<div class="d-flex flex-row justify-content-between align-items-center gap-1 mt-4">
									<span class="db fs100 t-6">Accounting Information</span>
									<Button text="Remove Accounting Information" kind="danger round" size="xs" icon="trash-o" onClick={() => ($PaymentsInterface.ui.newRecipientAccounting = false)} />
								</div>
								<div class="row g-3 mt-1">
									<div class="col-12">
										<Dropdown
											destroyCleanupValue="0"
											label="Category"
											forceDefault={[{ Value: 'None', ID: '' }]}
											items={$PaymentsInterface.recipient.data.addressCategories}
											itemsConstructor="text:Value,value:ID"
											bind:selectedValue={$NewRecipient.categoryID} />
									</div>
									<div class="col-12">
										<Dropdown
											destroyCleanupValue="0"
											label="Agreement"
											forceDefault={[{ Value: 'None', ID: '' }]}
											items={$PaymentsInterface.recipient.data.aggreementTrigger}
											itemsConstructor="text:Value,value:ID"
											bind:selectedValue={$NewRecipient.triggerID} />
									</div>
									<div class="col-12">
										<Dropdown
											destroyCleanupValue=""
											label="QBO Category"
											forceDefault={[
												{ Value: 'None', ID: '' },
												{ Value: 'New', ID: '-1' },
											]}
											items={$PaymentsInterface.recipient.data.accountingCategory}
											itemsConstructor="text:Value,value:ID"
											bind:selectedValue={$NewRecipient.accountingCategory} />
									</div>
									<div class="col-12">
										<Dropdown
											destroyCleanupValue=""
											label="QBO Vendor"
											forceDefault={[{ Value: 'None', ID: '' }]}
											items={$PaymentsInterface.recipient.data.accountingVendor}
											itemsConstructor="text:Value,value:ID"
											bind:selectedValue={$NewRecipient.accountingVendor} />
									</div>
								</div>
							{/if}

							<div class="row g-1 mt-3">
								{#if !$PaymentsInterface.ui.newRecipientBank}
									<div class="col-12 mt-3">
										<Button
											kind="default round"
											text="Add Bank Information"
											sub="Optional"
											size="md"
											className="w55 mw100 px-4 py-2"
											textAlign="left"
											icon="add-plus"
											iconAlign="right"
											onClick={() => ($PaymentsInterface.ui.newRecipientBank = !$PaymentsInterface.ui.newRecipientBank)} />
									</div>
								{/if}
								{#if !$PaymentsInterface.ui.newRecipientAccounting}
									<div class="col-12">
										<Button
											kind="default round"
											text="Add Accounting Information"
											sub="Optional"
											size="md"
											className="w55 mw100 px-4 py-2"
											textAlign="left"
											icon="add-plus"
											iconAlign="right"
											onClick={() => ($PaymentsInterface.ui.newRecipientAccounting = !$PaymentsInterface.ui.newRecipientAccounting)} />
									</div>
								{/if}
							</div>
						{/if}
					</div>
				{:else}
					<div class="col-12">
						{#if ($PaymentsInterface.ui.newProfile || $PaymentsInterface.ui.editProfile) && !$PaymentsInterface.ui.selectDestination}
							<!-- NEW PROFILE-->
							<div class="row g-3">
								{#if !$PaymentsInterface.ui.editProfile && $accountInformation.isMasterUser && $accountInformation.kycApproved && !$PaymentsInterface.ui.ignoreRecipient}
									<div class="col-12">
										<ToggleButton
											size="lg"
											required
											preselectItem={true}
											className="mb-2"
											items={[
												{ text: 'Crypto Wallet', value: 1 },
												{ text: 'Wire Transfer', value: 5 },
												{ text: 'Bitpay', value: 4, disabled: isProduction },
											]}
											bind:selectedValue={$NewProfile.type}
											on:select={() => payments.initCreateNewDestination()} />
									</div>
								{/if}

								<!-- CRYPTO WALLET -->
								{#if $NewProfile.type === 1}
									<div class="col-12">
										<ToggleButton
											coins
											label="Coin *"
											required
											preselectItem={false}
											items={$publicTokensConsolidated}
											forceInitialRun
											itemsConstructor="text:coinCode,value:coinCode,value2:network"
											bind:selectedValue={$NewProfile.toCoinCode}
											on:select={() => payments.availableNetworks($NewProfile.toCoinCode)} />
									</div>
									{#if $PaymentsInterface.ui.profileAvailableNetworks.length}
										<div class="col-12">
											<ToggleButton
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
												bind:selectedValue={$NewProfile.preferredNetwork} />
										</div>
									{/if}
									<div class="col-12">
										<span class="d-flex flex-row gap-1 justify-content-between align-items-center">
											<Label text="Wallet Address{!$NewProfile._dynamicWallet ? ' *' : ''}" />
											<ToggleSwitch label="Dynamic Wallet" size="sm" tip="Enter wallet address at the time of each transfer." bind:checked={$NewProfile._dynamicWallet} />
										</span>
										<Input required={!$NewProfile._dynamicWallet} clearValueOnDisable disabled={$NewProfile._dynamicWallet} bind:value={$NewProfile.toAddress} />
									</div>
									{#if !$PaymentsInterface.ui.ignoreRecipient}
										<div class="col-12">
											<Input label="Name" bind:value={$NewProfile.name} />
										</div>
									{/if}
								{/if}
								<!-- WIRE TRANSFER -->
								{#if $NewProfile.type == 5}
									<div class="col-12">
										<Dropdown label="Sending Coin *" items={[{ text: 'USDC', value: 'USDC' }]} bind:selectedValue={$NewProfile.toCoinCode} />
									</div>

									<div class="col-12">
										<Input label="Destination Name" bind:value={$NewProfile.name} />
									</div>

									{#if isSafe(() => $PaymentsInterface.recipient.data.recipients[0].bankAccountNum)}
										<div class="col-12">
											<Label text="Recipient's bank information" />
											<span class="db t-6">{$PaymentsInterface.recipient.data.recipients[0].bankFirstName} {$PaymentsInterface.recipient.data.recipients[0].bankLastName}</span>
											<span class="db t-6 fs90 lh-sm">Account Number: {$PaymentsInterface.recipient.data.recipients[0].bankAccountNum}</span>
											<span class="db fs85 lh-sm">Routing: {$PaymentsInterface.recipient.data.recipients[0].bankRoutingNum}</span>
											<span class="db fs85 lh-sm">BIC/Swift: {$PaymentsInterface.recipient.data.recipients[0].bankSwiftBic}</span>
											<span class="db fs85 lh-sm">Currency: {$PaymentsInterface.recipient.data.recipients[0].bankCurrency}</span>
											<span class="db fs85 lh-sm">Country: {$PaymentsInterface.recipient.data.recipients[0].bankCountry}</span>
											<Link
												text="Edit Bank Information"
												className="mt-2 dib"
												iconSize={16}
												icon="pencil-square-o"
												onClick={() => payments.recipientEdit($PaymentsInterface.recipient.id, true)} />
										</div>
									{:else}
										<BankInformation bind:PaymentsInterface={$PaymentsInterface} bind:NewRecipient={$NewRecipient} bind:payments bind:NewProfile={$NewProfile} />
									{/if}
								{/if}

								{#if !$PaymentsInterface.ui.ignoreRecipient}
									<SectionReveal text="Advanced Options" size="lg" className="mt-3" bind:reveal={$PaymentsInterface.ui.newProfileAdvanced}>
										<div class="row g-3">
											<div class="col-12">
												<Input label="Description" bind:value={$NewProfile.description} />
											</div>
											{#if $NewProfile.type == 5}
												<div class="col-12">
													<Label text="API Connector" className="m0" />
													<span class="db lh-1 fs80 text-muted mb-2">Wire transfer will be sent through selected API Connector</span>
													<Dropdown
														placeholder="Select App"
														items={$PaymentsInterface.objects.apps.filter((i) => i.exchangeID == 3 && !i.bankID)}
														itemsConstructor="text:name,value:id"
														bind:selectedValue={$PaymentsInterface.objects.withdrawAppID} />
												</div>
											{/if}

											{#if $NewProfile.type == 1}
												<div class="col-12">
													<Label text="Limit" />
													<div class="d-flex flex-row gap-1">
														<Dropdown
															className={$PaymentsInterface.ui.profileLimitType === 0 ? '' : 'w25 mw35'}
															items={[
																{ text: 'No Limit', value: 0 },
																{ text: 'Weekly', value: 1 },
																{ text: 'Monthly', value: 2 },
															]}
															bind:selectedValue={$PaymentsInterface.ui.profileLimitType} />

														{#if $PaymentsInterface.ui.profileLimitType == 1}
															<Input bind:value={$NewProfile.fiatLimit7Day} format="currency" className="flex-1" autoFocus />
														{:else if $PaymentsInterface.ui.profileLimitType == 2}
															<Input bind:value={$NewProfile.fiatLimit30Day} format="currency" className="flex-1" autoFocus />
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
													bind:selectedValue={$NewProfile.Anonymous} />
											</div>

											{#if $NewProfile.type == 1}
												<div class="col-6">
													<Label text="Split Transfers" />
													<Input bind:value={$NewProfile.exchangeSplit} />
												</div>
												<div class="col-6">
													<Label text="Split Delay (seconds)" />
													<Input bind:value={$NewProfile.exchangeDelay} />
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
									on:select={() => payments.navigate(true)}>
									{#each $PaymentsInterface.recipient.data.recipients[0].profiles as profile}
										<Ticket value={profile.id} selectable group={$PaymentsInterface.recipient.id} bind:groupSelectedValue={$PaymentsInterface.profile.id}>
											<div class="d-flex gap-2 align-items-center">
												<!-- BANK ACCOUNT PROFILE-->
												{#if profile.type == 5}
													<div class="acc_i_c br-100 d-flex align-items-center justify-content-center" style="width:35px; height:35px;">
														<SvgIcon icon="app/bank" size={16} />
													</div>
													<div class="overflow-h">
														<span class="db fs70 lh-1 text-muted">
															Bank Account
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
												{/if}
												<div class="d-flex ms-auto align-items-center justify-content-center gap-1">
													<span data-tip="Edit Profile" class="c-p lh-1" on:click|preventDefault|stopPropagation={() => payments.wizardEditProfile(profile)}>
														<SvgIcon icon="pencil-square-o" size={18} />
													</span>
													<span data-tip="Remove Profile" class="c-p lh-1" on:click|preventDefault|stopPropagation={() => payments.wizardRemoveProfile(profile)}>
														<SvgIcon icon="trash-o" size={18} className="text-danger" />
													</span>
												</div>
											</div>
										</Ticket>
									{/each}
									<!-- BANK PROFILE -->
									<!-- {#if $PaymentsInterface.recipient.data.recipients[0].bankAccountNum}
                                        <Ticket
                                            value={$PaymentsInterface.recipient.data.recipients[0].bankAccountNum}
                                            selectable
                                            disabled={isProduction}
                                            group={$PaymentsInterface.recipient.id}
                                            bind:groupSelectedValue={$PaymentsInterface.profile.id}>
                                            <div class="d-flex gap-2 align-items-center">
                                                <div class="acc_i_c br-100 d-flex align-items-center justify-content-center" style="width:35px; height:35px;">
                                                    <SvgIcon icon="app/bank" size={16} />
                                                </div>
                                                <div class="overflow-h">
                                                    <span class="db fs70 lh-1 text-muted">
                                                        Bank Account
                                                        {#if $PaymentsInterface.recipient.data.recipients[0].bankCurrency}({$PaymentsInterface.recipient.data.recipients[0].bankCurrency}){/if}
                                                    </span>
                                                    <span class="db fs110 lh-1 mb-1 text-break">{$PaymentsInterface.recipient.data.recipients[0].bankAccountNum}</span>
                                                    <span class="db fs85 lh-1 nowrap"
                                                        >{$PaymentsInterface.recipient.data.recipients[0].bankFirstName} {$PaymentsInterface.recipient.data.recipients[0].bankLastName}</span>
                                                </div>
                                                <div class="d-flex ms-auto align-items-center">
                                                    <span
                                                        data-tip="Edit Bank Information"
                                                        class="c-p"
                                                        on:click|preventDefault|stopPropagation={() => payments.recipientEdit($PaymentsInterface.recipient.id, true)}>
                                                        <SvgIcon icon="pencil-square-o" size={18} />
                                                    </span>
                                                    <span
                                                        data-tip="Remove Profile"
                                                        class="c-p"
                                                        on:click|preventDefault|stopPropagation={() => payments.wizardRemoveBank($PaymentsInterface.recipient.data.recipients[0])}>
                                                        <SvgIcon icon="trash-o" size={18} className="text-danger" />
                                                    </span>
                                                </div>
                                            </div>
                                        </Ticket>
                                    {/if} -->
								</TicketsGroup>
							{/if}
						{:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
							<Input label="Wallet Address *" required clearValueOnDisable bind:value={$PaymentsInterface.ui.dynamicWalletAddress} />
						{/if}
						{#if !$PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile && !$PaymentsInterface.ui.enterDynamicWalletAddress}
							<Button
								text={$PaymentsInterface.ui.newProfile ? 'Select Existing Destintation' : 'Change Destination'}
								kind="default"
								icon={$PaymentsInterface.ui.newProfile ? 'arrow-left' : 'add-plus'}
								iconSize={20}
								className="w100 mt-3"
								size="xl"
								onClick={() => {
									$PaymentsInterface.profile.id = undefined;
									$PaymentsInterface.profile.data = undefined;
									$PaymentsInterface.ui.newProfile = !$PaymentsInterface.ui.newProfile;
									$PaymentsInterface.ui.selectDestination = false;
									payments.resetNewProfile();
								}} />
						{/if}
					</div>
				{/if}
			{:else if $PaymentsInterface.ui.wizardStep == 3}
				<AmountScreen {PaymentsInterface} {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 4}
				<Estimates {PaymentsInterface} {payments} />
			{/if}
		{:else}
			<div class="col-12">
				<SvgIcon icon="animated-success" size={90} className="AlignCenter" />
				<h4 class="mt-3 mb-4 AlignCenter">Payment Successful</h4>

				<div class="AlignCenter mb-4">
					<Label text="Recipient Information" className="AlignCenter m0" />
					<span class="fs110 t-6 db w100 text-center">{$PaymentsInterface.recipient.data.recipients[0].name}</span>
					{#if $PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}
						<span class="fs85 t-6 db w100 text-center">{$PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}</span>
					{/if}
				</div>

				{#if $PaymentsInterface.objects.transactionConfirmationData.transferEstimate}
					<div class="mb-5 AlignCenter">
						<Label text="Total Amount" className="AlignCenter m0" />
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
						onClick={() => window.open(`/transactions?id=${$PaymentsInterface.objects.transactionConfirmationData.sourcewallet}`, '_blank')} />
					{#if $PaymentsInterface.objects.transactionConfirmationData.blockchain}
						<Button
							text="Blockhain Activity"
							kind="default"
							className="round btn-w2"
							size="sm"
							onClick={() => window.open($PaymentsInterface.objects.transactionConfirmationData.blockchain, '_blank')} />
					{/if}
				</div>
			</div>
		{/if}
	</div>
</Boundary>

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

	.wiz_transfer_estimate_ft {
		border: 1px solid var(--border-color);
		border-radius: 25px;
		width: 100%;
		max-width: 90%;
	}

	.wiz_t_estimate_tbl td {
		padding: 3px;
	}
</style>
