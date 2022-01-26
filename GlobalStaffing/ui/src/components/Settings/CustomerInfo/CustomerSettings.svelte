<script>
  import { onMount } from 'svelte';
  import {Button, Input, Dropdown, Checkbox} from '../../../services/elements';
  onMount(()=>{
    // console.log('Customer Information');
  })
</script>

<div class='px-4 bg-white'>
  <h5 class='my-4'>Customer Information</h5>
  <div class="mb-3">
    <Dropdown
      label="Status:"
      items={[
				{text: "Active", value: "0", selected: true},]}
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
      items={[
				{text: "English", value: "0", selected: true},]}
      />
  </div>

  <h5 class='my-4'>Backup Wallets</h5>
    <div class="mb-3">
      <Input type="text" label= 'Eth / Erc20:'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'BTC:'/>
    </div>
    <div class="mb-3">
      <Dropdown
        label="Tier:"
        items={[
          {text: "Tier 1 - Single:100 / Daily:100 / Annual:500", value: "0", selected: true},
          {text: "Tier 1 - Single:100 / Daily:100 / Annual:500", value: "0", selected: true},
          {text: "Tier 1 - Single:100 / Daily:100 / Annual:500", value: "0", selected: true},
          {text: "Tier 1 - Single:100 / Daily:100 / Annual:500", value: "0", selected: true},]}
        />
  </div>
  <div class="mb-3">
    <Input type="Temporary Wallet:" label= 'Title:' placeholder='0x67c577234fF2a3AD6af8B79360b8560e2Be4D5E5'/>
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet Private Key:' placeholder='<hidden>'/>
  </div>

  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet Agreement Webhook:'/>
  </div>
  <div class="mb-3">
    <Input type="text" label= 'Temporary Wallet RighSignature API:'/>
  </div>
  
  <div class="mb-3">
    <Dropdown
      label="Language:"
      items={[
				{text: "English", value: "0", selected: true},]}
      />
  </div>

  <h5 class='my-4'>Wallets</h5>
    <div class="mb-3">
      <Input type="text" label= 'Balance Wallet:' placeholder= '0x1c68d60aDbC139d2E3e6BC7557885305F0dfBf57'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Balance Wallet Private Key:' placeholder='<hidden>'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Refund Wallet:'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Refund Wallet Private Key:' placeholder='<hidden>'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Service Wallet:' placeholder='0xDdE504d0d6111c445199aA25e044691cfB6a720e'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Service Fee %:' placeholder='1'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Tax Fee %:' placeholder='1'/>
    </div>

    <h5 class='my-4'>Signer Settings</h5>
    <div class="mb-3">
      <Input type="text" label= 'Signer Name:' placeholder= '0x1c68d60aDbC139d2E3e6BC7557885305F0dfBf57'/>
    </div>
    <div class="mb-3">
      <Input type="text" label= 'Signer Email:' placeholder= 'ellefsonjerry@gmail.com'/>
    </div>
    <div class="mb-3">
      <Checkbox text="Outgoing Agreements" />
    </div>
    <hr>
    <div class="mb-4">
      <Button text="Save Settings"  className="mt-3 px-4" />
    </div>
</div>
