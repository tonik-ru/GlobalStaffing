<script lang="ts">
    import { onMount } from 'svelte';
    import { Button, SvgIcon, Table, Context, ModalHandler, Input } from '../../services/elements';
    import EditUserModal from './UserModals/EditUserModal.svelte';
    import RestrictPayeesModal from './UserModals/RestrictPayeesModal.svelte';
    import PasswordChangeModal from './UserModals/PasswordChangeModal.svelte';
    import { UserSettings, SettingsInterface } from './services';
    import { FormatString } from '../../services/utilities/format';
    import { CUSTOM_DOMAIN } from '../../services/utilities/urls';
    import AuthCheckModal from '../modals/AuthCheck.svelte';

    let userSettings = new UserSettings();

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
    });

    let singleModalMessage = null;
    $: {
        if ($SettingsInterface.states.emailInvite || $SettingsInterface.states.userInvite) {
            singleModalMessage = 'User invite was created and sent';
        }
    }
</script>

<div class="bg-white pb20 shadow-ticket">
    <div class="row p30">
        <div class="d-flex justify-content-between">
            <div>
                <h4 class="">Users</h4>
            </div>
            <div>
                <Button
                    size="lg"
                    text="Invite User"
                    icon="add-plus"
                    iconSize="xxxxs"
                    onClick={() => userSettings.openUser(1)} />
            </div>
        </div>
    </div>
    <!-- <div class="row"> -->
    <Table tiny id="usersTable" mobileColumnsIndex="0,1,2">
        <thead>
            <tr>
                {#each tableHeaders as header}
                    <th
                        class="{['First Name', 'Last Name', 'Username'].includes(header)
                            ? ''
                            : 'fs80'} {header == 'Username' ? 'pl25' : ''}">{header}</th>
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
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowTransfer ? 'checkmark-round' : ''} /></td>
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowProfiles ? 'checkmark-round' : ''} /></td>
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowRecipient ? 'checkmark-round' : ''} /></td>
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowInvoices ? 'checkmark-round' : ''} /></td>
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowUsers ? 'checkmark-round' : ''} /></td>
                        <td class="ps-4">
                            <SvgIcon
                                size="xxxxxs"
                                icon={user.allowDepositSchedule ? 'checkmark-round' : ''} /></td>
                        <!-- <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowInternalInvoices? 'checkmark-round' : ''}" /></td> -->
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
                                        onClick: () => userSettings.removeUser(user),
                                    },
                                    {
                                        text: 'Remove From All',
                                        class: 'text-danger',
                                        onClick: () => userSettings.removeUser(user, true),
                                    },
                                ]} />
                        </td>
                    </tr>
                {/each}
            {/if}
        </tbody>
    </Table>
    <!-- </div> -->

    {#if $SettingsInterface.data.users && $SettingsInterface.data.users.invites.length}
        <h5 class="p30">Pending User Invites</h5>
        <Table tiny id="invitesTable" mobileColumnsIndex="0,1">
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
                            <Input
                                componentClass="form-control-sm"
                                type="text"
                                readonly
                                value="{CUSTOM_DOMAIN}/login?invite={user.inviteData}" />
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
                                        onClick: () => userSettings.removeInvite(user),
                                    },
                                ]} />
                        </td>
                    </tr>
                {/each}
            </tbody>
        </Table>
    {/if}

    <!-- these are general modals used for all user actions -->
    {#if $SettingsInterface && $SettingsInterface.modal.open && $SettingsInterface.modal.name && !['RemoveInvite', 'Reset2FA'].includes($SettingsInterface.modal.name)}
        <ModalHandler
            title={$SettingsInterface.modal.title}
            type="Modal"
            on:close={() => userSettings.modalClose(false)}
            open={true}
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
        <ModalHandler
            title="Save Successful"
            type="Modal"
            kind="success"
            bind:open={$SettingsInterface.states.saveSuccess} />
    {/if}

    {#if $SettingsInterface.states.emailInvite}
        <ModalHandler
            title="User Invite"
            type="Modal"
            kind="success"
            on:close
            bind:open={$SettingsInterface.states.emailInvite}
            text="User invite was created and sent" />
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

    <!--  {#if $SettingsInterface.states.payeesRestrict && singleModalMessage}
    	<ModalHandler title="Restrict Payees" type="Modal" kind="success" on:close={() => {singleModalMessage = null}} bind:open={$SettingsInterface.states.payeesRestrict} text={singleModalMessage}/>      
  	{/if} -->

    <!-- {#if $SettingsInterface.modal.error && $SettingsInterface.modal.open && $SettingsInterface.modal.type == 'error' }
		<ModalHandler text={$SettingsInterface.modal.text} type="Modal" kind="error" bind:open={$SettingsInterface.modal.error} />
	{/if} -->
</div>
