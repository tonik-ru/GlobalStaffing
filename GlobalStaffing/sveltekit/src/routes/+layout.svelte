<script lang="ts">
	import { onMount, onDestroy, beforeUpdate } from 'svelte';
	import type { LayoutData } from './$types';
	import 'external-svg-loader';
	import type { AfterNavigate, BeforeNavigate } from '@sveltejs/kit';
	import { ModalHandler, HelloBar, SvgIcon } from '$lib/services/elements';
	import { themeID, themeData, route, fetchPendingEndpoints, accountInformation } from '$lib/services/utilities/stores';
	import { get } from 'svelte/store';
	import { device, isProduction, assets, checkDevice } from '$lib/services/utilities/general';
	import Theme from '$lib/services/misc/themes';
	import Storage from '$lib/services/utilities/storage';
	import { userInactivePromptStore } from '$lib/services/utilities/fetch';
	import { afterNavigate, beforeNavigate } from '$app/navigation';
	import topPageLoader from '$lib/components/loaders/topPageLoader';
	import { getAllParams, gotoAdvanced } from '$lib/services/utilities/urls';
	import { page, updated } from '$app/stores';
	import { LoginLoader } from '$lib/services/loaders';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import { DownloadMPCKeyInterface } from '$lib/components/Accounts/services';
	import {
		MPCSystemInterface,
		MPCRecoverInterface,
		MPCWalletCreateInterface,
		MPCRecoverAdminInterface,
		MPCBulkInterface,
		MPCKeyTransferStore,
		MPCMultipleTransactionsApprovalStore,
		MPCKeyValidationStore
	} from '$lib/components/MPC/services';
	import { AnnouncementsInterface } from '$lib/components/Header/services';
	import { sentryInit, sentrySetTag } from '$lib/services/sentry';
	import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme';
	import { pendingApprovalsInterface, pendingApprovalDetailsInterface } from '$lib/components/Approvals/services';
	import { AccountsInterface, Accounts as DashboardAccounts } from '$lib/components/Dashboard/services';
	import { lastActivityTimestamp } from '$lib/services/utilities/fetch';
	import { dateNowUTC } from '$lib/services/utilities/dates';
	import { notificationSupportCheck } from '$lib/services/utilities/notifications';
	import { permissions } from '$lib/services/utilities/permissions';

	import AppShell from '$lib/layouts/AppShell.svelte';
	import BSHandler from '$lib/components/modals/BSHandler.svelte';

	import ReloadPrompt, { externalUpdatePWA } from '../ReloadPrompt.svelte';
	import AuthGlobal from '$lib/components/modals/AuthGlobal.svelte';
	import BBALoader from '$lib/components/loaders/BBALoader.svelte';
	import CanvasOrbLoader from '$lib/components/loaders/CanvasOrbLoader.svelte';
	import ErrorModal from '$lib/components/elements/ErrorModal.svelte';

	import { ApprovalRequestInterface } from '$lib/components/Settings/Security/services';
	import { TransferRulesInterface } from '$lib/components/Settings/TransferRules/services';
	import { TransactionDetailsInterface } from '$lib/components/Transactions/services';
	import 'mobile-pull-to-refresh/dist/styles/ios/style.css';
	import { initViewportHeight } from '$lib/services/misc/window-stores/viewport-height';
	import { GlobalCommands } from '$lib/services/utilities/global';

	export let data: LayoutData;
	const storage = new Storage();
	const DashboardAccountsService = new DashboardAccounts();
	const globalCommands = new GlobalCommands();

	let modalOpen = false,
		appStarted = false,
		hostname = window.location.hostname,
		bodyTag = document.body,
		themeSettings: Theme,
		webName = '';

	const appHTMLLoader = document.getElementById('lds-ellipsis');
	const BODY = document.body;
	appHTMLLoader?.remove();
	initViewportHeight();

	onMount(async () => {
		await checkDevice();
		await readColorScheme();

		if (!$device.desktop) {
			if ($device.pwa_standalone) {
				document.documentElement.classList.add('pwa');
				document.documentElement.classList.remove('non_pwa');
			} else {
				document.documentElement.classList.add('non_pwa');
				document.documentElement.classList.remove('pwa');
			}
		}

		themeSettings = new Theme($themeID);
		webName = themeSettings.themeName;
		if ($page.data.title) {
			webName += ' - ' + $page.data.title;
		} else {
			webName = themeSettings.themeName;
		}
		if (!isProduction) {
			webName = 'DEV ' + webName;
		}
		$themeData.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
		$themeData.defaults.statusBarColor = themeSettings.statusBarColor;
		const coins = await import(`${assets}/coins-${process.env.__ICONSVERSION__}.js`);
		$themeData.coinSVGIcons = coins?.coins ?? [];

		appStarted = true;
		bodyTag.classList.add('mounted');

		initViewportHeight();

		if ($device.desktop) {
			await import('$lib/tippy');
			// removing focus border from active element after 'esc' pressed
			document.addEventListener('keydown', (e) => {
				if (e.key == 'Escape') {
					let activeElement = <HTMLElement>document.activeElement;
					if (!activeElement) return;
					if (activeElement.role == 'button' || activeElement.nodeName == 'A') activeElement.style.outline = 'none';
				}
			});
		}

		if (isProduction && !location.hostname.includes('globaltest') && !location.hostname.includes('devtunnels.ms')) {
			await sentryInit();
			/* Sentry Log */
			sentrySetTag('appV', String(process.env.__AppVersion__));
			sentrySetTag('customername', `${$accountInformation.customerName} - ${$accountInformation.cid}`);
			sentrySetTag('username', `${$accountInformation.firstName} - ${$accountInformation.uid}`);
			/* End Sentry Log */
		}

		document.addEventListener('click', handleActivityExtendByUserClicks);
		await notificationSupportCheck();
		await globalCommands.initialize();

		console.log('globalCommands initialized');
	});

	onDestroy(() => {
		document.removeEventListener('click', handleActivityExtendByUserClicks);
	});

	beforeNavigate(async ({ willUnload, to, from, type, delta, cancel }) => {
		await updateRouteParams({ params: to?.url.search ?? '', navigation: { to: to, from: from, type: type } as AfterNavigate }, true);
		if (location?.search) {
			// SVELTE BUG! to.url.search decodes .search!!!! report to svelte
			await updateRouteParams({ params: location.search, navigation: { to: to, from: from, type: type, delta: delta, cancel: cancel } as BeforeNavigate }, true);
		}
		if (isProduction && $updated && !willUnload && to?.url) {
			location.href = to.url.href;
		}
		topPageLoader({ open: true });
	});

	afterNavigate(async ({ to, type, from }) => {
		bodyTag.setAttribute('data-page', to?.url?.pathname ?? '');

		await updateRouteParams({ params: '', navigation: { to: to, from: from, type: type } as AfterNavigate }, false);
		syncRouteData();
		BODY?.scrollTo({ left: 0, top: 0 });
		themeSettings = themeSettings ? themeSettings : new Theme($themeID);
		webName = themeSettings.themeName;
		if ($page.data.title) {
			webName += ' - ' + $page.data.title;
		} else {
			webName = themeSettings.themeName;
		}
		topPageLoader({ open: false });
		updateStatusBarColor();
	});

	const syncRouteData = () => {
		$route.data = {
			title: $page.data.title,
			titleDesktop: $page.data.titleDesktop,
			titleComponent: $page.data.titleComponent,
			action: $page.data.action,
			actionMobile: $page.data.actionMobile,
			mobileUI: $page.data.mobileUI,
			mobileView: $page.data.mobileView,
			customData: $page.data.customData,
			wide: $page.data.wide,
			autoScale: $page.data.autoScale,
			allowScroll: $page.data.allowScroll,
			allowScrollMobile: $page.data.allowScrollMobile,
			allowHeader: $page.data.allowHeader,
			contentPadding: $page.data.contentPadding,
			contentPaddingMobile: $page.data.contentPaddingMobile,
			background: $page.data.background,
			customPull: $page.data.customPull,
			isDashboard: $page.data.isDashboard,
			slug: $page.data.slug,
			tabs: $page.data.tabs,
			permissions: $page.data.permissions
		};
	};

	const updateRouteParams = async (config = { params: 'string', navigation: {} as AfterNavigate | BeforeNavigate }, travelling = false) => {
		let p = getAllParams(true, config.params ? config.params : undefined);
		$route.params = p;
		$route.page = config.navigation.to?.route?.id;
		$route.navigation = config.navigation;
		$route.travelling = travelling;
		if (!isProduction) {
			window._BBA_ROUTE = get(route) as any;
		}
		return p;
	};

	const handleActivityExtendByUserClicks = () => {
		lastActivityTimestamp.set(dateNowUTC());
	};

	// $userInactivePromptStore = true;
	// $MPCSystemInterface.signature.signingInProgress = true;

	// ErrorModalAdd({
	// 	id: 'test',
	// 	title: 'Approval Failed',
	// 	message: 'Signature failed because of an unknown issue or unstable internet connection.',
	// 	details: '{asdsdsadasdasdsadsa	}',
	// 	critical: false,
	// 	onClose: () => {
	// 		console.log('close');
	// 	},
	// 	onSubmit: () => {
	// 		alert(1);
	// 	},
	// 	submitText: 'Retry'
	// });
	// $MPCSystemInterface.signature.importKeyNeeded = true
