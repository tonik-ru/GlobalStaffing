<script>
  import { createEventDispatcher, onMount } from 'svelte';
  import {Button, Input, Dropdown, Checkbox} from '../../../services/elements';
  import {Settings, SettingsInterface} from '../services';
  
  export let customer;

  const dispatch = new createEventDispatcher();
  const coreSettings = new Settings;

  // let customer = null;
  // onMount(()=>{
  //   // console.log('Customer Information');
  //   customer = $SettingsInterface.data.customer;
  //   console.log(customer);
  // });

  // const saveData = async ()=>{
  //   console.log(customer);
  //   await coreSettings.saveCustomer(customer);
    
  // }

</script>

<div class='px-4 bg-white'>
  <h5 class='my-4'>Customer Information</h5>
  {#if customer}
  <div class="mb-3">
    <Dropdown
      label="Status:"
      bind:selectedValue={customer.activeStatus}
      items={[
				{text: "Active", value: "1", },
        {text: "Locked", value: "2", },
        {text: "View Only", value: "3",}
      ]}
      />
  </div>
  <div class="mb-3">
    <Input type="text" label= 'Title:' placeholder='title'/>
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Group:' />
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Max ETH Transaction Cost $:' placeholder='none'/>
  </div>
  
  <div class="mb-3">
    <Dropdown
      label="Language:"
      items={[{text: "English", value: "en", selected: true},]}
    />
  </div>

  <h5 class='my-4'>Backup Wallets</h5>
    <div class="mb-3">
      <Input type="text" label= 'Eth / Erc20:' bind:value={customer.backupWalletETH}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'BTC:' bind:value={customer.backupWalletBTC}/>
    </div>
    <div class="mb-3">
      <Dropdown
        label="Tier:"
        bind:selectedValue={customer.tierID}
        items={[
          {text: "Tier 1 - Single:100 / Daily:100 / Annual:500", value: "1",},
          {text: "Tier 2 - Single:1000 / Daily:1000 / Annual:10000", value: "2",},
          {text: "Tier 3 - Single:1000 / Daily:10000 / Annual:500000", value: "3",},
          {text: "Tier 4 - Single:100000 / Annual:5000000", value: "4",},
          {text: "Tier 5 - Annual:5000000", value: "5",},
          ]}
        />
  </div>
  <div class="mb-3">
    <Input type="Temporary Wallet:" label= 'Title:' bind:value={customer.tempWallet} />
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet Private Key:' placeholder='<hidden>' bind:value={customer.tempWalletPrivateKey}/>
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet Agreement Webhook:' bind:value={customer.tempWalletAgreementHook}/>
  </div>
  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet RighSignature API:' bind:value={customer.tempWalletRightSignatureAPIa}/>
  </div>
  
  <div class="mb-3">
    <Dropdown
      label="Language:"
      items={[
				{text: "English", value: "en", selected: true},]}
      />
  </div>

  <h5 class='my-4'>Wallets</h5>
    <div class="mb-3">
      <Input type="text" label= 'Balance Wallet:' bind:value= {customer.entryWallet}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Balance Wallet Private Key:' placeholder='<hidden>' bind:value={customer.entryWalletPrivateKey}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Refund Wallet:'  bind:value={customer.refundWallet}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Refund Wallet Private Key:' placeholder='<hidden>' bind:value={customer.refundWalletPrivateKey}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Service Wallet:' bind:value={customer.serviceWallet}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Service Fee %:' placeholder='1' bind:value={customer.serviceFee}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Tax Fee %:' placeholder='1' bind:value={customer.taxFee}/>
    </div>

    <h5 class='my-4'>Signer Settings</h5>
    <div class="mb-3">
      <Input type="text" label= 'Signer Name:' bind:value={customer.signerName}/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Signer Email:' bind:value={customer.signerEmail}/>
    </div>
    <div class="mb-3">
      <Checkbox text="Outgoing Agreements" bind:value={customer.outgoingAgreements}/>
    </div>
    <hr>
    <div class="mb-4">
      <Button text="Save Settings"  className="mt-3 px-4" onClick={() => dispatch('submit')} />
    </div>
    {/if}
</div>
