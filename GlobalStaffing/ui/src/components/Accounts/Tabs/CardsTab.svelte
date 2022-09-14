<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, ToggleSwitch, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { appTypes, findById } from '../../../services/misc/types';
	import { device } from '../../../services/utilities/general';
	const core = new Accounts();

	let modalOpen = false;
	let modalInfo = false;
	let modalDialog = false;
	let deleteProccess = false;
	let success = undefined;
	let data;

	onMount(async () => {
		await core.getCards();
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
		modalOpen = false;
		modalInfo = false;
		if (e == true) {
			await core.close();
			await core.getCards();
		}
		success = undefined;
		data = undefined;
		deleteProccess = false;
	};
	const saveAccount = async (dt) => {
		dt.status = 3;
		dt.coins = dt.coins == null ? [] : dt.coins;
		dt.type = 6;
		dt.autoReplinishMinTrigger = !dt.autoReplenish ? 0 : String(dt.autoReplinishMinTrigger).includes('$') ? dt.autoReplinishMinTrigger.replace('$', '') : dt.autoReplinishMinTrigger;
		dt.autoReplinishAmount = !dt.autoReplenish ? 0 : String(dt.autoReplinishAmount).includes('$') ? dt.autoReplinishAmount.replace('$', '') : dt.autoReplinishAmount;
		let result = await core.saveApp(dt);
		if (result) {
			success = true;
			modalInfo = true;
		}
	};
	const edit = async (e) => {
		data = e;
		modalOpen = true;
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

{#if $AccountsInterface.objects.cards.length > 0 && $AccountsInterface.states.isLoadCards}
	<div class="container page_main mb-3">
		<div class="mb-4 dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6"  className="mb-0">
				<div class="g-h">
					<div class="g-c">Name</div>
					<div class="g-c">Type</div>
					<div class="g-c">Number</div>
					<div class="g-c">Usage</div>
					<div class="g-c action" />
				</div>
				{#each $AccountsInterface.objects.cards as app}
					<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="g-c mor3 flex-1">
							{app.name}
						</div>
						<div class="g-c mor3 flex-1">
							{findById(app.type, appTypes)}
							{app.bankName}
						</div>
						<div class="g-c mor3 flex-1">
							{app.bankID}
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
										</div>
									</Device>
									<Context
										items={[
											{ text: 'Edit', onClick: () => edit(app) },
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
						<Input bind:value={data.bankName} label="Card" disabled />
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
						<ToggleSwitch bind:checked={data.autoReplenish} />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input format="currency" bind:value={data.autoReplinishMinTrigger} disabled={!data.autoReplenish} label="Minimal Balance" />
					</div>
				</div>
				<div class="fg mb-3 row">
					<div class="col-12">
						<Input format="currency" bind:value={data.autoReplinishAmount} disabled={!data.autoReplenish} label="Replenish Amount" />
					</div>
				</div>
			</div>
		</Modal>
	{/if}

	{#if modalInfo}
		<Modal
			open={modalInfo}
			kind={success ? 'success' : 'error'}
			title={success ? 'Debit Card ' + (deleteProccess == true ? 'Deleted' : 'Updated') + ' Successfully' : 'Something is not right'}
			on:close={() => {
				success ? handleClose(true) : null;
			}} />
	{/if}
	{#if modalDialog}
		<ModalHandler
			type="empty"
			singleAction={false}
			bind:open={modalDialog}
			title={'Are you sure you want to remove debit card?'}
			actionText={'Remove'}
			actionKind="danger"
			contentClass="text-center pb0"
			titleClass="justify-content-center"
			text={data.displayName}
			on:submit={() => removeAccount(data)} />
	{/if}
{:else if !$AccountsInterface.states.isLoadCards}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{:else}
	<div class="container page_main mb-5">
		<div class="mb-4 dt w100 grid_regular">
			<div id="MainContent_noDebitMsg" class="missingDataMessage mis_payee">
				<img src="/assets/content/images/modules/missingCard@2x.png" width="112" alt="Missing Payees" />
				<span class="messageTitle">Link Your Debit Card.</span>
				<span class="messageText">Please link your debit cards by clicking on the "Link New Debit Card" button.</span>
				<Button icon="add-plus" text="Link New Debit Card" className="round btn-lg AlignCenter" />
			</div>
		</div>
	</div>
{/if}
