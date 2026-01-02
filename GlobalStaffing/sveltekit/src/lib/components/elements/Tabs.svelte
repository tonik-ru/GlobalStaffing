<!-- <script context="module" lang="ts">
	// export let openTabRoutes: Array<any> = [];
	// export let leafRouteTabs: Array<any> = [];
</script> -->
<script context="module" lang="ts">
	let tabsMobilePageActive = 0;
</script>

<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import { device, removeItemFromArray, runA11yKeyup } from '$lib/services/utilities/general';
	import { onDestroy, onMount, createEventDispatcher } from 'svelte';
	import { afterNavigate } from '$app/navigation';
	import { page } from '$app/stores';
	import { route } from '$lib/services/utilities/stores';
	import Tab from './_Tab.svelte';
	import { gotoAdvanced, getAllParams } from '$lib/services/utilities/urls';
	import type { NavigationTarget } from '@sveltejs/kit';

	export let tabs: Array<UI.tabs> = [],
		sub: boolean = false,
		side: boolean = false,
		full: boolean = true,
		wideLayout: boolean = false,
		minimal: boolean = false,
		preselect: boolean = true,
		mobileKind: 'nav' | 'normal' | 'pages' = 'normal', // nav, normal, pages
		activeComponent: any = null,
		activePath: string = '',
		className: string = '',
		title: string = '',
		visibleTabsCount: number = 0,
		noAccessRedirect: string = '';

	let dispatch = createEventDispatcher();
	// let history = [];
	let ref: any;
	export let _activeInternal: string | undefined = '';
	// let initRoute: string | null = '';
	let mobilePageModal = false;
	let unwrappedTabs: Array<UI.tabs> = [];

	const controlMobilePageModal = (enabled) => {
		mobilePageModal = enabled;
		if (enabled) {
			tabsMobilePageActive += 1;
		} else {
			tabsMobilePageActive -= 1;
		}
		return mobilePageModal;
	};

	const handleRoute = async (route?: { to: NavigationTarget | null }) => {
		let currentUrl = $page.url.pathname;
		if (route && route.to?.url.pathname && route.to.url.pathname === currentUrl && $device.desktop && mobileKind !== 'pages') {
			return;
		}

		let fragments: string[] = $page.url.pathname ? $page.url.pathname.split('/') : [];
		if (unwrappedTabs.length) {
			let filterTabs: Array<UI.tabs> = unwrappedTabs.filter((i) => fragments.includes(typeof i.route != undefined && i.routeName != undefined ? i.routeName : '_____'));
			if (filterTabs.length) {
				filterTabs = filterTabs?.reverse();
			}
			if (filterTabs.length > 1) {
				for (let mt of filterTabs) {
					if (mt.routeName && unwrappedTabs.filter((i) => i.routeName === mt.routeName)) {
						filterTabs = [];
						filterTabs.push(mt);
						break;
					}
				}
			}
			let matchingTab: UI.tabs | undefined = filterTabs[0];
			/*
			sometimes we have matching fragments into several tabs, there matchingTab has both elements.
			so the tab will be from reverse url
			*/
			/* scoping if multi match case */

			/* did for fixing quickbooks and billing active tab issue on settings */
			// preselect first tab if allowed
			if (preselect && !filterTabs.length && unwrappedTabs.length) {
				matchingTab = unwrappedTabs.find((i) => i.route === $page.url.pathname) || undefined;
				// try to find matching mid tab in multi tab scenario like settings
				if (!matchingTab) {
					matchingTab = unwrappedTabs.find((i) => (i.route && i.route.startsWith($page.url.pathname) ? true : false));
					if (matchingTab) {
						_activeInternal = matchingTab.route;
						if (matchingTab.route) {
							gotoAdvanced(matchingTab.route, $route.params, { replaceState: true });
						}
						return _activeInternal;
					}
				}
				// if still no match, try reducing route with routeName and try matching startwith of a route
				if (!matchingTab) {
					matchingTab = unwrappedTabs.find((i) => (i.route && $page.url.pathname.startsWith(i.route.split(i.routeName)[0]) ? true : false));
					if (matchingTab) {
						_activeInternal = matchingTab.route;
						return _activeInternal;
					}
				}
				if (matchingTab && matchingTab.visibility !== false) {
					if (_activeInternal === matchingTab.route) {
						if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
							controlMobilePageModal(true);
						}
						return _activeInternal;
					} else {
						_activeInternal = matchingTab.route;
						if (matchingTab.route) {
							gotoAdvanced(matchingTab.route, $route.params, { replaceState: true });
						}
						return;
					}
				} else {
					let tabVisible = unwrappedTabs.find((i) => i.visibility !== false && i.route);
					if (tabVisible) {
						_activeInternal = tabVisible.route;
						if (tabVisible.route) {
							gotoAdvanced(tabVisible.route, {}, { replaceState: true });
						}
					}
				}
			}

			if (!matchingTab || (matchingTab && !filterTabs.length)) {
				// no tab route is open
				if ($page.data.mobileView === 'modal') {
					controlMobilePageModal(true);
				} else {
					controlMobilePageModal(false);
				}
				if (!_activeInternal) {
					//_activeInternal = $activeRoute.leaf.node.path;
					_activeInternal = $page.route.id || undefined;
				}
				return _activeInternal;
			}

			matchingTab = filterTabs[filterTabs.length - 1];
			if (matchingTab) {
				if (matchingTab.visibility !== false) {
					if (matchingTab.route) {
						if ($page.url.pathname === matchingTab.route) {
							_activeInternal = matchingTab.route;
							if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
								controlMobilePageModal(true);
							}
							return _activeInternal;
						}
						_activeInternal = matchingTab.route;
					} else {
						_activeInternal = matchingTab.name;
					}
					if (matchingTab.pageTitle) {
						title = matchingTab.pageTitle;
					} else if (matchingTab.title) {
						title = matchingTab.title;
					}
				} else {
					let tabVisible = unwrappedTabs.find((i) => i.visibility !== false && i.route);
					if (tabVisible) {
						if (_activeInternal === tabVisible.route) {
							if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
								controlMobilePageModal(true);
							}
							// if ($activeRoute?.leaf?.node?.path === _activeInternal) {
							// 	return _activeInternal;
							// }
							if ($page.route.id === _activeInternal) {
								return _activeInternal;
							}
						}
						_activeInternal = tabVisible.route;

						setTimeout(async () => {
							if (tabVisible && tabVisible.route) {
								await gotoAdvanced(tabVisible.route, {}, { replaceState: true });
							}
						}, 0);
					}
				}
			}
		}

		if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
			controlMobilePageModal(true);
		}

		return _activeInternal;
	};

	async function handleActiveTab(tab: UI.tabs) {
		activeComponent = null;
		if (tab.url) {
			window.location.href = tab.url;
			return;
		}
		if (tab.name) {
			activeComponent = tab.name;
			_activeInternal = tab.name;
		}
		if (tab.route) {
			// to be used with Routify
			activePath = tab.route;
			_activeInternal = tab.route;
		}

		if (tab.pageTitle) {
			title = tab.pageTitle;
		} else if (tab.title) {
			title = tab.title;
		}
		// history.push(tab);
		dispatch('select');
		navBGSet(tab);
	}

	let showNavSelected = true;
	const navBGSet = (tab: any) => {
		if (!tab) {
			showNavSelected = false;
			return;
		}
		setTimeout(() => {
			if (!ref) return;
			showNavSelected = true;
			let navBG = ref.querySelector('.nav_active_bg');
			let tab_active = ref.querySelector('.bbTab.active');
			if (navBG && tab_active) {
				let ta_w = tab_active.offsetWidth;
				let ta_h = tab_active.offsetHeight;
				let ta_pos_t = tab_active.offsetTop;
				let ta_pos_l = tab_active.offsetLeft;

				navBG.style.width = ta_w + 'px';
				navBG.style.height = ta_h + 'px';
				navBG.style.top = ta_pos_t + 'px';
				navBG.style.left = ta_pos_l + 'px';
			}
		}, 50);
	};

	const handleMobilePageRouteClose = async () => {
		// if (!_activeInternal) return;
		// let firstRouteInRoute = initRoute ? initRoute.split('/')[initRoute.startsWith('/') ? 1 : 0] : initRoute;
		// if (!firstRouteInRoute) return;
		// let arFragments = [...$activeRoute.fragments];
		// let returnNode = arFragments.find((i) => i.node?.name?.toLowerCase() == firstRouteInRoute.toLowerCase());
		// if (returnNode) {
		// 	let returnNodePath = returnNode.node.path;
		// 	if (returnNodePath !== _activeInternal) {
		// 		$goto(returnNodePath);
		// 	}
		// }
	};

	let isMounted = false;
	let navBGAnimDisable = true;
	onMount(async () => {
		activePath = '';
		if (tabs.length) {
			unwrappedTabs = [];
			for (let t of tabs) {
				if (!t.group) {
					unwrappedTabs.push(t);
				} else {
					let groupTabs = t.group.tabs;
					if (t.group.visibility === false) {
						for (let i in groupTabs) {
							groupTabs[i].visibility = false;
						}
					}
					unwrappedTabs.push(...groupTabs);
				}
			}
			visibleTabsCount = unwrappedTabs.filter((i) => i.visibility !== false).length || 0;
		}
		if (preselect && !activeComponent) {
			let tabsWithComponents = unwrappedTabs.filter((i) => i.name || i.route);
			if (tabsWithComponents.length && (tabsWithComponents[0].name || tabsWithComponents[0].route)) {
				activeComponent = tabsWithComponents[0].name;
				if (tabsWithComponents[0].route) {
					activePath = tabsWithComponents[0].route;
				}
			}
		} else if (activeComponent) {
			let tabsWithComponents = unwrappedTabs.find((i) => (i.name && i.name.toLowerCase() == activeComponent) || i.routeName == activeComponent);
			if (tabsWithComponents && tabsWithComponents.visibility === false) {
				let tabVisible = unwrappedTabs.find((i) => i.visibility !== false);
				activeComponent = tabVisible && tabVisible.name ? tabVisible.name.toLowerCase() : null;
				activePath = tabVisible && tabVisible.route ? tabVisible.route : '';
			}
		}
		if (!activePath) {
			_activeInternal = activeComponent;
		} else {
			_activeInternal = activePath;
		}
		await handleRoute();
		// leafRouteTabs = unwrappedTabs;
		// initRoute = $activeRoute?.leaf?.node?.path;
		// initRoute = $page.route.id;

		if (preselect) {
			navBGSet(activePath ? activePath : activeComponent);
		}
		isMounted = true;
		setTimeout(() => {
			navBGAnimDisable = false;
		}, 200);
	});

	onDestroy(() => {
		activeComponent = null;
		activePath = '';
		// initRoute = '';
		_activeInternal = '';
		controlMobilePageModal(false);
	});

	afterNavigate(({ from, to, type }) => {
		if (visibleTabsCount === 0) {
			if (noAccessRedirect) {
				gotoAdvanced(noAccessRedirect, {}, { replaceState: true });
				return;
			} else {
				dispatch('noVisibleTabs');
			}
		}
		// console.log('after navigate', from, to, type);
		handleRoute({ to: to });
	});
