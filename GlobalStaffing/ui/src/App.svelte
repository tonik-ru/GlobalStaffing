<script lang="ts">
	import { Router } from '@roxi/routify';
	import routes from '../.routify/routes.default.js';
	import { onMount, tick } from 'svelte';
	import 'external-svg-loader';
	// import * as Sentry from '@sentry/browser';
	// import { Integrations } from '@sentry/tracing';
	import { ModalHandler, Boundary } from './services/elements';
	import { themeID, themeData } from './services/utilities/stores';
	import { browserSupportClasses } from './services/utilities/browsersupport';
	import { src, device, isProduction } from './services/utilities/general';
	import { readColorScheme } from './components/Settings/Personal/Appearance.svelte';
	import { updateStatusBarColor } from './services/misc/statusBarColor.js';
	import Theme from './services/misc/themes';
	import Storage from './services/utilities/storage';
	import { handleInit } from './main-shared';
	import { bbaRegisterSW } from './registerSW.js';
	import BSHandler from './components/modals/BSHandler.svelte';
	import ReloadPrompt from './ReloadPrompt.svelte';

	import './css/bootstrap.css';
	import './css/webapp.css';
	import './css/bootstrap_low.css';
	import './css/webapp_low.css';
	// import topPageLoader from './components/loaders/topPageLoader.js';
	// import fullPageLoader from './components/loaders/FullpageLoader.js';

	const storage = new Storage();
	let modalOpen = false,
		appStarted = false,
		hostname = window.location.hostname,
		bodyTag = document.body,
		htmlTag = document.documentElement,
		themeSettings,
		deviceName = 'd',
		webName = 'BBA Technology',
		tID = 1;

	let cssBundleLoaded = false;

	htmlTag.classList.add(...browserSupportClasses());

	onMount(async () => {
		if ($device.desktop) {
			deviceName = 'd';
		} else if ($device.mobile) {
			deviceName = 'm';
		} else {
			deviceName = 't';
		}
		await readColorScheme();
		await handleInit();
		tID = $themeID;
		themeSettings = new Theme(tID);
		webName = themeSettings.themeName;
		$themeData.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
		$themeData.defaults.statusBarColor = themeSettings.statusBarColor;
		updateStatusBarColor();
		// if (isProduction) {
		await bbaRegisterSW();
		// }

		// if (isProduction && hostname != "localhost" && hostname.indexOf("globaltest") < 0 ) {
		// 	Sentry.init({
		// 		dsn: 'https://ac5afaa9a46747ba85ccff6011dba6f0@sentry.wphcube.com/18',
		// 		integrations: [new Integrations.BrowserTracing()],
		// 		tracesSampleRate: 1.0,
		// 	});
		// 	if (Sentry && $accountInformation && $accountInformation.uid) {
		// 		Sentry.setTag('uid', $accountInformation.uid);
		// 		Sentry.setTag('uname', $accountInformation.firstName);
		// 		Sentry.setTag('cid', $accountInformation.cid);
		// 		Sentry.setTag('cname', $accountInformation.customerName);
		// 	}
		// }

		// ovserver on hold for now.
		// runInViewObserver();

		appStarted = true;
		// if (isProduction) {
		// 	console.log('app loader start');
		// }
		// else {
		// 	fullPageLoader(false); // PREVENTS PROBLEMS WITH HMR
		// }

		bodyTag.classList.add('mounted');

		if ($device.desktop) {
			await import('./tippy');
			// removing focus border from active element after 'esc' pressed
			document.addEventListener('keydown', (e) => {
				if (e.key == 'Escape') {
					let activeElement: any = document.activeElement;
					if (!activeElement) return;
					if (activeElement.role == 'button' || activeElement.nodeName == 'A') activeElement.style.outline = 'none';
				}
			});
		}

		let appStartLoader = document.getElementById('appStartLoader');
		if (appStartLoader) appStartLoader.remove();
	});

	const pageLoaded = () => {
		// fullPageLoader(false);
		cssBundleLoaded = true;
	};
	window.addEventListener('load', pageLoaded, false);
