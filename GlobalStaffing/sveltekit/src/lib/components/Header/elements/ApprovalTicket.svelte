<script context="module" lang="ts">
</script>

<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import fetch from '$lib/services/utilities/fetch';
	import { FormatString } from '$lib/services/utilities/format';
	import { transactionDetailsInit } from '$lib/components/Transactions/services';
	import { device } from '$lib/services/utilities/general';
	import { Dates } from '$lib/services/utilities/dates';
	import { Button } from '$lib/services/elements';
	import { Approvals, getCustomers } from '$lib/components/Header/services';
	import { eApprovalType } from '$lib/services/misc/types';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import { AnnouncementsInterface, ApprovalMethods } from '$lib/components/Header/services';
	import { pendingApprovalDetails } from '$lib/components/Approvals/services';
	import { accountInformation, customersList } from '$services/utilities/stores';

	import { switchCustomer } from '$components/Header/services';
	export let approval: ServerAPI.Transactions.processTransactionSignatureResponse;
	export let core: Approvals | undefined = undefined;
	export let size: 'sm' | 'lg' = 'lg';
	export let className: string = '';
	export let approveButtonType: 'primary light' | 'primary alt' = 'primary light';

	const dispatch = createEventDispatcher();

	let approveTmr: NodeJS.Timeout | undefined = undefined;
	const approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse, action: eApprovalType) => {
		clearTimeout(approveTmr);
		approveTmr = setTimeout(async () => {
			if (!core) {
				core = new Approvals();
			}
			await core.approve({ approve: e, transactionID: item.transactionID ?? 0, approveID: item.id, action, userTriggered: true, approveObject: item });
			await core.getApprovals(true);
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
		}, 100);
	};

	const handleSwitchCustomer = async (customerID: number) => {
		let customerLink = '';
		try {
			if (!$customersList) {
				const customers = await getCustomers();
				if (customers) {
					$customersList = customers;
				}
			}
			if (!$customersList) {
				return;
			}
			const combinePinnedUnpinned = [...$customersList.pinned, ...$customersList.notpinned];
			const customer = combinePinnedUnpinned.find((customer: any) => customer.id === customerID);
			if (customer) {
				customerLink = customer.link;
			}
		} catch (error) {
			console.error(error);
		}
		await fetch.POSTJSON('usersLogin', { switchC: customerLink });
		await switchCustomer(customerLink);
	};

	const allowActions = (approval: ServerAPI.Transactions.processTransactionSignatureResponse) => {
		let allow = true;
		if (approval.action === eApprovalType.Recovery || approval.action === eApprovalType.TransferRule || approval.action === eApprovalType.Wallet) {
			allow = true;
		} else {
			if (approval.action === eApprovalType.MPCSign && approval.customerID === $accountInformation.cid) {
				allow = true;
			} else if (approval.action === eApprovalType.Admin && !approval.coldWallet) {
				allow = true;
			} else if (approval.action === eApprovalType.Admin && approval.coldWallet && approval.customerID === $accountInformation.cid) {
				allow = true;
			} else {
				// allow = false;
				allow = true; // enhanced to support cross customer mpc signatures
			}
		}
		return allow;
	};
</script>

