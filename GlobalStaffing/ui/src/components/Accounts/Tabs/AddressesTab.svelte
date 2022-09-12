<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import {
		Button,
		Context,
		ToggleSwitch,
		ToggleButton,
		DataGrid,
		SectionReveal,
		Label,
		Link,
		Device,
		ModalHandler,
		Modal,
		Ticket,
		Tabs,
		Input,
		Dropdown,
		SvgIcon,
		AuthCheck,
	} from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { exchangesTypes, findById } from '../../../services/misc/types';
	import { publicTokens, accountInformation, publicTokensConsolidated, menus } from '../../../services/utilities/stores';

	import { device } from '../../../services/utilities/general';

	// import MissingData from '../MissingData.svelte';
	const core = new Accounts();

	let modalOpen = false;
	let modalInfo = false;
	let modalDialog = false;
	let deleteProccess = false;
	let success = undefined;
	let data;
	let networks = [];
	let showMoreOptions = false;
	let accounts = [];

	onMount(async () => {
		await core.getWallets();
	});
	onDestroy(async () => {
		await core.close();
	});

	const rowActions = (event, show) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const generateTip = (e) => {
		let tipText = '';
		for (let i = 0; i < e.length; i++) {
			tipText += i == e.length - 1 ? e[i].name : e[i].name + ', ';
		}
		return tipText;
	};

	const handleClose = async (e = true) => {
		console.log('closing', data);
		if (e == true) {
			await core.close();
			await core.getWallets();
		}
		modalOpen = false;
		modalInfo = false;
		success = undefined;
		if (data !== undefined) {
			data.forceOriginalBlockchain = !data.forceOriginalBlockchain;
		}
		data = undefined;
		deleteProccess = false;
		showMoreOptions = false;
	};

	const saveAccount = async (dt) => {
		dt.status = 3;
		dt.forceOriginalBlockchain = !dt.forceOriginalBlockchain;
		let result = await core.saveApp(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};

	const edit = async (e) => {
		let ac = await core.getAccounts();
		accounts = ac.filter((x) => {
			return x.isDepositAllowed;
		});
		await loadNetworks(e);
		data = e;
		data.forceOriginalBlockchain = !data.forceOriginalBlockchain;
		modalOpen = true;
	};

	const loadNetworks = async (e) => {
		networks = await core.availableNetworks(e.bankName);
	};

	const openBlank = (e) => {
		let url = 'https://etherscan.io/address/' + e;
		window.open(url, '_blank').focus();
	};

	const exportWallet = async (e) => {
		await core.exportW(e.id);
	};

	const deleteDialog = async (e) => {
		data = e;
		modalDialog = true;
	};

	const removeAccount = async (dt) => {
		deleteProccess = true;
		dt.status = 4;
		let result = await core.saveApp(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};
</script>

{#if $AccountsInterface.objects.wallets.length > 0 && $AccountsInterface.states.isLoadWallets}
	<div class="container page_main mb-5">
		<div class="mb-4 dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6">
				<div class="g-h">
					<div class="g-c">Name</div>
					<div class="g-c">Coin</div>
					<div class="g-c">Address</div>
					<div class="g-c">Usage</div>
					<div class="g-c action" />
				</div>
				{#each $AccountsInterface.objects.wallets as app}
					<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="g-c mor3 flex-1">
							{app.name}
						</div>
						<div class="g-c mor3 flex-1">
							{app.bankName}
						</div>
						<div class="g-c mor3 flex-1">
							<a href={'https://etherscan.io/address/' + app.bankID} target="_blank">{app.bankID}</a>
							{#if app.bbWallet !== ''}
								<span class="db w100 cb fs80">Powered by Blockchain Bank</span>
							{/if}
						</div>
						<div class="g-c mor3 flex-1">
							{#if app.usage.length > 0}
								<span class="dgrid_usage_rel" data-tip={generateTip(app.usage)}>
									{app.usage.length}
								</span>
							{/if}
						</div>
						<div class="g-c action">
							<div class="d-flex gap-1 justify-content-end">
								{#if !app.locked}
									<Device type="desktop">
										<div class="d-flex gap-1 opacity0 align-items-center">
											<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => edit(app)} />
											<!-- <Button icon="external-link" size="sm" kind="default" data-tip="Export" onClick={() => exportWallet(app)} /> -->
										</div>
									</Device>
									<Context
										items={[
											{ text: 'Edit', onClick: () => edit(app) },
											// { text: 'Export', onClick: () => exportWallet(app) },
											{ text: 'Remove', onClick: () => deleteDialog(app), class: 'text-danger' },
										]} />
								{/if}
							</div>
						</div>
					</div>
				{/each}
			</DataGrid>
		</div>
	</div>
	{#if modalOpen}
		<Modal
			title="Edit"
			open={modalOpen}
			kind="crystal"
			on:submit={() => saveAccount(data)}
			on:close={() => {
				handleClose(false);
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
							<Input actionIcon="eye" actionIconTip="View" actionIconFunction={() => openBlank(data.bankID)} bind:value={data.bankID} label="Wallet" disabled />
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
					<!-- <SectionReveal bind:reveal={showMoreOptions} text="Other Settings"> -->
					<div class="fg mb-3 row">
						<div class="col-12">
							<Dropdown
								label="Auto-Transfer To"
								forceDefault={[{ name: 'Off', GroupID: 0 }]}
								items={accounts}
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
					<!-- </SectionReveal> -->
				{/if}

				<!-- <div class="fg mb-3 row">
					<Input bind:value={data.name} label="Private Key" />
					<small class="muted">*Wallet without a private key will be imported as read-only wallet.</small>
				</div>
				<div class="fg mb-3 row">
					<Label
						text="Replenish Gas"
						tip={'Gas refers to the fee, or pricing value, required to successfully conduct a transaction. \n This feature will make sure payee wallet has at least $1 USD in ETH for gas, and refill automatically up to $7 USD in ETH once balance drops below $1 USD.'} />
					<ToggleSwitch bind:checked={data.favorite} />
				</div>
				<div class="fg mb-3 row">
					<div class="col-6">
						<Label
							text="Floating Wallet"
							tip={'Wallet may be automatically regenerated based on schedule. All existing funds will be automatically moved to a new wallet. This will minimize the risk of your wallet being compromised. \n  We strongly recommend to keep this feature activated if you plan to keep substantial amount of funds in the wallet. \n Note: Fee ($1.00 + gas fee) will apply in order to complete this process.'} />
						<Dropdown
							items={[
								{ name: 'Off', id: '' },
								{ name: 'Every 1 days', id: '1' },
								{ name: 'Every 3 days', id: '3' },
								{ name: 'Every 7 days', id: '7' },
								{ name: 'Every 30 days', id: '30' },
								{ name: 'Every 60 days', id: '60' },
								{ name: 'Every 90 days', id: '90' },
							]}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={data.appID} />
					</div>
					<div class="col-6">
						<Label
							text="Proxy Wallet"
							tip={'Proxy Wallet will be ceated in case coin exchange needed. Only needed funds will be exposed for coin exchange operation.\n We strongly recommend to keep this feature activated if you plan to keep substantial amount of funds in the wallet. \n Note: Fee (gas fee) will apply in order to complete this process.'} />
						<Dropdown
							items={[
								{ name: 'Auto', id: '0' },
								{ name: 'On', id: '1' },
								{ name: 'Off', id: '2' },
							]}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={data.proxyID} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-6">
						<Label
							text="Threat Monitor"
							tip={'System will monitor wallet for any unauthorized transactions and will attempt to move funds out to safe location before they can be stolen. \n We strongly recommend to keep this feature activated if you plan to keep substantial amount of funds in the wallet. \n Note: Fee (gas fee) will apply in order to complete this process.'} />
						<Dropdown
							items={[
								{ name: 'Auto', id: '0' },
								{ name: 'On', id: '1' },
								{ name: 'Off', id: '2' },
							]}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={data.appID} />
					</div>
					<div class="col-6">
						<Label text="Forward To" />
						<Dropdown
							items={[
								{ name: 'Auto', id: '0' },
								{ name: 'On', id: '1' },
								{ name: 'Off', id: '2' },
							]}
							itemsConstructor="text:name,value:id"
							bind:selectedValue={data.appID} />
					</div>
				</div> -->
			</div>
		</Modal>
	{/if}
	{#if modalInfo}
		<Modal
			open={modalInfo}
			kind={success ? 'success' : 'error'}
			title={success ? 'Wallet ' + (deleteProccess == true ? 'Deleted' : 'Updated') + ' Successfully' : 'Something is not right'}
			on:close={() => {
				success ? handleClose(true) : null;
			}} />
	{/if}

	{#if modalDialog}
		<ModalHandler
			type="empty"
			singleAction={false}
			bind:open={modalDialog}
			title={'Are you sure you want to remove account?'}
			actionText={'Remove'}
			actionKind="danger"
			contentClass="text-center pb0"
			titleClass="justify-content-center"
			text={data.name}
			on:submit={() => removeAccount(data)} />
	{/if}

	{#if $AccountsInterface.states.authOpen}
		<AuthCheck bind:open={$AccountsInterface.states.authOpen} bind:data={$AccountsInterface.objects.authentication} on:submit={() => core.exportW($AccountsInterface.objects.wallet_id)} />
	{/if}
{:else if !$AccountsInterface.states.isLoadWallets}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{/if}
