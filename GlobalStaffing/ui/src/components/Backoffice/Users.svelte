<script lang="ts">
	import { Dropdown, Input, Button, Daterange, ToggleSwitch, Label, DataGrid, SvgIcon, Context, Modal, Tabs } from '../../services/elements';
	import { onMount } from 'svelte';
	import { FormatString } from '../../services/utilities/format';
	import UserDetailsView from './components/UserDetailsView.svelte';
	import UserAccountsView from './components/UserAccountsView.svelte';
	import { BackofficeInterface, Backoffice, UsersResult, UserDetails } from './services';

	let core = new Backoffice();
	let activeComponent;
	let selectedUser;

	onMount(async () => {});
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Users</h4>

	<div id="bo_getUsers" class="p-4">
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
						<Label text="Active Within Last 30 Days" />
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
				{#if $UsersResult.users.length}
					<DataGrid
						search={[]}
						dynamicHeaders={[{ text: 'Name' }, { text: 'Phone' }, { text: 'Email' }, { text: 'KYC' }, { text: 'Last Activity' }, { text: 'Disabled' }, { text: 'Accounts' }, { text: '' }]}>
						{#each $UsersResult.users as user}
							<div class="g-r">
								<div class="g-c">
									<span class="db">
										{user['fname']}
										{user['lname'] ? user['lname'] : ''}
									</span>
									<span class="db fs80">{user['username']}</span>
								</div>
								<div class="g-c">
									{user['phoneMobileCountryCode']}{user['phoneNumber']}
								</div>
								<div class="g-c">
									<SvgIcon
										icon={user['emailAddressVerified'] ? 'check-circle-green' : 'warning-red'}
										size={14}
										data-tip="Email {!user['emailAddressVerified'] ? 'not' : ''} verified" />
									{user['emailAddress']}
								</div>
								<div class="g-c">
									<SvgIcon
										icon={user['kycApprove'] && !user['kycApprove'].startsWith('000') ? 'check-circle-green' : 'warning-red'}
										size={14}
										data-tip="KYC {!user['kycApprove'] || user['kycApprove'].startsWith('000') ? 'not' : ''} verified" />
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
									{user['customerList'].length}
								</div>
								<div class="g-c">
									<Context
										items={[
											{
												text: 'Details',
												onClick: () => {
													selectedUser = user;
													core.userDetails(user);
												},
											},
											{ text: 'Change Email' },
											{ text: 'Change Phone' },
											{ text: 'Reset Questions' },
											{ text: 'Reset Password' },
											{ text: 'Verify With Code' },
										]} />
								</div>
							</div>
						{/each}
					</DataGrid>
				{:else if $UsersResult.user}
					{$UsersResult.user}
				{:else}
					<div class="p-3 text-center w100 bg-default">
						<h6>No Results Found</h6>
					</div>
				{/if}
			</div>
		{/if}
	</div>
</div>

{#if $UserDetails.open}
	<Modal bind:open={$UserDetails.open} width={1200} singleAction hidePrimaryButton kind="crystal">
		<Tabs
			tabs={[
				{ name: 'Details', title: 'Details' },
				{ name: 'Accounts', title: 'Accounts' },
				{ name: 'Activity', title: 'Activity Log' },
			]}
			bind:activeComponent />

		{#if activeComponent == 'Details'}
			<UserDetailsView bind:UserDetailsStore={$UserDetails} />
		{:else if activeComponent == 'Accounts'}
			<UserAccountsView bind:UserDetailsStore={$UserDetails} bind:user={selectedUser} />
		{/if}
	</Modal>
{/if}
