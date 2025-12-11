<script lang="ts">
	import { SvgIcon, Label, Button } from '$lib/services/elements';
	import { PaymentsInterface, SpritzApp } from '../services';
	import { FormatString } from '$lib/services/utilities/format';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
</script>

<div class="col-12 flex flex-col">
	<SvgIcon icon="/nopack/animated-success" size={90} className="AlignCenter" />

	{#if $PaymentsInterface.ui.wizardType === 0}
		<h4 class="AlignCenter mt-3 mb-3">Transfer Successful</h4>

		{#if $PaymentsInterface.objects.transactionConfirmationData}
			<span class="AlignCenter fs90 mb-3">Transaction ID: {$PaymentsInterface.objects.transactionConfirmationData.transactionID}</span>

			{#if $PaymentsInterface.objects.transactionConfirmationData.toAccount}
				<div class="AlignCenter mb-4">
					<Label text="Destination Wallet" className="AlignCenter mb-0" />
					<span class="fs110 t-6 db !w-full text-center">{$PaymentsInterface.objects.transactionConfirmationData.toAccount.displayNameDashboard}</span>
					{#if $PaymentsInterface.objects.transactionConfirmationData.toAccount.address}
						<span class="fs85 t-6 db !w-full text-center">{$PaymentsInterface.objects.transactionConfirmationData.toAccount.address}</span>
					{/if}
				</div>
			{/if}

			{#if $PaymentsInterface.objects.transactionConfirmationData.transferEstimate}
				<div class="AlignCenter mb-5">
					<Label text="Total Amount" className="AlignCenter mb-0" />
					<h5 class="t-6 db !w-full mb-1 text-center">{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.toAmountFiat)}</h5>
					<span class="db !w-full lh-1 text-center">Fees: ≈{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.fromFeesFiat)}</span>
				</div>
			{/if}

			<div class="wfc AlignCenter maxW40 flex flex-col gap-2">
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
		{/if}
	{:else}
		<!-- wizard successful message-->
		<h4 class="AlignCenter mt-3 mb-4">Payment Successful</h4>

		<div class="AlignCenter mb-3">
			<Label text="Recipient Information" className="AlignCenter mb-0" />
			<span class="fs110 t-6 db !w-full text-center">{$PaymentsInterface.recipient.data.recipients[0].name}</span>
			{#if $PaymentsInterface.ui.isSpritz}
				<span class="fs85 t-6 db !w-full text-center">{$PaymentsInterface.profile.data.name}</span>
				<span class="fs70 t-4 db !w-full text-center">{$PaymentsInterface.profile.data.description}</span>
			{:else if $PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}
				<span class="fs85 t-6 db !w-full text-center">{$PaymentsInterface.objects.transactionConfirmationData.profile.toAddress}</span>
			{/if}
			{#if $PaymentsInterface.objects.transactionConfirmationData.transactionID}
				<span class="AlignCenter mb-2">Transaction ID: {$PaymentsInterface.objects.transactionConfirmationData.transactionID}</span>
			{/if}
		</div>

		{#if $PaymentsInterface.objects.transactionConfirmationData.transferEstimate}
			<div class="AlignCenter mb-5">
				<Label text="Total Amount" className="AlignCenter mb-0" />
				<h5 class="t-6 db !w-full mb-1 text-center">{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.toAmountFiat)}</h5>
				<span class="db !w-full lh-1 text-center">Fees: ≈{FormatString.Currency($PaymentsInterface.objects.transactionConfirmationData.transferEstimate.fromFeesFiat)}</span>
			</div>
		{/if}

		<div class="wfc AlignCenter maxW40 flex flex-col gap-2">
			<Button
				text="Account Activity"
				kind="default"
				className="round btn-w2"
				size="sm"
				onClick={() => gotoAdvanced(`/activity`, { id: $PaymentsInterface.objects.transactionConfirmationData.sourcewallet })}
			/>
			{#if $PaymentsInterface.objects.transactionConfirmationData.blockchain}
				<Button text="Blockhain Activity" kind="default" className="round btn-w2" size="sm" onClick={() => window.open($PaymentsInterface.objects.transactionConfirmationData.blockchain, '_blank')} />
			{/if}
		</div>
	{/if}
</div>
