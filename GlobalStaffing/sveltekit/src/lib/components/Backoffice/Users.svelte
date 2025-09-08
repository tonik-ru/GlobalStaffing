<script lang="ts">
	import Input from '$lib/components/elements/Input.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Daterange from '$lib/components/elements/Daterange.svelte';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Grid from '$lib/components/elements/DataGrid/Grid.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Tabs from '$lib/components/elements/Tabs.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';

	import { onMount } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { BackofficeInterface, Backoffice, UsersResult, UserDetails, SelectedUser, VerifyIdentityUI } from './services';
	import { protectGenericClickableElements } from '$lib/services/utilities/general';
	import UserDetailsView from '$lib/components/Backoffice/components/UserDetailsView.svelte';
	import UserAccountsView from '$lib/components/Backoffice/components/UserAccountsView.svelte';
	import ActivityLogView from '$lib/components/Backoffice/components/ActivityLogView.svelte';
	import UserKycView from '$lib/components/Backoffice/components/UserKYCView.svelte';

	let core = new Backoffice();
	let activeComponent: any;

	let VerifyIdentityUIMethod: number[] | undefined = undefined;

	onMount(async () => {});
</script>

<div class="row g-3 mb-4">
	<div class="col-12 col-lg-3 col-xl-2">
		<Input label="Name" bind:value={$BackofficeInterface.name} on:enterKey={() => core.getUsers()} />
	</div>
	<div class="col-12 col-lg-3 col-xl-2">
		<Input label="Phone" bind:value={$BackofficeInterface.phone} on:enterKey={() => core.getUsers()} />
	</div>
	<div class="col-12 col-lg-3 col-xl-2">
		<Input type="email" label="Email" bind:value={$BackofficeInterface.email} on:enterKey={() => core.getUsers()} />
	</div>
	<div class="col-12 col-lg-3 col-xl-2">
		<Daterange label="Registered Date Range" bind:startDate={$BackofficeInterface.registerFrom} bind:endDate={$BackofficeInterface.registerTo} />
	</div>
	<div class="col-12 col-lg-4 col-xl-3">
		<div class="d-flex flex-row gap-5">
			<div class="">
				<Label text="Blocked" />
				<ToggleSwitch className="mt-xl-3" bind:checked={$BackofficeInterface.blocked} />
			</div>
			<div class="">
				<Label text="Recently Active" />
				<ToggleSwitch className="mt-xl-3" bind:checked={$BackofficeInterface.active} />
			</div>
		</div>
	</div>
</div>
<div class="row g-2">
	<div class="col-12">
		<Button text="Search" size="lg btn-w2" validate="bo_getUsers" on:submit={() => core.getUsers()} />
	</div>
