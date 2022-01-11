<script lang="ts">
  import {Tabs} from '../../services/elements';
  import Notification from './Notification.svelte';
  import Security from './Security.svelte';
  import QuickBooks from './QuickBooks.svelte';

  let activeComponent = 'Security'; 

</script>

<div class="row">
  <div class="col-3">
    <Tabs 
    side
    tabs={[
            {name: 'Security', icon: 'shield', component: 'Security'}, 
            {name: 'Users', icon: 'payees', url: '/Users'},
            {name: 'Notifications', icon: 'commenting-o', component: 'Notification'}, 
            {name: 'Gas Account', icon: 'invest', url: '/Billing'},
            {name: 'QuickBooks', icon: 'table'}
          ]} 
    bind:activeComponent
  />

  </div>
  <div class="col-9">
    {#if activeComponent == 'Security'}
      <Security />
    {/if}
    {#if activeComponent == 'Users'}
      <!-- <Security /> -->
    {/if}
    
    {#if activeComponent == 'Notification'}
      <Notification />
    {/if}
    {#if activeComponent == 'Gas Account'}
      <!-- <Security /> -->
    {/if}
    {#if activeComponent == 'QuickBooks'}
      <QuickBooks />
    {/if}
    
  </div>



</div>