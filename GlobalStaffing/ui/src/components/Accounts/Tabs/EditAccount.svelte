<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, ToggleButton, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { device } from '../../../services/utilities/general';
	import { publicTokens, accountInformation, publicTokensConsolidated, menus } from '../../../services/utilities/stores';
    import { exchangeTypesArray, exchangeTypes, getKeyByValue } from '../../../services/misc/types';
	
    export let editType = '';
    export let data;
    export let handleClose;
    export let saveAccount;
    export let isDashboard = false;
    let accounts_ = [{}],
        proxyList = [],
        mounted = false;
                // networks = [];
    const core = new Accounts();

    onMount(async () => {
		if (editType == "apps" ){
            proxyList = await core.getProxies();
        }else if(editType == 'addresses'){
            let ac = await core.getAccounts();
            accounts_ = ac.filter((x) => {
                return x.isDepositAllowed;
            });
            
        }else if(editType == 'wallet'){
            if (data.type == 1 || data.type == 2 || data.type == 3) {
                await core.getWallets();
            }
            if (data.type == 6) {
                await core.getCards();
            }
        }else if(editType == 'cards'){
            if (isDashboard){
                let d = await core.getCards();
                console.log(d, data);
                data = d.filter(e => {return e.id == data.appID})[0];

            }
          
        }
        mounted = true;
        console.log(data);
	});

    const openBlank = (e) => {
		let url = 'https://etherscan.io/address/' + e;
		window.open(url, '_blank').focus();
	};
    
