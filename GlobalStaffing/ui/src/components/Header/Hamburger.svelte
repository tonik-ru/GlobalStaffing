<script lang="ts">
	import { Label, SvgIcon, Device, Button } from '../../services/elements';
	import { fly } from 'svelte/transition';
	import { quadInOut } from 'svelte/easing';
	import { userLogoff, switchUser } from '../Login/services';
	import { accountInformation } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { FormatString } from '../../services/utilities/format';
	import { onMount, onDestroy } from 'svelte';
	import { userInformation } from './services';
	import Storage from '../../services/utilities/storage';
	import { device, isProduction } from '../../services/utilities/general';
	import { goto } from '@roxi/routify';

	const storage = new Storage();

	export let className = '';
	export let hamburgerActive = false;
	export let passFunction = undefined;

	let active = false;
	let hamSize = 30;
	let modalComponent;
	let body = document.body;

	const handleClick = () => {
		active = !active;
		hamburgerActive = active;
		if (active) {
			import('./../elements/Modal.svelte').then((component) => {
				modalComponent = component.default;
			});
			if (body) body.classList.add('ham');
		} else {
			if (body) body.classList.remove('ham');
		}
	};

	let userClipboard = '';
	onMount(async () => {
		userClipboard = await userInformation();
	});

	const handleClose = () => {
		hamburgerActive = false;
		active = false;
		if (body) body.classList.remove('ham');
	};

	onDestroy(async () => {
		handleClose();
	});

	const handleGoTo = (path) => {
		if (Array.isArray(path)) {
			$goto(path[0], path[1]);
		} else {
			$goto(path);
		}
		hamburgerActive = false;
	};
</script>

<div class="bbHam {className}">
	<svg class="ham hamRotate ham1" viewBox="0 0 100 100" width={hamSize} class:active on:click={handleClick}>
		<path
			class="line top"
			d="m 30,33 h 40 c 0,0 9.044436,-0.654587 9.044436,-8.508902 0,-7.854315 -8.024349,-11.958003 -14.89975,-10.85914 -6.875401,1.098863 -13.637059,4.171617 -13.637059,16.368042 v 40" />
		<path class="line middle" d="m 30,50 h 40" />
		<path
			class="line bottom"
			d="m 30,67 h 40 c 12.796276,0 15.357889,-11.717785 15.357889,-26.851538 0,-15.133752 -4.786586,-27.274118 -16.667516,-27.274118 -11.88093,0 -18.499247,6.994427 -18.435284,17.125656 l 0.252538,40" />
	</svg>
</div>

