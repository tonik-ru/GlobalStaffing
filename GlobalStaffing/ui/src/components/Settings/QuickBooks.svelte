<script lang="ts">
  import {Button, Tabs, Input} from '../../services/elements';

  let activeComponent = 'Billing'; 
  
</script>

<div class="bg-white p30 shadow-ticket">
  <h4 class="pb30">Accounting Information</h4>
  
  <Tabs 
    sub
    tabs={[
            {name: 'Billing',  component: 'Billing'}, 
            {name: 'QuickBooks', icon: 'payees'},
          ]} 
    bind:activeComponent={activeComponent}
  />
  
  <div>
    {#if activeComponent == 'Billing'}
    <div class='bg-white'>
      <h5 class='my-4'>Billing Information</h5>
      <p>Invoice bill to block (Name / Address):</p>

      <div class="mb-3">
          <Input type="text" label="Company" />
        </div>
        <div class="mb-3">
          <Input type="text" label="Phone" />
        </div>
        <div class="mb-3">
          <Input type="text" label="Country" />
        </div>

        <div class="mb-3">
          <Input type="text" label="Address 1" />
        </div>
        <div class="mb-3">
          <Input type="text" label="Address 2" />
        </div>
        <div class="mb-3">
          <Input type="text" label="City" />
        </div>
        <div class="mb-3">
          <Input type="text" label="State" />
        </div>
        <div class="mb-3">
          <Input type="text" label="Zip" />
        </div>

        <Button text='Save' className="px-5 mt-3"/>
    
    
    </div>
    {/if}

    {#if activeComponent == 'QuickBooks'}
      <h5 class="my-4">Quickbooks Information</h5>
      <p>Accounting Company ID:</p>
    {/if}
    

  </div>
</div>