<script lang="ts">
    import { Context, Link, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox, ChartsMinimal } from '../../services/elements';
    import { FormatString } from '../../services/utilities/format';
    import { device } from '../../services/utilities/general';
    import { AccountsInterface } from './services';
    import WalletLoader from '../loaders/WalletLoader.svelte';
    import { scale, fly } from 'svelte/transition';
    import { Accounts, accountActivity, getAccounts } from './services';
    import { onMount } from 'svelte';
    import AccountDetails from './AccountDetails.svelte';
    import Wizard from '../Accounts/Wizard.svelte';

    let core = new Accounts();
    let _sortable;

    onMount(async () => {
        await getAccounts();
        let hasFilter = core.getFilters();
        if (hasFilter) {
            rememberFilter = true;
            setAllFilters(hasFilter);
        }
    });

    const withdrawAccount = (id) => {
        location.replace('/Pay/Withdraw');
    };
    const transferFromAccount = (id) => {
        window['prepareTransfer']('', id);
    };
    const editAccount = (object) => {
        let type = 'accountW';
        if (object.typeAccount == 'debitcard') {
            type = 'accountD';
        } else if (object.typeAccount == 'bankconnector') {
            type = 'accountB';
        } else if (object.typeAccount == 'apiconnector') {
            type = 'accountC';
        }
        window['redirectStorage']('/Accounts', 'editAcc', type + object.id);
    };

    /* ---------- FILTERS ---------- */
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

        if (rememberFilter) {
            saveFilters();
        }
    };

    let filterredAssets = [];
    let filteringAssets = false;
    const filterAsset = (asset) => {
        filteringAssets = false; // helps retrigger svelte html condition
        if (!filterredAssets.includes(asset)) {
            filterredAssets.push(asset);
        } else {
            const index = filterredAssets.indexOf(asset);
            if (index > -1) {
                filterredAssets.splice(index, 1);
            }
        }
        filterredAssets = filterredAssets;
        if (filterredAssets.length > 0) {
            filteringAssets = true;
        } else {
            filteringAssets = false;
        }
        checkFiltering();
    };

    const removeAssetFilter = (item) => {
        if (filterredAssets.length) {
            let index = filterredAssets.indexOf(item);
            filterredAssets.splice(index, 1);
            filterredAssets = [...filterredAssets];
        }
        if (filterredAssets.length == 0) {
            filteringAssets = false;
        }
        checkFiltering();
    };

    const clearAllFilters = () => {
        hideEmpty = false;
        filtering = false;
        filterChecking = false;
        filterRegularAccount = false;
        filterRewards = false;
        filterBankAccounts = false;
        filterConnectors = false;
        filterDebitCards = false;
        filterredAssets = [];
        filteringAssets = false;
        balanceFilter = false;
        balanceFilterAmount = undefined;
        if (balanceFilterRef) {
            balanceFilterRef.value = '';
        }
    };

    const setAllFilters = (existingFilters) => {
        if (typeof existingFilters == 'object') {
            hideEmpty = existingFilters.hideEmpty;
            filtering = existingFilters.filtering;
            filterChecking = existingFilters.filterChecking;
            filterRegularAccount = existingFilters.filterRegularAccount;
            filterRewards = existingFilters.filterRewards;
            filterBankAccounts = existingFilters.filterBankAccounts;
            filterConnectors = existingFilters.filterConnectors;
            filterDebitCards = existingFilters.filterDebitCards;
            filterredAssets = existingFilters.filterredAssets;
            filteringAssets = existingFilters.filteringAssets;
            balanceFilter = existingFilters.balanceFilter;
            balanceFilterMod = existingFilters.balanceFilterMod;
            balanceFilterAmount = existingFilters.balanceFilterAmount;
            if (balanceFilterRef) {
                balanceFilterRef.value = balanceFilterAmount;
            }
        }
    };

    let dashSettings = false;
    let accountSmallList = false;
    let balanceFilterRef;
    let balanceFilter = false;
    let balanceFilterMod = '>';
    let balanceFilterAmount = undefined;
    let rememberFilter = false;

    $: if (!dashSettings) {
        accountSmallList = false;
    }

    const enableSortable = () => {
        dashSettings = !dashSettings;

        if (dashSettings) {
            import('sortablejs').then((module) => {
                let Sortable = module.default;
                setTimeout(() => {
                    var el = document.querySelector('#accountsList');
                    if (el) {
                        if (typeof _sortable !== 'undefined') {
                            _sortable.destroy();
                        }
                        _sortable = Sortable.create(el, {
                            animation: 250,
                            delay: 80,
                            delayOnTouchOnly: true,
                            dataIdAttr: 'data-id',
                            scroll: document.body, // or HTMLElement
                            forceFallback: true,
                            dragoverBubble: true,
                            fallbackTolerance: $device.desktop ? 30 : 0,
                            scrollSensitivity: 150, // px, how near the mouse must be to an edge to start scrolling.
                            scrollSpeed: 200, // px
                            onEnd: () => {
                                // let ids = _sortable.toArray() || [];
                                let ids = [];
                                let children = _sortable.el.querySelectorAll('div[data-id]');
                                if (children.length > 0) {
                                    for (let c of children) {
                                        ids.push(c.getAttribute('data-id'));
                                    }
                                    if (ids.length > 0) {
                                        core.sortAccounts(ids);
                                    }
                                }
                            },
                        });
                    }
                }, 100);
            });
        } else {
            _sortable.option('disabled', true);
        }
    };
    let unmaskTmr;
    const handleBalanceFilter = () => {
        clearTimeout(unmaskTmr);
        unmaskTmr = setTimeout(() => {
            if (balanceFilterAmount) {
                balanceFilter = true;
            } else {
                balanceFilter = false;
            }
            saveFilters();
        }, 50);
    };

    const saveFilters = () => {
        if (rememberFilter) {
            core.saveFilters({
                hideEmpty,
                filtering,
                filterChecking,
                filterRegularAccount,
                filterRewards,
                filterBankAccounts,
                filterConnectors,
                filterDebitCards,
                filterredAssets,
                filteringAssets,
                balanceFilter,
                balanceFilterMod,
                balanceFilterAmount,
            });
        } else {
            core.removeFilter();
        }
    };
    $: if (balanceFilterMod && rememberFilter) saveFilters();

    $: anyFilter = hideEmpty || filtering || filteringAssets || balanceFilter;
    /* ---------- END FILTERS ---------- */

    const showRecentTransactions = () => {
        let recentTransactionSection = document.getElementById('rcTr');
        if (recentTransactionSection) {
            recentTransactionSection.scrollIntoView();
        }
    };

    const accountClick = (node, account) => {
        let target = node ? node.target : '';
        if (target && (target.classList.contains('gsContextMenu') || target.closest('.gsContextMenu'))) {
            return;
        } else if (account.typeAccount == 'apiconnector') {
            return;
        }

        core.details(account);
    };

    let openWizard = false;
    const handleNewAccount = () => {
        openWizard = true;
    };
