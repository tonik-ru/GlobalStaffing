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
	import { navigationInterface } from './services';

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
</script>

<div
	class="bbHam {className} tam"
	role="button"
	tabindex="0"
	on:click|preventDefault|stopPropagation={$device.desktop || $device.browserSupport.touch === false ? handleClick : undefined}
	on:keydown={(e) => e.key === 'Enter' && handleClick()}
	on:touchstart|preventDefault|stopPropagation|trusted|nonpassive={$device.mobile ? handleClick : undefined}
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
		onMountURLParameter={{ m: 'h' }}
		onDestroyURLParameter={{ m: 'h' }}
		footClass={!$device.desktop ? 'dn-i' : ''}
		className={!$device.desktop ? '' : ''}
	>
		<div class="ns hamNav">
			<Device type="mobile,tablet">
				<div class="d-flex flex-row ai-c gap-2 fl cl ms-1 mt-2">
					<div class="d-flex flex-column gap-x-2">
						<span class="t-6">{$accountInformation?.firstName}</span>
						<span class="fs70 db w100 text-muted text-start lh-1">{$accountInformation?.customerName}</span>
					</div>
					<Button icon="clipboard" size="sm" kind="white" clipboard={userClipboard} />
				</div>

				<div class="d-flex flex-row fr cr clearfix position-sticky z10 mt-2" style="top:2px">
					<Button icon={$themeData.darkMode ? 'light' : 'dark'} kind="transparent" className="btn-circle" iconSize={18} on:click={() => goto('/settings/personal/appearance')} />
					<Button
						icon="gear-full"
						kind="transparent"
						className="btn-circle"
						iconSize={18}
						on:click={() => {
							goto('/settings');
							// hamburgerActive = false;
						}}
					/>
				</div>
				<div class="dt w100 my-4" />
			</Device>

			<Label text="General" className="w100 mt-4 dti" />

			<div class="menuGroup">
				{#each $navigationInterface.mainMenus.menus as menu, index}
					{#if menu.visibility === true || menu.visibility === undefined}
						<a href={menu.route} class="menuItem bg-lightgrey">
							<SvgIcon icon={menu.icon} size={26} />
							<span class="">
								{menu.title}
							</span>
						</a>
					{/if}
				{/each}
			</div>

			<div class="menuGroup">
				{#each $navigationInterface.generalMenus.menus as menu, index}
					{#if menu.visibility === true || menu.visibility === undefined}
						<a href={menu.route} class="menuItem bg-lightgrey">
							<SvgIcon icon={menu.icon} size={26} />
							<span class="">
								{menu.title}
							</span>
						</a>
					{/if}
				{/each}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="menuGroup">
				{#if $navigationInterface.settingsMenus.menus.find((menu) => menu.route === '/settings/accounts')?.visibility !== false}
					<a href="/settings/accounts" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/wallet" size={26} />
						<span class=""> Wallets </span>
					</a>
				{/if}
				{#if $navigationInterface.settingsMenus.menus.find((menu) => menu.route === '/settings/users')?.visibility !== false}
					<a href="/settings/users" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/users" size={26} />
						<span class=""> Users </span>
					</a>
				{/if}
				{#if $navigationInterface.backofficeMenus.visibility !== false}
					<a href="/backoffice" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/api-app" size={26} />
						<span class=""> Backoffice </span>
					</a>
				{/if}
			</div>

			<Label text="Account" className="w100 mt-4 dti" />

			<div class="menuGroup">
				<a href="/settings" class="menuItem bg-lightgrey">
					<SvgIcon icon="outline/settings" size={26} />
					<span class=""> Settings </span>
				</a>
				<span
					class="menuItem bg-lightgrey"
					on:click={() => {
						hamburgerActive = false;
						switchUser();
					}}
				>
					<SvgIcon icon="outline/user-share" size={26} />
					<span class=""> Switch Account </span>
				</span>
				<span
					class="menuItem bg-lightgrey"
					on:click={() => {
						hamburgerActive = false;
						userLogoff({ auto: false, refresh: true, force: false });
					}}
				>
					<SvgIcon icon="power-off" size={26} />
					<span class=""> Logoff </span>
				</span>
			</div>

			<Label text="General" className="w100 mt-4 dti" />

			<div class="menuGroup">
				{#each $navigationInterface.mainMenus.menus as menu, index}
					{#if menu.visibility === true || menu.visibility === undefined}
						<a href={menu.route} class="menuItem bg-lightgrey">
							<SvgIcon icon={menu.icon} size={26} />
							<span class="">
								{menu.title}
							</span>
						</a>
					{/if}
				{/each}
			</div>

			<div class="menuGroup">
				{#each $navigationInterface.generalMenus.menus as menu, index}
					{#if menu.visibility === true || menu.visibility === undefined}
						<a href={menu.route} class="menuItem bg-lightgrey">
							<SvgIcon icon={menu.icon} size={26} />
							<span class="">
								{menu.title}
							</span>
						</a>
					{/if}
				{/each}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="menuGroup">
				{#if $navigationInterface.settingsMenus.menus.find((menu) => menu.route === '/settings/accounts')?.visibility !== false}
					<a href="/settings/accounts" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/wallet" size={26} />
						<span class=""> Wallets </span>
					</a>
				{/if}
				{#if $navigationInterface.settingsMenus.menus.find((menu) => menu.route === '/settings/users')?.visibility !== false}
					<a href="/settings/users" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/users" size={26} />
						<span class=""> Users </span>
					</a>
				{/if}
				{#if $navigationInterface.backofficeMenus.visibility !== false}
					<a href="/backoffice" class="menuItem bg-lightgrey">
						<SvgIcon icon="outline/api-app" size={26} />
						<span class=""> Backoffice </span>
					</a>
				{/if}
			</div>

			<Label text="Account" className="w100 mt-4 dti" />

			<div class="menuGroup">
				<a href="/settings" class="menuItem bg-lightgrey">
					<SvgIcon icon="outline/settings" size={26} />
					<span class=""> Settings </span>
				</a>
				<span
					class="menuItem bg-lightgrey"
					on:click={() => {
						hamburgerActive = false;
						switchUser();
					}}
				>
					<SvgIcon icon="outline/user-share" size={26} />
					<span class=""> Switch Account </span>
				</span>
				<span
					class="menuItem bg-lightgrey"
					on:click={() => {
						hamburgerActive = false;
						userLogoff({ auto: false, refresh: true, force: false });
					}}
				>
					<SvgIcon icon="power-off" size={26} />
					<span class=""> Logoff </span>
				</span>
			</div>

			<!-- <div class="hamMenuGrid">
				<Card delay={100} icon="mc-wallet" onKeyup={handleKeyUp2('/')} onClick={() => handleGoTo('/')} menuTitle="Dashboard" />
				{#if $permissions.activity}
					<Card delay={100} icon="mc-recurringdeposit" onKeyup={handleKeyUp2('/activity')} onClick={() => handleGoTo('/activity')} menuTitle="Activity" />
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
						userLogoff({ auto: false, refresh: true, force: false });
					}}
					menuTitle="Logoff"
				/>
			</div>

			{#if $permissions.payment}
				<Label text="Payments & Transfers" className="w100 mt-4 dti" />
			{/if}

			<div class="hamMenuGrid">
				{#if $permissions.payment}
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
					<Card delay={160} icon="mc-paybills" onKeyup={handleKeyUp2('/invoices')} onClick={() => handleGoTo('/invoices')} menuTitle="Request Payment" />
				{/if}
			</div>

			<Label text="Manage" className="w100 mt-4 dti" />

			<div class="hamMenuGrid">
				{#if $permissions.accounts}
					<Card delay={270} icon="mc-accounts" onKeyup={handleKeyUp6('accounts')} onClick={() => handleGoTo('/settings/accounts')} menuTitle="Wallets" />
				{/if}
				<Card delay={280} icon="mc-users" onKeyup={handleKeyUp2('/settings/users')} onClick={() => handleGoTo('/settings/users')} menuTitle="Users" />

				{#if $permissions.backoffice}
					<Card delay={160} icon="mc-recurringdeposit" onKeyup={handleKeyUp6('/backoffice')} onClick={() => handleGoTo('/backoffice')} menuTitle="Backoffice" />
				{/if}
			</div>

			{#if $permissions.backoffice_superuser}
				<Label text="Superuser" className="w100 mt-4 dti" />

				<div class="hamMenuGrid">
					{#if $permissions.newCustomer}
						<Card delay={290} icon="mc-newcustomer" onKeyup={handleKeyUp6('newcustomer')} onClick={() => handleGoTo('/backoffice/newcustomer')} menuTitle="New Customer" />
					{/if}
					{#if $permissions.compliance}
						<Card delay={320} icon="mc-proxies" onKeyup={handleKeyUp6('kyc')} onClick={() => handleGoTo('/backoffice/users')} menuTitle="Compliance" />
					{/if}
				</div>
			{/if}
		</div> -->
		</div></svelte:component
	>
{/if}

<style>
	.menuGroup {
		display: grid;

		grid-template-columns: repeat(3, 1fr);
		grid-column-gap: 15px;
		grid-row-gap: 15px;
		margin: 15px 0;
		cursor: pointer;
	}
	.menuGroup .menuItem {
		text-align: center !important;
		align-items: center !important;
		justify-content: center !important;
		flex-direction: column !important;
		color: var(--text-color) !important;
		font-weight: 500;
		font-size: 0.82em !important;
		line-height: 1.2 !important;
		padding: 20px !important;
		word-break: normal;
		white-space: normal;
		display: flex;
		border-radius: var(--border-radius);
		gap: 10px;
	}
	.menuGroup .menuItem span {
		height: 26px;
		display: flex;
		align-items: center;
		justify-content: center;
	}
	:global(.hamNav .menuGroup .menuItem svg) {
		min-height: 26px;
	}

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
		transition:
			stroke-dasharray 400ms,
			stroke-dashoffset 400ms;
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
