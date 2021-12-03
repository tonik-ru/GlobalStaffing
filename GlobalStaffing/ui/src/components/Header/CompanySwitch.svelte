<script lang="ts">
    import { accountInformation } from '../../services/utilities/stores'
	import fetch from '../../services/utilities/fetch';
	import Data from '../../services/utilities/data';
	import Storage from '../../services/utilities/storage';
	import {FormatString} from '../../services/utilities/format';
	import {Link, Button, SvgIcon, Search, Action} from '../../services/elements'
	import { fly } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
    import { onMount } from 'svelte';
    import {switchCustomer} from './services'
    import {userLogoff} from '../Login/services'

    export let deviceType = {};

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
                if (scrollBar) scrollBar.destroy();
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
    let companyFilter;
    const getCustomers = async () => {
        settings = await dt.download("sessionSettings",{customers:true}, {store:false});
        customers = settings["customerList"];
    }
    
    const companyPin = async (pin,item,id) => {
        event.preventDefault();
        event.stopPropagation();
        let cList = customers;
        if (pin) {
            cList["pinned"].push(cList["notpinned"][item]);
            cList["notpinned"].splice(item, 1);
            cList["pinned"].sort(function(a, b){
                if(a.name < b.name) { return -1; }
                if(a.name > b.name) { return 1; }
                return 0;
            });
        } else {
            cList["notpinned"].push(cList["pinned"][item]);
            cList["pinned"].splice(item, 1);
            cList["notpinned"].sort(function(a, b){
                if(a.name < b.name) { return -1; }
                if(a.name > b.name) { return 1; }
                return 0;
            });
        }
        const savePin = await fetch.POSTJSON("saveCustomerPin", {id:id, pinned:pin}); 
        customers = cList;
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

    var scrollBar;
    const createScrollBar = (node) => {
        import ('smooth-scrollbar').then(module=> {
            module.default.attachStyle();
            scrollBar = new module.default(node, {alwaysShowTracks:true});
            scrollBar.addListener((status) => {
                clearTimeout(subTmr);
            });
        });
    }

</script>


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
            <div class="p-a top-0 bg-blur w100 z10 shadow-menu ns p15 pb-4">
                <div class="d-flex align-items-center justify-content-center w100">
                    <div class="w100">
                        <span class="db t-6 fs110">
                            {$accountInformation.firstName}
                        </span>
                        {#if $accountInformation.customerName}
                            <span class="db t-4 fs90">
                                {$accountInformation.customerName}
                            </span>
                        {/if}
                    </div>
                    <div class="flex-1 d-flex gap-1">
                        <!-- <Button data-tip="Dark Mode (BETA)" onClick={toggleDarkMode} icon="darkmode" iconSize="xxxs" iconAlign="center" kind="primary" className="bbCSw_sc_i set " /> -->
                        <Button data-tip="Settings" onClick={()=> location.replace("/settings")} icon="settings" iconSize="xxxs" iconAlign="center" kind="primary" className="bbCSw_sc_i set " />
                        <Button data-tip="Logoff" onClick={userLogoff} icon="power-off" iconSize="xxxs" iconAlign="center" kind="danger" className="bbCSw_sc_i lout"  />
                    </div>
                </div>

                <div>
                    <Search autoFocus element="bbCSw_list" child="li" className="w100 mt-2" componentClass="bg-blur" />
                </div>
            </div>

            <div class="bbCSw_list_w d-flex w100 h-100 overflow-h hfc">
                <div class="bbCSw_list p15 w100 db" use:createScrollBar>
                    {#if customers}
                        {#if customers["pinned"].length > 0}
                            <ul>
                                {#each customers["pinned"] as company,i}
                                {#if !companyFilter || (companyFilter && companyFilter == company["tag"])}
                                <li>
                                    <Action className="br mb-2 p-r company_btn" POSTURL="usersLogin" POSTJSON={{switchC:company["link"]}} on:submit={()=>switchCustomer(company["link"])} bind:modalOpen={preventClose}>
                                        <div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
                                            <Link icon="pin-unset" className="text-muted p-a l0 l-l c_pin active" iconSize="xs" onClick={()=>companyPin(false,i,company["id"])} />
                                            <span class="tag db t-6 fs80 text-muted w100">{company["tag"]}</span>
                                            <span class="name db t-6 w100">{company["name"]}</span>
                                        </div>
                                    </Action>
                                </li>
                                {/if}
                                {/each}
                            </ul>
                        {/if}
                        {#if customers["pinned"].length > 0 &&  customers["notpinned"].length > 0}
                        <br>
                        {/if}
                        {#if customers["notpinned"].length > 0}
                            <ul>
                                {#each customers["notpinned"] as company,i}
                                    {#if !companyFilter || (companyFilter && companyFilter == company["tag"])}
                                        <li>
                                            <Action className="br mb-2 p-r company_btn" POSTURL="usersLogin" POSTJSON={{switchC:company["link"]}} on:submit={()=>switchCustomer(company["link"])} bind:modalOpen={preventClose}>
                                                <div class="w100 db company_btn_i d-flex flex-column justify-content-center align-items-center">
                                                    <Link icon="pin-set" className="text-muted p-a l0 l-l c_pin" iconSize="sm" onClick={()=>companyPin(true,i,company["id"])}/>
                                                    <span class="tag db t-6 fs80 text-muted w100">{company["tag"]}</span>
                                                    <span class="name db t-6 w100">{company["name"]}</span>
                                                </div>
                                            </Action>
                                        </li>
                                    {/if}
                                {/each}
                            </ul>
                        {/if}
                    {/if}
                </div>
            </div>


        </div>


       
    {/if}
</div>


<style>
    .bbCSw {min-width:180px; cursor:pointer;}
    .bbCSw_fn {font-size: 14px; line-height: 15px; margin-bottom: 2px;}
    .bbCSw_b {font-size: 12px; line-height: 11px;}
    .bbCSw_ar_w {min-width:20px;}
    :global(.bbCSw .bbCSw_ar) {transition:all 0.2s ease; position: relative; right:-15px; transform:rotate(0deg)}
    :global(.bbCSw:hover .bbCSw_ar) { transform:rotate(180deg);}
    .bbSubMenu { min-width:350px; cursor:initial; max-height:70vh; height:fit-content; min-height:fit-content;}
    .bbCSw_list_w {max-height:70vh;}

    :global(.bbCSw_sc_i) {border-radius:50px; padding:0;  width:32px; height:32px; display: flex; align-items: center; justify-content: center;}
    :global(.bbCSw_list_w .scroll-content) {padding-top:120px;}
    :global(.bbCSw_list_w .scrollbar-track-y) {z-index: 11;}
    .bbCSw_list_w ul {list-style: none; margin: 0; padding:0;}
    .bbCSw_list_w ul li {margin: 0; padding:0;}
    :global(.company_btn) {cursor:pointer;min-height:32px; padding:3px 1px; border-radius:var(--border-radius); text-align: center; display:flex; align-items: center; justify-content: center;}
    :global(.company_btn:hover) {background: var(--bg-default);}
</style>