</script>
{#if (mounted)}
<Modal
    allowFootSlot={true}
    kind="crystal"
    title="Edit"
    open={mounted}
    on:submit={() => saveAccount(data)}
    on:close={() => {
        handleClose(false);
}}>
    <div slot="subtitle" class="w100 {$device.mobile ? 'd-none' : ''}">
        <div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
            <div class="d-flex i-vc justify-content-between gap-1 w100">
                <div class="d-flex i-vc justify-content-center gap-4 flex-column flex-md-row w100 p-4 p-md-0">
                    <div class="mw100 gap-1">
                        <h5 class="mb-1">Edit {data.name}</h5>
                    </div>
                </div>
            </div>
        </div>
    </div>
    {#if editType == 'wallet'}
        <div>
            <div class="fg mb-3 row">
                {#if data.type == 1 || data.type == 2 || data.type == 3}
                    <Dropdown label="Wallet" disabled readonly items={$AccountsInterface.objects.wallets} itemsConstructor="text:name,value:id" bind:selectedValue={data.appID} />
                {/if}
                {#if data.type == 6}
                    <Dropdown label="Debit Card" items={$AccountsInterface.objects.cards} itemsConstructor="text:name,value:id" bind:selectedValue={data.appID} />
                {/if}
            </div>
            <div class="fg mb-3 row">
                <Input bind:value={data.name} label="Name" />
            </div>
            {#if $device.mobile && (data.type == 6 || data.type == 2)}
                <div class="fg mb-3 row">
                    <ToggleSwitch label="Pin on Dashboard" bind:checked={data.favorite} />
                </div>
            {/if}
        </div>        
    {:else if editType == 'addresses'}
        <div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <ToggleButton
                        label="Coin *"
                        disabled
                        coins
                        required
                        preselectItem={false}
                        items={$publicTokensConsolidated}
                        itemsConstructor="text:coinCode,value:coinCode,value2:network,sub:network"
                        bind:selectedValue={data.bankName} />
                </div>
                <!-- <div class="col-6">
                    <ToggleButton label="Network" required preserveSelectedValue items={networks} itemsConstructor="text:network,value:network" bind:selectedValue={data.network} />
                </div> -->
            </div>
            <div class="fg mb-3 row">
                <div class="col-12 d-flex">
                    <div class="flex-1">
                        <Input actionIcon="eye" actionIconTip="View" actionIconFunction={() => openBlank(data.bankID)} bind:value={data.bankID} label="Wallet" disabled />
                    </div>
                    <div class="px-1 mt-4">
                        <Button icon="clipboard" size="lg" iconSize="s" clipboard={data.bankID} kind="default" />
                    </div>
                </div>
            </div>
            <div class="fg mb-3 row">
                <Input bind:value={data.name} label="Wallet Name *" />
            </div>
            {#if !data.isSecretKeyExists}
                <div class="fg mb-3 row">
                    <div class="col-12">
                        <Dropdown
                            label="Auto-Transfer To"
                            forceDefault={[{ name: 'Off', GroupID: 0 }]}
                            items={accounts_}
                            itemsConstructor="text:name,value:GroupID"
                            bind:selectedValue={data.forwardToGroupID} />
                    </div>
                </div>
                <div class="fg mb-3 row">
                    <div class="col-12 mt-3">
                        <ToggleSwitch label="Enable BB Wallet" bind:checked={data.forceOriginalBlockchain} disabled={data.coins && data.coins.length > 1} />
                        <span class="fs70 text-muted db mt-1">BB Wallet is faster and has lower transaction fees.<br />Disabling will create a non-BB wallet on coin's original network.</span>
                    </div>
                </div>
            
            {/if}
        </div>
    {:else if editType == 'apps'}
        <div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <ToggleButton
                        disabled
                        bind:selectedValue={data.exchangeID}
                        className="mt-3"
                        on:select={() => {
                            core.handleType(true);
                        }}
                        itemsConstructor="text:name,value:id"
                        items={exchangeTypesArray} />
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12 d-flex">
                    <div class="flex-1">
                        <Dropdown label="Proxy" forceDefault={[{ name: 'Default', id: 0 }]} items={proxyList} itemsConstructor="text:name,value:id" bind:selectedValue={data.proxyID} />
                    </div>
                    <div class="px-1 mt-4">
                        <Button
                            disabled={data.proxyID == 0 ? true : false}
                            icon={$AccountsInterface.states.proxyState == 'default'
                                ? 'exchange'
                                : $AccountsInterface.states.proxyState == 'load'
                                ? 'nopack/animated-fixed-loader'
                                : $AccountsInterface.states.proxyState == 'success'
                                ? 'nopack/animated-success'
                                : 'warning-red'}
                            text="Test"
                            size="lg"
                            iconSize="s"
                            onClick={() => core.checkProxy(data.proxyID)}
                            kind="default" />
                    </div>
                </div>
            </div>

            <div class="fg mb-3 row">
                <div class="col-12 d-flex">
                    <div class="flex-1">
                        <Input bind:value={data.apiKey} label="API Key" />
                    </div>
                    <div class="px-1 mt-4">
                        <Button
                            disabled={data.apiKey == '' ? true : false}
                            icon={$AccountsInterface.states.appState == 'default'
                                ? 'exchange'
                                : $AccountsInterface.states.appState == 'load'
                                ? 'nopack/animated-fixed-loader'
                                : $AccountsInterface.states.appState == 'success'
                                ? 'nopack/animated-success'
                                : 'warning-red'}
                            text="Test"
                            size="lg"
                            iconSize="s"
                            onClick={() => core.checkApp(data)}
                            kind="default" />
                    </div>
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input bind:value={data.secretKey} label="Secret Key" />
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input bind:value={data.name} label="Connector Name" />
                </div>
            </div>
            {#if $accountInformation.isSuperUser}
                <div class="fg mb-3 row">
                    <div class="col-12">
                        <Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={data.lockedType} />
                    </div>
                </div>
            {/if}
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input bind:value={data.tag} label="Tag" />
                </div>
            </div>
        </div>
    {:else if editType == 'cards'}
        <div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input bind:value={data.bankName} label="Card" disabled />
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input bind:value={data.name} label="Name" />
                </div>
            </div>
            <div class="fg mb-3 row rowSeparatorTitle"><span>Card Auto Replenish Settings</span></div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Label
                        text="Auto Replenish"
                        tip={`This feature will ensure that your debit card always funded.  System will fund the card with amount of your choice once card's balance falls below choosen threshold. Prinmary Account will be used to fund your card and must have enough funds to settle transaction.  Fees may apply.`} />
                    <ToggleSwitch bind:checked={data.autoReplenish} />
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input format="currency" bind:value={data.autoReplinishMinTrigger} disabled={!data.autoReplenish} label="Minimal Balance" />
                </div>
            </div>
            <div class="fg mb-3 row">
                <div class="col-12">
                    <Input format="currency" bind:value={data.autoReplinishAmount} disabled={!data.autoReplenish} label="Replenish Amount" />
                </div>
            </div>
        </div>
    {/if}

    <div slot="footSlot" class="w100 {$device.mobile || editType !== 'wallet' ? 'd-none' : ''}">
        {#if (editType == 'wallet')}
        <div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
            <div class="d-flex i-vc justify-content-between gap-1 w100">
                <div class="d-flex i-vc justify-content-center gap-4 flex-column flex-md-row w100 p-4 p-md-0">
                    <div class="mw100 gap-1">
                        
                        {#if data.type == 6 || data.type == 2}
                            <div class="fg mb-3 row">
                                <ToggleSwitch label="Pin on Dashboard" bind:checked={data.favorite} />
                            </div>
                        {/if}
                    </div>
                </div>
            </div>
        </div>
        {/if}
    </div>

    </Modal>
{/if}