<script lang="ts">
  import { onMount } from 'svelte';
  import {Button, Table, Context, ModalHandler, Input, Label, ToggleSwitch, Dropdown} from '../../services/elements';
  import {Settings} from './services';

  let coreSettings = new Settings;

  let sample_data = [
    {name: 'A', address: 'address', phone: '121212'},
    {name: 'B', address: 'address', phone: '121212'},
    {name: 'C', address: 'address', phone: '121212'},
    {name: 'D', address: 'address', phone: '121212'},
    {name: 'E', address: 'address', phone: '121212'},
  ];
  let expires = [
    {value: '15', text: '15 min'},
    {value: '30', text: '30 min'},
    {value: '60', text: '1 hr'},
    {value: '120', text: '2 hr'},
    {value: '180', text: '3 hr'},
    {value: '1440', text: '1 day'},
    {value: '2880', text: '2 day'},
  ];
  
  onMount(async() => {
    await coreSettings.usersUserLookup();
  });

  let openModal = false;

  const addUser = () => {
    openModal = true;
  }
</script>

<div class="bg-white p30 shadow-ticket">
  <div class="row py-4">
    <div class="d-flex justify-content-between">
      <div>
        <h4>Users</h4>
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
          <th>Username</th>          
          <th>First Name</th>
          <th>Last Name</th>
          <th class="fs80">Transfer</th>          
          <th class="fs80">Profiles</th>
          <th class="fs80">Recipients</th>
          <th class="action"></th>
        </tr>
      </thead>
  
      <tbody>
        {#each sample_data as item}
          <tr class="gridRow">
            <td>{item.name}</td>
            <td>{item.address}</td>
            <td>{item.phone}</td>
            <td></td>
            <td></td>
            <td></td>
            <td class="action">
              <Context items={[
                {text: "Rename", value: 1,  },
                {text: "Invalidate", value: 2, }
              ]} />
            </td>
  
          </tr>
        {/each}
      </tbody>
    </Table>
  <!-- </div> -->
  {#if openModal}
    <ModalHandler title="New Invitation" type="Modal" bind:open={openModal}>
      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="Email Address:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="text" />
        </div>
      </div>

      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="First Name:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="text" />
        </div>
      </div>

      <div class="row mb-3">
        <div class="col-4 mt-2">
          <Label text="Last Name:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Input type="text" />
        </div>
      </div>

      <div class="row mb-2">
        <div class="col-4 mt-3">
          <Label text="Invite Expires After:" className="align-middle"/>
        </div>
        <div class="col-8">
          <Dropdown items={expires}/>
        </div>
      </div>  
      <hr>
      
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Transfers:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Profiles:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Recipients:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Transactions:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Users:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Deposits:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
      <div class="row mb-4">
        <div class="col-4">
          <Label text="Allow Internal:" className="align-middle"/>
        </div>
        <div class="col-8">
          <ToggleSwitch />
        </div>
      </div> 
    </ModalHandler>
  {/if}
</div>
