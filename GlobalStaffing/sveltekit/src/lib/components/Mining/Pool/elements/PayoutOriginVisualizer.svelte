<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import WalletAddress from '$lib/components/elements/WalletAddress.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import { device } from '$lib/services/utilities/general';
	import { calculatePercentage } from '$lib/services/utilities/math';
	import { eNftMinerType } from '$lib/services/misc/types';

	export let data: getPoolPayoutOrigin;

	$: blocks = (data?.earningInfos || []).reduce(
		(acc, info) => {
			let block = acc.find((b) => b.blockHash === info.blockHash);
			if (!block) {
				block = {
					blockHash: info.blockHash,
					blockUrl: info.blockUrl,
					coin: info.coin,
					totalShares: info.totalShares,
					totalAmount: 0,
					totalAmountFiat: 0,
					miners: [] as Array<{ minerType: eNftMinerType; amount: number; amountFiat: number; shares: number }>
				};
				acc.push(block);
			}
			block.totalAmount += info.amount;
			block.totalAmountFiat += info.amountFiat;
			const shouldGroup = info.minerType === eNftMinerType.User || info.minerType === eNftMinerType.Pool;
			const miner = shouldGroup ? block.miners.find((m) => m.minerType === info.minerType) : null;
			if (miner) {
				miner.amount += info.amount;
				miner.amountFiat += info.amountFiat;
				miner.shares += Number(info.minerShares) || 0;
			} else {
				block.miners.push({ minerType: info.minerType, amount: info.amount, amountFiat: info.amountFiat, shares: Number(info.minerShares) || 0 });
			}
			return acc;
		},
		[] as Array<{
			blockHash: string;
			blockUrl: string;
			coin: string;
			totalShares: number;
			totalAmount: number;
			totalAmountFiat: number;
			miners: Array<{ minerType: eNftMinerType; amount: number; amountFiat: number; shares: number }>;
		}>
	);
	$: payouts = data?.minerPayouts || [];
	$: payoutInfo = data?.payoutInfo;
	$: payoutsTotalAmount = payouts?.reduce((sum, p) => sum + (p?.amount || 0), 0) || 0;
	// Percent-of-total should reflect the DEPOSITS list (payout destinations).
	// Fallback to payoutInfo.amount only if deposits total isn't available yet.
	$: totalForPercent = payoutsTotalAmount > 0 ? payoutsTotalAmount : payoutInfo?.amount || 0;

	const formatPercentBadge = (amount: number, total: number) => {
		const pct = calculatePercentage(amount, total, 2);
		const safe = Math.max(0, Number.isFinite(pct) ? pct : 0);
		return `${safe.toFixed(2)}%`;
	};

	const truncateHash = (hash: string, chars: number = 8) => {
		if (!hash || hash.length <= chars * 2) return hash;
		return `${hash.slice(0, chars)}...${hash.slice(-chars)}`;
	};

	const getMinerTypeLabel = (type: eNftMinerType) => {
		switch (type) {
			case eNftMinerType.User:
				return 'Miner';
			case eNftMinerType.Pool:
				return 'Pool Fee';
			default:
				return 'Other';
		}
	};

	const sortMinersByType = (miners: Array<{ minerType: eNftMinerType; amount: number; amountFiat: number; shares: number }>) => {
		const order = { [eNftMinerType.User]: 1, [eNftMinerType.Pool]: 2, [eNftMinerType.Others]: 3 };
		return [...miners].sort((a, b) => (order[a.minerType] || 99) - (order[b.minerType] || 99));
	};

	// DOM refs for position calculation
	let containerRef: HTMLDivElement;
	let blockRefs: HTMLDivElement[] = [];
	let minerRefs: HTMLDivElement[][] = [];
	let payoutRef: HTMLDivElement;
	let depositRefs: HTMLDivElement[] = [];
	let svgRef: SVGSVGElement;

	const ensureMinerRefArray = (idx: number) => {
		if (!minerRefs[idx]) minerRefs[idx] = [];
		return true;
	};

	// Connection paths
	let minerPaths: string[] = [];
	let leftPaths: string[] = [];
	let rightPaths: string[] = [];

	const getBezierPath = (x1: number, y1: number, x2: number, y2: number) => {
		const dist = Math.abs(x2 - x1);
		const controlOffset = Math.min(dist * 0.4, 40);
		return `M ${x1} ${y1} C ${x1 + controlOffset} ${y1}, ${x2 - controlOffset} ${y2}, ${x2} ${y2}`;
	};

	const calculatePaths = async () => {
		await tick();
		if (!containerRef || !payoutRef || $device.mobile) return;

		const containerRect = containerRef.getBoundingClientRect();
		const payoutRect = payoutRef.getBoundingClientRect();
		const payoutCenterY = payoutRect.top + payoutRect.height / 2 - containerRect.top;
		const payoutLeftX = payoutRect.left - containerRect.left;
		const payoutRightX = payoutRect.right - containerRect.left;

		// Miner paths (miner boxes -> block)
		minerPaths = [];
		blockRefs.forEach((blockRef, blockIdx) => {
			if (!blockRef || !minerRefs[blockIdx]) return;
			const blockRect = blockRef.getBoundingClientRect();
			const blockLeftX = blockRect.left - containerRect.left;
			const blockCenterY = blockRect.top + blockRect.height / 2 - containerRect.top;
			minerRefs[blockIdx].forEach((minerRef) => {
				if (!minerRef) return;
				const minerRect = minerRef.getBoundingClientRect();
				const minerRightX = minerRect.right - containerRect.left;
				const minerCenterY = minerRect.top + minerRect.height / 2 - containerRect.top;
				minerPaths.push(getBezierPath(minerRightX, minerCenterY, blockLeftX, blockCenterY));
			});
		});

		// Left paths (blocks -> payout)
		leftPaths = blockRefs
			.filter((ref) => ref)
			.map((ref) => {
				const rect = ref.getBoundingClientRect();
				const rightX = rect.right - containerRect.left;
				const centerY = rect.top + rect.height / 2 - containerRect.top;
				return getBezierPath(rightX, centerY, payoutLeftX, payoutCenterY);
			});

		// Right paths (payout -> deposits)
		rightPaths = depositRefs
			.filter((ref) => ref)
			.map((ref) => {
				const rect = ref.getBoundingClientRect();
				const leftX = rect.left - containerRect.left;
				const centerY = rect.top + rect.height / 2 - containerRect.top;
				return getBezierPath(payoutRightX, payoutCenterY, leftX, centerY);
			});
	};

	onMount(() => {
		setTimeout(calculatePaths, 100);
		const resizeObserver = new ResizeObserver(() => calculatePaths());
		if (containerRef) {
			resizeObserver.observe(containerRef);
			blockRefs.forEach((ref) => ref && resizeObserver.observe(ref));
			minerRefs.flat().forEach((ref) => ref && resizeObserver.observe(ref));
			depositRefs.forEach((ref) => ref && resizeObserver.observe(ref));
			if (payoutRef) resizeObserver.observe(payoutRef);
		}
		return () => resizeObserver.disconnect();
	});

	$: if (data && containerRef) {
		setTimeout(() => {
			const resizeObserver = new ResizeObserver(() => calculatePaths());
			blockRefs.forEach((ref) => ref && resizeObserver.observe(ref));
			minerRefs.flat().forEach((ref) => ref && resizeObserver.observe(ref));
			depositRefs.forEach((ref) => ref && resizeObserver.observe(ref));
			if (payoutRef) resizeObserver.observe(payoutRef);
			calculatePaths();
		}, 100);
	}
