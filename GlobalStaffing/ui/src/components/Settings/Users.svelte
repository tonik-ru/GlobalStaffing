<script lang="ts">
  import { onMount } from 'svelte';
  import {Button, SvgIcon, Table, Context, ModalHandler, Input, Label, ToggleSwitch, Dropdown} from '../../services/elements';
  import EditUserModal from './UserModals/EditUserModal.svelte';
  import RestrictPayeesModal from './UserModals/RestrictPayeesModal.svelte';
  import PasswordChangeModal from './UserModals/PasswordChangeModal.svelte';
  import {UserSettings, SettingsInterface} from './services';
  import { FormatString } from '../../services/utilities/format';
  import { CUSTOM_DOMAIN } from '../../services/utilities/urls';
  import AuthCheckModal from '../modals/AuthCheck.svelte';

  let coreSettings = new UserSettings;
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
    'Invoices'
  ];
  
  let openModal = false;
  let needAuthCheck = false;
  let authObject = {};
  let modalName;
  let modalTitle = '';
  let userObject;
  let profileIds;

  let expires = [
    {value: '15', text: '15 min'},
    {value: '30', text: '30 min'},
    {value: '60', text: '1 hr'},
    {value: '120', text: '2 hr'},
    {value: '180', text: '3 hr'},
    {value: '1440', text: '1 day'},
    {value: '2880', text: '2 day'},
  ];
  
  let formData = {
    id: '',
    allowDepositSchedule: '',
    allowInternalInvoices: '',
    allowInvoices: '',
    allowProfiles: '',
    allowRecipient: '',
    allowTransfer: '',
    allowUser: '',
    emailAddress: '',
    firstName: '', 
    lastName: '',
    inviteExpireMin: 15,
    status: '',
  };
  
  onMount(async() => {
    await coreSettings.getUsers();
  });

  let singleModalMessage = null;
  $:{
    if($SettingsInterface.states.emailInvite || $SettingsInterface.states.userInvite){
      singleModalMessage = 'User invite was created and sent';
    }

  }

  const inviteUser = () => {
    openModal = true;
    modalName = 'inviteUserModal';
    modalTitle = 'Invite User';
  }

  const editUser = (user) => {
    userObject = user;
    openModal = true;
    modalName = 'EditUserModal';
    modalTitle = 'Edit User';

    formData = {
      id: user.id,
      emailAddress: user.emailAddress,
      firstName: user.firstName, 
      lastName: user.lastName,    
      inviteExpireMin: user.inviteExpireMin,
      allowTransfer: user.allowTransfer,
      allowProfiles: user.allowProfiles,
      allowInternalInvoices: user.allowInternalInvoices, 
      allowRecipient: user.allowRecipient,
      allowUser: user.allowUsers,
      allowDepositSchedule: user.allowDepositSchedule,
      allowInvoices: user.allowInvoices,
      status: user.status,
    };
  }

  const closeModal = () => {
    formData.id = null;
    modalName = '';
    needAuthCheck = false;
    userObject = null;
  }

  const changePassword = (user) => {
    openModal = true;
    modalName = 'PasswordChangeModal';
    modalTitle = 'Change Password';
  }

  const restrictPayees = async (user) => {
    userObject = user;
    await coreSettings.getUserProfiles(user.id);
    openModal = true;
    modalName = 'RestrictPayeesModal';
    modalTitle = `Restrict Payees for "${user.username}"`;

  }

  const submitModal = async () => {
    let res;
    if(modalName === 'inviteUserModal') {
      await coreSettings.inviteUser(formData);
    }else if(modalName === 'EditUserModal') {
      res = await coreSettings.updateUser(formData);
      handleAuthCheck(res);
    }
    else if(modalName === 'PasswordChangeModal') {
      await coreSettings.changePassword(formData);
    } else if(modalName === 'RestrictPayeesModal') {
      console.log(profileIds);
      if(profileIds != null || profileIds != undefined) {
        await coreSettings.saveUserProfiles(userObject.id, profileIds);
      }
    }
    // openModal = false;
    await coreSettings.getUsers();

  }
  let removeRes;
  let removeUser;
  let authCheck;

  const handleRemoveInvite = async (user, authentication?) => {
    removeUser = user; // store for later use on modal    
    removeRes= await coreSettings.removeInvite(user, authentication? authentication : {});
    handleAuthCheck(removeRes);
    // await coreSettings.getUsers();

  }
  
  const handleAuthCheck = async (res) => {
    var hasAuthCheck = Object.keys(res.authentication).some(k => res.authentication[k]);
    console.log(hasAuthCheck)
    if(hasAuthCheck){
      authObject = res.authentication;
      openModal = true;
      needAuthCheck = true;
      return;
    }
  }


  const submitAuthCheck = async () => {
    if(removeUser){
      await handleRemoveInvite(removeUser, authCheck);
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
        <Button size="lg" text="Invite User" icon="add-plus" iconSize="xxxxs" onClick={inviteUser} />
      </div>
    </div>
  </div>
  <!-- <div class="row"> -->
    <Table tiny id="usersTable" mobileColumnsIndex="0,1">
      <thead>
        <tr>
          {#each tableHeaders as header}
            <th class="{ ['First Name', 'Last Name', 'Username'].includes(header) ? '' : 'fs80'  } {header == 'Username' ? 'pl25' : ''}">{header}</th>
          {/each}
          <th class="action"></th>
        </tr>
      </thead>
  
      <tbody>
        {#if $SettingsInterface && $SettingsInterface.data.users}
          {#each $SettingsInterface.data.users.users as user}
            <tr class="gridRow">
              <td class="pl25">{user.username}</td>
              <td>{user.firstName}</td>
              <td>{user.lastName}</td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowTransfer? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowProfiles? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowRecipient? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowInvoices? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowUsers? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowDepositSchedule? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowInternalInvoices? 'checkmark-round' : ''}" /></td>
              <td class="action">
                <Context items={[
                  {text: "Edit", onClick: () => editUser(user) },
                  {text: "Restrict Payees", onClick: () => restrictPayees(user) },
                  {text: "Change Password", onClick: () => changePassword(user) },
                  {text: "Reset 2FA", value: 1,  },
                  {text: "Remove From Here", class: "text-danger" },
                  {text: "Remove From All",  class: "text-danger" },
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
          <th class="action"></th>
        </tr>
      </thead>

      <tbody>
          {#each $SettingsInterface.data.users.invites as user}
            <tr class="gridRow">
              <td class="pl25">{user.firstName}</td>
              <td>{user.lastName}</td>
              <td>{FormatString.Date(user.createDate) }</td>
              <td>
                <Input componentClass="form-control-sm" type="text" readonly value="{CUSTOM_DOMAIN}/login?invite={user.inviteData}" />
              </td>
              <td class="action">
                <Context items={[
                  {text: "Email Invite", onClick: () => coreSettings.emailInvite(user.id) },
                  {text: "Remove", onClick: () => handleRemoveInvite(user) },
                ]} />
              </td>
            </tr>
          {/each}
      </tbody>
    </Table>
  {/if}
  
  <!-- these are general modals used for all user actions -->
  {#if openModal && modalName}
    <ModalHandler title={modalTitle} type="Modal" on:close={closeModal} bind:open={openModal} on:submit={()=> submitModal() }>
      {#if ['EditUserModal', 'inviteUserModal'].includes(modalName)}
        <EditUserModal bind:expires bind:formData />
      {/if}
      {#if modalName == 'RestrictPayeesModal'}
        <RestrictPayeesModal profiles={$SettingsInterface.data.profiles} bind:ids={profileIds} />
      {/if}
      {#if modalName == 'PasswordChangeModal'}
        <PasswordChangeModal/>
      {/if}
    </ModalHandler>
  {/if}
  
  <!-- this is auth check modal, which will handle all types of required auth check -->
  {#if openModal && needAuthCheck}
    <AuthCheckModal bind:authCheck bind:needToCheck={authObject} on:close={() => needAuthCheck = false} bind:openModal={needAuthCheck} on:submit={()=> submitAuthCheck() } />

  {/if}
  
  <!-- this modal only for showing success message -->
  {#if $SettingsInterface.states.emailInvite && singleModalMessage}
    <ModalHandler title="User Invite" type="Modal" kind="success" on:close={() =>{singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.emailInvite} text={singleModalMessage}/>
      
  {/if}

  {#if $SettingsInterface.states.userInvite && singleModalMessage}
    <ModalHandler title="User Invite" type="Modal" kind="success" on:close={() => {singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.userInvite} text={singleModalMessage}/>
      
  {/if}

  {#if $SettingsInterface.states.payeesRestrict && singleModalMessage}
    <ModalHandler title="Restrict Payees" type="Modal" kind="success" on:close={() => {singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.payeesRestrict} text={singleModalMessage}/>
      
  {/if}

</div>
