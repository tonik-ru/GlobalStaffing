<script lang="ts">
	import { Label, Device, Button, Modal } from '$lib/services/elements';
	import { userLogoff, switchUser } from '../Login/services';
	import { accountInformation, themeData } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { onMount, onDestroy } from 'svelte';
	import { userInformation } from './services';
	import { device, runA11yKeyup } from '$lib/services/utilities/general';
	import { goto } from '$app/navigation';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import Card from './elements/Card.svelte';
	import SvgIcon from '../elements/SvgIcon.svelte';

	export let className = '',
		hamburgerActive = false,
		passFunction = '';

	// modalComponent,
	let active = false,
		hamSize = 30,
		userClipboard = '',
		body = document.body;

	const handleClick = () => {
		active = !active;
		hamburgerActive = active;
		if (active) {
			if (body) body.classList.add('ham');
		} else {
			if (body) body.classList.remove('ham');
		}
	};

	onMount(async () => {
		userClipboard = await userInformation();
	});

	const handleClose = async () => {
		hamburgerActive = false;
		active = false;
		if (body) body.classList.remove('ham');
	};

	onDestroy(async () => {
		await handleClose();
	});

	const handleGoTo = async (path: string | [string, { any: string }]) => {
		await handleClose();
		if (Array.isArray(path)) {
			gotoAdvanced(path[0], path[1]);
		} else {
			goto(path);
		}
	};

	const handleKeyUp = (e: any) => {
		runA11yKeyup(e, handleClick);
	};

	const handleKeyUp2 = (path: string) => (e: any) => {
		runA11yKeyup(e, handleGoTo, path);
	};

	const handleKeyUp3 = (e: any) => {
		runA11yKeyup(e, () => {
			hamburgerActive = false;
			switchUser();
		});
	};

	const handleKeyUp4 = (e: any) => {
		runA11yKeyup(e, () => {
			hamburgerActive = false;
			userLogoff(false, true, false);
		});
	};

	const handleKeyUp5 = (passFunction: string) => (e: any) => {
		runA11yKeyup(e, () => {
			hamburgerActive = false;
			passFunction = passFunction;
		});
	};

	const handleKeyUp6 = (path: string) => (e: any) => {
		runA11yKeyup(e, handleGoTo, [`/v0/${path}`]);
	};
</script>

<div
	class="bbHam {className} tam"
	role="button"
	tabindex="0"
	on:keyup={handleKeyUp}
	on:click|preventDefault|stopPropagation={$device.desktop ? handleClick : undefined}
	on:touchstart|preventDefault|stopPropagation|trusted|nonpassive={!$device.desktop ? handleClick : undefined}
>
	<svg class="ham hamRotate ham1" viewBox="0 0 100 100" width={hamSize} class:active>
		<path
			class="line top"
			d="m 30,33 h 40 c 0,0 9.044436,-0.654587 9.044436,-8.508902 0,-7.854315 -8.024349,-11.958003 -14.89975,-10.85914 -6.875401,1.098863 -13.637059,4.171617 -13.637059,16.368042 v 40"
		/>
		<path class="line middle" d="m 30,50 h 40" />
		<path
			class="line bottom"
			d="m 30,67 h 40 c 12.796276,0 15.357889,-11.717785 15.357889,-26.851538 0,-15.133752 -4.786586,-27.274118 -16.667516,-27.274118 -11.88093,0 -18.499247,6.994427 -18.435284,17.125656 l 0.252538,40"
		/>
	</svg>
</div>

