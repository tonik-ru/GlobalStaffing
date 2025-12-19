<script lang="ts">
	import { eActiveStatus } from '$lib/services/misc/types';
	import { accountInformation, userAccounts, customersList, storeUpdate } from '$lib/services/utilities/stores';
	import Data from '$lib/services/utilities/data';
	import Storage from '$lib/services/utilities/storage';
	import { SvgIcon, Link } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device } from '$lib/services/utilities/general';

	export let deviceType: any = undefined;

	let settings;

	const storage = new Storage();
	const dt = new Data();

	let showSubMenu = false;
	let inSubMenu = false;
	let preventClose = false;
	let subID;
	let subTmr: NodeJS.Timeout;
	const subMenu = (el) => {
		el.onmouseover = () => {
			clearTimeout(subTmr);
			subTmr = setTimeout(() => {
				subID = el.dataset.id;
				showSubMenu = true;
				inSubMenu = false;
				document.addEventListener('click', documentClick, true);
			}, 100);
		};
		el.onmouseout = (event: any) => {
			clearTimeout(subTmr);
			subTmr = setTimeout(() => {
				if (preventClose) return;
				showSubMenu = false;
				document.removeEventListener('click', documentClick, true);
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
			if (preventClose) return;
			inSubMenu = false;
			showSubMenu = false;
		}, 300);
	};

	const mobileSwitchScreen = async () => {
		switchComponent = (await import('../modals/PageEmpty.svelte')).default;
		modalOpen = true;
	};

	const documentClick = (event: any) => {
		try {
			let bbSubMenu = document.querySelector('.bbSubMenu');
			let target = event.target;
			if (target != bbSubMenu && !target.closest('.bbSubMenu') && !target.closest('.bbUser') && !target.closest('.bbCSw')) {
				if (preventClose) return;
				showSubMenu = false;
			}
		} catch (ex) {
			console.log(ex);
		}
	};

	let customers;
	const getCustomers = async () => {
		if ($userAccounts === undefined) {
			settings = await dt.download('sessionSettings', { customers: true }, { store: false, loader: false });
			customers = settings['customerList'];
			$userAccounts = customers;
			await storeUpdate(customersList, customers, { replace: true });
		}
	};

	let switchComponent: any = undefined;
	let modalOpen = false;
	let modalData: any = undefined;
	onMount(async () => {
		if ($device.desktop) {
			switchComponent = (await import('./CustomersList.svelte')).default;
		}
	});

	$: if (showSubMenu) {
		getCustomers();
	}
</script>

{#if deviceType.desktop || $device.deviceSizeID === 2}
	<div class="bbCSw relative flex items-center gap-2" use:subMenu>
		{#if $accountInformation}
			<div class="w-full! flex flex-row items-center gap-2">
				{#if $accountInformation.customerState === eActiveStatus.Active}
					<span class="bbCSw_usr_ic bg-default br-100 flex items-center justify-center">
						<SvgIcon icon="user-full" size={12} className="text-muted" />
					</span>
				{:else}
					<span class="bbCSw_usr_ic bg-default br-100 bg-warning flex items-center justify-center" data-tip="Your account is not active. Please contact support.">
						<SvgIcon icon="warning-black" size={14} className="text-white" />
					</span>
				{/if}
				<span class="w-full! t-8 bbCSw_fn flex flex-1 flex-col" style="max-width:150px;">
					{$accountInformation.firstName}
					{#if $accountInformation.customerName}
						<span class="clear w-full! t-4 fs80 flex">{$accountInformation.customerName}</span>
					{/if}
				</span>
			</div>
			<div class="bbCSw_ar_w flex flex-1 items-center">
				<SvgIcon className="bbCSw_ar" icon="arrow-down" size={10} />
			</div>
		{/if}

		{#if showSubMenu}
			<div
				use:subMenuEnter
				in:fly={{ y: 25, duration: 200, easing: quadIn }}
				on:mouseenter={subMenuEnter}
				on:mouseleave={subMenuLeave}
				role="menu"
				tabindex="0"
				class="bbSubMenu b-r bg-frame shadow-menu p0 z5 wfc absolute flex flex-col self-start"
				style="top:102%;right:0px"
			>
				{#if switchComponent}
					<svelte:component this={switchComponent} customers={$userAccounts} bind:preventCompClose={preventClose} bind:compTimer={subTmr} on:closeMenu={() => (showSubMenu = false)} />
				{:else}
					<SvgIcon icon="/nopack/animated-fixed-loader" size="sm" className="AlignCenter my-3" />
				{/if}
			</div>
		{/if}
	</div>
{:else}
	<Link icon="/nopack/multicolor/mc-switch" iconSize="xxs" onClick={mobileSwitchScreen} />
{/if}

{#if $device.mobile && switchComponent}
	<svelte:component this={switchComponent} bind:open={modalOpen} data={modalData} />
{/if}

<style>
	.bbCSw {
		min-width: 190px;
		cursor: pointer;
		min-height: 100%;
	}
	.bbCSw_fn {
		font-size: 14px;
		line-height: 14px;
	}
	.bbCSw_b {
		font-size: 12px;
		line-height: 11px;
	}
	.bbCSw_ar_w {
		min-width: 20px;
	}

	:global(.bbCSw:hover .bbCSw_ar) {
		transform: rotate(180deg);
	}
	.bbSubMenu {
		min-width: 350px;
		cursor: initial;
		max-height: 70vh;
		height: fit-content;
		min-height: fit-content;
	}
	.bbCSw_usr_ic {
		width: 28px;
		height: 28px;
	}
</style>
