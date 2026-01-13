<script lang="ts">
	import MPCGeneratingLoader from '$lib/components/MPC/MPCGeneratingLoader.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { onDestroy, createEventDispatcher, onMount } from 'svelte';

	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import SectionReveal from '$lib/components/elements/SectionReveal.svelte';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import ModalHandler from '$lib/components/modals/ModalHandler.svelte';
	import Dropdown from '$components/elements/Dropdown.svelte';

	import { accountInformation, publicTokens } from '$lib/services/utilities/stores';
	import { Accounts, AccountsInterface } from './services';
	import { getAccounts } from '../Dashboard/services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { device } from '$lib/services/utilities/general';
	import { eAccountType, eWalletType } from '$lib/services/misc/types';
	import { AccountInterfaceMPCRecoveryWarning } from './services';
	import Note from '../elements/Note.svelte';
	import Label from '../elements/Label.svelte';
	import { DashboardGroups } from '../Dashboard/services';
	import { RecurringModals } from '$components/modals/recurringModals';

	const dashboardGroups = new DashboardGroups();
	class Config {
		coinCode: string = '';
		network: string = '';
		allowHotWallet?: boolean;
		allowColdWallet?: boolean;
		allowMonitorWallet?: boolean;
		allowCoinSelection?: boolean;
		allowAPIConnector?: boolean;
		allowBankConnector?: boolean;
		allowAppTypeToggle?: boolean;
		allowBBWallet?: boolean;
	}

	export let config: Partial<Config> = {};
	export let open = false,
		// data: any = {},
		reinitAccountsOnDestroy = true,
		startingType = 1,
		advancedMode = false;

	const dispatch = createEventDispatcher(),
		accounts = new Accounts();
	const recurringModals = new RecurringModals();

	let revealAdvanced = false,
		isBBWallet = false,
		isMounted = false,
		allowMC = false,
		walletAddrPattern: tNetworks | string | null | undefined = null;

	$: $AccountsInterface.account.forceOriginalBlockchain = !isBBWallet;
	$: coinsByNetwork = '';
	$: listOfNetworks = [] as string[];

	onMount(async () => {
		$AccountsInterface.account.type = startingType;
		await checkBBWalletAllowed();
		await getListOfNetworks();
		isMounted = true;

		// config.network = 'ETH';
		if (config.coinCode && config.network) {
			$AccountsInterface.account.coins = [{ coinCode: config.coinCode, network: config.network }];
		}
		if (startingType !== 1) {
			await accounts?.handleType(true);
		}

		if (config.coinCode && !config.network) {
			dispatch('close');
			await accounts.resetWizard();
			open = false;
			return recurringModals.hellobar_error({ open: true, type: 'error', title: 'Network is required' });
		}
		if (!config.coinCode && config.network) {
			dispatch('close');
			await accounts.resetWizard();
			open = false;
			return recurringModals.hellobar_error({ open: true, type: 'error', title: 'Coin code is required' });
		}
	});

	onDestroy(async () => {
		dispatch('close');
		await accounts.resetWizard();
		if (reinitAccountsOnDestroy) {
			await getAccounts({ forceRerender: true, loader: true, cache: true, forceNewCache: true });
			await dashboardGroups.initGroups();
		}
	});

	let networksV = 0;
	const getListOfNetworks = async () => {
		coinsByNetwork = '';
		listOfNetworks = [];
		const pt = $publicTokens?.filter(
			(i) =>
				($AccountsInterface.ui.createType === eWalletType.DEFAULT_WALLET && i.walletSupport) ||
				($AccountsInterface.ui.createType === eWalletType.COLD_WALLET && i.isColdStorage) ||
				$AccountsInterface.ui.createType === eWalletType.IMPORT_WALLET ||
				$AccountsInterface.ui.createType === eWalletType.MONITOR_WALLET
		);

		pt?.forEach((coin) => {
			if (coin.network && !listOfNetworks.includes(coin.network)) {
				listOfNetworks.push(coin.network);
			}
		});
		networksV++;
	};

	const getWalletAddrPattern = async () => {
		if ($AccountsInterface.account.coins.length) {
			let { coinCode, network } = $AccountsInterface.account.coins[0];
			if (!coinCode) return;
			walletAddrPattern = await accounts.availableNetworks(coinCode);
			walletAddrPattern = walletAddrPattern && walletAddrPattern[coinCode == 'USDT' && network == 'TRX' ? 1 : 0].regex;
			// USDT returns two of pattern 'ETH' and 'TRX'
		}
	};

	const disableBBWalletAndDeselectCoins = () => {
		isBBWallet = false;
		if ($AccountsInterface.account.coins.length > 1) {
			$AccountsInterface.account.coins = [];
		}
	};

	const checkBBWalletAllowed = async () => {
		const findBBToken = $publicTokens?.find((i) => i.bbCoinCode !== '') ?? undefined;
		if (findBBToken !== undefined) {
			isBBWallet = true;
			allowMC = true;
		} else {
			isBBWallet = false;
			allowMC = false;
		}
		if (config.allowBBWallet === false) {
			isBBWallet = false;
			allowMC = false;
		}
	};
