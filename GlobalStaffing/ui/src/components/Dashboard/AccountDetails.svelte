<script lang="ts">
    import PageEmpty from '../modals/PageEmpty.svelte';
    import { SvgIcon, Label, Button, WalletAddress, Device, Image, DataGrid, Dropdown, ToggleButton, Charts, Link } from '../../services/elements';
    import { device, src } from '../../services/utilities/general';
    import { FormatString } from '../../services/utilities/format';
    import { createEventDispatcher, onMount } from 'svelte';
    import QR from '../Invoices/QR.svelte';
    import { Transactions, accountActivity, MachinesData } from './services';
    import NFTType from './NFTType.svelte';
    import ActivityLoader from '../loaders/ActivityLoader.svelte';
    import PendingTransaction from './PendingTransaction.svelte';
    import RecentTransaction from './RecentTransaction.svelte';
    import { fly } from 'svelte/transition';

    export let open = false;
    export let data = undefined;

    const core = new Transactions();
    const dispatch = createEventDispatcher();

    let coins = [];
    let networks = [];
    let nfts = data && data.nfts && data.nfts.length > 0 ? data.nfts : [];
    if (data && data.coins) {
        for (let dc of data.coins) {
            coins.push(dc.coinCode);
            networks.push(dc.network);
        }
    }

    let walletAddress = data.address;
    let activityDays = 3;
    let showingMore = false;
    //let activeMachines:any = "--";

    onMount(async () => {
        if (nfts.length > 0) {
            await core.loadMachineStats(data);
        }
    });

    // let machineStats;
    // let machineStatsProcessing = false;
    // onMount(async ()=> {
    //     if (nfts.length > 0) {
    //         machineStatsProcessing = true;
    //         machineStats = await core.machineStats(data.appID);
    //         if (machineStats) {
    //             activeMachines = machineStats.LatestActiveMiners;
    //             console.log(machineStats);
    //         }
    //         machineStatsProcessing = false;
    //     }
    // })

    console.log(data);

    let promise = Promise.resolve(undefined);
    const activity = async (walletAddress, days) => {
        //let a = await core.accountDetailsGetTransactions(walletAddress, days);
        promise = core.accountDetailsGetTransactions(walletAddress, days);
        showingMore = false;
    };

    activity(walletAddress, activityDays);

    // const showDetails = node => {
    //     // prevent toggle of row on some contents click cases
    //     if ( node.target && node.target.nodeName == "BUTTON" || node.target.closest("button") || node.target.classList.contains("gsContextMenu") || node.target.closest(".gsContextMenu")) return;

    //     let row = node.currentTarget;
    //     if (!row) return;

    //     if (row.classList.contains("active")) {
    //         row.classList.remove("active")
    //     } else {
    //         row.classList.add("active");
    //     }

    // }

    const expandAsset = (i) => {
        let nft = nfts[i];
        if (!nft) return;
        if (nft.expand) {
            nft.expand = false;
        } else {
            nft.expand = true;
        }
        nfts = nfts;
        // if ( node.target && node.target.nodeName == "BUTTON" || node.target.closest("button") || node.target.classList.contains("gsContextMenu") || node.target.closest(".gsContextMenu")) return;

        // if (node.target.classList.contains("grid-column") || node.target.closest(".grid-column")) {

        // }
    };
</script>

