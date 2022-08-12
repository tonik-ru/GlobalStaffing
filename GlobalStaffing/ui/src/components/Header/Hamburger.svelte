<script lang="ts">
	import { Label, SvgIcon, Device, Button } from '../../services/elements';
	import { fly } from 'svelte/transition';
	import { quadInOut } from 'svelte/easing';
	import { userLogoff, switchUser } from '../Login/services';
	import { accountInformation } from '../../services/utilities/stores';
	import { FormatString } from '../../services/utilities/format';
	import { onMount, onDestroy } from 'svelte';
	import { userInformation } from './services';
	import Storage from '../../services/utilities/storage';
	import { device, isProduction } from '../../services/utilities/general';

	const storage = new Storage();

	export let className = '';
	export let hamburgerActive = false;
	export let menus;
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

	const gotoBilling = () => {
		storage.setCookie('settingsActiveTab', 'Users', 0.5);
		location.replace('/settings');
	};

	// console.log({ menus });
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

{#if hamburgerActive && active && modalComponent && menus}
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
					on:click={() => location.replace(menus['Dashboard'].toLowerCase())}>
					<SvgIcon icon="/nopack/multicolor/mc-wallet" className="mb-3" size="sm" />
					<span class="t-6 fs90">Dashboard</span>
				</div>
				<div
					in:fly={{ y: 15, delay: 120, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => location.replace('/settings')}>
					<SvgIcon icon="/nopack/multicolor/mc-settings" className="mb-3" size="sm" />
					<span class="t-6 fs90">Settings</span>
				</div>
				<div
					in:fly={{ y: 15, delay: 140, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={switchUser}>
					<SvgIcon icon="/nopack/multicolor/mc-switch" className="mb-3" size="sm" />
					<span class="t-6 fs90">Switch Customer</span>
				</div>
				<div
					in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center msn"
					on:click={() => userLogoff(false, true, false)}>
					<SvgIcon icon="/nopack/multicolor/mc-logoff" className="mb-3" size="sm" />
					<span class="t-6 fs90">Logoff</span>
				</div>
			</div>

			{#if menus['Pay Bills'] || menus['Transfer Funds'] || menus['Invoices'] || menus['Withdraw To Bank'] || menus['Send Wire Transfer'] || menus['Onetime Deposit'] || menus['Gift Cards']}
				<Label text="Payments & Transfers" className="w100 mt-4 dti" />
			{/if}

			<div class="hamMenuGrid">
				{#if $device.desktop}
					<!-- TEMPORARY UNTIL MOBILE WIZARDS ARE POLISHED-->
					{#if menus['Pay Bills']}
						<div
							in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => (passFunction = 'wizard-1')}>
							<SvgIcon icon="/nopack/multicolor/mc-paybills" className="mb-3" size="sm" />
							<span class="t-6 fs90">Pay</span>
						</div>
					{/if}

					{#if menus['Transfer Funds']}
						<div
							in:fly={{ y: 15, delay: 180, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => (passFunction = 'wizard-0')}>
							<SvgIcon icon="/nopack/multicolor/mc-transfer" className="mb-3" size="sm" />
							<span class="t-6 fs90">Transfer</span>
						</div>
					{/if}

					{#if menus['Send Wire Transfer']}
						<div
							in:fly={{ y: 15, delay: 210, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => (passFunction = 'wizard-1')}>
							<SvgIcon icon="/nopack/multicolor/mc-wire" className="mb-3" size="sm" />
							<span class="t-6 fs90">Send Wire</span>
						</div>
					{/if}
				{:else}
					{#if menus['Pay Bills']}
						<div
							in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Pay Bills'])}>
							<SvgIcon icon="/nopack/multicolor/mc-paybills" className="mb-3" size="sm" />
							<span class="t-6 fs90">Pay</span>
						</div>
					{/if}

					{#if menus['Transfer Funds']}
						<div
							in:fly={{ y: 15, delay: 180, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Transfer Funds'].toLowerCase())}>
							<SvgIcon icon="/nopack/multicolor/mc-transfer" className="mb-3" size="sm" />
							<span class="t-6 fs90">Transfer</span>
						</div>
					{/if}
				{/if}

				{#if menus['Invoices']}
					<div
						in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace(menus['Invoices'])}>
						<SvgIcon icon="/nopack/multicolor/mc-paybills" className="mb-3" size="sm" />
						<span class="t-6 fs90">Request</span>
					</div>
				{/if}
			</div>

			{#if !$device.desktop}
				<div class="hamMenuGrid">
					{#if menus['Pay Bills']}
						<div
							in:fly={{ y: 15, delay: 160, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Pay Bills'])}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-paybills" size={16} />
						{/if} -->
							<span class="t-6 fs85">Pay<br />(Legacy)</span>
						</div>
					{/if}

					{#if menus['Transfer Funds']}
						<div
							in:fly={{ y: 15, delay: 180, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Transfer Funds'].toLowerCase())}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-transfer" size={16} />
						{/if} -->
							<span class="t-6 fs85">Transfer<br />(Legacy)</span>
						</div>
					{/if}

					{#if menus['Withdraw To Bank']}
						<div
							in:fly={{ y: 15, delay: 200, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Withdraw To Bank'])}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-withdraw" size={16} />
						{/if} -->
							<span class="t-6 fs85">Withdraw<br />(Legacy)</span>
						</div>
					{/if}

					{#if menus['Send Wire Transfer']}
						<div
							in:fly={{ y: 15, delay: 210, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Send Wire Transfer'])}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-wire" size={16} />
						{/if} -->
							<span class="t-6 fs85">Wire<br />(Legacy)</span>
						</div>
					{/if}

					{#if menus['Pay Bills']}
						<div
							in:fly={{ y: 15, delay: 220, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace('/Schedule')}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-scheduledpay" size={16} />
						{/if} -->
							<span class="t-6 fs85">Schedule<br />(Legacy)</span>
						</div>
					{/if}

					{#if menus['Onetime Deposit']}
						<div
							in:fly={{ y: 15, delay: 230, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Onetime Deposit'])}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-deposit" size={16} />
						{/if} -->
							<span class="t-6 fs85">Deposit<br />(BETA)</span>
						</div>
					{/if}

					{#if menus['Gift Cards']}
						<div
							in:fly={{ y: 15, delay: 250, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p-2 gap-1 d-flex flex-row align-items-center justify-content-center "
							on:click={() => location.replace(menus['Gift Cards'])}>
							<!-- {#if $device.desktop}
							<SvgIcon icon="/nopack/multicolor/mc-giftcards" size={16} />
						{/if} -->
							<span class="t-6 fs85">Gift Cards<br />(BETA)</span>
						</div>
					{/if}
				</div>
			{/if}
			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="hamMenuGrid">
				<!-- {#if menus['Recipients']}
					<div
						in:fly={{ y: 15, delay: 260, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace(menus['Recipients'])}>
						<SvgIcon icon="/nopack/multicolor/mc-recipients" className="mb-3" size="sm" />
						<span class="t-6 fs90">Recipients (BETA)</span>
					</div>
				{/if} -->
				{#if menus['Accounts'] && !isProduction}
					<div
						in:fly={{ y: 15, delay: 270, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace(menus['Accounts'])}>
						<SvgIcon icon="/nopack/multicolor/mc-accounts" className="mb-3" size="sm" />
						<span class="t-6 fs90">Accounts</span>
					</div>
				{/if}
				<div
					in:fly={{ y: 15, delay: 280, duration: 200, easing: quadInOut }}
					class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
					on:click={() => gotoBilling()}>
					<SvgIcon icon="/nopack/multicolor/mc-users" className="mb-3" size="sm" />
					<span class="t-6 fs90">Users</span>
				</div>
				{#if menus['New Customer']}
					<div
						in:fly={{ y: 15, delay: 290, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace(menus['New Customer'])}>
						<SvgIcon icon="/nopack/multicolor/mc-newcustomer" className="mb-3" size="sm" />
						<span class="t-6 fs90">New Customer</span>
					</div>
				{/if}
				{#if menus['Reports']}
					<div
						in:fly={{ y: 15, delay: 260, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace(menus['Reports'])}>
						<SvgIcon icon="/nopack/multicolor/mc-scheduledpay" className="mb-3" size="sm" />
						<span class="t-6 fs90">Reports</span>
					</div>
				{/if}
				{#if menus['NFT Assets'] && $accountInformation.cid == 195}
					<div
						in:fly={{ y: 15, delay: 260, duration: 200, easing: quadInOut }}
						class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
						on:click={() => location.replace('/wattum')}>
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
					on:click={() => location.replace('/helpdesk')}>
					<SvgIcon icon="/nopack/multicolor/mc-users" className="mb-3" size="sm" />
					<span class="t-6 fs90">Help Desk</span>
				</div>
			</div>

			{#if menus['Exchanges'] || menus['Proxies'] || menus['Compliance'] || menus['Blocked IPs'] || menus['Reserves'] || menus['Cashflow'] || menus['Adhoc Reports']}
				<Label text="Admin" className="w100 mt-4 dti" />

				<div class="hamMenuGrid">
					{#if menus['Exchanges']}
						<div
							in:fly={{ y: 15, delay: 300, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Exchanges'])}>
							<SvgIcon icon="/nopack/multicolor/mc-exchanges" className="mb-3" size="sm" />
							<span class="t-6 fs90">Exchanges</span>
						</div>
					{/if}
					{#if menus['Reserves']}
						<div
							in:fly={{ y: 15, delay: 305, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Reserves'])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Reserves</span>
						</div>
					{/if}
					{#if menus['Cashflow']}
						<div
							in:fly={{ y: 15, delay: 310, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Cashflow'])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Cashflow</span>
						</div>
					{/if}
					{#if menus['Proxies']}
						<div
							in:fly={{ y: 15, delay: 315, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Proxies'])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Proxies</span>
						</div>
					{/if}
					{#if menus['Compliance']}
						<div
							in:fly={{ y: 15, delay: 320, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Compliance'])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Compliance</span>
						</div>
					{/if}
					{#if menus['Blocked IPs']}
						<div
							in:fly={{ y: 15, delay: 325, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Blocked IPs'])}>
							<SvgIcon icon="/nopack/multicolor/mc-proxies" className="mb-3" size="sm" />
							<span class="t-6 fs90">Blocked IPs</span>
						</div>
					{/if}
					{#if menus['Adhoc Reports']}
						<div
							in:fly={{ y: 15, delay: 330, duration: 200, easing: quadInOut }}
							class="bg-lightgrey b-r p20 d-flex flex-column align-items-center justify-content-center "
							on:click={() => location.replace(menus['Adhoc Reports'])}>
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
