<script lang="ts" context="module">
	import type { Writable } from 'svelte/store';
	import { writable } from 'svelte/store';
	export let scrollY: Writable<number> = writable(0);
</script>

<script lang="ts">
	import { onMount } from 'svelte';
	import { device, contentTheme, isProduction } from '$lib/services/utilities/general';
	import { themeID, route, themeData, accountInformation } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { goto } from '$app/navigation';
	import Storage from '$lib/services/utilities/storage';
	import SmoothScrollbar from 'smooth-scrollbar';
	import { navigationInterface } from '$lib/components/Header/services';
	import { page } from '$app/stores';
	import PullToRefresh, { pullManage } from '$lib/components/elements/PullToRefresh.svelte';

	import Header from '$lib/components/Header/Header.svelte';
	import HeaderSessionless from '$lib/components/Header/HeaderSessionless.svelte';
	import Navigation from '$lib/components/Header/Navigation.svelte';
	import MobileBottomNavigation from '$lib/components/Header/MobileBottomNavigation.svelte';

	export let allowScroll = true;
	export let allowScrollMobile = true;
	export let allowHeader = true;

	const storage = new Storage();
	let deviceName = 'd';
	let breakPointNavNumber = 1300;
	$: sideWidth = 250;
	$navigationInterface.navigationFull = $device.widthDebounced >= breakPointNavNumber && storage.getCookie('navexp') ? true : false;
	$: hoverNav = false;
	$: scrollingAllowed = $device.desktop ? allowScroll : allowScrollMobile;
	let navWrap: HTMLDivElement;
	let navigation: HTMLDivElement;
	let scrollBar: any;
	let appShellMain: HTMLDivElement;

	let lastPullMode = null as null | 'shell';
	$: if (!$device.desktop && $page.data.customPull === true && lastPullMode !== null && $device.pwa_standalone) {
		pullManage(null, null);
		lastPullMode = null;
	} else if (!$device.desktop && appShellMain && lastPullMode !== 'shell' && $device.pwa_standalone) {
		pullManage('#bbAppShell', '#bbAppShellMain');
		lastPullMode = 'shell';
	}

	$: if ($navigationInterface.navigationFull) {
		sideWidth = 230;
	} else {
		sideWidth = 51;
	}
	$: onMount(() => {
		if ($device.desktop) {
			deviceName = 'd';
		} else if ($device.mobile) {
			deviceName = 'm';
		} else {
			deviceName = 't';
		}

		if ($device.widthDebounced < breakPointNavNumber) {
			$navigationInterface.navigationFull = false;
		}
	});

	const navToggle = () => {
		if ($device.widthDebounced >= breakPointNavNumber) {
			$navigationInterface.navigationFull = !$navigationInterface.navigationFull;
			storage.setCookie('navexp', `${$navigationInterface.navigationFull ? '1' : ''}`, 60 * 60 * 24 * 30);
		} else {
			hoverNav = !hoverNav;
		}
	};

	const createScrollBar = (node: any) => {
		if (scrollBar) scrollBar.destroy();
		scrollBar = SmoothScrollbar.init(node, { alwaysShowTracks: false });

		return {
			destroy() {
				if (scrollBar) scrollBar.destroy();
			}
		};
	};
	// let hoverTmr: NodeJS.Timeout;
	$: if (navWrap) {
		createScrollBar(navWrap);
		navWrap.addEventListener('mouseenter', () => {
			hoverNav = $navigationInterface.navigationFull ? false : true;
		});
	}
	$: if ($navigationInterface.navigationFull) {
		hoverNav = false;
	}
	$: if ($device.widthDebounced < breakPointNavNumber) {
		$navigationInterface.navigationFull = false;
	} else {
		if (storage.getCookie('navexp') == true) {
			$navigationInterface.navigationFull = true;
		}
	}
</script>

