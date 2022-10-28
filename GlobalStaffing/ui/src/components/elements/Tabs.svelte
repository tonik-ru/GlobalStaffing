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

	export let tabs = [],
		sub: boolean = false,
		side: boolean = false,
		full: boolean = true,
		wideLayout: boolean = false,
		preselect: boolean = true,
		mobileKind: string = 'normal', // accordion, nav, normal, pages
		activeComponent: any = null,
		activePath: string = '',
		group: string = '',
		url: string = '',
		className: string = '',
		title: string = '';

	let dispatch = createEventDispatcher();
	// let history = [];
	let ref;
	let _activeInternal = '';
	let initRoute = '';
	let mobilePageModal = false;

	const handleRoute = async () => {
		let fragments: any = $activeRoute.url.split('?')[0].split('/');
		if (tabs.length) {
			let matchingTab: any = tabs.filter(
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
					if (mt.path && tabs.filter((i) => i.path === mt.path)) {
						matchingTab = [];
						matchingTab.push(mt);
						break;
					}
				}
			}

			/* did for fixing quickbooks and billing active tab issue on settings */
			// preselect first tab if allowed
			if (preselect && !matchingTab.length && tabs.length) {
				matchingTab = tabs.find((i) => i.path);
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
					let tabVisible = tabs.find((i) => i.visibility !== false && i.path);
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
					let tabVisible = tabs.find((i) => i.visibility !== false && i.path);
					if (tabVisible) {
						if (_activeInternal === tabVisible.path) {
							if (_activeInternal && !$device.desktop && mobileKind == 'pages') {
								mobilePageModal = true;
							}
							return _activeInternal;
						}
						_activeInternal = tabVisible.path;

						$goto(tabVisible.path, {}, { mode: 'replace' });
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

	const toggleAccordionActive = async (tab) => {
		if (tab.url) {
			window.open(tab.url, '_self');
		} else {
			if (activeComponent == tab.name) {
				activeComponent = ''; // toggling for accordion style
			} else {
				activeComponent = tab.name;
			}
			_activeInternal = activeComponent;
			if (tab.path) {
				// to be used with Routify
				activePath = tab.path;
				_activeInternal = activePath;
			}

			if (tab.pageTitle) {
				title = tab.pageTitle;
			} else if (tab.title) {
				title = tab.title;
			}
			dispatch('select');
			navBGSet(tab);
		}
	};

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
		// let paths = undefined;
		// if (leafRouteTabs.length) {
		// 	paths = leafRouteTabs.map((i) => (i.path ? i.path.toLowerCase().replace(/[^0-9a-z/]/gi, '') : '').replace('/', ''));
		// }
		// if (typeof _activeInternal == 'string') {
		// 	paths = _activeInternal
		// 		.toLowerCase()
		// 		.replace(/[^0-9a-z/]/gi, '')
		// 		.split('/');
		// } else if (Array.isArray(_activeInternal) && _activeInternal[1]) {
		// 	let p: string = _activeInternal[1];
		// 	paths = p.split('/');
		// }
		if (!firstRouteInRoute) return;
		let arFragments = [...$activeRoute.fragments];
		let returnNode = arFragments.find((i) => i.node?.name?.toLowerCase() == firstRouteInRoute.toLowerCase());
		if (returnNode) {
			let returnNodePath = returnNode.node.path;
			if (returnNodePath !== _activeInternal) {
				$goto(returnNodePath);
			}
		}
		// arFragments = arFragments.filter((i) => !paths.includes(i.node.name));
		// if (arFragments.length) {
		// 	returnToPath = arFragments.slice(-1);
		// }
		// if (returnToPath[0]?.node?.path) {
		// 	if (_activeInternal !== returnToPath[0]?.node?.path) {
		// 		$goto(returnToPath[0]?.node?.path);
		// 	}
		// 	mobilePageModal = false;
		// }
	};

	let isMounted = false;
	onMount(async () => {
		activePath = '';
		if (preselect && !activeComponent) {
			let tabsWithComponents = tabs.filter((i) => i.name || i.path);
			if (tabsWithComponents.length && (tabsWithComponents[0].name || tabsWithComponents[0].path)) {
				activeComponent = tabsWithComponents[0].name;
				if (tabsWithComponents[0].path) {
					activePath = tabsWithComponents[0].path;
				}
			}
		} else if (activeComponent) {
			let tabsWithComponents = tabs.find((i) => (i.name && i.name.toLowerCase() == activeComponent) || i.path == activeComponent);
			if (tabsWithComponents && tabsWithComponents.visibility === false) {
				let tabVisible = tabs.find((i) => i.visibility !== false);
				activeComponent = tabVisible && tabVisible.name ? tabVisible.name.toLowerCase() : null;
				activePath = tabVisible && tabVisible.path ? tabVisible.path : '';
			}
		}
		if (!activePath) {
			_activeInternal = activeComponent;
		}
		await handleRoute();
		leafRouteTabs = tabs;
		initRoute = $activeRoute?.leaf?.node?.path;

		isMounted = true;
		if (preselect) {
			navBGSet(activePath ? activePath : activeComponent);
		}
	});

	onDestroy(() => {
		activeComponent = null;
		activePath = '';
		initRoute = '';
		_activeInternal = '';
		mobilePageModal = false;
		// debugger;
		// if (!$device.desktop && mobileKind == 'pages') {
		// 	let nodeTab = openTabRoutes[openTabRoutes.length - 1];
		// 	let routerLeaf = $activeRoute.leaf.node.path;
		// 	if (nodeTab && nodeTab !== routerLeaf) {
		// 		// $goto(nodeTab);
		// 		history.back();
		// 	}
		// }
	});

	$afterUrlChange(() => {
		handleRoute();
	});
</script>

<!-- {_activeInternal} -->
<!-- For Desktop Only -->
<Device type="desktop">
	<div bind:this={ref} class="bbTabs d-flex flex-row w100 ns {className}" class:side class:sub class:full class:wideLayout class:p-3={wideLayout}>
		{#if tabs.length}
			{#each tabs as tab}
				{#if tab}
					{#if tab.group && side}
						<span class="bbTab_gn fs90 t-6 db mb-2">{tab.group}</span>
					{:else if tab.visibility == undefined || tab.visibility == true}
						<!-- <div class="bbTabs"> -->
						<span
							class="bbTab c-p p-r fs110 lh-1 {!tab.url && _activeInternal && (_activeInternal == tab.path || _activeInternal == tab.name) ? 'active' : ''} {side ? 'h-primary' : ''}"
							role="button"
							tabindex="0"
							on:click|preventDefault={() => handleActiveTab(tab)}
							on:keyup={(e) => runA11yKeyup(e, handleActiveTab, tab)}
							class:disabled={tab.disabled}
						>
							{#if side && tab.icon}
								<SvgIcon icon={tab.icon} className="svg-20 me-1" size={tab.iconSize} />
							{/if}
							{tab.title}
						</span>
						<!-- </div> -->
					{/if}
				{/if}
			{/each}
		{/if}
	</div>
</Device>

<!-- For Tablet and Mobile -->
<Device type="tablet,mobile">
	{#if mobileKind == 'accordion'}
		<div bind:this={ref} class="bbTabComponent ns w100 sub {className}" class:full>
			{#if tabs.length}
				{#each tabs as tab}
					{#if tab}
						{#if tab.group && side}
							<span class="bbTab_gn fs90 t-6 db mb-2 text-muted">{tab.group}</span>
						{:else if tab.visibility == undefined || tab.visibility == true}
							<div class="bbTabBox d-flex flex-column w100 maxW100 {!tab.url && _activeInternal && (_activeInternal == tab.path || _activeInternal == tab.name) ? 'active' : ''}">
								<span
									class="bbTabMobTitle p-3 bg-white t-6 shadow-ticket b-0 d-flex ai-c gap-2"
									role="button"
									tabindex="0"
									on:click|preventDefault={() => toggleAccordionActive(tab)}
									on:keyup={(e) => runA11yKeyup(e, toggleAccordionActive, tab)}
								>
									{#if tab.icon}
										<SvgIcon icon={tab.icon} className="svg-20" size={tab.iconSize} />
									{/if}
									{tab.title}
								</span>

								<div class="bbTabBox_i bg-white mb-3 {!tab.url && _activeInternal && (_activeInternal == tab.path || _activeInternal == tab.name) ? 'active d-flex' : 'd-none'}">
									{#if activeComponent == tab.name}
										<slot />
									{/if}
								</div>
							</div>
						{/if}
					{/if}
				{/each}
			{/if}
		</div>
	{:else if mobileKind == 'pages'}
		<div bind:this={ref} class="bbTabComponent ns w100 pages {className}">
			{#if tabs.length}
				{#each tabs as tab}
					{#if tab}
						{#if tab.group}
							<span class="bbTab_gn fs90 t-6 db mb-2  text-muted">{tab.group}</span>
						{:else if tab.visibility == undefined || tab.visibility == true}
							<div class="bbTabBox d-flex flex-column w100 maxW100 {!tab.url && _activeInternal && (_activeInternal == tab.path || _activeInternal == tab.name) ? 'active' : ''}">
								<span
									class="bbTabMobTitle p-3 bg-white t-6 p-r shadow-ticket b-0 d-flex ai-c gap-2"
									role="button"
									tabindex="0"
									on:click|preventDefault={() => toggleAccordionActive(tab)}
									on:keyup={(e) => runA11yKeyup(e, toggleAccordionActive, tab)}
								>
									{#if tab.icon}
										<SvgIcon icon={tab.icon} className="svg-20" size={tab.iconSize} />
									{/if}
									{tab.title}
									<div class="p-a l-r l-t50 me-3">
										<SvgIcon icon="arrow-right" size={16} />
									</div>
								</span>
							</div>
						{/if}
					{/if}
				{/each}
			{/if}
		</div>

		<!-- TO USE THIS CASE MAKE SURE YOU WRAP <Tabs> around a slot  // <Tabs><slot options={{ noScroll: true }} /></Tabs>-->
		{#if _activeInternal}
			<Modal bind:open={mobilePageModal} kind="page" bind:mobileBarTitle={title} on:close={handleMobilePageRouteClose}>
				<slot options={{ noScroll: true }} />
			</Modal>
		{/if}
	{:else if mobileKind == 'normal' || mobileKind == 'nav'}
		<div
			bind:this={ref}
			class="bbTabs d-flex flex-row ns w100 maxW100 {className}"
			class:sub
			class:slider={mobileKind == 'normal'}
			class:nav={mobileKind == 'nav'}
			class:br-100={mobileKind == 'nav'}
			class:mount={!isMounted}
		>
			{#each tabs as tab}
				{#if tab}
					{#if tab.visibility == undefined || tab.visibility == true}
						<!-- <div class="bbTab_w"> -->
						<span
							class="bbTab p-r fs90 lh-1 px-3 py-3 flex-1 d-flex gap-1 ai-c jc-c {!tab.url && _activeInternal && (_activeInternal == tab.path || _activeInternal == tab.name)
								? 'active'
								: ''}"
							role="button"
							tabindex="0"
							on:click|preventDefault={() => handleActiveTab(tab)}
							on:keyup={(e) => runA11yKeyup(e, handleActiveTab, tab)}
						>
							{#if tab.icon}
								<SvgIcon icon={tab.icon} className="svg-16" iconAlign={tab.iconAlign ? tab.iconAlign : ''} size={tab.iconSize} />
							{/if}
							{tab.title}
						</span>
						<!-- </div> -->
					{/if}
				{/if}
			{/each}
			{#if mobileKind == 'nav'}
				<span class="nav_active_bg" class:opacity-0={!isMounted || !showNavSelected} />
			{/if}
		</div>
	{/if}
</Device>

<style>
	.bbTab_w {
		display: flex;
		width: 100%;
	}
	.bbTabs:not(.nav) .bbTab {
		color: var(--text-color) !important;
		padding: 15px 20px;
		text-decoration: none !important;
		font-weight: 600;
	}
	.bbTab:not(.nav).active,
	.bbTab:not(.nav):hover {
		color: var(--bg-primary-text) !important;
	}

	.bbTabs.full {
		width: 100%;
	}
	.bbTabs.full:not(.side) .bbTab {
		flex: 1;
	}

	.bbTabs:not(.full) {
		position: relative;
	}

	.bbTabs:not(.side) .bbTab.active,
	.bbTabs:not(.side) .bbTab:hover,
	.bbTabs.sub .bbTab.active,
	.bbTabs.sub .bbTab:hover {
		color: var(--text-color) !important;
	}

	.bbTabs:not(.side):not(.nav) .bbTab:after,
	.bbTabs.sub:not(.nav) .bbTab:after {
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

	.bbTabs:not(.side):not(.nav) .bbTab.active:after,
	.bbTabs.sub:not(.nav) .bbTab.active:after {
		height: 3px;
		background: var(--bg-primary);
		bottom: -1px;
		z-index: 3;
	}

	:global(.bbTab[disabled]) {
		opacity: 0.5;
		pointer-events: none;
		filter: grayscale(1);
	}

	.slider {
		overflow-x: auto;
		overflow-y: hidden;
	}

	.slider > span:not(.bbTab_gn) {
		flex-basis: 1;
		flex-shrink: 0;
		color: #515b6c !important;
		font-size: 14px;
		font-weight: 600;
		text-decoration: none !important;
	}

	.slider > span:not(.bbTab_gn).active {
		border-color: var(--bg-primary);
	}

	.wd100 {
		max-width: 82vw;
	}
	/* have issue with width */

	/* DESKTOP SIDEBAR and SUB CSS */
	.bbTabs.side {
		padding-right: 25px;
		display: table !important;
	}
	.bbTabs.side.wideLayout > span:not(.bbTab_gn) {
		display: block;
		position: relative;
		width: 100%;
		float: none;
		padding-left: 15px;
		clear: both;
		border: none;
		font-size: 14px;
		border-radius: 5px;
		background: var(--bg-white);
		margin-bottom: 5px;
	}

	.bbTabs.side:not(.wideLayout) > span:not(.bbTab_gn) {
		display: block;
		position: relative;
		width: 100%;
		float: none;
		padding-left: 15px;
		clear: both;
		border: none;
		font-size: 14px;
		border-radius: 5px;
		background: var(--bg-white);
		margin-bottom: 10px;
		box-shadow: var(--shadow-ticket);
	}
	.bbTabs.side:not(.wideLayout) > span:not(.bbTab_gn).active:after {
		left: 100%;
		top: 50%;
		border: solid transparent;
		content: ' ';
		height: 0;
		width: 0;
		position: absolute;
		pointer-events: none;
		border-color: none;
		border-width: 8px;
		margin-top: -8px;
	}
	.bbTabs.side:not(.wideLayout) > span:not(.bbTab_gn).active:after {
		left: 100%;
		top: 50%;
		border: solid transparent;
		content: ' ';
		height: 0;
		width: 0;
		position: absolute;
		pointer-events: none;
		border-color: none;
		border-width: 8px;
		margin-top: -8px;
	}

	.bbTabs.side > span:not(.bbTab_gn).active:after {
		border-left-color: var(--bg-primary);
	}

	.bbTab_gn:not(:first-of-type) {
		margin-top: 20px;
	}

	.bbTabComponent.side {
		width: 100%;
		padding: 0;
	}

	.bbTabBox {
		display: none;
	}
	.bbTabBox.active {
		display: flex;
	}

	:global(.switch_tab_box_inr > div) {
		max-width: 100%;
	}
	.bbTabComponent:not(.pages) .bbTabBox.active > .switch_tab_box_inr {
		border: 1px solid var(--border-color);
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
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
		.bbTabs:not(.side) .bbTab {
			padding: 18px 25px;
			text-align: center;
			border: none !important;
			position: relative;
		}

		.bbTabs:not(.side) .bbTab:hover:after,
		.bbTabs.sub .bbTab:hover:after {
			height: 3px;
			background: var(--bg-primary);
			bottom: -1px;
			z-index: 3;
		}
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 767px) {
		/* NAV MODE */
		.bbTabs.nav {
			position: relative;
			background: var(--bg-default);
			padding: 4px;
		}

		.bbTabs.nav .bbTab {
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
		}
		.bbTabs.nav .bbTab.active {
			color: var(--text-color);
		}
		:global(.bbTabs.nav .bbTab svg) {
			transition: all 0.15s ease;
		}
		:global(.bbTabs.nav .bbTab.active svg) {
			fill: var(--bg-primary);
		}

		.mount .nav_active_bg {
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

		.bbTabMobTitle {
			color: var(--text-color) !important;
			display: block;
			clear: both;
			font-size: 15px;
			line-height: 16px;
			border: 1px solid var(--border-color);
			border-radius: 5px;
			/* box-shadow: 0 7px 24px -12px rgba(40, 77, 165, 0.3); */
			margin-bottom: 5px;
			position: relative;
			text-decoration: none !important;
			line-height: 1 !important;
		}
		:global(.bbTabMobTitle > svg) {
			fill: var(--text-muted);
		}

		.bbTab_gn:not(:first-of-type) {
			margin-top: 25px;
		}
		/* ACCORDIONS */
		.bbTabComponent:not(.pages) .bbTabBox.active > .bbTabMobTitle.bbTabMobTitle:after {
			transform: rotate(180deg);
			-webkit-transform: rotate(180deg);
		}
		.bbTabComponent:not(.pages) .bbTabBox.active > .bbTabMobTitle {
			color: var(--link-color) !important;
			margin-bottom: 0;
			border-bottom: none;
			border-bottom-left-radius: 0;
			border-bottom-right-radius: 0;
		}

		.bbTabComponent:not(.pages) .bbTabMobTitle:after {
			content: '';
			display: block;
			width: 18px;
			height: 16px;
			background: url('/assets/content/icons/arrow-down.svg') center center no-repeat;
			background-size: 14px;
			position: absolute;
			top: calc(50% - 7px);
			right: 15px;
			transform: none;
			-webkit-transform: none;
			transition: all 0.3s ease;
			-webkit-transition: all 0.3s ease;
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
