<script lang="ts">
	import { SvgIcon, Context, Button, Device, Checkbox, Search, Link } from '$lib/services/elements';
	import { scale, type TransitionConfig } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import Currency from '$lib/components/elements/Currency.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { accounts, accountsWithBalance } from '$lib/services/utilities/stores';
	import { calculatePercentDifference } from '$lib/services/utilities/math';
	import type { AccountsMethods } from './services';
	import { AccountsInterface, Accounts } from './services';
	import BBBadge from './components/BBBadge.svelte';
	import ColdBadge from './components/ColdBadge.svelte';
	import DeFiBadge from './components/DeFiBadge.svelte';
	import { MPCRUseRequestSignature } from '$lib/components/MPC/services';
	import GasBadge from './components/GasBadge.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	export let account: iAccountView3;

	let cAnim = 0;
	const core = new Accounts();
	let accountSmallList = false;
	$: if (!$AccountsInterface.ui.dashSettings) {
		accountSmallList = false;
	}

	const animateWallet = (node: Element): TransitionConfig => {
		cAnim += 1;
		if ($accounts.length < 20) {
			return scale(node, { duration: 150 + (cAnim > 5 ? 250 : cAnim * 50), start: 0.95 });
		}
		return scale(node, { start: 0.95 });
	};

	const handleClick = (e: UI.mouseEventH, account: iAccountView3) => {
		if (!$AccountsInterface.ui.dashSettings) {
			accountClick(e, account);
		}
	};

	const accountClick = (node: UI.mouseEventH, account: iAccountView3) => {
		if (!approvalDate && walletSigned) return;
		let target = node.target;
		if (target && ((target as Element).classList.contains('bbContext') || (target as Element).closest('.bbContext'))) {
			return;
		} else if (account.typeAccount == 'apiconnector') {
			return;
		}
		if (account.multiCoin) {
			// if (account.showSubAccounts) {
			// 	account.showSubAccounts = false;
			// } else {
			// 	account.showSubAccounts = true;
			// }
			// $accounts = $accounts;
		} else if (!walletSigned) {
			// MPCRUseRequestSignature(account);
		} else {
			core.details(account);
		}
	};

	const handleBalanceChangeDisplay = (a: iAccountView3) => {
		if (a.avgFiatAmount1month === undefined) return '+0';
		const r = calculatePercentDifference(a.avgFiatAmount1month, a.balanceFiat);
		if (r > 999) {
			return '>999';
		}
		return r >= 0 ? '+' + r : r;
	};

	$: approvalDate = account.approveDate && !String(account.approveDate).startsWith('000');
	$: walletSigned = !account.coldStorageID || (account.coldStorageID && account.coldStorageApproveBy);
</script>