</script>

<svelte:head>
	<title>{webName}</title>
	<meta id="viewport" name="viewport" content="height=device-height,width=device-width,initial-scale=1.0,maximum-scale=1.0,minimum-scale=1.0,user-scalable=no" />
	<meta
		name="description"
		content="Chimpion created the first ever online banking for the crypto community. Allowing you to safely and securely centralize all your crypto and bank accounts in one place."
	/>

	<meta name="appVersion" content="__AppVersion__" />

	{#if isProduction}
		<link rel="stylesheet" href="/build/bba-bundle-__AppVersionND__.css?v=__AppVersion__" />
	{/if}
	{#if appStarted}
		{#if isProduction}
			<link rel="stylesheet" href="/build/ContentTheme/{tID}/webapp-theme-__AppVersionND__.css?v=__AppVersion__" />
			<link rel="apple-touch-icon" sizes="180x180" href="/build/ContentTheme/{tID}/favicon/apple-touch-icon.png" />
			<link rel="icon" type="image/png" sizes="32x32" href="/build/ContentTheme/{tID}/favicon/favicon-32x32.png" />
			<link rel="icon" type="image/png" sizes="16x16" href="/build/ContentTheme/{tID}/favicon/favicon-16x16.png" />
			<link rel="mask-icon" href="/build/ContentTheme/{tID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="/build/ContentTheme/{tID}/favicon/favicon.ico" />
			<link rel="manifest" href="/build/ContentTheme/{tID}/favicon/manifest.json" />
		{:else}
			<link rel="stylesheet" href="{src}/assets/ContentTheme/{tID}/webapp-theme.css?v=__AppVersion__" />
			<link rel="apple-touch-icon" sizes="180x180" href="{src}/assets/ContentTheme/{tID}/favicon/apple-touch-icon.png" />
			<link rel="icon" type="image/png" sizes="32x32" href="{src}/assets/ContentTheme/{tID}/favicon/favicon-32x32.png" />
			<link rel="icon" type="image/png" sizes="16x16" href="{src}/assets/ContentTheme/{tID}/favicon/favicon-16x16.png" />
			<link rel="mask-icon" href="{src}/assets/ContentTheme/{tID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="{src}/assets/ContentTheme/{tID}/favicon/favicon.ico" />
			<link rel="manifest" href="{src}/assets/ContentTheme/{tID}/favicon/manifest.json" />
		{/if}

		<!-- PWA COLORS AND ICONS -->
		<meta name="msapplication-TileColor" content={themeSettings.tileColor} />
		<meta name="theme-color" content={$themeData.statusBarColor} />
		<meta name="msapplication-navbutton-color" content={$themeData.statusBarColor} />
		<meta name="apple-mobile-web-app-status-bar-style" content={$themeData.statusBarColor} />
		<!-- END PWA COLORS AND ICONS -->
	{/if}
	<link rel="preconnect" href="https://fonts.googleapis.com" />
	<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="" />
	<link href="https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,400;0,600;0,700;0,800;1,400&display=swap" rel="stylesheet" />
</svelte:head>
{#if appStarted}
	<div id="bba" class="device_{deviceName} d-flex flex-column" style="opacity:0;" data-routify-scroll="lock">
		<ReloadPrompt />
		<Boundary silent onError={console.error}>
			<Router {routes} />
		</Boundary>
		<ModalHandler bind:open={modalOpen} uniqueID={1} />
		{#if !$device.desktop}
			<BSHandler className="app_BSH" />
		{/if}
	</div>
{/if}

{#if !appStarted || !cssBundleLoaded}
	<div id="app2StartLoader" class="loadingAnimation visible" />
{/if}

<style>
	#bba {
		min-height: 100vh;
	}
	.device_m {
		width: 100%;
		overflow-x: hidden;
		display: flex;
		flex-direction: column;
	}

	/* ==========================================================================
	MOBILE ONLY
	========================================================================== */
	@media (max-width: 767px) {
		:global(body) {
			overflow-x: hidden;
		}
	}
</style>
