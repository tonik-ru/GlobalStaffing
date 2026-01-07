<script lang="ts">
	import { onMount, onDestroy, beforeUpdate } from 'svelte';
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
	import AccountDetails from '$lib/components/Dashboard/AccountDetails.svelte';
	import { AccountsInterface, Accounts as DashboardAccounts } from '$lib/components/Dashboard/services';
	import { lastActivityTimestamp } from '$lib/services/utilities/fetch';
	import { dateNowUTC } from '$lib/services/utilities/dates';
	import { notificationSupportCheck } from '$lib/services/utilities/notifications';
	import { permissions } from '$lib/services/utilities/permissions';

	import AppShell from '$lib/layouts/AppShell.svelte';
	import BSHandler from '$lib/components/modals/BSHandler.svelte';
	import ActivityDetails from '$lib/components/Transactions/ActivityDetails.svelte';

	import ReloadPrompt, { externalUpdatePWA } from '../ReloadPrompt.svelte';
	import AuthGlobal from '$lib/components/modals/AuthGlobal.svelte';
	import BBALoader from '$lib/components/loaders/BBALoader.svelte';
	import CanvasOrbLoader from '$lib/components/loaders/CanvasOrbLoader.svelte';
	import MpcGeneratingLoader from '$lib/components/MPC/MPCGeneratingLoader.svelte';
	import NoKeyAvailableImport from '$lib/components/MPC/NoKeyAvailableImport.svelte';
	import ProvideKeyMPCBulk from '$lib/components/MPC/ProvideKeyMPCBulk.svelte';
	import DownloadMPCKeysRich from '$lib/components/MPC/DownloadMPCKeysRich.svelte';
	import MPCBulkSigningLoader from '$lib/components/MPC/MPCBulkSigningLoader.svelte';
	import MPCRecovery from '$lib/components/MPC/MPCRecovery.svelte';
	import MPCRecoveryAdmin from '$lib/components/MPC/MPCRecoveryAdmin.svelte';
	import ApprovalsModal from '$lib/components/Header/ApprovalsModal.svelte';
	import ApprovalRequestNote from '$lib/components/Settings/Security/ApprovalRequestNote.svelte';
	import PendingApprovalDetails from '$lib/components/Approvals/OtherApprovalDetails.svelte';
	import ViewTransferRule from '$lib/components/Settings/TransferRules/ViewTransferRule.svelte';
	import ViewTransferRules from '$lib/components/Settings/TransferRules/ViewTransferRules.svelte';
	import UserInactivePrompt from '$lib/components/UserInactivePrompt.svelte';
	import MPCKeyTransfer from '$lib/components/MPC/MPCTransferKey.svelte';
	import ErrorModal from '$lib/components/elements/ErrorModal.svelte';
	import MPCMultipleTransactionsApproval from '$lib/components/MPC/MPCMultipleTransactionsApproval.svelte';
	import MpcKeyTest from '$lib/components/MPC/MPCKeyTest.svelte';

	import { ApprovalRequestInterface } from '$lib/components/Settings/Security/services';
	import 'mobile-pull-to-refresh/dist/styles/ios/style.css';
	import { initViewportHeight } from '$lib/services/misc/window-stores/viewport-height';
	import { GlobalCommands } from '$lib/services/utilities/global';

	import type { LayoutData } from './$types';
	import { ErrorModalAdd } from '$components/elements/services';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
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
	<AppShell allowScroll={$page.data.allowScroll ?? true} allowHeader={$page.data.allowHeader ?? true}>
		<slot data-sveltekit-noscroll />
	</AppShell>

	<AuthGlobal />
	<ModalHandler bind:open={modalOpen} uniqueID={1} />
	{#if !$device.desktop}
		<BSHandler className="app_BSH" />
	{/if}

	{#if $MPCWalletCreateInterface.generating}
		<MpcGeneratingLoader floating type="generating" />
	{/if}
	{#if $MPCSystemInterface?.signature?.signingInProgress}
		<MpcGeneratingLoader floating type="signing" />
	{/if}
	{#if $MPCSystemInterface?.signature?.importKeyNeeded}
		<NoKeyAvailableImport bind:open={$MPCSystemInterface.signature.importKeyNeeded} modal />
	{/if}

	{#if $MPCBulkInterface?.signature?.open}
		<ProvideKeyMPCBulk bind:open={$MPCBulkInterface.signature.open} />
	{/if}
	{#if $pendingApprovalsInterface.bulkSigningInProgress}
		<MPCBulkSigningLoader />
	{/if}

	{#if $DownloadMPCKeyInterface.open}
		<DownloadMPCKeysRich bind:open={$DownloadMPCKeyInterface.open} />
	{/if}
	{#if $MPCRecoverInterface.open}
		<MPCRecovery bind:open={$MPCRecoverInterface.open} />
	{/if}
	{#if $MPCRecoverAdminInterface.open}
		<MPCRecoveryAdmin bind:open={$MPCRecoverAdminInterface.open} />
	{/if}
	{#if $AnnouncementsInterface.approvals.states.modalOpen}
		<ApprovalsModal bind:open={$AnnouncementsInterface.approvals.states.modalOpen} />
	{/if}

	{#if $ApprovalRequestInterface.open}
		<ApprovalRequestNote />
	{/if}

	{#if $pendingApprovalDetailsInterface.open}
		<PendingApprovalDetails />
	{/if}

	<ViewTransferRule />
	<ViewTransferRules />

	<ActivityDetails />

	{#if $AccountsInterface.objects.details}
		<AccountDetails bind:open={$AccountsInterface.objects.details} data={$AccountsInterface.objects.detailsData} on:close={() => DashboardAccountsService.detailsClose()} />
	{/if}

	{#if $userInactivePromptStore}
		<UserInactivePrompt bind:open={$userInactivePromptStore} />
	{/if}

	{#if $MPCKeyTransferStore.open}
		<MPCKeyTransfer />
	{/if}

	{#if $permissions.payment && $MPCKeyValidationStore.open}
		<MpcKeyTest bind:open={$MPCKeyValidationStore.open} />
	{/if}

	{#if $MPCMultipleTransactionsApprovalStore.open}
		<MPCMultipleTransactionsApproval bind:open={$MPCMultipleTransactionsApprovalStore.open} />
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
