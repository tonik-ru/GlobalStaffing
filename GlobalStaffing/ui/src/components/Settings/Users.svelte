<script lang="ts">
  import { onMount } from 'svelte';
  import {Button, SvgIcon, Table, Context, ModalHandler, Input, Label, ToggleSwitch, Dropdown} from '../../services/elements';
  import {UserSettings} from './services';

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
  let usersData;
  let openModal = false;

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
  };
  
  onMount(async() => {
    usersData = await coreSettings.getUsers();
  });

  const addUser = () => {
    openModal = true;
  }

  const editUser = (user) => {
    openModal = true;
    formData = {
      id: user.id,
      emailAddress: user.emailAddress,
      firstName: user.firstName, 
      lastName: user.lastName,
      allowTransfer: user.allowTransfer,
      allowProfiles: user.allowProfiles,
      allowInternalInvoices: user.allowInternalInvoices, 
      allowRecipient: user.allowRecipient,
      allowUser: user.allowUsers,
      allowDepositSchedule: user.allowDepositSchedule,
      allowInvoices: user.allowInvoices,
    };
  }

  const closeModal = () => {

  }

</script>

<div class="bg-white pb20 shadow-ticket">
  <div class="row p30">
    <div class="d-flex justify-content-between">
      <div>  
        <h4 class="">Users</h4>
      </div>
      <div>
        <Button size="lg" text="Invite User" icon="add-plus" iconSize="xxxxs" onClick={addUser} />
      </div>
    </div>
  </div>
  <!-- <div class="row"> -->
    <Table tiny id="usersTable" mobileColumnsIndex="0,1">
      <thead>
        <tr>
          {#each tableHeaders as header}
            <th class="{ ['Username', 'First Name', 'Last Name'].includes(header) ? '' : 'fs80'  }">{header}</th>
          {/each}
          <th class="action"></th>
        </tr>
      </thead>
  
      <tbody>
        {#if usersData && usersData.users}
          {#each usersData.users as user}
            <tr class="gridRow">
              <td>{user.username}</td>
              <td>{user.firstName}</td>
              <td>{user.lastName}</td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowTransfer? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowProfiles? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowProfiles? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowRecipient? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowUsers? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowDepositSchedule? 'checkmark-round' : ''}" /></td>
              <td class="ps-4"><SvgIcon size='xxxxxs' icon="{user.allowInvoices? 'checkmark-round' : ''}" /></td>
              <td class="action">
                <Context items={[
                  {text: "Edit", value: 1, onClick: () => editUser(user) },
                  {text: "Restrict Payees", value: 1 },
                  {text: "Change Password", value: 2, },
                  {text: "Reset 2FA", value: 1,  },
                ]} />
              </td>
            </tr>
          {/each}
        {/if}
      </tbody>
    </Table>
  <!-- </div> -->

  {#if usersData && usersData.invites}
    <h5 class="p30">Pending User Invites</h5>
    <Table tiny id="invitesTable" mobileColumnsIndex="0,1">
      <thead>
        <tr>
          <th>First Name</th>
          <th>Last Name</th>
          <th>Invited</th>
          <th>Invite Link</th>
          <th class="action"></th>
        </tr>
      </thead>

      <tbody>
          {#each usersData.invites as item}
            <tr class="gridRow">
              <td>{item.firstName}</td>
              <td>{item.lastName}</td>
              <td>{item.invited}</td>
              <td>{item.inviteLink}</td>
              <td class="action">
                <Context items={[
                  {text: "Email Invite", value: 1 },
                  {text: "Remove", value: 1,  },
                ]} />
              </td>
            </tr>
          {/each}
      </tbody>
    </Table>
  {/if}
  {#if openModal}
    <ModalHandler title="New Invitation" type="Modal" on:close={closeModal} bind:open={openModal} on:submit={()=>console.log(formData)}>
      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="Email Address:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="email"  bind:value={formData.emailAddress} disabled={formData.id ? true : false} />
        </div>
      </div>

      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="First Name:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="text" bind:value={formData.firstName} disabled={formData.id ? true : false}/>
        </div>
      </div>

      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="Last Name:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="text" bind:value={formData.lastName} disabled={formData.id ? true : false} />
        </div>
      </div>

      <div class="row mb-2">
        <div class="col-4 mt-3">
          <Label text="Invite Expires After:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Dropdown items={expires} disabled={formData.id ? true : false} />
        </div>
      </div>  
      <hr>
      
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Transfers:" className="align-middle" />
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowTransfer}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Profiles:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowProfiles}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Recipients:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowRecipient}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Transactions:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowInvoices}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Users:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowUser}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Deposits:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowDepositSchedule}/>
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Internal:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch bind:value={formData.allowInternalInvoices}/>
        </div>
      </div> 
    </ModalHandler>
  {/if}
</div>
