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

  let userSettings = new UserSettings;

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
  
  //let openModal = false;
  //let needAuthCheck = false;
  let authObject = {};
  //let modalName;
  //let modalTitle = '';
    //let userObject;
  let profileIds;

//   let formData = {
//     id: '',
//     allowDepositSchedule: '',
//     allowInternalInvoices: '',
//     allowInvoices: '',
//     allowProfiles: '',
//     allowRecipient: '',
//     allowTransfer: '',
//     allowUser: '',
//     emailAddress: '',
//     firstName: '', 
//     lastName: '',
//     inviteExpireMin: 15,
//     status: '',
//   };
  
  onMount(async() => {
    await userSettings.getUsers();
  });

  let singleModalMessage = null;
  $:{
    if($SettingsInterface.states.emailInvite || $SettingsInterface.states.userInvite){
      singleModalMessage = 'User invite was created and sent';
    }
  }

//   const inviteUser = () => {
//     //openModal = true;
//     //modalName = 'inviteUserModal';
//     //modalTitle = 'Invite User';
//   }

//   const editUser = (user) => {
//     //userObject = user;
//     //$SettingsInterface.data.userData = user;
//     //openModal = true;
//     //modalName = 'EditUserModal';
//     //modalTitle = 'Edit User';


//     // formData = {
//     //   id: user.id,
//     //   emailAddress: user.emailAddress,
//     //   firstName: user.firstName, 
//     //   lastName: user.lastName,    
//     //   inviteExpireMin: user.inviteExpireMin,
//     //   allowTransfer: user.allowTransfer,
//     //   allowProfiles: user.allowProfiles,
//     //   allowInternalInvoices: user.allowInternalInvoices, 
//     //   allowRecipient: user.allowRecipient,
//     //   allowUser: user.allowUsers,
//     //   allowDepositSchedule: user.allowDepositSchedule,
//     //   allowInvoices: user.allowInvoices,
//     //   status: user.status,
//     // };
//   }

  const closeModal = () => {
    //formData.id = null;
    //modalName = '';
    //needAuthCheck = false;
    //userObject = null;
  }

  const changePassword = (user) => {
    //openModal = true;
    //modalName = 'PasswordChangeModal';
    //modalTitle = 'Change Password';
  }

  const restrictPayees = async (user) => {
    //userObject = user;
    await userSettings.getUserProfiles(user);
    //openModal = true;
    //modalName = 'RestrictPayeesModal';
    //modalTitle = `Restrict Payees for "${user.username}"`;

  }

//   const submitModal = async () => {
//     let res;
//     if(modalName === 'inviteUserModal') {
//       await userSettings.inviteUser(formData);
//     }else if(modalName === 'EditUserModal') {
//       res = await userSettings.updateUser(formData);
//       handleAuthCheck(res);
//     }
//     else if(modalName === 'PasswordChangeModal') {
//       await userSettings.changePassword(formData);
//     } else if(modalName === 'RestrictPayeesModal') {
//       console.log(profileIds);
//       if(profileIds != null || profileIds != undefined) {
//         await userSettings.saveUserProfiles(userObject.id, profileIds);
//       }
//     }
//     // openModal = false;
//     await userSettings.getUsers();

//   }

  let removeRes;
  let removeUser;

  const handleRemoveInvite = async (user, authentication?) => {
    removeUser = user; // store for later use on modal    
    await userSettings.removeInvite(user, authentication? authentication : {});
    // handleAuthCheck(removeRes);
    // await coreSettings.getUsers();

  }
  
//   const handleAuthCheck = async (res) => {
//     if(res && res.authentication){
//       authObject = res.authentication;
//       //openModal = true;
//       //needAuthCheck = true;
//       return;
//     }
//   }

</script>

<div class="bg-white pb20 shadow-ticket">
  <div class="row p30">
    <div class="d-flex justify-content-between">
      <div>  
        <h4 class="">Users</h4>
      </div>
      <div>
        <Button size="lg" text="Invite User" icon="add-plus" iconSize="xxxxs" onClick={()=>userSettings.openUser(1)} />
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
              <!-- <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowInternalInvoices? 'checkmark-round' : ''}" /></td> -->
              <td class="action">
                <Context items={[
                  {text: "Edit", onClick: () => userSettings.openUser(2,user) },
                  {text: "Restrict Payees", onClick: () => restrictPayees(user) },
                  {text: "Change Password", onClick: () => changePassword(user) },
                  {text: "Reset 2FA", onClick: () => userSettings.reset2FA(user.id)  },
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
                  {text: "Email Invite", onClick: () => userSettings.emailInvite(user.id) },
                  {text: "Remove", onClick: () => handleRemoveInvite(user) },
                ]} />
              </td>
            </tr>
          {/each}
      </tbody>
    </Table>
  {/if}
  
  <!-- these are general modals used for all user actions -->
  {#if $SettingsInterface && $SettingsInterface.modal.open && $SettingsInterface.modal.name}
    <ModalHandler title={$SettingsInterface.modal.title} type="Modal" on:close={()=>userSettings.modalClose()} open={true} on:submit={()=> userSettings.saveUser($SettingsInterface.modal.name) }>
      {#if ['EditUserModal', 'inviteUserModal'].includes($SettingsInterface.modal.name)}
        <EditUserModal />
      {/if}
      {#if $SettingsInterface.modal.name == 'RestrictPayeesModal'}
        <RestrictPayeesModal profiles={$SettingsInterface.data.profiles} bind:ids={profileIds} />
      {/if}
      {#if $SettingsInterface.modal.name == 'PasswordChangeModal'}
        <PasswordChangeModal/>
      {/if}
    </ModalHandler>
  {/if}
  
    <!-- this is auth check modal, which will handle all types of required auth check -->
    {#if $SettingsInterface.data.userData && $SettingsInterface.states.authenticate && $SettingsInterface.data.userData.authentication && $SettingsInterface.modal.name}
        <AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.userData.authentication} on:submit={()=> userSettings.saveUser($SettingsInterface.modal.name)} />
    {/if}
  
	<!-- {#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication }
		<AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close={() => userSettings.modalClose() } on:submit={()=> userSettings.reset2FA()} />
	{/if} -->
  <!-- this modal only for showing success message -->
    {#if $SettingsInterface.states.saveSuccess}
		<ModalHandler title="Save Successful" type="Modal" kind="success" bind:open={$SettingsInterface.states.saveSuccess} />
		
	{/if}
  <!-- {#if $SettingsInterface.states.emailInvite && singleModalMessage}
    <ModalHandler title="User Invite" type="Modal" kind="success" on:close={() =>{singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.emailInvite} text={singleModalMessage}/>
      
  {/if} -->
<!-- 
  {#if $SettingsInterface.states.userInvite && singleModalMessage}
    <ModalHandler title="User Invite" type="Modal" kind="success" on:close={() => {singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.userInvite} text={singleModalMessage}/>
      
  {/if} -->

  <!-- {#if $SettingsInterface.states.payeesRestrict && singleModalMessage}
    <ModalHandler title="Restrict Payees" type="Modal" kind="success" on:close={() => {singleModalMessage = null; openModal=false}} bind:open={$SettingsInterface.states.payeesRestrict} text={singleModalMessage}/>
      
  {/if} -->

</div>