</script>

{#if openWizard}
    <Wizard bind:open={openWizard} />
{/if}
{#if $AccountsInterface.objects.accounts.length > 0}
    <!-- WALLETS TOP BAR WITH BALANCE AND FILTERS-->
    <div class="dash_hdr_w d-flex flex-row align-items-center mb-{$device.mobile ? '4' : '3'} gap-3 w100" class:dashSettings>
        <Device type="desktop,tablet">
            <div class="d-flex flex-column flex-1">
                <!-- <h5 class:mb0={anyFilter}>My Accounts</h5> -->
                <div class="text-start ps-lg-0 ps-xl-3">
                    <span class="db fs120 t-6 lh-1 mb-1">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
                    <span class="db text-muted fs80 w100 lh-1 nowrap mt-1">Total Available Balance</span>
                </div>
                <!-- {#if anyFilter}
                    <div class="dash_bc_w fs80 d-flex flex-row flex-wrap gap-1 align-items-center mt-1  ps-lg-0 ps-xl-3" in:scale="{{duration:200, start: 0.8}}">
                        <span class="text-muted">Showing:</span>
                        {#if filterChecking}
                        <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click="{() => {filterChecking = !filterChecking; checkFiltering()}}">
                            Checking
                            <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                        </span>
                        {/if}
                        {#if filterRegularAccount}
                        <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click="{() => {filterRegularAccount = !filterRegularAccount; checkFiltering()}}">
                            Accounts
                            <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                        </span>
                        {/if}
                        {#if filterRewards}
                        <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click="{() => {filterRewards = !filterRewards; checkFiltering()}}">
                            Rewards
                            <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                        </span>
                        {/if}
                        {#if filterBankAccounts}
                        <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click="{() => {filterBankAccounts = !filterBankAccounts; checkFiltering()}}">
                            Banks
                            <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                        </span>
                        {/if}
                        {#if filterDebitCards}
                        <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click="{() => {filterDebitCards = !filterDebitCards; checkFiltering()}}">
                            Cards
                            <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                        </span>
                        {/if}
                        {#if filterredAssets.length}
                            {#each filterredAssets as asset }
                                <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click={() => {removeAssetFilter(asset); }}>
                                    {asset}
                                    <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                                </span>
                            {/each}
                        {/if}
                        {#if hideEmpty}
                            <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click={()=> {hideEmpty = !hideEmpty; checkFiltering()}} >
                                Hide Empty
                                <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                            </span>
                        {/if}
                        {#if balanceFilter}
                            <span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click={()=> {balanceFilter = !balanceFilter; balanceFilterAmount = undefined; checkFiltering()}} >
                                {balanceFilterMod} {balanceFilterAmount}
                                <SvgIcon icon="close" size={6} className="ml-1 svg-10" />
                            </span>
                        {/if}

                    </div>
                {/if} -->
            </div>
        </Device>

        <div class={$device.mobile ? 'd-flex flex-row shadow-ticket bg-white p20 w100 flex-wrap justify-content-between' : 'pe-lg-0 pe-xl-3'}>
            <Device type="mobile">
                <div class="d-flex flex-column justify-content-center align-items-start">
                    <span class="db fs120 t-6 lh-1 mb-1">{FormatString.Currency($AccountsInterface.objects.accountsTotal)}</span>
                    <span class="db text-muted fs70 w100 lh-1 nowrap">Total Available Balance</span>
                </div>
            </Device>
            <div class="d-flex flex-row gap-2">
                <SearchExpand expanded={$device.desktop} element="accounts_w" child="account_wrp" side="right" maxWidth={230} />
                <Device type="desktop" />

                <div class="d-flex flex-row bg-white p0 ss br-100">
                    <Context className="dashScope hasTitle btn-{anyFilter ? 'primary' : 'white-default'} btr0 bbr0" icon="filter" iconSize="xxxs" keepOpen activate contextClass="mb-0 pb-0">
                        <span class="gs_cm_title d-flex align-items-center w100">
                            Filters
                            <Button text="Clear All" size="xs" kind="white" className="ms-auto" onClick={clearAllFilters} />
                        </span>

                        <Label text="Asset" className="px-3 mt-3" />
                        {#each $AccountsInterface.objects.availableAssets as asset}
                            <span class="gs_cm_item" class:active={filterredAssets.length > 0 && filterredAssets.includes(asset)} on:click={() => filterAsset(asset)}><SvgIcon coinCode={asset} showCoinCode={false} /> {asset}</span>
                        {/each}

                        <!-- <Label text="By Type" className="px-3 mt-2" />
                        <span class="gs_cm_item" on:click={()=> {filterChecking = !filterChecking; checkFiltering()}} class:active={filterChecking}  >Checking Account</span>
                        {#if $AccountsInterface.objects.availableAccTypes.includes("wallet")}
                            <span class="gs_cm_item" on:click={()=> {filterRegularAccount = !filterRegularAccount; checkFiltering()}} class:active={filterRegularAccount} >Accounts</span>
                        {/if} 
                        {#if $AccountsInterface.objects.availableAccTypes.includes("rewardswallet")}
                            <span class="gs_cm_item" on:click={()=> {filterRewards = !filterRewards; checkFiltering()}} class:active={filterRewards} >Rewards Accounts</span>
                        {/if}
                        {#if $AccountsInterface.objects.availableAccTypes.includes("bankconnector")}
                            <span class="gs_cm_item" on:click={()=> {filterBankAccounts = !filterBankAccounts; checkFiltering()}} class:active={filterBankAccounts} >Bank Accounts</span>
                        {/if}
                        {#if $AccountsInterface.objects.availableAccTypes.includes("apiconnector")}
                            <span class="gs_cm_item" on:click={()=> {filterConnectors = !filterConnectors; checkFiltering()}} class:active={filterConnectors} >Connectors</span>
                        {/if}
                        {#if $AccountsInterface.objects.availableAccTypes.includes("debitcard")}
                            <span class="gs_cm_item" on:click={()=> {filterDebitCards = !filterDebitCards; checkFiltering()}} class:active={filterDebitCards} >Debit Cards</span>
                        {/if} -->

                        <Label text="Balance" className="px-3 mt-3" />

                        <div class="d-flex flex-row gap-2 px-3 mt-2 mb-2">
                            <Dropdown
                                className="wfc"
                                items={[
                                    { text: 'Show >', value: '>' },
                                    { text: 'Show <', value: '<' },
                                    { text: 'Show =', value: '=' },
                                ]}
                                size="sm"
                                bind:selectedValue={balanceFilterMod} />
                            <Input size="sm" className="w100" format="currency" placeholder="Amount..." bind:valueUnmasked={balanceFilterAmount} bind:this={balanceFilterRef} onInput={handleBalanceFilter} />
                        </div>

                        <!-- <span class="gs_cm_item" on:click={()=> {hideEmpty = !hideEmpty; checkFiltering()}} class:active={hideEmpty} >Hide Empty Accounts</span> -->
                        <div class="d-flex w100 align-items-center justify-content-center p-2 bg-default mt-4">
                            <Checkbox text="Remember" className="AlignCenter" size="sm" on:checked={saveFilters} bind:checked={rememberFilter} />
                        </div>
                    </Context>
                    <Button kind="white-default" className="p0 br-100 btl0 bbl0 dash_setBtn {dashSettings ? 'active' : ''}" icon="settings" iconSize="xxs" onClick={enableSortable} />
                </div>
                {#if dashSettings && $device.desktop && $AccountsInterface.objects.accounts.length > 10}
                    <Button kind="white-default" className="p0 br-100 dash_setBtn ss {accountSmallList ? 'active' : ''}" icon="minimize" iconSize="xxs" onClick={() => (accountSmallList = !accountSmallList)} />
                {/if}

                <Button kind="primary" className="p0 br-100 dash_setBtn ss" icon="add-plus" iconSize="xxxxs" data-tip="New Wallet/Connector" onClick={handleNewAccount} />
            </div>

            <Device type="mobile">
                <span class="flex-break w100" />
                <Button className="w100 mt-3" kind="default" size="md" onClick={showRecentTransactions}>
                    <div class="d-flex flex-row w100 gap-3 align-items-center justify-content-between">
                        <div>
                            <SvgIcon icon="time-left" />
                            <span>Recent Transactions</span>
                        </div>
                        <SvgIcon icon="arrow-right" size="xxxxs" />
                    </div>
                </Button>
            </Device>
        </div>
    </div>

    <!-- LIST OF ACCOUNTS-->

    {#if $AccountsInterface.objects.accounts.length > 0}
        <div id="accountsList" class="d-flex {dashSettings ? 'gap-0' : $AccountsInterface.objects.largeList ? 'gap-2' : 'gap-3'} flex-column accounts_w mb-4" class:dashSettings class:ns={dashSettings}>
            {#each $AccountsInterface.objects.accounts as a, i}
                {#if (a.favorite || dashSettings || a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet') && (!balanceFilter || (balanceFilterMod == '<' && a.balanceFiat < balanceFilterAmount) || (balanceFilterMod == '>' && a.balanceFiat > balanceFilterAmount) || (balanceFilterMod == '=' && a.balanceFiat == balanceFilterAmount)) && (dashSettings || ((!hideEmpty || (hideEmpty && a.balanceFiat != 0)) && (!filtering || (filterChecking && a.typeAccount == 'primarywallet') || (filterRegularAccount && a.typeAccount == 'wallet') || (filterRewards && a.typeAccount == 'rewardswallet') || (filterBankAccounts && a.typeAccount == 'bankconnector') || (filterConnectors && a.typeAccount == 'apiconnector') || (filterDebitCards && a.typeAccount == 'debitcard')) && (!filteringAssets || (a.coins && a.coins.length == 1 ? filterredAssets.includes(a.coins[0].coinCode) : a.coins.some((ac) => ac.balanceCoin > 0 && filterredAssets.includes(ac.coinCode))))))}
                    <div class="account_wrp">
                        <div data-id={a.id} in:scale={{ duration: 150 + (i > 5 ? 250 : i * 50), start: 0.95 }} class="account_w shadow-ticket d-flex flex-column bg-white b-r type-{a.typeAccount} account-item p-r" class:type-nft={a.nftStore} class:shadow-fly={a.coins && a.coins.length > 1 && !dashSettings} class:z10={a.coins && a.coins.length > 1 && !dashSettings} class:isBB={a.isBB} class:minimal={dashSettings && accountSmallList} class:c-p={a.subAccounts && a.subAccounts.length > 0 && !dashSettings}>
                            <!-- on:click={()=> a.subAccounts && a.subAccounts.length > 0 && !dashSettings ? !a.showSubAccounts ? a.showSubAccounts = true : a.showSubAccounts = false : undefined} -->
                            <div class="account_i d-flex flex-row align-items-center w100 gap-2 w100 px-3 justify-content-between c-p" on:click={(el) => accountClick(el, a)}>
                                <!-- ACCOUNT LEFT SECTION | ASSET ICON AND NAMES -->
                                <div class="d-flex acc_tl flex-row align-items-center gap-2 {dashSettings ? (accountSmallList ? 'py-2' : 'py-3') : $AccountsInterface.objects.largeList ? 'py-3' : 'py-4'}">
                                    <div class="acc_i">
                                        <div class="acc_i_c br-100 d-flex align-items-center justify-content-center" style="width:35px; height:35px;">
                                            {#if a.nftStore || a.typeAccount == 'apiconnector' || a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard'}
                                                <div class="d-flex align-items-center justify-content-center">
                                                    <SvgIcon icon={a.typeAccount == 'apiconnector' ? 'plug' : a.typeAccount == 'bankconnector' ? 'bank' : a.typeAccount == 'debitcard' ? 'card' : 'nftstore'} fill="white" size={22} />
                                                </div>
                                            {:else if a.coins && a.coins.length > 0}
                                                <SvgIcon icon={`/crypto/${a.coins[0].coinCode.toLowerCase()}`} fill="white" size={35} />
                                            {/if}
                                        </div>
                                    </div>
                                    <div class="acc_n d-flex flex-{accountSmallList ? 'row w100' : 'column'}">
                                        {#if !accountSmallList}
                                            <span class="{!dashSettings ? 'fs80 mfs70' : 'fs70'} text-muted acc_typename lh-1">
                                                {#if a.coins && a.coins.length > 0 && !a.nftStore && a.typeAccount != 'apiconnector' && a.typeAccount != 'rewardswallet' && a.typeAccount != 'bankconnector' && a.typeAccount != 'debitcard'}
                                                    {a.coins[0].coinCode}
                                                {/if}
                                                {a.typeName}{!a.isTransferAllowed && a.typeAccount != 'debitcard' && a.typeAccount != 'bankconnector' ? ' | View Only' : ''}
                                                {#if a.isBB}
                                                    <span class="br-100 fs80 text-default t-6 lh-1 bbCoinBadge p-r bba-h-primary" style="top:-1px"><SvgIcon icon="bolt" className="bba-primary bbCoinBolt" />BB</span>
                                                {/if}
                                            </span>
                                        {/if}
                                        <span class="t-6 {!dashSettings ? 'fs100' : 'fs90'} mfs90 lh-sm acc_name">{a.displayName}</span>
                                        <span class="dn-i">{a.address}</span>
                                    </div>
                                </div>

                                <!-- ACCOUNT RIGHT SECTION | BALANCE AND OPTIONS -->
                                <div class="d-flex acc_tr flex-row {!dashSettings ? 'gap-2 gap-md-3' : 'gap-2'} align-self-stretch align-items-center">
                                    <!-- {#if a.nftStore && $AccountsInterface.objects.miners.machineDailyStats && !dashSettings && $device.desktop}
                                        <div class="me-2" in:fly="{{duration:250, y: 20}}">
                                            <ChartsMinimal categories={$AccountsInterface.objects.miners.machineDailyStats.categories} series={$AccountsInterface.objects.miners.machineDailyStats.activeMinerData} height={40} />
                                        </div>
                                    {/if} -->

                                    <div class="acc_balance d-flex flex-column align-items-end flex-wrap gap-1 ms-auto nowrap text-end">
                                        <span class="fs125 mfs100 t-6 p0 m0 lh-1" class:fs100={dashSettings} class:fs110={$AccountsInterface.objects.largeList && !dashSettings}>
                                            {#if a.balanceLastError}
                                                <SvgIcon icon="warning-red" size={14} data-tip="Balance Error. Click for more information and help." />
                                            {/if}
                                            {FormatString.Currency(a.balanceFiat)}
                                        </span>
                                        {#if a.coins && a.coins.length > 0 && a.coins[0].coinCode != 'USDC' && a.coins[0].coinCode != 'USDT'}
                                            <span class="lh-1">{a.coins[0].balanceCoin + ' ' + a.coins[0].coinCode}</span>
                                        {/if}
                                        {#if (a.typeAccount == 'bankconnector' || a.typeAccount == 'debitcard') && a.balanceLastCheckDt}
                                            <span class="lh-1 fs70">Updated on {FormatString.Date(a.balanceLastCheckDt)}</span>
                                        {/if}
                                    </div>

                                    <!-- ACCOUNT OPTIONS AND SETTINGS-->
                                    <div class="ms-auto nowrap d-flex align-self-stretch align-items-center">
                                        <div class="ms-auto nowrap" class:dn-i={!dashSettings} class:ps-2={accountSmallList}>
                                            <Link onClick={() => core.favoriteAccount(a)} icon={a.favorite ? 'pin-unset' : 'pin-set'} iconSize={a.favorite ? 'xxs' : 'xs'} kind="muted" className="text-muted {a.typeAccount == 'primarywallet' || a.typeAccount == 'rewardswallet' ? 'invisible' : ''}" tooltip="{a.favorite ? 'Remove from' : 'Add to'} favorites" />
                                            <SvgIcon icon="braille" className="text-muted" size="xxxxs" />
                                        </div>

                                        {#if !dashSettings && !a.nftStore}
                                            <Context
                                                className="ms-auto"
                                                items={[
                                                    // a.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(a)} : null,
                                                    // a.subAccounts && a.subAccounts.length > 0 ? {text: a.showSubAccounts ? "Hide Sub Accounts" : "Show Sub Accounts", value: "99", onClick: () => !a.showSubAccounts ? a.showSubAccounts = true : a.showSubAccounts = false} : null,
                                                    // a.subAccounts && a.subAccounts.length > 0 ? {} : null,
                                                    a.typeAccount == 'debitcard' ? { text: 'Fund Card', value: '1', onClick: () => window['prepareFundCard'](a.id) } : null,
                                                    a.typeAccount != 'apiconnector' ? { text: 'Account Activity', value: '0', onClick: () => accountActivity(a) } : null,
                                                    a.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => location.replace('/Pay/Bill') } : null,
                                                    a.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => core.details(a) } : null,
                                                    a.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(a.id) } : null,
                                                    // a.type == 3 ? {text: "Withdraw", value: "3", onClick: () => withdrawAccount(a.id)} : null,
                                                    {},
                                                    a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainInternalURL && a.isBB
                                                        ? {
                                                              text: 'Internal Blockchain',
                                                              value: '5',
                                                              onClick: () => window.open(a.blockchainInternalURL, '_blank'),
                                                          }
                                                        : null,
                                                    a.typeAccount != 'bankconnector' && a.typeAccount != 'apiconnector' && a.blockchainExternalURL
                                                        ? {
                                                              text: a.isBB ? 'External Blockchain' : 'View Blockchain',
                                                              value: '6',
                                                              onClick: () => window.open(a.blockchainExternalURL, '_blank'),
                                                          }
                                                        : null,
                                                    { text: 'Edit Account', value: a.id, onClick: () => editAccount(a) },
                                                ]} />
                                        {/if}
                                        {#if a.nftStore && !dashSettings}
                                            <Button kind="default" className="nftStatsBtn gsContextMenu" icon="invest" iconSize={45} onClick={() => core.details(a)} />
                                        {/if}
                                    </div>
                                </div>
                            </div>

                            {#if a.typeAccount == 'rewardswallet'}
                                <hr class="m0 p0" />
                                <div class="d-flex {$AccountsInterface.objects.largeList ? 'px20 py-2' : 'p20'} flex-wrap acc_psec">
                                    {#if a.typeAccount == 'rewardswallet'}
                                        <div class="d-flex flex-{$device.mobile ? 'column' : 'row'} justify-content-around w100 align-items-start">
                                            <div class="d-flex flex-row justify-content-start {$device.mobile ? 'w100' : 'flex-2'}">
                                                <div class="d-flex flex-row {$device.mobile ? 'gap-x-1 w100 justify-content-between mt-2' : 'gap-x-5 justify-content-start'}">
                                                    <div class="d-flex flex-column justify-content-start">
                                                        <span class="{$AccountsInterface.objects.largeList ? 'fs110' : 'fs120'} mfs100">{a.investAPR}%</span>
                                                        <span class="text-muted fs70 w100">Reward</span>
                                                    </div>
                                                    <div class="d-flex flex-column justify-content-start">
                                                        <span class="{$AccountsInterface.objects.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(a.coins[0].investedEarnedFiat)}</span>
                                                        <span class="text-muted fs70 w100">Life-time Earnings</span>
                                                    </div>
                                                    <div class="d-flex flex-column justify-content-start">
                                                        <span class="{$AccountsInterface.objects.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(a.coins[0].investedUnpaidFiat)}</span>
                                                        <span class="text-muted fs70 w100">
                                                            Unpaid Earnings
                                                            {#if a.coins[0].investedUnpaidFiat > 0}
                                                                <span class="db cb">Next Payout: {FormatString.Date(a.investedPaydate)}</span>
                                                            {/if}
                                                        </span>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    {/if}
                                </div>
                            {/if}
                        </div>

                        <!-- SUB ACCOUNTS MULTI WALLETS -->
                        {#if a.subAccounts && a.subAccounts.length > 0 && !dashSettings}
                            <div class="mw_wrp d-flex flex-column gap-2 algn-self-center justify-content-between AlignCenter text-start align-items-center p-r" class:active={a.showSubAccounts}>
                                {#if a.showSubAccounts}
                                    <div class="d-flex w100 flex-column gap-2">
                                        {#each a.subAccounts as sub, i}
                                            <div class="mw_i d-flex bg-white ss br-100 p-1 ps-2 w100 align-items-center justify-content-between c-p" transition:fly={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} on:click={(el) => accountClick(el, sub)}>
                                                <div class="d-flex flex-row align-items-center gap-2">
                                                    <span on:click={() => core.details(sub)}>
                                                        <SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
                                                    </span>
                                                    <div class="d-flex flex-column align-items-start">
                                                        <span class="fs110 lh-1 t-6">{sub.coins[0].coinCode}</span>
                                                    </div>
                                                </div>

                                                <div class="d-flex flex-row align-items-center gap-2 gap-md-3">
                                                    <div class="d-flex flex-column align-items-end justify-content-center">
                                                        <span class="fs100 t-6 lh-1" style="margin-bottom: 2px;">{FormatString.Currency(sub.coins[0].balanceFiat)}</span>
                                                        <span class="fs90 lh-1 mfs80">{sub.coins[0].balanceCoin} {sub.coins[0].coinCode}</span>
                                                    </div>
                                                    <Context
                                                        className="text-start"
                                                        kind="white"
                                                        items={[
                                                            // sub.typeAccount != "apiconnector" ? {text: "Account Overview", value: "0", onClick: () => core.details(sub)} : null,
                                                            sub.typeAccount != 'apiconnector' ? { text: 'Account Activity', value: '0', onClick: () => accountActivity(sub) } : null,
                                                            sub.isDefault ? { text: 'Pay Bills', value: '1', onClick: () => location.replace('/Pay/Bill') } : null,
                                                            sub.isDepositAllowed ? { text: 'Deposit Funds', value: '2', onClick: () => core.details(sub) } : null,
                                                            sub.isTransferAllowed ? { text: 'Transfer Funds', value: '4', onClick: () => transferFromAccount(sub.id) } : null,
                                                            {},
                                                            sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainInternalURL && sub.isBB
                                                                ? {
                                                                      text: 'Internal Blockchain',
                                                                      value: '5',
                                                                      onClick: () => window.open(sub.blockchainInternalURL, '_blank'),
                                                                  }
                                                                : null,
                                                            sub.typeAccount != 'bankconnector' && sub.typeAccount != 'apiconnector' && sub.blockchainExternalURL
                                                                ? {
                                                                      text: sub.isBB ? 'External Blockchain' : 'View Blockchain',
                                                                      value: '6',
                                                                      onClick: () => window.open(sub.blockchainExternalURL, '_blank'),
                                                                  }
                                                                : null,
                                                            { text: 'Edit Account', value: sub.id, onClick: () => editAccount(sub) },
                                                        ]} />
                                                </div>
                                            </div>
                                        {/each}
                                    </div>
                                {/if}

                                <span class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex justify-content-center align-content-center gap-2" on:click={() => (!a.showSubAccounts ? (a.showSubAccounts = true) : (a.showSubAccounts = false))}>
                                    <span>{!a.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
                                    <!-- <SvgIcon icon="arrow-down" size={12} className={a.showSubAccounts ? "r180" : ""} /> -->
                                </span>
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

{#if $AccountsInterface.objects.details}
    <AccountDetails open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={core.detailsClose} />
{/if}

<style>
    /* .account_w:not(.isBB) .acc_i_c, .account_w.type-nft .acc_i_c {width: 45px; height:45px; text-align: center;} */
    /* .account_w:not(.isBB) .acc_i_c { background-color:#51b938;} */
    /* :global(.type-checking:not(.isBB) .acc_i_c svg) {max-width:19px;}
    .type-checking:not(.isBB) .acc_i_c {background-color:#4471dc;}
    .type-rewardswallet:not(.isBB) .acc_i_c {background-color:#aa62ed;}
    */

    /* accounts colors */
    .type-nft .acc_i_c,
    .type-apiconnector .acc_i_c {
        background-color: #ffda44;
    }
    .type-bankconnector .acc_i_c {
        background-color: #0d64d6;
    }
    .type-debitcard .acc_i_c {
        background-color: #031327;
    }
    :global(.type-nft .acc_i_c svg),
    :global(.type-apiconnector .acc_i_c svg),
    :global(.type-bankconnector svg),
    :global(.type-debitcard .acc_i_c svg) {
        max-height: 15px !important;
    }

    /* .acc_name { color:#4471dc; }
    .type-rewardswallet .acc_name { color:#aa62ed; } */
    .type-primarywallet .acc_i_c {
        border: 3px solid #4471dc;
        padding: 2px;
    }
    .type-rewardswallet .acc_i_c {
        border: 3px solid #aa62ed;
        padding: 2px;
    }

    .dashSettings .acc_i_c {
        zoom: 0.7;
    }

    /* :global(.account_w.isBB:not(.type-nft) .acc_i_c svg)  {width:45px; height:45px;} */
    :global(.bbCoinBadge) {
        padding: 2px 4px !important;
    }
    :global(.bbCoinBolt) {
        width: 10px !important;
        height: 10px !important;
    }

    .dashScope {
        background: var(--bg-white);
        border-radius: 5px;
        padding: 5px;
        width: 32px;
        height: 32px;
        position: relative;
        margin: -4px 0 0 15px;
    }
    :global(.dashScope .gs_cm_item) {
        position: relative;
        padding-left: 42px;
    }
    :global(.dashScope .gs_cm_item:before) {
        content: '';
        display: block;
        width: 16px;
        height: 16px;
        position: absolute;
        top: calc(50% - 8px);
        left: 15px;
        background: url('/ui/public/content/icons/checkbox-empty.svg') center center no-repeat;
        background-size: 16px;
        opacity: 0.4;
    }
    :global(.dashScope .gs_cm_item.active:before) {
        background: url('/ui/public/content/icons/checkbox-full.svg') center center no-repeat;
        opacity: 0.8;
    }

    :global(.dash_setBtn) {
        width: 40px;
        min-width: 40px !important;
    }

    .accounts_w {
        transition: gap 0.2s ease;
    }
    .account_i {
        transition: padding 0.3s ease;
    }
    .dashSettings .account_w > hr,
    .dashSettings .acc_psec {
        display: none !important;
    }
    .dashSettings .account_i {
        border-bottom: 1px solid var(--border-color);
        border-bottom-left-radius: 0 !important;
        border-bottom-right-radius: 0 !important;
    }

    .minimal .account_i {
        padding: 5px 8px !important;
    }
    .minimal .account_i .acc_i {
        zoom: 0.6;
    }
    .minimal .acc_balance {
        zoom: 0.9;
    }

    .d_fltr_tbb {
        min-height: 22px;
        padding: 2px 5px;
    }

    /* multi wallets */
    .mw_wrp {
        width: 98%;
        background: var(--bg-default);
        border-bottom-left-radius: var(--border-radius);
        border-bottom-right-radius: var(--border-radius);
        padding: 1px 15px 1px;
        transition: all 0.3s ease;
    }
    .mw_wrp.active {
        padding: 20px 15px 10px;
    }

    .mw_wrp .mw_exp {
        position: relative;
        padding-top: 5px;
        padding-bottom: 5px;
    }
    .mw_wrp.active .mw_exp {
        position: relative;
    }
    .mw_wrp.active .mw_exp:after {
        content: '';
        display: block;
        width: 80px;
        height: 3px;
        border-radius: 10px;
        background: #d2d6e3;
        position: absolute;
        bottom: -2px;
        left: calc(50% - 40px);
    }

    :global(.nftStatsBtn svg) {
        height: 18px !important;
    }

    /* DESKTOP AND TABLET */
    @media (min-width: 768px) {
        .mw_wrp:not(.active) {
            transition: all 0.2s ease;
        }
        .mw_wrp:not(.active):hover {
            padding-top: 9px;
        }
        .mw_exp:hover {
            color: var(--bba-primary);
        }
    }
    /* DESKTOP */
    @media (min-width: 992px) {
        .dash_hdr_w {
            min-height: 50px;
        }
        .acc_name {
            margin-top: 2px;
        }

        .account_i:hover,
        .mw_i:hover {
            background: #f9f9fb !important;
        }
        /* :global(.account_w:hover .bbChartsMin:before) {    background: linear-gradient(0deg, #F9F9FB 10%, rgba(255,255,255,0)) !important;} */
    }

    /* MOBILE ONLY */
    @media (max-width: 767px) {
        .mw_wrp.active {
            padding: 20px 10px 10px;
        }
    }
</style>
