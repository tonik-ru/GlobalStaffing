<script lang="ts">
	import { Context, Link, SvgIcon, Button, SearchExpand, Input, Label } from '../../services/elements'
	import fetch from '../../services/utilities/fetch';
	import {FormatString} from '../../services/utilities/format';
	import {Regex} from '../../services/utilities/regex';
	import WalletLoader from '../loaders/WalletLoader.svelte';
    import { scale } from 'svelte/transition';

    let accounts = [];
    let parsedData = false;
    let accountsTotal = 0;
    let availableAccTypes = []
    let availableAssets = []
	const getAccounts = async () => {
		const request = await fetch.POSTJSONSILENT("getAccounts", {dashboard:true});
        if (request.ok) {
            accounts = await request.json();
            for (let a of accounts) {
                if (a.typeName) {
                    a["typeAccount"] = a.typeName.toLowerCase().replace(Regex.Space(),'').trim();
                    if (!availableAccTypes.includes(a["typeAccount"])) {
                        availableAccTypes.push(a["typeAccount"])
                    }
                    if (!availableAssets.includes(a["coinCode"])) {
                        availableAssets.push(a["coinCode"])
                    }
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
	
	


    const depositIntoAccount = address => {
        window["quickDeposit"](address);
    }
    const withdrawAccount = id => {
        location.replace("/Pay/Withdraw")
    }
    const transferFromAccount = id => {
        window["prepareTransfer"]("",id)
    }
    const editAccount = id => {
        window["redirectStorage"]("/Accounts", "editAcc", "accountW"+id)
    }

    let hideEmpty = false;
    let filtering = false;
    let filterChecking = false;
    let filterRegularAccount = false;
    let filterRewards = false;
    let filterBankAccounts = false;
    let filterConnectors = false;
    let filterDebitCards = false;

    const checkFiltering = () => {
        if (filterChecking || filterRegularAccount || filterRewards || filterBankAccounts || filterConnectors || filterDebitCards) {
            filtering = true;
        } else {
            filtering = false;
        }
    }

    let filterredAssets = [];
    let filteringAssets = false;
    const filterAsset = asset => {
        filteringAssets = false; // helps retrigger svelte html condition

        if (!filterredAssets.includes(asset)) {
            filterredAssets.push(asset);
        } else {
            const index = filterredAssets.indexOf(asset);
            if (index > -1) {
                filterredAssets.splice(index, 1);
            }
        }
        
        if (filterredAssets.length > 0) {
            filteringAssets = true;
        } else {
            filteringAssets = false;
        }
        checkFiltering();
    }
    
    
</script>

{#if parsedData}
    <div class="d-flex flex-row align-items-center mb-3 gap-3">
        <h5>My Accounts</h5>
        <div class="ms-auto text-end">
            <span class="db fs110 t-6 lh-1 mb-1">{FormatString.Currency(accountsTotal)}</span>
            <span class="db text-muted fs70 w100 lh-1">Total Available Balance</span>
        </div>
        <div class="d-flex flex-row gap-2">
            <SearchExpand element="accounts_w" child="account_w" side="right" />
            <div class="d-flex flex-row bg-white p0 ss br-100">
                <Context className="dashScrope hasTitle" keepOpen activate>
                    <span class="gs_cm_title">Filter Accounts</span>
                    <Label text="By Type" />
                    <span class="gs_cm_item" on:click={()=> {filterChecking = !filterChecking; checkFiltering()}} >Checking Account</span>
                    {#if availableAccTypes.includes("account")}
                        <span class="gs_cm_item" on:click={()=> {filterRegularAccount = !filterRegularAccount; checkFiltering()}} >Accounts</span>
                    {/if}
                    {#if availableAccTypes.includes("rewardsaccount")}
                        <span class="gs_cm_item" on:click={()=> {filterRewards = !filterRewards; checkFiltering()}} >Rewards Accounts</span>
                    {/if}
                    {#if availableAccTypes.includes("bank")}
                        <span class="gs_cm_item" on:click={()=> {filterBankAccounts = !filterBankAccounts; checkFiltering()}} >Bank Accounts</span>
                    {/if}
                    {#if availableAccTypes.includes("connector")}
                        <span class="gs_cm_item" on:click={()=> {filterConnectors = !filterConnectors; checkFiltering()}} >Connectors</span>
                    {/if}
                    {#if availableAccTypes.includes("debitcard")}
                        <span class="gs_cm_item" on:click={()=> {filterDebitCards = !filterDebitCards; checkFiltering()}} >Debit Cards</span>
                    {/if}

                    <Label text="By Asset" />
                    {#each availableAssets as asset}
                        <span class="gs_cm_item" on:click={()=> filterAsset(asset)} >{asset}</span>
                    {/each}

                    <span class="gs_cm_item" on:click={()=> {hideEmpty = !hideEmpty; checkFiltering()}} >Hide Empty Accounts</span>
                    <Input label="Custom Filters" size="sm" />
                </Context>
                <Button kind="link p0" className="text-default" icon="settings" iconSize="xxs" />
            </div>
        </div>
    </div>
    {#if accounts.length > 0}
        <div class="d-flex gap-4 flex-column accounts_w">
            {#each accounts as a,i}
                {#if
                    (!hideEmpty || hideEmpty && a.balanceFiat != 0) &&
                    (!filtering ||
                        ( 
                            (filterChecking && a.typeAccount == "checking") ||
                            (filterRegularAccount && a.typeAccount == "account") ||
                            (filterRewards && a.typeAccount == "rewardsaccount") ||
                            (filterBankAccounts && a.typeAccount == "bank") ||
                            (filterConnectors && a.typeAccount == "connector") ||
                            (filterDebitCards && a.typeAccount == "debitcard")
                        )
                    ) &&
                    (!filteringAssets || filterredAssets.includes(a["coinCode"]))
                }
                    
                    <div in:scale="{{duration:150 + (i > 5 ? 250 : i*50) , start: 0.95}}" class="account_w shadow-ticket d-flex flex-column bg-white b-r type-{a.typeAccount}">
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
                                a.isDepositAllowed ? {text: "Deposit Funds", value: "2", onClick: () => depositIntoAccount(a.address)} : null,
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
                                    <h5 class="t-ac6 p0 m0">{FormatString.Currency(a.balanceFiat)}</h5>
                                    <SvgIcon coinCode={a.coinCode} size="xxs" />
                                    <span class="text-muted fs70 w100">Available Balance</span>
                                </div>
                            </div>
                        {/if}
                    </div>
                {/if}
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


