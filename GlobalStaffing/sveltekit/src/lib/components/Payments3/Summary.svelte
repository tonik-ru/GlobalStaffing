<script lang="ts">
	import { eExchangeProviderType, eDestinationTypes, eProfileSegments } from '$services/misc/types';
	import { PaymentsStore, eWizardType, NewProfile, PaymentsUIMicroStore, Payments } from './services';
	import { convertSlippageToAmount } from './Components/RouteSettings.svelte';
	import { FormatString } from '$services/utilities/format';
	import RouteSettings from './Components/RouteSettings.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$elements/Button.svelte';
	import DeFiBadge from '$components/Dashboard/components/DeFiBadge.svelte';
	import Note from '$components/elements/Note.svelte';
	import { scale } from 'svelte/transition';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';
	import WalletSafeCheck from './Components/WalletSafeCheck.svelte';

	export let className: string = '';
	export let device: 'mobile' | 'desktop' = 'desktop';
	export let height: number = 100;
	export let reference: HTMLElement | null = null;

	const PaymentsService = new Payments();

	$: isBankWithdraw =
		($PaymentsStore.transaction._profile?.type == eDestinationTypes.Exchange && $PaymentsStore.transaction._profile?.segment == eProfileSegments.Bank) ||
		$PaymentsStore.transaction._profile?.type == eDestinationTypes.SpritzBank;

	$: hasEstimate =
		$PaymentsStore.estimate &&
		$PaymentsStore.transaction.fromAmount !== null &&
		$PaymentsStore.transaction.fromAmount > 0 &&
		$PaymentsStore.estimate.estimateID &&
		!$PaymentsStore.estimate._loading &&
		$PaymentsStore.ui.wizardType !== eWizardType.Invoices; // invoices don't show estimate
</script>

