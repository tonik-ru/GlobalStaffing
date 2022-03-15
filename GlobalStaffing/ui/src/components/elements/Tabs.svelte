<!--
    BBA Tabs
    Developer: Kawsar Ahmed and Nejc Fleimisch Bezlaj
    **> 'title' and 'name' key is MANDATORY for tabs objects
    **> for ACCORDION style, component must be place inside tabs component slot

	Tabs Object details: 
	title -> Which will be displayed as tab title on UI
	name -> Name of the Tab without spaces, which will be matching for that tab
	icon -> Icon of the tab
	visibility -> If you want to hide the tab, set it to false or any condition
	
    Example of use:
        let activeComponent = null; 
        <Tabs 
          tabs={[
                  {title: 'Notification', name: 'Notification', icon: 'commenting-o'}, 
                  {title: 'Wallet', name: 'Wallet', icon: 'wallet', url: '/wallet'}
                ]} 
          bind:activeComponent
        />
        {#if activeComponent == 'Notification'}
          load that component
        {/if}

        ACCORDION style example
        
        <Tabs     
    			mobileTabStyle="accordion"
          tabs={[
                  {name: 'Notification', title: 'Notification', icon: 'commenting-o'}, 
                  {name: 'Wallet', title: 'Wallet', icon: 'wallet' }
                ]} 
          bind:activeComponent
        >
          <div name="notification"  class="{activeComponent == 'Notification' ? '' : 'dn'}">
            Notification component
          </div>

          <div name="wallet" class="{activeComponent == 'Wallet' ? '' : 'dn'}">
            Wallet component
          </div>
        </Tabs>
-->
<script lang="ts">
    import { SvgIcon } from '../../services/elements';
    import Device from '../helpers/Device.svelte';

    export let tabs = [];
    export let sub: boolean = false;
    export let side: boolean = false;
    export let full: boolean = false;
    export let mobileTabStyle: string = 'normal'; // styles are normal and accordion
    export let activeComponent = null;
    export let className = '';

    let history = [];

    function handleActiveTab(tab) {
        activeComponent = null;
        if (tab.name) {
            activeComponent = tab.name;
        }
        if (tab.url && mobileTabStyle != 'accordion') {
            // redirecting to the url
            window.location.href = tab.url;
        }
        history.push(tab);
    }

    const toggleAccordionActive = (tab) => {
        if (activeComponent == tab.name) {
            activeComponent = ''; // toggling for accordion style
        } else {
            activeComponent = tab.name;
        }
    };
</script>

<!-- For Desktop Only -->
<Device type="desktop">
    <div class="bbTabs w100 {className}" class:side class:sub class:full>
        {#if tabs.length}
            {#each tabs as tab}
                {#if tab}
                    {#if tab.visibility == undefined || tab.visibility == true}
                        <!-- <div class="bbTabs"> -->
                        <a
                            class="bbTab {activeComponent == tab.name ? 'active' : ''} {side ? 'h-primary' : ''}"
                            on:click|preventDefault={() => handleActiveTab(tab)}
                            href={side && tab.url ? tab.url : '#'}>
                            {#if side && tab.icon}
                                <SvgIcon icon={tab.icon} className="svg-20 me-1" />
                            {/if}
                            {tab.title}
                        </a>
                        <!-- </div> -->
                    {/if}
                {/if}
            {/each}
        {/if}
    </div>
</Device>

<!-- For Tablet and Mobile -->
<Device type="mobile">
    {#if mobileTabStyle == 'accordion'}
        <div class="bbTabComponent w100 sub {className}" class:full>
            {#if tabs.length}
                {#each tabs as tab}
                    {#if tab}
                        {#if tab.visibility == undefined || tab.visibility == true}
                            <div class="bbTabBox {activeComponent == tab.name ? 'active' : ''}">
                                <a class="bbTabMobTitle" on:click|preventDefault={() => toggleAccordionActive(tab)} href={tab.url ? tab.url : '#'}>
                                    {#if tab.icon}
                                        <SvgIcon icon={tab.icon} className="svg-20" />
                                    {/if}
                                    {tab.title}
                                </a>

                                <div class="switch_tab_box_inr">
                                    {#if activeComponent == tab.name}
                                        <slot />
                                    {/if}
                                </div>
                            </div>
                        {/if}
                    {/if}
                {/each}
            {/if}
        </div>
    {/if}

    {#if mobileTabStyle == 'normal'}
        <div class="bbTabs wd100 slider {className}" class:sub>
            {#if tabs.length}
                {#each tabs as tab}
                    {#if tab}
                        {#if tab.visibility == undefined || tab.visibility == true}
                            <!-- <div class="bbTab_w"> -->
                            <a
                                class="bbTab {activeComponent == tab.name ? 'active' : ''}"
                                on:click|preventDefault={() => handleActiveTab(tab)}
                                href={tab.url ? tab.url : '#'}>
                                {#if tab.icon}
                                    <SvgIcon
                                        icon={tab.icon}
                                        className="svg-20"
                                        style="padding-bottom: 1px;"
                                        iconAlign={tab.iconAlign ? tab.iconAlign : ''} />
                                {/if}
                                {tab.title}
                            </a>
                            <!-- </div> -->
                        {/if}
                    {/if}
                {/each}
            {/if}
        </div>
    {/if}
</Device>

<style>
    .bbTabs {
        display: flex;
    }
    .bbTab_w {
        display: flex;
        width: 100%;
    }
    .bbTab {
        color: var(--text-color) !important;
        padding: 15px 20px;
        border-bottom: 3px solid transparent;
        font-size: 16px;
        font-weight: 600;
        line-height: 16px;
        text-decoration: none !important;
        font-weight: 600;
    }
    .bbTab.active,
    .bbTab:hover {
        color: var(--bg-primary-text) !important;
    }

    .bbTabs.full {
        width: 100%;
    }
    .bbTabs.full .bbTab,
    .bbTabs.sub .bbTab {
        width: 100%;
        padding: 18px 20px;
        text-align: center;
        border: none !important;
        position: relative;
    }
    .bbTabs.full .bbTab.active,
    .bbTabs.full .bbTab:hover,
    .bbTabs.sub .bbTab.active,
    .bbTabs.sub .bbTab:hover {
        color: var(--text-color) !important;
    }
    .bbTabs.full .bbTab:after,
    .bbTabs.sub .bbTab:after {
        content: '';
        width: 100%;
        height: 1px;
        background: var(--border-color-light);
        bottom: 0px;
        left: 0;
        z-index: 2;
        display: block;
        position: absolute;
    }
    .bbTabs.full .bbTab:hover:after,
    .bbTabs.sub .bbTab:hover:after {
        height: 3px;
        background: var(--bg-primary);
        bottom: -1px;
    }
    .bbTabs.full .bbTab.active:after,
    .bbTabs.sub .bbTab.active:after {
        height: 3px;
        background: var(--bg-primary);
        bottom: -1px;
    }

    :global(.bbTab[disabled]) {
        opacity: 0.5;
        pointer-events: none;
        filter: grayscale(1);
    }

    .slider {
        display: flex;
        white-space: nowrap;
        overflow-y: auto;
    }
    .slider::-webkit-scrollbar {
        display: none;
    }

    .slider > a {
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
        border-color: var(--bg-primary);
    }

    .wd100 {
        max-width: 82vw;
    }
    /* have issue with width */

    /* DESKTOP SIDEBAR and SUB CSS */
    .bbTabs.side {
        padding-right: 25px;
        display: table !important;
    }
    .bbTabs.side > a {
        display: block;
        position: relative;
        width: 100%;
        float: none;
        padding-left: 38px;
        clear: both;
        border: none;
        font-size: 14px;
        border-radius: 5px;
        background: white;
        margin-bottom: 10px;
        box-shadow: 0px 3px 7px -3px rgb(8 21 64 / 12%);
    }
    .bbTabs.side > a.active:after {
        left: 100%;
        top: 50%;
        border: solid transparent;
        content: ' ';
        height: 0;
        width: 0;
        position: absolute;
        pointer-events: none;
        border-color: none;
        border-width: 8px;
        margin-top: -8px;
    }
    .bbTabs.side > a.active:after {
        left: 100%;
        top: 50%;
        border: solid transparent;
        content: ' ';
        height: 0;
        width: 0;
        position: absolute;
        pointer-events: none;
        border-color: none;
        border-width: 8px;
        margin-top: -8px;
    }

    /* .bbTabs.sub { background: #F4F4F7; }
  .bbTabs.sub .bbTab { color:var(--text-color) !important; }
  .bbTabs.sub .bbTab.active { color:var(--text-color) !important; } */

    /* .h-primary:hover, .h-primary.active {
    background: #1c60d6 !important;
    color: white !important;
  } */

    .bbTabs.side > a.active:after {
        border-left-color: var(--bg-primary);
    }

    /* ACCORDION style */
    :global(.bbTabComponent .switch_tabs) {
        display: none;
    }
    .bbTabComponent.sub .bbTabBox {
        display: table;
        width: 100%;
    }
    .bbTabComponent.side {
        width: 100%;
        padding: 0;
    }

    .bbTabBox {
        display: none;
    }
    .bbTabBox.active {
        display: block;
    }

    .bbTabBox.active > .bbTabMobTitle.bbTabMobTitle:after {
        transform: rotate(180deg);
        -webkit-transform: rotate(180deg);
    }
    .switch_tab_box_inr {
        display: none;
    }
    .bbTabBox.active > .switch_tab_box_inr {
        display: table;
        width: 100%;
        border: 1px solid #ececec;
        padding: 30px 15px;
        background: white;
        margin-bottom: 15px;
    }
    .bbTabBox.active > .bbTabMobTitle {
        color: var(--link-color) !important;
        margin-bottom: 0;
        border-bottom: none;
        border-bottom-left-radius: 0;
        border-bottom-right-radius: 0;
    }

    .bbTabMobTitle {
        color: var(--text-color) !important;
        display: block;
        clear: both;
        padding: 15px;
        font-size: 15px;
        line-height: 16px;
        font-weight: 600;
        background: white;
        border: 1px solid #ececec;
        border-radius: 5px;
        box-shadow: 0 7px 24px -12px rgba(40, 77, 165, 0.3);
        margin-bottom: 5px;
        position: relative;
        text-decoration: none !important;
    }
    .bbTabMobTitle:after {
        content: '';
        display: block;
        width: 18px;
        height: 16px;
        background: url(/ui/public/content/icons/arrow-down.svg) center center no-repeat;
        background-size: 14px;
        position: absolute;
        top: calc(50% - 7px);
        right: 15px;
        transform: none;
        -webkit-transform: none;
        transition: all 0.3s ease;
        -webkit-transition: all 0.3s ease;
    }
</style>
