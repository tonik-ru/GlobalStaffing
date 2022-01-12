<script lang="ts">
  import {Tabs} from '../../services/elements';
  import Notification from './Notification.svelte';
  import Security from './Security.svelte';
  import QuickBooks from './QuickBooks.svelte';
  import Users from './Users.svelte';
  import Billing from './Billing.svelte';
  import { device } from '../../services/utilities/general';

  let activeComponent = 'Security'; 
  
</script>

<div class="row">
  <div class="{$device.desktop ? 'col-3' : '' }">
    <Tabs 
      side
      mobileTabStyle="accordion"
      tabs={[
              {title: 'Security', name: 'Security', icon: 'shield', component: 'Security'}, 
              // {name: 'Users', icon: 'payees', url: '/Users'},
              {title: 'Users', name: 'Users', icon: 'payees', component: 'Users'},
              {title: 'Notifications', name: 'Notifications', icon: 'commenting-o', component: 'Notifications'}, 
              // {name: 'Gas Account', icon: 'invest', url: '/Billing'},
              {title: 'Gas Account', name: 'Billing', icon: 'invest', component: 'Billing'},
              {title: 'QuickBooks', name: 'QuickBooks', icon: 'table'}
            ]} 
      bind:activeComponent
    >
      <div  class="{activeComponent == 'Security' ? '' : 'dn'}">
        <Security />
      </div>
      <div class="{activeComponent == 'Users' ? '' : 'dn'}">
        <Users />
      </div>
      <div class="{activeComponent == 'Notifications' ? '' : 'dn'}">
        <Notification />
      </div>
      <div class="{activeComponent == 'Billing' ? '' : 'dn'}">
        <Billing />
      </div>
      <div class="{activeComponent == 'QuickBooks' ? '' : 'dn'}">
        <QuickBooks />
      </div>
    </Tabs>

  </div>
  {#if $device.desktop}
    <div class="col-9">
      {#if activeComponent == 'Security'}
        <Security />
      {/if}
      {#if activeComponent == 'Users'}
        <Users />
      {/if}
      
      {#if activeComponent == 'Notifications'}
        <Notification />
      {/if}
      {#if activeComponent == 'Billing'}
        <Billing />
      {/if}
      {#if activeComponent == 'QuickBooks'}
        <QuickBooks />
      {/if}
      
    </div>
  {/if}



</div>