<script>
  import {Button, Input, Label, Dropdown} from '../../../services/elements';
  import _ from '../../../services/utilities/languages';
  import {createEventDispatcher, onMount} from 'svelte';
  import {Settings, SettingsInterface} from '../services';
  
  export let customer;

  const dispatch = new createEventDispatcher();
  const coreSettings = new Settings;

  let typeItems = [
      {text: "None (true cost)", value:"0"},
      {text: "Free", value: "1"},
      {text: "Cost + Cost Based %", value: "2",},
      {text: "Gross Based %", value: "3", },
      {text: "Flat $", value: "4", }
    ];
    
  // let customer = null;
  // onMount(()=>{
  //   // console.log('Customer fees');
  //   customer = $SettingsInterface.data.customer;
  //   console.log(customer);
  // })

  // const saveData = async ()=>{
  //   console.log(customer);
  //   await coreSettings.saveCustomer(customer);
    
  // }

</script>

<div class='bg-white'>
  {#if customer}
  <div class="px-4">
    <div class="mb-3 mt-4 w65">
      <Input type="text" label= 'Base Transaction Fee %' bind:value={customer.serviceFee}/>
    </div>
    <div class="mb-3 w65">
      <Input type="text" label= 'Fee Replenishment Min $' bind:value={customer.feeReplenishMin}/>
    </div>
    <div class="mb-5 w65">
      <Input type="text" label= 'Fee Wallet:' bind:value={customer.feeServiceWallet}/>
    </div>
  </div>
  <hr class="mb-5 p0">

  <!-- Wallet -->
  <div class="px-4">
    <Label text='Wallet'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown 
        bind:selectedValue={customer.feeWalletType}
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWallet} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWalletMin} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWalletMax} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">
  <!-- Exchange -->
  <div class="px-4">
    <Label text='Exchange'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown 
        bind:selectedValue={customer.feeExchangeType}
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeExchange} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeExchangeMin} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeExchangeMax} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">
  <!-- Anonymous -->
  <div class="px-4">
    <Label text='Anonymous'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown
        bind:selectedValue={customer.feeAnonymousType} 
        items={typeItems} />     
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeAnonymous} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeAnonymousMin} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeAnonymousMax} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-4">
  
  <!-- Coinbase Withdrawal -->
  <div class="px-4">
    <Label text='Coinbase Withdrawal'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown
        bind:selectedValue={customer.feeWithdrawCBType} 
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawCB} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawCBMax} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawCBMax} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">
  <!-- Sendwyre Withdrawal USDC -->
  <div class="px-4">
    <Label text='Sendwyre Withdrawal USDC '/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown 
        bind:selectedValue={customer.feeWithdrawSWusdcType}
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWusdc} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWusdcMin}  className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWusdcMax}  className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">
  <!-- Sendwyre Withdrawal Other -->
  <div class="px-4">
    <Label text='Sendwyre Withdrawal Other'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown 
        bind:selectedValue={customer.feeWithdrawSWothType}
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWoth} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWothMin} className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeWithdrawSWothMax} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-4">
  <!-- Card -->
  <div class="px-4">
    <Label text='Card'/>
    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Type:</p>
      </div>
      <div class="col-6">
        <Dropdown 
        bind:selectedValue={customer.feeCardType}
        items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" bind:value={customer.feeCard} className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">

  <div class="mb-4 px-4">
    <Button text='Save Settings' className='' onClick={() => dispatch('submit')}/>
  </div>
  {/if}
</div>