{#if hamburgerActive && active}
	<svelte:component
		this={Modal}
		bind:open={active}
		width={700}
		kind="crystal"
		topMargin={$device.desktop ? 90 : 0}
		message
		singleAction
		on:close={handleClose}
		footClass={!$device.desktop ? 'dn-i' : ''}
		className={!$device.desktop ? '' : ''}
	>
		<div class="ns">
			<Device type="mobile">
				<!-- <div class="mb-4 d-flex jc-between ai-c gap-2 p-2 flex-row"> -->
				<div class="d-flex flex-row ai-c gap-2 fl cl ms-1 mt-2">
					<div class="d-flex flex-column gap-x-2">
						<span class="t-6">{$accountInformation?.firstName}</span>
						<span class="fs70 db w100 text-muted text-start lh-1">{$accountInformation?.customerName}</span>
					</div>
					<Button icon="clipboard" size="sm" kind="white" clipboard={userClipboard} />
				</div>

				<div class="d-flex flex-row fr cr clearfix position-sticky z10 mt-2" style="top:2px">
					<Button icon={$themeData.darkMode ? 'light' : 'dark'} kind="transparent" className="btn-circle" iconSize={18} onClick={() => goto('/settings/personal/appearance')} />
					<Button
						icon="gear-full"
						kind="transparent"
						className="btn-circle"
						iconSize={18}
						onClick={() => {
							goto('/settings');
							hamburgerActive = false;
						}}
					/>
				</div>
				<!-- </div> -->
			</Device>
			<div class="dt w100 my-4" />
			<Label text="Account" className="w100" />

			<div class="hamMenuGrid">
				<Card delay={100} icon="mc-wallet" onKeyup={handleKeyUp2('/')} onClick={() => handleGoTo('/')} menuTitle="Dashboard" />
				{#if $permissions.activity}
					<Card delay={100} icon="mc-recurringdeposit" onKeyup={handleKeyUp2('/activity')} onClick={() => handleGoTo('/activity')} menuTitle="Activity" />
				{/if}
				{#if $permissions.reports}
					<Card delay={300} icon="mc-recurringdeposit" onKeyup={handleKeyUp2('/reports')} onClick={() => handleGoTo('/reports')} menuTitle="Reports" />
				{/if}
				{#if $device.desktop}
					<Card delay={120} icon="mc-settings" onKeyup={handleKeyUp2('/settings')} onClick={() => handleGoTo('/settings')} menuTitle="Settings" />
				{/if}
				<Card
					delay={140}
					icon="mc-switch"
					onKeyup={handleKeyUp3}
					onClick={() => {
						hamburgerActive = false;
						switchUser();
					}}
					menuTitle="Switch Customer"
				/>

				<Card
					delay={160}
					icon="mc-logoff"
					onKeyup={handleKeyUp4}
					onClick={() => {
						hamburgerActive = false;
						userLogoff(false, true, false);
					}}
					menuTitle="Logoff"
				/>
			</div>

			{#if $permissions.pay || $permissions.transfer || $permissions.invoices || $permissions.bankWithdrawal || $permissions.wire || $permissions.deposit || $permissions.giftCards}
				<Label text="Payments & Transfers" className="w100 mt-4 dti" />
			{/if}

			<div class="hamMenuGrid">
				<!-- TEMPORARY UNTIL MOBILE WIZARDS ARE POLISHED-->
				{#if $permissions.pay}
					<Card
						delay={160}
						icon="mc-paybills"
						onKeyup={handleKeyUp5('wizard-1')}
						onClick={() => {
							hamburgerActive = false;
							passFunction = 'wizard-1';
						}}
						menuTitle="Pay"
					/>
				{/if}

				{#if $permissions.transfer}
					<Card
						delay={180}
						icon="mc-transfer"
						onKeyup={handleKeyUp5('wizard-0')}
						onClick={() => {
							hamburgerActive = false;
							passFunction = 'wizard-0';
						}}
						menuTitle="Transfer"
					/>
				{/if}

				{#if $permissions.invoices}
					<Card delay={160} icon="mc-paybills" onKeyup={handleKeyUp2('/invoices')} onClick={() => handleGoTo('/invoices')} menuTitle="Request Payment" />
				{/if}

				{#if $permissions.giftCards}
					<Card delay={160} icon="mc-giftcards" onKeyup={handleKeyUp6('giftcards')} onClick={() => handleGoTo('/v0/giftcards')} menuTitle="Gift Cards" />
				{/if}

				{#if $permissions.deposit}
					<Card delay={160} icon="mc-deposit" onKeyup={handleKeyUp6('deposits')} onClick={() => handleGoTo('/v0/deposits')} menuTitle="Deposit" />
				{/if}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="hamMenuGrid">
				{#if $permissions.accounts}
					<Card delay={270} icon="mc-accounts" onKeyup={handleKeyUp6('accounts')} onClick={() => handleGoTo('/v0/accounts')} menuTitle="Wallets" />
				{/if}
				<Card delay={280} icon="mc-users" onKeyup={handleKeyUp2('/settings/users')} onClick={() => handleGoTo('/settings/users')} menuTitle="Users" />

				{#if $permissions.backoffice}
					<Card delay={160} icon="mc-recurringdeposit" onKeyup={handleKeyUp6('/backoffice')} onClick={() => handleGoTo('/backoffice')} menuTitle="Backoffice" />
				{/if}

				<!-- {#if $permissions.NFTView || $permissions.NFTEdit}
					<Card delay={260} icon="mc-scheduledpay" onKeyup={handleKeyUp2('/mining')} onClick={() => handleGoTo('/backoffice/mining')} menuTitle="Mining" />
				{/if} -->
			</div>

			<Label text="Help" className="w100" />

			<div class="hamMenuGrid">
				<Card delay={100} icon="mc-users" onKeyup={handleKeyUp2('/helpdesk')} onClick={() => handleGoTo('/helpdesk')} menuTitle="Help Desk" />
			</div>

			{#if $permissions.exchanges || $permissions.newCustomer || $permissions.proxies || $permissions.compliance || $permissions.blockedIPs || $permissions.reserves || $permissions.cashflow || $permissions.adhoc}
				<Label text="Superuser" className="w100 mt-4 dti" />

				<div class="hamMenuGrid">
					{#if $permissions.newCustomer}
						<Card delay={290} icon="mc-newcustomer" onKeyup={handleKeyUp6('newcustomer')} onClick={() => handleGoTo('/v0/newcustomer')} menuTitle="New Customer" />
					{/if}
					{#if $permissions.exchanges}
						<Card delay={300} icon="mc-exchanges" onKeyup={handleKeyUp6('exchanges')} onClick={() => handleGoTo('/v0/exchanges')} menuTitle="Exchanges" />
					{/if}
					{#if $permissions.reserves}
						<Card delay={305} icon="mc-proxies" onKeyup={handleKeyUp6('reserves')} onClick={() => handleGoTo('/v0/reserves')} menuTitle="Reserves" />
					{/if}
					{#if $permissions.cashflow}
						<Card delay={310} icon="mc-proxies" onKeyup={handleKeyUp6('cashflow')} onClick={() => handleGoTo('/v0/cashflow')} menuTitle="Cashflow" />
					{/if}
					{#if $permissions.proxies}
						<Card delay={315} icon="mc-proxies" onKeyup={handleKeyUp6('proxies')} onClick={() => handleGoTo('/v0/proxies')} menuTitle="Proxies" />
					{/if}
					{#if $permissions.compliance}
						<Card delay={320} icon="mc-proxies" onKeyup={handleKeyUp6('kyc')} onClick={() => handleGoTo('/v0/kyc')} menuTitle="Compliance" />
					{/if}
					{#if $permissions.blockedIPs}
						<Card delay={325} icon="mc-proxies" onKeyup={handleKeyUp6('blockedips')} onClick={() => handleGoTo('/v0/blockedips')} menuTitle="Blocked IPs" />
					{/if}
					{#if $permissions.adhoc}
						<Card delay={330} icon="mc-proxies" onKeyup={handleKeyUp6('ReportAdhoc')} onClick={() => handleGoTo('/v0/ReportAdhoc')} menuTitle="Adhoc Reports" />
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
	/* .hamMenuGrid > div:hover {
		box-shadow: var(--shadow-ss);
		background-color: var(--bg-white);
	}
	.hamMenuGrid > div > span {
		text-align: center;
	} */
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
		stroke: var(--bg-panels-text) !important;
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
