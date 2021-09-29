<!--
    BBA Tabs
    Developer: Kawsar Ahmed
    Example of use:
        <Tabs 
          tabs={[
                  {name: 'Notification', icon: 'commenting-o', url: ''}, 
                  {name: 'Wallet', icon: 'wallet', url: '/wallet'}
                ]} 
          side={true}
        />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements'

  export let tabs = []
  export let sub : boolean = false
  export let side : boolean = false

  let activeTab = '';
  let history = [];

  function handleActiveTab(tab){
    activeTab = tab.name
    history.push(tab)
    // TODO fix what to do
    console.log("Activating tab:", tab)
  }

</script>

<div class="switch_tabs w100" class:side class:sub >
  {#if tabs.length}
    {#each tabs as tab }
      <a 
        class="switch_tab {activeTab == tab.name ? 'active' : ''} {side ? 'h-primary' : ''}" 
        on:click|preventDefault={() => handleActiveTab(tab)} 
        href="{side && tab.url ? tab.url : '#'}" 
      >
        {#if side && tab.icon}
          <SvgIcon icon={tab.icon} className="svg-20" />
        {/if}
        {tab.name}
      
      </a>
    {/each}
  {/if}
</div>
