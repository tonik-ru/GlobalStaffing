<script lang="ts">
	import { walletDetailsListStore, walletDetailsListOpen, NewProfile, walletDetailsListClose } from '../services';
	import SideModal from '$components/elements/SideModal.svelte';
	import WalletAddress from '$components/elements/WalletAddress.svelte';
	import SvgIcon from '$components/elements/SvgIcon.svelte';
	import { FormatString } from '$services/utilities/format';
</script>

{#if $walletDetailsListStore?.open}
	<SideModal bind:open={$walletDetailsListStore.open} title="Wallet Details" on:close={walletDetailsListClose} action={false}>
		<div class="d-flex flex-column gap-2 jc-s ai-s">
			<div class="d-flex flex-column gap-1 jc-s ai-s w100">
				{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]}
					<span class="fs110 t-6 mb-3">
						<WalletAddress shortenMobile address={$NewProfile.toAddress} coinCode={$NewProfile.toCoinCode} network={$NewProfile.preferredNetwork} />
					</span>

					<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
						<table class="w100 confirmTable fs90">
							<tr>
								<td class="text-neutral">Associated Account</td>
								<td class="t-6">
									{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.knownAccountName}
										{$walletDetailsListStore.list[$NewProfile.toAddress].knownAccountName}
									{:else}
										N/A
									{/if}
								</td>
							</tr>
							<tr>
								<td class="text-neutral">First Transaction Date</td>
								<td class="t-6"
									>{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.firstTxDate?.startsWith('000')
										? 'N/A'
										: FormatString.Date($walletDetailsListStore?.list?.[$NewProfile.toAddress]?.firstTxDate)}</td
								>
							</tr>
							<tr>
								<td class="text-neutral">Incoming Transactions</td>
								<td class="t-6">{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.incomingTransactionCount}</td>
							</tr>
							<tr>
								<td class="text-neutral">Outgoing Transactions</td>
								<td class="t-6">{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.outcomingTransactionCount}</td>
							</tr>

							<tr>
								<td class="text-neutral">Is Contract</td>
								<td class="t-6" class:text-danger={$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract}
									>{$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract ? 'Yes' : 'No'}</td
								>
							</tr>

							<tr>
								<td class="text-neutral">Blockchain</td>
								<td class="t-6">
									<a href={$walletDetailsListStore?.list?.[$NewProfile.toAddress]?.explorerURL} target="_blank">Explorer Link</a>
								</td>
							</tr>
						</table>
					</div>
					<span class="fs85 t-4 text-neutral t-i">*Blockchain data is refreshed every 15 minutes</span>

					{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins?.filter((coin) => coin.Balance > 0)?.length}
						<span class="fs90 t-6 text-neutral mt-3">Balances</span>

						<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
							<table class="w100 confirmTable fs90 tlf">
								<tr>
									<th class="w30">Coin</th>
									<!-- <th>Network</th> -->
									<th>Balance</th>
								</tr>
								{#each $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins.filter((coin) => coin.Balance > 0).sort((a, b) => b.Balance - a.Balance) as coin}
									<tr>
										<td class="">{coin.Coin.CoinCode}</td>
										<!-- <td class="">{coin.Coin.Network}</td> -->
										<td class="">{coin.Balance}</td>
									</tr>
								{/each}
							</table>
						</div>

						<span class="fs90 t-6 text-neutral mt-3">Transactions</span>
						<div class="d-flex w100 bg-frame p-0 b-r ss b-1 w100">
							<table class="w100 confirmTable fs90 tlf">
								<tr>
									<th class="w15 mw20">Date</th>
									<th class="w15 mw20">Coin</th>
									<th class="">Amount</th>
									<th class="w20 mw25">Type</th>
								</tr>
								{#if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins?.length}
									{#each $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.coins as coin}
										{#if coin.LastTransactions?.length}
											{#each coin.LastTransactions as transaction}
												<tr>
													<td class="nowrap">{FormatString.Date(transaction.Date)}</td>
													<td class=""><SvgIcon coinCode={coin.Coin.CoinCode} size={16} /></td>
													<td class="fs95">{transaction.Amount}</td>
													<td class="fs90">{transaction.IsIncoming ? 'Incoming' : 'Outgoing'}</td>
												</tr>
											{/each}
										{/if}
									{/each}
								{/if}
							</table>
						</div>
					{:else}
						<span class="fs90 t-6 text-neutral mt-3">No coins found in this wallet</span>
					{/if}
				{:else}
					<span>Failed to load wallet details</span>
				{/if}
			</div>
		</div>
	</SideModal>
{/if}

<style>
	.confirmTable tr td,
	.confirmTable tr th {
		padding: 10px 10px;
	}
	.confirmTable tr:not(:last-child) td,
	.confirmTable tr th {
		border-bottom: 1px solid var(--border-color);
	}
	.confirmTable tr td:first-child {
		max-width: 150px;
		width: 150px;
		font-weight: 500;
		font-size: 0.7rem;
	}

	.walletShield {
		cursor: pointer;
		background: linear-gradient(-90deg, rgba(224, 185, 8, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
	.walletShield.walletShieldSafe {
		background: linear-gradient(-90deg, rgba(11, 179, 5, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
</style>
