<script lang="ts">
	import { onMount } from 'svelte';
	import { device, src, runA11yKeyup, isProduction, assets, contentTheme } from '$lib/services/utilities/general';
	import { themeID, route, themeData } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Button, Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import { onBSClose, onBSOpen } from '$lib/components/modals/BSHandler.svelte';
	import pullToRefresh from 'mobile-pull-to-refresh';
	import ptrAnimatesIos from 'mobile-pull-to-refresh/dist/styles/ios/animates';
	import ReloadPrompt, { externalUpdatePWA } from '../../../src/ReloadPrompt.svelte';
	import Header from '$lib/components/Header/Header.svelte';
	import Navigation from '$lib/components/Header/Navigation.svelte';
	import Hamburger from '$lib/components/Header/Hamburger.svelte';
	import Storage from '$lib/services/utilities/storage';
	import SmoothScrollbar from 'smooth-scrollbar';
	import { navigationInterface } from '$lib/components/Header/services';
	import { page } from '$app/stores';

	export let allowScroll = true;
	export let allowHeader = true;

	const storage = new Storage();
	let deviceName = 'd';
	let pull: any = undefined;
	$: sideWidth = 250;
	$navigationInterface.navigationFull = storage.getCookie('navexp') ? true : false;
	$: hoverNav = false;
	let navWrap: HTMLDivElement;
	let navigation: HTMLDivElement;
	let scrollBar: any;
	$: if ($navigationInterface.navigationFull) {
		sideWidth = 230;
		// $navigationInterface.navigationFull = true;
	} else {
		sideWidth = 51;
		// $navigationInterface.navigationFull = false;
	}
	$: onMount(() => {
		if ($device.desktop) {
			deviceName = 'd';
		} else if ($device.mobile) {
			deviceName = 'm';
		} else {
			deviceName = 't';
		}
	});

	// Custom animation with dead zone
	const customAnimates = {
		pulling: (d, opts) => {
			// Only show movement after 20px threshold
			const adjustedDistance = d <= 30 ? 0 : d - 30;
			// Use the original animation with adjusted distance
			return ptrAnimatesIos.pulling(adjustedDistance, opts);
		},
		refreshing: ptrAnimatesIos.refreshing,
		aborting: ptrAnimatesIos.aborting,
		restoring: ptrAnimatesIos.restoring
	};

	const pullManage = (node) => {
		try {
			if ($device.desktop) return;

			pull = pullToRefresh({
				container: document.querySelector('#bbAppShell'),
				animates: customAnimates,
				scrollable: document.querySelector('#bbAppShellMain'),
				threshold: 300,

				refresh() {
					return new Promise(async (resolve) => {
						await externalUpdatePWA();
						window.location.reload();
					});
				}
			});
		} catch (error) {
			console.error(error);
		}
	};

	onBSClose(() => {
		pullManage(null);
	});
	onBSOpen(() => {
		if (pull) {
			pull();
		}
	});

	const navToggle = () => {
		$navigationInterface.navigationFull = !$navigationInterface.navigationFull;
		storage.setCookie('navexp', `${$navigationInterface.navigationFull ? '1' : ''}`, 60 * 60 * 24 * 30);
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

	const resetScrollBar = () => {
		if (scrollBar) {
			scrollBar.scrollTop = 0;
			scrollBar.update();
		}
	};

	let hoverTmr: NodeJS.Timeout;
	$: if (navWrap) {
		createScrollBar(navWrap);
		navWrap.addEventListener('mouseenter', () => {
			hoverNav = $navigationInterface.navigationFull ? false : true;
		});
	}
	$: if ($navigationInterface.navigationFull) {
		hoverNav = false;
	}
	$: if ($device.width < 1100) {
		$navigationInterface.navigationFull = false;
	} else {
		if (storage.getCookie('navexp') == true) {
			$navigationInterface.navigationFull = true;
		}
	}
</script>

<div id="bbAppShell" class="bbAppShell d-flex flex-column">
	<div class="pull-spinner pull-to-refresh-ios__spinner">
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

	<div id="bbAppShellI" class="bbAppShellI d-flex" class:flex-row={$device.desktop} class:flex-column={!$device.desktop} class:full-height={!$device.desktop}>
		{#if $permissions.isLoggedIn && $device.desktop && allowHeader}
			<div id="bbAppShellNav" class="d-flex flex-column hviewport overflow-visible position-relative" class:navFull={$navigationInterface.navigationFull} style="width: {sideWidth}px; min-width: {sideWidth}px;">
				<!-- {#if navigationFull} -->
				<div class="bbLogoCont flex-1 ai-c jc-s d-flex" on:click={() => goto('/')} role="button" tabindex="0" on:keyup={() => goto('/')}>
					<img class="bbLogo c-p" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt={$themeData.domain.name} />
				</div>
				<!-- {/if} -->

				<div class="bbAppShellNavHeader bg-blur-gray d-flex ai-c" class:ps-2={$navigationInterface.navigationFull} class:jc-c={!$navigationInterface.navigationFull}>
					<div class="hamWrap d-flex ai-c jc-c" on:click={navToggle} on:keyup={navToggle} role="button" tabindex="0" style={sideWidth > 51 ? 'margin-left:1px' : ''}>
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
					<div bind:this={navWrap} class="d-flex navWrap flex-1 position-relative">
						<Navigation bind:navigation={navigation} bind:navigationFull={$navigationInterface.navigationFull} hoverNav={false} />
					</div>
				{/if}
			</div>
			{#if $device.desktop && hoverNav}
				<div class="d-flex navWrapFloat bg-blur b-r flex-1 position-fixed ss">
					<Navigation bind:navigation={navigation} bind:hoverNav floatingMode className="fs95" />
				</div>
			{/if}
		{/if}

		<app-shell-main id="bbAppShellMain" class="position-relative {allowScroll ? '' : 'd-flex flex-column'} pull-to-refresh-ios__main bba_content" class:allowScroll use:pullManage scroll-y>
			{#if $permissions.isLoggedIn && allowHeader}
				<div id="bbHeaderShell" class="{allowScroll || !$device.desktop ? 'sticky-container' : 'position-relative'} d-flex flex-row">
					<Header />
				</div>
			{/if}
			<div
				id="bba"
				class="device_{deviceName} d-flex flex-column opacity-0 pull-to-refresh-ios p-r {!allowScroll ? 'h-100' : ''} {$device.desktop ? '' : 'full-content-height'}"
				class:z2={$route.modalComponent.fullscreenModals === 0}
				class:pwa_sa={$device.pwa_standalone}
			>
				<slot data-sveltekit-noscroll />
				<!-- <bba-content use:pullManage scroll-y class="pull-to-refresh-ios__main bba_content">
				</bba-content> -->
			</div>
		</app-shell-main>
	</div>
</div>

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
		background: var(--bg-frame);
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
	}
	#bbAppShellMain:not(.allowScroll) {
		overflow: hidden !important;
	}

	:global(html[data-theme='dark']) #bbAppShellMain {
		background-color: var(--bg-frame);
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

	.pull-spinner {
		position: fixed;
		z-index: 1000;
		top: 6%;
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
		#bbAppShellNav.navFull {
			/* border-right: 1px solid var(--border-color); */
		}

		.hamWrap {
			border-radius: var(--border-radius);
			transition: background-color 0.2s ease-in-out;
		}
		.hamWrap:hover {
			background-color: var(--bg-default);
		}

		.bbLogoCont {
			width: 100px;
			position: absolute;
			z-index: 5;
			left: 50px;
			top: 0;
			height: 45px;
		}
	}

	/* MOBILE ONLY */
	@media (max-width: 991px) {
		#bbHeaderShell {
			top:0;
			left:0;
			right:0;
			z-index:3;
		}
	}
</style>
