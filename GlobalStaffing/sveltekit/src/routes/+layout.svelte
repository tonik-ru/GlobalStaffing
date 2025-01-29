<script lang="ts">
	import { onMount } from 'svelte';
	import 'external-svg-loader';
	import type { AfterNavigate, BeforeNavigate } from '@sveltejs/kit';
	import { ModalHandler, HelloBar, SvgIcon } from '$lib/services/elements';
	import { themeID, themeData, route, fetchPendingEndpoints, accountInformation } from '$lib/services/utilities/stores';
	import { device, isProduction, assets } from '$lib/services/utilities/general';
	import Theme from '$lib/services/misc/themes';
	import Storage from '$lib/services/utilities/storage';
	import { afterNavigate, beforeNavigate } from '$app/navigation';
	import topPageLoader from '$lib/components/loaders/topPageLoader';
	import { getAllParams, gotoAdvanced } from '$lib/services/utilities/urls';
	import { page, updated } from '$app/stores';
	import { LoginLoader } from '$lib/services/loaders';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import { DownloadMPCKeyInterface } from '$lib/components/Accounts/services';
	import { MPCSystemInterface, MPCRecoverInterface, MPCWalletCreateInterface, MPCRecoverAdminInterface } from '$lib/components/MPC/services';
	import { AnnouncementsInterface } from '$lib/components/Header/services';
	import { sentryInit, sentrySetTag } from '$lib/services/sentry';
	import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme';

	import BSHandler from '$lib/components/modals/BSHandler.svelte';
	import { onBSClose, onBSOpen } from '$lib/components/modals/BSHandler.svelte';
	import ReloadPrompt, { externalUpdatePWA } from '../ReloadPrompt.svelte';
	import AuthGlobal from '$lib/components/modals/AuthGlobal.svelte';
	import BBALoader from '$lib/components/loaders/BBALoader.svelte';
	import pullToRefresh from 'mobile-pull-to-refresh';
	import ptrAnimatesIos from 'mobile-pull-to-refresh/dist/styles/ios/animates';
	import MpcGeneratingLoader from '$lib/components/MPC/MPCGeneratingLoader.svelte';
	import NoKeyAvailableImport from '$lib/components/MPC/NoKeyAvailableImport.svelte';
	import DownloadMPCKeysRich from '$lib/components/MPC/DownloadMPCKeysRich.svelte';
	import MPCRecovery from '$lib/components/MPC/MPCRecovery.svelte';
	import MPCRecoveryAdmin from '$lib/components/MPC/MPCRecoveryAdmin.svelte';
	import ApprovalsModal from '$lib/components/Header/ApprovalsModal.svelte';
	import ApprovalRequestNote from '$lib/components/Settings/Security/ApprovalRequestNote.svelte';
	import { ApprovalRequestInterface } from '$lib/components/Settings/Security/services';
	import 'mobile-pull-to-refresh/dist/styles/ios/style.css';
	import '$lib/services/misc/window-stores/viewport-height';

	import type { LayoutData } from './$types';
	export let data: LayoutData;
	const storage = new Storage();
	let modalOpen = false,
		appStarted = false,
		hostname = window.location.hostname,
		bodyTag = document.body,
		themeSettings: Theme,
		deviceName = 'd',
		webName = '';

	const appHTMLLoader = document.getElementById('lds-ellipsis');
	const BODY = document.body;
	appHTMLLoader?.remove();

	onMount(async () => {
		await readColorScheme();
		if ($device.desktop) {
			deviceName = 'd';
		} else if ($device.mobile) {
			deviceName = 'm';
		} else {
			deviceName = 't';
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

		appStarted = true;
		bodyTag.classList.add('mounted');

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

		if (isProduction && !location.hostname.includes('globaltest')) {
			await sentryInit();
			/* Sentry Log */
			sentrySetTag('appV', String(process.env.__AppVersion__));
			sentrySetTag('customername', `${$accountInformation.cid} - ${$accountInformation.customerName}`);
			sentrySetTag('username', `${$accountInformation.uid} - ${$accountInformation.firstName}`);
			/* End Sentry Log */
		}
	});

	beforeNavigate(async ({ willUnload, to, type, delta, cancel }) => {
		await updateRouteParams({ params: to?.url.search ?? '', navigation: { to: to, type: type } as AfterNavigate });
		if (location?.search) {
			// SVELTE BUG! to.url.search decodes .search!!!! report to svelte
			await updateRouteParams({ params: location.search, navigation: { to: to, type: type, delta: delta, cancel: cancel } as BeforeNavigate });
		}
		if (isProduction && $updated && !willUnload && to?.url) {
			location.href = to.url.href;
		}
		topPageLoader({ open: true });
	});

	afterNavigate(async ({ to, type }) => {
		await updateRouteParams({ params: '', navigation: { to: to, type: type } as AfterNavigate });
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

	const updateRouteParams = async (config = { params: 'string', navigation: {} as AfterNavigate | BeforeNavigate }) => {
		let p = getAllParams(true, config.params ? config.params : undefined);
		$route.params = p;
		$route.page = config.navigation.to?.route?.id;
		return p;
	};

	let pull: any = undefined;

	const pullManage = (node) => {
		if ($device.desktop) return;

		pull = pullToRefresh({
			container: document.querySelector('#bba'),
			animates: ptrAnimatesIos,
			scrollable: document.querySelector('bba-content'),
			threshold: 300,
			refresh() {
				return new Promise(async (resolve) => {
					await externalUpdatePWA();
					window.location.reload();
				});
			}
		});
	};

	onBSClose(() => {
		pullManage(null);
	});
	onBSOpen(() => {
		if (pull) {
			pull();
		}
	});

	$: if ($route.allowScroll) {
		BODY.classList.remove('noScroll');
	} else {
		BODY.classList.add('noScroll');
	}
	// $DownloadMPCKeyInterface.keyString = 'asdasdaskdjasdkasjdaskjdaskjd';
	// $DownloadMPCKeyInterface.open = true;
</script>

<svelte:head>
	<title>{webName}</title>
	<meta id="viewport" name="viewport" content="height=device-height,width=device-width,initial-scale=1.0,maximum-scale=1.0,minimum-scale=1.0,user-scalable=no" />
	<meta name="description" content={$themeData.domain.meta.content} />
	<meta name="appVersion" content={process.env.__AppVersion__} />

	{#if appStarted}
		{#if isProduction}
			<!-- <link rel="stylesheet" href="{/ContentTheme/}{$themeID}/webapp-theme-{process.env.__AppVersionND__}.css?v={process.env.__AppVersion__}" /> -->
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
		<meta name="apple-mobile-web-app-capable" content="yes" />
		<meta name="apple-mobile-web-app-status-bar-style" content={$themeData.statusBarColor} />
		<meta name="color-scheme" content={$themeData.darkMode ? 'dark' : 'light'} />
		<!-- <meta name="apple-mobile-web-app-status-bar-style" content="black-translucent" /> -->
		<!-- END PWA COLORS AND ICONS -->
	{/if}
	<link rel="preconnect" href="https://fonts.googleapis.com" />
	<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="" />
	<link href="https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,100..900;1,100..900&display=swap" rel="stylesheet" />
</svelte:head>

{#if appStarted}
	<!-- <button
		type="button"
		on:click={() => {
			throw new Error('Sentry Frontend Error');
		}}
	>
		Throw error
	</button>; -->
	<ReloadPrompt />
	<HelloBar />
	<BBALoader />
	<div id="bba" class="device_{deviceName} d-flex flex-column opacity-0 pull-to-refresh-ios p-r" class:z2={$route.modalComponent.fullscreenModals === 0} class:pwa_sa={$device.pwa_standalone}>
		<div class="pull-to-refresh-ios__spinner">
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
			<div class="pull-to-refresh-ios__blade" />
		</div>

		<bba-content class:d-flex={!$device.desktop} class:flex-column={!$device.desktop} use:pullManage scroll-y class="pull-to-refresh-ios__main bba_content">
			<slot data-sveltekit-noscroll />
		</bba-content>

		<ModalHandler bind:open={modalOpen} uniqueID={1} />
		{#if !$device.desktop}
			<BSHandler className="app_BSH" />
		{/if}
	</div>

	<AuthGlobal />

	{#if $MPCWalletCreateInterface.generating}
		<MpcGeneratingLoader floating type="generating" />
	{/if}
	{#if $MPCSystemInterface?.signature?.signingInProgress}
		<MpcGeneratingLoader floating type="signing" />
	{/if}
	{#if $MPCSystemInterface?.signature?.importKeyNeeded}
		<NoKeyAvailableImport bind:open={$MPCSystemInterface.signature.importKeyNeeded} modal />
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
{:else}
	<LoginLoader />
{/if}

<style>
	#bba {
		height: 100%;
	}
	.device_m {
		width: 100%;
		overflow-x: hidden;
		display: flex;
		flex-direction: column;
	}

	.growlNotification {
		top: 0px;
		right: 0px;
	}

	/* ==========================================================================
	MOBILE ONLY
	========================================================================== */
	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		:global(body) {
			overflow-x: hidden;
		}
	}
</style>
