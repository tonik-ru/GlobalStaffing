<script context="module">
	import { writable } from 'svelte/store';
	export const headerH = writable(undefined);
</script>

<script lang="ts">
	import { Tabs, Dropdown, ModalHandler, Input } from '../../services/elements';
	import { onMount } from 'svelte';
	import { getAccounts } from '../../components/Dashboard/services';
	import { Transactions, TransactionsInterface } from '../../components/Transactions/services';
	import { device } from '../../services/utilities/general';
	import { accountsIncludingSub, accountInformation } from '../../services/utilities/stores';
	import _ from '../../services/utilities/languages';
	import { goto, url } from '@roxi/routify';
	import PageTitle from '../../components/PageTitle.svelte';
	import WalletsDropDown from '../../components/Transactions/elements/WalletsDropDown.svelte';

	const core = new Transactions();

	let isMounted = false;
	let activePath;
	$headerH = 117;
	let header;
	let tabs;
	onMount(async () => {
		header = document.getElementById('bbHeader');
		tabs = document.querySelector('.pageTitleBar');
		setTimeout(async () => {
			await handleResize();
		}, 100);
		await getAccounts({ cache: true });
		await core.getProfiles();
		await core.initData();
		isMounted = true;
	});

	const handleResize = async () => {
		if (header && tabs) {
			$headerH = header.clientHeight + tabs.clientHeight;
		}
	};

	const handleTabNav = () => {
		$goto(activePath);
	};
</script>

<PageTitle title="Destinations">
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileKind="nav"
			className="mb-3 mb-md-0"
			tabs={[
				{ name: 'Vendors', path: './vendors', title: 'Vendors' },
				{ name: 'Banks', path: './banks', title: 'Banks' },
				{ name: 'Wires', path: './wires', title: 'Wires' },
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
</PageTitle>

<div class="container">
	<slot />
</div>
