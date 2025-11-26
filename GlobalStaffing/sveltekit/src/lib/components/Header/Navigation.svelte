<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { afterNavigate } from '$app/navigation';
	import { fly } from 'svelte/transition';
	import { navigationInterface, Navigation } from '$lib/components/Header/services';
	import { SvgIcon } from '$lib/services/elements';
	import { page } from '$app/stores';
	import { route } from '$lib/services/utilities/stores';
	import SmoothScrollbar from 'smooth-scrollbar';
	import Storage from '$lib/services/utilities/storage';
	import { device } from '$lib/services/utilities/general';
	import { handleWizardOpen } from '$lib/components/Header/Header.svelte';

	export let navigationFull = true;
	export let hoverNav = false;
	export let floatingMode = false;
	export let className = '';

	const storage = new Storage();
	let isMounted = false;
	export let navigation: HTMLDivElement;
	let navigationInner: HTMLDivElement;
	let scrollBar;
	let manuallyToggledGroups = new Set<string>();
	let documentListener: ((e: MouseEvent) => void) | null = null;
	let hoverTimeout: NodeJS.Timeout | null = null;

	// Clean up function for document listener
	function cleanupDocumentListener() {
		if (documentListener) {
			document.removeEventListener('mousemove', documentListener);
			documentListener = null;
		}
		if (hoverTimeout) {
			clearTimeout(hoverTimeout);
			hoverTimeout = null;
		}
	}

	$: if (hoverNav) {
		if (!documentListener && navigation) {
			documentListener = (e: MouseEvent) => {
				const rect = navigation.getBoundingClientRect();
				const buffer = 20;
				if (e.clientX < rect.left - buffer || e.clientX > rect.right + buffer || e.clientY < rect.top - buffer || e.clientY > rect.bottom + buffer) {
					if (!hoverTimeout) {
						hoverTimeout = setTimeout(() => {
							hoverNav = false;
							cleanupDocumentListener();
						}, 100);
					}
				} else {
					if (hoverTimeout) {
						clearTimeout(hoverTimeout);
						hoverTimeout = null;
					}
				}
			};
			document.addEventListener('mousemove', documentListener);
		}
	} else {
		cleanupDocumentListener();
	}

	onMount(() => {
		navigationInterface.set(new Navigation());
		$navigationInterface.generalMenus.active = storage.getCookie('generalMenus') === 'true' ? true : storage.getCookie('generalMenus') === null ? true : false;
		$navigationInterface.backofficeMenus.active = storage.getCookie('backofficeMenus') === 'true';
		$navigationInterface.settingsMenus.active = storage.getCookie('settingsMenus') === 'true';
		$navigationInterface.miningMenus.active = storage.getCookie('miningMenus') === 'true';

		isMounted = true;
		checkGroups();

		return () => {
			cleanupDocumentListener();
		};
	});

	$: isActive = (path: string) => {
		let active = false;
		if ($page.url.pathname.split('?')[0] === path && path !== '/') {
			active = true;
		} else if ($page.url.pathname === path && path === '/') {
			active = true;
		} else if (!active && Array.isArray($page.data.tabs) && $page.data.tabs?.length && $page.url.pathname.split('/').length > 3) {
			const pagePathCutByOne = $page.url.pathname
				.split('/')
				.slice(0, $page.url.pathname.split('/').length - 1)
				.join('/');
			// console.log('%csrc\lib\components\Header\Navigation.svelte:46 pagePathCutByOne', 'color: #007acc;', pagePathCutByOne);
			if (pagePathCutByOne === path) {
				active = true;
			} else if (
				pagePathCutByOne ===
				path
					.split('/')
					.slice(0, path.split('/').length - 1)
					.join('/')
			) {
				active = true;
			}
		}

		return active;
	};

	afterNavigate(() => {
		checkGroups();
		return true;
	});

	const checkGroups = () => {
		let route = $page.url.pathname.split('?')[0];
		const checkMenuGroup = (menus: any[]) => {
			if (Array.isArray($page.data.tabs) && $page.data.tabs?.length && $page.url.pathname.split('/').length > 2) {
				return menus.some((menu) => {
					const menuPath = menu.route.split('?')[0];
					const menuPathCutByOne = menuPath
						.split('/')
						.slice(0, menuPath.split('/').length - 1)
						.join('/');
					const pathCutByOne = route
						.split('/')
						.slice(0, route.split('/').length - 1)
						.join('/');
					let r = false;
					if (menuPath === route) {
						r = true;
					} else if (menuPath === pathCutByOne) {
						r = true;
					} else if (
						menuPathCutByOne ===
						pathCutByOne
							.split('/')
							.slice(0, route.split('/').length - 1)
							.join('/')
					) {
						r = true;
					}

					return r;
				});
			}
			return menus.some((menu) => menu.route === route);
		};
		const menuGroups = Object.keys($navigationInterface).filter((key) => $navigationInterface[key] && Array.isArray($navigationInterface[key].menus));
		menuGroups.forEach((groupKey) => {
			const group = $navigationInterface[groupKey];
			const wasManuallySet = storage.getCookie(groupKey) === 'true';

			if (checkMenuGroup(group.menus)) {
				// Only set active if not manually toggled
				if (!manuallyToggledGroups.has(groupKey)) {
					$navigationInterface[groupKey].active = true;
					$navigationInterface[groupKey]._groupactive = true;
				}
			} else if (!wasManuallySet) {
				$navigationInterface[groupKey].active = false;
				$navigationInterface[groupKey]._groupactive = false;
			} else {
				$navigationInterface[groupKey]._groupactive = false;
			}
		});
	};

	const handleSubMenuToggle = (groupKey: string) => {
		const group = $navigationInterface[groupKey] ?? undefined;
		if (group) {
			$navigationInterface[groupKey].active = !group.active;
			if (group.active) {
				manuallyToggledGroups.add(groupKey);
			} else {
				manuallyToggledGroups.delete(groupKey);
			}
			storage.setCookie(groupKey, $navigationInterface[groupKey].active || '', 60 * 60 * 24 * 30 * 365);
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

	$: if (navigation) {
		if (floatingMode) {
			createScrollBar(navigation);
		}
	}
</script>

{#if isMounted}
	<div
		id="navigation"
		bind:this={navigation}
		class="d-flex flex-column flex-1 {className}"
		class:navFull={navigationFull}
		class:ai-c={!navigationFull}
		class:floatingMode
		class:hoverNav
		on:mouseenter={() => {
			if (hoverTimeout) {
				clearTimeout(hoverTimeout);
				hoverTimeout = null;
			}
		}}
		role="navigation"
		aria-label="Main navigation"
	>
		<div bind:this={navigationInner} class="navInner w100 d-flex flex-column gap-1">
			<div class="menuGroup d-flex flex-column mb-2">
				{#each $navigationInterface.mainMenus.menus as menu, index}
					{#if menu.visibility === true || menu.visibility === undefined}
						<a href={menu.route} class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs95 lh-md d-flex gap-2" class:active={isActive(menu.route ?? '')}>
							<SvgIcon icon={menu.icon} size={16} />
							{#if navigationFull || hoverNav}
								<span in:fly|global={{ y: 10, delay: 100 + index * 15 }} class="lh-1">
									{menu.title}
								</span>
							{/if}
						</a>
					{/if}
				{/each}
			</div>

			{#if $navigationInterface.generalMenus.visibility}
				<div class="menuGroup d-flex flex-column" class:active={$navigationInterface.generalMenus.active} class:groupActive={$navigationInterface.generalMenus._groupactive}>
					<span
						class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs95 lh-md d-flex gap-2 c-p text-muted"
						on:click={() => handleSubMenuToggle('generalMenus')}
						on:keyup={(e) => e.key === 'Enter' && handleSubMenuToggle('generalMenus')}
						role="button"
						tabindex="0"
					>
						{#if navigationFull || hoverNav}
							<div class="d-flex ai-c jc-c gap-2">
								General
								<SvgIcon icon="arrow-down" size={9} className="{$navigationInterface.generalMenus.active ? 'r180' : ''} ms-auto" />
							</div>
						{:else}
							<SvgIcon icon="outline/activity" size={16} />
						{/if}
					</span>
					{#if (navigationFull || hoverNav) && $navigationInterface.generalMenus.active}
						<div class="d-flex flex-column menuGroupSub">
							{#each $navigationInterface.generalMenus.menus as menu, index}
								{#if menu.visibility === true || menu.visibility === undefined}
									<a
										in:fly|global={{ y: 10, delay: 100 + index * 15 }}
										href={menu.route}
										class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs90 lh-md d-flex gap-2"
										class:active={isActive(menu.route ?? '')}
									>
										<SvgIcon icon={menu.icon} size={16} />
										{#if navigationFull || hoverNav}
											{menu.title}
										{/if}
									</a>
								{/if}
							{/each}
						</div>
					{/if}
				</div>
			{/if}

			{#if $navigationInterface.miningMenus.visibility}
				<div class="menuGroup d-flex flex-column" class:active={$navigationInterface.miningMenus.active} class:groupActive={$navigationInterface.miningMenus._groupactive}>
					<span
						class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs95 lh-md d-flex gap-2 c-p text-muted"
						on:click={() => handleSubMenuToggle('miningMenus')}
						on:keyup={(e) => e.key === 'Enter' && handleSubMenuToggle('miningMenus')}
						role="button"
						tabindex="0"
					>
						{#if navigationFull || hoverNav}
							<div class="d-flex ai-c jc-c gap-2">
								Mining
								<SvgIcon icon="arrow-down" size={9} className="{$navigationInterface.miningMenus.active ? 'r180' : ''} ms-auto" />
							</div>
						{:else}
							<SvgIcon icon="outline/cpu" size={16} />
						{/if}
					</span>
					{#if (navigationFull || hoverNav) && $navigationInterface.miningMenus.active}
						<div class="d-flex flex-column menuGroupSub">
							{#each $navigationInterface.miningMenus.menus as menu, index}
								{#if menu.visibility === true || menu.visibility === undefined}
									<a href={menu.route} class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs90 lh-md d-flex gap-2" class:active={isActive(menu.route ?? '')}>
										<SvgIcon icon={menu.icon} size={16} />
										{#if navigationFull || hoverNav}
											{menu.title}
										{/if}
									</a>
								{/if}
							{/each}
						</div>
					{/if}
				</div>
			{/if}

			{#if $navigationInterface.backofficeMenus.visibility}
				<div class="menuGroup d-flex flex-column" class:active={$navigationInterface.backofficeMenus.active} class:groupActive={$navigationInterface.backofficeMenus._groupactive}>
					<span
						class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs95 lh-md d-flex gap-2 c-p text-muted"
						on:click={() => handleSubMenuToggle('backofficeMenus')}
						on:keyup={(e) => e.key === 'Enter' && handleSubMenuToggle('backofficeMenus')}
						role="button"
						tabindex="0"
					>
						{#if navigationFull || hoverNav}
							<div class="d-flex ai-c jc-c gap-2">
								Backoffice
								<SvgIcon icon="arrow-down" size={9} className="{$navigationInterface.backofficeMenus.active ? 'r180' : ''} ms-auto" />
							</div>
						{:else}
							<SvgIcon icon="outline/api-app" size={16} />
						{/if}
					</span>
					{#if (navigationFull || hoverNav) && $navigationInterface.backofficeMenus.active}
						<div class="d-flex flex-column menuGroupSub">
							{#each $navigationInterface.backofficeMenus.menus as menu, index}
								{#if menu.visibility === true || menu.visibility === undefined}
									<a
										in:fly|global={{ y: 10, delay: 100 + index * 15 }}
										href={menu.route}
										class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs90 lh-md d-flex gap-2"
										class:active={isActive(menu.route ?? '')}
									>
										<SvgIcon icon={menu.icon} size={16} />
										{#if navigationFull || hoverNav}
											{menu.title}
										{/if}
									</a>
								{/if}
							{/each}
						</div>
					{/if}
				</div>
			{/if}

			{#if $navigationInterface.settingsMenus.visibility}
				<div class="menuGroup d-flex flex-column gap-1" class:active={$navigationInterface.settingsMenus.active} class:groupActive={$navigationInterface.settingsMenus._groupactive}>
					<span
						class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs95 lh-md d-flex gap-2 c-p text-muted"
						on:click={() => handleSubMenuToggle('settingsMenus')}
						on:keyup={(e) => e.key === 'Enter' && handleSubMenuToggle('settingsMenus')}
						role="button"
						tabindex="0"
					>
						<!-- <SvgIcon icon="outline/settings" size={16} /> -->
						{#if navigationFull || hoverNav}
							<div class="d-flex ai-c jc-c gap-2">
								Settings
								<SvgIcon icon="arrow-down" size={9} className="{$navigationInterface.settingsMenus.active ? 'r180' : ''} ms-auto" />
							</div>
						{:else}
							<SvgIcon icon="outline/settings" size={16} />
						{/if}
					</span>

					{#if (navigationFull || hoverNav) && $navigationInterface.settingsMenus.active}
						<div class="d-flex flex-column menuGroupSub">
							{#each $navigationInterface.settingsMenus.menus as menu, index}
								{#if menu.visibility === true || menu.visibility === undefined}
									<a
										in:fly|global={{ y: 10, delay: 100 + index * 15 }}
										href={menu.route}
										class="menuItem text-truncate px-2 py-2 d-flex ai-c jc-s b-r fs90 lh-md d-flex gap-2"
										class:active={isActive(menu.route ?? '')}
									>
										<SvgIcon icon={menu.icon} size={16} />
										{#if navigationFull || hoverNav}
											{menu.title}
										{/if}
									</a>
								{/if}
							{/each}
						</div>
					{/if}
				</div>
			{/if}
		</div>
	</div>
{/if}

<style>
	.menuItem {
		font-weight: 500;
		color: var(--text-default);
	}
	.menuItem.active {
		background: var(--bg-navigation-active);
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		#navigation {
			padding-top: 15px;
			padding-left: 9px;
			padding-right: 9px;

			height: 100%;
		}
		#navigation .navInner {
			padding-bottom: 80px;
		}

		#navigation:not(.navFull) .menuGroup.groupActive {
			background: var(--bg-navigation-active);
			border-radius: var(--border-radius);
		}

		#navigation.floatingMode {
			padding-top: 15px;
			padding-left: 9px;
			padding-right: 9px;
		}
		.hoverNav .navInner {
			position: absolute;
			left: 0;
			top: 0;
			z-index: 5;
		}
		:global(#bbAppShellNav .scroll-content) {
			display: flex;
			flex-direction: column;
			gap: 5px;
			width: 100%;
		}
		.menuGroup {
			gap: 2px;
			user-select: none;
		}
		.menuGroup.active > .menuItem {
			position: relative;
			z-index: 2;
		}
		.menuItem:hover {
			background: var(--bg-navigation-active);
		}

		.menuGroupSub {
			padding-left: 20px;
			gap: 2px;
		}

		.menuGroupSub a {
			position: relative;
			overflow: visible;
		}
		.menuGroupSub a::before {
			width: 27px;
			height: 50px;
			content: '';
			position: absolute;
			left: -10px;
			top: calc(-50% - 14px);
			border-left: 1.5px solid var(--border-color);
			border-bottom: 1.5px solid var(--border-color);
			border-radius: 6px;
			clip-path: inset(10px 15px 0 0);
			z-index: 1;
		}
		.menuGroupSub:first-of-type a:first-of-type::before {
			clip-path: inset(25px 15px 0 0);
		}
	}
</style>
