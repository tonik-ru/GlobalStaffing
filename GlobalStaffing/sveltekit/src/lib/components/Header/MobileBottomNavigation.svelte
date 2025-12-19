<script lang="ts">
	import { page } from '$app/stores';
	import { SvgIcon } from '$lib/services/elements';
	import { navigationInterface } from '$lib/components/Header/services';
	import { goto } from '$app/navigation';
	import { device } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';
	import Hamburger from './Hamburger.svelte';

	export let floating = true;

	$: allowMenus = $device.pwa_standalone && !$page.url.pathname.includes('login') && !$page.url.pathname.includes('register') && !$page.url.pathname.includes('kyc');
	$: isActive = (path: string) => {
		let active = false;
		if ($route.travelling && $route.navigation?.to?.url.pathname === path) {
			active = true;
		} else if ($page.url.pathname.split('?')[0] === path && path !== '/') {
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
</script>

{#if allowMenus}
	<div id="bbMobileBottomNavigation" class="w-full! mbn_bgblur ns flex px-3 pb-3 {floating ? 'fixed' : 'relative'}" class:floating style="height:85px; left:0; bottom:0; z-index:2;">
		{#each $navigationInterface.mobileBottomNavigation.menus as menu, index}
			{#if menu.visibility === true || menu.visibility === undefined}
				<span on:click={() => goto(menu.route ?? '')} class="item flex flex-1 flex-col items-center justify-center gap-2 px-2" class:active={isActive(menu.route ?? '')}>
					<SvgIcon icon={menu.icon} size={20} />
					<span class="item_title lh-1">
						{menu.title}
					</span>
				</span>
			{/if}
		{/each}
		<span class="item relative flex flex-1 flex-col items-center justify-center gap-2 px-2" style=" padding-top:28px;">
			<Hamburger className="flex-shrink-0 self-center z5 absolute flex items-start justify-center" style="top:0; background:none; height:55px; padding-top:10px; width:45px;" />
			<span class="item_title lh-1"> Menu </span>
		</span>
	</div>
{/if}

<style>
	.mbn_bgblur {
		background: rgba(255, 255, 255, 0.7);
		-webkit-backdrop-filter: blur(9px);
		backdrop-filter: blur(9px);
		border-top: 1px solid #60606020;
		-ms-touch-action: manipulation;
		touch-action: manipulation;
	}
	.mbn_bgblur.floating {
		box-shadow: 0 -2px 36px 18px rgb(255 255 255 / 65%);
	}

	:global(html[data-theme='dark'] .mbn_bgblur) {
		background: rgba(0, 0, 0, 0.747) !important;
		border-top: 1px solid #00000093 !important;
	}
	:global(html[data-theme='dark'] .mbn_bgblur.floating) {
		box-shadow: 0 -2px 36px 18px rgba(0, 0, 0, 0.4) !important;
	}

	.mbn_bgblur .item {
		color: var(--text-muted);
		font-weight: 500;
		-ms-touch-action: manipulation;
		touch-action: manipulation;
	}
	:global(.mbn_bgblur .item svg) {
		display: block !important;
		height: 30px;
		margin-bottom: 2px;
	}

	.mbn_bgblur .item.active {
		color: var(--bg-primary);
	}

	.item_title {
		font-size: 11px;
	}
</style>
