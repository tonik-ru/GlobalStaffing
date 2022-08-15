<script lang="ts">
	import { Label, Device, Search, Boundary } from '../../services/elements';
	import { themeID, accountInformation, documentTitle, menus } from '../../services/utilities/stores';
	import Data from '../../services/utilities/data';
	import Storage from '../../services/utilities/storage';
	import CompanySwitch from './CompanySwitch.svelte';
	import Hamburger from './Hamburger.svelte';
	import { fly } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
	import { device, mobilesearch, src, isProduction } from '../../services/utilities/general';
	import Notifications from './Notifications.svelte';
	import Wizard from '../Payments/Wizard.svelte';
	import { onDestroy } from 'svelte';

	let data = new Data();
	let hamburgerActive = false;

	let openWizard = false;
	let startingType = 0;

	const handleWizardOpen = (type) => {
		startingType = type;
		openWizard = true;
	};

	const headerInit = async () => {
		$menus = await data.get('bbMenus');
		if ($accountInformation.isLoggedIn && (!$menus || ($menus && !$menus['Accounts']))) {
			$menus = await data.download('sessionSettings', { menu: true }, { storageName: 'bbMenus', scope: 'headerMenu' });
		}

		setTimeout(() => {
			const storage = new Storage();
			const bbHdr = document.getElementById('bbHeader');
			if (bbHdr) {
				const html = bbHdr.outerHTML.toString();
				storage.set('bbHdr', encodeURI(html));
			}
		}, 10);
	};

	if (!location.pathname.toLowerCase().startsWith('/login')) {
		headerInit();
	}

	let scrollY = 0;
	let showSubMenu = false;
	let inSubMenu = false;
	let subID;
	let subPositionLeft = 0;
	let subTmr;
	const subMenu = (el) => {
		el.onmouseover = () => {
			clearTimeout(subTmr);
			subID = el.dataset.id;
			subPositionLeft = el.offsetLeft;
			showSubMenu = true;
			inSubMenu = false;
		};
		el.onmouseout = (event) => {
			clearTimeout(subTmr);
			subTmr = setTimeout(() => {
				showSubMenu = false;
			}, 150);
		};
	};
	const subMenuEnter = (el) => {
		clearTimeout(subTmr);
		inSubMenu = true;
	};

	const subMenuLeave = (el) => {
		clearTimeout(subTmr);
		subTmr = setTimeout(() => {
			inSubMenu = false;
			showSubMenu = false;
		}, 300);
	};

	let thdr = document.getElementById('thdr');
	if (thdr) thdr.remove();

	/* HELLO BAR CASE
  todo:
  if ($accountInformation.systemState == 3) => show hello bar error saying their account is view only // aka annoying error

  */
	let pageTitle = '';

	const documentTitleUnsubscribe = documentTitle.subscribe((value) => {
		pageTitle = value;
	});

	$: pageTitle = document.title ? document.title.split('-')[0].trim() : '';

	// passFunction TEMPORARY
	let passFunction = '';
	$: if (passFunction) {
		if (passFunction == 'wizard-0') {
			handleWizardOpen(0);
		} else if (passFunction == 'wizard-1') {
			handleWizardOpen(1);
		}
		hamburgerActive = false;
		passFunction = '';
	}

	onDestroy(() => {
		documentTitleUnsubscribe();
	});
</script>

