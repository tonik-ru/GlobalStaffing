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
	import { onDestroy, onMount } from 'svelte';
	import { page } from '$app/stores';
	import { afterNavigate, goto } from '$app/navigation';
	import Announcements from './Announcements.svelte';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { reservedURLParameters } from '$lib/services/utilities/urls';
	import { accountActivity } from '../Dashboard/services';
	import { navigationInterface, Navigation } from './services';
	import { fly } from 'svelte/transition';
	import Button from '$lib/components/elements/Button.svelte';

	export let wide = true;

	let data = new Data();
	let hamburgerActive = false;
	let ref, refHeader;

	const headerInit = async () => {
		const storage = new Storage();
		navigationInterface.set(new Navigation());
		$navigationInterface.generalMenus.active = storage.getCookie('generalMenus') === 'true' ? true : storage.getCookie('generalMenus') === null ? true : false;
		$navigationInterface.backofficeMenus.active = storage.getCookie('backofficeMenus') === 'true';
		$navigationInterface.settingsMenus.active = storage.getCookie('settingsMenus') === 'true';
		$navigationInterface.miningMenus.active = storage.getCookie('miningMenus') === 'true';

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
	});

	let isMounted = false;
	onMount(async () => {
		if (!location.pathname.toLowerCase().startsWith('/login')) {
			await headerInit();
		}
		isMounted = true;
	});

	onDestroy(() => {});
</script>

<!-- {$device.mobile ? 'mobile' : $device.desktop ? 'desktop' : 'tablet'}
{$viewportSize.width} -->
<div
	id="bbHeader"
	class="wide flex w-full! {$device.desktop ? 'bg-blur-gray' : $route.isDashboard ? 'bg-none' : 'bg-blur'} safe-area-top"
	class:hidden={!$device.desktop && (($route.isDashboard && $device.pwa_standalone) || !$route.mobile.header)}
	class:dashboard={$route.isDashboard}
	bind:this={ref}
>
	{#if $permissions.isLoggedIn}
		{#if $device.desktop && $scrollY > 1}
			<div class="hdrPh z1 relative w-full!"></div>
		{/if}
		{#if $device.desktop}
			<header class="flex w-full! flex-1 items-center" bind:this={refHeader}>
				<div class="ms-auto flex flex-row gap-6" style="height:100%;">
					<div class="flex items-center">
						<Announcements />
					</div>

					<div class="bl-1 ps-2">
						<CompanySwitch deviceType={$device} />
					</div>
				</div>
			</header>
		{:else if (!$page.data.isDashboard && $device.pwa_standalone) || !$device.pwa_standalone}
			<div class="hdr_ham_title relative flex w-full! items-center justify-center">
				<div class="l-l hdr_ham_tb absolute flex items-center justify-center">
					{#if $route.data?.mobileUI?.headerBackButton && typeof $route.data.mobileUI.headerBackButton === 'function'}
						<div in:fly={{ y: -20, delay: 50 }} class="flex items-center justify-center">
							<Button size="xs" kind="transparent" className="" icon="arrow-left" onClick={$route.data.mobileUI.headerBackButton} />
						</div>
					{:else if !$device.pwa_standalone}
						<Hamburger className="flex-shrink-0 self-center z5" bind:hamburgerActive bind:passFunction />
					{/if}
				</div>

				{#if $page.data.isDashboard && !$device.pwa_standalone}
					<div class="">
						<img class="bbLogo c-p" height="25" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt={$themeData.domain.name} />
					</div>
				{:else if $route.data.title}
					<div in:fly={{ y: 20 }} class="pageName t-6 fs110 flex items-center justify-center">{$route.data.title}</div>
				{:else if $page.data.title}
					<div class="pageName t-6 fs110 flex items-center justify-center">{$page.data.title}</div>
				{/if}
				{#if $route.isDashboard}
					<div class="l-r hdr_announce_tb absolute flex items-center justify-center">
						<Announcements />
					</div>
				{:else if $route.data.actionMobile}
					<div class="l-r hdr_announce_tb absolute flex items-center justify-center">
						{#each $route.data.actionMobile as action}
							<Button size="xs" kind="transparent" className="text-primary w-full! h-full!" icon={action.icon ?? 'add-plus'} iconSize={18} onClick={action.callback} />
						{/each}
					</div>
				{/if}
			</div>
		{/if}
	{/if}
</div>
{#if !$device.desktop && ($route.isDashboard || !$route.mobile.header)}
	<div class="safe-area-top flex w-full! items-center justify-center"></div>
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
	@media (max-width: 992px) {
	}

	/* ==========================================================================
	MOBILE  AND TABLET ONLY
	========================================================================== */
	@media only screen and (max-width: 992px) {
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
