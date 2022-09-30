<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, ToggleButton, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from '../../services/elements';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts, getApps, proxyStateTypes } from './services';
	import { device } from '../../services/utilities/general';
	import { accountInformation, publicTokensConsolidated, apps } from '../../services/utilities/stores';
	import { exchangeTypes, accountType } from '../../services/misc/types';

	export let open = false;
	export let editType = '';
	export let data;

	let accounts_ = [{}],
		proxyList = [],
		mounted = false;
	const core = new Accounts();

	onMount(async () => {
		await getApps();

		if (data.type === accountType.Exchange) {
			proxyList = await core.getProxies();
		}
		mounted = true;
	});

	onDestroy(() => {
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
		on:submit={() => {
			core.updateAccount();
		}}>
		<div slot="subtitle" class="w100 {$device.mobile ? 'd-none' : ''}">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
				<div class="d-flex i-vc justify-content-between gap-1 w100">
					<div class="d-flex i-vc justify-content-center gap-4 flex-column flex-md-row w100 p-4 p-md-0">
						<div class="mw100 gap-1">
							<h5 class="mb-1">Edit {data.name}</h5>
						</div>
					</div>
				</div>
			</div>
		</div>
		{#if data.type === accountType.IncomeWallet || data.type === accountType.StorageWallet || data.type === accountType.InterestWalet}
			<div>
				<div class="fg mb-3 row">
					<Dropdown label="Wallet" disabled readonly items={$apps} itemsConstructor="text:name,value:id" bind:selectedValue={data.appID} />
				</div>
				<div class="fg mb-3 row">
					<Input bind:value={data.name} label="Name" />
				</div>
				{#if $device.mobile && data.type === accountType.StorageWallet}
					<div class="fg mb-3 row">
						<ToggleSwitch label="Pin on Dashboard" bind:checked={data.favorite} />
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
							bind:selectedValue={data.bankName} />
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
										data.typeAccount != 'bankconnector' && data.typeAccount != 'apiconnector' && data.blockchainInternalURL && data.isBB && !data.isCreditAccount
											? data.blockchainInternalURL
											: data.blockchainExternalURL,
										'_blank'
									)}
								bind:value={data.bankID}
								label="Wallet"
								disabled />
						</div>
						<div class="px-1 mt-4">
							<Button icon="clipboard" size="lg" iconSize="s" clipboard={data.bankID} kind="default" />
						</div>
					</div>
				</div>
				<div class="fg mb-3 row">
					<Input bind:value={data.name} label="Wallet Name *" />
				</div>
				{#if !data.isSecretKeyExists}
					<div class="fg mb-3 row">
						<div class="col-12">
							<Dropdown
								label="Auto-Transfer To"
								forceDefault={[{ name: 'Off', GroupID: 0 }]}
								items={accounts_}
								itemsConstructor="text:name,value:GroupID"
								bind:selectedValue={data.forwardToGroupID} />
						</div>
					</div>
					<div class="fg mb-3 row">
						<div class="col-12 mt-3">
							<ToggleSwitch label="Enable BB Wallet" bind:checked={data.forceOriginalBlockchain} disabled={data.coins && data.coins.length > 1} />
							<span class="fs70 text-muted db mt-1">BB Wallet is faster and has lower transaction fees.<br />Disabling will create a non-BB wallet on coin's original network.</span>
						</div>
					</div>
				{/if}
			</div>
		{:else if data.type === accountType.Bank}
			<div>
				<div class="fg mb-3 row">
					<Dropdown label="Bank" disabled readonly items={$AccountsInterface.objects.banks} itemsConstructor="text:name,value:id" bind:selectedValue={data.appID} />
				</div>
				<div class="fg mb-3 row">
					<Input bind:value={data.app[0].name} label="Name" />
				</div>
			</div>
		{:else if data.type === accountType.Exchange && Array.isArray(data.app)}
			<div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<ToggleButton
							disabled
							bind:selectedValue={data.app[0].exchangeID}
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
							<Dropdown label="Proxy" forceDefault={[{ name: 'Default', id: 0 }]} items={proxyList} itemsConstructor="text:name,value:id" bind:selectedValue={data.app[0].proxyID} />
						</div>
						{#if data && data.app && data.app[0] && data.app[0]}
							<div class="px-1 mt-4">
								<Button
									disabled={data.app[0].proxyID == 0 ? true : false}
									icon={$AccountsInterface.states.proxyState === proxyStateTypes.initial
										? 'exchange'
										: $AccountsInterface.states.proxyState === proxyStateTypes.loading
										? 'nopack/animated-fixed-loader'
										: $AccountsInterface.states.proxyState === proxyStateTypes.success
										? 'nopack/animated-success'
										: 'warning-red'}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkProxy(data.app[0].proxyID)}
									kind="default" />
							</div>
						{/if}
					</div>
				</div>

				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Input bind:value={data.app[0].apiKey} label="API Key" />
						</div>
						{#if data && data.app && data.app[0] && data.app[0]}
							<div class="px-1 mt-4">
								<Button
									disabled={data.app[0].apiKey == '' ? true : false}
									icon={$AccountsInterface.states.appState == 'default'
										? 'exchange'
										: $AccountsInterface.states.appState == 'load'
										? 'nopack/animated-fixed-loader'
										: $AccountsInterface.states.appState == 'success'
										? 'nopack/animated-success'
										: 'warning-red'}
									text="Test"
									size="lg"
									iconSize="s"
									onClick={() => core.checkApp(data.app[0])}
									kind="default" />
							</div>
						{/if}
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={data.secretKey} label="Secret Key" />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={data.name} label="Connector Name" />
					</div>
				</div>
				{#if $accountInformation.isSuperUser}
					<div class="fg mb-3 row">
						<div class="col-12">
							<Dropdown label="Coin Exchange" items={$AccountsInterface.objects.coinExchanges} bind:selectedValue={data.lockedType} />
						</div>
					</div>
				{/if}
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={data.tag} label="Tag" />
					</div>
				</div>
			</div>
		{:else if data.type === accountType.DebitCard && Array.isArray(data.app)}
			<div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={data.app[0].bankName} label="Card" disabled />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input bind:value={data.name} label="Name" />
					</div>
				</div>
				<div class="fg mb-3 row rowSeparatorTitle"><span>Card Auto Replenish Settings</span></div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Label
							text="Auto Replenish"
							tip={`This feature will ensure that your debit card always funded.  System will fund the card with amount of your choice once card's balance falls below choosen threshold. Prinmary Account will be used to fund your card and must have enough funds to settle transaction.  Fees may apply.`} />
						<ToggleSwitch bind:checked={data.app[0].autoReplenish} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input format="currency" bind:value={data.app[0].autoReplinishMinTrigger} disabled={data && data.app && data.app[0] && !data.app[0].autoReplenish} label="Minimal Balance" />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input format="currency" bind:value={data.app[0].autoReplinishAmount} disabled={data && data.app && data.app[0] && !data.app[0].autoReplenish} label="Replenish Amount" />
					</div>
				</div>
			</div>
		{/if}

		<div slot="footSlot" class="w100 {$device.mobile || (data.type !== 1 && data.type !== 2 && data.type !== 3) ? 'd-none' : ''}">
			{#if data.type === accountType.DebitCard || data.type === accountType.StorageWallet}
				<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
					<div class="d-flex i-vc justify-content-between gap-1 w100">
						<div class="d-flex i-vc justify-content-center gap-4 flex-column flex-md-row w100 p-4 p-md-0">
							<div class="mw100 gap-1">
								<div class="fg mb-3 row">
									<ToggleSwitch label="Pin on Dashboard" bind:checked={data.favorite} />
								</div>
							</div>
						</div>
					</div>
				</div>
			{/if}
		</div>
	</Modal>
{/if}
