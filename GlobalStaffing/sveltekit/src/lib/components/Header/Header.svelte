<script context="module" lang="ts">
	import { tempStore } from './services';
	export const handleWizardOpen = (type: number) => {
		tempStore.set({
			openWizard: true,
			startingType: type
		});
	};
</script>

<script lang="ts">
	import { themeID, route, themeData } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import Data from '$lib/services/utilities/data';
	import Storage from '$lib/services/utilities/storage';
	import CompanySwitch from './CompanySwitch.svelte';
	import { scrollY } from '$lib/services/misc/window-stores/viewport';
	import Hamburger from './Hamburger.svelte';
	import { device, src, runA11yKeyup, isProduction, assets, contentTheme } from '$lib/services/utilities/general';
	import Notifications from './Notifications.svelte';
	import Wizard from '../Payments/Wizard.svelte';
	import { onDestroy, onMount } from 'svelte';
	import { page } from '$app/stores';
	import { afterNavigate, goto } from '$app/navigation';
	import Announcements from './Announcements.svelte';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { reservedURLParameters } from '$lib/services/utilities/urls';
	import { accountActivity } from '../Dashboard/services';
	import { navigationInterface, Navigation } from './services';

	export let wide = true;

	let data = new Data();
	let hamburgerActive = false;
	let ref, refHeader;

	// $: openWizard = $tempStore.openWizard;
	// $: startingType = $tempStore.startingType;

	const headerInit = async () => {
		const storage = new Storage();
		navigationInterface.set(new Navigation());
		$navigationInterface.generalMenus.active = storage.getCookie('generalMenus') === 'true' ? true : storage.getCookie('generalMenus') === null ? true : false;
		$navigationInterface.backofficeMenus.active = storage.getCookie('backofficeMenus') === 'true';
		$navigationInterface.settingsMenus.active = storage.getCookie('settingsMenus') === 'true';

		setTimeout(async () => {
			

			if (!$route.params[reservedURLParameters.payment_wizard_key]) {
				$tempStore.openWizard = false;
			} else if (
				$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay ||
				$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer ||
				$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw
			) {
				$tempStore.startingType = 0;
				if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) {
					$tempStore.startingType = 1;
				} else if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw) {
					$tempStore.startingType = 2;
				}

				$tempStore.openWizard = true;
			}
		}, 10);
	};

	let showSubMenu = false;
	let inSubMenu = false;
	let subID;
	let subPositionLeft = 0;
	let subTmr: NodeJS.Timeout;
	const subMenu = (el: any) => {
		el.onmouseover = () => {
			clearTimeout(subTmr);
			subID = el.dataset.id;
			subPositionLeft = el.offsetLeft;
			showSubMenu = true;
			inSubMenu = false;
		};
		el.onmouseout = (event: any) => {
			clearTimeout(subTmr);
			subTmr = setTimeout(() => {
				showSubMenu = false;
			}, 150);
		};
	};
	const subMenuEnter = (el: any) => {
		clearTimeout(subTmr);
		inSubMenu = true;
	};

	const subMenuLeave = (el: any) => {
		clearTimeout(subTmr);
		subTmr = setTimeout(() => {
			inSubMenu = false;
			showSubMenu = false;
		}, 300);
	};

	let thdr = document.getElementById('thdr');
	if (thdr) thdr.remove();

	let passFunction: any = '';

	$: {
		if ($page.route.id === '/(dashboard)') {
			$route.isDashboard = true;
		} else {
			$route.isDashboard = false;
		}
		updateStatusBarColor();
		// if ($route.isDashboard) pageTitle = ''; //  || ($activeRoute.leaf.node.name.toLowerCase() == 'index' && !routeName)

		if (passFunction) {
			if (passFunction == 'wizard-0') {
				handleWizardOpen(0);
			} else if (passFunction == 'wizard-1') {
				handleWizardOpen(1);
			}
			hamburgerActive = false;
			passFunction = '';
		}
	}

	afterNavigate(async () => {
		if (
			$tempStore.openWizard &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.pay &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.transfer &&
			$route.params[reservedURLParameters.payment_wizard_key] != reservedURLParameters.payment_wizard_value.withdraw
		) {
			$tempStore.openWizard = false;
		} else if (
			(!$tempStore.openWizard && $route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) ||
			$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer ||
			$route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw
		) {
			$tempStore.openWizard = true;
			$tempStore.startingType = 0;
			if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) {
				$tempStore.startingType = 1;
			} else if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.withdraw) {
				$tempStore.startingType = 2;
			}
		}
		// hamburgerActive = false;
	});

	let isMounted = false;
	onMount(async () => {
		if (!location.pathname.toLowerCase().startsWith('/login')) {
			await headerInit();
		}
		isMounted = true;
	});

	onDestroy(() => {});

	const handleKeyUp = (type: number) => (e: any) => {
		runA11yKeyup(e, handleWizardOpen, type);
	};

	const handleKeyUp2 = (path: string) => (e: any) => {
		runA11yKeyup(e, goto, path);
	};