<div id="bbHeader" class="container-fluid p0 m0 w100">
	{#if $accountInformation.isLoggedIn}
		<Boundary silent onError={console.error}>
			<Notifications />
		</Boundary>
	{/if}

	{#if $menus && $accountInformation.isLoggedIn}
		{#if scrollY > 90}
			<div class="hdrPh w100 p-r z1" />
		{/if}
		{#if $device.desktop}
			<header class="w100 {$mobilesearch.search ? '' : 'd-flex'} align-items-center bg-blur {scrollY < 90 || !$device.desktop ? 'p-r' : 'p-f sticky'} {hamburgerActive ? 'hamActive' : ''}">
				<Boundary silent onError={console.error}>
					{#if $mobilesearch.search}
						<Search autoFocus element={$mobilesearch.searchParent} child={$mobilesearch.searchChild} className="mx-3" />
					{:else}
						<Device type="desktop">
							<div class="flex-1 align-items-center justify-content-start d-flex">
								<img class="bbLogo c-p" on:click={() => window.location.replace('/')} src="{src}/contenttheme/{$themeID}/logo-icon.svg" alt="logo" style="margin-left:15px;" />
							</div>
						</Device>
						<div class="container">
							<div class="d-flex justify-content-start gap-2 p-r">
								<Hamburger className="flex-shrink-0 align-self-center" bind:hamburgerActive menus={$menus} bind:passFunction />
								<Device type="desktop">
									<div class="bbMenu d-flex gap-4 p-r align-items-center">
										<!-- MENUS-->
										<a href="/wallets">Dashboard</a>

										{#if $menus['Transaction']}
											<a href="/transactions">Activity</a>
										{/if}

										<!-- {#if !isProduction || $accountInformation.uid == 14 || $accountInformation.uid == 15 || $accountInformation.uid == 37 || $accountInformation.uid == 167}
											<span class="link" on:click={()=>handleWizardOpen(0)}>Wizard</span>
										{/if} -->

										{#if $menus['Pay Bills'] || $menus['Transfer Funds'] || $menus['Invoices'] || $menus['Withdraw To Bank'] || $menus['Send Wire Transfer']}
											<span class="link" use:subMenu class:active={showSubMenu && subID == 'payments'} data-id="payments">Payments</span>
										{/if}
										<!-- {#if menus["Onetime Deposit"]}
                            <a href="{menus["Onetime Deposit"]}">Deposit</a>
                        {/if} -->
										<!-- {#if menus["Recipients"]}
                            <a href="{menus["Recipients"]}">Recipients</a>
                        {/if} -->
										<!-- {#if menus["Accounts"]}
                            <a href="{menus["Accounts"]}">Accounts</a>
                        {/if} -->
										<!-- {#if menus["Gift Cards"]}
                            <a href="{menus["Gift Cards"]}">Gift Cards</a>
                            {/if} -->

										{#if $menus['NFT Assets'] && $accountInformation.cid == 195}
											<span class="link" on:click={() => location.replace('/wattum')}>Wattum</span>
										{/if}

										{#if $menus['New Customer'] || $menus['Compliance'] || $menus['Reserves'] || $menus['Exchanges'] || $menus['Blocked IPs'] || $menus['Reports'] || $menus['Cashflow']}
											<span class="link" use:subMenu class:active={showSubMenu && subID == 'backoffice'} data-id="backoffice">Backoffice</span>
										{/if}

										<!-- SUB MENUS-->
										{#if showSubMenu}
											<div
												use:subMenuEnter
												in:fly={{ y: 30, duration: 300, easing: quintOut }}
												on:mouseenter={subMenuEnter}
												on:mouseleave={subMenuLeave}
												class="bbSubMenu b-r bg-white shadow-menu msn p20 p-a z5 wfc align-self-start"
												style="left:{subPositionLeft}px">
												{#if subID == 'payments'}
													{#if $menus['Pay Bills']}
														<span class="link" on:click={() => handleWizardOpen(1)}>Pay</span>
													{/if}
													{#if $menus['Transfer Funds']}
														<span class="link" on:click={() => handleWizardOpen(0)}>Transfer</span>
													{/if}
													<!-- {#if $menus['Send Wire Transfer']}
														<span class="link" on:click={() => handleWizardOpen(1)}>Bank Wire Transfer</span>
													{/if}
													{#if $menus['Withdraw To Bank']}
														<span class="link" on:click={() => handleWizardOpen(1)}>Bank Withdrawal</span>
													{/if} -->
													{#if $menus['Invoices']}
														<a href={$menus['Invoices']}>Request Payment</a>
													{/if}
													<!-- <hr />
													{#if $menus['Pay Bills']}
														<a class="fs85" href={$menus['Pay Bills']}>Pay (Legacy)</a>
													{/if}
													{#if $menus['Transfer Funds']}
														<a class="fs85" href={$menus['Transfer Funds']}>Transfer (Legacy)</a>
													{/if}
													{#if $menus['Withdraw To Bank']}
														<a class="fs85" href={$menus['Withdraw To Bank']}>Withdraw (Legacy)</a>
													{/if}
													{#if $menus['Send Wire Transfer']}
														<a class="fs85" href={$menus['Send Wire Transfer']}>Send Wire (Legacy)</a>
													{/if} -->
												{/if}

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
										{/if}
									</div>
								</Device>
								<Device type="mobile">
									<div class="flex-1 align-items-center justify-content-center d-flex" on:click={() => window.location.replace('/')}>
										<img class="bbLogo" src="{src}/contenttheme/{$themeID}/logo-icon.svg" alt="logo" />
									</div>
								</Device>
								<Device type="desktop">
									<div class="bbUser ms-auto">
										<CompanySwitch deviceType={$device} />
									</div>
								</Device>
								<!-- <Device type="desktop">
                    </Device> -->
							</div>
						</div>
					{/if}
				</Boundary>
				<div class="flex-1" />
			</header>
		{:else}
			<div class="p-r">
				<div class="hdr_ham_title d-flex flex-row align-items-center gap-2 pt-3 ps-3">
					<Boundary silent onError={console.error}>
						<Hamburger className="flex-shrink-0 align-self-center z5" bind:hamburgerActive menus={$menus} bind:passFunction />
					</Boundary>
					<div class="pageName t-6 fs110">{pageTitle}</div>
				</div>
			</div>
		{/if}
	{/if}
</div>

{#if openWizard}
	<Boundary silent onError={console.error}>
		<Wizard bind:open={openWizard} bind:startingType />
	</Boundary>
{/if}

{#if !isProduction && $device.mobile}
	<span class="link p-f" style="bottom:0; right:0; z-index:100000; background:yellow;" on:click={() => handleWizardOpen(0)}>Wizard</span>
{/if}

<svelte:window bind:scrollY />

<style>
	#bbHeader header {
		border-bottom: 1px solid var(--border-color-light);
		padding: 12px 0;
		z-index: 100;
		transition: padding 0.3s ease;
		height: 65px;
	}
	#bbHeader header.sticky {
		padding: 5px 0;
		height: auto;
		top: 0;
	}
	#bbHeader header.hamActive {
		z-index: 505 !important;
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
		-webkit-mask-image: url(/ui/public/content/icons/arrow-down.svg);
		mask-image: url(/ui/public/content/icons/arrow-down.svg);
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

	@media only screen and (max-width: 991px) {
		#bbHeader header {
			min-height: 0;
		}
		:global(#thdr) {
			height: 0;
		}
		:global(body.contextOpen #bbHeader header, body.sheetOpen #bbHeader header) {
			z-index: 10 !important;
		}

		:global(body.dashboard .pageName) {
			display: none !important;
		}
		:global(body.dashboard .hdr_ham_title) {
			padding-top: 0 !important;
		}
	}
</style>
