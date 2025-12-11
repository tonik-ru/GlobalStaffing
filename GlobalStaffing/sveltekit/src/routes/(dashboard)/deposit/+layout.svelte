<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs, Dropdown, ModalHandler, Input } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { getAccounts } from '$lib/components/Dashboard/services';
	import { Transactions, TransactionsInterface } from '$lib/components/Transactions/services';
	import { device } from '$lib/services/utilities/general';
	import { accountInformation, accountsIncludingSub } from '$lib/services/utilities/stores';
	import _ from '$lib/services/utilities/languages';
	import PageTitle from '$lib/components/PageTitle.svelte';
	import WalletsDropDown from '$lib/components/Transactions/elements/WalletsDropDown.svelte';
	import { goto } from '$app/navigation';

	let isMounted = false;
	let activePath;
	onMount(async () => {
		isMounted = true;
	});

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<!-- <PageTitle title={_.GetLabel('Transactions')}>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileKind="nav"
			className="mb-3 md:mb-0"
			tabs={[
				{ name: 'Wallet', route: '/deposit', routeName: 'deposit', title: _.GetLabel('WalletDeposit') },
				{ name: 'Coinbase', route: '/deposit/coinbase', routeName: 'coinbase', title: _.GetLabel('CoinbaseDeposit') }
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
</PageTitle> -->

<div class="container">
	<slot />
</div>