</script>

<!--
    BBA Tabs
    **> 'title' and 'name' key is MANDATORY for tabs objects
    **> for ACCORDION style, component must be place inside tabs component slot

	Tabs Object details: 
	title -> Which will be displayed as tab title on UI
	name -> Name of the Tab without spaces, which will be matching for that tab
	icon -> Icon of the tab
	visibility -> If you want to hide the tab, set it to false or any condition
	
    Example of use:
        let activeComponent = null; 
        <Tabs 
          tabs={[
                  {title: 'Notification', name: 'Notification', icon: 'commenting-o'}, 
                  {title: 'Wallet', name: 'Wallet', icon: 'wallet', url: '/wallet'}
                ]} 
          bind:activeComponent
        />
        {#if activeComponent == 'Notification'}
          load that component
        {/if}

        ACCORDION style example
        
        <Tabs     
    			mobileKind="accordion"
          tabs={[
                  {name: 'Notification', title: 'Notification', icon: 'commenting-o'}, 
                  {name: 'Wallet', title: 'Wallet', icon: 'wallet' }
                ]} 
          bind:activeComponent
        >
          <div name="notification"  class="{activeComponent == 'Notification' ? '' : 'dn'}">
            Notification component
          </div>

          <div name="wallet" class="{activeComponent == 'Wallet' ? '' : 'dn'}">
            Wallet component
          </div>
        </Tabs>
-->

{#if isMounted}
	<div
		bind:this={ref}
		class="bbTabs ns relative flex w-full! {className}"
		class:side
		class:sub
		class:full
		class:nav={mobileKind == 'nav' && !$device.desktop}
		class:wideLayout
		class:minimal
		class:pages={!$device.desktop && (mobileKind == 'pages' || side)}
		class:p-3={wideLayout}
		class:nm={navBGAnimDisable}
	>
		{#if tabs.length}
			{#each tabs as tab}
				{#if tab}
					{#if $device.desktop}
						{#if tab.group && side && tab.group.visibility !== false}
							<span class="bbTab_gn fs90 t-6 db">{tab.group.name}</span>
							<div class="bbTabsGroup flex">
								{#each tab.group.tabs as groupTab}
									{#if groupTab.visibility == undefined || groupTab.visibility == true}
										<Tab {side} {minimal} {mobileKind} bind:tab={groupTab} bind:_activeInternal {handleActiveTab} className={tab.classNames} />
									{/if}
								{/each}
							</div>
						{:else if tab.group === undefined && (tab.visibility == undefined || tab.visibility == true)}
							<Tab {side} {minimal} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} className={tab.classNames} />
						{/if}
					{:else if mobileKind == 'pages' || side}
						{#if tab.group && side && tab.group.visibility !== false}
							<span class="bbTab_gn fs100 t-6 db">{tab.group.name}</span>
							<div class="bbTabsGroup">
								{#each tab.group.tabs as groupTab}
									{#if groupTab.visibility == undefined || groupTab.visibility == true}
										<Tab {side} {minimal} {mobileKind} bind:tab={groupTab} bind:_activeInternal {handleActiveTab} className={tab.classNames} />
									{/if}
								{/each}
							</div>
						{:else if tab.group === undefined && (tab.visibility == undefined || tab.visibility == true)}
							<Tab {side} {minimal} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} className={tab.classNames} />
						{/if}
					{:else}
						{#if tab.visibility == undefined || tab.visibility == true}
							<Tab {side} {minimal} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} className={tab.classNames} />
						{/if}

						{#if mobileKind == 'nav'}
							<span class="nav_active_bg" class:opacity-0={navBGAnimDisable || !showNavSelected} />
						{/if}
					{/if}
				{/if}
			{/each}
			{#if _activeInternal && !$device.desktop && (mobileKind == 'pages' || side)}
				<!-- TO USE THIS CASE MAKE SURE YOU WRAP <Tabs> around a slot  // <Tabs><slot /></Tabs>-->
				<Modal bind:open={mobilePageModal} kind="page" bind:mobileBarTitle={title} on:close={handleMobilePageRouteClose}>
					<slot />
				</Modal>
			{/if}
		{/if}
	</div>
{/if}

<style>
	:global(.bbTab[disabled]) {
		opacity: 0.5;
		pointer-events: none;
		filter: grayscale(1);
	}

	:global(.bbTabs:not(.nav) .bbTab) {
		color: var(--text-color);
		text-decoration: none !important;
		font-weight: 500;
	}

	:global(.bbTabs:not(.nav):not(.minimal) .bbTab) {
		text-decoration: none !important;
	}

	:global(.bbTabs.full .bbTab) {
		flex: 1;
	}

	:global(.bbTabs) {
		flex-direction: row;
	}
	:global(.bbTabs.side, .bbTabs.side .bbTabsGroup) {
		flex-direction: column;
	}

	:global(.bbTabs:not(.side) .bbTab) {
		align-items: center;
		justify-content: center;
	}

	:global(.bbTabs:not(.side) .bbTab.active, .bbTabs.sub .bbTab.active) {
		color: var(--text-color);
	}

	:global(.bbTabs:not(.side):not(.nav):not(.minimal) .bbTab:after, .bbTabs.sub:not(.nav):not(.minimal) .bbTab:after) {
		content: '';
		width: 100%;
		height: 1px;
		background: var(--border-color-light);
		bottom: 0px;
		left: 0;
		z-index: 2;
		display: block;
		position: absolute;
	}

	:global(.bbTabs:not(.side):not(.nav) .bbTab.active:after, .bbTabs.sub:not(.nav) .bbTab.active:after) {
		height: 2px;
		background: var(--text-color);
		bottom: -1px;
		z-index: 3;
	}

	.bbTab_gn {
		margin-bottom: 10px;
	}
	.bbTab_gn:not(:first-of-type) {
		margin-top: 15px;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		/* REGULAR TABS */
		:global(.bbTabs:not(.nav) .bbTab:hover, .bbTabs:not(.side) .bbTab:hover, .bbTabs.sub .bbTab:hover) {
			color: var(--text-color);
		}
		.bbTabs:not(.full):not(.side):not(.nav):not(.minimal):after {
			content: '';
			width: 100%;
			height: 1px;
			background: var(--border-color-light);
			bottom: 0px;
			left: 0;
			z-index: 2;
			display: block;
			position: absolute;
		}
		:global(.bbTabs:not(.side):not(.minimal) .bbTab) {
			padding: 15px 25px;
			text-align: center;
			border: none !important;
			position: relative;
		}
		:global(.bbTabs:not(.side):not(.minimal) .bbTab:hover:after, .bbTabs.sub .bbTab:hover:after) {
			height: 2px;
			background: var(--text-color);
			bottom: -1px;
			z-index: 3;
		}

		/* SIDE TABS */
		:global(.bbTabs.side, .bbTabs.side .bbTabsGroup) {
			gap: 2px;
		}
		:global(.bbTabs.side) {
			padding-right: 20px;
		}
		:global(.bbTabs.side .bbTab) {
			display: block;
			position: relative;
			width: 100%;
			float: none;
			padding: 7px 7px;
			clear: both;
			border: none;
			font-size: 13px;
			border-radius: var(--border-radius);
			background: var(--bg-white);
			box-shadow: var(--shadow-ticket);
		}
		:global(.bbTabs.side .bbTab.active, .bbTabs.side .bbTab:hover) {
			color: var(--text-color);
		}

		/* MINIMAL SIDE */
		:global(.bbTabs.side.minimal .bbTab) {
			background: none;
			box-shadow: none;
			padding: 5px 2px;
		}

		/* MINIMAL NOT SIDE */
		:global(.bbTabs:not(.side).minimal) {
			display: flex;
			gap: 15px;
		}
		:global(.bbTabs:not(.side).minimal .bbTab) {
		}
	}

	/* ==========================================================================
   MOBILE AND TABLET
   ========================================================================== */
	@media (max-width: 992px) {
		:global(.bbTabs:not(.pages) .bbTab) {
			flex: 1;
			text-align: center;
			justify-content: center;
			align-items: center;
			padding: 18px 3px;
			font-size: 12px;
		}

		/* NAV MODE */
		.bbTabs.nav {
			position: relative;
			background: var(--bg-default);
			padding: 4px;
			border-radius: 100px;
		}
		:global(.bbTabs.nav .bbTab) {
			height: var(--control-size-lg);
			padding: 6px 12px;
			font-size: 13px;
			font-weight: 600;
			overflow: hidden;
			background: transparent !important;
			color: var(--text-muted);
			border-color: transparent;
			z-index: 2;
			white-space: nowrap;
			flex: 1;
			align-items: center;
			justify-content: center;
		}
		:global(.bbTabs.nav .bbTab.active) {
			color: var(--text-color);
		}
		:global(.bbTabs.nav .bbTab svg) {
			transition: all 0.15s ease;
		}
		:global(.bbTabs.nav .bbTab.active svg) {
			fill: var(--bg-primary);
		}
		.bbTabs.nm .nav_active_bg {
			transition: none !important;
		}
		.nav_active_bg {
			background: var(--bg-white);
			box-shadow: var(--shadow-menu);
			display: block;
			width: 100px;
			height: 0;
			border-radius: 25px;
			position: absolute;
			top: 0;
			left: 0;
			z-index: 1;
			transition:
				left 0.2s ease,
				width 0.15s ease;
		}

		/* PAGES AND SIDE->same-as-pages */
		:global(.bbTabs.pages .bbTab) {
			background: var(--bg-whitesmoke);
			font-weight: 500;
			padding: 18px 18px;
			font-size: 15px;
			border-radius: var(--border-radius);
			margin-bottom: 5px;
		}
		:global(.bbTabs.pages :not(.bbTabsGroup) .bbTab) {
			border-radius: var(--border-radius);
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab) {
			border-radius: none;
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab:first-of-type) {
			border-top-left-radius: var(--border-radius-large);
			border-top-right-radius: var(--border-radius-large);
		}
		:global(.bbTabs.pages .bbTabsGroup .bbTab:last-of-type) {
			border-bottom-left-radius: var(--border-radius-large);
			border-bottom-right-radius: var(--border-radius-large);
		}

		/* PAGES */

		/* .bbTabComponent.pages .bbTabMobTitle:after {
			content: '';
			display: block;
			width: 18px;
			height: 16px;
			background: url('/assets/content/icons/icons/arrow-right.svg') center center no-repeat;
			background-size: 14px;
			position: absolute;
			top: calc(50% - 7px);
			right: 15px;
			transform: none;
			-webkit-transform: none;
			transition: all 0.3s ease;
			-webkit-transition: all 0.3s ease;
		} */
	}
</style>
