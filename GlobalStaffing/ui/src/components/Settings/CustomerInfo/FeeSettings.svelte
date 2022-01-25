<script>
  import {Button, Input, Label, Dropdown} from '../../../services/elements';
  import _ from '../../../services/utilities/languages';
  import {onMount} from 'svelte';
  
  let typeItems = [
      {text: "None (true cost)", value:"", selected: true},
      {text: "Free", value: "1"},
      {text: "Cost + Cost Based %", value: "2",},
      {text: "Gross Based %", value: "3", },
      {text: "Flat $", value: "4", }
    ];
  
  onMount(()=>{
    // console.log('Customer fees');
  })
</script>

<div class='bg-white'>
  <div class="px-4">
    <div class="mb-3 mt-4 w65">
      <Input type="text" label= 'Base Transaction Fee %' value='1'/>
    </div>
    <div class="mb-3 w65">
      <Input type="text" label= 'Fee Replenishment Min $' value='0'/>
    </div>
    <div class="mb-5 w65">
      <Input type="text" label= 'Fee Wallet:' value='0xe0a4c097a3c82bab66e90aad29559245f84fd36e'/>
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />     
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Min $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>

    <div class="row mb-3">
      <div class="col-2">
        <p class='mt-2'>Max $ Profit:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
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
        <Dropdown items={typeItems} />
      </div>
    </div>

    <div class="row mb-3" >
      <div class="col-2">
        <p class='mt-2'>Amount:</p>
      </div>
      <div class="col-6">
        <Input type="text" value='0' className='mb'/>      
      </div>
    </div>
  </div>
  <hr class="mb-5">

  <div class="mb-4 px-4">
    <Button text='Save Settings' className=''/>
  </div>
</div>
