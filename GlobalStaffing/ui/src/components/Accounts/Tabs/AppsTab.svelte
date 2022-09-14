<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Context, DataGrid, Label, ToggleButton, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { exchangeTypesArray, exchangeTypes, getKeyByValue } from '../../../services/misc/types';
	import { device } from '../../../services/utilities/general';
	import { accountInformation, publicTokens } from '../../../services/utilities/stores';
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
		proxyList = await core.getProxies();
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
		<Modal
			title="Edit"
			kind="crystal"
			open={modalOpen}
			width={600}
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
							disabled
							bind:selectedValue={data.exchangeID}
							className="mt-3"
							on:select={() => {
								core.handleType(true);
							}}
							itemsConstructor="text:name,value:id"
							items={exchangeTypesArray} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Dropdown label="Proxy" forceDefault={[{ name: 'Default', id: 0 }]} items={proxyList} itemsConstructor="text:name,value:id" bind:selectedValue={data.proxyID} />
						</div>
						<div class="px-1 mt-4">
							<Button
								disabled={data.proxyID == 0 ? true : false}
								icon={$AccountsInterface.states.proxyState == 'default'
									? 'exchange'
									: $AccountsInterface.states.proxyState == 'load'
									? 'nopack/animated-fixed-loader'
									: $AccountsInterface.states.proxyState == 'success'
									? 'nopack/animated-success'
									: 'warning-red'}
								text="Test"
								size="lg"
								iconSize="s"
								onClick={() => core.checkProxy(data.proxyID)}
								kind="default" />
						</div>
					</div>
				</div>

				<div class="fg mb-3 row">
					<div class="col-12 d-flex">
						<div class="flex-1">
							<Input bind:value={data.apiKey} label="API Key" />
						</div>
						<div class="px-1 mt-4">
							<Button
								disabled={data.apiKey == '' ? true : false}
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
								onClick={() => core.checkApp(data)}
								kind="default" />
						</div>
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
		</Modal>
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
