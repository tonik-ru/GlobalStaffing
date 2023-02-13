<script lang="ts">
	import { Tabs } from '../../services/elements';
	import { onMount } from 'svelte';
	import _ from '../../services/utilities/languages';
	import { goto } from '@roxi/routify';
	import PageTitle from '../../components/PageTitle.svelte';

	let isMounted = false;
	let activePath: string;
	onMount(async () => {
		isMounted = true;
	});

	const handleTabNav = () => {
		$goto(activePath);
	};
</script>

<PageTitle title={_.GetLabel('OnetimeDeposit')}>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileKind="nav"
			className="mb-3 mb-md-0"
			tabs={[
				{ name: 'Wallet', path: './index', title: _.GetLabel('WalletDeposit') },
				{ name: 'Coinbase', path: './coinbase', title: _.GetLabel('CoinbaseDeposit') },
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
</PageTitle>

<div class="container">
	<slot />
</div>
