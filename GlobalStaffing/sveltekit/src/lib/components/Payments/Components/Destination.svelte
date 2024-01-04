<script lang="ts">
	import { Ticket, SvgIcon } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';

	export let profile: iProfileViewFull;
	export let recipient: iAddress;
	export let editProfileFunction: (id: number) => void;
	export let removeProfileFunction: (profile: iProfileViewFull) => void;
	export let archiveProfileFunction: (profile: iProfileViewFull) => void;
	export let selectable = false;
	export let selectedProfileID: number;

	$: recipientData = recipient;
	$: profileData = profile;
</script>

<Ticket value={profileData.id} {selectable} group={String(recipientData.id)} bind:groupSelectedValue={selectedProfileID}>
	<div class="d-flex gap-2 ai-c">
		<!-- BANK ACCOUNT PROFILE-->
		{#if profileData.type == eDestinationTypes.Wire}
			<div class="acc_i_c br-100 d-flex ai-c jc-c text-white" style="width:35px; height:35px;">
				<SvgIcon icon="bank" size={16} />
			</div>
			<div class="overflow-h">
				<span class="db fs70 lh-1 text-muted">
					{#if profileData.segment == 3}
						Bank Withdrawal
					{:else if profileData.segment == 4}
						Wire Transfer
					{/if}
					{#if recipientData.bankCurrency}({recipientData.bankCurrency}){/if}
				</span>
				<span class="db fs110 lh-1 mb-1 text-break">{profileData.name}</span>
				<span class="db fs85 lh-1 nowrap">
					{recipientData.bankAccountNum} |
					{recipientData.bankFirstName}
					{recipientData.bankLastName}
				</span>
			</div>
		{:else if profileData.type == eDestinationTypes.Wallet}
			<!-- CRYPTO WALLET-->
			<SvgIcon coinCode={profileData.toCoinCode} showCoinCode={false} size={30} />
			<div class="overflow-h">
				<span class="db fs70 lh-1 text-muted">
					{profileData.toCoinCode} Wallet
					{#if profileData.preferredNetwork}({profileData.preferredNetwork} network){/if}
				</span>
				<span class="db fs110 lh-1 mb-1 text-break">{profileData.name}</span>
				<span class="db fs85 mfs75 lh-1 wrap">
					{#if profileData.toAddress}
						{profileData.toAddress}
						{#if profileData.destinationTransactionNote}
							<span class="lh-sm db fs95">MEMO: {profileData.destinationTransactionNote}</span>
						{/if}
					{:else}
						DYNAMIC
					{/if}
				</span>
			</div>
		{:else if profileData.type == eDestinationTypes.Exchange}
			<!-- {#if profile.segment == eProfileSegments.Bank}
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
			{:else} -->
			<div class="acc_i_c br-100 d-flex ai-c jc-c text-white" style="width:35px; height:35px;">
				<SvgIcon icon="plug" size={16} />
			</div>
			<div class="overflow-h">
				<span class="db fs70 lh-1 text-muted">
					API Connector {profileData.toCoinCode}
					{#if profileData.preferredNetwork}({profileData.preferredNetwork} network){/if}
				</span>
				<span class="db fs110 lh-1 mb-1 text-break">{profileData.name}</span>
				<span class="db fs85 lh-1 nowrap">
					{profileData.toAddress}
				</span>
			</div>
			<!-- {/if} -->
		{/if}
		{#if $permissions.pay}
			<div class="d-flex ms-auto ai-c jc-c gap-2">
				<span data-tip="Edit Profile" class="c-p lh-1" role="button" tabindex="0" on:click|preventDefault|stopPropagation={() => editProfileFunction(profileData.id)}>
					<SvgIcon icon="pencil-square-o" size={18} />
				</span>
				<span data-tip="Archive Profile" class="c-p lh-1" role="button" tabindex="0" on:click|preventDefault|stopPropagation={() => archiveProfileFunction(profileData)}>
					<SvgIcon icon="archive" size={16} />
				</span>
				<span data-tip="Remove Profile" class="c-p lh-1" role="button" tabindex="0" on:click|preventDefault|stopPropagation={() => removeProfileFunction(profileData)}>
					<SvgIcon icon="trash-o" size={18} className="text-danger" />
				</span>
			</div>
		{/if}
	</div>
</Ticket>

<style>
	.acc_i_c {
		background-color: #0d64d6;
	}
</style>
