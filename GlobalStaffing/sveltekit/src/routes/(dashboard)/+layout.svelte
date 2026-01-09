<script lang="ts">
	import type { LayoutData } from './../$types';
	import { contentTheme } from '$lib/services/utilities/general';
	import { themeID, accountInformation } from '$lib/services/utilities/stores';
	import { onMount } from 'svelte';
	import Header from '$lib/components/Header/Header.svelte';
	import { page } from '$app/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import LoginLoader from '$lib/components/loaders//components/LoginLoader.svelte';
	import { getAccounts, Transactions } from '$lib/components/Dashboard/services';
	import { accounts, accountsIncludingSub } from '$lib/services/utilities/stores';
	import { MPCSystemInterface, MPCInterface } from '$lib/components/MPC/services';
	import { route } from '$lib/services/utilities/stores';
	import BackofficeContentShell from '$lib/layouts/BackofficeContentShell.svelte';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';

	export let data: LayoutData;

	let isMounted = false;
	const transactions = new Transactions();
	onMount(async () => {
		if ($accountInformation.isLoggedIn) {
			if (!$accountsIncludingSub.length) {
				$accountsIncludingSub = (await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true })) || [];
			}
			if ($accounts.find((a) => a.coldStorageID)) {
				const mpc = new MPCInterface();
				await mpc.precofig(true);
			}
		}
		isMounted = true;
	});
</script>

{#if isMounted}
	{#if $permissions.isLoggedIn}
		<BackofficeContentShell
			title={$page.data.title || ''}
			background={$page.data.background ?? true}
			titleDesktop={$page.data.titleDesktop ?? true}
			titleMobile={$page.data.titleMobile ?? true}
			contentPadding={$page.data.contentPadding ?? 6}
			contentPaddingMobile={$page.data.contentPaddingMobile ?? 5}
			fullWidth={$page.data.wide ?? false}
			action={$page.data.action ?? []}
			tabs={$page.data.tabs ?? []}
			autoScale={$page.data.autoScale ?? true}
			allowScroll={$page.data.allowScroll ?? true}
			allowScrollMobile={$page.data.allowScrollMobile ?? true}
		>
			<slot />
		</BackofficeContentShell>
	{:else}
		<div class="flex flex-col items-center justify-center" style="height:100dvh">
			<!-- <img class="bbLogo mb-3" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt="logo" height="35" /> -->
			<LoginLoader />
		</div>
	{/if}
{:else if $route.isDashboard}
	<BackofficeContentShell background={false}>
		<DashboardLoader />
	</BackofficeContentShell>
{:else}
	<BackofficeContentShell
		title={$page.data.title || ''}
		background={$page.data.background ?? true}
		titleDesktop={$page.data.titleDesktop ?? true}
		titleMobile={$page.data.titleMobile ?? true}
		contentPadding={$page.data.contentPadding ?? 6}
		contentPaddingMobile={$page.data.contentPaddingMobile ?? 5}
		fullWidth={$page.data.wide ?? false}
		action={$page.data.action ?? []}
		tabs={$page.data.tabs ?? []}
		autoScale={$page.data.autoScale ?? true}
		allowScroll={$page.data.allowScroll ?? true}
		allowScrollMobile={$page.data.allowScrollMobile ?? true}
	>
		<ActivityLoader />
	</BackofficeContentShell>
{/if}
