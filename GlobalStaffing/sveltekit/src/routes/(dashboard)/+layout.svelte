<script lang="ts">
	import type { LayoutData } from './../$types';
	import { contentTheme } from '$lib/services/utilities/general';
	import { themeID } from '$lib/services/utilities/stores';
	import { onMount } from 'svelte';
	import Header from '$lib/components/Header/Header.svelte';
	import { page } from '$app/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import LoginLoader from '$lib/components/loaders//components/LoginLoader.svelte';
	import { getAccounts, Transactions } from '$lib/components/Dashboard/services';
	import { accounts, accountsIncludingSub } from '$lib/services/utilities/stores';
	import { MPCSystemInterface, MPCInterface } from '$lib/components/MPC/services';

	export let data: LayoutData;

	let isMounted = false;
	const transactions = new Transactions();
	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true, loader: false });
		}
		if (!$accountsIncludingSub.length) {
			$accountsIncludingSub = (await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true })) || [];
		}
		if ($accounts.find((a) => a.coldStorageID)) {
			const mpc = new MPCInterface();
			await mpc.precofig(true);
		}
		await transactions.dashboardRecentTransactions({ clearCache: true });

		isMounted = true;
	});
</script>

{#if isMounted}
	{#if $permissions.isLoggedIn}
		<Header wide={false} />
		<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-0 my-lg-4'} flex-1 d-flex flex-column">
			<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
				<slot />
			</div>
		</main>
	{:else}
		<div class="d-flex flex-column ai-c jc-c" style="height:100vh">
			<img class="bbLogo mb-3" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt="logo" height="35" />
			<LoginLoader />
		</div>
	{/if}
{/if}
<!-- {:else if isPublicPage}
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{/if} -->
