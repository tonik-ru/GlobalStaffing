<script lang="ts">
  import {Button, Tabs} from '../../services/elements';
  import Access from './SecurityComponents/Access.svelte';
  import Activity from './SecurityComponents/Activity.svelte';
  import Devices from './SecurityComponents/Devices.svelte';
  import Verification from './SecurityComponents/Verification.svelte';
  import History from './SecurityComponents/History.svelte';

  let activeComponent = 'Access'; 
  
</script>

<div class="bg-white p30 shadow-ticket">
  <h4 class="pb30">Security</h4>
  
  <Tabs 
    sub
    tabs={[
            {name: 'Access', icon: 'shield', component: 'Access'}, 
            {name: 'Verification', icon: 'payees'},
            {name: 'History', icon: 'commenting-o', component: 'History'}, 
            {name: 'Devices', icon: 'invest'},
            {name: 'Activity', icon: 'table'},
            {name: 'Approval', icon: 'table'},
          ]} 
    bind:activeComponent={activeComponent}
  />
  
  <div>
    {#if activeComponent == 'Access'}
        <Access/>
    {/if}

    {#if activeComponent == 'Verification'}
      <Verification />
    {/if}
    
    {#if activeComponent == 'History'}
      <History />
    {/if}

    {#if activeComponent == 'Devices'}
      <Devices />
    {/if}

    {#if activeComponent == 'Activity'}
      <Activity />
    {/if}
      
    {#if activeComponent == 'Approval'}
      <!-- <Approval /> -->
    {/if}

  </div>
</div>