<div class="account_wrp">
	{#if approvalDate && walletSigned}
		<div
			in:animateWallet
			data-id={account.id}
			class="account_w d-flex bb-1 b-light flex-column bg-frame type-{account.typeAccount} account-item p-r"
			class:type-nft={account.nftStore}
			class:type-credit={account.isCreditAccount}
			class:z2={account.coins && account.coins.length > 1 && !$AccountsInterface.ui.dashSettings}
			class:isBB={account.isBB}
			class:minimal={$AccountsInterface.ui.dashSettings && accountSmallList}
			class:c-h={$AccountsInterface.ui.dashSettings}
			class:c-p={account.subAccounts && account.subAccounts.length > 0 && !$AccountsInterface.ui.dashSettings}
		>
			<div
				class="account_i d-flex flex-row ai-c w100 gap-2 w100 jc-between {$AccountsInterface.ui.dashSettings ? 'c-h' : 'c-p'}"
				on:click={(e) => {
					handleClick(e, account);
					!account.showSubAccounts ? (account.showSubAccounts = true) : (account.showSubAccounts = false);
				}}
				on:keypress={(e) => {
					handleClick(e, account);
					!account.showSubAccounts ? (account.showSubAccounts = true) : (account.showSubAccounts = false);
				}}
				role="button"
				tabindex="0"
			>
				<span class="p-a top-0">
					{account._ui_index}
				</span>
				<!-- ACCOUNT LEFT SECTION | ASSET ICON AND NAMES -->
				<div class="d-flex acc_tl flex-row ai-c gap-2 {$AccountsInterface.ui.dashSettings ? (accountSmallList ? 'py-2' : 'py-3') : 'py-4'}">
					<div class="acc_i">
						<div class="acc_i_c br-100 d-flex ai-c jc-c ms-1 ms-lg-0" style={$device.desktop ? 'width:30px; height:30px;' : 'width:26px; height:26px;'}>
							{#if account.nftStore || account.typeAccount == 'apiconnector' || account.typeAccount == 'bankconnector' || account.typeAccount == 'debitcard' || account.isCreditAccount}
								<div class="d-flex ai-c jc-c">
									<SvgIcon
										icon={account.typeAccount == 'apiconnector'
											? 'plug'
											: account.typeAccount == 'bankconnector'
												? 'bank'
												: account.typeAccount == 'debitcard'
													? 'card'
													: account.isCreditAccount
														? 'credit'
														: 'nftstore'}
										fill="white"
										size={$device.desktop ? (account.typeAccount == 'debitcard' ? 16 : 18) : account.typeAccount == 'debitcard' ? 16 : 18}
									/>
								</div>
							{:else if account.coins && account.coins.length > 0}
								<SvgIcon icon={`/crypto/${account.coins[0].coinCode.toLowerCase()}`} fill="white" size={$device.desktop ? 30 : 30} />
							{/if}
						</div>
					</div>
					<div class="acc_n d-flex flex-{accountSmallList ? 'row w100' : 'column'}">
						{#if !accountSmallList}
							<span class="{!$AccountsInterface.ui.dashSettings ? 'fs80 mfs70' : 'fs70'} text-muted acc_typename lh-1 d-flex flex-row ai-c gap-1">
								{#if !account.nftStore && account.typeAccount != 'apiconnector' && account.typeAccount != 'rewardswallet' && account.typeAccount != 'bankconnector' && account.typeAccount != 'debitcard' && !account.isCreditAccount && account.coins && account.coins.length > 0 && account.coins[0].coinCodeDisplay}
									{account.coins[0].coinCodeDisplay}
								{/if}
								{account.typeName}
								{!account.isTransferAllowed && account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && !account.multiCoin && !account.nftStore ? ' | Monitored Wallet' : ''}
								{#if account.isBB}
									<BBBadge />
								{/if}
								{#if account.coldStorageID}
									<ColdBadge />
								{/if}

								{#if account.transferRules?.length && !account.subAccounts?.length}
									<span
										class="br-100 fs80 text-default t-5 lh-1 p-r"
										data-tip="Auto Transfer {account.transferRules.filter((i) => i.isPause === true || String(i.approveDate).startsWith('000')).length === account.transferRules.length
											? 'Paused'
											: ''}"
									>
										<SvgIcon
											icon="forward"
											className={account.transferRules.filter((i) => i.isPause === true || String(i.approveDate).startsWith('000')).length === account.transferRules.length
												? 'text-muted'
												: 'text-success'}
											size={12}
										/>
									</span>
								{/if}
								{#if account.autoReplenish}
									<DeFiBadge />
								{/if}

								{#if account.gasReplenishPossible}
									<GasBadge appID={account.appID} className="ms-1" />
								{/if}
							</span>
						{/if}
						<span class="t-5 {!$AccountsInterface.ui.dashSettings ? 'fs100' : 'fs90'} mfs85 lh-sm acc_name ai-c">
							{account.displayNameDashboard}
							{#if $device.desktop}
								<SvgIcon icon="arrow-right" className="accNameArrow" size={11} />
							{/if}
						</span>
						<span class="dn-i">{account.address}</span>
					</div>
				</div>

				<!-- ACCOUNT RIGHT SECTION | BALANCE AND OPTIONS -->
				<div class="d-flex acc_tr flex-row {!$AccountsInterface.ui.dashSettings ? 'gap-2' : 'gap-2'} align-self-stretch ai-c">
					<div class="acc_balance d-flex jc-c flex-column ai-e flex-wrap ms-auto nowrap text-end p-r">
						{#if !account.isPassThrough}
							{#if $accountsWithBalance[account.id]}
								<span class="d-inline-flex ai-c jc-c p-a lh-1" data-tip="Last 30 days average balance change" style="top:-8px;">
									<span class="fs70 t-4 text-muted">{handleBalanceChangeDisplay(account)}%</span>
									{#if calculatePercentDifference(account.avgFiatAmount1month, account.balanceFiat) !== 0}
										<SvgIcon icon="arrow-full-left" size={9} className={calculatePercentDifference(account.avgFiatAmount1month, account.balanceFiat) > 0 ? 'r135 svg-success' : 'r225 svg-danger'} />
									{/if}
								</span>
							{:else}
								<ContentLoader width={20} height={12} className="mb-1" />
							{/if}
						{/if}
						<span class="d-flex fs125 mfs90 t-6 p0 m0 lh-sm fs100">
							{#if $accountsWithBalance[account.id]}
								{#if account.balanceLastError}
									<SvgIcon icon="warning-black" className="text-warning" size={14} data-tip="Balance Error. Click for more information and help." />
								{/if}
								{FormatString.Currency($accountsWithBalance[account.id].balanceFiat)}
							{:else}
								<ContentLoader width={60} height={14} />
								<!-- {FormatString.Currency(account.balanceFiat)} -->
							{/if}
						</span>
						{#if account.coins && account.coins.length > 0 && account.coins[0].coinCode != 'USDC' && account.coins[0].coinCode != 'USDT' && !account.isCreditAccount && !account.multiCoin}
							<span class="lh-1 fs85 mfs85">
								{#if $accountsWithBalance[account.id]}
									<Currency amount={$accountsWithBalance[account.id].coins[0].balanceCoin} coinCode={account.coins[0].coinCodeDisplay} />
								{:else}
									<ContentLoader width={90} height={10} />
									<!-- <Currency amount={account.coins[0].balanceCoin} coinCode={account.coins[0].coinCodeDisplay} /> -->
								{/if}
							</span>
						{/if}
						{#if (account.typeAccount == 'bankconnector' || account.typeAccount == 'debitcard' || account.typeAccount == 'apiconnector') && account.balanceLastCheckDt && !account.balanceLastCheckDt.startsWith('00')}
							<span class="lh-1 fs70">Updated on {FormatString.Date(account.balanceLastCheckDt)}</span>
						{/if}
					</div>

					<!-- ACCOUNT OPTIONS AND SETTINGS-->
					<div class="ms-auto nowrap d-flex align-self-stretch ai-c">
						<div class="ms-auto nowrap d-flex ai-c gap-2" class:dn-i={!$AccountsInterface.ui.dashSettings} class:ps-2={accountSmallList}>
							<Link
								onClick={() => core.favoriteAccount(account)}
								icon={account.favorite ? 'pin-unset' : 'pin-set'}
								iconSize={account.favorite ? 'xxs' : 'xs'}
								iconAlign={'center'}
								kind="muted"
								className="text-muted d-flex ai-c{account.typeAccount == 'primarywallet' || account.typeAccount == 'rewardswallet' ? ' invisible' : ''}"
								data-tip="{account.favorite ? 'Unpin From' : 'Pin to'} Dashboard"
							/>
							<SvgIcon icon="braille" className="text-muted c-h" size="xxxxs" data-tip="Sort" />
						</div>

						{#if !$AccountsInterface.ui.dashSettings && !account.nftStore}
							<Context className="ms-auto transparent" size="xs" iconSize={14} items={core.generateAccountContextItems(account)} />
						{/if}
						{#if account.nftStore && !$AccountsInterface.ui.dashSettings}
							<Button kind="transparent" data-tip="Mining Machines Details" className="btn-circle" icon="asic" iconSize={22} onClick={() => core.details(account)} />
						{/if}
					</div>
				</div>
			</div>

			<!-- {#if account.typeAccount == 'rewardswallet'}
				<Device type="desktop">
					<hr class="m0 p0" />
				</Device>
				<div class="d-flex {$AccountsInterface.ui.largeList ? (!$device.desktop ? 'px-3 pb-3' : 'px20 py-2') : !$device.desktop ? 'px-3 pb-3' : 'p20'} flex-wrap acc_psec">
					{#if account.typeAccount == 'rewardswallet'}
						<div class="d-flex flex-{!$device.desktop ? 'column' : 'row'} jc-around w100 ai-s">
							<div class="d-flex flex-row jc-s {!$device.desktop ? 'w100' : 'flex-2'}">
								<div class="d-flex flex-row {!$device.desktop ? 'gap-x-1 w100 jc-between mt-2' : 'gap-x-5 jc-s'}">
									<div class="d-flex flex-column jc-s">
										<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{account.investAPR}%</span>
										<span class="text-muted fs70 w100">Reward</span>
									</div>
									<div class="d-flex flex-column jc-s">
										<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(account.coins[0].investedEarnedFiat)}</span>
										<span class="text-muted fs70 w100">Life-time Earnings</span>
									</div>
									<div class="d-flex flex-column jc-s">
										<span class="{$AccountsInterface.ui.largeList ? 'fs110' : 'fs120'} mfs100">{FormatString.Currency(account.coins[0].investedUnpaidFiat)}</span>
										<span class="text-muted fs70 w100">
											Unpaid Earnings
											{#if account.coins[0].investedUnpaidFiat > 0}
												<span class="db cb">Next Payout: {FormatString.Date(account.investedPaydate)}</span>
											{/if}
										</span>
									</div>
								</div>
							</div>
						</div>
					{/if}
				</div>
			{/if} -->
			<!-- SUB ACCOUNTS MULTI WALLETS -->
			{#if account.subAccounts && account.subAccounts.length > 0 && !$AccountsInterface.ui.dashSettings}
				<div class="mw_wrp d-flex flex-column gap-2 algn-self-center jc-between AlignCenter text-start ai-c p-r b-r mb-2 mt--1" class:active={account.showSubAccounts}>
					{#if account.showSubAccounts}
						<div class="d-flex w100 flex-column gap-1">
							{#each account.subAccounts as sub, i}
								{#if sub.coins && sub.coins.length}
									<!-- transition:fly={{ duration: 160 + (i > 5 ? 250 : i * 50), y: -25 }} -->
									<div class="mw_i dt bg-white ss b-r ps-2 ps-1 w100 c-p py-1 pe-1" on:click={(e) => handleClick(e, sub)} on:keypress={(e) => handleClick(e, sub)} role="button" tabindex="0">
										<div class="row ai-c nowrap">
											<div class="col-5">
												<div class="d-flex flex-row ai-c gap-2">
													<span on:click={() => core.details(sub)} on:keypress={() => core.details(sub)} role="button" tabindex="0">
														<SvgIcon coinCode={sub.coins[0].coinCode} showCoinCode={false} size={26} />
													</span>
													<div class="d-flex flex-row ai-c gap-1">
														<span class="fs110 mfs90 lh-1 t-6">
															{sub.displayNameDashboard}
														</span>
														{#if $device.desktop}
															<SvgIcon icon="arrow-right" className="accNameArrow" size={11} />
														{/if}
													</div>
												</div>
											</div>

											<div class="col-{sub.multiCoin ? 7 : 7} ">
												<div class="d-flex flex-row ai-c jc-e ai-c gap-2 gap-lg-2">
													<div class="d-flex flex-column ai-e jc-c">
														<span class="fs100 mfs80 t-6 lh-1 d-flex flex-column jc-c ai-e" style="margin-bottom: 2px;">
															{#if !sub.isPassThrough}
																<span class="d-inline-flex ai-c jc-c" data-tip="Last 30 days average balance change">
																	<span class="fs70 t-4 text-muted">{handleBalanceChangeDisplay(sub)}%</span>
																	{#if calculatePercentDifference(sub.avgFiatAmount1month, sub.balanceFiat) !== 0}
																		<SvgIcon
																			icon="arrow-full-left"
																			size={9}
																			className={calculatePercentDifference(sub.avgFiatAmount1month, sub.balanceFiat) > 0 ? 'r135 svg-success' : 'r225 svg-danger'}
																		/>
																	{/if}
																</span>
															{/if}
															<span class="d-flex ai-c gap-1 fs90">
																{#if sub.balanceLastError}
																	<SvgIcon icon="warning-black" className="text-warning" size={12} data-tip="Balance Error. Click for more information and help." />
																{/if}
																{#if sub.transferRules?.length}
																	<span class="fs70 t-6" data-tip="Auto Transfer Enabled">
																		<SvgIcon icon="forward" className="text-success" size={13} />
																	</span>
																{/if}

																{#if !sub.multiCoin && $AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode]}
																	<span
																		class="bg-default p-1 bg-default-text br-100 lh-1 fs70 px-2"
																		data-tip="Pending Balance {FormatString.Currency($AccountsInterface.objects.machinesPendingBalances[sub.coins[0].coinCode].pendingBalanceFiat)}"
																	>
																		Pending
																	</span>
																{/if}
																{FormatString.Currency(sub.coins[0].balanceFiat)}
															</span>
														</span>
														<span class="fs75 mfs70 lh-1 mfs80"><Currency amount={sub.coins[0].balanceCoin} coinCode={sub.coins[0].coinCodeDisplay} /></span>
													</div>
													<Context className="text-start" size="xs" iconSize={14} kind="white" items={core.generateSubAccountContextItems(sub)} />
												</div>
											</div>
										</div>
									</div>
								{/if}
							{/each}
						</div>
					{/if}

					<span
						class="mw_exp w100 db text-center fs75 t-6 text-muted-light ns c-p d-flex jc-c ac-c gap-2"
						on:click={() => (!account.showSubAccounts ? (account.showSubAccounts = true) : (account.showSubAccounts = false))}
						on:keypress={() => (!account.showSubAccounts ? (account.showSubAccounts = true) : (account.showSubAccounts = false))}
						role="button"
						tabindex="0"
					>
						<span>{!account.showSubAccounts ? 'Expand Wallets' : 'Collapse Wallets'}</span>
					</span>
				</div>
			{/if}
		</div>
	{:else}
		<div
			in:animateWallet
			data-id={account.id}
			class=" account_w d-flex flex-column bg-lightgrey bb-1 b-light type-{account.typeAccount} account-item p-r mb-1 mb-lg-0"
			on:click={(e) => accountClick(e, account)}
			on:keypress={(e) => accountClick(e, account)}
			role="button"
			tabindex="0"
		>
			<div class="account_i d-flex flex-row ai-c w100 gap-2 w100 jc-between">
				<div class="d-flex acc_tl flex-row ai-c gap-2 py-3">
					<div class="acc_i">
						<div class="acc_i_c disabled br-100 d-flex ai-c jc-c ms-1 ms-lg-0" style={$device.desktop ? 'width:30px; height:30px;' : 'width:30px; height:30px;'}>
							{#if account.nftStore || account.typeAccount == 'apiconnector' || account.typeAccount == 'bankconnector' || account.typeAccount == 'debitcard' || account.isCreditAccount}
								<div class="d-flex ai-c jc-c">
									<SvgIcon
										icon={account.typeAccount == 'apiconnector'
											? 'plug'
											: account.typeAccount == 'bankconnector'
												? 'bank'
												: account.typeAccount == 'debitcard'
													? 'card'
													: account.isCreditAccount
														? 'credit'
														: 'nftstore'}
										fill="white"
										size={$device.desktop ? (account.typeAccount == 'debitcard' ? 16 : 18) : account.typeAccount == 'debitcard' ? 16 : 18}
									/>
								</div>
							{:else if account.coins && account.coins.length > 0}
								<SvgIcon icon={`/crypto/${account.coins[0].coinCode.toLowerCase()}`} fill="white" size={$device.desktop ? 30 : 30} />
							{/if}
						</div>
					</div>
					<div class="acc_n d-flex flex-{accountSmallList ? 'row w100' : 'column'}">
						{#if !accountSmallList}
							<span class="{!$AccountsInterface.ui.dashSettings ? 'fs80 mfs70' : 'fs70'} text-muted acc_typename lh-1">
								{#if !account.nftStore && account.typeAccount != 'apiconnector' && account.typeAccount != 'rewardswallet' && account.typeAccount != 'bankconnector' && account.typeAccount != 'debitcard' && !account.isCreditAccount && account.coins && account.coins.length > 0 && account.coins[0].coinCodeDisplay}
									{account.coins[0].coinCodeDisplay}
								{/if}
								{account.typeName}
								{!account.isTransferAllowed && account.typeAccount != 'debitcard' && account.typeAccount != 'bankconnector' && !account.multiCoin && !account.nftStore ? ' | Monitored Wallet' : ''}
								{#if account.isBB}
									<BBBadge style="top-1px" />
								{/if}
								{#if account.coldStorageID}
									<ColdBadge />
								{/if}

								{#if account.transferRules?.length && !account.subAccounts?.length}
									<span class="br-100 fs80 text-default t-5 lh-1 p-r" style="top:-2px" data-tip="Auto Transfer">
										<SvgIcon icon="forward" className="text-success me-1" size={12} />
									</span>
								{/if}
								{#if account.autoReplenish}
									<DeFiBadge />
								{/if}
							</span>
						{/if}
						<span class="t-5 {!$AccountsInterface.ui.dashSettings ? 'fs100' : 'fs90'} mfs85 lh-sm acc_name ai-c">
							{account.displayNameDashboard}
							{#if $device.desktop}
								<SvgIcon icon="arrow-right" className="accNameArrow" size={11} />
							{/if}
						</span>
						<span class="dn-i">{account.address}</span>
					</div>
				</div>
				<div class="d-flex ai-c gap-2">
					<span
						class="fs80 mfs80 gap-1 lh-1 t-6 text-muted p-1 px-2 br-100 bg-white ns d-flex ai-c nowrap"
						data-tip={walletSigned ? 'Admin notified. Once approved, you will be able to use this wallet' : 'MPC wallet must be signed by the owner before it can be used'}
					>
						{#if $device.desktop}
							<SvgIcon icon={walletSigned ? 'outline/user-check' : 'outline/key'} size={12} />
						{/if}
						{#if walletSigned}
							Pending {$device.desktop ? 'Admin' : ''} Approval
						{:else}
							Signature Required
						{/if}
						{#if !$AccountsInterface.ui.dashSettings && !account.nftStore}
							<Context className="ms-auto transparent" size="xs" iconSize={14} items={core.generateAccountContextItems(account)} />
						{/if}
					</span>
				</div>
			</div>
		</div>
	{/if}
</div>

<style>
	.dashSettings .acc_i_c {
		zoom: 0.7;
	}

	.account_i {
		padding-left: 10px;
		padding-right: 5px;
		transition: padding 0.3s ease;
	}
	.dashSettings .account_w > hr,
	.dashSettings .acc_psec {
		display: none !important;
	}
	.dashSettings .account_i {
		border-bottom: 1px solid var(--border-color);
		border-bottom-left-radius: 0 !important;
		border-bottom-right-radius: 0 !important;
	}

	.account_wrp:last-of-type .account_w {
		border-bottom: none;
	}

	.minimal .account_i {
		padding: 5px 8px !important;
	}
	.minimal .account_i .acc_i {
		zoom: 0.6;
	}
	.minimal .acc_balance {
		zoom: 0.9;
	}

	.d_fltr_tbb {
		min-height: 22px;
		padding: 2px 5px;
	}

	/* multi wallets */
	.mw_wrp {
		width: 97%;
		background: var(--bg-default);

		padding: 1px 15px 1px;
		transition: all 0.3s ease;
	}
	:global(html[data-theme='dark']) .mw_wrp {
		background: var(--bg-default-hover);
	}
	.mw_wrp.active {
		padding: 10px 10px 5px;
	}

	.mw_wrp .mw_exp {
		position: relative;
		padding-top: 5px;
		padding-bottom: 5px;
	}
	.mw_wrp.active .mw_exp {
		position: relative;
	}
	.mw_wrp.active .mw_exp:after {
		content: '';
		display: block;
		width: 80px;
		height: 3px;
		border-radius: 10px;
		background: #d2d6e3;
		position: absolute;
		bottom: -2px;
		left: calc(50% - 40px);
	}

	:global(.nftStatsBtn svg) {
		height: 18px !important;
	}

	/* DESKTOP AND TABLET */
	@media (min-width: 768px) {
		.mw_wrp:not(.active) {
			transition: all 0.2s ease;
		}

		.mw_exp:hover {
			color: var(--bba-primary);
		}
	}
	/* DESKTOP */
	@media (min-width: 992px) {
		.acc_name {
			margin-top: 2px;
		}
		.account_i:hover {
			background: var(--bg-whitesmoke) !important;
		}
		:global(.accNameArrow) {
			opacity: 0 !important;
			transform: translateX(-10px);
			transition: all 0.2s ease;
		}
		:global(.account_i:hover .accNameArrow, .mw_i:hover .accNameArrow) {
			opacity: 1 !important;
			transform: translateX(0px);
		}
	}

	/* ==========================================================================
	MOBILE  AND TABLET ONLY
	========================================================================== */
	@media only screen and (max-width: 992px) {
		.account_wrp {
			z-index: 1;
		}

		.account_wrp:last-of-type .account_w {
			border-bottom: none;
		}
		.mw_wrp {
			width: 100%;
			border-top: 1px solid var(--border-color-light);
			background: var(--bg-whitesmoke);
		}
		.mw_wrp.active {
			padding: 20px 10px 10px;
		}
	}
</style>
