<script lang="ts">
	import Input from '$lib/components/elements/Input.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Phone from '$lib/components/elements/Phone.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import ModalHandler from '$lib/components/elements/ModalHandler.svelte';
	
	import { onMount } from 'svelte';
	import { Backoffice, ChangePhoneEmail, UnblockUserInterface } from '../services';
	import { countryCodeToPhoneCode } from '$lib/services/misc/getCountriesStates';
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
				<div class="w100 mb-4">
					<h6>Actions Panel</h6>
					<Button text="Change Email" disabled={!verified} icon="envelope-o" size="sm" iconSize={16} kind="default" onClick={() => core.changePhoneEmail({ type: 1, user: user })} />
					<Button text="Change Phone" disabled={!verified} icon="phone" size="sm" iconSize={16} kind="default" onClick={() => core.changePhoneEmail({ type: 2, user: user })} />
					<Button text="Reset 2FA" disabled={!verified} icon="refresh" size="sm" iconSize={14} kind="default" onClick={() => core.reset2FA(user)} />
					<Button text="Reset Questions" disabled={!verified} icon="refresh" size="sm" iconSize={14} kind="default" onClick={() => core.resetQuestions(user)} />
					<Button text="Unblock User" icon="thumbs-o-up" size="sm" iconSize={14} kind="default" onClick={() => core.unblockUser(user)} />
				</div>
				<div class="d-flex flex-column flex-md-row ai-s gap-5">
					<div>
						<h6>User Information</h6>
						<div class="d-flex flex-column flex-md-row ai-s gap-5">
							<table class="table wa">
								<tr>
									<td class="user_tbl_lbl">User ID:</td>
									<td>{kyc.userID}</td>
								</tr>
								<tr>
									<td class="user_tbl_lbl">Create Date:</td>
									<td>{FormatString.Date(kyc.createDate)}</td>
								</tr>
								<tr>
									<td class="user_tbl_lbl">First Name:</td>
									<td>{kyc.firstName}</td>
								</tr>
								<tr>
									<td class="user_tbl_lbl">Last Name:</td>
									<td>{kyc.lastName}</td>
								</tr>
								{#if kyc.legalName}
									<tr>
										<td class="user_tbl_lbl">Legal Name:</td>
										<td>{kyc.legalName}</td>
									</tr>
								{/if}
								<tr>
									<td class="user_tbl_lbl">Email Address:</td>
									<td>{kyc.emailAddress} <SvgIcon icon={kyc.emailVerified ? 'check-circle-green' : 'warning-red'} size={14} /></td>
								</tr>
								<tr>
									<td class="user_tbl_lbl">Mobile:</td>
									<td>+{countryCodeToPhoneCode(kyc.mobileCountryCode)}{kyc.mobile} <SvgIcon icon={kyc.mobileVerified ? 'check-circle-green' : 'warning-red'} size={14} /></td>
								</tr>
								{#if $permissions.compliance}
									<tr>
										<td class="user_tbl_lbl">DOB:</td>
										<td>{FormatString.Date(kyc.dob)}</td>
									</tr>
									<tr>
										<td class="user_tbl_lbl">Address:</td>
										<td>{kyc.address1}</td>
									</tr>
									{#if kyc.address2}
										<tr>
											<td class="user_tbl_lbl">Address2:</td>
											<td>{kyc.address2}</td>
										</tr>
									{/if}
									<tr>
										<td class="user_tbl_lbl">Postal Code:</td>
										<td>{kyc.postalCode}</td>
									</tr>
									<tr>
										<td class="user_tbl_lbl">City:</td>
										<td>{kyc.city}</td>
									</tr>
									<tr>
										<td class="user_tbl_lbl">State:</td>
										<td>{kyc.state}</td>
									</tr>
									<tr>
										<td class="user_tbl_lbl">Country:</td>
										<td>{kyc.countryCode}</td>
									</tr>
									<tr>
										<td class="user_tbl_lbl">Tax ID:</td>
										<td>{kyc.ssn}</td>
									</tr>
								{/if}
							</table>
						</div>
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
