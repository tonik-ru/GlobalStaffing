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
	import { publicTokens, accountInformation, publicTokensConsolidated, menus } from '../../../services/utilities/stores';

	import { device } from '../../../services/utilities/general';
	import EditAccount from './EditAccount.svelte';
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
		
		modalOpen = false;
		modalInfo = false;
		if (e == true) {
			await core.close();
			await core.getWallets();
		}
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
	<div class="container page_main mb-3">
		<div class="mb-4 dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6"  className="mb-0">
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
		<EditAccount 
			editType = 'addresses'
			data={data}
			handleClose={() => handleClose()}
			saveAccount={() => saveAccount(data)}
		/>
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
