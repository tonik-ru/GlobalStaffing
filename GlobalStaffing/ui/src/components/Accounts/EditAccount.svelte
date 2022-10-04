<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, ToggleButton, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from '../../services/elements';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts, getApps, proxyStateTypes, AccountsEditInterface } from './services';
	import { device } from '../../services/utilities/general';
	import { accountInformation, publicTokensConsolidated, apps } from '../../services/utilities/stores';
	import { exchangeTypes, accountType } from '../../services/misc/types';

	export let open = false,
		dashboard = false,
		editType = '';
	// data;

	let accounts_ = [{}],
		proxyList = [],
		mounted = false;
	const core = new Accounts();

	// state key are copied from types.ts
	const stateIcons = {
		0: 'exchange',
		1: 'nopack/animated-fixed-loader',
		2: 'warning-red',
		3: 'nopack/animated-success',
	};

	onMount(async () => {
		await getApps();
		if (dashboard) {
			await core.formatIfDashboard();
		}

		if ($AccountsEditInterface.data['type'] === accountType.Exchange) {
			proxyList = await core.getProxies();
		}
		mounted = true;
	});

	onDestroy(async () => {
		mounted = false;
		proxyList = [];
	});
</script>

{#if mounted}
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
		}}>
		<div slot="subtitle" class="w100 {$device.mobile ? 'd-none' : ''}">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
				<div class="d-flex ai-c jc-between gap-1 w100">
					<div class="d-flex ai-c jc-c gap-4 flex-column flex-md-row w100 p-4 p-md-0">
						<div class="mw100 gap-1">
							<h5 class="mb-1">Edit {$AccountsEditInterface.data['name']}</h5>
						</div>
					</div>
				</div>
			</div>
		</div>
		{#if $AccountsEditInterface.data['type'] === accountType.IncomeWallet || $AccountsEditInterface.data['type'] === accountType.StorageWallet || $AccountsEditInterface.data['type'] === accountType.InterestWalet}
			<div>
				<div class="fg mb-3 row">
					<Dropdown label="Wallet" disabled readonly items={$apps} itemsConstructor="text:name,value:id" bind:selectedValue={$AccountsEditInterface.data['appID']} />
				</div>
				<div class="fg mb-3 row">
					<Input bind:value={$AccountsEditInterface.data['name']} label="Name" />
				</div>
				{#if $device.mobile && $AccountsEditInterface.data['type'] === accountType.StorageWallet}
					<div class="fg mb-3 row">
						<ToggleSwitch label="Pin on Dashboard" bind:checked={$AccountsEditInterface.data['favorite']} />
					</div>
				{/if}
			</div>
		{:else if editType == 'addresses'}
			<div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<ToggleButton
							label="Coin *"
							disabled
							coins
							required
							preselectItem={false}
							items={$publicTokensConsolidated}
							itemsConstructor="text:coinCode,value:coinCode,value2:network,sub:network"
							bind:selectedValue={$AccountsEditInterface.data['bankName']} />
					</div>
					<!-- <div class="col-6">
                    <ToggleButton label="Network" required preserveSelectedValue items={networks} itemsConstructor="text:network,value:network" bind:selectedValue={data.network} />
                </div> -->
				</div>
				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Input
								actionIcon="eye"
								actionIconTip="View"
								actionIconFunction={() =>
									window.open(
										$AccountsEditInterface.data['typeAccount'] != 'bankconnector' &&
											$AccountsEditInterface.data['typeAccount'] != 'apiconnector' &&
											$AccountsEditInterface.data['blockchainInternalURL'] &&
											$AccountsEditInterface.data['isBB'] &&
											!$AccountsEditInterface.data['isCreditAccount']
											? $AccountsEditInterface.data['blockchainInternalURL']
											: $AccountsEditInterface.data['blockchainExternalURL'],
										'_blank'
									)}
								bind:value={$AccountsEditInterface.data['bankID']}
								label="Wallet"
								disabled />
						</div>
						<div class="px-1 mt-4">
							<Button icon="clipboard" size="lg" iconSize="s" clipboard={$AccountsEditInterface.data['bankID']} kind="default" />
						</div>
					</div>
				</div>
				<div class="fg mb-3 row">
					<Input bind:value={$AccountsEditInterface.data['name']} label="Wallet Name *" />
				</div>
				{#if !$AccountsEditInterface.data['isSecretKeyExists']}
					<div class="fg mb-3 row">
						<div class="col-12">
							<Dropdown
								label="Auto-Transfer To"
								forceDefault={[{ name: 'Off', GroupID: 0 }]}
								items={accounts_}
								itemsConstructor="text:name,value:GroupID"
								bind:selectedValue={$AccountsEditInterface.data['forwardToGroupID']} />
						</div>
					</div>
					<div class="fg mb-3 row">
						<div class="col-12 mt-3">
							<ToggleSwitch
								label="Enable BB Wallet"
								bind:checked={$AccountsEditInterface.data['forceOriginalBlockchain']}
								disabled={$AccountsEditInterface.data['coins'] && $AccountsEditInterface.data['coins'].length > 1} />
							<span class="fs70 text-muted db mt-1">BB Wallet is faster and has lower transaction fees.<br />Disabling will create a non-BB wallet on coin's original network.</span>
						</div>
					</div>
				{/if}
			</div>
		{:else if $AccountsEditInterface.data['type'] === accountType.Bank}
			<div>
				<div class="fg mb-3 row">
					<Dropdown label="Bank" disabled readonly items={$AccountsInterface.objects.banks} itemsConstructor="text:name,value:id" bind:selectedValue={$AccountsEditInterface.data['appID']} />
				</div>
				{#if $AccountsEditInterface.data['app'][0]?.name}
					<div class="fg mb-3 row">
						<Input bind:value={$AccountsEditInterface.data['app'][0].name} label="Name" />
					</div>
				{/if}
			</div>
		{:else if $AccountsEditInterface.data['type'] === accountType.Exchange && Array.isArray($AccountsEditInterface.data['app'])}
			<div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<ToggleButton
							disabled
							bind:selectedValue={$AccountsEditInterface.data['app'][0].exchangeID}
							className="mt-3"
							on:select={() => {
								core.handleType(true);
							}}
							itemsConstructor="text:name,value:id"
							items={Object.keys(exchangeTypes).map((k) => ({ name: k, id: exchangeTypes[k] }))} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Dropdown
								label="Proxy"
								forceDefault={[{ name: 'Default', id: 0 }]}
								items={proxyList}
								itemsConstructor="text:name,value:id"
								bind:selectedValue={$AccountsEditInterface.data['app'][0].proxyID} />
						</div>
						{#if $AccountsEditInterface.data && $AccountsEditInterface.data['app'] && $AccountsEditInterface.data['app'][0] && $AccountsEditInterface.data['app'][0]}
							<div class="px-1 mt-4">
								<Button
									disabled={$AccountsEditInterface.data['app'][0].proxyID == 0 ? true : false}
									icon={stateIcons[$AccountsInterface.states.proxyState] || 'exchange'}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkProxy($AccountsEditInterface.data['app'][0].proxyID)}
									kind="default" />
							</div>
						{/if}
					</div>
				</div>

				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Input bind:value={$AccountsEditInterface.data['app'][0].apiKey} label="API Key" />
						</div>
						{#if $AccountsEditInterface.data && $AccountsEditInterface.data['app'] && $AccountsEditInterface.data['app'][0] && $AccountsEditInterface.data['app'][0]}
							<div class="px-1 mt-4">
								<Button
									disabled={$AccountsEditInterface.data['app'][0].apiKey == '' ? true : false}
									icon={stateIcons[$AccountsInterface.states.appState] || 'exchange'}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkApp($AccountsEditInterface.data['app'][0])}
									kind="default" />
							</div>
						{/if}
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={$AccountsEditInterface.data['secretKey']} label="Secret Key" />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={$AccountsEditInterface.data['name']} label="Connector Name" />
					</div>
				</div>
				{#if $accountInformation.isSuperUser}
					<div class="fg mb-3 row">
						<div class="col-12">
							<Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={$AccountsEditInterface.data['lockedType']} />
						</div>
					</div>
				{/if}
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={$AccountsEditInterface.data['tag']} label="Tag" />
					</div>
				</div>
			</div>
		{:else if $AccountsEditInterface.data['type'] === accountType.DebitCard && Array.isArray($AccountsEditInterface.data['app'])}
			<div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={$AccountsEditInterface.data['app'][0].bankName} label="Card" disabled />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={$AccountsEditInterface.data['name']} label="Name" />
					</div>
				</div>
				<div class="fg mb-3 row rowSeparatorTitle"><span>Card Auto Replenish Settings</span></div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Label
							text="Auto Replenish"
							tip={`This feature will ensure that your debit card always funded.  System will fund the card with amount of your choice once card's balance falls below choosen threshold. Prinmary Account will be used to fund your card and must have enough funds to settle transaction.  Fees may apply.`} />
						<ToggleSwitch
							bind:checked={$AccountsEditInterface.data['app'][0].autoReplenish}
							on:change={() => {
								core.toggleAutoReplanish($AccountsEditInterface.data);
							}} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<!-- bind:value={$AccountsEditInterface.data['app'][0].autoReplinishMinTrigger_} -->
						<Input
							format="currency"
							bind:valueUnmasked={$AccountsEditInterface.data['app'][0].autoReplinishMinTrigger}
							disabled={$AccountsEditInterface.data &&
								$AccountsEditInterface.data['app'] &&
								$AccountsEditInterface.data['app'][0] &&
								!$AccountsEditInterface.data['app'][0].autoReplenish}
							label="Minimal Balance" />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<!-- bind:value={$AccountsEditInterface.data['app'][0].autoReplinishAmount_} -->
						<Input
							format="currency"
							bind:valueUnmasked={$AccountsEditInterface.data['app'][0].autoReplinishAmount}
							disabled={$AccountsEditInterface.data &&
								$AccountsEditInterface.data['app'] &&
								$AccountsEditInterface.data['app'][0] &&
								!$AccountsEditInterface.data['app'][0].autoReplenish}
							label="Replenish Amount" />
					</div>
				</div>
			</div>
		{/if}

		<div
			slot="footSlot"
			class="w100 {$device.mobile || ($AccountsEditInterface.data['type'] !== 1 && $AccountsEditInterface.data['type'] !== 2 && $AccountsEditInterface.data['type'] !== 3) ? 'd-none' : ''}">
			{#if $AccountsEditInterface.data['type'] === accountType.DebitCard || $AccountsEditInterface.data['type'] === accountType.StorageWallet}
				<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
					<div class="d-flex ai-c jc-between gap-1 w100">
						<div class="d-flex ai-c jc-c gap-4 flex-column flex-md-row w100 p-4 p-md-0">
							<div class="mw100 gap-1">
								<div class="fg mb-3 row">
									<ToggleSwitch label="Pin on Dashboard" bind:checked={$AccountsEditInterface.data['favorite']} />
								</div>
							</div>
						</div>
					</div>
				</div>
			{/if}
		</div>
	</Modal>
{/if}
