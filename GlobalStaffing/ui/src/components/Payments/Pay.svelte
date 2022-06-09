<script type="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ModalHandler, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
	{#if !$PaymentsInterface.ui.transactionSuccess}
		{#if $PaymentsInterface.ui.wizardStep == 1}
			IN DEVELOPMENT
			<div class="col-12">
				<Input
					label="Who are you paying?"
					size="xl"
					autoComplete={$PaymentsInterface.objects.recipients || []}
					acConstructor="text:name,value:id"
					autoFocus
					bind:value={$PaymentsInterface.recipient.name}
					bind:acItemNoMatch={$PaymentsInterface.ui.newRecipient}
					bind:acSelect={$PaymentsInterface.recipient.id}
					icon={$PaymentsInterface.ui.newRecipient ? 'user-add' : 'user-full'}
					iconSize={16}>
					<svelte:fragment slot="acTop">
						<div class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p">
							<SvgIcon icon="user-add" size={20} />
							<span class="fs110">
								Pay someone new: <b>{$PaymentsInterface.recipient.name}</b>
							</span>
						</div>
					</svelte:fragment>
				</Input>
			</div>
		{:else if $PaymentsInterface.ui.wizardStep == 2}
			<div class="col-12">
				{#if $PaymentsInterface.objects.transferSettings.fromAccount && $PaymentsInterface.objects.transferSettings.fromAccount.coins[0]}
					<div class="w100 text-center mb-3">
						<h6>
							Available: {FormatString.Currency($PaymentsInterface.objects.transferSettings.fromAccount.coins[0].balanceFiat)}
							{#if !$PaymentsInterface.objects.transferSettings.fromAccount.coins[0].coinCode.startsWith('USD')}
								<span class="t-4 fs90"
									>({FormatString.Currency(
										$PaymentsInterface.objects.transferSettings.fromAccount.coins[0].balanceCoin,
										$PaymentsInterface.objects.transferSettings.fromAccount.coins[0].coinCode
									)})</span>
							{/if}
						</h6>
					</div>
				{/if}
				<div class="w100 p-r">
					<Input
						id="wiz_amount"
						type="text"
						required="silent"
						size="xxl"
						autofocus
						placeholder="Amount {$PaymentsInterface.transactionInput.coinCurrency.coinCode}"
						nativeAutocomplete={false}
						bind:valueUnmasked={$PaymentsInterface.transactionInput.amount}
						format={$PaymentsInterface.ui.amountFormat} />

					{#if $PaymentsInterface.objects.availableAssets.length > 1}
						<Dropdown
							className="p-a wa wiz_cc_dd ghost"
							height={58}
							items={$PaymentsInterface.objects.availableAssets}
							bind:selectedValue={$PaymentsInterface.transactionInput.coinCurrency.coinCode}
							bind:selectedValue2={$PaymentsInterface.transactionInput.coinCurrency.network}
							on:select={() => payments.changeCoinCurrency()} />
					{/if}
				</div>
			</div>
			{#if $PaymentsInterface.transactionInput.direction == 1}
				<div class="col-12 mb-1">
					<div class="d-flex flex-row gap-1 align-items-center justify-content-center">
						<Toggle text="25%" size="xs" kind="pill" onClick={() => payments.prefillAmount(25)} />
						<Toggle text="50%" size="xs" kind="pill" onClick={() => payments.prefillAmount(50)} />
						<Toggle text="75%" size="xs" kind="pill" onClick={() => payments.prefillAmount(75)} />
						<Toggle text="{$PaymentsInterface.ui.allowDust ? '~' : ''}100%" size="xs" kind="pill" onClick={() => payments.prefillAmount(100)} />
						{#if $PaymentsInterface.ui.allowDust}
							<Toggle text="DUST" size="xs" kind="pill" onClick={() => payments.prefillAmount(-100)} />
						{/if}
					</div>
				</div>
			{/if}
			<div class="row mt-4">
				<div class="col-6">
					<ToggleSwitch
						label="Guarantee Rate"
						bind:checked={$PaymentsInterface.transactionInput.gurantee}
						tip="System will guarantee conversion rate during fund exchange regardless of market conditions." />
				</div>
				{#if !$PaymentsInterface.objects.transferSettings.fromAccount.isBB || !$PaymentsInterface.objects.transferSettings.toAccount.isBB}
					<div class="col-6">
						<ToggleSwitch
							label="Immediate Transfer"
							on:check={() => ($PaymentsInterface.transactionInput.speed = 10)}
							on:uncheck={() => ($PaymentsInterface.transactionInput.speed = 3)}
							checked={$PaymentsInterface.transactionInput.speed == 10}
							tip="Immediate	as fast as possible (under 2 min). Please note that a faster transaction will require a higher fee." />
					</div>
				{/if}
			</div>
		{:else if $PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.objects.transferSettings.transferEstimate && $PaymentsInterface.objects.transferSettings.fromAccount && $PaymentsInterface.objects.transferSettings.toAccount}
			<div class="wiz_transfer_estimate_ft p0 mx-auto">
				<div class="d-flex flex-column gap-2 p-4">
					<span class="lh-1 fs90 t-6">Sending</span>
					<div class="d-flex flex-row gap-2">
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transferSettings.transferEstimate.CoinFrom.coinCode} />
						<span class="fs110">{$PaymentsInterface.objects.transferSettings.fromAccount.displayName}</span>
						<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
							<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transferSettings.transferEstimate.fromAmountFiatTotal)}</h6>
							<span class="fs100 t-6 lh-1">
								{FormatString.Currency(
									$PaymentsInterface.objects.transferSettings.transferEstimate.fromAmount,
									$PaymentsInterface.objects.transferSettings.transferEstimate.CoinFrom.coinCode
								)}
							</span>
							<span class="fs85 t-i lh-1 mt-1">
								Fee: {FormatString.Currency($PaymentsInterface.objects.transferSettings.transferEstimate.fromFees)}
							</span>
						</div>
					</div>
				</div>
				<hr class="p0 m0" />
				<div class="d-flex flex-column gap-2 p-4">
					<span class="lh-1 fs90 t-6">Receiving</span>
					<div class="d-flex flex-row gap-2">
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transferSettings.transferEstimate.CoinTo.coinCode} />
						<span class="fs110">{$PaymentsInterface.objects.transferSettings.toAccount.displayName}</span>
						<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
							<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transferSettings.transferEstimate.toAmountFiatTotal)}</h6>
							<span class="fs100 t-6 lh-1">
								{FormatString.Currency(
									$PaymentsInterface.objects.transferSettings.transferEstimate.toAmount,
									$PaymentsInterface.objects.transferSettings.transferEstimate.CoinTo.coinCode
								)}
							</span>
							<span class="fs85 t-i lh-1 mt-1">
								Fee: {FormatString.Currency($PaymentsInterface.objects.transferSettings.transferEstimate.toFees)}
							</span>
						</div>
					</div>
				</div>
			</div>
			<div class="wfc minW60 mx-auto mt-4">
				<table class="wiz_t_estimate_tbl w100">
					<tr>
						<td>Asset:</td>
						<td class="text-end">
							<SvgIcon className="ms-auto" size={18} coinCode={$PaymentsInterface.objects.transferSettings.transferEstimate.CoinCurrency.coinCode} />
						</td>
					</tr>
					<tr>
						<td>Network:</td>
						<td class="text-end">
							{$PaymentsInterface.objects.transferSettings.transferEstimate.CoinCurrency.network}
						</td>
					</tr>
					<tr>
						<td>Transfer Speed:</td>
						<td class="text-end">
							{#if $PaymentsInterface.objects.transferSettings.fromAccount.isBB && $PaymentsInterface.objects.transferSettings.toAccount.isBB}
								Instant
							{:else if $PaymentsInterface.transactionInput.speed == 3}
								Fast
							{:else if $PaymentsInterface.transactionInput.speed == 10}
								<SvgIcon icon="fire" size={18} /> Immediate
							{/if}
						</td>
					</tr>
					{#if $PaymentsInterface.transactionInput.gurantee}
						<tr>
							<td>Guarantee Rate:</td>
							<td class="text-end">
								<SvgIcon size={18} icon="check-circle-green" />
							</td>
						</tr>
					{/if}
					{#if $PaymentsInterface.objects.transferSettings.fromAccount.isBB && $PaymentsInterface.objects.transferSettings.toAccount.isBB}
						<tr>
							<td style="vertical-align:middle">
								<SvgIcon size={14} icon="app/pay-bill" />BB Transfer: <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." />
							</td>
							<td class="text-end">
								<SvgIcon size={18} icon="check-circle-green" />
							</td>
						</tr>
					{/if}
				</table>
			</div>
		{/if}
	{:else}
		<div class="col-12">
			<SvgIcon icon="animated-success" size={80} className="AlignCenter" />
		</div>
	{/if}
</div>

<style>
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