</div>
{#if $UsersResult.ui_searchTriggered}
	<div class="mt-4">
		{#if $UsersResult.users?.length}
			<Grid
				search={[]}
				dynamicHeaders={[{ text: 'Name' }, { text: 'Phone' }, { text: 'Email' }, { text: 'KYC' }, { text: 'Last Activity' }, { text: 'Disabled' }, { text: 'Accounts' }, { text: '', class: 'w1' }]}
			>
				{#each $UsersResult.users as user}
					<div
						class="g-r c-p"
						class:bg-danger-light={user['blockLevel'] && user['blockLevel'] > 0}
						on:keyup={(node) => {
							if (node.key === 'Enter' && protectGenericClickableElements(node)) {
								$SelectedUser = user;
								core.userDetails({ user: user });
							}
						}}
						on:click={(node) => {
							if (protectGenericClickableElements(node)) {
								$SelectedUser = user;
								core.userDetails({ user: user });
							}
						}}
						role="button"
						tabindex="0"
					>
						<div class="g-c">
							<span class="db">
								{user['fname']}
								{user['lname'] ? user['lname'] : ''}
							</span>
							<span class="db fs80">{user['username']}</span>
						</div>
						<div class="g-c">
							{#if user['phoneMobileCountryCode'] || user['phoneNumber']}
								+{user['phoneMobileCountryCode']}{user['phoneNumber']}
							{/if}
						</div>
						<div class="g-c">
							<SvgIcon icon={user['emailAddressVerified'] ? 'check-circle-green' : 'warning-red'} size={14} data-tip="Email {!user['emailAddressVerified'] ? 'not' : ''} verified" />
							{user['emailAddress']}
						</div>
						<div class="g-c">
							<SvgIcon
								icon={user['kycApprove'] && !user['kycApprove'].startsWith('000') ? 'check-circle-green' : 'warning-red'}
								size={14}
								data-tip="KYC {!user['kycApprove'] || user['kycApprove'].startsWith('000') ? 'Not' : ''} Approved"
							/>
							{#if user['kycApprove'] && !user['kycApprove'].startsWith('000')}
								{FormatString.Date(user['kycApprove'])}
							{/if}
						</div>
						<div class="g-c text-center">
							{FormatString.Date(user['lastLogin'])}
						</div>
						<div class="g-c text-center">
							{#if user['blockLevel'] === 0}
								No
							{:else}
								<SvgIcon icon="flag" size={14} data-tip="Blocked" className="text-danger" />
								<span class="fs85">{FormatString.Date(user['blockDate'])}</span>
							{/if}
						</div>
						<div class="g-c text-center">
							{user['customerList']?.length}
						</div>
						<div class="g-c">
							<Button
								text="View"
								size="sm"
								onClick={() => {
									$SelectedUser = user;
									core.userDetails({ user: user });
								}}
							/>
							<!-- <Context
										items={[
											{
												text: 'Details',
												onClick: () => {
													selectedUser = user;
													core.userDetails(user);
												},
											},
											{
												text: 'Verify Identity',
												onClick: () => {
													verifyUserData = user;
													verifyIdentityMethodModal = true;
												},
											},
											{ text: 'Change Email' },
											{ text: 'Change Phone' },
											{ text: 'Reset 2FA' },
											{ text: 'Reset Questions' },
											{ text: 'Reset Password' },
											user['blockLevel'] > 0 ? { text: 'Unblock User' } : { text: 'Block User' },
										]} /> -->
						</div>
					</div>
				{/each}
			</Grid>
			<!-- {:else if $UsersResult.user}
					{$UsersResult.user} -->
			<!-- yangqs -->
		{:else}
			<div class="p-3 text-center w100 bg-default">
				<h6>No Results Found</h6>
			</div>
		{/if}
	</div>
{/if}

{#if $UserDetails.open}
	<Modal bind:open={$UserDetails.open} width={1200} singleAction hidePrimaryButton kind="crystal">
		<Tabs
			tabs={[
				{ name: 'Details', title: 'Details' },
				{ name: 'KYC', title: 'KYC' },
				{ name: 'Accounts', title: 'Accounts', disabled: !$UserDetails.verified },
				{ name: 'Activity', title: 'Activity Log', disabled: !$UserDetails.verified }
			]}
			bind:activeComponent
		/>
		{#if activeComponent === 'Details'}
			<UserDetailsView bind:UserDetailsStore={$UserDetails} bind:user={$SelectedUser} />
		{:else if activeComponent === 'KYC'}
			<UserKycView bind:UserDetailsStore={$UserDetails} bind:user={$SelectedUser} />
		{:else if activeComponent === 'Accounts'}
			<UserAccountsView bind:UserDetailsStore={$UserDetails} />
		{:else if activeComponent === 'Activity'}
			<ActivityLogView bind:UserDetailsStore={$UserDetails} bind:user={$SelectedUser} />
		{/if}
	</Modal>
{/if}

{#if $VerifyIdentityUI.open && !(typeof $VerifyIdentityUI.method === 'object' ? $VerifyIdentityUI.method.length > 0 : $VerifyIdentityUI.method)}
	<ModalHandler bind:open={$VerifyIdentityUI.open} title="Verify Identity" kind="" actionText="Verify" on:submit={() => core.verifyIdentity($VerifyIdentityUI.user, VerifyIdentityUIMethod)}>
		<div class="d-flex flex-column gap-2">
			<label for="r1">
				<input type="radio" id="r1" value={1} bind:group={VerifyIdentityUIMethod} />
				Verify by email
				<b>{$VerifyIdentityUI.user && $VerifyIdentityUI.user['emailAddress']}</b>
			</label>
			<label for="r2">
				<input type="radio" id="r2" value={2} bind:group={VerifyIdentityUIMethod} />
				Verify by phone
				<b>+{$VerifyIdentityUI.user ? $VerifyIdentityUI.user['phoneMobileCountryCode'] : ''} + {$VerifyIdentityUI.user ? $VerifyIdentityUI.user['phoneNumber'] : ''}</b>
			</label>
		</div>

		<Button
			text="Skip"
			kind="default"
			size="sm"
			className="mt-3 btn-w1"
			onClick={() => {
				$VerifyIdentityUI.open = false;
				core.userDetails({ user: $VerifyIdentityUI.user, skipVerify: true });
			}}
		/>
		<br />
		<span class="text-muted fs80">* Skipping verification will provide limited user data and actions.</span>
	</ModalHandler>
{/if}
{#if $VerifyIdentityUI.open && (typeof $VerifyIdentityUI.method === 'object' ? $VerifyIdentityUI.method.length > 0 : $VerifyIdentityUI.method)}
	<ModalHandler
		bind:open={$VerifyIdentityUI.open}
		title="Verify Identity - Code Confirmation"
		actionText="Verify"
		kind=""
		on:close={() => core.VIUIReset()}
		on:submit={() => core.verifyIdentity($VerifyIdentityUI.user, $VerifyIdentityUI.method, $VerifyIdentityUI.code)}
	>
		<div class="d-flex flex-column gap-2">
			<Input label="User Provided Code" placeholder="Code..." size="xxl" bind:value={$VerifyIdentityUI.code} />
		</div>
	</ModalHandler>
{/if}
