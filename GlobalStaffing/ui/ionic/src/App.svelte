<script lang="ts">
	import { Router } from '@roxi/routify';
	import routes from '../.routify/routes.default.js';
	import { onMount } from 'svelte';
	import { get } from 'svelte/store';
	import { themeID } from '../../src/services/utilities/stores';
	import 'external-svg-loader';
	// import * as Sentry from '@sentry/browser';
	// import { Integrations } from '@sentry/tracing';
	import { ModalHandler } from '../../src/services/elements';
	import { isProduction, src, device, runInViewObserver } from '../../src/services/utilities/general';
	import Theme from '../../src/services/misc/themes';
	import Storage from '../../src/services/utilities/storage';
	import { handleInit } from '../../src/main-shared';
	import BSHandler from '../../src/components/modals/BSHandler.svelte';

	import '../../src/css/bootstrap.css';
	import '../../src/css/webapp.css';
	import '../../src/css/bootstrap_low.css';
	import '../../src/css/webapp_low.css';

	const storage = new Storage();
	let modalOpen = false;

	let appStarted = false;
	let hostname = window.location.hostname;
	let themeSettings;
	let deviceName = 'd';
	let webName = 'BBA Technology';
	let tID = 1;

	onMount(async () => {
		if ($device.mobile) {
			deviceName = 'm';
		} else {
			deviceName = 't';
		}

		await handleInit();
		tID = $themeID;
		themeSettings = new Theme(tID);
		webName = themeSettings.themeName;

		let dark = storage.getCookie('dark');
		let html = document.getElementsByTagName('html')[0];
		if (html) {
			html.setAttribute('data-theme', dark === 'true' ? 'dark' : 'light');
		}

		runInViewObserver();

		appStarted = true;
	});
</script>

<svelte:head>
	<title>{webName}</title>
	<meta id="viewport" name="viewport" content="height=device-height,width=device-width,initial-scale=1.0,maximum-scale=1.0,minimum-scale=1.0,user-scalable=no" />
	<meta
		name="description"
		content="Chimpion created the first ever online banking for the crypto community. Allowing you to safely and securely centralize all your crypto and bank accounts in one place." />

	<meta name="appVersion" content="__AppVersion__" />

	{#if appStarted}
		<link rel="stylesheet" href="{src}/assets/ContentTheme/{tID}/webapp-theme.css?v=__AppVersion__" />
		<link rel="stylesheet" href="{src}/assets/ContentTheme/{tID}/webapp_low-theme.css?v=__AppVersion__" />

		<!-- PWA COLORS AND ICONS -->
		<link rel="apple-touch-icon" sizes="180x180" href="{src}/assets/ContentTheme/{tID}/favicon/apple-touch-icon.png" />
		<link rel="icon" type="image/png" sizes="32x32" href="{src}/assets/ContentTheme/{tID}/favicon/favicon-32x32.png" />
		<link rel="icon" type="image/png" sizes="16x16" href="{src}/assets/ContentTheme/{tID}/favicon/favicon-16x16.png" />
		<link rel="mask-icon" href="{src}/assets/ContentTheme/{tID}/favicon/safari-pinned-tab.svg" color={themeSettings.maskIconColor} />
		<meta name="msapplication-TileColor" content={themeSettings.tileColor} />
		<meta name="theme-color" content={themeSettings.themeColor} />
		<!-- END PWA COLORS AND ICONS -->
	{/if}
	<link rel="preconnect" href="https://fonts.googleapis.com" />
	<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="" />
	<link href="https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,400;0,600;0,700;0,800;1,400&display=swap" rel="stylesheet" />

	<link rel="manifest" href="{src}/assets/ContentTheme/{tID}/favicon/manifest.json" />
</svelte:head>
{#if appStarted}
	<div id="bba" class="device_{deviceName} d-flex flex-column">
		<Router {routes} />
		{#if !$device.desktop}
			<BSHandler className="app_BSH" />
		{/if}
	</div>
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
