<script lang="ts">
	import { Ticket, SvgIcon } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import { truncate } from '$services/utilities/format';
	import Button from '$components/elements/Button.svelte';

	export let profile: iProfileViewFull;
	export let recipient: iAddress;
	export let editProfileFunction: (id: number) => void;
	export let removeProfileFunction: (profile: iProfileViewFull) => void;
	export let archiveProfileFunction: (profile: iProfileViewFull) => void;
	export let selectable = false;
	export let selectedProfileID: number = -1;
	export let disabled = false;

	$: recipientData = recipient;
	$: profileData = profile;
	$: isSpritzDestination =
		profileData.type === eDestinationTypes.SpritzBank ||
		profileData.type === eDestinationTypes._SpritzUniversal ||
		profileData.type === eDestinationTypes.SpritzCard ||
		profileData.type === eDestinationTypes.SpritzBill
			? true
			: false;
</script>

<Ticket value={profileData.id} {selectable} {disabled} group={String(recipientData.id)} bind:groupSelectedValue={selectedProfileID} className="relative">
	{#if !profileData.active}
		<span class="t-6 fs70 absolute flex items-center justify-center gap-1" style="top:7px; right:15px"><span class="bg-danger br-100 relative block" style="width:5px; height:5px;" />ARCHIVED</span>
	{/if}
	<div class="flex items-center gap-2 {!profileData.active ? 'inactive relative opacity-75' : ''}">
		{#if profileData.type == eDestinationTypes.Wallet || profileData.type == eDestinationTypes.Withdraw}
			<!-- CRYPTO WALLET-->
			<SvgIcon coinCode={profileData.toCoinCode} showCoinCode={false} size={31} />
			<div class="overflow-h">
				<span class="db fs70 lh-sm text-muted">
					{profileData.toCoinCode} Wallet
					{#if profileData.preferredNetwork}({profileData.preferredNetwork} network){/if}
				</span>
				<span class="db fs110 lh-sm text-break">{profileData.name}</span>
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
		{:else if isSpritzDestination}
			<div class="overflow-h">
				<span class="fs70 lh-1 text-neutral flex items-center gap-1">
					<SvgIcon icon="spritz" showCoinCode={false} size={40} sizeH={20} />
					{profileData.type === eDestinationTypes.SpritzBank ? 'Bank' : profileData.type === eDestinationTypes.SpritzCard ? 'Card' : profileData.type === eDestinationTypes.SpritzBill ? 'Bill' : ''} Connector
				</span>
				<span class="db fs110 lh-1 text-break mb-1">{profileData.name}</span>
				<span class="db fs85 mfs75 lh-1 wrap">
					{#if profileData.toAddress}
						{profileData.withdrawBankName}
						<span class="fs90 text-neutral"
							>({truncate(profileData.withdrawBankID, 12)}) <Button icon="clipboard" size={12} clipboard={profileData.withdrawBankID} iconSize={8} className="p-0 minW0" kind="white" /></span
						>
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
