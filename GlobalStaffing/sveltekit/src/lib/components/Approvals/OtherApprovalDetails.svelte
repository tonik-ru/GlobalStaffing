<script lang="ts">
	import { eApprovalType } from '$services/misc/types';
	import { device } from '$services/utilities/general';
	import { pendingApprovalDetailsInterface, PendingApprovalDetails } from './services';
	import { FormatString } from '$services/utilities/format';
	import { onMount, onDestroy } from 'svelte';
	import Modal from '$elements/Modal.svelte';
	import Button from '$elements/Button.svelte';
	import { AnnouncementsInterface, ApprovalMethods, Approvals } from '$components/Header/services';
	import { createEventDispatcher } from 'svelte';
	import ViewTransferRule from '$components/Settings/TransferRules/ViewTransferRule.svelte';
	import { TransferRules, TransferRulesInterface } from '$components/Settings/TransferRules/services';
	import TransferRuleVisualizer from '$components/Settings/TransferRules/TransferRuleVisualizer.svelte';
	import { accountInformation } from '$services/utilities/stores';
	import { switchUser } from '../Login/services';

	const dispatch = createEventDispatcher();
	let isOwnerCustomer = $pendingApprovalDetailsInterface.item?.customer === $accountInformation.customerName;

	$: typeName = 'Wallet Creation Request';
	$: if ($pendingApprovalDetailsInterface.item?.action === eApprovalType.TransferRule) {
		typeName = 'New Auto-Transfer Creation Request';
	}
	$: modalWidth = $pendingApprovalDetailsInterface?.item?.action === eApprovalType.TransferRule && isOwnerCustomer ? 950 : 500;

	const handleAction = async (e: boolean) => {
		if (!$pendingApprovalDetailsInterface.item) return;
		await approve(e, $pendingApprovalDetailsInterface.item, $pendingApprovalDetailsInterface.item?.action);
		$pendingApprovalDetailsInterface = new PendingApprovalDetails();
	};

	const approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse, action: eApprovalType) => {
		const core = new Approvals();
		await core.approve({ approve: e, transactionID: item.transactionID ?? 0, approveID: item.id, action, userTriggered: true });
		await core.getApprovals();
		const combineApprovals = [...$AnnouncementsInterface.approvals.data, ...$AnnouncementsInterface.mpcSignatures.data];
		let transactionID_isolated = false;
		if (item.transactionID && $AnnouncementsInterface.approvals.states.transactionID === item.transactionID) {
			$AnnouncementsInterface.approvals.states.transactionID = -1;
			transactionID_isolated = true;
		}
		if (!combineApprovals.length || transactionID_isolated) {
			const approvalsMethods = new ApprovalMethods();
			$AnnouncementsInterface.approvals.states = approvalsMethods.states;
		}
		dispatch('approve', { item });
	};

	onDestroy(() => {
		$pendingApprovalDetailsInterface = new PendingApprovalDetails();
	});

	const handleViewTransferRule = async () => {
		const transferRules = new TransferRules();
		await transferRules.createAppsDictionary();
		await transferRules.viewRule($pendingApprovalDetailsInterface.item?.parentID, true);
	};
</script>

{#if $pendingApprovalDetailsInterface.open}
	<Modal bind:open={$pendingApprovalDetailsInterface.open} width={modalWidth} title="Approval Request Details" hidePrimaryButton closeButtonText="Close">
		<div class="d-flex flex-column w100">
			<div class="d-flex flex-row gap-4 w100">
				<div class="d-flex flex-column w100">
					<h6 class="mb-3 db w100 break-word">{typeName}</h6>
					<table id="ruleTable" class="fs90 w100 my-0 my-md-2">
						<tr>
							<td class="text-muted pe-3 nowrap t-5"> Request Date </td>
							<td>
								{FormatString.DateWithTime($pendingApprovalDetailsInterface.item?.createDate)}
							</td>
						</tr>
						<tr>
							<td class="text-muted pe-3 nowrap t-5"> Requested By </td>
							<td>
								{$pendingApprovalDetailsInterface.item?.triggerBy}
							</td>
						</tr>
						<tr>
							<td class="text-muted pe-3 nowrap t-5"> Customer Account </td>
							<td>
								{$pendingApprovalDetailsInterface.item?.customer}
							</td>
						</tr>
						<tr>
							<td class="text-muted pe-3 nowrap t-5"> Details </td>
							<td>
								{$pendingApprovalDetailsInterface.item?.detail}
							</td>
						</tr>
						<tr>
							<td class="text-muted pe-3 nowrap t-5"> Type </td>
							<td>
								{$pendingApprovalDetailsInterface.item?.type}
							</td>
						</tr>
						<tr>
							<td class="text-muted pe-3 nowrap t-5" style="vertical-align: top;"> User Note </td>
							<td class="wb-all">
								{$pendingApprovalDetailsInterface.item?.userNote}
							</td>
						</tr>
						{#if $pendingApprovalDetailsInterface.item?.action === eApprovalType.TransferRule}
							<tr>
								<td class="text-muted pe-3 nowrap t-5" style="vertical-align: middle;"> Transfer Rule </td>
								<td class="">
									{#if isOwnerCustomer}
										<Button icon="eye" iconSize={11} text="{$device.desktop ? 'Edit' : 'View'} Transfer Rule" kind="default" size="xxs" className="" onClick={() => handleViewTransferRule()} />
									{:else}
										<span class="text-muted fs95 t-5">
											Transfer Rule details only available in <span class="t-6">{$pendingApprovalDetailsInterface.item?.customer ?? 'owner'}</span> customer account.
											<span class="bbLink text-underline" style="cursor: pointer;" on:click={() => switchUser()}>Switch accounts.</span>
										</span>
									{/if}
								</td>
							</tr>
						{/if}
					</table>
					<div class="d-flex flex-row gap-2 bg-white b-1 p-2 b-r ss mt-3">
						<Button icon="outline/user-check" iconSize={11} text="Approve Request" kind="primary" size="xs" className=" btn-w1 w50" onClick={() => handleAction(true)} />
						<Button icon="close" iconSize={10} text="Reject Request" kind="default" size="xs" className=" btn-w1 w50" onClick={() => handleAction(false)} />
					</div>
				</div>
				{#if $device.desktop && $pendingApprovalDetailsInterface.item?.action === eApprovalType.TransferRule && isOwnerCustomer}
					<div class="d-flex flex-column w100" style="align-items: stretch;">
						<TransferRuleVisualizer id={$pendingApprovalDetailsInterface.item?.parentID} />
					</div>
				{/if}
			</div>
		</div>
	</Modal>
{/if}

<style>
	@media (min-width: 992px) {
		#ruleTable {
			min-width: 390px;
		}
	}
	table tr td {
		padding-bottom: 5px;
	}
</style>
