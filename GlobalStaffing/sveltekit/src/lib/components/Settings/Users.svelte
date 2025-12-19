<script lang="ts">
	import { onMount } from 'svelte';
	import { Button, SvgIcon, Table, Context, ModalHandler, Input, Dropdown, Grid, Checkbox, Modal, ColorCircle, Clipboard } from '$lib/services/elements';
	import EditUserModal from './UserModals/EditUserModal.svelte';
	import RestrictPayeesModal from './UserModals/RestrictPayeesModal.svelte';
	import PasswordChangeModal from './UserModals/PasswordChangeModal.svelte';
	import { UserSettings, SettingsInterface } from './services';
	import { FormatString } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { accountInformation } from '$lib/services/utilities/stores';
	import AuthCheckModal from '../modals/AuthCheck.svelte';
	import Ticket from '../elements/Ticket.svelte';
	import Search from '../elements/Search.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';

	let userSettings = new UserSettings();
	let usersWithoutLogged: any = null;
	let isMounted = false;

	onMount(async () => {
		await userSettings.getUsers();
		if ($SettingsInterface.data.users.users) {
			usersWithoutLogged = $SettingsInterface.data.users.users.filter((user) => user.id != $accountInformation.uid);
		}
		isMounted = true;
	});

	const resettingEditState = async () => {
		$SettingsInterface.states.inlineEditUser = {} as UserViewPermissions;
		await userSettings.getUsers();
	};

	let searchString = '';
	let isSearching = false;
	$: users = Array.isArray($SettingsInterface.data.users.users) ? $SettingsInterface.data.users.users : [];
	$: searchFiltered = [] as any[];
	$: if (searchString && !isSearching) {
		users = searchFiltered;
	} else {
		users = Array.isArray($SettingsInterface.data.users.users) ? $SettingsInterface.data.users.users : [];
	}

	$: showingUserPermissions = 11;
	$: if ($device.width > 1400) {
		showingUserPermissions = 13;
	} else if ($device.width > 1200) {
		showingUserPermissions = 11;
	} else if ($device.width > 900) {
		showingUserPermissions = 9;
	} else if (!$device.desktop && $device.width > 700) {
		showingUserPermissions = 10;
	} else if (!$device.desktop && $device.width > 580) {
		showingUserPermissions = 7;
	} else {
		showingUserPermissions = 0;
	}
</script>

