<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { permissions } from '$lib/services/utilities/permissions';
	import Button from '$lib/components/elements/Button.svelte';
	import ToggleButton from '$lib/components/elements/ToggleButton.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import Modal from '$lib/components/elements/Modal.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';

	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts, getApps, AccountsManagePageInterface, getForwardToAccounts } from './services';
	import { device } from '$lib/services/utilities/general';
	import { accountInformation, publicTokensConsolidated, apps } from '$lib/services/utilities/stores';
	import { eAccountType, eExchangeTypes } from '$lib/services/misc/types';
	import DeFiBadge from '$lib/components/Dashboard/components/DeFiBadge.svelte';
	import DefiTradingWalletInfoModal from '$lib/components/Payments3/Components/DefiTradingWalletInfoModal.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import Note from '$lib/components/elements/Note.svelte';

	export let open = false,
		dashboard = false,
		editType = '';
	// data;

	let accounts_ = [{}],
		proxyList: iProxy[] = [],
		mounted = false,
		defiTradingWalletInfoModal = false;
	const core = new Accounts();

	// state key are copied from types.ts
	const stateIcons = {
		0: 'exchange',
		1: 'nopack/animated-fixed-loader',
		2: 'warning-red',
		3: 'nopack/animated-success'
	};

	type StateIconsKeys = keyof typeof stateIcons;

	onMount(async () => {
		if (dashboard) {
			await core.formatIfDashboard();
		} else {
			await getApps();
		}
		await getForwardToAccounts($AccountsManagePageInterface.accountEditInterface.data.id);

		if ($AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.Exchange) {
			proxyList = await core.getProxies();
		}
		if ($AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.Bank) {
			await core.getBanks();
		}
		mounted = true;
	});

	onDestroy(async () => {
		mounted = false;
		proxyList = [];
	});

	const getItems = () => {
		return Object.keys(eExchangeTypes).map((k) => ({ name: k, id: eExchangeTypes[k as Payments.exchangeTypes] }));
	};

	const proxyStateIcon = () => {
		return stateIcons[$AccountsManagePageInterface.states.proxyState as StateIconsKeys] || 'exchange';
	};

	const appStateIcon = () => {
		return stateIcons[$AccountsManagePageInterface.states.appState as StateIconsKeys] || 'exchange';
	};
</script>

<Modal
	bind:open
	allowFootSlot={true}
	kind="crystal"
	title="Edit"
	on:close={() => {
		core.closeModal();
	}}
	on:submit={() => {
		core.updateAccount(dashboard);
	}}
