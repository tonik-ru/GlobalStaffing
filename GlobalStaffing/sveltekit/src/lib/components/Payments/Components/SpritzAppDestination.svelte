<script lang="ts">
	import { TicketsGroup, Ticket, SvgIcon, Button, Modal, Input } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import { Payments, SpritzApp, eSpritzUI, PaymentsInterface } from '../services';
	import { hover } from '$lib/services/utilities/general';
	import { Dates } from '$lib/services/utilities/dates';

	export let type: 'app' | 'profile' = 'app';
	export let payments: Payments;
	export let spritzData: Array<AddressBook.app> = [];
</script>

{#if type === 'app'}
	<TicketsGroup required group="spritzApps" bind:value={$SpritzApp.id} className="flex flex-col gap-2 ns" on:select={() => payments.navigate(true)}>
		{#each spritzData as spritz}
			{#if spritz.providerSpritzData}
				<Ticket value={spritz.id} selectable={spritz.providerSpritzData.kycComplete} group="spritzApps" bind:groupSelectedValue={$SpritzApp.id}>
					<div class="flex items-center gap-2">
						<div class="overflow-h">
							<span class="db fs70 lh-1 text-muted mb-1">
								Spritz ID: {spritz.providerSpritzData.id}
							</span>
							<span class="db fs90 lh-sm text-break">{spritz.providerSpritzData.email}</span>
							<div class="mt-1 flex flex-row items-center">
								<SvgIcon
									icon={spritz.providerSpritzData.kycStatus && !spritz.providerSpritzData.kycComplete ? 'nopack/animated-fixed-loader' : 'dot'}
									size={spritz.providerSpritzData.kycStatus && !spritz.providerSpritzData.kycComplete ? 11 : 9}
									className={spritz.providerSpritzData.kycComplete ? 'svg-success' : 'svg-danger'}
								/>
								{#if spritz.providerSpritzData.kycComplete}
									<span class="fs85 text-muted ms-1">KYC Verified</span>
								{:else}
									<span class="fs85 text-muted ms-1">KYC Verification {spritz.providerSpritzData.kycStatus ?? 'Pending'}</span>
									<Button text="Update" kind="default" icon="refresh" iconSize={8} size={20} className="p-1 fs80 lh-1 ms-1" onClick={() => payments.refreshSpritzUser(spritz.id)} />
								{/if}
								{#if payments.lastKYCCheckDate[spritz.id]}
									<span class="fs70 text-muted t-i lh-1 ms-2">KYC updated {Dates.TimeAgo(payments.lastKYCCheckDate[spritz.id])}</span>
								{/if}
								<!-- <span class="lh-1 fs80 ms-1 muted">KYC {spritz.providerSpritzData.kycStatus ?? spritz.providerSpritzData.kycComplete ? 'Approved' : 'Missing'}</span>
							<SvgIcon icon="external-link" className="text-muted ms-1" size={14} /> -->
								<!-- <Button kind="white" icon="external-link" iconSize={14} iconSizeH={12} size="xs" className="px-1 py-0 ms-1" /> -->
								<!-- <SvgIcon icon="external-link" /> -->
							</div>
						</div>

						<!-- {#if profileData.type == eDestinationTypes.Wallet}
				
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
					<div class="acc_i_c br-100 flex items-center justify-center text-white" style="width:35px; height:35px;">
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
			
				{/if} -->
						<div class="ms-auto flex items-center justify-center gap-1">
							{#if $permissions.payment}
								<!-- <span data-tip="Edit Profile" class="c-p lh-1" role="button" tabindex="0" on:click|preventDefault|stopPropagation={() => alert(1)}>
									<SvgIcon icon="pencil-square-o" size={18} />
								</span> -->
								<span data-tip="Remove Profile" class="c-p lh-1" role="button" tabindex="0" on:click|preventDefault|stopPropagation={() => payments.wizardRemoveSpritzApp(spritz)}>
									<SvgIcon icon="trash-o" size={18} className="text-danger" />
								</span>
							{/if}
						</div>
					</div>
				</Ticket>
			{/if}
		{/each}
	</TicketsGroup>
{:else if $PaymentsInterface.recipient.data?.recipients.length}
	<TicketsGroup required group="spritzProfile" bind:value={$PaymentsInterface.profile.id} className="flex flex-col gap-2 ns" on:select={() => payments.navigate(true)}>
		{#each $PaymentsInterface.recipient.data.recipients[0].profilesFull as destination}
			<Ticket value={destination.id} selectable group="spritzProfile" bind:groupSelectedValue={$PaymentsInterface.profile.id}>
				<div class="flex items-center gap-2">
					<div class="overflow-h">
						<span class="db fs70 lh-1 text-muted mb-1"> Spritz Destination </span>
						<span class="db fs90 lh-sm text-break">{destination.name}</span>
						{#if destination.description}
							<span class="db fs80 lh-md text-break">{destination.description}</span>
						{/if}
					</div>

					<div class="ms-auto flex items-center justify-center gap-1">
						{#if $permissions.payment}
							<span
								data-tip="Edit Profile"
								class="c-p lh-1"
								role="button"
								tabindex="0"
								on:click|preventDefault|stopPropagation={() => payments.wizardEditProfile(destination.id)}
								on:keyup={(e) => e.key === 'Enter' && payments.wizardEditProfile(destination.id)}
							>
								<SvgIcon icon="pencil-square-o" size={18} />
							</span>
							<span
								data-tip="Remove Profile"
								class="c-p lh-1"
								role="button"
								tabindex="0"
								on:click|preventDefault|stopPropagation={() => payments.wizardRemoveProfile(destination)}
								on:keyup={(e) => e.key === 'Enter' && payments.wizardRemoveProfile(destination)}
							>
								<SvgIcon icon="trash-o" size={18} className="text-danger" />
							</span>
						{/if}
					</div>
				</div>
			</Ticket>
		{/each}
	</TicketsGroup>
{/if}

<Button
	text="Add Another Spritz {type === 'app' ? 'Account' : 'Destination'}"
	kind="default"
	icon="add-plus"
	iconSize={20}
	className="!w-full mt-3"
	size="xl"
	onClick={() => {
		payments.spritzUINewApp(type);
	}}
/>

{#if $SpritzApp.ui.kyc.showNotification}
	<Modal
		bind:open={$SpritzApp.ui.kyc.showNotification}
		title="Pending KYC"
		icon="nopack/animated-fixed-loader"
		text="You haven't finished your KYC process yet. Please go to the Spritz KYC link to get verified. Once complete, return here to proceed."
		kind="message"
		actionText="Proceed"
		on:close={() => payments.refreshSpritzUser($SpritzApp.ui.kyc.appID, true, true)}
	>
		<div class="flex flex-col items-center justify-center pt-2">
			<div class="flex gap-1">
				<Input size="sm" value={$SpritzApp.ui.kyc.kycURL} disabled />
				<Button icon="clipboard" size="sm" iconSize="s" clipboard={$SpritzApp.ui.kyc.kycURL} kind="default" />
			</div>
			<span class="fs80 text-muted mt-2"> Use the link above in case you were not automatically redirected. </span>
		</div>
	</Modal>
{/if}

<style>
	.acc_i_c {
		background-color: #0d64d6;
	}
</style>
