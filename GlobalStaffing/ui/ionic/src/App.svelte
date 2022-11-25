<script lang="ts">
	import 'external-svg-loader';
	import { Router } from '@roxi/routify';
	import routes from '../.routify/routes.default.js';
	import { onMount } from 'svelte';
	import fullPageLoader from '../../src/components/loaders/FullpageLoader.js';
	import BSHandler from '../../src/components/modals/BSHandler.svelte';
	import { readColorScheme } from '../../src/components/Settings/Personal/Appearance.svelte';
	import { handleInit } from '../../src/main-shared';
	import { ModalHandler, Boundary } from '../../src/services/elements';
	import { updateStatusBarColor } from '../../src/services/misc/statusBarColor.js';
	import Theme from '../../src/services/misc/themes';
	import { browserSupportClasses } from '../../src/services/utilities/browsersupport';
	import { device, isProduction, src } from '../../src/services/utilities/general';
	import { themeID, themeData } from '../../src/services/utilities/stores';
	
	import '../../src/css/bootstrap.css';
	import '../../src/css/webapp.css';
	import '../../src/css/bootstrap_low.css';
	import '../../src/css/webapp_low.css';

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
		appStarted = true;
		if (isProduction) {
			console.log('app loader start');
		}

		bodyTag.classList.add('mounted');

		let appStartLoader = document.getElementById('appStartLoader');
		if (appStartLoader) appStartLoader.remove();
	});

	const pageLoaded = () => {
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
			<link rel="stylesheet" href="{src}/build/ContentTheme/{tID}/webapp-theme-__AppVersionND__.css?v=__AppVersion__" />
			<link rel="apple-touch-icon" sizes="180x180" href="{src}/build/ContentTheme/{tID}/favicon/apple-touch-icon.png" />
			<link rel="icon" type="image/png" sizes="32x32" href="{src}/build/ContentTheme/{tID}/favicon/favicon-32x32.png" />
			<link rel="icon" type="image/png" sizes="16x16" href="{src}/build/ContentTheme/{tID}/favicon/favicon-16x16.png" />
			<link rel="mask-icon" href="{src}/build/ContentTheme/{tID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="{src}/build/ContentTheme/{tID}/favicon/favicon.ico" />
			<link rel="manifest" href="{src}/build/ContentTheme/{tID}/favicon/manifest.json" />
		{:else}
			<link rel="stylesheet" href="/assets/ContentTheme/{tID}/webapp-theme.css?v=__AppVersion__" />
			<link rel="apple-touch-icon" sizes="180x180" href="/assets/ContentTheme/{tID}/favicon/apple-touch-icon.png" />
			<link rel="icon" type="image/png" sizes="32x32" href="/assets/ContentTheme/{tID}/favicon/favicon-32x32.png" />
			<link rel="icon" type="image/png" sizes="16x16" href="/assets/ContentTheme/{tID}/favicon/favicon-16x16.png" />
			<link rel="mask-icon" href="/assets/ContentTheme/{tID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
			<link rel="shortcut icon" href="/assets/ContentTheme/{tID}/favicon/favicon.ico" />
			<link rel="manifest" href="/assets/ContentTheme/{tID}/favicon/manifest.json" />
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
		<Boundary silent onError={console.error}>
			<Router {routes} />
		</Boundary>
		<!-- <ModalHandler bind:open={modalOpen} uniqueID={1} /> -->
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