>
	<div slot="subtitle" class="w-full! {!$device.desktop ? 'hidden' : ''}">
		<div class="w-full! flex flex-col flex-row gap-1 md:flex-row">
			<div class="w-full! flex items-center justify-between gap-1">
				<div class="w-full! md:p-0 flex flex-col items-center justify-center gap-6 p-4 md:flex-row">
					<div class="mw100 gap-1">
						<h5 class="mb-1">Edit {$AccountsManagePageInterface.accountEditInterface.data.name}</h5>
					</div>
				</div>
			</div>
		</div>
	</div>
	{#if mounted}
		{#if $AccountsManagePageInterface.accountEditInterface.app}
			{#if $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.IncomeWallet || $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.StorageWallet || $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.InterestWalet}
				<div class="flex flex-col gap-6">
					<div class="fg row">
						<Dropdown label="Wallet" disabled readonly items={$apps} itemsConstructor="text:name,value:id" bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.data.appID} />
					</div>
					<div class="fg row">
						<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.name} label="Name" />
					</div>
					{#if !$device.desktop && $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.StorageWallet}
						<div class="fg row">
							<ToggleSwitch label="Pin To Dashboard" bind:checked={$AccountsManagePageInterface.accountEditInterface.data.favorite} />
						</div>
					{/if}

					{#if $permissions.settingsData.customer.allowReserve && !$AccountsManagePageInterface.accountEditInterface.data.isBB && $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.StorageWallet}
						<div class="col-12">
							<div class="flex gap-1">
								<ToggleSwitch bind:checked={$AccountsManagePageInterface.accountEditInterface.data.autoReplenish} />
								<div
									class="lh-1 ns c-p flex flex-col gap-1"
									on:click={() => ($AccountsManagePageInterface.accountEditInterface.data.autoReplenish = !$AccountsManagePageInterface.accountEditInterface.data.autoReplenish)}
									on:keydown={(e) => {
										if (e.key === 'Enter') {
											$AccountsManagePageInterface.accountEditInterface.data.autoReplenish = !$AccountsManagePageInterface.accountEditInterface.data.autoReplenish;
										}
									}}
									role="button"
									tabindex={0}
								>
									<span class="flex items-center gap-1">DeFi Optimize <DeFiBadge className="top-0" /></span>
									<span class="fs80 flex gap-2"
										>Gas will auto-replenish to enable immediate transactions <Link
											className="inline-flex float-end fs90 t-4"
											kind="default"
											icon="info"
											size="xs"
											iconSize={10}
											text="More"
											onClick={() => (defiTradingWalletInfoModal = true)}
										/>
									</span>
								</div>
							</div>
							{#if $AccountsManagePageInterface.accountEditInterface.data.autoReplenish}
								<Note
									className="mt-2"
									kind="info"
									title="DeFi Wallet Requires a Small Fee"
									text="A small amount of ≤$1.00 will be deduced from your fees account, in order to activate your DeFi wallet and approve smart contract interactions."
								/>
							{/if}
						</div>
					{/if}
				</div>
			{:else if editType == 'addresses'}
				<div>
					<div class="fg row">
						<div class="col-12">
							<ToggleButton
								label="Coin *"
								disabled
								coins
								required
								preselectItem={false}
								items={$publicTokensConsolidated}
								itemsConstructor="text:coinCode,value:coinCode,value2:network,sub:network"
								bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.data.bankName}
							/>
						</div>
						<!-- <div class="col-6">
                    <ToggleButton label="Network" required preserveSelectedValue items={networks} itemsConstructor="text:network,value:network" bind:selectedValue={data.network} />
                </div> -->
					</div>
					<div class="fg row">
						<div class="col-12 flex">
							<div class="flex-1">
								<Input
									actionIcon="eye"
									actionIconTip="View"
									actionIconFunction={() =>
										window.open(
											$AccountsManagePageInterface.accountEditInterface.data.typeAccount != 'bankconnector' &&
												$AccountsManagePageInterface.accountEditInterface.data.typeAccount != 'apiconnector' &&
												$AccountsManagePageInterface.accountEditInterface.data.blockchainInternalURL &&
												$AccountsManagePageInterface.accountEditInterface.data.isBB &&
												!$AccountsManagePageInterface.accountEditInterface.data.isCreditAccount
												? $AccountsManagePageInterface.accountEditInterface.data.blockchainInternalURL
												: $AccountsManagePageInterface.accountEditInterface.data.blockchainExternalURL,
											'_blank'
										)}
									bind:value={$AccountsManagePageInterface.accountEditInterface.data.bankID}
									label="Wallet"
									disabled
								/>
							</div>
							<div class="px-1">
								<Button icon="clipboard" size="lg" iconSize="s" clipboard={$AccountsManagePageInterface.accountEditInterface.data.bankID} kind="default" />
							</div>
						</div>
					</div>
					<div class="fg row">
						<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.name} label="Wallet Name *" />
					</div>
					{#if !$AccountsManagePageInterface.accountEditInterface.data.isSecretKeyExists}
						<div class="fg row">
							<div class="col-12">
								<Dropdown
									label="Auto-Transfer To"
									forceDefault={[{ name: 'Off', GroupID: 0 }]}
									items={accounts_}
									itemsConstructor="text:name,value:GroupID"
									bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.app.forwardToGroupID}
								/>
							</div>
						</div>
						<div class="fg row">
							<div class="col-12 mt-3">
								<ToggleSwitch
									label="Enable BB Wallet"
									bind:checked={$AccountsManagePageInterface.accountEditInterface.data.forceOriginalBlockchain}
									disabled={$AccountsManagePageInterface.accountEditInterface.data.coins && $AccountsManagePageInterface.accountEditInterface.data.coins.length > 1}
								/>
								<span class="fs70 text-muted db mt-1">
									BB Wallet is faster and has lower transaction fees.
									<br />
									Disabling will create a non-BB wallet on coin's original network.
								</span>
							</div>
						</div>
					{/if}
				</div>
			{:else if $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.Bank}
				<!-- <div>
					<div class="fg  row">
						<Dropdown
							label="Bank"
							disabled
							readonly
							items={$AccountsManagePageInterface.accounts.plaids}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.data.plaidID}
						/>
					</div>
					<div class="fg  row">
						<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.name} label="Name" />
					</div>
				</div> -->
			{:else if $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.Exchange && $AccountsManagePageInterface.accountEditInterface.app}
				<div>
					<div class="fg row">
						<div class="col-12">
							<ToggleButton
								disabled
								bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.app.exchangeID}
								className="mt-3"
								on:select={() => {
									core.handleType(true);
								}}
								itemsConstructor="text:name,value:id"
								items={getItems()}
							/>
						</div>
					</div>
					<div class="fg row">
						<div class="col-12 flex">
							<div class="flex-1">
								<Dropdown
									label="Proxy"
									forceDefault={[{ name: 'Default', id: 0 }]}
									items={proxyList}
									itemsConstructor="text:name,value:id"
									bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.app.proxyID}
								/>
							</div>

							<div class="px-1">
								<Button
									disabled={$AccountsManagePageInterface.accountEditInterface.app.proxyID == 0 ? true : false}
									icon={proxyStateIcon()}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkProxy($AccountsManagePageInterface.accountEditInterface.app?.proxyID)}
									kind="default"
								/>
							</div>
						</div>
					</div>

					<div class="fg row">
						<div class="col-12 flex">
							<div class="flex-1">
								<Input bind:value={$AccountsManagePageInterface.accountEditInterface.app.apiKey} label="API Key" />
							</div>
							<div class="px-1">
								<Button
									disabled={$AccountsManagePageInterface.accountEditInterface.app.apiKey == '' ? true : false}
									icon={appStateIcon()}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkApp($AccountsManagePageInterface.accountEditInterface.app)}
									kind="default"
								/>
							</div>
						</div>
					</div>
					<div class="fg row">
						<div class="col-12">
							<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.secretKey} label="Secret Key" />
						</div>
					</div>
					<div class="fg row">
						<div class="col-12">
							<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.name} label="Connector Name" />
						</div>
					</div>
					{#if $accountInformation?.isSuperUser}
						<div class="fg row">
							<div class="col-12">
								<Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={$AccountsManagePageInterface.accountEditInterface.data.lockedType} />
							</div>
						</div>
					{/if}
					<div class="fg row">
						<div class="col-12">
							<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.tag} label="Tag" />
						</div>
					</div>
				</div>
			{:else if $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.DebitCard && $AccountsManagePageInterface.accountEditInterface.app}
				<div>
					<div class="fg row">
						<div class="col-12">
							<Input bind:value={$AccountsManagePageInterface.accountEditInterface.app.bankName} label="Card" disabled />
						</div>
					</div>
					<div class="fg row">
						<div class="col-12">
							<Input bind:value={$AccountsManagePageInterface.accountEditInterface.data.name} label="Name" />
						</div>
					</div>
					<div class="fg row rowSeparatorTitle"><span>Card Auto Replenish Settings</span></div>
					<div class="fg row">
						<div class="col-12">
							<Label
								text="Auto Replenish"
								tip={`This feature will ensure that your debit card always funded.  System will fund the card with amount of your choice once card's balance falls below choosen threshold. Prinmary Account will be used to fund your card and must have enough funds to settle transaction.  Fees may apply.`}
							/>
							<ToggleSwitch
								bind:checked={$AccountsManagePageInterface.accountEditInterface.app.autoReplenish}
								on:change={() => {
									core.toggleAutoReplanish($AccountsManagePageInterface.accountEditInterface.app);
								}}
							/>
						</div>
					</div>
					<div class="fg row">
						<div class="col-12">
							<!-- bind:value={$AccountsEditInterface.app.autoReplinishMinTrigger_} -->
							<Input
								format="currency"
								bind:valueUnmasked={$AccountsManagePageInterface.accountEditInterface.app.autoReplinishMinTrigger}
								disabled={!$AccountsManagePageInterface.accountEditInterface.app.autoReplenish}
								label="Minimal Balance"
							/>
						</div>
					</div>
					<div class="fg row">
						<div class="col-12">
							<!-- bind:value={$AccountsEditInterface.app.autoReplinishAmount_} -->
							<Input
								format="currency"
								bind:valueUnmasked={$AccountsManagePageInterface.accountEditInterface.app.autoReplinishAmount}
								disabled={!$AccountsManagePageInterface.accountEditInterface.app.autoReplenish}
								label="Replenish Amount"
							/>
						</div>
					</div>
				</div>
			{/if}

			<!-- {#if $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.DebitCard || $AccountsManagePageInterface.accountEditInterface.data.type === eAccountType.StorageWallet}
				<div class="flex w-full! flex-row gap-1 flex-col md:flex-row mt-2">
					<ToggleSwitch label="Pin To Dashboard" bind:checked={$AccountsManagePageInterface.accountEditInterface.data.favorite} />
				</div>
			{/if} -->
		{/if}
	{:else}
		<ActivityLoader />
	{/if}
</Modal>

{#if defiTradingWalletInfoModal}
	<DefiTradingWalletInfoModal bind:open={defiTradingWalletInfoModal} />
{/if}