<div id="paymentsSummaryWrap" bind:this={reference} class="flex w-full! flex-1 flex-col gap-6 {className}" bind:clientHeight={height} {...$$restProps}>
	<div id="paymentsSummary" class="b-r relative flex w-full! flex-col gap-2 {device == 'desktop' ? 'ss bg-frame' : 'shadow-ticket bg-blur'}">
		{#if $PaymentsStore.estimate?._key}
			<div class="flex flex-col gap-2 pb-2 {device == 'desktop' ? 'p-5' : 'p-4'}">
				<div class="flex flex-row items-start gap-2">
					<span class="t-6 lh-sm mb-2 p-0">Sending</span>
					{#if $PaymentsStore.transaction._fromAccount?.autoReplenish}
						<div class="ms-auto">
							<DeFiBadge />
						</div>
					{/if}
				</div>

				<div class="flex flex-row items-start gap-1.5">
					{#if $PaymentsStore.estimate?.CoinFrom?.coinCode}
						<div class="flex flex-row items-start gap-1.5 self-start">
							<SvgIcon size={18} showCoinCode={false} coinCode={$PaymentsStore.estimate?.CoinFrom?.coinCode} />
						</div>
					{/if}
					<span class="flex flex-col pt-0">
						<span class="fs90 lh-sm wb-all">{$PaymentsStore.transaction._fromAccount?.displayName}</span>
						{#if $PaymentsStore.estimate?.CoinFrom?.coinCode && $PaymentsStore.estimate?.CoinFrom?.network}
							<span class="fs70 lh-md">{$PaymentsStore.estimate?.CoinFrom?.coinCode} - Network: {$PaymentsStore.estimate?.CoinFrom?.network}</span>
						{/if}
					</span>

					<div class="wb-word ms-auto flex flex-col text-right" style="min-width:100px;">
						<span class="fs100 t-6 lh-sm">
							{FormatString.Currency($PaymentsStore.estimate?.fromAmount ?? 0, {
								currency: $PaymentsStore.estimate?.CoinFrom?.coinCode,
								forceCrypto: true
							})}
						</span>
						{#if $PaymentsStore.transaction.direction === 1}
							<span class="fs90">≈{FormatString.Currency($PaymentsStore.estimate?.fromAmountFiatTotal ?? 0)}</span>
						{/if}

						<span class="fs75 lh-md">
							Fee: ≈{FormatString.Currency($PaymentsStore.estimate?.fromFeesFiat ?? 0)}
						</span>
					</div>
				</div>
			</div>

			<hr class="mt-1 mb-1 p-0" />

			<div class="flex flex-col gap-2 pt-2 {device == 'desktop' ? 'p-5' : 'p-4'}">
				<div class="flex flex-row items-start gap-2">
					<span class="t-6 lh-sm mb-2 p-0">Receiving</span>
					{#if $PaymentsStore.transaction._fromAccount?.autoReplenish}
						<div class="ms-auto">
							<DeFiBadge />
						</div>
					{/if}
				</div>
				{#if $PaymentsStore.estimate}
					<div class="flex flex-row items-start gap-1.5">
						{#if $PaymentsStore.ui.wizardType == 0}
							{#if $PaymentsStore.estimate?.CoinTo?.coinCode}
								<div class="flex flex-row items-start gap-1.5 self-start">
									<SvgIcon size={18} showCoinCode={false} coinCode={$PaymentsStore.estimate.CoinTo?.coinCode} />
								</div>
							{/if}
							<span class="t-5 flex flex-col">
								<span class="fs90 lh-sm wb-all">{$PaymentsStore.transaction._toAccount?.displayName}</span>
								{#if $PaymentsStore.estimate?.CoinTo?.coinCode && $PaymentsStore.estimate?.CoinTo?.network}
									<span class="fs70 lh-md">{$PaymentsStore.estimate.CoinTo?.coinCode} - Network: {$PaymentsStore.estimate.CoinTo?.network}</span>
								{/if}
							</span>
							<div class="wb-word ms-auto flex flex-col text-right" style="min-width:100px;">
								<span class="fs100 t-6 lh-sm wb-word">
									{FormatString.Currency($PaymentsStore.estimate.toAmount ?? 0, {
										currency: $PaymentsStore.estimate.CoinTo?.coinCode,
										forceCrypto: true
									})}
								</span>
								<span class="fs90">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiatTotal ?? 0)}</span>

								<span class="fs75 lh-md" style="margin-top:2px;">
									Fee: ≈{FormatString.Currency($PaymentsStore.estimate.toFees ?? 0)}
									{#if $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.Defi}
										<Button
											icon="refresh"
											size="xxxs"
											kind="default round"
											tip="Refresh Estimate"
											iconSize={8}
											className="p-0 mt--1"
											style="height:15px;"
											onClick={async () => {
												await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false });
												convertSlippageToAmount;
											}}
										/>
									{/if}
								</span>
							</div>
						{:else if $PaymentsStore.ui.wizardType === eWizardType.Pay || $PaymentsStore.ui.wizardType == eWizardType.Invoices}
							<div class="flex flex-1 flex-col items-start gap-2">
								<span class="fs90 lh-md t-5 flex flex-row items-start gap-1.5"
									><SvgIcon icon="outline/users" size={12} /><span class="text-break lh-sm relative" style="margin-left:2px; margin-top:-1px; ">
										{#if $PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
											{$PaymentsStore.transaction._profile?.name ?? 'Quick Pay'}
										{:else}
											{$PaymentsStore.recipient.name}
										{/if}
									</span></span
								>
								<div class="flex flex-row items-start gap-1.5">
									{#if isBankWithdraw}
										<div class="flex flex-row items-start gap-21 self-start">
											<SvgIcon size={16} icon="bank" />
										</div>
									{:else if $PaymentsStore.ui.settings.isSpritz}
										<div class="flex flex-row items-start gap-2 self-start">
											<SvgIcon size={16} icon="bank" />
										</div>
									{:else}
										<div class="flex flex-row items-start gap-2 self-start">
											<SvgIcon size={16} showCoinCode={false} coinCode={$PaymentsStore.transaction._profile?.toCoinCode} />
										</div>
									{/if}

									<span class="t-5 flex flex-col gap-0">
										{#if $PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
											<span class="fs90 lh-sm wb-all pb-1">{$PaymentsStore.transaction._profile?.toCoinCode}</span>
											{#if $PaymentsStore.transaction._profile?.toAddress}
												<span class="fs90 lh-md t-5 flex flex-row items-center gap-1"
													><WalletAddress
														shorten
														iconSize={10}
														className="ms-0"
														componentClass="lh-1 p-0 fs100 bg-none"
														address={$PaymentsStore.transaction._profile?.toAddress}
														coinCode={$PaymentsStore.estimate.CoinTo?.coinCode}
														network={$PaymentsStore.estimate.CoinTo?.network}
													/>{#if $PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														<WalletSafeCheck
															minimal
															className="ms-1"
															address={$PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														/>
													{/if}</span
												>
											{/if}
										{:else if $PaymentsStore.transaction?._profile?.name}
											<span class="fs90 lh-sm wb-all pb-1">{$PaymentsStore.transaction._profile.name}</span>
											{#if $PaymentsStore.ui.settings.paymentWizard.dynamicAddress && $NewProfile.toAddress}
												<span class="fs90 lh-md t-5 flex flex-row items-center gap-1"
													><WalletAddress
														shorten
														iconSize={10}
														className="ms-0"
														componentClass="lh-1 p-0 fs100 bg-none"
														address={$NewProfile.toAddress}
														coinCode={$PaymentsStore.estimate.CoinTo?.coinCode}
														network={$PaymentsStore.estimate.CoinTo?.network}
													/>{#if $PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														<WalletSafeCheck
															minimal
															className="ms-1"
															address={$PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														/>
													{/if}</span
												>
											{:else}
												<span class="fs90 lh-md t-5 flex flex-row items-center gap-1" style="min-height:18px;"
													><WalletAddress
														shorten
														iconSize={10}
														className="ms-0"
														componentClass="lh-md p-0 fs100 bg-none t-6"
														address={$PaymentsStore.transaction?._profile?.toAddress}
														coinCode={$PaymentsStore.estimate.CoinTo?.coinCode ?? ''}
														network={$PaymentsStore.estimate.CoinTo?.network ?? ''}
													/>{#if $PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														<WalletSafeCheck
															minimal
															className="ms-1"
															address={$PaymentsStore.transaction._profile?.toAddress || $PaymentsStore.transaction?._profile?.toAddress || $NewProfile.toAddress}
														/>
													{/if}</span
												>
											{/if}
										{/if}

										<span class="fs70 lh-sm">{$PaymentsStore.estimate.CoinTo?.coinCode} - Network: {$PaymentsStore.estimate.CoinTo?.network}</span>
									</span>
								</div>
							</div>
							<div class="wb-word ms-auto flex flex-col text-right">
								<span class="fs100 t-6 lh-sm wb-word">
									{FormatString.Currency($PaymentsStore.estimate.toAmount, {
										currency: $PaymentsStore.estimate.CoinTo?.coinCode,
										forceCrypto: true
									})}
								</span>
								<span class="fs90">≈{FormatString.Currency($PaymentsStore.estimate.toAmountFiatTotal)}</span>

								<span class="fs75 lh-md" style="margin-top:2px;">
									Fee: ≈{FormatString.Currency($PaymentsStore.estimate.toFees)}
									{#if $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.Defi}
										<Button
											icon="refresh"
											size="xxxs"
											kind="default round"
											tip="Refresh Estimate"
											iconSize={8}
											className="p-0 mt--1"
											style="height:15px;"
											onClick={async () => {
												await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false });
												convertSlippageToAmount;
											}}
										/>
									{/if}
								</span>
							</div>
						{/if}
					</div>
				{/if}
			</div>
		{:else if $PaymentsStore.estimate?._loading}
			{#if $PaymentsUIMicroStore.estimateLongLoadMessageShown}
				<div id="estimlonglmsg" class="bg-blur b-r t-5 fs85 ns flex flex-col items-center gap-1 overflow-hidden px-2 py-3 text-center" style="border: 1px solid #c7c7c761;">
					<RainbowLoader className="absolute top-0 z1" opacity={0.25} height={150} style="top:-10px; opacity:0.1;" />
					<span class="fs90 z2 t-6">Estimation is taking a bit longer. Please hold on.</span>
				</div>
			{/if}
			<div id="paymentsSummaryLoading" class="ns flex w-full! flex-col items-start gap-1">
				<div class="flex flex-col items-start gap-2 {device == 'desktop' ? 'p-5' : 'p-4'}">
					<span class="t-6 lh-sm mb-2 p-0">Sending</span>
					<ContentLoader height="15" width="150" />
					<ContentLoader height="15" width="80" />
				</div>
				<hr class="mt-2 mb-1 w-full! p-0" />
				<div class="flex flex-col items-start gap-2 {device == 'desktop' ? 'p-5' : 'p-4'}">
					<span class="t-6 lh-sm mb-2 p-0">Receiving</span>
					<ContentLoader height="15" width="150" />
					<ContentLoader height="15" width="80" />
				</div>
			</div>
		{:else if device === 'desktop'}
			<div in:scale={{ start: 0.99 }} class="ns flex w-full! flex-col items-start gap-1">
				{#if $PaymentsStore.ui.wizardType === eWizardType.Transfer}
					<span class="t-6 lh-sm fs110 mb-0 flex w-full! items-center justify-between gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} pb-2">
						Transfer from Wallet to Wallet
						<SvgIcon icon="exchange" size={16} />
					</span>
					<div class="flex flex-col gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} fs95 t-4 pt-3">
						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction._fromAccount?.id}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>
						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction._toAccount?.id}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your destination wallet</span>
						</span>
						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction.fromAmount && $PaymentsStore.transaction.fromAmount > 0}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">3</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
						</span>
						<hr class="mt-2 mb-1 w-full! p-0" />
						<Note
							kind="info"
							showBackground={false}
							iconSize={15}
							title="Receive Exact Amount Setting"
							text="Enable Receive Exact Amount to guarantee the exact amount received."
							className="fs95 mt-3"
						/>
					</div>
				{:else if $PaymentsStore.ui.wizardType === eWizardType.Pay}
					<span class="t-6 lh-sm fs110 mb-0 flex w-full! items-center justify-between gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} pb-2">
						Pay to Recipient
						<SvgIcon icon="bolt" size={16} />
					</span>
					<div class="flex flex-col gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} fs95 t-4 pt-3">
						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction.fromAccountID}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>
						{#if !$PaymentsStore.ui.settings.paymentWizard.ignoreRecipient}
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $PaymentsStore.recipient?.id}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select recipient</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $PaymentsStore.transaction.toProfileID}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination</span>
							</span>
							{#if $PaymentsStore.ui.settings.paymentWizard.dynamicAddress}
								<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
									{#if $NewProfile.toAddress}
										<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
									{:else}
										<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">4</span>
									{/if}
									<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Wallet Address</span>
								</span>
							{/if}
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $PaymentsStore.transaction.fromAmount && $PaymentsStore.transaction.fromAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">
										{$PaymentsStore.ui.settings.paymentWizard.dynamicAddress ? 5 : 4}
									</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
							</span>
						{:else if !$PaymentsStore.ui.settings.paymentWizard.dynamicAddress}
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $NewProfile.toCoinCode}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select receiving coin</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $NewProfile.preferredNetwork}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select receiving network</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $NewProfile.toAddress}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">4</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter recipient's wallet details</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $NewProfile.name}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">4</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Destination name</span>
							</span>
							<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
								{#if $PaymentsStore.transaction.fromAmount && $PaymentsStore.transaction.fromAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">5</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
							</span>
						{/if}
						<hr class="mt-2 mb-1 w-full! p-0" />
						<Note
							kind="info"
							showBackground={false}
							iconSize={15}
							title="Receive Exact Amount Setting"
							text="Enable Receive Exact Amount to guarantee the exact amount received."
							className="fs95 mt-3"
						/>
					</div>
				{:else if $PaymentsStore.ui.wizardType === eWizardType.Invoices}
					<span class="t-6 lh-sm fs110 mb-0 flex w-full! items-center justify-between gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} pb-2">
						Pay an Invoice
						<SvgIcon icon="outline/invoice" size={16} />
					</span>
					<div class="flex flex-col gap-1 {device == 'desktop' ? 'p-5' : 'p-4'} fs95 t-4 pt-3">
						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction.fromAccountID}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>

						<span class="lh-sm mb-1 flex items-start justify-start gap-2 p-0">
							{#if $PaymentsStore.transaction.invoicePublicURL}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 br-100 fs90 t-6 text-neutral bg-default flex items-center justify-center" style="width:20px; height:20px;">2</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select an Invoice</span>
						</span>
						<hr class="mt-2 mb-1 w-full! p-0" />
						<Note
							kind="info"
							showBackground={false}
							iconSize={15}
							title="Invoice Amount"
							text="Sending amount is adjusted automatically to ensure the invoice is paid in full."
							className="fs95 mt-3"
						/>
					</div>
				{/if}
			</div>
		{/if}
	</div>

	<div id="paymentsSummary" class="flex w-full! flex-col gap-2 p-0">
		<RouteSettings />
	</div>

	<div id="paymentsSummaryError" class="mt-auto flex w-full! flex-col gap-1 p-0">
		<div class="flex w-full! flex-col gap-2 p-0">
			{#if ($PaymentsStore.estimate?.fromAmount && $PaymentsStore.transaction._fromAccount?.coins?.[0] && $PaymentsStore.estimate.fromAmount > $PaymentsStore.transaction._fromAccount.coins[0].balanceCoin) || ($PaymentsStore.ui.wizardType === eWizardType.Invoices && $PaymentsStore.invoices.selectedInvoice && $PaymentsStore.invoices.selectedInvoice.totalValue - $PaymentsStore.invoices.selectedInvoice.totalPaid > $PaymentsStore.transaction._fromAccount?.balanceFiat)}
				<span class="fs90 lh-sm wb-all">Insufficient Funds</span>
				<span class="fs70 lh-md">The selected source wallet does not have enough funds to complete the transaction.</span>
			{/if}
			<!-- {#if $PaymentsStore.ui.settings.isSpritz || $PaymentsStore.recipient?.tag === 'spritz'}
				<span class="fs90 lh-sm wb-all">Spritz Currency Not Supported</span>
				<span class="fs70 lh-md">Please use <Link text="legacy payment" href="/pay" /> for Spritz transactions.</span>
			{/if} -->
		</div>
	</div>
</div>

<style>
	#estimlonglmsg {
		position: absolute;
		width: 88%;
		left: 6%;
		top: 50%;
		transform: translate(0, -77%);
		z-index: 3;
	}
	@media (min-width: 992px) {
		#paymentsSummaryLoading {
			min-height: 271px;
		}
	}
</style>
