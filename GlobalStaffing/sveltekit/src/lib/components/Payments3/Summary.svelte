<script lang="ts">
	import { eExchangeProviderType, eDestinationTypes, eProfileSegments } from '$services/misc/types';
	import { PaymentsInterface, eWizardType, NewProfile, PaymentsUIMicro } from './services';
	import { convertSlippageToAmount } from './Components/RouteSettings.svelte';
	import { FormatString } from '$services/utilities/format';
	import Dropdown from '$elements/Dropdown.svelte';
	import Input from '$elements/Input.svelte';
	import RouteSettings from './Components/RouteSettings.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$elements/Button.svelte';
	import DeFiBadge from '$components/Dashboard/components/DeFiBadge.svelte';
	import Tip from '$elements/Tip.svelte';
	import Note from '$components/elements/Note.svelte';
	import { scale } from 'svelte/transition';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';
	import RainbowLoader from '$components/loaders/RainbowLoader.svelte';

	export let className: string = '';
	export let device: 'mobile' | 'desktop' = 'desktop';
	export let height: number = 100;
	export let reference: HTMLElement | null = null;

	$: isBankWithdraw =
		($PaymentsInterface.transaction._profile?.type == eDestinationTypes.Exchange && $PaymentsInterface.transaction._profile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface.transaction._profile?.type == eDestinationTypes.SpritzBank);

	$: hasEstimate = $PaymentsInterface.estimate && $PaymentsInterface.estimate.estimateID && !$PaymentsInterface.estimate._loading && $PaymentsInterface.ui.wizardType !== eWizardType.Invoices; // invoices don't show estimate
</script>

<!-- <h6 class="fs110 m-0 p-0">Transfer Estimates</h6> -->

