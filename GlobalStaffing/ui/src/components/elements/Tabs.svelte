<!--
    BBA Tabs
    Developer: Kawsar Ahmed and Nejc Fleimisch Bezlaj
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
<script context="module">
	export let openTabRoutes = [];
	export let leafRouteTabs = [];
</script>

<script lang="ts">
	import { Modal } from '../../services/elements';
	import { SvgIcon } from '../../services/elements';
	import Device from '../helpers/Device.svelte';
	import { device, removeItemFromArray, runA11yKeyup } from '../../services/utilities/general';
	import { onDestroy, onMount, createEventDispatcher } from 'svelte';
	import { activeRoute, goto, afterUrlChange, resolveNode } from '@roxi/routify';
	import Tab from './_Tab.svelte';

	export let tabs: Array<tabs> = [],
		sub: boolean = false,
		side: boolean = false,
		full: boolean = true,
		wideLayout: boolean = false,
		preselect: boolean = true,
		mobileKind: string = 'normal', // nav, normal, pages
		activeComponent: any = null,
		activePath: string = '',
		className: string = '',
		title: string = '';

	let dispatch = createEventDispatcher();
	// let history = [];
	let ref;
	let _activeInternal = '';
	let initRoute = '';
	let mobilePageModal = false;
	let unwrappedTabs: Array<tabs> = [];

	interface tabs {
		group?: tabsGroup;
		visibility?: boolean;
		path?: any;
		name?: string;
		title?: string;
		pageTitle?: string;
		url?: string;
		icon?: string;
		iconSize?: number;
		iconAlign?: string;
		disabled?: boolean;
	}
	interface tabsGroup {
		name: string;
		tabs: Array<tabs>;
	}

	const handleRoute = async () => {
		let fragments: any = $activeRoute.url.split('?')[0].split('/');
		if (unwrappedTabs.length) {
			let matchingTab: any = unwrappedTabs.filter(
				(i) =>
					fragments.includes(typeof i.name == 'string' ? i.name.toLowerCase().replace(/[^0-9a-z]/gi, '') : '_____') ||
					fragments.includes(typeof i.path == 'string' && i.path != './' ? i.path.toLowerCase().replace(/[^0-9a-z]/gi, '') : '_____')
			);
			/*
			sometimes we have matching fragments into several tabs, there matchingTab has both elements.
			so the tab will be from reverse url
			*/
			if (matchingTab.length) {
				matchingTab = matchingTab?.reverse();
			}
			/* scoping if multi match case */
			if (matchingTab.length > 1) {
				for (let mt of matchingTab) {
					if (mt.path && unwrappedTabs.filter((i) => i.path === mt.path)) {
						matchingTab = [];
						matchingTab.push(mt);
						break;
					}
				}
			}

			/* did for fixing quickbooks and billing active tab issue on settings */
			// preselect first tab if allowed
			if (preselect && !matchingTab.length && unwrappedTabs.length) {
				matchingTab = unwrappedTabs.find((i) => i.path);
				if (matchingTab && matchingTab.visibility !== false) {
					if (_activeInternal === matchingTab.path) {
						if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
							mobilePageModal = true;
						}
						return _activeInternal;
					} else {
						_activeInternal = matchingTab.path;
						$goto(matchingTab.path, $activeRoute.params);
						return;
					}
				} else {
					let tabVisible = unwrappedTabs.find((i) => i.visibility !== false && i.path);
					if (tabVisible) {
						_activeInternal = tabVisible.path;
						$goto(tabVisible.path, {}, { mode: 'replace' });
					}
				}
			}

			if (!matchingTab || (matchingTab && !matchingTab.length)) {
				// no tab route is open
				mobilePageModal = false;
				if (!_activeInternal) {
					_activeInternal = $activeRoute.leaf.node.path;
				}
				return _activeInternal;
			}

			matchingTab = matchingTab[matchingTab.length - 1];
			if (matchingTab) {
				if (matchingTab.visibility !== false) {
					if (matchingTab.path) {
						if (_activeInternal === matchingTab.path) {
							if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
								mobilePageModal = true;
							}
							return _activeInternal;
						}
						_activeInternal = matchingTab.path;
					} else {
						_activeInternal = matchingTab.name;
					}
					if (matchingTab.pageTitle) {
						title = matchingTab.pageTitle;
					} else if (matchingTab.title) {
						title = matchingTab.title;
					}
				} else {
					let tabVisible = unwrappedTabs.find((i) => i.visibility !== false && i.path);
					if (tabVisible) {
						if (_activeInternal === tabVisible.path) {
							if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
								mobilePageModal = true;
							}
							if ($activeRoute?.leaf?.node?.path === _activeInternal) {
								return _activeInternal;
							}
						}
						_activeInternal = tabVisible.path;

						setTimeout(async () => {
							await $goto(tabVisible.path, {}, { mode: 'replace' });
						}, 0);
					}
				}
			}
		}

		if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
			mobilePageModal = true;
		}

		return _activeInternal;
	};

	async function handleActiveTab(tab) {
		activeComponent = null;
		if (tab.url) {
			window.location.href = tab.url;
			return;
		}
		if (tab.name) {
			activeComponent = tab.name;
			_activeInternal = tab.name;
		}
		if (tab.path) {
			// to be used with Routify
			activePath = tab.path;
			_activeInternal = tab.path;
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
	const navBGSet = (tab) => {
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
		if (!_activeInternal) return;
		let firstRouteInRoute = initRoute ? initRoute.split('/')[initRoute.startsWith('/') ? 1 : 0] : initRoute;
		if (!firstRouteInRoute) return;
		let arFragments = [...$activeRoute.fragments];
		let returnNode = arFragments.find((i) => i.node?.name?.toLowerCase() == firstRouteInRoute.toLowerCase());
		if (returnNode) {
			let returnNodePath = returnNode.node.path;
			if (returnNodePath !== _activeInternal) {
				$goto(returnNodePath);
			}
		}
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
					unwrappedTabs.push(...t.group.tabs);
				}
			}
		}
		if (preselect && !activeComponent) {
			let tabsWithComponents = unwrappedTabs.filter((i) => i.name || i.path);
			if (tabsWithComponents.length && (tabsWithComponents[0].name || tabsWithComponents[0].path)) {
				activeComponent = tabsWithComponents[0].name;
				if (tabsWithComponents[0].path) {
					activePath = tabsWithComponents[0].path;
				}
			}
		} else if (activeComponent) {
			let tabsWithComponents = unwrappedTabs.find((i) => (i.name && i.name.toLowerCase() == activeComponent) || i.path == activeComponent);
			if (tabsWithComponents && tabsWithComponents.visibility === false) {
				let tabVisible = unwrappedTabs.find((i) => i.visibility !== false);
				activeComponent = tabVisible && tabVisible.name ? tabVisible.name.toLowerCase() : null;
				activePath = tabVisible && tabVisible.path ? tabVisible.path : '';
			}
		}
		if (!activePath) {
			_activeInternal = activeComponent;
		} else {
			_activeInternal = activePath;
		}
		await handleRoute();
		leafRouteTabs = unwrappedTabs;
		initRoute = $activeRoute?.leaf?.node?.path;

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
		initRoute = '';
		_activeInternal = '';
		mobilePageModal = false;
	});

	$afterUrlChange(() => {
		handleRoute();
	});
