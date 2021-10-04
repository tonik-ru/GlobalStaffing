<!--
    BBA Tabs
    Developer: Kawsar Ahmed and Nejc Fleimisch Bezlaj
    Example of use:
        let activeComponent = null; 
        <Tabs 
              tabs={[
                      {name: 'Notification', icon: 'commenting-o', component: 'Notification'}, 
                      {name: 'Wallet', icon: 'wallet', url: '/wallet'}
                    ]} 
              bind:activeComponent
            />
        {#if activeComponent == 'Notification'}
        load that component
        {/if}
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements'
  import MediaQuery from "../helpers/MediaQuery.svelte";

  export let tabs = []
  export let sub : boolean = false
  export let side : boolean = false
  export let full : boolean = false
  export let isSlideTab : boolean = false
  export let activeComponent = null;
  export let className="";

  let activeTab = activeComponent ? activeComponent : "";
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
  }


</script>

<!-- Slider Tab only visible for mobile and tablet -->
{#if isSlideTab} 
  <MediaQuery query="(max-width: 991px)" let:matches>
    {#if matches}
      <div class="bbTabs w100 slider {className}" class:sub >
        {#if tabs.length}
          {#each tabs as tab }
            <div class="bbTab_w">
              <a 
                class="bbTab {activeTab == tab.name ? 'active' : ''}" 
                on:click|preventDefault={() => handleActiveTab(tab)} 
                href="{tab.url ? tab.url : '#'}" 
              >
                {#if tab.icon}
                  <SvgIcon icon={tab.icon} className="svg-20" iconAlign={tab.iconAlign ? tab.iconAlign : ''}/>
                {/if}
                {tab.name}
              </a>
            </div>
          {/each}
        {/if}
      </div>
    {/if}
  </MediaQuery>
{:else}
<!-- For Desktop Only -->
  <MediaQuery query="(min-width: 992px)" let:matches>
    {#if matches}
      <div class="bbTabs w100 {className}" class:side class:sub class:full>
        {#if tabs.length}
          {#each tabs as tab }
          <div class="bbTab_w">
            <a 
              class="bbTab {activeTab == tab.name ? 'active' : ''} {side ? 'h-primary' : ''}" 
              on:click|preventDefault={() => handleActiveTab(tab)} 
              href="{side && tab.url ? tab.url : '#'}" 
            >
              {#if side && tab.icon}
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

  <!-- For Tablet and Mobile -->
  <MediaQuery query="(max-width: 991px)" let:matches>
    {#if matches}
      <div class="bbTabs w100 {className}" class:sub class:full>
        {#if tabs.length}
          {#each tabs as tab }
            <div class="bbTab_w">
              <a 
                class="bbTab {activeTab == tab.name ? 'active' : ''} " 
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
{/if}

<style>

  .bbTabs {display:flex;}
  .bbTab_w {display:flex; width:100%;}
  .bbTab {
    color:var(--text-color) !important;
    padding: 15px 20px;
    border-bottom: 3px solid transparent;
    font-size: 16px;
    font-weight: 600;
    line-height: 16px;
    text-decoration: none !important; 
    font-weight: 600;}
  .bbTab.active {border-color: var(--link-color);}
  .bbTab:hover {border-color: var(--link-color);}

  .bbTabs.full {width:100%;}
  .bbTabs.full .bbTab {width:100%; padding: 18px 20px; text-align: center; border:none!important; position:relative;}
  .bbTabs.full .bbTab:after {content:""; width:100%; height:1px; background: var(--border-color); bottom:0px; left:0; z-index: 2; display:block; position:absolute;}
  .bbTabs.full .bbTab:hover:after {height:3px; background: var(--link-hover-color); bottom:-1px;}
  .bbTabs.full .bbTab.active {}
  .bbTabs.full .bbTab.active:after {height:3px; background: var(--link-color); bottom:-1px;}

  .bbTab[disabled] { opacity: 0.5; pointer-events: none; filter:grayscale(1)}

  .slider {
    display: flex;
    white-space: nowrap;
    overflow-y: auto;
  }
  .slider::-webkit-scrollbar{
    display: none;
  }

  .slider > a{
    border-bottom: 3px solid transparent;
    color: #515b6c !important;
    clear: none;
    display: block;
    float: left;
    font-size: 14px;
    font-weight: 600;
    line-height: 16px;
    padding: 15px 15px;
    text-decoration: none !important;
  }

  .slider > a.active {
    border-color: #1c60d6;
  }

  .wd100{
    max-width: 82vw; 
  }
  /* have issue with width */

</style>