<div id="paymentsSummaryWrap" bind:this={reference} class="d-flex flex-column gap-4 w100 flex-1 {className}" bind:clientHeight={height} {...$$restProps}>
	<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 b-r p-r {device == 'desktop' ? 'ss bg-frame-alt' : 'shadow-ticket bg-blur'}">
		{#if hasEstimate}
			<div class="d-flex flex-column gap-2 pb-2 {device == 'desktop' ? 'p-4' : 'p-4'}">
				<div class="d-flex flex-row gap-2 ai-s">
					<span class="t-6 lh-sm mb-2 p-0">Sending</span>
					{#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
						<div class="ms-auto">
							<DeFiBadge />
						</div>
					{/if}
				</div>

				<div class="d-flex flex-row gap-2 ai-s">
					<div class="d-flex flex-row gap-2 ai-s align-self-start">
						<SvgIcon size={20} showCoinCode={false} coinCode={$PaymentsInterface.estimate?.CoinFrom?.coinCode} />
					</div>
					<span class="d-flex flex-column pt-0">
						<span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._fromAccount?.displayName}</span>
						<span class="fs70 lh-md">Network: {$PaymentsInterface.estimate?.CoinFrom?.network}</span>
					</span>

					<div class="d-flex flex-column ms-auto text-end nowrap">
						<span class="fs100 t-6 lh-sm">
							{FormatString.Currency($PaymentsInterface.estimate?.fromAmount, {
								currency: $PaymentsInterface.estimate?.CoinFrom?.coinCode,
								forceCrypto: true
							})}
						</span>
						{#if $PaymentsInterface.transaction.direction === 1}
							<span class="fs90">~{FormatString.Currency($PaymentsInterface.estimate?.fromAmountFiatTotal)}</span>
						{/if}

						<span class="fs75 lh-md">
							Fee: ~{FormatString.Currency($PaymentsInterface.estimate?.fromFeesFiat)}
						</span>
					</div>
				</div>
			</div>

			<hr class="mb-2 mt-2 p-0" />

			<div class="d-flex flex-column gap-2 pt-2 {device == 'desktop' ? 'p-4' : 'p-4'}">
				<div class="d-flex flex-row gap-2 ai-s">
					<span class="t-6 lh-sm mb-2 p-0">Receiving</span>
					{#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
						<div class="ms-auto">
							<DeFiBadge />
						</div>
					{/if}
				</div>
				{#if $PaymentsInterface.estimate}
					<div class="d-flex flex-row gap-2 ai-s">
						{#if $PaymentsInterface.ui.wizardType == 0}
							<div class="d-flex flex-row gap-2 ai-s align-self-start">
								<SvgIcon size={20} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} />
							</div>
							<span class="d-flex flex-column">
								<span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._toAccount?.displayName}</span>
								<span class="fs70 lh-md">Network: {$PaymentsInterface.estimate.CoinTo?.network}</span>
							</span>
							<div class="d-flex flex-column ms-auto text-end nowrap">
								<span class="fs100 t-6 lh-sm">
									{FormatString.Currency($PaymentsInterface.estimate.toAmount, {
										currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
										forceCrypto: true
									})}
								</span>
								<span class="fs90">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</span>

								<span class="fs75 lh-md" style="margin-top:2px;">
									Fee: ~{FormatString.Currency($PaymentsInterface.estimate.toFees)}
									{#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
										<Button
											icon="refresh"
											size="xxxs"
											kind="default round"
											tip="Refresh Estimate"
											iconSize={8}
											className="p-0 mt--1"
											style="height:15px;"
											onClick={async () => {
												await $PaymentsInterface.estimateAmountWithLoader(true);
												convertSlippageToAmount;
											}}
										/>
									{/if}
								</span>
							</div>
						{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay || $PaymentsInterface.ui.wizardType == eWizardType.Invoices}
							<div class="d-flex flex-column gap-2 ai-s flex-1">
								<span class="fs90 lh-md t-5 d-flex flex-row gap-2 ai-s"
									><SvgIcon icon="outline/users" size={14} /><span class="text-break p-r lh-sm" style="margin-left:2px; ">{$PaymentsInterface.recipient.name}</span></span
								>
								<div class="d-flex flex-row gap-2 ai-s">
									{#if isBankWithdraw}
										<div class="d-flex flex-row gap-21 ai-s align-self-start">
											<SvgIcon size={16} icon="bank" />
										</div>
									{:else if $PaymentsInterface.ui.settings.isSpritz}
										<div class="d-flex flex-row gap-2 ai-s align-self-start">
											<SvgIcon size={16} icon="bank" />
										</div>
									{:else}
										<div class="d-flex flex-row gap-2 ai-s align-self-start">
											<SvgIcon size={16} showCoinCode={false} coinCode={$PaymentsInterface.transaction._profile?.toCoinCode} />
										</div>
									{/if}

									<span class="d-flex flex-column gap-1">
										{#if $PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
											<span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._profile?.toCoinCode}</span>
											{#if $PaymentsInterface.transaction._profile?.toAddress}
												<span class="fs90 lh-md d-flex flex-row gap-1 ai-c t-5"
													><WalletAddress
														shorten
														iconSize={10}
														className="ms-0"
														componentClass="lh-1 p-0 fs100 bg-none"
														address={$PaymentsInterface.transaction._profile?.toAddress}
														coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode}
														network={$PaymentsInterface.estimate.CoinTo?.network}
													/></span
												>
											{/if}
										{:else if $PaymentsInterface.transaction?._profile?.name}
											<span class="fs90 lh-sm wb-all">{$PaymentsInterface.transaction._profile.name}</span>
											{#if $PaymentsInterface.ui.settings.paymentWizard.dynamicAddress && $NewProfile.toAddress}
												<span class="fs90 lh-md d-flex flex-row gap-1 ai-c t-5"
													><WalletAddress
														shorten
														iconSize={10}
														className="ms-0"
														componentClass="lh-1 p-0 fs100 bg-none"
														address={$NewProfile.toAddress}
														coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode}
														network={$PaymentsInterface.estimate.CoinTo?.network}
													/></span
												>
											{/if}
										{/if}
										<span class="fs70 lh-md">Network: {$PaymentsInterface.estimate.CoinTo?.network}</span>
									</span>
								</div>
							</div>
							<div class="d-flex flex-column ms-auto text-end nowrap">
								<span class="fs100 t-6 lh-sm">
									{FormatString.Currency($PaymentsInterface.estimate.toAmount, {
										currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
										forceCrypto: true
									})}
								</span>
								<span class="fs90">~{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</span>

								<span class="fs75 lh-md" style="margin-top:2px;">
									Fee: ~{FormatString.Currency($PaymentsInterface.estimate.toFees)}
									{#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
										<Button
											icon="refresh"
											size="xxxs"
											kind="default round"
											tip="Refresh Estimate"
											iconSize={8}
											className="p-0 mt--1"
											style="height:15px;"
											onClick={async () => {
												await $PaymentsInterface.estimateAmountWithLoader(true);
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
		{:else if $PaymentsInterface.estimate?._loading}
			{#if $PaymentsUIMicro.estimateLongLoadMessageShown}
				<div id="estimlonglmsg" class="d-flex flex-column gap-1 ai-c text-center bg-blur px-2 py-3 b-r t-5 fs85 overflow-hidden ns" style="border: 1px solid #c7c7c761;">
					<RainbowLoader className="p-a top-0 z1" height={50} style="top:-10px; opacity:0.2;" />
					<span class="fs90 z2 t-6">Estimation is taking a bit longer. Please hold on.</span>
				</div>
			{/if}
			<div id="paymentsSummaryLoading" class="d-flex flex-column gap-1 ai-s w100 ns">
				<div class="d-flex flex-column gap-2 ai-s p-4">
					<span class="t-6 lh-sm mb-2 p-0">Sending</span>
					<ContentLoader height="15" width="150" />
					<ContentLoader height="15" width="80" />
				</div>
				<hr class="mb-2 mt-2 p-0 w100" />
				<div class="d-flex flex-column gap-2 ai-s p-4">
					<span class="t-6 lh-sm mb-2 p-0">Receiving</span>
					<ContentLoader height="15" width="150" />
					<ContentLoader height="15" width="80" />
				</div>
			</div>
		{:else if device === 'desktop'}
			<div in:scale={{ start: 0.99 }} class="d-flex flex-column gap-1 ai-s w100 ns">
				{#if $PaymentsInterface.ui.wizardType === eWizardType.Transfer}
					<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 pb-2">
						Transfer from Wallet to Wallet
						<SvgIcon icon="exchange" size={16} />
					</span>
					<div class="d-flex flex-column gap-1 p-4 pt-3 fs95 t-4">
						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction._fromAccount?.id}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>
						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction._toAccount?.id}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your destination wallet</span>
						</span>
						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction.fromAmount && $PaymentsInterface.transaction.fromAmount > 0}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
						</span>
						<hr class="mb-1 mt-3 p-0 w100" />
						<Note
							kind="info"
							showBackground={false}
							iconSize={15}
							title="Receive Exact Amount Setting"
							text="Enable Receive Exact Amount to guarantee the exact amount received."
							className="fs95 mt-3"
						/>
					</div>
				{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay}
					<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 pb-2">
						Pay to Recipient
						<SvgIcon icon="bolt" size={16} />
					</span>
					<div class="d-flex flex-column gap-1 p-4 pt-3 fs95 t-4">
						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction.fromAccountID}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>
						{#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient && !$PaymentsInterface.ui.settings.paymentWizard.dynamicAddress}
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.recipient?.id}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select recipient</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.transaction.toProfileID}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.transaction.fromAmount && $PaymentsInterface.transaction.fromAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">4</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
							</span>
						{:else}
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.recipient?.id}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select recipient</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.transaction.toProfileID}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">3</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select destination</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.ui.settings.paymentWizard.dynamicAddress && $NewProfile.toAddress}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">4</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter recipient's wallet details</span>
							</span>
							<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
								{#if $PaymentsInterface.transaction.fromAmount && $PaymentsInterface.transaction.fromAmount > 0}
									<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
								{:else}
									<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">5</span>
								{/if}
								<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Enter the amount to transfer</span>
							</span>
						{/if}
						<hr class="mb-1 mt-3 p-0 w100" />
						<Note
							kind="info"
							showBackground={false}
							iconSize={15}
							title="Receive Exact Amount Setting"
							text="Enable Receive Exact Amount to guarantee the exact amount received."
							className="fs95 mt-3"
						/>
					</div>
				{:else if $PaymentsInterface.ui.wizardType === eWizardType.Invoices}
					<span class="t-6 lh-sm mb-0 p-0 fs110 d-flex jc-between ai-c gap-1 w100 p-4 pb-2">
						Pay an Invoice
						<SvgIcon icon="outline/invoice" size={16} />
					</span>
					<div class="d-flex flex-column gap-1 p-4 pt-3 fs95 t-4">
						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction.fromAccountID}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">1</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select your source wallet</span>
						</span>

						<span class="lh-sm mb-1 p-0 d-flex ai-s jc-s gap-2">
							{#if $PaymentsInterface.transaction.invoicePublicURL}
								<SvgIcon icon="check-circle-green" size={20} className="svg-success" />
							{:else}
								<span class=" lh-1 d-flex ai-c jc-c br-100 fs90 t-6 text-neutral bg-default" style="width:20px; height:20px;">2</span>
							{/if}
							<span class="lh-sm text-neutral fs90 t-5" style="padding-top:2px;">Select an Invoice</span>
						</span>
						<hr class="mb-1 mt-3 p-0 w100" />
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

	<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 p-0">
		<RouteSettings />
	</div>

	<div id="paymentsSummaryError" class="d-flex flex-column gap-1 w100 p-0 mt-auto">
		<div class="d-flex flex-column gap-2 w100 p-0">
			{#if ($PaymentsInterface.estimate?.fromAmount && $PaymentsInterface.transaction._fromAccount?.coins?.[0] && $PaymentsInterface.estimate.fromAmount > $PaymentsInterface.transaction._fromAccount.coins[0].balanceCoin) || ($PaymentsInterface.ui.wizardType === eWizardType.Invoices && $PaymentsInterface.invoices.selectedInvoice && $PaymentsInterface.invoices.selectedInvoice.totalValue > $PaymentsInterface.transaction._fromAccount?.balanceFiat)}
				<span class="fs90 lh-sm wb-all">Insufficient Funds</span>
				<span class="fs70 lh-md">The selected source wallet does not have enough funds to complete the transaction.</span>
			{/if}
		</div>
	</div>
</div>

<style>
	#estimlonglmsg {
		position: absolute;
		width: 88%;
		left: 6%;
		top: 50%;
		transform: translate(0, -57%);
		z-index: 3;
	}
	@media (min-width: 992px) {
		#paymentsSummaryLoading {
			min-height: 271px;
		}
	}
</style>
