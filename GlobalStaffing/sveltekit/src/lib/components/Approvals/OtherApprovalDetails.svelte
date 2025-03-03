<script lang="ts">
    import { eApprovalType } from "$services/misc/types";
    import { pendingApprovalDetailsInterface, PendingApprovalDetails } from "./services";
    import { FormatString } from "$services/utilities/format";
    import { onMount, onDestroy } from "svelte";
    import Modal from "$elements/Modal.svelte";
    import Button from "$elements/Button.svelte";
    import { AnnouncementsInterface, ApprovalMethods, Approvals } from "$components/Header/services";
    import { createEventDispatcher } from "svelte";
    import ViewTransferRule from "$components/Settings/TransferRules/ViewTransferRule.svelte";
    import { TransferRules, TransferRulesInterface } from "$components/Settings/TransferRules/services";

    const dispatch = createEventDispatcher();

    $: typeName = "Wallet Creation Request";
    $: if ($pendingApprovalDetailsInterface.item?.action === eApprovalType.TransferRule) {
        typeName = "New Auto-Transfer Creation Request";
    }

    const handleAction = async (e: boolean) => {
        if (!$pendingApprovalDetailsInterface.item) return;
        await approve(e, $pendingApprovalDetailsInterface.item, $pendingApprovalDetailsInterface.item?.action);
        $pendingApprovalDetailsInterface = new PendingApprovalDetails()
    }

    const approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse, action) => {
        const core = new Approvals();
		await core.approve(e, item.transactionID ?? 0, item.id, action);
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
    })

    const handleViewTransferRule = async () => {
        const transferRules = new TransferRules();
        await transferRules.createAppsDictionary();
        await transferRules.viewRule($pendingApprovalDetailsInterface.item?.parentID, true);
    }

</script>

{#if $pendingApprovalDetailsInterface.open}
    <Modal bind:open={$pendingApprovalDetailsInterface.open} title="Approval Request Details" hidePrimaryButton closeButtonText="Close">
        <div class="d-flex flex-column">
            <div class="d-flex flex-column">
                <div class="d-flex flex-column">
                    <h7 class="mb-2 db">{typeName}</h7>
                    <table class="fs90 grid">
                        <tr>
                            <td class="text-muted pe-3 nowrap">
                                Request Date
                            </td>
                            <td>
                                {FormatString.DateWithTime($pendingApprovalDetailsInterface.item?.createDate)}
                            </td>
                        </tr>
                        <tr>
                            <td class="text-muted pe-3 nowrap">
                                Requested By
                            </td>
                            <td>
                                {$pendingApprovalDetailsInterface.item?.triggerBy}
                            </td>
                        </tr>
                        <tr>
                            <td class="text-muted pe-3 nowrap">
                                Customer Account
                            </td>
                            <td>
                                {$pendingApprovalDetailsInterface.item?.customer}
                            </td>
                        </tr>
                        <tr>
                            <td class="text-muted pe-3 nowrap">
                                Details
                            </td>
                            <td>
                                {$pendingApprovalDetailsInterface.item?.detail}
                            </td>
                        </tr>
                        <tr>
                            <td class="text-muted pe-3 nowrap">
                                Type
                            </td>
                            <td>
                                {$pendingApprovalDetailsInterface.item?.type}
                            </td>
                        </tr>
                        <tr>
                            <td class="text-muted pe-3 nowrap" style="vertical-align: top;">
                                User Note
                            </td>
                            <td class="wb-all">
                                {$pendingApprovalDetailsInterface.item?.userNote}
                            </td>
                        </tr>
                        {#if $pendingApprovalDetailsInterface.item?.action === eApprovalType.TransferRule}
                            <tr>
                                <td class="text-muted pe-3 nowrap " style="vertical-align: middle;">
                                    Transfer Rule
                                </td>
                                <td class="">
                                    <Button icon="eye" iconSize={11} text="View Transfer Rule" kind="default" size="xxs" className="" onClick={() => handleViewTransferRule()} />
                                </td>
                            </tr>
                        {/if}
                        <tr>
                            <td class="text-muted pe-3 nowrap pt-2" style="vertical-align: middle;">
                                Actions
                            </td>
                            <td class="pt-2">
                                <div class="d-flex flex-row gap-2">
                                    <Button icon="outline/user-check" iconSize={11} text="Approve Request" kind="primary light" size="xs" className=" btn-w1" onClick={() => handleAction(true)} />
                                    <Button icon="close" iconSize={10} text="Reject Request" kind="default" size="xs" className=" btn-w1" onClick={() => handleAction(false)} />
                                </div>
                            </td>
                        </tr>
                    </table>
                </div>
                
            </div>
        </div>
    </Modal>
{/if}



<style>
    table tr td {padding-bottom: 5px;}
</style>