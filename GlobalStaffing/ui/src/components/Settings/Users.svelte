<script lang="ts">
	import { onMount } from 'svelte';
	import { Button, SvgIcon, Table, Context, ModalHandler, Input, Dropdown, DataGrid, Checkbox } from '../../services/elements';
	import EditUserModal from './UserModals/EditUserModal.svelte';
	import RestrictPayeesModal from './UserModals/RestrictPayeesModal.svelte';
	import PasswordChangeModal from './UserModals/PasswordChangeModal.svelte';
	import { UserSettings, SettingsInterface } from './services';
	import { FormatString } from '../../services/utilities/format';
	import { device } from '../../services/utilities/general';
	import { accountInformation } from '../../services/utilities/stores';
	import AuthCheckModal from '../modals/AuthCheck.svelte';

	let userSettings = new UserSettings(),
		usersWithoutLogged = null;

	let tableHeaders = [
		'Username',
		'First Name',
		'Last Name',
		'Transfers',
		'Profiles',
		'Recipients',
		'Transactions',
		'Users',
		'Deposits',
		// 'Invoices'
	];

	onMount(async () => {
		await userSettings.getUsers();
		if ($SettingsInterface.data.users.users) {
			usersWithoutLogged = $SettingsInterface.data.users.users.filter((user) => user.id != $accountInformation.uid);
		}
	});

	const resettingEditState = async () => {
		$SettingsInterface.states.inlineEditUser = null;
		await userSettings.getUsers();
	};
</script>