</script>

<!-- {$device.mobile ? 'mobile' : $device.desktop ? 'desktop' : 'tablet'}
{$viewportSize.width} -->
<div id="bbHeader" class="d-flex wide w100 device-top-padding {$device.desktop ? 'bg-blur-gray' : 'bg-blur'}" class:dashboard={$route.isDashboard} bind:this={ref}>
	{#if $permissions.isLoggedIn}
		{#if $device.desktop && $scrollY > 1}
			<div class="hdrPh w100 p-r z1"></div>
		{/if}
		{#if $device.desktop}
			<header class="w100 d-flex ai-c flex-1" bind:this={refHeader}>
				<div class="ms-auto d-flex flex-row gap-3" style="height:100%;">
					<div class="d-flex ai-c">
						<Announcements />
					</div>

					<div class="bl-1 ps-2">
						<CompanySwitch deviceType={$device} />
					</div>
				</div>
			</header>
		{:else}
			<div class="hdr_ham_title w100 d-flex ai-c jc-c p-r">
				<div class="p-a l-l hdr_ham_tb d-flex ai-c jc-c">
					<Hamburger className="flex-shrink-0 align-self-center z5" bind:hamburgerActive bind:passFunction />
				</div>
				{#if $page.data.title}
					<div class="pageName t-6 fs110 d-flex ai-c jc-c">{$page.data.title}</div>
				{/if}
				{#if $route.isDashboard}
					<div class="p-a l-r hdr_announce_tb d-flex ai-c jc-c">
						<Announcements />
					</div>
				{/if}
			</div>
		{/if}
	{/if}
</div>

{#if isMounted && $tempStore.openWizard}
	<Wizard bind:open={$tempStore.openWizard} bind:startingType={$tempStore.startingType} bind:openParams={$route.params} />
{/if}

<style>
	:global(body.ham .topNotice) {
		display: none !important;
	}
	.pageName {
		text-transform: capitalize;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		#bbHeader {
			min-height: 45px;
			z-index: 3;
			border-bottom: 1px solid var(--border-color);
			width: 100%;
		}
	}

	/* ==========================================================================
	MOBILE ONLY
	========================================================================== */
	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
	}

	/* ==========================================================================
	MOBILE  AND TABLET ONLY
	========================================================================== */
	@media only screen and (max-width: 991px) {
		/* #bbHeader.dashboard {
			background: var(--bg-panels);
		} */
		#bbHeader {
			min-height: 4rem;
		}
		.hdr_ham_title {
			height: 4rem;
		}
		.hdr_ham_tb,
		.hdr_announce_tb {
			width: 4rem;
			height: 4rem;
		}

		#bbHeader header {
			min-height: 0;
		}
		:global(#thdr) {
			height: 0;
		}
		:global(body.sheetOpen #bbHeader header) {
			z-index: 4 !important;
		}

		:global(body.dashboard .pageName) {
			display: none !important;
		}
		:global(body.dashboard .hdr_ham_title) {
			padding-top: 0 !important;
		}
	}
</style>