<div class="b-r b-r flex flex-col {$device.desktop ? 'bg-whitesmoke p-3' : ' bg-whitesmoke p-3'} {className}">
	{#if approval.action === eApprovalType.Wallet}
		<span
			class="{size === 'lg' ? 'fs100' : 'fs90'} lh-1 t-6 bbLink c-p mb-1 flex flex-row items-center justify-start gap-1 truncate"
			on:click={() => pendingApprovalDetails(approval)}
			on:keyup={(e) => e.key === 'Enter' && pendingApprovalDetails(approval)}
			role="button"
			tabindex="0"
		>
			<SvgIcon icon="external-link" size={12} />
			{approval.detail} Wallet - <span class="t-i truncate">{approval.type}</span>
		</span>
		{#if approval.userNote}
			<span class="fs80 t-i truncate">
				{approval.userNote}
			</span>
		{/if}
	{:else if approval.action === eApprovalType.TransferRule}
		<span
			class="{size === 'lg' ? 'fs100' : 'fs90'} lh-1 t-6 bbLink c-p mb-1 flex flex-row items-center justify-start gap-1 truncate"
			on:click={() => pendingApprovalDetails(approval)}
			on:keyup={(e) => e.key === 'Enter' && pendingApprovalDetails(approval)}
			role="button"
			tabindex="0"
			data-tip="Transfer Rule {approval.detail}"
		>
			<SvgIcon icon="external-link" size={12} />
			Transfer Rule {approval.detail}
		</span>
		{#if approval.userNote}
			<span class="fs80 t-i truncate">
				{approval.userNote}
			</span>
		{/if}
	{/if}
	<div class="flex flex-row">
		<div class="minW0 flex flex-col justify-center">
			<div class="minW0 flex flex-col justify-center {size === 'lg' ? '' : ''}">
				{#if approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign || approval.action === eApprovalType.Recovery}
					<span
						class="{size === 'lg' ? 'fs100' : 'fs90'} lh-md t-6 bbLink c-p mb-1 truncate"
						on:click={() => transactionDetailsInit(Number(approval.transactionID), { approval })}
						on:keyup={(e) => e.key === 'Enter' && transactionDetailsInit(Number(approval.transactionID), { approval })}
						role="button"
						tabindex="0"
					>
						{#if approval.action === eApprovalType.Recovery}
							<SvgIcon icon="support" size={10} className="mt--1 relative text-danger" />
						{/if}
						{approval.detail || 'Transaction'}
					</span>
				{/if}
				<span class="db fs80">ID: {approval.transactionID || approval.id} | {Dates.TimeAgo(approval.createDate)}</span>
				<div class="fs80 {size === 'lg' ? 'lh-md' : 'lh-md'} ">
					{#if approval.triggerBy}
						<span>By: {approval.triggerBy}</span>
						<span class="text-muted">&nbsp;|&nbsp;</span>
					{/if}
					<span
						class=" c-p text-underline"
						data-tip="Switch to {approval.customer} account"
						on:click={() => handleSwitchCustomer(approval.customerID)}
						on:keyup={(e) => e.key === 'Enter' && handleSwitchCustomer(approval.customerID)}
						role="button"
						tabindex="0">{approval.customer}</span
					>
				</div>
			</div>
		</div>

		<div
			class="t-6 ac-e justify-end {size === 'lg' ? 'fs130 mt-1' : 'fs110 mt--1 relative mt-0 pt-0'} relative ms-auto text-right {approval.action === eApprovalType.MPCSign || approval.coldStorageID
				? 'mb-2'
				: ''}"
		>
			{#if approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign || approval.action === eApprovalType.Recovery}
				<span class="db fs80 lh-1">
					{#if approval.amountCoin < -99}
						DUST
					{:else if approval.amountCoin < 0}
						Withdraw {Math.abs(approval.amountCoin)}%
					{:else}
						{FormatString.Currency(approval.amountCoin, { forceCrypto: true, currency: approval.coinCode })}
					{/if}
				</span>
				<span class="db fs80 t-4 lh-sm mb-1">≈{FormatString.Currency(approval.amountFiat, { forceCrypto: false })}</span>
			{/if}

			{#if size === 'sm'}
				<div class="approveRejectBtns flex flex-row items-center gap-0">
					{#if allowActions(approval)}
						<Button
							text={approval.action === eApprovalType.MPCSign ? 'Sign' : approval.coldStorageID && approval.action !== eApprovalType.Recovery ? 'Approve & Sign' : 'Approve'}
							size="sm"
							kind={approveButtonType}
							className="w100 fs80 px-2 py-1 btr0 bbr0 lh-1 cbtnappr"
							onClick={() => approve(true, approval, approval.action)}
							loadingShowOnClick
							loadingMinimumShowTime={3000}
						/>
						<!-- <Context /> -->
						<Button
							text={approval.action === eApprovalType.MPCSign || approval.coldStorageID ? 'Cancel' : 'Reject'}
							size="sm"
							kind="default wire"
							className="px-1 py-1 fs80 w100 btl0 bbl0 lh-1 cbtnappr"
							onClick={() => approve(false, approval, approval.action)}
							loadingShowOnClick
							loadingMinimumShowTime={3000}
						/>
					{:else}
						<Button
							text="Switch Customer To Sign"
							size="sm"
							kind="default wire"
							icon="external-link"
							iconSize={10}
							iconAlign="right"
							className="px-1 py-1 fs80 w100 lh-1 cbtnappr t-6"
							onClick={() => handleSwitchCustomer(approval.customerID)}
							loadingShowOnClick
							loadingMinimumShowTime={3000}
						/>
					{/if}
				</div>
			{/if}
		</div>
	</div>
	{#if !allowActions(approval)}
		<span
			class="ns fs80 mfs70 t-6 lh-sm b-r bg-default justify-content-md-center c-p mt-1 flex flex-row items-center justify-start gap-2 p-2"
			on:click={() => handleSwitchCustomer(approval.customerID)}
			on:keyup={(e) => e.key === 'Enter' && handleSwitchCustomer(approval.customerID)}
			role="button"
			tabindex="0"
		>
			<SvgIcon icon="key" size={$device.desktop ? 11 : 14} className="text-warning" />
			Required: Switch to "{approval.customer}" account to sign this transaction
		</span>
	{:else if approval.action === eApprovalType.MPCSign || (approval.coldStorageID && approval.action !== eApprovalType.Recovery)}
		<span class="ns fs80 mfs70 t-6 lh-sm b-r bg-default justify-content-md-center mt-1 flex flex-row items-center justify-start gap-2 p-2">
			<SvgIcon icon="key" size={$device.desktop ? 11 : 14} className="text-warning" />
			<!-- Requires a private key. -->
			{#if approval._coldKeyAvailable}
				Your private key will be used to sign this transaction
			{:else}
				Private key will be required to sign this transaction
			{/if}
		</span>
	{:else if approval.action === eApprovalType.Recovery}
		<span class="">
			<SvgIcon icon="key" size={11} className="text-warning" />
			Administrators Approval
		</span>
	{/if}

	{#if size === 'lg'}
		<div class="mw100 mt-3 flex flex-row items-center gap-0">
			{#if allowActions(approval)}
				<Button
					text={approval.action === eApprovalType.MPCSign ? 'Sign' : approval.coldStorageID && approval.action !== eApprovalType.Recovery ? 'Approve & Sign' : 'Approve'}
					icon="check-black"
					size="sm"
					className="w100 btr0 bbr0"
					onClick={() => approve(true, approval, approval.action)}
					loadingShowOnClick
					loadingMinimumShowTime={3000}
				/>
				<Button
					text="Reject"
					iconSize={14}
					iconClass="text-danger"
					icon="close"
					size="sm"
					kind="default"
					className="w100 btl0 bbl0"
					onClick={() => approve(false, approval, approval.action)}
					loadingShowOnClick
					loadingMinimumShowTime={3000}
				/>
			{:else}
				<Button
					text="Switch Customer To Sign"
					size="sm"
					kind="default wire"
					icon="external-link"
					iconSize={10}
					iconAlign="right"
					className="px-1 py-1 fs80 w100 lh-1 cbtnappr t-6"
					onClick={() => handleSwitchCustomer(approval.customerID)}
					loadingShowOnClick
					loadingMinimumShowTime={3000}
				/>
			{/if}
		</div>
	{/if}
</div>

<!-- svelte-ignore css-unused-selector -->
<style>
	:global(.approveRejectBtns .cbtnappr) {
		height: 28px;
		min-height: 28px;
		min-width: 80px;
		width: 80px;
		font-size: 11px !important;
	}

	/* desktop only */
	@media (min-width: 992px) {
		:global(.h-primary:hover .approveRejectBtns .btn-primary) {
			background: var(--color-success) !important;
			border-color: var(--color-success) !important;
		}
		:global(.h-primary:hover .approveRejectBtns .btn-primary:hover) {
			opacity: 0.9 !important;
		}
	}
</style>