</script>

<div
	bind:this={ref}
	class="bbTabs d-flex w100 ns p-r {className}"
	class:side
	class:sub
	class:full
	class:nav={mobileKind == 'nav' && !$device.desktop}
	class:wideLayout
	class:pages={!$device.desktop && (mobileKind == 'pages' || side)}
	class:p-3={wideLayout}
	class:nm={navBGAnimDisable}
>
	{#if tabs.length}
		{#each tabs as tab}
			{#if tab}
				{#if $device.desktop}
					{#if tab.group && side}
						<span class="bbTab_gn fs100 t-6 db">{tab.group.name}</span>
						<div class="bbTabsGroup d-flex">
							{#each tab.group.tabs as groupTab}
								{#if groupTab.visibility == undefined || groupTab.visibility == true}
									<Tab {side} {mobileKind} bind:tab={groupTab} bind:_activeInternal {handleActiveTab} />
								{/if}
							{/each}
						</div>
					{:else if tab.visibility == undefined || tab.visibility == true}
						<Tab {side} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} />
					{/if}
				{:else if mobileKind == 'pages' || side}
					{#if tab.group && side}
						<span class="bbTab_gn fs100 t-6 db">{tab.group.name}</span>
						<div class="bbTabsGroup">
							{#each tab.group.tabs as groupTab}
								{#if groupTab.visibility == undefined || groupTab.visibility == true}
									<Tab {side} {mobileKind} bind:tab={groupTab} bind:_activeInternal {handleActiveTab} />
								{/if}
							{/each}
						</div>
					{:else if tab.visibility == undefined || tab.visibility == true}
						<Tab {side} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} />
					{/if}
				{:else}
					{#if tab.visibility == undefined || tab.visibility == true}
						<Tab {side} {mobileKind} bind:tab bind:_activeInternal {handleActiveTab} />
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

<style>
	:global(.bbTab[disabled]) {
		opacity: 0.5;
		pointer-events: none;
		filter: grayscale(1);
	}

	:global(.bbTabs:not(.nav) .bbTab) {
		color: var(--text-color);
		padding: 15px 20px;
		text-decoration: none !important;
		font-weight: 600;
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

	:global(.bbTabs:not(.side):not(.nav) .bbTab:after, .bbTabs.sub:not(.nav) .bbTab:after) {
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
		height: 3px;
		background: var(--bba-primary);
		bottom: -1px;
		z-index: 3;
	}

	.bbTab_gn {
		margin-bottom: 10px;
	}
	.bbTab_gn:not(:first-of-type) {
		margin-top: 25px;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		/* REGULAR TABS */
		:global(.bbTabs:not(.nav) .bbTab:hover, .bbTabs:not(.side) .bbTab:hover, .bbTabs.sub .bbTab:hover) {
			color: var(--text-color);
		}
		.bbTabs:not(.full):not(.side):not(.nav):after {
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
		:global(.bbTabs:not(.side) .bbTab) {
			padding: 20px 28px;
			text-align: center;
			border: none !important;
			position: relative;
		}
		:global(.bbTabs:not(.side) .bbTab:hover:after, .bbTabs.sub .bbTab:hover:after) {
			height: 3px;
			background: var(--bba-primary);
			bottom: -1px;
			z-index: 3;
		}

		/* SIDE TABS */
		:global(.bbTabs.side, .bbTabs.side .bbTabsGroup) {
			gap: 5px;
		}
		:global(.bbTabs.side) {
			padding-right: 20px;
		}
		:global(.bbTabs.side .bbTab) {
			display: block;
			position: relative;
			width: 100%;
			float: none;
			padding: 10px 12px;
			clear: both;
			border: none;
			font-size: 14px;
			border-radius: 5px;
			background: var(--bg-white);
			box-shadow: var(--shadow-ticket);
		}
		:global(.bbTabs.side .bbTab.active, .bbTabs.side .bbTab:hover) {
			color: var(--bba-primary);
		}
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 767px) {
		:global(.bbTabs:not(.pages) .bbTab) {
			flex: 1;
			text-align: center;
			justify-content: center;
			align-items: center;
			padding: 20px 5px;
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
			transition: left 0.2s ease, width 0.15s ease;
		}

		/* PAGES AND SIDE->same-as-pages */
		:global(.bbTabs.pages .bbTab) {
			background: var(--bg-white);
			padding: 18px 18px;
			font-size: 16px;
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
			background: url('/assets/content/icons/arrow-right.svg') center center no-repeat;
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
