<script lang="ts">
	import { sessionSettings } from '../../services/utilities/stores'
	import { Context, Link, SvgIcon, Search } from '../../services/elements'
	import Data from '../../services/utilities/data';
	import fetch from '../../services/utilities/fetch';
	import {FormatString} from '../../services/utilities/format';
	import {Regex} from '../../services/utilities/regex';

	$: settings = $sessionSettings;
	
    let accounts = [];
    let parsedData = false;
	const getAccounts = async () => {
		//settings = await data.get("sessionSettings");
		const request = await fetch.POSTJSONSILENT("Accounts", {});
        if (request.ok) {
            accounts = await request.json();
            parsedData = true;
            console.log(accounts);
            
            
        }
	}

    let promise = getAccounts();
	
	//getAccounts();
    
</script>

{#if parsedData}
    {#if accounts.length > 0}
        <Search element="accounts_w" child="account_w"/>
        <div class="d-flex gap-4 flex-column accounts_w">
            {#each accounts as a}
                <div class="account_w shadow-ticket d-flex bg-white b-r type-{a.typeName.toLowerCase().replace(Regex.Space(),'').trim()}">
                    <div class="d-flex flex-row align-items-center w100 gap-2 p20">
                        <div class="acc_i">
                            <div class="acc_i_c p10 br-100 d-flex align-items-center justify-content-center">
                                <SvgIcon icon="{a.typeName.toLowerCase().replace(Regex.Space(),'').trim()}" fill="white" />
                            </div>
                        </div>
                        <div class="acc_n d-flex flex-column">
                            <span class="fs80 text-muted lh-1">{a.typeName} Account</span>
                            <Link text="{a.displayName}" className="t-6 fs100" />
                        </div>
                        <Context className="ms-auto" />
                    </div>
                </div>
            {/each}
        </div>
    {/if}
{/if}

<style>
    .acc_i_c {width: 40px; height:40px; text-align: center; background-color:var(--color-success);}
    :global(.acc_i_c svg) {width:100% !important;}
    :global(.type-checking .acc_i_c svg) {max-width:19px;}
    .type-checking .acc_i_c {background-color:var(--bg-primary);}
    .type-connector .acc_i_c {background-color:var(--color-warning);}
</style>


