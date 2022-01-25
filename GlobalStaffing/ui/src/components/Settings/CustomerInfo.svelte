<script>
  import {Tabs} from '../../services/elements';
  import { onMount } from "svelte";
  import CustomerSettings from "./CustomerInfo/CustomerSettings.svelte";
  import FeeSettings from "./CustomerInfo/FeeSettings.svelte";

  let activeComponent = "CustomerSettings";

  onMount(() => {
    // console.log("CustomerInfo called");
  })
  $: console.log(activeComponent);
</script>

<div class="bg-white shadow-ticket">
  <h4 class="p30">Customer Information</h4>
  
  <Tabs 
    sub
    tabs={[
            {name: 'CustomerSettings', title: 'Customer Settings', icon: 'shield' }, 
            {name: 'FeeSettings', title: 'Fee Settings', icon: 'payees'},
          ]} 
    bind:activeComponent={activeComponent}
  />
  
  <div class="px-4 pb-4">
    {#if activeComponent == 'CustomerSettings'}
        <CustomerSettings/>
    {/if}

    {#if activeComponent == 'FeeSettings'}
      <FeeSettings />
    {/if}
  </div>
</div>