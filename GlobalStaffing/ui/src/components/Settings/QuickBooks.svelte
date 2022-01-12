<script lang="ts">
  import {Button, Tabs, Input, Dropdown} from '../../services/elements';

  let activeComponent = 'Billing'; 
  let items = ['Default Proxy', 'Custom Proxy', 'Custom Proxy'];
  
</script>

<div class="bg-white shadow-ticket">
  <h4 class="p30">Accounting Information</h4>
  
  <Tabs 
    sub
    tabs={[
            {name: 'Billing', title: 'Billing' }, 
            {name: 'QuickBooks', title: 'QuickBooks', icon: 'payees'},
          ]} 
    bind:activeComponent={activeComponent}
  />
  
  <div class="px-4 pb-4">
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
      <div class="d-flex">      
        <Input placeholder="9130346762548066" disabled={true} className="me-1" style='height:44px'/>
        <Dropdown items={items}/>
      </div>
      <div class="d-flex mt-2">      
        <Button kind="secondary" text='Refreash Token' className='me-1' />
        <Button kind="secondary" text='New Economic Category' />
      </div>
      <hr>
      <div class="d-flex justify-content-between">
        <div>    
        <Button text='Save' className="px-5"/>
      </div>
        <div>
          <Button kind="default" text='Reset Quickbooks Cache' className='mb-1'/>
          <br>
          <div class="d-flex justify-content-end">
            <Button kind="default" text='Remove' />
          </div>
          
        </div>
      </div>
      
    {/if}
    

  </div>
</div>