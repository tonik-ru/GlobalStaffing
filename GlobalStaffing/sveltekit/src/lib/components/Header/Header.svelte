<script lang="ts">
	import { Device, Search } from '$lib/services/elements';
	import { themeID, route } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import Data from '$lib/services/utilities/data';
	import Storage from '$lib/services/utilities/storage';
	import CompanySwitch from './CompanySwitch.svelte';
	import { scrollY } from '$lib/services/misc/window-stores/viewport';
	import Hamburger from './Hamburger.svelte';
	import {
		device,
		mobilesearch,
		src,
		runA11yKeyup,
		isProduction,
		assets,
		contentTheme
	} from '$lib/services/utilities/general';
	import Notifications from './Notifications.svelte';
	import Wizard from '../Payments/Wizard.svelte';
	import { onDestroy, onMount } from 'svelte';
	import { page } from '$app/stores';
	import { afterNavigate, goto } from '$app/navigation';
	import Announcements from './Announcements.svelte';
	import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
	import { reservedURLParameters } from '$lib/services/utilities/urls';

	export let wide = false;

	let data = new Data();
	let hamburgerActive = false;
	let ref, refHeader;

	let openWizard = false;
	let startingType = 0;

	const handleWizardOpen = (type: number) => {
		startingType = type;
		openWizard = true;
	};

	const headerInit = async () => {
		setTimeout(async () => {
			const storage = new Storage();

			if (!$route.params[reservedURLParameters.payment_wizard_key]) {
				openWizard = false;
			} else if (
				$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.pay ||
				$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.transfer ||
				$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.withdraw
			) {
				startingType = 0;
				if (
					$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.pay
				) {
					startingType = 1;
				} else if (
					$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.withdraw
				) {
					startingType = 2;
				}
				openWizard = true;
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
			openWizard &&
			$route.params[reservedURLParameters.payment_wizard_key] !=
				reservedURLParameters.payment_wizard_value.pay &&
			$route.params[reservedURLParameters.payment_wizard_key] !=
				reservedURLParameters.payment_wizard_value.transfer &&
			$route.params[reservedURLParameters.payment_wizard_key] !=
				reservedURLParameters.payment_wizard_value.withdraw
		) {
			openWizard = false;
		} else if (
			(!openWizard &&
				$route.params[reservedURLParameters.payment_wizard_key] ==
					reservedURLParameters.payment_wizard_value.pay) ||
			$route.params[reservedURLParameters.payment_wizard_key] ==
				reservedURLParameters.payment_wizard_value.transfer ||
			$route.params[reservedURLParameters.payment_wizard_key] ==
				reservedURLParameters.payment_wizard_value.withdraw
		) {
			openWizard = true;
			startingType = 0;
			if (
				$route.params[reservedURLParameters.payment_wizard_key] ==
				reservedURLParameters.payment_wizard_value.pay
			) {
				startingType = 1;
			} else if (
				$route.params[reservedURLParameters.payment_wizard_key] ==
				reservedURLParameters.payment_wizard_value.withdraw
			) {
				startingType = 2;
			}
		}
		hamburgerActive = false;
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

<div
	id="bbHeader"
	class="container-fluid p0 w100 {$route.isDashboard && $device.mobile ? 'bbH_dash' : ''}"
	bind:this={ref}
>
	{#if $permissions.isLoggedIn}
		<Notifications />
	{/if}
	{#if $permissions.isLoggedIn}
		{#if $device.desktop && $scrollY > 90}
			<div class="hdrPh w100 p-r z1" />
		{/if}
		{#if !$device.mobile}
			<header
				class="w100 {$mobilesearch.search ? '' : 'd-flex'} ai-c bg-blur {$scrollY < 90 ||
				!$device.desktop
					? 'p-r'
					: 'p-f sticky'} {hamburgerActive ? 'hamActive' : ''}"
				bind:this={refHeader}
			>
				{#if $mobilesearch.search}
					<Search
						autoFocus
						element={$mobilesearch.searchParent}
						child={$mobilesearch.searchChild}
						className="mx-3"
					/>
				{:else}
					<Device type="desktop,tablet">
						<div class="flex-1 ai-c jc-s d-flex">
							<img
								class="bbLogo c-p"
								class:flex-shrink-0={wide}
								class:me-4={wide}
								on:click={() => goto('/')}
								on:keyup
								src={`${contentTheme}/${$themeID}/logo-icon.svg`}
								alt="logo"
								style="margin-left:15px;"
							/>
						</div>
					</Device>
					<div class={!wide ? 'container' : 'container-fluid'}>
						<div class="d-flex jc-s gap-2 p-r">
							<Hamburger
								className="flex-shrink-0 align-self-center {wide ? 'ms-2' : ''}"
								bind:hamburgerActive
								bind:passFunction
							/>
							<Device type="desktop">
								<div class="bbMenu d-flex gap-4 p-r ai-c">
									<!-- MENUS-->
									<a href="/" class:active={$page.url.pathname === '/'}>Dashboard</a>
									{#if $permissions.activity}
										<a href="/activity" class:active={$page.url.pathname.includes('/activity')}
											>Activity</a
										>
									{/if}

									{#if $permissions.pay}
										<span
											class="link"
											role="button"
											tabindex="0"
											on:keyup={handleKeyUp(1)}
											on:click={() => handleWizardOpen(1)}>Pay</span
										>
									{/if}

									{#if $permissions.transfer}
										<span
											class="link"
											role="button"
											tabindex="0"
											on:keyup={handleKeyUp(0)}
											on:click={() => handleWizardOpen(0)}>Transfer</span
										>
									{/if}

									{#if $permissions.invoices}
										<a href="/invoices" class:active={$page.url.pathname.includes('/invoices')}
											>Request Payment</a
										>
									{/if}

									<!-- {#if $permissions.NFTView || $permissions.NFTEdit}
										<span class="link" role="button" tabindex="0" on:keyup={handleKeyUp2('/mining')} on:click={() => goto('/mining')}>Mining</span>
									{/if} -->
									{#if $permissions.clients || $permissions.compliance || $permissions.NFTView || $permissions.NFTEdit}
										<span
											class="link"
											class:active={$page.url.pathname.includes('/backoffice')}
											role="button"
											tabindex="0"
											on:keyup={handleKeyUp2('/backoffice')}
											on:click={() => goto('/backoffice')}
										>
											Backoffice
										</span>
									{/if}

									<!-- {#if $menus['New Customer'] || $menus['Compliance'] || $menus['Reserves'] || $menus['Exchanges'] || $menus['Blocked IPs'] || $menus['Reports'] || $menus['Cashflow']}
											<span class="link" use:subMenu class:active={showSubMenu && subID == 'backoffice'} data-id="backoffice">Backoffice</span>
										{/if} -->

									<!-- SUB MENUS-->
									<!-- {#if showSubMenu}
											<div
												use:subMenuEnter
												in:fly={{ y: 30, duration: 300, easing: quintOut }}
												on:mouseenter={subMenuEnter}
												on:mouseleave={subMenuLeave}
												class="bbSubMenu b-r bg-white shadow-menu p20 p-a z5 wfc align-self-start"
												style="left:{subPositionLeft}px">

												{#if subID == 'backoffice'}
													<div class="row g-5">
														<div class="col-6">
															<Label text="System" />
															{#if $menus['New Customer']}
																<a href={$menus['New Customer']} class="pl0">New Customer</a>
															{/if}
															{#if $menus['Compliance']}
																<a href={$menus['Compliance']} class="pl0">Compliance</a>
															{/if}
															{#if $menus['Reserves']}
																<a href={$menus['Reserves']} class="pl0">Reserves</a>
															{/if}
															{#if $menus['Exchanges']}
																<a href={$menus['Exchanges']} class="pl0">Exchanges</a>
															{/if}
															{#if $menus['Blocked IPs']}
																<a href={$menus['Blocked IPs']} class="pl0">Blocked IPs</a>
															{/if}
															{#if $menus['Reports']}
																<a href={$menus['Reports']} class="pl0">Reports</a>
															{/if}
														</div>
														{#if $menus['Cashflow']}
															<div class="col-6">
																<Label text="Operation" />
																{#if $menus['Cashflow']}
																	<a href={$menus['Cashflow']} class="pl0">Cashflow</a>
																{/if}
															</div>
														{/if}
													</div>
												{/if}
											</div>
										{/if} -->
								</div>
							</Device>
							<Device type="mobile">
								<div class="flex-1 ai-c jc-c d-flex" on:keyup on:click={() => goto('/')}>
									<img
										class="bbLogo"
										src={`${contentTheme}/${$themeID}/logo-icon.svg`}
										alt="logo"
									/>
								</div>
							</Device>
							<Device type="desktop,tablet">
								<div class="ms-auto d-flex flex-row gap-3 ai-c jc-e">
									<div>
										<Announcements />
									</div>
									<div>
										<CompanySwitch deviceType={$device} />
									</div>
								</div>
							</Device>
							<!-- <Device type="desktop">
                    </Device> -->
						</div>
					</div>
				{/if}
				<div class="flex-1" />
			</header>
		{:else}
			<div class="hdr_ham_title w100 d-flex ai-c jc-c p-r">
				<div class="p-a l-l hdr_ham_tb d-flex ai-c jc-c">
					<Hamburger
						className="flex-shrink-0 align-self-center z5"
						bind:hamburgerActive
						bind:passFunction
					/>
				</div>
				<div class="pageName t-6 fs110 d-flex ai-c jc-c">{$page.data.title}</div>
				{#if $route.isDashboard}
					<div class="p-a l-r hdr_announce_tb d-flex ai-c jc-c">
						<Announcements />
					</div>
				{/if}
			</div>
		{/if}
	{/if}
</div>

{#if isMounted && openWizard}
	<Wizard bind:open={openWizard} bind:startingType bind:openParams={$route.params} />
{/if}

<style>
	#bbHeader header {
		border-bottom: 1px solid var(--border-color-light);
		padding: 12px 0;
		z-index: 4;
		transition: padding 0.3s ease;
		height: 65px;
	}
	#bbHeader header.sticky {
		padding: 5px 0;
		height: auto;
		top: 0;
	}
	#bbHeader header.hamActive {
		z-index: 7 !important;
	}
	.hdrPh {
		height: 65px;
	}
	.bbLogo {
		display: block;
		max-width: 50px;
		max-height: 28px;
		width: 100%;
	}
	#bbHeader header.sticky .bbLogo {
		max-height: 26px;
	}

	:global(body.ham .topNotice) {
		display: none !important;
	}

	.bbMenu a,
	.bbMenu span.link {
		font-weight: 600;
		color: var(--text-color);
		text-decoration: none !important;
		white-space: nowrap;
		word-break: keep-all;
	}
	.bbMenu > a,
	.bbMenu > span.link {
		font-size: 14px;
		position: relative;
	}
	.bbMenu > a[data-id],
	.bbMenu > span.link[data-id] {
		margin-right: 25px;
	}
	.bbMenu > a[data-id]:after,
	.bbMenu > span.link[data-id]:after {
		content: '';
		position: absolute;
		top: calc(50% - 3px);
		right: -22px;
		display: block;
		width: 12px;
		height: 7px;
		transition: all 0.2s ease;
		background-color: var(--text-color);
		-webkit-mask-image: url(/assets/content/icons/arrow-down.svg);
		mask-image: url(/assets/content/icons/arrow-down.svg);
		mask-repeat: no-repeat;
		-webkit-mask-repeat: no-repeat;
	}
	.bbMenu > a[data-id]:hover:after,
	.bbMenu > a[data-id].active:after,
	.bbMenu > span.link[data-id]:hover:after,
	.bbMenu > span.link[data-id].active:after {
		background-color: var(--link-color);
		transform: rotate(180deg);
	}
	#bbHeader header.sticky .bbMenu > a,
	#bbHeader header.sticky .bbMenu > span.link {
		font-size: 14px;
	}
	.bbMenu a:hover,
	.bbMenu a.active,
	.bbMenu span.link:hover,
	.bbMenu span.link.active {
		color: var(--link-color);
	}

	.bbSubMenu {
		margin-top: 40px;
		transition: left 0.15s ease;
		min-width: 250px;
	}
	.bbSubMenu a,
	.bbSubMenu span.link {
		display: block;
		padding: 5px;
		white-space: nowrap;
		word-break: keep-all;
	}

	.pageName {
		text-transform: capitalize;
	}

	/* ==========================================================================
	MOBILE ONLY
	========================================================================== */
	@media (max-width: 767px) {
	}

	/* ==========================================================================
	MOBILE  AND TABLET ONLY
	========================================================================== */
	@media only screen and (max-width: 991px) {
		#bbHeader.bbH_dash {
			background: var(--bg-panels);
		}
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
