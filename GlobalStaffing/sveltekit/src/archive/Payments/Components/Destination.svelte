<script lang="ts">
	import { Ticket, SvgIcon } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import Button from '$components/elements/Button.svelte';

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

<Ticket value={profileData.id} {selectable} group={String(recipientData.id)} bind:groupSelectedValue={selectedProfileID} className="relative">
	{#if !profileData.active}
		<span class="t-6 fs70 absolute flex items-center justify-center gap-1" style="top:7px; right:15px"><span class="bg-danger br-100 relative block" style="width:5px; height:5px;" />ARCHIVED</span>
	{/if}
	<div class="flex items-center gap-2 {!profileData.active ? 'inactive relative opacity-75' : ''}">
		<!-- BANK ACCOUNT PROFILE-->
		<!-- {#if profileData.type == eDestinationTypes.Wire}
			<div class="acc_i_c br-100 flex items-center justify-center text-white" style="width:35px; height:35px;">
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
				<span class="db fs110 lh-1 mb-1 text-break">
					{profileData.name}
				</span>
				<span class="db fs85 lh-1 nowrap">
					{recipientData.bankAccountNum} |
					{recipientData.bankFirstName}
					{recipientData.bankLastName}
				</span>
			</div>
		{:else if profileData.type == eDestinationTypes.Wallet || profileData.type == eDestinationTypes.Withdraw} -->
		{#if profileData.type == eDestinationTypes.Wallet || profileData.type == eDestinationTypes.Withdraw}
			<!-- CRYPTO WALLET-->
			<SvgIcon coinCode={profileData.toCoinCode} showCoinCode={false} size={30} />
			<div class="overflow-h">
				<span class="db fs70 lh-1 text-muted">
					{profileData.toCoinCode} Wallet
					{#if profileData.preferredNetwork}({profileData.preferredNetwork} network){/if}
				</span>
				<span class="db fs110 lh-1 text-break mb-1">{profileData.name}</span>
				<span class="db fs85 mfs75 lh-1 wrap">
					{#if profileData.toAddress}
						<span class="">
							{profileData.toAddress}
							<Button clipboard={profileData.toAddress} kind="transparent" tip="Copy to clipboard" size="xxs" icon="clipboard" className="minH0 p-0 m-0 ha" iconSizeH={8} iconSize={8} />
						</span>
						{#if profileData.destinationTransactionNote}
							<span class="lh-sm db fs95">MEMO: {profileData.destinationTransactionNote}</span>
						{/if}
					{:else}
						DYNAMIC
					{/if}
				</span>
			</div>
		{:else if profileData.type == eDestinationTypes.Exchange}
			<div class="acc_i_c br-100 flex items-center justify-center text-white" style="width:35px; height:35px;">
				<SvgIcon icon="plug" size={16} />
			</div>
			<div class="overflow-h">
				<span class="db fs70 lh-1 text-muted">
					API Connector {profileData.toCoinCode}
					{#if profileData.preferredNetwork}({profileData.preferredNetwork} network){/if}
				</span>
				<span class="db fs110 lh-1 text-break mb-1">{profileData.name}</span>
				<span class="db fs85 lh-1 nowrap">
					{profileData.toAddress}
				</span>
			</div>
		{/if}
		{#if $permissions.payment}
			<div class="ms-auto flex items-center justify-center gap-2">
				<span
					data-tip="Edit Profile"
					class="c-p lh-1"
					role="button"
					tabindex="0"
					on:click|preventDefault|stopPropagation={() => editProfileFunction(profileData.id)}
					on:keyup={(e) => e.key === 'Enter' && editProfileFunction(profileData.id)}
				>
					<SvgIcon icon="pencil-square-o" size={18} />
				</span>
				<span
					data-tip={profileData.active ? 'Archive Profile' : 'Unarchive Profile'}
					class="c-p lh-1"
					role="button"
					tabindex="0"
					on:click|preventDefault|stopPropagation={() => archiveProfileFunction(profileData)}
					on:keyup={(e) => e.key === 'Enter' && archiveProfileFunction(profileData)}
				>
					<SvgIcon icon={profileData.active ? 'archive' : 'ccw'} size={16} />
				</span>
				<span
					data-tip="Remove Profile"
					class="c-p lh-1"
					role="button"
					tabindex="0"
					on:click|preventDefault|stopPropagation={() => removeProfileFunction(profileData)}
					on:keyup={(e) => e.key === 'Enter' && removeProfileFunction(profileData)}
				>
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
