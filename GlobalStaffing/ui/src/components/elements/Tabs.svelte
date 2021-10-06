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

        ACCORDION style example
        
        import Notification from '../Notification.svelte';
        import Wallet from '../Wallet.svelte';

        <Tabs     
    			mobileTabStyle="accordion"
          tabs={[
                  {name: 'Notification', icon: 'commenting-o', component: Notification}, 
                  {name: 'Wallet', icon: 'wallet', component: Wallet}
                ]} 
          bind:activeComponent
        />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements'
  import MediaQuery from "../helpers/MediaQuery.svelte";

  export let tabs = []
  export let sub : boolean = false
  export let side : boolean = false
  export let full : boolean = false
  export let mobileTabStyle : string = 'normal' // styles are normal and accordion
  export let activeComponent = null;
  export let className="";

  let activeTab = activeComponent ? activeComponent : "";
  let history = [];
  
  function handleActiveTab(tab){
    activeComponent = null;
    if(mobileTabStyle == 'accordion' && activeTab == tab.name){
      activeTab = '' // toggling for accordion style
    }else{
      activeTab = tab.name;
    }

    if(tab.component){ // that active component can be loaded outside
      activeComponent = tab.component
    }
    if(tab.url && mobileTabStyle != 'accordion'){ // redirecting to the url
      window.location.href = tab.url;
    }
    history.push(tab)
  }


</script>

<!-- For Desktop Only -->
  <MediaQuery query="(min-width: 992px)" let:matches>
    {#if matches}
      <div class="bbTabs w100 {className}" class:side class:sub class:full>
        {#if tabs.length}
          {#each tabs as tab }
          <!-- <div class="bbTabs"> -->
            <a 
              class="bbTab {activeTab == tab.name ? 'active' : ''} {side ? 'h-primary' : ''}" 
              on:click|preventDefault={() => handleActiveTab(tab)} 
              href="{side && tab.url ? tab.url : '#'}" 
            >
              {#if side && tab.icon}
                <SvgIcon icon={tab.icon} className="svg-20 me-1" />
              {/if}
              {tab.name}
            </a>
          <!-- </div> -->
          {/each}
        {/if}
      </div>
    {/if}
  </MediaQuery>

  <!-- For Tablet and Mobile -->
  <MediaQuery query="(max-width: 991px)" let:matches>
    {#if matches}
      {#if mobileTabStyle == 'accordion'}
        <div class="bbTabComponent w100 sub {className}" class:full>
          {#if tabs.length}
            {#each tabs as tab }
              <div class="bbTabBox {activeTab == tab.name ? 'active' : ''}">
                <a 
                  class="bbTabMobTitle" 
                  on:click|preventDefault={() => handleActiveTab(tab)} 
                  href="{ tab.url ? tab.url : '#'}" 
                >
                  {#if tab.icon}
                    <SvgIcon icon={tab.icon} className="svg-20" />
                  {/if}
                  {tab.name}
                </a>
                <!-- need to inject Component here -->
                <div id="accordionComponent" class="switch_tab_box_inr">
                  {#if activeComponent && typeof activeComponent != 'string'}
                    <svelte:component this={activeComponent} />
                  {/if}
                    <!-- we are able to load, but can't bind data -->
                </div>

              </div>
            {/each}
          {/if}
        </div>
      {/if}

      {#if mobileTabStyle == 'normal'}
        <div class="bbTabs wd100 slider {className}" class:sub >
          {#if tabs.length}
            {#each tabs as tab }
              <!-- <div class="bbTab_w"> -->
                <a 
                  class="bbTab {activeTab == tab.name ? 'active' : ''}" 
                  on:click|preventDefault={() => handleActiveTab(tab)} 
                  href="{tab.url ? tab.url : '#'}" 
                >
                  {#if tab.icon}
                    <SvgIcon icon={tab.icon} className="svg-20" style="padding-bottom: 1px;" iconAlign={tab.iconAlign ? tab.iconAlign : ''}/>
                  {/if}
                  {tab.name}
                </a>
              <!-- </div> -->
            {/each}
          {/if}
        </div>
      {/if}

    {/if}
  </MediaQuery>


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

  /* DESKTOP SIDEBAR and SUB CSS */
  .bbTabs.side { padding-right:25px; display: table !important;}
  .bbTabs.side > a { display: block; position: relative; width: 100%; float: none; padding-left:38px; clear: both; border: none; font-size: 14px; border-radius: 5px; background: white; margin-bottom: 10px; box-shadow: 0px 3px 7px -3px rgb(8 21 64 / 12%); }
  .bbTabs.side > a.active:after { left: 100%; top: 50%; border: solid transparent; content: " "; height: 0; width: 0; position: absolute; pointer-events: none; border-color:none; border-width: 8px; margin-top: -8px; }
  /* .bbTabs.side > a > svg { position: absolute; top: 50%; left: 10px; transform: translate(0,-50%); -webkit-transform: translate(0,-50%); } */
  .bbTabs.sub { background: #F4F4F7; }

  /* .bbTabs.side > a > svg { position: absolute; top: 50%; left: 15px; transform: translate(0,-50%); -webkit-transform: translate(0,-50%); } */
  .bbTabs.side > a.active:after { left: 100%; top: 50%; border: solid transparent; content: " "; height: 0; width: 0; position: absolute; pointer-events: none; border-color: none; border-width: 8px; margin-top: -8px; }

  .h-primary:hover, .h-primary.active {
    background: #1c60d6 !important;
    color: white !important;
  }

  .bbTabs.side > a.active:after {
    border-left-color: #1c60d6;
  }

  /* ACCORDION style */
  .bbTabComponent .switch_tabs { display:none; }
  .bbTabComponent.sub .bbTabBox { display: table; width: 100%; }
  .bbTabComponent.side { width: 100%; padding: 0; }

  .bbTabBox { display: none; }
  .bbTabBox.active { display: block; }

  .bbTabBox.active > .bbTabMobTitle.bbTabMobTitle:after { transform: rotate(180deg); -webkit-transform: rotate(180deg); }
  .switch_tab_box_inr { display: none; }
  .bbTabBox.active > .switch_tab_box_inr { display: table; width: 100%; border: 1px solid #ececec; padding: 30px 15px; background: white; margin-bottom: 15px; }
  .bbTabBox.active > .bbTabMobTitle { color: var(--link-color) !important; margin-bottom: 0; border-bottom: none; border-bottom-left-radius: 0; border-bottom-right-radius: 0; }
   
  .bbTabMobTitle { color:var(--text-color) !important; display: block; clear: both; padding: 15px; font-size: 15px; line-height: 16px; font-weight: 600; background: white; border: 1px solid #ececec; border-radius: 5px; box-shadow: 0 7px 24px -12px rgba(40, 77, 165, 0.3); margin-bottom: 5px; position: relative; text-decoration: none !important; }
  .bbTabMobTitle:after { content: ""; display: block; width: 18px; height: 16px; background: url(/ui/src/content/icons/arrow-down.svg) center center no-repeat; background-size: 14px; position: absolute; top: calc(50% - 7px); right: 15px; transform: none; -webkit-transform: none; transition: all 0.3s ease; -webkit-transition: all 0.3s ease; }
 
</style>