<div class="bg-white pb20 shadow-ticket msn">
	<div class="row p-4">
		<div class="d-flex justify-content-between">
			<div>
				<h4 class="">Users</h4>
			</div>
			<div>
				<Button size="lg" text="Invite User" icon="add-plus" iconSize="xxxxs" onClick={() => userSettings.openUser(1)} />
			</div>
		</div>
	</div>

	<DataGrid
		mobileFlex={false}
		noApiSorting
		mobileColumnsIndex="0,1,2"
		sortableColumnsIndex="0,1,2"
		allowHorizontalScroll
		dynamicHeaders={[
			{ text: 'Username' },
			{ text: 'First Name' },
			{ text: 'Last Name' },
			{ text: 'Transfers', class: 'fs80 p0 text-center' },
			{ text: 'Profiles', class: 'fs80 p0 text-center' },
			{ text: 'Recipients', class: 'fs80 p0 text-center' },
			{ text: 'Transactions', class: 'fs80 p0 text-center' },
			{ text: 'Users', class: 'fs80 p0 text-center' },
			{ text: 'Deposits', class: 'fs80 p0 text-center' },
			{ text: '', class: 'action' },
		]}>
		{#if $SettingsInterface && $SettingsInterface.data.users}
			{#each $SettingsInterface.data.users.users as user}
				<div class="g-r">
					<div class="g-c pl25">{user.username}</div>
					<div class="g-c">{user.firstName}</div>
					<div class="g-c">{user.lastName}</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowTransfer} className="ms-3" />
					</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowProfiles} className="ms-3" />
					</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowRecipient} className="ms-3" />
					</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowInvoices} className="ms-3" />
					</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowUsers} className="ms-3" />
					</div>
					<div class="g-c p0 text-center align-vm ">
						<Checkbox on:checked={() => ($SettingsInterface.states.inlineEditUser = user)} bind:checked={user.allowDepositSchedule} className="ms-3" />
					</div>

					<div class="g-c action">
						{#if $SettingsInterface.states.inlineEditUser && user.id == $SettingsInterface.states.inlineEditUser.id}
							<div class="d-flex flex-row gap-2">
								<Button size="sm" text="Save" onClick={() => userSettings.saveUser('EditUserModal', user)} />
								<Button size="sm" iconSize="xxxxs" kind="default" icon="close" iconOnly onClick={() => resettingEditState()} />
							</div>
						{:else}
							<Context
								items={[
									{ text: 'Edit', onClick: () => userSettings.openUser(2, user) },
									{
										text: 'Restrict Payees',
										onClick: () => userSettings.getUserProfiles(user),
									},
									{
										text: 'Change Password',
										onClick: () => userSettings.changePassword(true),
									},
									{
										text: 'Reset 2FA',
										onClick: () => userSettings.reset2FA(user),
									},
									{
										text: 'Remove From Here',
										class: 'text-danger',
										onClick: () => userSettings.removeUser(user, false, true),
									},
									{
										text: 'Remove From All',
										class: 'text-danger',
										onClick: () => userSettings.removeUser(user, true, true),
									},
								]} />
						{/if}
					</div>
				</div>
			{/each}
		{/if}
	</DataGrid>

	<!-- <Table tiny id="usersTable" mobileColumnsIndex="0,1,2">
		<thead>
			<tr>
				{#each tableHeaders as header}
					<th class="{['First Name', 'Last Name', 'Username'].includes(header) ? '' : 'fs80'} {header == 'Username' ? 'pl25' : ''}">{header}</th>
				{/each}
				<th class="action" />
			</tr>
		</thead>

		<tbody>
			{#if $SettingsInterface && $SettingsInterface.data.users}
				{#each $SettingsInterface.data.users.users as user}
					<tr class="gridRow">
						<td class="pl25">{user.username}</td>
						<td>{user.firstName}</td>
						<td>{user.lastName}</td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowTransfer ? 'checkmark-round' : ''} /></td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowProfiles ? 'checkmark-round' : ''} /></td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowRecipient ? 'checkmark-round' : ''} /></td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowInvoices ? 'checkmark-round' : ''} /></td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowUsers ? 'checkmark-round' : ''} /></td>
						<td class="ps-4"> <SvgIcon size="xxxxxs" icon={user.allowDepositSchedule ? 'checkmark-round' : ''} /></td>
						<td class="action">
							<Context
								items={[
									{ text: 'Edit', onClick: () => userSettings.openUser(2, user) },
									{
										text: 'Restrict Payees',
										onClick: () => userSettings.getUserProfiles(user),
									},
									{
										text: 'Change Password',
										onClick: () => userSettings.changePassword(true),
									},
									{
										text: 'Reset 2FA',
										onClick: () => userSettings.reset2FA(user),
									},
									{
										text: 'Remove From Here',
										class: 'text-danger',
										onClick: () => userSettings.removeUser(user, false, true),
									},
									{
										text: 'Remove From All',
										class: 'text-danger',
										onClick: () => userSettings.removeUser(user, true, true),
									},
								]} />
						</td>
					</tr>
				{/each}
			{/if}
		</tbody>
	</Table> -->

	{#if $accountInformation.isMasterUser}
		<div class="px-4">
			<div class="db p-4 mp10 borderRadius bg-lightgrey" style="max-width: 430px;">
				<h5 class="mb-3">Master User Settings</h5>
				<p style="margin-bottom: 10px;">Change Master User to:</p>
				<div class="set_u_mstr d-flex flex-row gap-1" style="max-width:400px;">
					<Dropdown
						bind:selectedValue={$SettingsInterface.data.changeMasterUserID}
						placeholder="Select Master User"
						items={usersWithoutLogged || []}
						required="silent"
						itemsConstructor="text:username,value:id" />
					<Button text="Change" validate="set_u_mstr" size="lg" onClick={() => userSettings.changeMasterUser(true)} />
				</div>
			</div>
		</div>
	{/if}

	<!-- Pending Users -->
	{#if $SettingsInterface.data.users && $SettingsInterface.data.users.invites.length}
		<h5 class="p-4">Pending User Invites</h5>
		<DataGrid
			mobileFlex={false}
			mobileColumnsIndex="0,1"
			dynamicHeaders={[{ text: 'First Name', class: 'pl25' }, { text: 'Last Name' }, { text: 'Invited' }, { text: 'Invite Link' }, { text: '', class: 'action' }]}>
			{#if $SettingsInterface && $SettingsInterface.data.users}
				{#each $SettingsInterface.data.users.invites as user}
					<div class="g-r">
						<div class="g-c pl25">{user.firstName}</div>
						<div class="g-c">{user.lastName}</div>
						<div class="g-c">{FormatString.Date(user.createDate)}</div>
						<div class="g-c">
							<!-- <Input componentClass="form-control-sm" type="text" readonly value="{location.origin}/login?invite={user.inviteData}" /> -->
							<a href="{location.origin}/login?invite={user.inviteData}" target="_blank">{user.inviteData}</a><Button clipboard={location.origin+"/login?invite="+user.inviteData} size="sm" icon="clipboard" kind="default" className="ml-2"></Button>
							
						</div>

						<div class="g-c action">
							<Context
								items={[
									{
										text: 'Email Invite',
										onClick: () => userSettings.emailInvite(user.id),
										class: `${new Date(user.expireDate).getTime() < new Date().getTime() ? 'disabled' : ''}`,
									},
									{
										text: 'Remove',
										onClick: () => userSettings.removeInvite(user, true),
									},
								]} />
						</div>
					</div>
				{/each}
			{/if}
		</DataGrid>

		<!-- <Table tiny id="invitesTable" mobileColumnsIndex="0,1">
			<thead>
				<tr>
					<th class="pl25">First Name</th>
					<th>Last Name</th>
					<th>Invited</th>
					<th>Invite Link</th>
					<th class="action" />
				</tr>
			</thead>

			<tbody>
				{#each $SettingsInterface.data.users.invites as user}
					<tr class="gridRow">
						<td class="pl25">{user.firstName}</td>
						<td>{user.lastName}</td>
						<td>{FormatString.Date(user.createDate)}</td>
						<td>
							<Input componentClass="form-control-sm" type="text" readonly value="{location.origin}/login?invite={user.inviteData}" />
						</td>
						<td class="action">
							<Context
								items={[
									{
										text: 'Email Invite',
										onClick: () => userSettings.emailInvite(user.id),
									},
									{
										text: 'Remove',
										onClick: () => userSettings.removeInvite(user, true),
									},
								]} />
						</td>
					</tr>
				{/each}
			</tbody>
		</Table> -->
	{/if}

	<!-- these are general modals used for all user actions -->
	{#if $SettingsInterface && $SettingsInterface.modal.open && $SettingsInterface.modal.name && !['RemoveInvite', 'Reset2FA'].includes($SettingsInterface.modal.name)}
		<ModalHandler
			title={$SettingsInterface.modal.title}
			type="Modal"
			on:close={() => userSettings.modalClose(false)}
			open={true}
			keepOpen
			on:submit={() => userSettings.saveUser($SettingsInterface.modal.name)}>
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
			on:submit={() => userSettings.saveUser($SettingsInterface.modal.name)} />
	{/if}

	<!-- this modal only for showing success message -->
	{#if $SettingsInterface.states.saveSuccess}
		<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
	{/if}

	{#if $SettingsInterface.states.emailInvite}
		<ModalHandler title="User Invite" type="success" on:close bind:open={$SettingsInterface.states.emailInvite} text="User invite was created and sent" />
	{/if}

	{#if $SettingsInterface.modal.ask}
		<ModalHandler
			title={$SettingsInterface.modal.title}
			bind:open={$SettingsInterface.modal.ask}
			on:submit={() => $SettingsInterface.modal.onSubmit()}
			text={$SettingsInterface.modal.text}
			type="Modal"
			widget
			kind=""
			actionKind="danger"
			actionText="Remove"
			componentClass="text-center" />
	{/if}

	{#if $SettingsInterface.modal.changeMaster}
		<ModalHandler
			title="Change Master User"
			bind:open={$SettingsInterface.modal.changeMaster}
			on:submit={() => userSettings.changeMasterUser()}
			text="Are you sure to change your master user?"
			type="Modal"
			widget
			kind=""
			actionKind="success"
			actionText="Confirm"
			componentClass="text-center" />
	{/if}
</div>
<style>
	:global(.ml-2){
		margin-left: 0.55rem !important;
	}
</style>