{#if isMounted}
	{#if $SettingsInterface && $SettingsInterface.data.users}
		<div class="mb-4 flex flex-col gap-2">
			<Search items={$SettingsInterface.data.users.users} bind:searchString bind:filteredItems={searchFiltered} bind:isSearching />
		</div>
		<div class="mb-4 flex flex-col gap-2">
			{#if showingUserPermissions && users.length}
				<div class="fs80 text-muted w-full! mb-1 flex flex-row px-3" style="padding-left:10px !important; padding-right:10px !important;">
					<span class="w23 mw50">Name</span>
					<span class="w75 ms-auto flex justify-end">
						{#if users.length}
							<div class="flex flex-row gap-1">
								{#each users[0].Permissions as permission, index}
									{#if index < showingUserPermissions}
										<span data-tip={permission.label} class="fs85 lh-sm flex-1 text-center" style="max-width: 50px; width: 50px;">{permission.label}</span>
									{/if}
								{/each}
							</div>
						{/if}
					</span>
					<span class="w5">
						<span class="fs70"></span>
					</span>
				</div>
			{/if}
			{#if users.length}
				{#each users as user}
					<Ticket
						className=""
						size={$device.desktop ? 'sm' : 'lg'}
						selectable
						onClick={() => userSettings.openUser(2, user)}
						style={$device.desktop ? 'padding-left:10px !important; padding-right:10px !important;' : ''}
					>
						<div class="flex flex-row items-center gap-0">
							<div class="w23 mw70 flex flex-row items-center gap-2">
								<!-- <div class="ns">
							<ColorCircle text={user.firstName + ' ' + user.lastName} size={32} />
						</div> -->
								<div class="fs85 flex flex-col gap-0">
									<span class="t-6 lh-1">{user.firstName} {user.lastName}</span>
									<span class="text-muted fs90"
										>{user.username}
										<Clipboard clipboard={user.username} iconSize={8} size={10} className="p0" style="min-width: 15px; height:10px !important; min-height:10px; maring-top:-1px;" /></span
									>
								</div>
							</div>
							<div class="w75 ms-auto flex flex-row gap-1">
								<div class="flex flex-1 flex-row items-center justify-end gap-1">
									{#each user.Permissions as permission, index}
										{#if index < showingUserPermissions}
											<div data-tip={permission.label} class="flex flex-1 flex-col items-center justify-center gap-0" style="max-width: 50px; width: 50px;">
												<!-- <span class="fs70">{permission.id.replace('allow', '')}</span> -->
												<!-- <Checkbox data-tip={permission.label} size="sm" checked={permission.value} /> -->
												{#if permission.value}
													<SvgIcon icon="check-black" size={17} class="text-success" />
												{:else}
													<SvgIcon icon="close" size={13} class="text-muted-light" />
												{/if}
											</div>
										{/if}
									{/each}
								</div>
							</div>
							<div class="w5 mw10">
								<Context
									size="xs"
									kind="transparent"
									round={false}
									className="ms-auto"
									items={[
										{ text: 'Edit', onClick: () => userSettings.openUser(2, user) },
										{
											text: 'Restrict Payees',
											onClick: () => userSettings.getUserProfiles(user)
										},
										{
											text: 'Remove From Here',
											class: 'text-danger',
											onClick: () => userSettings.removeUser(user, false, true)
										},
										{
											text: 'Remove From All',
											class: 'text-danger',
											onClick: () => userSettings.removeUser(user, true, true)
										}
									]}
								/>
							</div>
						</div>
					</Ticket>
				{/each}
			{:else}
				<div class="flex flex-col gap-2">
					<span class="fs80 t-6">No users found</span>
				</div>
			{/if}
		</div>
	{/if}
{:else}
	<ActivityLoader />
{/if}

<!-- Pending Users -->
{#if $SettingsInterface.data.users && $SettingsInterface.data.users.invites.length}
	<h6 class="mt-4 mb-2 flex flex-row gap-1">
		<span class="fs90">Pending User Invites</span>
		<span class="fs90 text-muted-light">({$SettingsInterface.data.users.invites.length})</span>
	</h6>
	<div class="fs90">
		<Grid
			modeMobile="table"
			mobileColumnsIndex="0,1"
			headerItems={[{ text: 'First Name', class: 'pl10' }, { text: 'Last Name' }, { text: 'Invited' }, { text: 'Invite Link' }, { text: '', class: 'action' }]}
		>
			{#if $SettingsInterface && $SettingsInterface.data.users}
				{#each $SettingsInterface.data.users.invites as user}
					<div class="g-r">
						<div class="g-c pl10">{user.firstName}</div>
						<div class="g-c">{user.lastName}</div>
						<div class="g-c">{FormatString.Date(user.createDate)}</div>
						<div class="g-c">
							<div class="flex">
								<Input size="sm" componentClass="form-control-sm" type="text" readonly value="{location.origin}/login?invite={user.inviteData}" />
								<Button size="sm" clipboard={location.origin + '/login?invite=' + user.inviteData} icon="clipboard" kind="default" className="ml-1 form-control-sm" />
							</div>
						</div>

						<div class="g-c action">
							<Context
								round={false}
								items={[
									{
										text: 'Email Invite',
										onClick: () => userSettings.emailInvite(user.id),
										class: `${new Date(user.expireDate).getTime() < new Date().getTime() ? 'disabled' : ''}`
									},
									{
										text: 'Remove',
										onClick: () => userSettings.removeInvite(user)
									}
								]}
							/>
						</div>
					</div>
				{/each}
			{/if}
		</Grid>
	</div>
{/if}
{#if !$device.desktop}
	<div class="flex flex-col gap-1">
		<Button size="lg" kind="primary" className="" text="Invite New User" onClick={() => userSettings.openUser(1)} />
	</div>
{/if}

{#if $accountInformation.isMasterUser}
	<div class="mb-4">
		<div class="db mp10 borderRadius bg-lightgrey p-3" style="max-width: 430px;">
			<h6 class="mb-3">Master User Settings</h6>
			<p style="margin-bottom: 10px;">Change Master User to:</p>
			<div class="set_u_mstr flex flex-row gap-1" style="max-width:400px;">
				<Dropdown
					bind:selectedValue={$SettingsInterface.data.changeMasterUserID}
					placeholder="Select Master User"
					items={usersWithoutLogged || []}
					required="silent"
					itemsConstructor="text:username,value:id"
				/>
				<Button text="Change" validate="set_u_mstr" size="lg" onClick={() => userSettings.changeMasterUser(true)} />
			</div>
		</div>
	</div>
{/if}

<!-- these are general modals used for all user actions -->
{#if $SettingsInterface && $SettingsInterface.modal.open && $SettingsInterface.modal.name && !['RemoveInvite', 'Reset2FA'].includes($SettingsInterface.modal.name)}
	<ModalHandler
		contentClass="pb-0"
		footClass="py-3"
		title={$SettingsInterface.modal.title}
		kind="crystal"
		actionText="Confirm"
		on:close={() => userSettings.modalClose(false)}
		open={true}
		keepOpen
		on:submit={() => userSettings.saveUser($SettingsInterface.modal.name)}
	>
		{#if ['EditUserModal', 'inviteUserModal'].includes($SettingsInterface.modal.name)}
			<EditUserModal />
		{/if}
		{#if $SettingsInterface.modal.name == 'RestrictPayeesModal'}
			<RestrictPayeesModal profiles={$SettingsInterface.data.profiles} />
		{/if}
		{#if $SettingsInterface.modal.name == 'PasswordChangeModal'}
			<PasswordChangeModal />
		{/if}
	</ModalHandler>
{/if}

<!-- this is auth check modal, which will handle all types of required auth check -->
{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
	<AuthCheckModal
		on:close={() => userSettings.modalClose(true)}
		bind:open={$SettingsInterface.states.authenticate}
		bind:data={$SettingsInterface.data.authentication}
		on:submit={() => userSettings.saveUser($SettingsInterface.modal.name)}
	/>
{/if}

<!-- this modal only for showing success message -->
<!-- {#if $SettingsInterface.states.saveSuccess}
	<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
{/if} -->

{#if $SettingsInterface.states.emailInvite}
	<ModalHandler title="User Invite" type="success" on:close bind:open={$SettingsInterface.states.emailInvite} text="User invite was created and sent" />
{/if}

{#if $SettingsInterface.modal.ask}
	<Modal
		title={$SettingsInterface.modal.title}
		bind:open={$SettingsInterface.modal.ask}
		on:submit={() => $SettingsInterface.modal.onSubmit()}
		text={$SettingsInterface.modal.text}
		kind=""
		widget
		actionKind="danger round"
		actionText="Remove"
		componentClass="text-center"
	/>
{/if}

{#if $SettingsInterface.modal.changeMaster}
	<ModalHandler
		title="Change Master User"
		bind:open={$SettingsInterface.modal.changeMaster}
		on:submit={() => userSettings.changeMasterUser()}
		text="Are you sure to change your master user?"
		kind="crystal"
		widget
		actionKind="success"
		actionText="Confirm"
		componentClass="text-center"
	/>
{/if}

<style>
	:global(.ml-1) {
		margin-left: 0.25rem !important;
	}
</style>
