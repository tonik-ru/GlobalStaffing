<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { onMount } from 'svelte';
	import { Dates } from '$lib/services/utilities/dates';
	import { hoverClass, device } from '$lib/services/utilities/general';
	import { getUserStorage, setUserStorage } from '$services/utilities/storage';

	import { permissions } from '$lib/services/utilities/permissions';
	import { PaymentsStore, Payments, initWizardType, NewProfile, walletDetailsListStore } from './services';
	import { eDestinationTypes, eProfileSegments } from '$services/misc/types';

	import Dropdown from '$elements/Dropdown.svelte';
	import Label from '$elements/Label.svelte';
	import Tip from '$elements/Tip.svelte';
	import Button from '$elements/Button.svelte';
	import Input from '$elements/Input.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import WalletConfig from './Components/WalletConfig.svelte';
	import WalletSafeCheck from './Components/WalletSafeCheck.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
	import WalletDetailsModal from './Components/WalletDetailsModal.svelte';
	const PaymentsService = new Payments();
	let isMounted = false;

	$: recipientsSortType = getUserStorage('recipientsSortType') ?? 0;
	$: recipientsSorted =
		$PaymentsStore?.recipients
			?.filter((i) => !i._hidden && i.name !== 'Generic')
			.sort((a, b) => (recipientsSortType == 1 ? (a.lastTransactionDt < b.lastTransactionDt ? 1 : -1) : a.name < b.name ? -1 : 1)) ?? [];

	onMount(async () => {
		isMounted = true;
	});

	let walletAddrPattern: any;
	let handleWalletAddressInputLoading = false;
	const getNetworksPattern = async (getNetworks = true) => {
		walletAddrPattern = null;
		if ($PaymentsStore.transaction._profile && $PaymentsStore.transaction._profile.toCoinCode && getNetworks) {
			await PaymentsService.availableNetworks($PaymentsStore.transaction._profile.toCoinCode);
		}
		if ($PaymentsStore.uiData.availableNetworks?.length && $PaymentsStore.transaction._profile?.preferredNetwork) {
			$PaymentsStore.uiData.availableNetworks.forEach((element: any) => {
				if (element.network === $PaymentsStore.transaction._profile?.preferredNetwork) walletAddrPattern = element.regex;
			});
		}
	};
	const handleWalletAddressInputSafeCheckFast = async () => {
		if ($NewProfile.toAddress && $NewProfile._toAddressRegexMatch && $PaymentsStore.transaction?._profile) {
			$NewProfile.toCoinCode = $PaymentsStore.transaction._profile.toCoinCode;
			$NewProfile.preferredNetwork = $PaymentsStore.transaction._profile.preferredNetwork;
			PaymentsService.recipientDestinationSafeCheck();
		}
	};

	let walletInputTimeout: NodeJS.Timeout | null = null;
	const handleWalletInput = async () => {
		if (walletInputTimeout) {
			clearTimeout(walletInputTimeout);
		}
		walletInputTimeout = setTimeout(async () => {
			if (!walletAddrPattern) {
				await getNetworksPattern(true);
			}
			if ($NewProfile.toAddress && $NewProfile._toAddressRegexMatch) {
				handleWalletAddressInputSafeCheckFast();
				PaymentsService.payInit();
			}
		}, 100);
	};
</script>

