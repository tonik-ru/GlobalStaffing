<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Context, DataGrid, Label, ToggleButton, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { exchangeTypesArray, exchangeTypes, getKeyByValue } from '../../../services/misc/types';
	import { device } from '../../../services/utilities/general';
	import { accountInformation, publicTokens } from '../../../services/utilities/stores';
	import EditAccount from './EditAccount.svelte';
	// import MissingData from '../MissingData.svelte';
	const core = new Accounts();

	let modalOpen = false;
	let modalInfo = false;
	let modalDialog = false;
	let deleteProccess = false;
	let success = undefined;
	let data;
	let proxyList = [];

	onMount(async () => {
		await core.getApps();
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

	const handleClose = async (e = true) => {
		modalOpen = false;
		modalInfo = false;
		if (e == true) {
			await core.close();
			await core.getApps();
		}
		success = undefined;
		data = undefined;
		deleteProccess = false;
	};
	const saveAccount = async (dt) => {
		dt.status = 3;
		let result = await core.saveApp(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};
	const edit = async (e) => {
		data = e;
		// proxyList = await core.getProxies();
		modalOpen = true;
		deleteProccess = false;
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

{#if $AccountsInterface.objects.apps.length > 0 && $AccountsInterface.states.isLoadApps}
	<div class="container page_main mb-3">
		<div class="mb-4 dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6"  className="mb-0">
				<div class="g-h">
					<div class="g-c">Name</div>
					<div class="g-c">Type</div>
					<div class="g-c">API Key</div>
					<div class="g-c">Usage</div>
					<div class="g-c action" />
				</div>
				{#each $AccountsInterface.objects.apps as app}
					{#if app.exchangeID > 0}
						<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
							<div class="g-c mor3 flex-1">
								{app.name}
							</div>
							<div class="g-c mor3 flex-1">
								{getKeyByValue(exchangeTypes, app.exchangeID)}
							</div>
							<div class="g-c mor3 flex-1">
								{app.apiKey}
							</div>
							<div class="g-c mor3 flex-1">
								{#if app.usage.length > 0}
									<span class="dgrid_usage_rel">
										{app.usage.length}
									</span>
								{/if}
							</div>
							<div class="g-c action">
								<div class="d-flex gap-1 justify-content-end">
									<Device type="desktop">
										<div class="d-flex gap-1 opacity0 align-items-center">
											<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => edit(app)} />
											<!-- <Button icon="clone" size="sm" kind="default" data-tip="Clone" onClick={() => console.log(app)} /> -->
										</div>
									</Device>
									<Context
										items={[
											{ text: 'Edit', onClick: () => edit(app) },
											// { text: 'Clone', onClick: () => console.log(app) },
											{ text: 'Remove', onClick: () => deleteDialog(app), class: 'text-danger' },
										]} />
								</div>
							</div>
						</div>
					{/if}
				{/each}
			</DataGrid>
		</div>
	</div>
	{#if modalOpen}
	
		<EditAccount 
			editType = "apps"
			data={data}
			handleClose={() => handleClose()}
			saveAccount={() => saveAccount(data)}
		/>
		
	{/if}
	{#if modalInfo}
		<Modal
			open={modalInfo}
			kind={success ? 'success' : 'error'}
			title={success ? 'App ' + (deleteProccess == true ? 'Deleted' : 'Updated') + ' Successfully' : 'Something is not right'}
			on:close={() => {
				success ? handleClose(true) : null;
			}} />
	{/if}

	{#if modalDialog}
		<ModalHandler
			type="empty"
			singleAction={false}
			bind:open={modalDialog}
			title={'Are you sure you want to remove App?'}
			actionText={'Remove'}
			actionKind="danger"
			contentClass="text-center pb0"
			titleClass="justify-content-center"
			text={data.name}
			on:submit={() => removeAccount(data)} />
	{/if}
{:else if !$AccountsInterface.states.isLoadApps}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{:else}
	<div class="container page_main mb-5">
		<div class="mb-4 dt w100 grid_regular">
			<div id="MainContent_noDebitMsg" class="missingDataMessage mis_payee">
				<img src="/assets/content/images/modules/missingApp@2x.png" width="72" alt="Missing Payees" />
				<span class="messageTitle">Add Your First App.</span>
				<span class="messageText">Please add an app by clicking on the "Add App" button.</span>
				<Button icon="add-plus" text="Add App" className="round btn-lg AlignCenter" />
			</div>
		</div>
	</div>
{/if}