{#if hamburgerActive && active && modalComponent}
	<svelte:component this={modalComponent} bind:open={active} width="700" kind="crystal" topMargin={$device.desktop ? 70 : 0} message singleAction on:close={handleClose}>
		<div class="ns">
			<Device type="mobile">
				<div class="mt-3 mb-4 d-flex justify-content-between align-items-center bg-lightgrey b-r p-3 gap-2 flex-row">
					<span class="d-flex flex-row align-items-center gap-2">
						<div class="d-flex flex-column gap-x-2">
							<span class="t-6">{$accountInformation.firstName}</span>
							<span class="fs70 db w100 text-muted text-start lh-1">{$accountInformation.customerName}</span>
						</div>
						<Button icon="clipboard" size="sm" kind="white" clipboard={userClipboard} />
					</span>
				</div>
			</Device>

			<Label text="Account" className="w100" />

			<div class="hamMenuGrid">
				<div
					in:fly={{ y: 15, delay: 100, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => handleGoTo('/')}>
					<SvgIcon icon="/nopack/multicolor/mc-wallet" className="mb-3" size="sm" />
					<span class="t-6 fs90">Dashboard</span>
				</div>
				{#if $permissions.activity}
					<div
						in:fly={{ y: 15, delay: 100, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
						on:click={() => handleGoTo('/activity')}>
						<SvgIcon icon="/nopack/multicolor/mc-recurringdeposit" className="mb-3" size="sm" />
						<span class="t-6 fs90">Activity</span>
					</div>
				{/if}
				{#if $permissions.reports}
					<div
						in:fly={{ y: 15, delay: 300, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo('/reports')}>
						<SvgIcon icon="/nopack/multicolor/mc-recurringdeposit" className="mb-3" size="sm" />
						<span class="t-6 fs90">Reports</span>
					</div>
				{/if}
				<div
					in:fly={{ y: 15, delay: 120, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => handleGoTo('/settings')}>
					<SvgIcon icon="/nopack/multicolor/mc-settings" className="mb-3" size="sm" />
					<span class="t-6 fs90">Settings</span>
				</div>
				<div
					in:fly={{ y: 15, delay: 140, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => {
						hamburgerActive = false;
						switchUser();
					}}>
					<SvgIcon icon="/nopack/multicolor/mc-switch" className="mb-3" size="sm" />
					<span class="t-6 fs90">Switch Customer</span>
				</div>
				<div
					in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => {
						hamburgerActive = false;
						userLogoff(false, true, false);
					}}>
					<SvgIcon icon="/nopack/multicolor/mc-logoff" className="mb-3" size="sm" />
					<span class="t-6 fs90">Logoff</span>
				</div>
			</div>

			{#if $permissions.pay || $permissions.transfer || $permissions.invoices || $permissions.bankWithdrawal || $permissions.wire || $permissions.deposit || $permissions.giftCards}
				<Label text="Payments & Transfers" className="w100 mt-4 dti" />
			{/if}

			<div class="hamMenuGrid">
				<!-- TEMPORARY UNTIL MOBILE WIZARDS ARE POLISHED-->
				{#if $permissions.pay}
					<div
						in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => {
							hamburgerActive = false;
							passFunction = 'wizard-1';
						}}>
						<SvgIcon icon="/nopack/multicolor/mc-paybills" className="mb-3" size="sm" />
						<span class="t-6 fs90">Pay</span>
					</div>
				{/if}

				{#if $permissions.transfer}
					<div
						in:fly={{ y: 15, delay: 180, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => {
							hamburgerActive = false;
							passFunction = 'wizard-0';
						}}>
						<SvgIcon icon="/nopack/multicolor/mc-transfer" className="mb-3" size="sm" />
						<span class="t-6 fs90">Transfer</span>
					</div>
				{/if}

				{#if $permissions.invoices}
					<div
						in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo('/invoices')}>
						<SvgIcon icon="/nopack/multicolor/mc-paybills" className="mb-3" size="sm" />
						<span class="t-6 fs90">Request</span>
					</div>
				{/if}

				{#if $permissions.giftCards}
					<div
						in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo(['/v0/[any]', { any: 'giftcards' }])}>
						<SvgIcon icon="/nopack/multicolor/mc-giftcards" className="mb-3" size="sm" />
						<span class="t-6 fs90">Gift Cards</span>
					</div>
				{/if}

				{#if $permissions.deposit}
					<div
						in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo(['/v0/[any]', { any: 'deposits' }])}>
						<SvgIcon icon="/nopack/multicolor/mc-deposit" className="mb-3" size="sm" />
						<span class="t-6 fs90">Deposit</span>
					</div>
				{/if}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="hamMenuGrid">
				{#if $permissions.accounts}
					<div
						in:fly={{ y: 15, delay: 270, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo(['/v0/[any]', { any: 'accounts' }])}>
						<!-- on:click={() => handleGoTo("/accounts")}> -->
						<SvgIcon icon="/nopack/multicolor/mc-accounts" className="mb-3" size="sm" />
						<span class="t-6 fs90">Wallets</span>
					</div>
				{/if}
				<div
					in:fly={{ y: 15, delay: 280, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
					on:click={() => handleGoTo('/settings/users')}>
					<SvgIcon icon="/nopack/multicolor/mc-users" className="mb-3" size="sm" />
					<span class="t-6 fs90">Users</span>
				</div>
				{#if $permissions.newCustomer}
					<div
						in:fly={{ y: 15, delay: 290, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo(['/v0/[any]', { any: 'newcustomer' }])}>
						<SvgIcon icon="/nopack/multicolor/mc-newcustomer" className="mb-3" size="sm" />
						<span class="t-6 fs90">New Customer</span>
					</div>
				{/if}
				{#if $permissions.NFTView || $permissions.NFTEdit}
					<div
						in:fly={{ y: 15, delay: 260, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => handleGoTo('/wattum')}>
						<SvgIcon icon="/nopack/multicolor/mc-scheduledpay" className="mb-3" size="sm" />
						<span class="t-6 fs90">Wattum</span>
					</div>
				{/if}
			</div>

			<Label text="Help" className="w100" />

			<div class="hamMenuGrid">
				<div
					in:fly={{ y: 15, delay: 100, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center"
					on:click={() => handleGoTo('/helpdesk')}>
					<SvgIcon icon="/nopack/multicolor/mc-users" className="mb-3" size="sm" />
					<span class="t-6 fs90">Help Desk</span>
				</div>
			</div>

			{#if $permissions.exchanges || $permissions.proxies || $permissions.compliance || $permissions.blockedIPs || $permissions.reserves || $permissions.cashflow || $permissions.adhoc}
				<Label text="Backoffice" className="w100 mt-4 dti" />

				<div class="hamMenuGrid">
					{#if $permissions.exchanges}
						<div
							in:fly={{ y: 15, delay: 300, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'exchanges' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-exchanges" className="mb-3" size="sm" />
							<span class="t-6 fs90">Exchanges</span>
						</div>
					{/if}
					{#if $permissions.reserves}
						<div
							in:fly={{ y: 15, delay: 305, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'reserves' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Reserves</span>
						</div>
					{/if}
					{#if $permissions.cashflow}
						<div
							in:fly={{ y: 15, delay: 310, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'cashflow' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Cashflow</span>
						</div>
					{/if}
					{#if $permissions.proxies}
						<div
							in:fly={{ y: 15, delay: 315, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'proxies' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Proxies</span>
						</div>
					{/if}
					{#if $permissions.compliance}
						<div
							in:fly={{ y: 15, delay: 320, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'kyc' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Compliance</span>
						</div>
					{/if}
					{#if $permissions.blockedIPs}
						<div
							in:fly={{ y: 15, delay: 325, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'blockedips' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Blocked IPs</span>
						</div>
					{/if}
					{#if $permissions.adhoc}
						<div
							in:fly={{ y: 15, delay: 330, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => handleGoTo(['/v0/[any]', { any: 'ReportAdhoc' }])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Adhoc Reports</span>
						</div>
					{/if}
				</div>
			{/if}
		</div>
	</svelte:component>
{/if}

<style>
	.hamMenuGrid {
		display: grid;
		grid-template-columns: repeat(4, 1fr);
		grid-column-gap: 15px;
		grid-row-gap: 15px;
		margin: 15px 0;
		cursor: pointer;
	}
	.hamMenuGrid > div:hover {
		box-shadow: var(--shadow-ss);
		background-color: var(--bg-white);
	}
	.hamMenuGrid > div > span {
		text-align: center;
	}
	.ham {
		cursor: pointer;
		-webkit-tap-highlight-color: transparent;
		transition: transform 400ms;
		-moz-user-select: none;
		-webkit-user-select: none;
		-ms-user-select: none;
		user-select: none;
	}
	.hamRotate.active {
		transform: rotate(45deg);
	}
	.hamRotate180.active {
		transform: rotate(180deg);
	}
	.line {
		fill: none;
		transition: stroke-dasharray 400ms, stroke-dashoffset 400ms;
		stroke: var(--text-color);
		stroke-width: 5.5;
		stroke-linecap: round;
	}
	:global(.bbH_dash .line) {
		stroke: var(--bg-primary-text) !important;
	}
	.ham1 .top {
		stroke-dasharray: 40 139;
	}
	.ham1 .bottom {
		stroke-dasharray: 40 180;
	}
	.ham1.active .top {
		stroke-dashoffset: -98px;
	}
	.ham1.active .bottom {
		stroke-dashoffset: -138px;
	}

	@media (max-width: 768px) {
		:global(body.dashboard .bbHam) {
			position: absolute;
			top: 14px;
			left: 18px;
		}
		:global(body.dashboard .bbHam .line) {
			stroke: var(--bg-primary-text) !important;
		}
		.hamMenuGrid {
			grid-template-columns: repeat(3, 1fr);
			grid-column-gap: 15px;
			grid-row-gap: 15px;
			margin: 15px 0;
		}
		:global(.hamMenuGrid > div span) {
			font-size: 12px !important;
		}
		:global(.hamMenuGrid > div svg) {
			width: 26px !important;
			height: 26px !important;
		}
	}
</style>