{#if isMounted}
	<Dropdown
		size="xl"
		search
		required
		placeholder={$PaymentsStore.accounts.fromList.length ? 'Select Source' : 'No Funded Accounts Available'}
		accounts={$PaymentsStore.accounts.fromList}
		label="Source of payment *"
		bind:selectedValue={$PaymentsStore.transaction.fromAccountID}
		disabled={!$PaymentsStore.accounts.fromList.length}
		on:select={() => PaymentsService.payInit()}
	/>

	<div class="flex flex-col gap-2">
		<div class="flex justify-between gap-1">
			{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
				<div class="flex flex-col">
					<span class="flex flex-row items-center gap-2">
						<Label text="Who are you paying? *" className="m0 p0" />
						<Tip title="Recipients" tooltip="Give a name/tag to your recipient's destination (wallet, bank etc.) in order to find transactions easier." />
					</span>
				</div>
			{:else}
				<div class="flex flex-col">
					<span class="flex flex-row items-center gap-2">
						<Label text="Recipient destination address" className="m0 p0" />
					</span>
				</div>
			{/if}

			<ToggleSwitch
				label="Quick Pay"
				size="sm"
				icon="bolt"
				iconSize={16}
				data-tip="Skip Recipient"
				className="t-5 text-neutral mt-1 {$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient ? 'text-primary' : ''}"
				bind:checked={$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
				on:change={() => {
					$PaymentsStore.ui.settings.paymentWizard.newRecipient = false;
					$PaymentsStore.recipient.name = '';
					initWizardType({ fresh: true });
				}}
			/>
		</div>

		{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
			<!-- {#if $PaymentsInterface?.recipients?.length} -->
			<div class="flex w-full! flex-row">
				<Dropdown
					items={recipientsSorted}
					placeholder="Select a recipient"
					itemsConstructor="text:name,value:id,value2:_addresses,tag:tag"
					elementClass={$PaymentsStore?.recipient?.id ? 'btr0 bbr0' : ''}
					size="xl"
					required
					search
					dropdownMinWidth={650}
					bind:selectedValue={$PaymentsStore.recipient.id}
					on:select={() => {
						PaymentsService.recipientSelect();
					}}
				>
					<svelte:fragment slot="dropdownItem" let:item>
						{#if item}
							<div class="ddCustomRecipients flex w-full! flex-row items-center justify-between gap-1 overflow-hidden" use:hoverClass>
								<div class="flex flex-col items-start gap-1 truncate overflow-hidden">
									<div class="flex flex-row items-center justify-start gap-1">
										{item.name}
										{#if item.tag || item.profilesFull.some((i) => i.type === eDestinationTypes.SpritzBank || i.type === eDestinationTypes.SpritzCard || i.type === eDestinationTypes.SpritzBill)}
											<span class="bg-default br-100 fs75 lh-1 tt-c t-5 px-2 py-1">
												{item.tag || 'Spritz'}
											</span>
										{/if}
									</div>
									<div class="fs80 flex flex-row items-center justify-start gap-1">
										{#each item.profilesFull.filter((i) => i.active && i.toCoinCode && i.toAddress) as profile}
											<span class="lh-1 flex flex-row items-center justify-start gap-1"
												><SvgIcon size={11} showCoinCode={false} coinCode={profile.toCoinCode} /> {profile.toAddress?.slice(-4) ?? ''}</span
											>
										{/each}
									</div>
									<div class="hidden">
										{JSON.stringify(item.profilesFull)}
									</div>
								</div>

								<div class="flex flex-row gap-2">
									<div class="ddRecipientsActions b-1 b-r hidden flex-row md:flex">
										<Button
											tip="Edit recipient"
											kind="transparent"
											icon="pencil-square-o"
											iconSize={12}
											size="xxs"
											onClick={(event) => {
												event?.preventDefault();
												event?.stopPropagation();
												PaymentsService.recipientEdit(item.id);
											}}
										/>
										<Button
											tip="Remove recipient"
											kind="transparent"
											icon="trash-o"
											iconSize={12}
											size="xxs"
											onClick={(event) => {
												event?.preventDefault();
												event?.stopPropagation();
												PaymentsService.recipientRemove(item.id);
											}}
										/>
									</div>
									{#if !String(item.lastTransactionDt).startsWith('000')}
										<div class="fs80 flex flex-shrink-0 flex-col gap-0 text-right" style="min-width: 0;">
											<span class="fs75 text-muted lh-sm">Last Used</span>
											<span class="fs80 lh-sm">{Dates.TimeAgo(item.lastTransactionDt)}</span>
										</div>
									{/if}
								</div>
							</div>
						{/if}
					</svelte:fragment>
					<svelte:fragment slot="searchRightSlot">
						<div class="flex flex-col items-center gap-1" style="width: 95px; min-width: 95px;">
							<span class="fs75 lh-1 text-muted t-5"> Sort By </span>
							<ToggleButton
								nav={true}
								className="w-full! zoom-09"
								buttonClass="fs80"
								size="xs"
								items={[
									{ text: 'A-Z', value: 0 },
									{ text: 'Used', value: 1 }
								]}
								bind:selectedValue={recipientsSortType}
								on:select={(e) => {
									setUserStorage('recipientsSortType', recipientsSortType);
								}}
							/>
						</div>
					</svelte:fragment>
				</Dropdown>

				{#if $permissions.recipients}
					{#if $PaymentsStore.recipient.id}
						<Button
							tip="Edit recipient"
							text=""
							kind="default wire"
							className="btl0 bbl0 bl-0 px-0"
							style="width:55px; min-width: 55px;"
							icon="pencil-square-o"
							size="xl"
							onClick={() => PaymentsService.recipientEdit($PaymentsStore.recipient.id)}
						/>
					{/if}
					{#if $device.desktop}
						<Button
							tip="Add new recipient"
							text=""
							kind={$PaymentsStore.recipients?.length ? 'default' : 'primary light'}
							style="width:55px; min-width: 55px;"
							className="px-0 ms-2"
							icon="outline/user-plus"
							iconSize={14}
							size="xl"
							onClick={() => PaymentsService.recipientNew()}
						/>
					{/if}
				{/if}
			</div>

			{#if !$device.desktop}
				<Button
					tip="Add new recipient"
					text="Add new recipient"
					kind={$PaymentsStore.recipients?.length ? 'default' : 'primary light'}
					className=""
					icon="outline/user-plus"
					iconSize={14}
					size="md"
					onClick={() => PaymentsService.recipientNew()}
				/>
			{/if}

			<div class="mt-3 flex flex-col">
				<Label text="Available destinations *" className="m0 p0" />
				<div class="mt-2 flex flex-row gap-0">
					<Dropdown
						size="xl"
						search
						required
						elementClass={$PaymentsStore.transaction.toProfileID ? 'btr0 bbr0' : ''}
						placeholder="Select recipient's destination"
						addonFlexDirection="col"
						items={$PaymentsStore.recipient?.profilesFull?.filter((i) => i.active) ?? []}
						itemAddonSubText="toAddress"
						itemAddonSubTextClass="truncate"
						itemSvgCoinCodeKey="toCoinCode"
						itemsConstructor="text:name,value:id,value2:toAddress,tag:tag"
						dropdownMinWidth={650}
						allowInitialRun
						bind:selectedValue={$PaymentsStore.transaction.toProfileID}
						on:select={async () => {
							await PaymentsService.payInit();
							if ($PaymentsStore.ui.settings.paymentWizard.dynamicAddress) {
								await getNetworksPattern(true);
							}
						}}
					>
						<svelte:fragment slot="dropdownItem" let:item>
							{#if item}
								<div class="ddCustomRecipients flex flex-row items-center gap-2">
									<div class="flex flex-row items-center gap-2 py-1">
										<div class="relative flex flex-row items-center gap-1">
											{#if item?.segment === eProfileSegments.Bank}
												<span class="bg-default br-100 lh-md tt-c t-5 fs90 text-default flex h-[28px] w-[28px] items-center justify-center px-1 py-1">
													<SvgIcon icon="bank" size={14} />
												</span>
											{:else}
												<SvgIcon showCoinCode={false} coinCode={item?.toCoinCode} size={28} />
												{#if item?.toCoinCode !== item?.preferredNetwork}
													<span class="z2 absolute" style="top: -7px; right: -2px;">
														<SvgIcon showCoinCode={false} coinCode={item?.preferredNetwork} size={15} />
													</span>
												{/if}
											{/if}
										</div>
										<div class="flex flex-col">
											<span class="lh-sm">{item?.name || 'Unknown'}</span>
											<span class="fs80 text-neutral lh-sm truncate">
												{#if item?.toAddress}
													<div class="lh-sm flex flex-col">
														{item.toAddress}
														<span class="fs80 text-neutral">
															{#if item.preferredNetwork}
																Coin: {item.toCoinCode} - Network: {item.preferredNetwork}
															{:else}
																Coin: {item.toCoinCode}
															{/if}
														</span>
													</div>
												{:else}
													Coin: {item.toCoinCode}
													{#if item.preferredNetwork}
														- Network: {item.preferredNetwork}
													{/if}
												{/if}
												{#if item.type === eDestinationTypes.SpritzBank || item.type === eDestinationTypes.SpritzCard || item.type === eDestinationTypes.SpritzBill}
													<span class="bg-default br-100 lh-md tt-c t-5 fs90 text-default px-1 py-1"> Spritz </span>
												{/if}
												{#if item.segment === eProfileSegments.Bank}
													<span class="bg-default br-100 lh-md tt-c t-5 fs90 text-default px-1 py-1"> Bank Withdrawal </span>
												{/if}
											</span>
										</div>
									</div>

									<div class="ms-auto flex flex-row gap-2">
										<div class="ddRecipientsActions b-1 b-r hidden flex-row md:flex">
											<Button
												tip="Edit Destionation"
												kind="transparent"
												icon="pencil-square-o"
												iconSize={12}
												size="xxs"
												onClick={(event) => {
													event?.preventDefault();
													event?.stopPropagation();
													PaymentsService.recipientDestinationsEdit(item.id);
												}}
											/>
											<Button
												tip="Remove Destination"
												kind="transparent"
												icon="trash-o"
												iconSize={12}
												size="xxs"
												onClick={(event) => {
													event?.preventDefault();
													event?.stopPropagation();
													PaymentsService.recipientDestinationsRemove(item);
												}}
											/>
										</div>
										{#if !String(item.lastTransaction).startsWith('000')}
											<div class="fs80 flex flex-shrink-0 flex-col gap-0 text-right" style="min-width: 0;">
												<span class="fs75 text-muted lh-sm">Last Used</span>
												<span class="fs80 lh-sm">{Dates.TimeAgo(item.lastTransaction)}</span>
											</div>
										{/if}
									</div>
								</div>
							{/if}
						</svelte:fragment>
					</Dropdown>
					{#if $permissions.recipients && $PaymentsStore.recipient?.id}
						{#if $PaymentsStore.transaction?.toProfileID}
							<Button
								tip="Edit Destination"
								text=""
								kind="default wire"
								className="btl0 bbl0 bl-0 px-0"
								style="width:55px; min-width: 55px;"
								icon="pencil-square-o"
								size="xl"
								onClick={() => PaymentsService.recipientDestinationsEdit($PaymentsStore.transaction.toProfileID)}
							/>
						{/if}
						{#if $device.desktop}
							<Button
								tip="Manage destinations"
								text=""
								kind={$PaymentsStore.recipient?.profilesFull?.filter((i) => i.active).length ? 'default' : 'primary light'}
								style="width:55px; min-width: 55px;"
								className="px-0 ms-2"
								icon="outline/wallet-add"
								iconSize={14}
								size="xl"
								onClick={() => PaymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
							/>
						{/if}
					{/if}
				</div>
			</div>
			{#if !$device.desktop}
				<Button
					tip="Manage destinations"
					text="Manage destinations"
					kind={$PaymentsStore.recipient?.profilesFull?.filter((i) => i.active).length ? 'default' : 'primary light'}
					className=""
					icon="outline/wallet-add"
					iconSize={14}
					size="md"
					onClick={() => PaymentsService.recipientDestinationsView($PaymentsStore.recipient.id)}
				/>
			{/if}
			{#if $PaymentsStore.ui.settings.paymentWizard.dynamicAddress}
				<div class="mt-3 w-full! flex-1">
					<Label text="Wallet Address *" />
					<div class="relative flex flex-row">
						<Input
							pattern={walletAddrPattern}
							bind:valueRegexMatch={$NewProfile._toAddressRegexMatch}
							loading={handleWalletAddressInputLoading || $walletDetailsListStore?.loading}
							required
							bind:value={$NewProfile.toAddress}
							onInput={handleWalletInput}
						/>
						{#if $NewProfile.toAddress && $NewProfile._toAddressRegexMatch && $walletDetailsListStore?.list?.[$NewProfile.toAddress] && $walletDetailsListStore?.list?.[$NewProfile.toAddress].isSuccess && !handleWalletAddressInputLoading && !$walletDetailsListStore?.loading}
							<WalletSafeCheck />
						{/if}
					</div>
				</div>
			{/if}
		{:else}
			<div class="flex w-full! flex-1 flex-col gap-6" style="min-width: 0;">
				<WalletConfig mode="quickpay" />
			</div>
		{/if}
	</div>
	<WalletDetailsModal />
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
		:global(.ddRecipientsActions) {
			opacity: 0 !important;
		}
		:global(.ddCustomRecipients:hover .ddRecipientsActions) {
			opacity: 1 !important;
		}
	}
</style>