</script>

{#if isMounted}
	<svelte:component
		this={Modal}
		bind:open
		title="New Wallet/Connector"
		width={600}
		kind="crystal"
		actionText="Complete"
		centerAlign={false}
		validate="nw_wiz"
		isWizard
		hideSubTitle={!$device.desktop}
		forceCloseOtherModals
		contentClass={!$device.desktop ? 'bg-none shadow_n' : ''}
		configuration={config}
		on:submit={() => accounts.create(advancedMode)}
		on:open={() => accounts.init()}
		on:close={async () => await accounts.resetWizard()}
	>
		<div slot="subtitle" class="mt-2 flex w-full! flex-col">
			<div class="flex items-center justify-center gap-1">
				<div class="flex items-center justify-center gap-6">
					<SvgIcon icon="/nopack/bill-animated" size={80} />
					<div>
						<h5>{$AccountsInterface.ui.wizardTitle}</h5>
					</div>
				</div>
			</div>
		</div>

		<div id="nw_wiz" class="row g-4 g-md-3">
			<!-- {#if !advancedMode} -->
			{#if config.allowAppTypeToggle !== false}
				<div class="col-12">
					<ToggleButton
						nav
						iconPosition="left"
						iconSize={18}
						spread
						hideIcons={!$device.desktop}
						bind:selectedValue={$AccountsInterface.account.type}
						className="w-full!"
						on:select={() => {
							accounts.resetWizard(1);
							accounts.handleType(true);
							getListOfNetworks();
						}}
						items={[
							{ text: 'Wallet', value: eAccountType.IncomeWallet, icon: 'app/wallet2' },
							config.allowAPIConnector !== false ? { text: 'API Link', value: eAccountType.Exchange, icon: 'plug', disabled: true } : null,
							config.allowBankConnector !== false ? { text: 'Bank Link', value: eAccountType.Bank, icon: 'bank', disabled: true } : null
						]}
					/>
				</div>
			{/if}
			<!-- {/if} -->

			<!-- <Button text="test" onClick={() => accounts.test()} /> -->

			<!--$$$$$$$ WALLET ACCOUNT $$$$$$$-->
			{#if $AccountsInterface.account.type == eAccountType.IncomeWallet}
				<div class="col-12">
					<ToggleButton
						bind:selectedValue={$AccountsInterface.ui.createType}
						className="mt-3"
						label="Create a New"
						buttonClass="px-2 fs95 t-5"
						preselectItem
						equalButtonSize
						on:select={() => {
							accounts.handleType(true);
							revealAdvanced = false;
							$AccountsInterface.account.coins = [];
							getListOfNetworks();
						}}
						iconPosition="right"
						iconSize={26}
						items={[
							$permissions.settingsData.customer.allowHotWallet && config.allowHotWallet !== false ? { text: 'Hot Wallet', value: eWalletType.DEFAULT_WALLET } : null,
							config.allowColdWallet !== false ? { text: 'Cold Wallet', icon: 'mpc-badge', value: eWalletType.COLD_WALLET } : null,
							config.allowMonitorWallet !== false ? { text: 'Monitor Wallet', value: eWalletType.MONITOR_WALLET } : null
							// { text: 'Import Wallet', value: walletType.IMPORT_WALLET, disabled: true },
						]}
					/>
				</div>

				<!-- IMPORT WALLET -->
				{#if $AccountsInterface.ui.createType == eWalletType.IMPORT_WALLET}
					<div class="col-12">
						<Input label="Private Key" required placeholder="Private Key" bind:value={$AccountsInterface.account.secretKey} />
					</div>
				{/if}

				<!-- MONITOR WALLET -->
				{#if $AccountsInterface.ui.createType == eWalletType.MONITOR_WALLET}
					<div class="col-12">
						<div class="mb-1 flex flex-row items-center justify-between gap-1">
							<Label text="Coin *" className="m0 p0" />
							{#key networksV}
								<Dropdown
									search
									size="xs"
									className="wfc b-0 ps-0"
									kind="transparent"
									elementClass="b-0 ps-0"
									dropdownMinWidth={200}
									items={listOfNetworks}
									forceDefault={[{ text: 'All Networks', value: '' }]}
									bind:selectedValue={coinsByNetwork}
								/>
							{/key}
						</div>
						<ToggleButton
							coins
							required
							items={$publicTokens?.filter((i) => i.network === coinsByNetwork || coinsByNetwork === '')}
							itemsConstructor="text:coinCode,value:coinCode,value2:network,sub:network"
							valueToArray
							bind:selectedValueArray={$AccountsInterface.account.coins}
							on:select={getWalletAddrPattern}
						/>
					</div>
					<div class="col-12">
						<Input required label="Wallet Address *" pattern={walletAddrPattern} placeholder="Wallet Address" bind:value={$AccountsInterface.account.bankID} />
					</div>
				{/if}
				<!-- ONLY IF NEW WALLET -->
				{#if ($AccountsInterface.ui.createType == eWalletType.DEFAULT_WALLET || $AccountsInterface.ui.createType === eWalletType.COLD_WALLET) && config.allowCoinSelection !== false}
					<div class="col-12">
						<div class="mb-1 flex flex-row items-center justify-between gap-1">
							<Label text="Coin *" className="m0 p0" />
							{#key networksV}
								<Dropdown
									search
									size="xs"
									className="wfc b-0 ps-0"
									elementClass="b-0 ps-0"
									dropdownMinWidth={200}
									items={listOfNetworks}
									kind="transparent"
									forceDefault={[{ text: 'All Networks', value: '' }]}
									bind:selectedValue={coinsByNetwork}
								/>
							{/key}
						</div>
						<ToggleButton
							multiple={isBBWallet && allowMC && $AccountsInterface.ui.createType !== eWalletType.COLD_WALLET}
							coins
							required
							allowDeselect
							preselectItem={false}
							items={$publicTokens
								?.filter(
									(i) => ($AccountsInterface.ui.createType === eWalletType.DEFAULT_WALLET && i.walletSupport) || ($AccountsInterface.ui.createType === eWalletType.COLD_WALLET && i.isColdStorage)
								)
								.filter((i) => i.network === coinsByNetwork || coinsByNetwork === '')}
							itemsConstructor="text:coinCode,value:coinCode,value2:network,sub:network"
							bind:selectedValueArray={$AccountsInterface.account.coins}
							on:select={() => {
								accounts.handleType();
							}}
						/>
					</div>
					{#if $AccountsInterface.account.coins.length > 1}
						<div class="col-12 mt-0">
							<span class="db fs80 t-i mt-2">Multi-coin wallet will be created.</span>
						</div>
					{/if}
					<!-- {#if $AccountsInterface.objects.monitorWallet.coinCode && $AccountsInterface.objects.monitorWallet.availableNetworks.length}
						<div class="col-12">
							<ToggleButton
								label="Network"
								required
								preserveSelectedValue
								items={$AccountsInterface.objects.monitorWallet.availableNetworks}
								itemsConstructor="text:network,value:network"
								bind:selectedValue={$AccountsInterface.objects.monitorWallet.network} />
						</div>
					{/if} -->
				{:else if config.coinCode && config.network}
					<div class="col-12">
						<Label text="Coin *" className="" />
						<SvgIcon coinCode={config.coinCode} size={24} showCoinCode={false} />
						{config.coinCode}
					</div>
					<div class="col-12">
						<Label text="Network *" className="" />
						<SvgIcon coinCode={config.network} size={24} showCoinCode={false} />
						{config.network}
					</div>
				{/if}

				<div class="col-12">
					<Input label="Wallet Name *" bind:value={$AccountsInterface.account.name} required />
				</div>

				<!-- {#if $AccountsInterface.ui.createType === eWalletType.COLD_WALLET}
					
				{/if} -->

				<!-- {#if $AccountsInterface.ui.createType != eWalletType.MONITOR_WALLET} -->
				<!-- <SectionReveal bind:reveal={revealAdvanced}> -->
				<div class="row g-3">
					{#if $AccountsInterface.ui.createType === eWalletType.IMPORT_WALLET}
						<div class="col-12">
							<ToggleSwitch label="Proxy Wallet" bind:checked={$AccountsInterface.account.useIntermediate} />
						</div>
						<!-- <div class="col-12">
									<ToggleSwitch label="Threat Monitor" className="mb-2" bind:checked={$AccountsInterface.account.threatMonitor} />
								</div> -->
						<div class="col-12">
							<Dropdown
								label="Floating Wallet"
								items={[
									{ text: 'Off', value: '0' },
									{ text: 'Everyday', value: '1' },
									{ text: 'Every 3 days', value: '3' },
									{ text: 'Every 7 days', value: '7' },
									{ text: 'Every 30 days', value: '30' },
									{ text: 'Every 60 days', value: '60' },
									{ text: 'Every 90 days', value: '90' }
								]}
								bind:selectedValue={$AccountsInterface.account.recreateInterval}
							/>
						</div>
					{/if}

					{#if $AccountsInterface.ui.createType == eWalletType.COLD_WALLET}
						<div class="col-12">
							<span class="fs90 t-6 text-muted db mb-3">Additional Features</span>
							<ToggleSwitch
								label="Recoverable Funds"
								subText="Optional"
								tip="A Recoverable MPC Wallet is a feature that ensures you never lose access to your funds, even if you misplace your wallet keys.\n\nBy choosing this option, you'll have the added security of knowing that if you ever lose your keys, two administrators can help you recover your wallet and access your funds. This means you don’t have to worry about permanently losing your money due to lost keys.\n\nOpting for a Recoverable MPC Wallet provides peace of mind and an extra layer of security for your digital assets."
								bind:checked={$AccountsInterface.account.mpcRecovery.available}
								on:check={() => {}}
							/>
						</div>
					{/if}
					{#if $accountInformation?.reserveID != 2 && $AccountsInterface.ui.createType == eWalletType.DEFAULT_WALLET && allowMC}
						<div class="col-12 mt-3">
							<ToggleSwitch
								label="Enable BB Wallet"
								data-tip={$AccountsInterface.account.autoReplenish ? 'BB Wallet cannot use DeFi feature' : ''}
								bind:checked={isBBWallet}
								on:check={() => {
									checkBBWalletAllowed();
									$AccountsInterface.account.autoReplenish = false;
								}}
								disabled={$AccountsInterface.account.coins.length > 1 || $AccountsInterface.account.autoReplenish}
							/>
							{#if $AccountsInterface.account.coins.length > 1}
								<span class="t-6"
									>Multi-coins wallet requires a BB Wallet.
									<span class="bbLink" on:click={disableBBWalletAndDeselectCoins}>Disable</span>
								</span>
							{/if}
							<span class="fs70 text-muted db mt-1">
								BB Wallet is faster and has lower transaction fees.
								<br />
								Disabling will create a non-BB wallet on coin's original network.
							</span>
						</div>
					{/if}

					{#if $AccountsInterface.ui.createType === eWalletType.DEFAULT_WALLET || $AccountsInterface.ui.createType === eWalletType.COLD_WALLET}
						<!-- {#if !$AccountsManagePageInterface.accountEditInterface.data.isBB && $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.StorageWallet} -->
						<div class="col-12 mt-3 flex flex-col gap-1">
							<!-- {#if $permissions.settingsData.customer.allowReserve} -->
							<ToggleSwitch
								disabled={isBBWallet && $AccountsInterface.ui.createType === eWalletType.DEFAULT_WALLET}
								data-tip={isBBWallet ? 'BB Wallet cannot use DeFi feature' : ''}
								label="DeFi Optimize"
								bind:checked={$AccountsInterface.account.autoReplenish}
								on:check={() => {
									isBBWallet = false;
								}}
								onDestroySetCheckedTo={false}
							/>
							<!-- {/if} -->
							{#if $AccountsInterface.account.autoReplenish}
								<Note
									kind="info"
									title="DeFi Wallet Requires a Small Fee"
									text="A small amount of ≤$1.00 will be deduced from your fees account, in order to activate your DeFi wallet and approve smart contract interactions."
								/>
							{/if}
						</div>
					{/if}
				</div>

				{#if $AccountsInterface.ui.createType == eWalletType.MONITOR_WALLET}
					<!-- <div class="col-12">
							<ToggleSwitch label="Monitor Wallet" bind:checked={$AccountsInterface.account.monitorWallet} />
						</div> -->
				{/if}

				<!-- </SectionReveal> -->
			{/if}
			<!-- {/if} -->

			<!--$$$$$$$ API CONNECTOR ACCOUNT $$$$$$$-->
			{#if $AccountsInterface.account.type == eAccountType.Exchange}
				<div class="col-12">
					<ToggleButton
						bind:selectedValue={$AccountsInterface.account.exchangeID}
						className="mt-3"
						on:select={() => {
							accounts.handleType(true);
							revealAdvanced = false;
						}}
						items={$AccountsInterface.ui.apiConnectors}
					/>
				</div>

				{#if $AccountsInterface.account.exchangeID}
					{#if $AccountsInterface.objects.proxyList.length > 0}
						<div class="col-12">
							<Dropdown
								label="Proxy"
								items={$AccountsInterface.objects.proxyList}
								forceDefault={[{ name: 'Default', id: 0 }]}
								itemsConstructor="text:name,value:id"
								bind:selectedValue={$AccountsInterface.account.proxyID}
								on:select={() => accounts.extractProxyName($AccountsInterface.account.proxyID, $AccountsInterface.objects.proxyList)}
							/>
						</div>
					{/if}

					<div class="col-12">
						<Input label="API Key" required bind:value={$AccountsInterface.account.apiKey} onInput={() => accounts.handleAPIInput()} />
					</div>

					<div class="col-12">
						<Input label="Secret Key:" bind:value={$AccountsInterface.account.secretKey} onInput={() => accounts.handleAPIInput()} required />
					</div>

					{#if $AccountsInterface.objects.bankAccounts.length > 0}
						<div class="col-12">
							<Dropdown label="Bank Account" items={$AccountsInterface.objects.bankAccounts} itemsConstructor="text:Value,value:ID" bind:selectedValue={$AccountsInterface.account.bankID} />
						</div>
					{/if}

					<div class="col-12">
						<Input label="Connector Name" bind:value={$AccountsInterface.account.name} required />
					</div>

					<SectionReveal bind:reveal={revealAdvanced}>
						<div class="row g-3">
							{#if $accountInformation?.isSuperUser}
								<div class="col-12">
									<Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={$AccountsInterface.account.lockedType} />
								</div>
							{/if}
							<div class="col-12">
								<Input label="Tag" bind:value={$AccountsInterface.account.tag} />
							</div>
						</div>
					</SectionReveal>
				{/if}
			{/if}

			<!--$$$$$$$ BANK CONNECTOR $$$$$$$-->
			{#if $AccountsInterface.account.type == eAccountType.Bank}
				{#if !$AccountsInterface.objects.plaid.plaidLoaded}
					<div class="col-12">
						<ActivityLoader height="160" />
					</div>
				{:else if $AccountsInterface.objects.plaid.plaidError}
					<div class="col-12">
						<h6 class="mt-3">Plaid Error</h6>
						<p>{$AccountsInterface.objects.plaid.plaidError}</p>
						<Button kind="default" size="sm" text="Reload Plaid" onClick={() => accounts.loadPlaid()} />
					</div>
				{:else if $AccountsInterface.objects.plaid.plaidMeta && !$AccountsInterface.objects.plaid.plaidError}
					<div class="col-12">
						<h6 class="mt-3">Plaid Linked Successfully</h6>
						<p class="mb-0">Plaid link to your bank account has been created. Assign a name and click on complete button to save your connector.</p>
					</div>
				{/if}
				<div class="col-12">
					<Input label="Bank Connector Name" bind:value={$AccountsInterface.account.name} required />
				</div>
			{/if}
		</div>
	</svelte:component>
{/if}

{#if $AccountInterfaceMPCRecoveryWarning.open}
	<ModalHandler
		bind:open={$AccountInterfaceMPCRecoveryWarning.open}
		title="Non-Recoverable Wallet Selected"
		kind="warning"
		actionText={$AccountsInterface.account.mpcRecovery.available ? 'Continue With Recoverable' : 'Continue With Non-Recoverable'}
		on:submit={() => accounts.create(advancedMode, { mpc: { term_skip_recovery_feature: !$AccountsInterface.account.mpcRecovery.available, mpc_signed: false } })}
	>
		<p>You've chosen not to opt-in for the Recoverable MPC Wallet feature. Please be aware that if you lose access to your wallet keys, your funds may be permanently unrecoverable.</p>
		<p>The Recoverable MPC Wallet allows administrators to assist in key recovery, ensuring you never lose access to your assets.</p>
		<div class="flex flex-col gap-2">
			<span class="fs100 t-6">Would you like to change your selection?</span>
			<ToggleSwitch
				label="Recoverable Funds"
				subText="Optional"
				tip="A Recoverable MPC Wallet is a feature that ensures you never lose access to your funds, even if you misplace your wallet keys. By choosing this option, you'll have the added security of knowing that if you ever lose your keys, two administrators can help you recover your wallet and access your funds. This means you don’t have to worry about permanently losing your money due to lost keys. Opting for a Recoverable MPC Wallet provides peace of mind and an extra layer of security for your digital assets."
				bind:checked={$AccountsInterface.account.mpcRecovery.available}
				on:check={() => {}}
			/>
		</div>
	</ModalHandler>
{/if}

{#if $AccountsInterface.objects.modal.open}
	<ModalHandler
		bind:open={$AccountsInterface.objects.modal.open}
		kind={$AccountsInterface.objects.modal.kind ? $AccountsInterface.objects.modal.kind : 'success'}
		title={$AccountsInterface.objects.modal.title}
		text={$AccountsInterface.objects.modal.text}
		singleAction={false}
		actionText="Create Another"
		differentiateCloseClick
		on:submit={() => {
			accounts.resetWizard();
			accounts.init();
			$AccountsInterface.account.forceOriginalBlockchain = false;
			isBBWallet = false;
		}}
		on:clickclose={() => (open = false)}
	/>
{/if}
