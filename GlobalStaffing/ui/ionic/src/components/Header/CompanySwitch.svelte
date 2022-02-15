<script lang="ts">
    import { onMount } from 'svelte';
    import { quadIn } from 'svelte/easing';
    import { fly } from 'svelte/transition';
    import {SvgIcon, Link} from '../../../../src/services/elements';
    import Data from '../../../../src/services/utilities/data';
    import { device } from '../../../../src/services/utilities/general';
    import { accountInformation } from '../../../../src/services/utilities/stores';
	import Storage from '../../../../src/services/utilities/storage';

    export let deviceType = undefined;

    let settings;

    const storage = new Storage();
    const dt = new Data();

    let showSubMenu = false;
	let inSubMenu = false;
    let preventClose = false;
	let subID;
	let subTmr;
	const subMenu = el => {
		el.onmouseover = ()=> {
			clearTimeout(subTmr);
            subTmr = setTimeout(()=> {
                subID = el.dataset.id;
                showSubMenu = true;
                inSubMenu = false;
                document.addEventListener('click', documentClick, true);
            }, 100)
		}
		el.onmouseout = event => {
			clearTimeout(subTmr);
			subTmr = setTimeout(()=> {
                if (preventClose) return;
				showSubMenu = false;
                document.removeEventListener('click', documentClick, true);
			}, 150)
		}
	}
	const subMenuEnter = el => {
		clearTimeout(subTmr);
		inSubMenu = true;
	}

	const subMenuLeave = el => {
		clearTimeout(subTmr);
		subTmr = setTimeout(()=> {
            if (preventClose) return;
			inSubMenu = false;
			showSubMenu = false;
		}, 300)
	}

    const mobileSwitchScreen = async () => {
        switchComponent = (await import('../../../../src/components/modals/PageEmpty.svelte')).default;
        modalOpen = true;
    }

    const documentClick = event => {
        try{
            let bbSubMenu = document.querySelector(".bbSubMenu");
            if (event.target != bbSubMenu && !event.target.closest(".bbSubMenu") && !event.target.closest(".bbUser")) {
                if (preventClose) return;
                showSubMenu = false;
            }
        } catch(ex){console.log(ex);
        }
    }

    let customers;
    const getCustomers = async () => {
        settings = await dt.download("sessionSettings",{customers:true}, {store:false});
        customers = settings["customerList"];
    }
    
    

    const toggleDarkMode = () => {
        let dEl = document.documentElement;
        if (dEl.getAttribute("data-theme")) {
            dEl.removeAttribute("data-theme");
        } else {
            dEl.setAttribute('data-theme', 'dark');
        }
    }
    
    let switchComponent = undefined;
    let modalOpen = false;
    let modalData = undefined;
    onMount(async() =>{
        getCustomers();
        
        if (!$device.mobile) {
            switchComponent = (await import('./CustomersList.svelte')).default;
        }
    }) 

    

</script>

{#if deviceType.desktop || deviceType.tablet}
    <div class="bbCSw d-flex align-items-center round bg-white shadow-ticket br-100 ps-1 pe-4 py-1 p-r" use:subMenu>
        {#if $accountInformation}
            <div class="w100 d-flex flex-row align-items-center gap-2">
                <span class="bbCSw_usr_ic bg-default br-100 d-flex align-items-center justify-content-center">
                    <SvgIcon icon="user-full" size={12} className="text-muted" />
                </span>
                <span class="db w100 t-8 bbCSw_fn flex-1">
                    {$accountInformation.firstName}
                    {#if $accountInformation.customerName}
                        <span class="db clear w100 t-4 fs80">{$accountInformation.customerName}</span>
                    {/if}
                </span>
                <!-- {#key $accountInformation}
                    <span class="db w100 t-4 bbCSw_b text-muted">Available Balance: <b>{FormatString.Currency($accountInformation.availableFunds)}</b></span>
                    {/key} -->
            </div>
            <div class="bbCSw_ar_w flex-1 d-flex align-items-center">
                <SvgIcon className="bbCSw_ar" icon="arrow-down" size="xxxxs" />
            </div>
        {/if}
        {#if showSubMenu}
            <div use:subMenuEnter in:fly={{y:25, duration:200, easing:quadIn}} on:mouseenter={subMenuEnter} on:mouseleave={subMenuLeave} class="bbSubMenu b-r bg-white shadow-menu p0 p-a z5 wfc align-self-start d-flex flex-column" style="top:110%;right:0px">
                {#if switchComponent}
                    <svelte:component this={switchComponent} customers={customers} bind:preventCompClose={preventClose} bind:compTimer={subTmr} ></svelte:component>
                {:else}
                    <SvgIcon icon="animated-fixed-loader" size="sm" className="AlignCenter my-3" />
                {/if}
            </div>
        {/if}
    </div>
{:else}
    <Link icon="/app/multicolor/mc-switch" iconSize="xxs" onClick={mobileSwitchScreen} />
{/if}


{#if $device.mobile && switchComponent}
<svelte:component
    this={switchComponent} bind:open={modalOpen}
    data={modalData}>
</svelte:component>
{/if}


<style>
    .bbCSw {min-width:150px; cursor:pointer; min-height: 35px;}
    .bbCSw_fn {font-size: 14px; line-height: 14px;}
    .bbCSw_b {font-size: 12px; line-height: 11px;}
    .bbCSw_ar_w {min-width:20px;}
    :global(.bbCSw .bbCSw_ar) {transition:all 0.2s ease; position: relative; right:-15px; transform:rotate(0deg)}
    :global(.bbCSw:hover .bbCSw_ar) { transform:rotate(180deg);}
    .bbSubMenu { min-width:350px; cursor:initial; max-height:70vh; height:fit-content; min-height:fit-content;}
    .bbCSw_usr_ic {width:33px; height:33px;}
</style>
