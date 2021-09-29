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
  import MediaQuery from "../helpers/MediaQuery.svelte";

  export let tabs = []
  export let sub : boolean = false
  export let side : boolean = false

  let activeTab = '';
  let activeComponent = null;
  let history = [];

  function handleActiveTab(tab){
    activeTab = tab.name;
    if(tab.component){ // that active component can be loaded outside
      activeComponent = tab.component
    }
    if(tab.url){ // redirecting to the url
      window.location.href = tab.url;
    }
    history.push(tab)

    console.log("Activating tab:", tab)
  }

</script>

<!-- For Desktop Only -->
<MediaQuery query="(min-width: 992px)" let:matches>
  {#if matches}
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
  {/if}
</MediaQuery>

 <!-- For Tablet and Mobile -->
<MediaQuery query="(max-width: 991px)" let:matches>
  {#if matches}
    <div class="switch_tabs_component w100" class:sub >
      {#if tabs.length}
        {#each tabs as tab }
          <div class="switch_tab_box">
            <a 
              class="switch_tab_sub_mobTitle {activeTab == tab.name ? 'active' : ''} " 
              on:click|preventDefault={() => handleActiveTab(tab)} 
              href="{ tab.url ? tab.url : '#'}" 
            >
              {#if tab.icon}
                <SvgIcon icon={tab.icon} className="svg-20" />
              {/if}
              {tab.name}
            </a>
          </div>
        {/each}
      {/if}
    </div>
  {/if}
</MediaQuery>
