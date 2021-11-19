<script lang="ts">
	import { sessionSettings } from '../../services/utilities/stores'
	import { Context, Link, SvgIcon, Search, SearchExpand } from '../../services/elements'
	import fetch from '../../services/utilities/fetch';
	import {FormatString} from '../../services/utilities/format';
	import {Regex} from '../../services/utilities/regex';
	import WalletLoader from '../loaders/WalletLoader.svelte';

	$: settings = $sessionSettings;
	
    let accounts = [];
    let parsedData = false;
    let accountsTotal = 0;
	const getAccounts = async () => {
		//settings = await data.get("sessionSettings");
		const request = await fetch.POSTJSONSILENT("getAccounts", {dashboard:true});
        if (request.ok) {
            accounts = await request.json();
            for (let a of accounts) {
                if (a.typeName) {
                    a["typeAccount"] = a.typeName.toLowerCase().replace(Regex.Space(),'').trim();
                }
                if (a.balanceFiat) {
                    accountsTotal += a.balanceFiat
                }
            }
            parsedData = true;
            console.log(accounts);
            
            
        }
	}

    let promise = getAccounts();
	
	


    const depositIntoAccount = id => {
    }
    const withdrawAccount = id => {
    }
    const transferFromAccount = id => {
    }
    const editAccount = id => {
    }



    
</script>

{#if parsedData}
    <div class="d-flex flex-row align-items-center mb-3 gap-3">
        <h5>My Accounts</h5>
        <div class="ms-auto text-end">
            <span class="db fs110 t-6 lh-1 mb-1">{FormatString.Currency(accountsTotal)}</span>
            <span class="db text-muted fs70 w100 lh-1">Total Available Balance</span>
        </div>
        <div>
            <SearchExpand element="accounts_w" child="account_w" side="right" />
        </div>
    </div>
    {#if accounts.length > 0}
        <div class="d-flex gap-4 flex-column accounts_w">
            {#each accounts as a}
                <div class="account_w shadow-ticket d-flex flex-column bg-white b-r type-{a.typeAccount}">
                    <div class="d-flex flex-row align-items-center w100 gap-2 p20">
                        <div class="acc_i">
                            <div class="acc_i_c p10 br-100 d-flex align-items-center justify-content-center">
                                <SvgIcon icon="{a.typeAccount}" fill="white" />
                            </div>
                        </div>
                        <div class="acc_n d-flex flex-column">
                            <span class="fs80 text-muted lh-1">{a.typeName}{!a.isTransferAllowed ? " | View Only" : ""}</span>
                            <Link text="{a.displayName}" kind="" className="t-6 fs100" />
                            {#if a.typeAccount != "checking" && a.typeAccount != "rewardsaccount"}
                                <div class="d-flex flex-row align-items-center flex-wrap gap-x-2">
                                    <span class="fs120 t-6 p0 m0">{FormatString.Currency(a.balanceFiat)}</span>
                                    <SvgIcon coinCode={a.coinCode} coinAmount={a.balanceCoin} fiatAmountHide size="xxs" />
                                </div>
                            {/if}
                        </div>
                        <Context className="ms-auto" items={[
                            {text: "Account Activity", value: "0", onClick: () => location.replace("/Transactions")},
                            a.isDefault ? {text: "Pay Bills", value: "1", onClick: () => location.replace("/Pay/Bill") } : null,
                            a.isDepositAllowed ? {text: "Deposit Funds", value: "2", onClick: () => depositIntoAccount(a.id)} : null,
                            a.isTransferAllowed ? {text: "Transfer Funds", value: "4", onClick: () => transferFromAccount(a.id)} : null,
                            a.isPaymentAllowed ? {text: "Withdraw", value: "3", onClick: () => withdrawAccount(a.id)} : null,
                            {},
                            a.blockchainInternalURL ? {text: "Internal Blockchain", value: "5", onClick: () => location.replace(a.blockchainInternalURL)} : null,
                            a.blockchainExternalURL ? {text: "External Blockchain", value: "6", onClick: () => location.replace(a.blockchainExternalURL)} : null,
                            {text: "Edit Account", value: "7", onClick: () => editAccount(a.id)}
                        ]}/>
                    </div>
                    {#if a.typeAccount == "checking" || a.typeAccount == "rewardsaccount"}
                        <hr class="m0 p0" />
                        <div class="d-flex p20 pt-0">
                            <div class="d-flex flex-row align-items-center flex-wrap gap-x-2">
                                <h5 class="t-6 p0 m0">{FormatString.Currency(a.balanceFiat)}</h5>
                                <SvgIcon coinCode={a.coinCode} size="xxs" />
                                <span class="text-muted fs70 w100">Available Balance</span>
                            </div>
                        </div>
                    {/if}
                </div>
            {/each}
        </div>
    {/if}
{:else}
    <WalletLoader width="100%" />
    <WalletLoader width="100%" />
    <WalletLoader width="100%" />
{/if}

<style>
    .acc_i_c {width: 40px; height:40px; text-align: center; background-color:#51b938;}
    :global(.acc_i_c svg) {width:100% !important;}
    :global(.type-checking .acc_i_c svg) {max-width:19px;}
    .type-checking .acc_i_c {background-color:#4471dc;}
    .type-rewardsaccount .acc_i_c {background-color:#aa62ed;}
    .type-connector .acc_i_c {background-color:#F9BE18;}
</style>