{#if $device.desktop || (!$device.desktop && $device.pwa_standalone)}
	<div id="bbAppShell" class="bbAppShell flex flex-col">
		{#if !$device.desktop && $device.pwa_standalone}
			<PullToRefresh />
		{/if}
		<div id="bbAppShellI" class="bbAppShellI flex" class:flex-row={$device.desktop} class:flex-col={!$device.desktop} class:full-height={!$device.desktop}>
			{#if $permissions.isLoggedIn && $device.desktop && allowHeader}
				<div id="bbAppShellNav" class="hviewport relative flex flex-col overflow-visible" class:navFull={$navigationInterface.navigationFull} style="width: {sideWidth}px; min-width: {sideWidth}px;">
					<div class="bbLogoCont flex flex-1 items-center justify-start" on:click={() => goto('/')} role="button" tabindex="0" on:keyup={(e) => e.key === 'Enter' && goto('/')}>
						<img class="bbLogo c-p" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt={$themeData.domain.name} />
					</div>

					<div class="bbAppShellNavHeader bg-blur-gray flex items-center" class:ps-2={$navigationInterface.navigationFull} class:justify-center={!$navigationInterface.navigationFull}>
						<div
							class="hamWrap flex items-center justify-center"
							on:click={navToggle}
							on:keyup={(e) => e.key === 'Enter' && navToggle()}
							role="button"
							tabindex="0"
							style={sideWidth > 51 ? 'margin-left:1px' : ''}
						>
							<svg class="ham hamRotate ham1" viewBox="0 0 100 100" width={32}>
								<path
									class="line top"
									d="m 30,33 h 40 c 0,0 9.044436,-0.654587 9.044436,-8.508902 0,-7.854315 -8.024349,-11.958003 -14.89975,-10.85914 -6.875401,1.098863 -13.637059,4.171617 -13.637059,16.368042 v 40"
								/>
								<path class="line middle" d="m 30,50 h 40" />
								<path
									class="line bottom"
									d="m 30,67 h 40 c 12.796276,0 15.357889,-11.717785 15.357889,-26.851538 0,-15.133752 -4.786586,-27.274118 -16.667516,-27.274118 -11.88093,0 -18.499247,6.994427 -18.435284,17.125656 l 0.252538,40"
								/>
							</svg>
						</div>
					</div>
					{#if $device.desktop}
						<div bind:this={navWrap} class="navWrap relative flex flex-1">
							<Navigation bind:navigation bind:navigationFull={$navigationInterface.navigationFull} hoverNav={false} />
						</div>
					{/if}
				</div>
				{#if $device.desktop && hoverNav}
					<div class="navWrapFloat bg-blur b-r ss fixed flex flex-1">
						<Navigation bind:navigation bind:hoverNav floatingMode className="fs95" />
					</div>
				{/if}
			{/if}

			<app-shell-main
				bind:this={appShellMain}
				id="bbAppShellMain"
				on:scroll={(e) => (scrollingAllowed ? (($scrollY = e.target.scrollTop), ($route.scrollY = e.target.scrollTop)) : null)}
				class="relative {scrollingAllowed ? '' : 'flex flex-col'} pull-to-refresh-ios__main bba_content"
				class:allowScroll={scrollingAllowed}
				scroll-y
			>
				<div id="bbHeaderShell" class="{scrollingAllowed || !$device.desktop ? 'sticky-container' : 'relative'} flex flex-row">
					{#if $permissions.isLoggedIn && allowHeader}
						<Header />
					{:else if !$route.isSessionCreatingRoute && !$permissions.isLoggedIn && !$route.travelling && !$route.page?.startsWith('/(login)') && !$route.page?.startsWith('/(register)')}
						<HeaderSessionless />
					{/if}
				</div>
				<div
					id="bba"
					class="device_{deviceName} pull-to-refresh-ios relative flex flex-col opacity-0 {!scrollingAllowed && $device.desktop ? '!h-full' : ''} {$device.desktop ? '' : 'full-content-height'}"
					class:z2={$route.modalComponent.fullscreenModals === 0}
					class:pwa_sa={$device.pwa_standalone}
				>
					<slot data-sveltekit-noscroll />
				</div>
			</app-shell-main>
			{#if !$device.desktop && $device.pwa_standalone}
				<MobileBottomNavigation floating={scrollingAllowed} />
			{/if}
		</div>
	</div>
{:else}
	<div id="bbAppShellMobileNonPWA" class="flex w-full! flex-col">
		{#if $permissions.isLoggedIn && allowHeader}
			<Header />
		{:else if !$route.isSessionCreatingRoute && !$permissions.isLoggedIn && !$route.travelling && !$route.page?.startsWith('/(login)') && !$route.page?.startsWith('/(register)')}
			<HeaderSessionless />
		{/if}
		<slot data-sveltekit-noscroll />
	</div>
{/if}

<style>
	.bbAppShell {
		width: 100%;
		height: calc(var(--app-height) * 100);
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
	}
	#bbAppShellNav {
		background: rgb(251, 248, 249);
		background: -moz-linear-gradient(90deg, rgba(251, 248, 249, 1) 0%, rgba(248, 247, 252, 1) 100%);
		background: -webkit-linear-gradient(90deg, rgba(251, 248, 249, 1) 0%, rgba(248, 247, 252, 1) 100%);
		background: linear-gradient(90deg, rgba(251, 248, 249, 1) 0%, rgba(248, 247, 252, 1) 100%);
	}

	:global(html[data-theme='dark']) #bbAppShellNav {
		background: var(--bg-frame-alt);
	}

	#bbAppShellMain {
		flex: 1;
		width: 100%;
		height: calc(var(--app-height) * 100);
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
		overflow-y: auto !important;
		overflow-x: hidden !important;
		scrollbar-width: thin;
		overscroll-behavior: contain;
		-webkit-overflow-scrolling: touch !important;
	}
	#bbAppShellMain:not(.allowScroll) {
		overflow: hidden !important;
	}

	:global(html[data-theme='dark']) #bbAppShellMain {
		background-color: var(--bg-frame-alt);
	}

	:global(.sticky-container) {
		position: sticky;
		top: 0;
		z-index: 3;
	}

	.bbLogo {
		display: block;
		max-width: 46px;
		max-height: 25px;
	}

	.bbAppShellNavHeader {
		height: 45px;
		border-bottom: 1px solid var(--border-color);
	}

	.ham {
		cursor: pointer;
		-webkit-tap-highlight-color: transparent;
		transition: transform 400ms;
		-moz-user-select: none;
		-webkit-user-select: none;
		-ms-user-select: none;
		user-select: none;
	}
	.hamRotate.active {
		transform: rotate(45deg);
	}
	.hamRotate180.active {
		transform: rotate(180deg);
	}
	.line {
		fill: none;
		transition:
			stroke-dasharray 400ms,
			stroke-dashoffset 400ms;
		stroke: var(--text-color);
		stroke-width: 5.5;
		stroke-linecap: round;
	}
	.ham1 .top {
		stroke-dasharray: 40 139;
	}
	.ham1 .bottom {
		stroke-dasharray: 40 180;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.navWrap {
			min-width: 45px;
			border-right: 1px solid var(--border-color);
		}
		.navWrapFloat {
			height: 100%;
			width: 220px;
			top: 45px;
			padding: 0;
			z-index: 4;
		}
		:global(.navWrap .scroll-content, .navWrapFloat .scroll-content) {
			width: 100%;
		}

		.hamWrap {
			border-radius: var(--border-radius);
			transition: background-color 0.2s ease-in-out;
			max-height: calc(100% - 30px);
		}

		.bbLogoCont {
			width: 100px;
			position: absolute;
			z-index: 5;
			left: 50px;
			top: 0;
			height: 45px;
			outline: none !important;
			user-select: none !important;
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 992px) {
		#bbAppShellMobileNonPWA {
			height: -webkit-fill-available;
			min-height: 100dvh;
			position: relative;
			z-index: 1;
		}

		#bbAppShellMain {
			overscroll-behavior: auto !important;
		}
		#bbHeaderShell {
			top: 0;
			left: 0;
			right: 0;
			z-index: 3;
		}
		#bbAppShell {
			overflow: hidden !important;
			overscroll-behavior: none !important;
			touch-action: none !important;
			user-select: none !important;
		}
	}
</style>