{#if open && data}
    <svelte:component
        this={PageEmpty}
        {open}
        {data}
        width="850"
        kind="crystal"
        centerAlign={data.nfts && data.nfts.length > 0 ? false : true}
        hideContent={data.nfts && data.nfts.length > 0 ? true : undefined}
        {...$$restProps}
        on:close={() => dispatch('close')}>
        <div slot="subtitle" class="">
            <div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
                <div class="d-flex i-vc justify-content-between gap-1 w100">
                    <div class="d-flex i-vc justify-content-center justify-content-md-start gap-4 flex-column flex-md-row w100 p-4 p-md-0">
                        {#if data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector' && !data.nftStore}
                            <div class="d-flex flex-column align-items-center {$device.desktop ? 'bg-white p-3 b-r ss maxW_2' : 'mz8'}">
                                <QR value={data.address} size={$device.mobile ? '80' : '150'} title={data.name} text="Deposit {coins.join(', ')} only!" />
                                <span class="fs80 text-center w90"
                                    >Deposit <span class="t-6">
                                        {coins.join(', ')}
                                    </span> only!</span>
                            </div>
                        {/if}
                        <div class="mw100 {$device.mobile ? 'd-flex flex-column align-items-center gap-1' : 'gap-1'}">
                            <Device type="desktop">
                                <Label text="Wallet Information" />
                            </Device>
                            <h5 class="mb-1">{data.displayName}</h5>

                            {#if !data.nftStore}
                                {#if data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector'}
                                    <WalletAddress address={data.address} className="mb-2" />
                                {/if}
                                <span class="d-flex gap-2 align-items-center">
                                    {#if data.typeAccount == 'apiconnector'}
                                        <span class="fs90 text-muted">{coins.join(', ')}</span>
                                    {:else if data.coins.length > 1}
                                        <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted">Asset: </span>{coins.join(', ')}</span>
                                    {:else}
                                        <span class="d-flex gap-2 align-items-center"
                                            ><span class="fs90 text-muted">Asset: </span><SvgIcon coinCode={data.coins[0].coinCode} size={18} /></span>
                                    {/if}
                                </span>
                                <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Network:</span> {networks.join(', ')}</span>
                                <span class="d-flex gap-2 align-items-center"
                                    ><span class="fs90 text-muted jc-c">Fiat Balance:</span>
                                    <span class="t-6">{FormatString.Currency(data.balanceFiat)}</span></span>
                                {#if data.coins.length > 1}
                                    <!-- <span class="d-flex gap-2 align-items-center"><span class="fs90 text-muted jc-c">Coin Balance:</span>  <span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCode}</span></span> -->
                                {:else}
                                    <span class="d-flex gap-2 align-items-center"
                                        ><span class="fs90 text-muted jc-c">Coin Balance:</span>
                                        <span class="t-6">{data.coins[0].balanceCoin} {data.coins[0].coinCode}</span></span>
                                {/if}
                            {/if}
                        </div>
                    </div>
                </div>
                <div class="d-flex justify-content-center flex-column gap-2 px-4 p-md-0 px-md-0">
                    {#if !data.nftStore}
                        {#if data.typeAccount != 'apiconnector'}
                            <Button
                                text="Account Activity"
                                size="md"
                                className="btn-md-sm"
                                icon="graph"
                                kind="default round btn-w1"
                                onClick={() => accountActivity(data)} />
                        {/if}
                        {#if data.typeAccount != 'debitcard' && data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector'}
                            {#if data.isBB}
                                <Button
                                    text="Internal Blockchain"
                                    size="md"
                                    className="btn-md-sm"
                                    icon="cube"
                                    kind="default round btn-w1"
                                    onClick={() => window.open(data.blockchainInternalURL, '_blank')} />
                            {/if}
                            {#if data.blockchainExternalURL}
                                <Button
                                    text="{data.isBB ? 'External ' : 'View '}Blockchain"
                                    size="md"
                                    className="btn-md-sm"
                                    kind="default round btn-w1"
                                    icon="cube"
                                    onClick={() => window.open(data.blockchainExternalURL, '_blank')} />
                            {/if}
                        {/if}
                        {#if data.typeAccount == 'debitcard'}
                            <Button
                                text="Fund Card"
                                size="md"
                                className="btn-md-sm"
                                icon="graph"
                                kind="default round btn-w1"
                                onClick={() => window['prepareFundCard'](data.id)} />
                        {/if}
                    {/if}
                </div>
            </div>

            <!-- NFT COLLECTION -->
            {#if data && data.nfts && data.nfts.length > 0}
                <div class="nftCollection mt-4 {$device.mobile ? '' : 'p-4'} p-md-0 mb-4">
                    <h6 class="mb-3 mpx-3">Mining Machines</h6>

                    <DataGrid kind="minimal" flex={true} className="mb-0" componentClass="tlf gap-2">
                        <Device type="desktop,tablet">
                            <div class="grid-header">
                                <div class="grid-column w15 nowrap">Type</div>
                                <div class="grid-column flex-2">Name</div>
                                <div class="grid-column text-center align-items-center justify-content-center">Ownership</div>
                                <div class="grid-column text-center align-items-center justify-content-center">QTY</div>
                                <div class="grid-column text-center align-items-center justify-content-center">Active Miners</div>
                                <div class="grid-column text-center" />
                            </div>
                        </Device>
                        {#each data.nfts as nft, i}
                            <div class="grid-row flex-wrap mp0 nft_machine_row mmb-4">
                                {#if !$device.mobile}
                                    <div class="grid-column align-items-center"><NFTType type={nft.nftType} /></div>
                                {/if}
                                <div class="grid-column flex-2 align-items-center justify-content-center fs90 mps-3 mpt-3 mor1 mfs110 mt-6">{nft.name}</div>
                                {#if $device.mobile}
                                    <div class="flex-break" />
                                {/if}
                                <div class="grid-column align-items-center justify-content-center mps-3 mfs80 mpe-1">
                                    {#if $device.mobile}
                                        <span class="text-muted">Ownership: </span>
                                    {/if}
                                    {nft.ownershipPercent}%
                                </div>
                                <div class="grid-column align-items-center justify-content-center mfs80 mpe-1">
                                    {#if $device.mobile}
                                        <span class="text-muted">QTY: </span>
                                    {/if}
                                    {nft.assets.length}
                                </div>
                                <div class="grid-column align-items-center justify-content-center mfs80">
                                    {#if $device.mobile}
                                        <span class="text-muted">Active Miners: </span>
                                    {/if}
                                    {$MachinesData.length > 0 ? $MachinesData[i].LatestActiveMiners : '--'}
                                </div>
                                {#if $device.mobile}
                                    <div class="flex-break" />
                                {/if}
                                <div class="grid-column align-items-center nft_contract_btn mps-3 mpt-3 p-r z3">
                                    <Button
                                        icon="pdf"
                                        iconSize={20}
                                        size="xs"
                                        kind="default"
                                        className="round nft_c_btn"
                                        text="Contract"
                                        onClick={() => window.open(nft.legalAgreementPDF, '_blank')} />
                                </div>

                                <div class="flex-break" />

                                <div
                                    class="nft_asset_w {$device.mobile
                                        ? 'mmt--3'
                                        : 'bg-default b-r-b-r b-r-b-l bt-lightgrey p-3'}  d-flex flex-column w100 gap-2">
                                    {#if $MachinesData[i] == undefined}
                                        <div class="bg-white ss b-r p-3 w100 mb-2">
                                            <div class="row g-3">
                                                <div class="col col-6 col-md-6">
                                                    <ActivityLoader height="170" />
                                                </div>
                                                <div class="col col-6 col-md-6">
                                                    <ActivityLoader height="170" />
                                                </div>
                                            </div>
                                        </div>
                                    {/if}
                                    {#if $MachinesData.length > 0}
                                        <div class="ss b-r p-3 w100 mb-2 {$device.mobile ? '' : 'bg-white'}">
                                            <ToggleButton
                                                size="sm"
                                                pill
                                                className="AlignRight p-r mmt--4 mmb-4"
                                                items={[
                                                    { text: 'Hourly', value: 1 },
                                                    { text: 'Daily', value: 2 },
                                                ]}
                                                bind:selectedValue={$MachinesData[i].type}
                                                on:select={() => core.machineResolution(nft.id, $MachinesData[i].type, i)} />
                                            {#key $MachinesData[i]}
                                                <div class="row {$device.mobile ? 'g-1' : 'g-3'}" style={$device.mobile ? 'zoom:0.65' : ''}>
                                                    <div class="col col-6 col-md-6">
                                                        <Label text="Active Machines" />
                                                        <Charts
                                                            categories={$MachinesData[i].categories}
                                                            series={$MachinesData[i].activeMinerData}
                                                            height={210}
                                                            title="Active Machines" />
                                                    </div>
                                                    <div class="col col-6 col-md-6">
                                                        <Label text="Hash Rate" />
                                                        <Charts
                                                            categories={$MachinesData[i].categories}
                                                            series={$MachinesData[i].hashrateData}
                                                            height={210}
                                                            title="Hash Rate" />
                                                    </div>
                                                </div>
                                            {/key}
                                        </div>
                                    {/if}

                                    {#if nfts && nfts[i] && nfts[i].expand}
                                        <div in:fly={{ y: -50, duration: 200 }} class="d-flex flex-column w100 gap-2">
                                            {#each nft.assets as asset}
                                                <div class="nft_asset bg-white ss b-r p-3">
                                                    <div class="row">
                                                        <div class="col-4">
                                                            <div class="d-flex flex-row gap-3 align-items-center">
                                                                <Image src="{src}/content/icons/app/miner.png" />
                                                                <div class="d-flex flex-column gap-1">
                                                                    <span class="t-6 fs100 lh-1">{asset.name}</span>
                                                                    {#if asset.description}
                                                                        <span class="fs90">{asset.description}</span>
                                                                    {/if}
                                                                    <span class="fs90 lh-1 nowrap">{asset.power} kW</span>
                                                                </div>
                                                            </div>
                                                        </div>

                                                        <div class="col-8 d-flex align-items-center">
                                                            <div class="d-flex flex-row gap-3 align-items-center justify-content-between w100">
                                                                <div class="d-flex flex-row gap-5">
                                                                    <div class="d-flex flex-column">
                                                                        <!-- <Label text="Serial Number" className="mb-0 fs80" /> -->
                                                                        <span class="fs90 lh-1 db w100 nowrap">
                                                                            <span class="text-muted-light ns t-6">S/N: </span>{asset.serialNumber}
                                                                        </span>
                                                                        {#if asset.minerName}
                                                                            <span class="fs90 lh-1 db w100 nowrap" style="margin-top:4px;">
                                                                                <span class="text-muted-light ns t-6">M/N: </span>{asset.minerName}
                                                                            </span>
                                                                        {/if}
                                                                    </div>
                                                                </div>

                                                                {#if $MachinesData[i].inactiveMiners.filter((im) => im == asset.minerName).length > 0}
                                                                    <div
                                                                        class="d-flex flex-column justify-content-center align-items-center"
                                                                        style="min-width:42px">
                                                                        <SvgIcon icon="warning-red" data-tip="Machine is down" />
                                                                        <Link text="Support" className="fs70" />
                                                                    </div>
                                                                {:else}
                                                                    <div
                                                                        class="d-flex flex-column justify-content-center align-items-center"
                                                                        style="min-width:42px">
                                                                        <SvgIcon icon="check-circle-green" data-tip="Machine is running" />
                                                                    </div>
                                                                {/if}
                                                            </div>
                                                        </div>
                                                    </div>
                                                </div>
                                            {/each}
                                        </div>
                                    {/if}

                                    <div class="mpx-3 mmb-3 w100">
                                        <Button
                                            kind="default"
                                            size="sm"
                                            className="w100"
                                            iconAlign="right"
                                            icon={nfts[i].expand ? 'arrow-up' : 'arrow-down'}
                                            text={nfts[i].expand ? 'Hide Mining Machines' : 'Show Mining Machines'}
                                            onClick={() => expandAsset(i)} />
                                    </div>
                                </div>
                            </div>
                        {/each}
                    </DataGrid>
                </div>
            {/if}
        </div>

        {#if !data.nftStore}
            {#await promise}
                <ActivityLoader height="160" />
            {:then activities}
                <div class="recent">
                    <div class="row gx-md-5 gy-5 gx-0">
                        <div class="col col-12 p-r">
                            <Dropdown
                                size="xs"
                                className="wfc p-a"
                                style="top:0; {$device.mobile ? 'right:15px' : 'right:25px'} ;"
                                items={[
                                    { text: 'Today', value: 1 },
                                    { text: '3 days', value: 3 },
                                    { text: '10 days', value: 10 },
                                    { text: '30 days', value: 30 },
                                    { text: '60 days', value: 60 },
                                ]}
                                bind:selectedValue={activityDays}
                                on:select={() => activity(walletAddress, activityDays)} />

                            {#if activities.recent.length > 0 || activities.pending.length > 0}
                                <h6 class="mb-4">Recent Activities</h6>
                                <div class="d-flex flex-column gap-2">
                                    {#if activities.pending.length > 0}
                                        <Label text="Pending Transactions" />
                                    {/if}

                                    {#each activities.pending as activity}
                                        <PendingTransaction data={activity} {core} expand />
                                    {/each}

                                    {#if activities.recent.length > 0}
                                        <Label text="Recent Activity" className="mt-3" />
                                    {/if}

                                    {#each activities.recent as activity, i}
                                        <RecentTransaction data={activity} {core} expand className={i > 10 && !showingMore ? 'dn-i' : ''} />
                                    {/each}

                                    {#if activities.recent.length > 10 && !showingMore}
                                        <Button text="Show More" size="md" kind="default round btn-w1 mt-2 dAlignCenter" onClick={() => (showingMore = true)} />
                                    {:else}
                                        <Button
                                            text="View All Transactions"
                                            size="md"
                                            icon="graph"
                                            kind="default round btn-w1 mt-2 dAlignCenter"
                                            onClick={() => location.replace(`Transactions?w=${data.address}`)} />
                                    {/if}
                                </div>
                            {:else}
                                <h6 class="mb-4">Recent Activity</h6>
                                <div class="b-r bg-default text-center p-3">
                                    <span class="db text-center t-i mb-2">No Recent Activity</span>
                                    <Button
                                        text="View All Transactions"
                                        size="md"
                                        className="btn-md-sm"
                                        icon="graph"
                                        kind="white round btn-w1"
                                        onClick={() => location.replace(`Transactions?w=${data.address}`)} />
                                </div>
                            {/if}
                        </div>
                        <!-- <div class="col col-12 col-md-4">
                        <h6 class="mb-4">Recent Payments</h6>
                        <p class="text-muted">Feature Coming Soon.</p>
                        <Button text="New Payment" size="md" icon="transaction" kind="primary round btn-w1 w100" onClick={()=>location.replace("/Pay/Bill")} />
                    </div> -->
                    </div>
                </div>
            {:catch error}
                <p style="color: red">{error.message}</p>
            {/await}
        {/if}
    </svelte:component>
{/if}

<style>
    :global(.nft_c_btn svg) {
        width: 14px !important;
    }

    :global(.nft_asset img) {
        height: 40px;
    }

    /* MOBILE ONLY */
    /* @media (max-width: 767px) {
        .nft_contract_btn {position:absolute; top:0; right:0;}
    } */
</style>