</script>

{#if data && payoutInfo}
	<div class="bg-default-dotted b-r {$device.mobile ? 'p-3' : 'p-4'}">
		<!-- Summary Section -->
		<div class="summary-bar bg-blur b-r {$device.mobile ? 'mb-2 py-2' : 'mb-3 py-3'} flex items-center justify-between px-6">
			<div class="flex flex-col items-start gap-1">
				<span class="{$device.mobile ? 'fs65' : 'fs70'} text-muted t-6">TOTAL</span>
				<span class="{$device.mobile ? 'fs90' : 'fs100'} t-6 flex flex-col items-start gap-1">
					<span class="lh-1 flex gap-1">
						{FormatString.Number(payoutInfo.amount)}
						{payoutInfo.coin}
					</span>
					<span class="fs80 text-muted lh-1">≈ {FormatString.Currency(payoutInfo.amountFiat)}</span>
				</span>
			</div>
			<div class="flex items-center gap-6">
				<div class="flex flex-col items-center gap-1">
					<span class="{$device.mobile ? 'fs65' : 'fs70'} text-muted t-6">BLOCKS</span>
					<span class="{$device.mobile ? 'fs90' : 'fs100'} t-6">{blocks.length}</span>
				</div>
				<div class="flex flex-col items-center gap-1">
					<span class="{$device.mobile ? 'fs65' : 'fs70'} text-muted t-6">DEPOSITS</span>
					<span class="{$device.mobile ? 'fs90' : 'fs100'} t-6">{payouts.length}</span>
				</div>
			</div>
		</div>

		<!-- <div class="visualizer-header {$device.mobile ? 'mb-3' : 'mb-4'} flex items-center justify-between">
			<span class="{$device.mobile ? 'fs85' : 'fs90'} t-6">Payout Flow</span>
			<div class="flex items-center gap-2 p-2">
				<Link href={payoutInfo.txUrl} target="_blank" text="TX: {truncateHash(payoutInfo.txId, $device.mobile ? 8 : 12)}" kind="primary" className={$device.mobile ? 'fs80' : 'fs85'} />
			</div>
		</div> -->

		<!-- Desktop Flow View -->
		{#if !$device.mobile}
			<div class="flow-container" bind:this={containerRef}>
				<!-- SVG Connections Layer -->
				<svg bind:this={svgRef} class="connections-svg">
					{#each minerPaths as path}
						<path d={path} class="connection-path" />
					{/each}
					{#each leftPaths as path}
						<path d={path} class="connection-path" />
					{/each}
					{#each rightPaths as path}
						<path d={path} class="connection-path" />
					{/each}
				</svg>

				<!-- Left Column: Block Earnings -->
				{#if blocks.length > 0}
					<div class="flow-column blocks-column">
						<span class="column-label">BLOCK EARNINGS</span>
						<div class="nodes-list items-start! justify-start! gap-4!">
							{#each blocks as block, i}
								{@const _ = ensureMinerRefArray(i)}
								{@const sortedMiners = sortMinersByType(block.miners)}
								<div class="block-group">
									<div class="miner-quadrant">
										{#each sortedMiners as miner, j}
											<div bind:this={minerRefs[i][j]} class="miner-quad-box b-1 b-r b-light bg-frame" data-miner-type={miner.minerType}>
												<div class="lh-1 mb-1 flex w-full items-center justify-between">
													<span class="fs80 text-muted t-6">{getMinerTypeLabel(miner.minerType)}</span>
													<span class="fs75 text-default t-6 bg-frame b-1 b-r b-light p-1">{calculatePercentage(miner.amount, block.totalAmount, 1).toFixed(1)}%</span>
												</div>
												<span class="fs85 t-6">{FormatString.Number(miner.amount)} <span class="fs80 t-5">{block.coin}</span></span>
												<span class="fs80 text-muted">{FormatString.Currency(miner.amountFiat)}</span>
												<span class="fs75 t-5 text-muted">Shares: {FormatString.Number(miner.shares)}</span>
											</div>
										{/each}
									</div>
									<div bind:this={blockRefs[i]} class="node-card b-1 b-r ss bg-frame">
										<div class="flex w-[200px]! flex-col items-start justify-between">
											<div class="bb-1 b-light flex w-full flex-col items-center gap-2 p-2">
												<div class="flex w-full flex-row items-center justify-between">
													<div class="flex flex-row items-center gap-1">
														<SvgIcon icon="cube" size={14} />
														<span class="fs70 text-muted t-6 lh-1">BLOCK</span>
													</div>
													<a href={block.blockUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs80 lh-1">
														{truncateHash(block.blockHash, 5)}
													</a>
												</div>
											</div>
											<div class="w-full p-1">
												<table class="block-table w-full">
													<tr>
														<td class="label">Shares:</td>
														<td class="value">{FormatString.Number(block.totalShares)}</td>
													</tr>
													<tr>
														<td class="label">Amount:</td>
														<td class="value">
															<div class="flex flex-col items-end">
																<span class=" t-6 lh-1">{FormatString.Number(block.totalAmount)} <span class="fs80 t-5">{block.coin}</span></span>
																<span class="fs90 text-muted">≈ {FormatString.Currency(block.totalAmountFiat)}</span>
															</div>
														</td>
													</tr>
												</table>
											</div>
										</div>
									</div>
								</div>
							{/each}
						</div>
					</div>
				{/if}

				<!-- Middle Column: Pool Payout Transaction -->
				<div class="flow-column payout-column w-full max-w-[320px]!">
					<span class="column-label">POOL PAYOUT</span>
					<div class="nodes-list center-list">
						<div bind:this={payoutRef} class="node-card b-1 b-r ss bg-frame">
							<div class="flex w-[220px]! flex-col items-start justify-between">
								<div class="bb-1 b-light flex w-full flex-col items-center gap-2 p-2">
									<div class="flex w-full flex-row items-center justify-between">
										<div class="flex flex-row items-center gap-1">
											<SvgIcon icon="exchange" size={14} />
											<span class="fs70 text-muted t-6 lh-1">TRANSACTION</span>
										</div>
										<a href={payoutInfo.txUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs80 lh-1">
											{truncateHash(payoutInfo.txId, 6)}
										</a>
									</div>
								</div>
								<div class="w-full p-1">
									<table class="block-table w-full">
										<tr>
											<td class="label">Amount:</td>
											<td class="value">
												<div class="flex flex-col items-end">
													<span class=" t-6 lh-1">{FormatString.Number(payoutInfo.amount)} <span class="fs80 t-5">{payoutInfo.coin}</span></span>
												</div>
											</td>
										</tr>
										<tr>
											<td class="label">Date:</td>
											<td class="value">
												<span class="fs90 text-muted">{new Date(payoutInfo.created).toLocaleDateString()}</span>
											</td>
										</tr>
									</table>
								</div>
							</div>
						</div>
					</div>
				</div>

				<!-- Right Column: Deposit Destinations -->
				<div class="flow-column deposits-column max-w-[210px]!">
					<span class="column-label">DEPOSITS</span>
					<div class="nodes-list">
						{#each payouts as payout, i}
							<div bind:this={depositRefs[i]} class="node-card b-1 b-r ss bg-frame" data-miner-type={payout.minerType}>
								<div class="flex w-[200px]! flex-col items-start justify-between">
									<div class="bb-1 b-light flex w-full flex-col items-center gap-2 p-2">
										<div class="flex w-full flex-row items-center justify-between gap-2">
											<span class="fs70 text-muted t-6 lh-1">{getMinerTypeLabel(payout.minerType).toUpperCase()}</span>
											<div class="flex min-w-0 flex-1 items-center justify-end">
												<WalletAddress address={payout.address} coinCode={payout.coin} network="" shorten={true} className="fs90 gap-0!" elementClass="gap-0!" iconSize={10} />
											</div>
										</div>
									</div>
									<div class="w-full p-1">
										<table class="block-table w-full">
											<tr>
												<td class="label">Split:</td>
												<td class="value">
													<span class="t-6">{formatPercentBadge(payout.amount, totalForPercent)}</span>
												</td>
											</tr>
											<tr>
												<td class="label">Amount:</td>
												<td class="value">
													<div class="flex flex-col items-end">
														<span class=" t-6 lh-1">{FormatString.Number(payout.amount)} <span class="fs80 t-5">{payout.coin}</span></span>
														<span class="fs90 text-muted">≈ {FormatString.Currency(payout.amountFiat)}</span>
													</div>
												</td>
											</tr>
										</table>
									</div>
								</div>
							</div>
						{/each}
					</div>
				</div>
			</div>
		{:else}
			<!-- Mobile Vertical View -->
			<div class="mobile-flow">
				<!-- Blocks -->
				{#if blocks.length > 0}
					<div class="bg-blur-lighter b-r flex flex-col p-3">
						<span class="section-label">BLOCK EARNINGS</span>
						{#each blocks as block, i}
							{@const sortedMiners = sortMinersByType(block.miners)}
							<div class="mobile-card b-1 b-r ss bg-white">
								<div class="mobile-row">
									<SvgIcon icon="cube" size={14} />
									<div class="mobile-info">
										<span class="fs70 text-muted t-6">BLOCK</span>
										<a href={block.blockUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs85">{truncateHash(block.blockHash, 4)}</a>
										<span class="fs70 text-muted">Shares: {FormatString.Number(block.totalShares)}</span>
									</div>
									<div class="mobile-amount">
										<span class="t-6 fs95">{FormatString.Number(block.totalAmount)} {block.coin}</span>
										<span class="fs75 text-muted">≈ {FormatString.Currency(block.totalAmountFiat)}</span>
									</div>
								</div>
							</div>
							<div class="my-1 flex w-full flex-col gap-1">
								{#each sortedMiners as miner}
									<div class="b-1 b-r b-light bg-frame flex w-full flex-col gap-1 px-2 py-1" data-miner-type={miner.minerType}>
										<div class="flex w-full items-center justify-between">
											<span class="fs70 text-muted t-6">{getMinerTypeLabel(miner.minerType)}</span>
											<span class="fs70 text-default t-6 bg-frame b-1 b-r b-light p-1">{calculatePercentage(miner.amount, block.totalAmount, 1).toFixed(1)}%</span>
										</div>
										<div class="flex w-full items-center justify-between">
											<span class="fs75 t-6">{FormatString.Number(miner.amount)} <span class="text-muted">({FormatString.Currency(miner.amountFiat)})</span></span>
										</div>
										<span class="fs70 t-5 text-muted">Shares: {FormatString.Number(miner.shares)}</span>
									</div>
								{/each}
							</div>
							{#if i < blocks.length - 1}
								<div class="mobile-connector-line short"></div>
							{/if}
						{/each}
					</div>

					<div class="mobile-connector-line"></div>
					<div class="mobile-arrow">▼</div>
					<div class="mobile-connector-line"></div>
				{/if}

				<!-- Payout -->
				<div class="bg-blur-lighter b-r flex flex-col p-3">
					<span class="section-label">POOL PAYOUT</span>
					<div class="mobile-card b-1 b-r ss bg-white">
						<div class="mobile-row">
							<SvgIcon icon="exchange" size={14} />
							<div class="mobile-info">
								<span class="fs70 text-muted t-6">TRANSACTION</span>
								<a href={payoutInfo.txUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs85">{truncateHash(payoutInfo.txId, 8)}</a>
							</div>
							<div class="mobile-amount">
								<span class="t-6 fs100">{FormatString.Number(payoutInfo.amount)} {payoutInfo.coin}</span>
								<span class="fs80 text-muted">{new Date(payoutInfo.created).toLocaleDateString()}</span>
							</div>
						</div>
					</div>
				</div>

				<div class="mobile-connector-line"></div>
				<div class="mobile-arrow">▼</div>
				<div class="mobile-connector-line"></div>

				<!-- Deposits -->
				<div class="bg-blur-lighter b-r flex flex-col p-3">
					<span class="section-label">DEPOSITS</span>
					{#each payouts as payout, i}
						<div class="mobile-card b-1 b-r ss bg-white" data-miner-type={payout.minerType}>
							<div class="mobile-row">
								<div class="b-r b-1 b-light p-2">
									<span class="fs85 t-6">{formatPercentBadge(payout.amount, totalForPercent)}</span>
								</div>
								<div class="mobile-info">
									<span class="fs70 text-muted t-6">{getMinerTypeLabel(payout.minerType).toUpperCase()}</span>
									<WalletAddress address={payout.address} coinCode={payout.coin} network="" shorten={true} className="fs85" iconSize={10} />
								</div>
								<div class="mobile-amount">
									<span class="t-6 fs95">{FormatString.Number(payout.amount)} {payout.coin}</span>
									<span class="fs75 text-muted">≈ {FormatString.Currency(payout.amountFiat)}</span>
								</div>
							</div>
						</div>
						{#if i < payouts.length - 1}
							<div class="mobile-connector-line short"></div>
						{/if}
					{/each}
				</div>
			</div>
		{/if}
	</div>
{:else}
	<div class="bg-default-dotted b-r {$device.mobile ? 'p-3' : 'p-4'}">
		<div class="flex flex-col gap-3">
			<ContentLoader height={16} width="50%" />
			<ContentLoader height={$device.mobile ? 120 : 200} />
			<ContentLoader height={30} width="70%" />
		</div>
	</div>
{/if}

<style>
	/* Desktop Flow Layout */
	.flow-container {
		display: flex;
		align-items: stretch;
		gap: 0;
		position: relative;
		min-height: 300px;
	}

	.connections-svg {
		position: absolute;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;
		pointer-events: none;
		z-index: 0;
		overflow: visible;
	}

	.connection-path {
		fill: none;
		stroke: var(--border-color);
		stroke-width: 2;
	}

	.flow-column {
		display: flex;
		flex-direction: column;
		flex: 1;
		min-width: 100px;
		z-index: 1;
	}

	.payout-column {
		flex: 0 0 auto;
		padding: 0 40px;
	}

	.column-label {
		font-size: 12px;
		letter-spacing: 0.5px;
		color: var(--text-default, #6b7280);
		margin-bottom: 12px;
		text-align: center;
		font-weight: 600;
	}

	.nodes-list {
		display: flex;
		flex-direction: column;
		align-items: center;
		gap: 12px;
		flex: 1;
	}

	.center-list {
		justify-content: center;
	}

	/* Node Cards */
	.node-card {
		display: flex;
		flex-direction: column;
		align-items: flex-start;
		padding: 0px;
		position: relative;
		overflow: hidden;
	}

	.node-card[data-miner-type] > * {
		position: relative;
		z-index: 2;
	}

	.node-card[data-miner-type]::after {
		content: '';
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 1;
		border-radius: inherit;
	}

	.node-card[data-miner-type='1']::after {
		background: linear-gradient(135deg, rgba(34, 197, 94, 0.12) 0%, transparent 100%);
	}

	.node-card[data-miner-type='2']::after {
		background: linear-gradient(135deg, rgba(251, 146, 60, 0.12) 0%, transparent 100%);
	}

	.node-card[data-miner-type='3']::after,
	.node-card:not([data-miner-type='1']):not([data-miner-type='2'])::after {
		background: linear-gradient(135deg, rgba(59, 130, 246, 0.12) 0%, transparent 100%);
	}

	/* Mobile Layout */
	.mobile-flow {
		display: flex;
		flex-direction: column;
		align-items: stretch;
		gap: 0;
	}

	.section-label {
		font-size: 10px;
		letter-spacing: 0.5px;
		color: var(--text-muted, #6b7280);
		font-weight: 600;
		margin: 8px 0 6px 0;
	}

	.mobile-card {
		padding: 10px 12px;
		position: relative;
		overflow: hidden;
	}

	.mobile-card[data-miner-type] > * {
		position: relative;
		z-index: 2;
	}

	.mobile-card[data-miner-type]::after {
		content: '';
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 1;
		border-radius: inherit;
	}

	.mobile-card[data-miner-type='1']::after {
		background: linear-gradient(135deg, rgba(34, 197, 94, 0.12) 0%, transparent 100%);
	}

	.mobile-card[data-miner-type='2']::after {
		background: linear-gradient(135deg, rgba(251, 146, 60, 0.12) 0%, transparent 100%);
	}

	.mobile-card[data-miner-type='3']::after,
	.mobile-card:not([data-miner-type='1']):not([data-miner-type='2'])::after {
		background: linear-gradient(135deg, rgba(59, 130, 246, 0.12) 0%, transparent 100%);
	}

	.mobile-row {
		display: flex;
		align-items: center;
		gap: 10px;
	}

	.mobile-info {
		display: flex;
		flex-direction: column;
		gap: 1px;
		flex: 1;
		min-width: 0;
	}

	.mobile-amount {
		display: flex;
		flex-direction: column;
		align-items: flex-end;
		gap: 1px;
		text-align: right;
		flex-shrink: 0;
	}

	.mobile-connector-line {
		width: 2px;
		height: 16px;
		background: rgba(0, 0, 0, 0.15);
		margin: 0 auto;
	}

	.mobile-connector-line.short {
		height: 8px;
	}

	.mobile-arrow {
		font-size: 14px;
		color: rgba(0, 0, 0, 0.3);
		line-height: 1;
		text-align: center;
	}

	.summary-bar {
		border-color: rgba(0, 0, 0, 0.08);
	}

	.block-group {
		display: flex;
		flex-direction: row;
		align-items: center;
		gap: 24px;
	}

	.miner-quadrant {
		display: grid;
		grid-template-columns: repeat(2, 1fr);
		gap: 4px;
		flex-shrink: 0;
	}

	.miner-quad-box {
		min-width: 120px;
		max-width: 120px;
		padding: 6px 8px;
		text-align: start;
		display: flex;
		flex-direction: column;
		position: relative;
		overflow: hidden;
	}

	.miner-quad-box > * {
		position: relative;
		z-index: 2;
	}

	.miner-quad-box::after {
		content: '';
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 1;
		border-radius: inherit;
	}

	.miner-quad-box[data-miner-type='1']::after,
	.mobile-flow [data-miner-type='1']::after {
		background: linear-gradient(135deg, rgba(34, 197, 94, 0.12) 0%, transparent 100%);
	}

	.miner-quad-box[data-miner-type='2']::after,
	.mobile-flow [data-miner-type='2']::after {
		background: linear-gradient(135deg, rgba(251, 146, 60, 0.12) 0%, transparent 100%);
	}

	.miner-quad-box[data-miner-type='3']::after,
	.miner-quad-box:not([data-miner-type='1']):not([data-miner-type='2'])::after,
	.mobile-flow [data-miner-type='3']::after,
	.mobile-flow [data-miner-type]:not([data-miner-type='1']):not([data-miner-type='2'])::after {
		background: linear-gradient(135deg, rgba(59, 130, 246, 0.12) 0%, transparent 100%);
	}

	.mobile-flow [data-miner-type] {
		position: relative;
		overflow: hidden;
	}

	.mobile-flow [data-miner-type] > * {
		position: relative;
		z-index: 2;
	}

	.mobile-flow [data-miner-type]::after {
		content: '';
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 1;
		border-radius: inherit;
	}

	.block-table {
		margin-top: 5px;
		border-collapse: collapse;
	}

	.block-table td {
		padding: 2px 6px;
		vertical-align: top;
	}

	.block-table td.label {
		font-size: 0.76rem;
		color: var(--text-muted, #6b7280);
		white-space: nowrap;
		padding-right: 8px;
		font-weight: 500;
		line-height: 1.3;
	}

	.block-table td.value {
		text-align: right;
		font-size: 0.8rem;
		font-weight: 600;
	}
</style>
