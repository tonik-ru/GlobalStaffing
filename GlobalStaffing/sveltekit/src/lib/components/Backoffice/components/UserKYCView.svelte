<script lang="ts">
	import Input from '$lib/components/elements/Input.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Phone from '$lib/components/elements/Phone.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import ImageZoom from '$lib/components/elements/ImageZoom.svelte';
	import ModalHandler from '$lib/components/elements/ModalHandler.svelte';

	import { onMount } from 'svelte';
	import { Backoffice, ChangePhoneEmail, UnblockUserInterface } from '../services';
	import { FormatString } from '$lib/services/utilities/format';
	import { permissions } from '$lib/services/utilities/permissions';
	import type { cUserDetails } from '$lib/services/misc/types';
	import User from '$lib/components/Settings/Personal/User.svelte';

	export let UserDetailsStore: cUserDetails;
	export let user: iUserViewBackoffice;

	let core = new Backoffice();
	let isMounted = false;
	let kyc: User.kycView1 | undefined = undefined;
	let verified = false;
	onMount(async () => {
		kyc = UserDetailsStore.data?.kyc;
		console.log(UserDetailsStore);
		if (UserDetailsStore.verified) {
			verified = true;
		}
		isMounted = true;
	});
</script>

{#key UserDetailsStore}
	{#if isMounted && UserDetailsStore}
		<div class="mt-4">
			{#if kyc}
				<div class="d-flex flex-column flex-md-row ai-s gap-5">
					<div>
						<h6>User KYC Information</h6>
						<div class="d-flex flex-column flex-md-row ai-s gap-5">
							<table class="table wa">
								{#if kyc.applicantID}
									<tr>
										<td class="user_tbl_lbl">KYC Status:</td>
										<td>
											{#if kyc.applicant?.reviewStatus === 'green'}
												Approved <SvgIcon icon="check-circle-green" size={14} />
											{:else}
												Not Approved ({kyc.applicant?.reviewStatus})
											{/if}
										</td>
									</tr>
									{#if kyc.approveDate && !kyc.approveDate.startsWith('000')}
										<tr>
											<td class="user_tbl_lbl">KYC Approve Date:</td>
											<td>{FormatString.Date(kyc.approveDate)}</td>
										</tr>
									{/if}
									{#if kyc.approveDate && !kyc.rejectDate.startsWith('000')}
										<tr>
											<td class="user_tbl_lbl">KYC Reject Date:</td>
											<td>{FormatString.Date(kyc.rejectDate)}</td>
										</tr>
									{/if}
									{#if $permissions.compliance}
										<tr>
											<td class="user_tbl_lbl">Applicant ID:</td>
											<td>{kyc.applicantID}</td>
										</tr>
									{/if}
									{#if kyc.applicant}
										<tr>
											<td class="user_tbl_lbl">KYC Review Date:</td>
											<td>{FormatString.Date(kyc.applicant.reviewDate)}</td>
										</tr>
										<tr>
											<td class="user_tbl_lbl">KYC Review Type:</td>
											<td>{kyc.applicant.reviewType}</td>
										</tr>
										{#if !kyc.applicant.riskCheckDate.startsWith('000')}
											<tr>
												<td class="user_tbl_lbl">KYC Risk Check Date:</td>
												<td>{FormatString.Date(kyc.applicant.riskCheckDate)}</td>
											</tr>
										{/if}
									{/if}

									{#if $permissions.compliance}
										<tr>
											<td colspan="2">
												<Button text="Open Sumsub" className="" iconAlign="right" icon="link" iconSize={12} size="sm mt-3" onClick={() => window.open(kyc?.sumSubURL, '_blank')} />
											</td>
										</tr>
									{/if}
								{:else}
									<tr>
										<td class="user_tbl_lbl">KYC Status:</td>
										<td> Not Submitted </td>
									</tr>
								{/if}
							</table>
						</div>
					</div>

					<div class="d-flex flex-column gap-2">
						{#if kyc.documents && kyc.documents.length}
							<h6>User Documents</h6>
							{#each kyc.documents as document}
								<div class="d-flex flex-row gap-2 c-p h-link-text">
									<ImageZoom src="data:image/png;base64,{document.imgData}" maxHeight="35px" maxWidth="35px" zoomHover />
									<span class="fs85">
										{document.Filename}
									</span>
								</div>
							{/each}
						{/if}
						{#if kyc.applicant?.documents && kyc.applicant.documents.length}
							<h6 class="mt-3">KYC Images</h6>
							{#each kyc.applicant.documents as document}
								<div class="d-flex flex-row gap-2 c-p h-link-text">
									<ImageZoom src="data:image/png;base64,{document.content}" maxHeight="35px" maxWidth="35px" zoomHover />
									<span class="fs85">
										{document.id}
									</span>
								</div>
							{/each}
						{/if}
					</div>
				</div>
			{/if}
		</div>
	{/if}
{/key}

{#if $ChangePhoneEmail.open}
	<ModalHandler
		bind:open={$ChangePhoneEmail.open}
		title="Change {$ChangePhoneEmail.type === 1 ? 'Email Address' : 'Phone Number'}"
		kind=""
		actionText="Verify"
		on:submit={() => core.changePhoneEmail({ type: $ChangePhoneEmail.type, user: $ChangePhoneEmail.user, send: true })}
	>
		<div class="d-flex flex-column gap-2">
			{#if $ChangePhoneEmail.type === 1}
				{#if !$ChangePhoneEmail.send}
					<Input placeholder="New Email Address..." bind:value={$ChangePhoneEmail.verifyPhoneEmailInput.emailAddress} />
				{:else}
					<Input placeholder="Code..." bind:value={$ChangePhoneEmail.verifyPhoneEmailInput.emailCode} />
				{/if}
			{:else if !$ChangePhoneEmail.send}
				<Phone placeholder="New Phone Number" bind:phoneCountry={$ChangePhoneEmail.verifyPhoneEmailInput.phoneCountry} bind:phoneNumber={$ChangePhoneEmail.verifyPhoneEmailInput.phone} />
			{:else}
				<Input placeholder="Code..." bind:value={$ChangePhoneEmail.verifyPhoneEmailInput.phoneCode} />
			{/if}
		</div>
	</ModalHandler>
{/if}

{#if $UnblockUserInterface.open}
	<ModalHandler bind:open={$UnblockUserInterface.open} title="Unblock User" kind="" actionText="Unblock" on:submit={() => core.unblockUser($UnblockUserInterface.user, true)}>
		<div class="d-flex flex-column gap-2">
			<Label text="IP Address (optional)" subText="User's IP might also be blocked. We can only unblock their IP if they provide it, otherwise we unblock user account only." />
			<Input placeholder="IP Address (optional)" bind:value={$UnblockUserInterface.ipAddress} />
		</div>
	</ModalHandler>
{/if}

<style>
	.user_tbl_lbl {
		font-size: 11px;
		color: var(--text-muted);
		padding-right: 15px;
	}
</style>
