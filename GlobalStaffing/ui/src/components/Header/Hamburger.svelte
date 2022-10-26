<script lang="ts">
	import { Label, Device, Button } from '../../services/elements';
	import { userLogoff, switchUser } from '../Login/services';
	import { accountInformation } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { onMount, onDestroy } from 'svelte';
	import { userInformation } from './services';
	import { device, runA11yKeyup } from '../../services/utilities/general';
	import { goto } from '@roxi/routify';
	import Card from './elements/Card.svelte';

	export let className = '',
		hamburgerActive = false,
		passFunction = undefined;

	let active = false,
		hamSize = 30,
		modalComponent,
		userClipboard = '',
		body = document.body;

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

	const handleGoTo = async (path) => {
		await handleClose();
		if (Array.isArray(path)) {
			$goto(path[0], path[1]);
		} else {
			$goto(path);
		}
	};
</script>

<div class="bbHam {className}">
	<svg class="ham hamRotate ham1" viewBox="0 0 100 100" width={hamSize} class:active role="button" tabindex="0" on:keyup={(e) => runA11yKeyup(e, handleClick)} on:click={handleClick}>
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

{#if hamburgerActive && active && modalComponent}
	<svelte:component this={modalComponent} bind:open={active} width="700" kind="crystal" topMargin={$device.desktop ? 90 : 0} message singleAction on:close={handleClose}>
		<div class="ns">
			<Device type="mobile">
				<div class="mt-3 mb-4 d-flex jc-between ai-c bg-lightgrey b-r p-3 gap-2 flex-row">
					<span class="d-flex flex-row ai-c gap-2">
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
				<Card className="msn" delay={100} icon="mc-wallet" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/')} onClick={() => handleGoTo('/')} menuTitle="Dashboard" />
				{#if $permissions.activity}
					<Card
						className="msn"
						delay={100}
						icon="mc-recurringdeposit"
						onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/activity')}
						onClick={() => handleGoTo('/activity')}
						menuTitle="Activity"
					/>
				{/if}
				{#if $permissions.reports}
					<Card delay={300} icon="mc-recurringdeposit" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/reports')} onClick={() => handleGoTo('/reports')} menuTitle="Reports" />
				{/if}
				<Card className="msn" delay={120} icon="mc-settings" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/settings')} onClick={() => handleGoTo('/settings')} menuTitle="Settings" />

				<Card
					className="msn"
					delay={140}
					icon="mc-switch"
					onKeyup={(e) =>
						runA11yKeyup(e, () => {
							hamburgerActive = false;
							switchUser();
						})}
					onClick={() => {
						hamburgerActive = false;
						switchUser();
					}}
					menuTitle="Switch Customer"
				/>

				<Card
					className="msn"
					delay={160}
					icon="mc-logoff"
					onKeyup={(e) =>
						runA11yKeyup(e, () => {
							hamburgerActive = false;
							userLogoff(false, true, false);
						})}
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
						onKeyup={(e) =>
							runA11yKeyup(e, () => {
								hamburgerActive = false;
								passFunction = 'wizard-1';
							})}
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
						onKeyup={(e) =>
							runA11yKeyup(e, () => {
								hamburgerActive = false;
								passFunction = 'wizard-0';
							})}
						onClick={() => {
							hamburgerActive = false;
							passFunction = 'wizard-0';
						}}
						menuTitle="Transfer"
					/>
				{/if}

				{#if $permissions.invoices}
					<Card delay={160} icon="mc-paybills" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/invoices')} onClick={() => handleGoTo('/invoices')} menuTitle="Request" />
				{/if}

				{#if $permissions.giftCards}
					<Card
						delay={160}
						icon="mc-giftcards"
						onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'giftcards' }])}
						onClick={() => handleGoTo(['/v0/[any]', { any: 'giftcards' }])}
						menuTitle="Gift Cards"
					/>
				{/if}

				{#if $permissions.deposit}
					<Card
						delay={160}
						icon="mc-deposit"
						onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'deposits' }])}
						onClick={() => handleGoTo(['/v0/[any]', { any: 'deposits' }])}
						menuTitle="Deposit"
					/>
				{/if}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="hamMenuGrid">
				{#if $permissions.accounts}
					<!-- <div
						in:fly={{ y: 15, delay: 270, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column ai-c jc-c "
						on:click={() => handleGoTo(['/v0/[any]', { any: 'accounts' }])}
					>
						on:click={() => handleGoTo("/accounts")}>
						<SvgIcon icon="/nopack/multicolor/mc-accounts" className="mb-3" size="sm" />
						<span class="t-6 fs90">Wallets</span>
					</div> -->

					<Card delay={270} icon="mc-accounts" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/accounts')} onClick={() => handleGoTo('/accounts')} menuTitle="Wallets" />
				{/if}
				<Card delay={280} icon="mc-users" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/settings/users')} onClick={() => handleGoTo('/settings/users')} menuTitle="Users" />

				{#if $permissions.newCustomer}
					<Card
						delay={290}
						icon="mc-newcustomer"
						onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'newcustomer' }])}
						onClick={() => handleGoTo(['/v0/[any]', { any: 'newcustomer' }])}
						menuTitle="New Customer"
					/>
				{/if}
				{#if $permissions.NFTView || $permissions.NFTEdit}
					<Card delay={260} icon="mc-scheduledpay" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/wattum')} onClick={() => handleGoTo('/wattum')} menuTitle="Wattum" />
				{/if}
			</div>

			<Label text="Help" className="w100" />

			<div class="hamMenuGrid">
				<Card delay={100} icon="mc-users" onKeyup={(e) => runA11yKeyup(e, handleGoTo, '/helpdesk')} onClick={() => handleGoTo('/helpdesk')} menuTitle="Help Desk" />
			</div>

			{#if $permissions.exchanges || $permissions.proxies || $permissions.compliance || $permissions.blockedIPs || $permissions.reserves || $permissions.cashflow || $permissions.adhoc}
				<Label text="Backoffice" className="w100 mt-4 dti" />

				<div class="hamMenuGrid">
					{#if $permissions.exchanges}
						<Card
							delay={300}
							icon="mc-exchanges"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'exchanges' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'exchanges' }])}
							menuTitle="Exchanges"
						/>
					{/if}
					{#if $permissions.reserves}
						<Card
							delay={305}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'reserves' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'reserves' }])}
							menuTitle="Reserves"
						/>
					{/if}
					{#if $permissions.cashflow}
						<Card
							delay={310}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'cashflow' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'cashflow' }])}
							menuTitle="Cashflow"
						/>
					{/if}
					{#if $permissions.proxies}
						<Card
							delay={315}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'proxies' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'proxies' }])}
							menuTitle="Proxies"
						/>
					{/if}
					{#if $permissions.compliance}
						<Card
							delay={320}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'kyc' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'kyc' }])}
							menuTitle="Compliance"
						/>
					{/if}
					{#if $permissions.blockedIPs}
						<Card
							delay={325}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'blockedips' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'blockedips' }])}
							menuTitle="Blocked IPs"
						/>
					{/if}
					{#if $permissions.adhoc}
						<Card
							delay={330}
							icon="mc-proxies"
							onKeyup={(e) => runA11yKeyup(e, handleGoTo, ['/v0/[any]', { any: 'ReportAdhoc' }])}
							onClick={() => handleGoTo(['/v0/[any]', { any: 'ReportAdhoc' }])}
							menuTitle="Adhoc Reports"
						/>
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
