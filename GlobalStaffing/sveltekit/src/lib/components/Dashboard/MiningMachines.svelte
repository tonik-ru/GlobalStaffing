<script lang="ts">
	import { onMount } from 'svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Button from '$elements/Button.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { FormatString } from '$lib/services/utilities/format';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { Accounts } from '../Dashboard/services';
	import { device } from '$lib/services/utilities/general';

	let isMounted = false;
	let NFTStorage: iAccountView3;
	let machinesArray: iAccountNFTAsset[] = [];
	let activeMachines = 0;
	let machinesStatus = 1;
	let pendingBalance = 0;
	let pendingBalanceFiat = 0;
	let nftCoinCode = '';

	let _Accounts: Accounts;

	onMount(async () => {
		if ($accountsIncludingSub && $accountsIncludingSub.length) {
			let nftAccIndex = $accountsIncludingSub.findIndex((i: iAccountView3) => i.nftStore);
			if (nftAccIndex > -1) {
				NFTStorage = $accountsIncludingSub[nftAccIndex];
				if (NFTStorage) {
					for (let nft of NFTStorage.nfts) {
						machinesArray.push(...nft.assets);
						pendingBalance += nft.pendingBalance;
						pendingBalanceFiat += nft.pendingBalanceFiat;
						nftCoinCode = nft.coinCode; // same for now so it can overwrite, later array
					}

					for (let machine of machinesArray) {
						if (machine.activeStatus == 1) {
							activeMachines += 1;
						} else {
							if (machine.activeStatus > machinesStatus) {
								machinesStatus = machine.activeStatus;
							}
						}
					}
				}
			}
		}

		isMounted = true;
	});

	const handleDetails = async () => {
		if (!_Accounts) {
			_Accounts = new Accounts();
		}
		_Accounts.details(NFTStorage);
	};
</script>

{#if isMounted}
	<div class="d_mm_overview mb-4_5 flex flex-col">
		<span class="db t-6 dt w-full! lh-1 mb-2">Mining Machines</span>
		{#if pendingBalanceFiat}
			<span class="db text-muted t-6 lh-1 fs90 mb-3">Pending Payout: {FormatString.Currency(pendingBalanceFiat)} ({FormatString.Currency(pendingBalance, { currency: nftCoinCode })})</span>
		{/if}
		{#if NFTStorage}
			<div class="shadow-ticket msn br-100 c-p h-default flex flex-row items-center gap-1 bg-white p-1" on:click={handleDetails}>
				<span
					class="br-100 ac-c ms-1 flex justify-center p-1"
					class:bg-success={machinesStatus == 1}
					class:bg-warning={machinesStatus == 3 || machinesStatus == 2}
					class:bg-danger={machinesStatus == 4}
					style="width:24px; height:24px;"
				>
					<SvgIcon className="text-white" icon={machinesStatus == 1 ? 'check-white' : 'warning-black'} size={14} />
				</span>
				<span class="t-6 ms-1">
					<span class="db lh-sm mfs90">
						{#if machinesStatus == 1}
							Machine{machinesArray.length > 1 ? 's' : ''} running
						{:else if machinesStatus == 2}
							Machine{machinesArray.length > 1 ? 's' : ''} running partially
						{:else if machinesStatus == 3}
							Machine{machinesArray.length > 1 ? 's' : ''} running - interruption detected
						{:else if machinesStatus == 4}
							{machinesArray.length > 1 ? 'One or more machines' : 'Machine'} not running
						{/if}
					</span>
					<span class="db lh-1 fs80 text-muted">Active Machines: {activeMachines}</span>
				</span>
				<Button text={$device.desktop ? 'Details' : ''} kind="default" className="round ms-auto {!$device.desktop ? 'btn-circle' : ''}" size="sm" icon={!$device.desktop ? 'arrow-right' : ''} />
			</div>
		{:else}
			No Mining Machines Found
		{/if}
	</div>
{:else}
	<ActivityLoader height="160" />
{/if}

<style>
</style>
