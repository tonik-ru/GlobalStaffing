<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Modal, DataGrid, Input, Dropdown, Button, Label, ToggleButton, Device, Context } from '../../services/elements';
	import { createEventDispatcher, onMount, onDestroy } from 'svelte';
	import { Approvals, ApprovalsInterface } from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { device } from '../../services/utilities/general';

	export let open = false;
	export let title = 'Transactions Approval';
	export let data = undefined;
	export let text = '';

	let aprovals: any;
	let core = new Approvals();

	onDestroy(async () => {});

	onMount(async () => {
		aprovals = await core.getApprovals();
		console.log(aprovals);
	});

	const rowActions = (event: any, show: boolean) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const approve = async (e: any, id: string) => {
		console.log(e);
		await core.approve(e, id);
	};

	const approveAll = async (e: any) => {
		for (var i = 0; i < e.length; i++) {
			await core.approve(1, e[i].transactionID, true);
		}
	};

	const handleMouseEnter = (event: any) => {
		rowActions(event, true);
	}

	const handleMouseLeave = (event: any) => {
		rowActions(event, false);
	}
</script>

{#if $ApprovalsInterface.states.modalOpen && aprovals != undefined}
	<svelte:component
		this={Modal}
		kind="crystal"
		actionText="Approve All ({aprovals.length})"
		hidePrimaryButton={aprovals.length <= 1 ? true : false}
		titleClass={'jc-c'}
		open={$ApprovalsInterface.states.modalOpen}
		width={950}
		contentClass="bg-none shadow_n p-0"
		{title}
		{text}
		on:close={() => core.handleCloseModal()}
		on:submit={() => approveAll(aprovals)}>
		<div slot="subtitle" class="w100 {$device.mobile ? 'd-none' : ''}">
			<div class="d-flex w100 flex-row gap-1 flex-column flex-md-row">
				<div class="d-flex ai-c jc-between gap-1 w100">
					<div class="d-flex ai-c jc-c gap-4 flex-column flex-md-row w100 p-4 p-md-0">
						<div class="mw100 gap-1">
							<h5 class="mb-1">{title}</h5>
						</div>
					</div>
				</div>
			</div>
		</div>
		<div id="Approvals">
			<div class="container">
				<div class="dt w100">
					{#if $ApprovalsInterface.data.length > 0}
						<DataGrid mobileFlex={true} className="mb-0">
							<!-- mobileColumnsIndex="0,1,4" -->
							<Device type="desktop,tablet">
								<div class="g-h">
									<div class="g-c">ID</div>
									<div class="g-c">Amount</div>
									<div class="g-c">Customer</div>
									<div class="g-c">Detail</div>
									<div class="g-c">Created by</div>
									<div class="g-c">Type</div>
									<div class="g-c action" />
								</div>
							</Device>
							{#each $ApprovalsInterface.data as aproval}
								<div
									class="g-r ai-c flex-wrap  {$device.mobile ? 'flex-column' : ''} {$device.mobile && $ApprovalsInterface.data.length > 1 ? 'mb-2' : ''}"
									on:mouseenter={handleMouseEnter}
									on:mouseleave={handleMouseLeave}>
									<div class="g-c mor1 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="ID" className="fs80 m0 my-1" /></Device>
										{aproval.transactionID}
									</div>
									<div class="g-c mor2 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="Amount" className="fs80 m0 my-1" /></Device>
										{aproval.amountFiat}
									</div>
									<div class="g-c mor3 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="Customer" className="fs80 m0 my-1" /></Device>
										{aproval.customer}
									</div>
									<div class="g-c mor4 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="Detail" className="fs80 m0 my-1" /></Device>
										{aproval.detail}
									</div>
									<div class="g-c mor5 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="Created By" className="fs80 m0 my-1" /></Device>
										{aproval.triggerBy}
									</div>
									<div class="g-c mor6 va-middle flex-1 mw100">
										<Device type="mobile"><Label text="Type" className="fs80 m0 my-1" /></Device>
										{aproval.type}
									</div>
									<div class="g-c va-middle mor7 {$device.mobile ? '' : 'action'}  mw100">
										{#if $device.desktop && $ApprovalsInterface.data.length > 1}
											<Context
												items={[
													{ text: 'Approve', onClick: () => approve(1, aproval.transactionID) },
													{ text: 'Reject', onClick: () => approve(0, aproval.transactionID), class: 'text-danger' },
												]} />
										{:else}
											<div class="d-flex gap-1 {$device.mobile ? '' : 'jc-e'}  mw100">
												<div class="d-flex gap-1 opacity1 ai-c mw100 flex-row">
													<Button
														text={$device.desktop ? '' : 'Approve'}
														icon="check-black"
														size="sm"
														kind="success"
														className="w100"
														data-tip="Approve"
														onClick={() => approve(1, aproval.transactionID)} />
													<Button
														text={$device.desktop ? '' : 'Reject'}
														icon="close"
														size="sm"
														kind="danger"
														className="w100"
														data-tip="Reject"
														onClick={() => approve(0, aproval.transactionID)} />
												</div>
											</div>
										{/if}
									</div>
								</div>
							{/each}
						</DataGrid>
					{:else}
						<ActivityLoader />
					{/if}
				</div>
			</div>
		</div>
	</svelte:component>
{/if}

<style>
	.va-middle {
		vertical-align: middle !important;
	}
</style>
