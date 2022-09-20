<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon, ToggleSwitch } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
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
	onMount(async () => {
		await core.getAccounts();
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

	const edit = async (e) => {
		data = e;
		if (e.type == 1 || e.type == 2 || e.type == 3) {
			await core.getWallets();
		}
		if (e.type == 6) {
			await core.getCards();
		}
		modalOpen = true;
	};

	const handleClose = async (e = true) => {		
		modalOpen = false;
		modalInfo = false;
		if (e == true) {
			await core.close();
			await core.getAccounts();
		}
		success = undefined;
		data = undefined;
		deleteProccess = false;
		
	};

	const saveAccount = async (dt) => {
		dt.status = 3;
		let result = await core.saveAccount(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};

	const deleteDialog = async (e) => {
		data = e;
		modalDialog = true;
	};

	const removeAccount = async (dt) => {
		deleteProccess = true;
		dt.status = 4;
		let result = await core.saveAccount(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};
</script>

{#if $AccountsInterface.objects.accounts.length > 0 && $AccountsInterface.states.isLoad}
	<div class="container page_main mb-3">
		<div class="dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6" className="mb-0">
				<div class="g-h">
					<div class="g-c">Name</div>
					<div class="g-c">Type</div>
					<div class="g-c">Transfers</div>
					<div class="g-c">Balances</div>
					<div class="g-c action" />
				</div>
				{#each $AccountsInterface.objects.accounts as wallet}
					<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="g-c mor3 flex-1">
							{wallet.displayName}
						</div>
						<div class="g-c mor3 flex-1">
							{wallet.typeName}
						</div>
						<div class="g-c mor3 flex-1">
							<SvgIcon className={wallet.isTransferAllowed ? 'text-success' : 'text-warning'} icon={wallet.isTransferAllowed ? 'check' : 'cross'} />
						</div>
						<div class="g-c mor3 flex-1">
							<SvgIcon className={wallet.checkBalance ? 'text-success' : 'text-warning'} icon={wallet.checkBalance ? 'check' : 'cross'} />
						</div>
						<div class="g-c action">
							<div class="d-flex gap-1 justify-content-end">
								<Device type="desktop">
									<div class="d-flex gap-1 opacity0 align-items-center">
										<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => edit(wallet)} />
									</div>
								</Device>
								<Context
									items={[
										{ text: 'Edit', onClick: () => edit(wallet) },
										wallet.typeName !== 'Primary Wallet' && wallet.typeName !== 'Rewards Wallet'
											? { text: 'Remove', onClick: () => deleteDialog(wallet), class: 'text-danger' }
											: null,
									]} />
							</div>
						</div>
					</div>
				{/each}
			</DataGrid>
		</div>
	</div>

	{#if modalOpen}
		<EditAccount 
		editType = "wallet"		
		data={data}
		handleClose={() => handleClose()}
		saveAccount={() => saveAccount(data)}
		/>
	{/if}

	{#if modalInfo}
		<Modal
			open={modalInfo}
			kind={success ? 'success' : 'error'}
			title={success ? 'Account ' + (deleteProccess == true ? 'Deleted' : 'Updated') + ' Successfully' : 'Something is not right'}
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
			text={data.displayName}
			on:submit={() => removeAccount(data)} />
	{/if}
{:else}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{/if}
