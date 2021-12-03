<script lang="ts">
    import { accountInformation } from '../../services/utilities/stores'
	import Data from '../../services/utilities/data';
	import Storage from '../../services/utilities/storage';
	import {FormatString} from '../../services/utilities/format';
	import {SvgIcon} from '../../services/elements'
    import { onMount } from 'svelte';
    import { fly } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
    import CustomersList from './CustomersList.svelte'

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
    
    onMount(async() =>{
        getCustomers();
    }) 

    

</script>

{#if deviceType.desktop}
    <div class="bbCSw d-flex round bg-white shadow-ticket br-100 px-4 py-2 p-r" use:subMenu>
        {#if $accountInformation}
            <div class="w100">
                <span class="db w100 t-8 bbCSw_fn">
                    {$accountInformation.firstName}
                    {#if $accountInformation.customerName}
                        <span class="dib t-4 fs90">({$accountInformation.customerName})</span>
                    {/if}
                </span>
                {#key $accountInformation}
                    <span class="db w100 t-4 bbCSw_b text-muted">Available Balance: <b>{FormatString.Currency($accountInformation.availableFunds)}</b></span>
                    {/key}
            </div>
            <div class="bbCSw_ar_w flex-1 d-flex align-items-center">
                <SvgIcon className="bbCSw_ar" icon="arrow-down" size="xxxxs" />
            </div>
        {/if}
        {#if showSubMenu}
            <div use:subMenuEnter in:fly={{y:30, duration:300, easing:quintOut}} on:mouseenter={subMenuEnter} on:mouseleave={subMenuLeave} class="bbSubMenu b-r bg-white shadow-menu p0 p-a z5 wfc align-self-start d-flex flex-column" style="top:110%;right:0px">
                <CustomersList customers={customers} bind:preventCompClose={preventClose} bind:compTimer={subTmr} />
            </div>
        {/if}
    </div>
{/if}



<style>
    .bbCSw {min-width:180px; cursor:pointer;}
    .bbCSw_fn {font-size: 14px; line-height: 15px; margin-bottom: 2px;}
    .bbCSw_b {font-size: 12px; line-height: 11px;}
    .bbCSw_ar_w {min-width:20px;}
    :global(.bbCSw .bbCSw_ar) {transition:all 0.2s ease; position: relative; right:-15px; transform:rotate(0deg)}
    :global(.bbCSw:hover .bbCSw_ar) { transform:rotate(180deg);}
    .bbSubMenu { min-width:350px; cursor:initial; max-height:70vh; height:fit-content; min-height:fit-content;}
</style>