</script>

<svelte:head>
	<title>{webName}</title>

	<meta name="description" content={$themeData.domain.meta.content} />
	<meta name="appVersion" content={process.env.__AppVersion__} />

	{#if appStarted}
		{#if isProduction}
			<link rel="apple-touch-icon" sizes="180x180" href="/ContentTheme/{$themeID}/favicon/apple-touch-icon.png?v={process.env.__AppVersion__}" />
			<link rel="icon" type="image/png" sizes="32x32" href="/ContentTheme/{$themeID}/favicon/favicon-32x32.png?v={process.env.__AppVersion__}" />
			<link rel="icon" type="image/png" sizes="16x16" href="/ContentTheme/{$themeID}/favicon/favicon-16x16.png?v={process.env.__AppVersion__}" />
			<link rel="mask-icon" href="/ContentTheme/{$themeID}/favicon/safari-pinned-tab.svg?v={process.env.__AppVersion__}" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="/ContentTheme/{$themeID}/favicon/favicon.ico?v={process.env.__AppVersion__}" />
			<link rel="manifest" crossorigin="use-credentials" href="/ContentTheme/{$themeID}/favicon/manifest.json?v={process.env.__AppVersion__}" />
		{:else}
			<!-- <link rel="preload" as="style" onload="this.rel='stylesheet'" href="{assets}/ContentTheme/{$themeID}/webapp-theme.css" /> -->
			<link rel="apple-touch-icon" sizes="180x180" href="{assets}/ContentTheme/{$themeID}/favicon/apple-touch-icon.png" />
			<link rel="icon" type="image/png" sizes="32x32" href="{assets}/ContentTheme/{$themeID}/favicon/favicon-dev.png" />
			<link rel="mask-icon" href="{assets}/ContentTheme/{$themeID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="{assets}/ContentTheme/{$themeID}/favicon/favicon-dev.ico" />
			<link rel="manifest" crossorigin="use-credentials" href="{assets}/ContentTheme/{$themeID}/favicon/manifest.json" />
		{/if}

		<!-- PWA COLORS AND ICONS -->
		<meta name="msapplication-TileColor" content={themeSettings.tileColor} />
		<meta name="theme-color" content={$themeData.statusBarColor} />
		<meta name="msapplication-navbutton-color" content={$themeData.statusBarColor} />
		<meta name="color-scheme" content={$themeData.darkMode ? 'dark' : 'light'} />
	{/if}
	<!-- <link rel="preconnect" href="https://fonts.googleapis.com" />
	<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="" />
	<link href="https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,100..900;1,100..900&display=swap" rel="stylesheet" /> -->
</svelte:head>

{#if appStarted}
	<ReloadPrompt />
	<HelloBar />
	<BBALoader />
	<ErrorModal />
	<AppShell allowScroll={$page.data.allowScroll ?? true} allowHeader={$page.data.allowHeader ?? true} allowScrollMobile={$page.data.allowScrollMobile ?? true}>
		<slot data-sveltekit-noscroll />
	</AppShell>

	<AuthGlobal />
	<ModalHandler bind:open={modalOpen} uniqueID={1} />
	{#if !$device.desktop}
		<BSHandler className="app_BSH" />
	{/if}

	{#if $MPCWalletCreateInterface.generating}
		{#await import('$lib/components/MPC/MPCGeneratingLoader.svelte') then m}
			<svelte:component this={m.default} floating type="generating" />
		{/await}
	{/if}
	{#if $MPCSystemInterface?.signature?.signingInProgress}
		{#await import('$lib/components/MPC/MPCGeneratingLoader.svelte') then m}
			<svelte:component this={m.default} floating type="signing" />
		{/await}
	{/if}
	{#if $MPCSystemInterface?.signature?.importKeyNeeded}
		{#await import('$lib/components/MPC/NoKeyAvailableImport.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCSystemInterface.signature.importKeyNeeded} modal />
		{/await}
	{/if}

	{#if $MPCBulkInterface?.signature?.open}
		{#await import('$lib/components/MPC/ProvideKeyMPCBulk.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCBulkInterface.signature.open} />
		{/await}
	{/if}
	{#if $pendingApprovalsInterface.bulkSigningInProgress}
		{#await import('$lib/components/MPC/MPCBulkSigningLoader.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $DownloadMPCKeyInterface.open}
		{#await import('$lib/components/MPC/DownloadMPCKeysRich.svelte') then m}
			<svelte:component this={m.default} bind:open={$DownloadMPCKeyInterface.open} />
		{/await}
	{/if}
	{#if $MPCRecoverInterface.open}
		{#await import('$lib/components/MPC/MPCRecovery.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCRecoverInterface.open} />
		{/await}
	{/if}
	{#if $MPCRecoverAdminInterface.open}
		{#await import('$lib/components/MPC/MPCRecoveryAdmin.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCRecoverAdminInterface.open} />
		{/await}
	{/if}
	{#if $AnnouncementsInterface.approvals.states.modalOpen}
		{#await import('$lib/components/Header/ApprovalsModal.svelte') then m}
			<svelte:component this={m.default} bind:open={$AnnouncementsInterface.approvals.states.modalOpen} />
		{/await}
	{/if}

	{#if $ApprovalRequestInterface.open}
		{#await import('$lib/components/Settings/Security/ApprovalRequestNote.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $pendingApprovalDetailsInterface.open}
		{#await import('$lib/components/Approvals/OtherApprovalDetails.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $TransferRulesInterface.ui.viewRule}
		{#await import('$lib/components/Settings/TransferRules/ViewTransferRule.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}
	{#if $TransferRulesInterface.ui.viewRules}
		{#await import('$lib/components/Settings/TransferRules/ViewTransferRules.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $TransactionDetailsInterface.open}
		{#await import('$lib/components/Transactions/ActivityDetails.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $AccountsInterface.objects.details}
		{#await import('$lib/components/Dashboard/AccountDetails.svelte') then m}
			<svelte:component this={m.default} bind:open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={() => DashboardAccountsService.detailsClose()} />
		{/await}
	{/if}

	{#if $userInactivePromptStore}
		{#await import('$lib/components/UserInactivePrompt.svelte') then m}
			<svelte:component this={m.default} bind:open={$userInactivePromptStore} />
		{/await}
	{/if}

	{#if $MPCKeyTransferStore.open}
		{#await import('$lib/components/MPC/MPCTransferKey.svelte') then m}
			<svelte:component this={m.default} />
		{/await}
	{/if}

	{#if $permissions.payment && $MPCKeyValidationStore.open}
		{#await import('$lib/components/MPC/MPCKeyTest.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCKeyValidationStore.open} />
		{/await}
	{/if}

	{#if $MPCMultipleTransactionsApprovalStore.open}
		{#await import('$lib/components/MPC/MPCMultipleTransactionsApproval.svelte') then m}
			<svelte:component this={m.default} bind:open={$MPCMultipleTransactionsApprovalStore.open} />
		{/await}
	{/if}
{:else}
	<LoginLoader />
{/if}

<style>
	/* .device_m {
		width: 100%;
		overflow-x: hidden;
		display: flex;
		flex-direction: column;
	}

	.growlNotification {
		top: 0px;
		right: 0px;
	} */

	/* ==========================================================================
	MOBILE ONLY
	========================================================================== */
	@media (max-width: 992px) {
		:global(body) {
			overflow-x: hidden;
		}
	}
</style>
