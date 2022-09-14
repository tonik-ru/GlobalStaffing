<script lang="ts">
	import _ from '../../../services/utilities/languages';
	import { Button, Context, DataGrid, Label, Link, Device, ModalHandler, Modal, Ticket, Tabs, Input, Dropdown, SvgIcon } from './../../../services/elements';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { AccountsInterface, Accounts } from '../services';
	import { appTypes, findById } from '../../../services/misc/types';
	// import MissingData from '../MissingData.svelte';
	const core = new Accounts();

	let modalOpen = false;

	onMount(async () => {
		await core.getBanks();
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


</script>

{#if $AccountsInterface.objects.banks.length > 0 && $AccountsInterface.states.isLoadBanks}
	<div class="container page_main mb-3">
		<div class="mb-4 dt w100">
			<DataGrid search sortable mobileFlex={false} mobileColumnsIndex="0,6"  className="mb-0">
				<div class="g-h">
					<div class="g-c">Name</div>
					<div class="g-c">API Key</div>
					<div class="g-c">Banks</div>

					<div class="g-c action" />
				</div>
				{#each $AccountsInterface.objects.banks as app}
					<div class="g-r flex-wrap" on:mouseenter={(event) => rowActions(event, true)} on:mouseleave={(event) => rowActions(event, false)}>
						<div class="g-c mor3 flex-1">
							{app.name}
						</div>
						<div class="g-c mor3 flex-1">
							<!-- {findById(app.type, appTypes)} -->
							{app.institutionName}
						</div>
						<div class="g-c mor3 flex-1">
							<span class="dgrid_usage_rel" data-tip={generateTip(app.accounts)}>
							{app.accounts.length}
						</span>
						</div>
						<div class="g-c action">
							<div class="d-flex gap-1 justify-content-end">
								{#if !app.locked}
									<Device type="desktop">
										<div class="d-flex gap-1 opacity0 align-items-center">
											<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit" onClick={() => console.log(app)} />
										</div>
									</Device>
									<Context
										items={[
											{ text: 'Edit', onClick: () => console.log(app) },
											{ text: 'Remove', onClick: () => console.log(app), class: 'text-danger' },
										]} />
								{/if}
							</div>
						</div>
					</div>
				{/each}
			</DataGrid>
		</div>
	</div>
{:else if !$AccountsInterface.states.isLoadBanks}
	<div class="container page_main mb-5">
		<ActivityLoader />
	</div>
{:else}
	<div class="container page_main mb-5">
		<div class="mb-4 dt w100 grid_regular">
			<div id="MainContent_noDebitMsg" class="missingDataMessage mis_payee">
				<img src="/ui/public/content/images/modules/missingBank@2x.png" width="96" alt="Missing Payees" />
				<span class="messageTitle">Add Your Bank Account.</span>
				<span class="messageText">Please add a bank by clicking on the "Add Bank" button.</span>
				<Button icon="add-plus" text="Add Bank" className="round btn-lg AlignCenter" />
			</div>
		</div>
	</div>
{/if}
