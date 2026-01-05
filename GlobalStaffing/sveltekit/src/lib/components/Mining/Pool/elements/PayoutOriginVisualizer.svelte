<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import WalletAddress from '$lib/components/elements/WalletAddress.svelte';
	import Link from '$lib/components/elements/Link.svelte';
	import { device } from '$lib/services/utilities/general';
	import { calculatePercentage } from '$lib/services/utilities/math';

	export let data: getPoolPayoutOrigin;

	// Group earnings by block hash for display
	$: earningsByBlock = data?.earningInfos?.reduce(
		(acc, info) => {
			if (!acc[info.blockHash]) {
				acc[info.blockHash] = {
					blockHash: info.blockHash,
					blockUrl: info.blockUrl,
					coin: info.coin,
					totalAmount: 0,
					totalAmountFiat: 0,
					totalShares: info.totalShares,
					items: []
				};
			}
			acc[info.blockHash].totalAmount += info.amount;
			acc[info.blockHash].totalAmountFiat += info.amountFiat;
			acc[info.blockHash].items.push(info);
			return acc;
		},
		{} as Record<string, { blockHash: string; blockUrl: string; coin: string; totalAmount: number; totalAmountFiat: number; totalShares: number; items: typeof data.earningInfos }>
	);

	$: blocks = Object.values(earningsByBlock || {});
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

	const getMinerTypeLabel = (type: number) => {
		switch (type) {
			case 1:
				return 'Miner';
			case 2:
				return 'Pool Fee';
			default:
				return 'Other';
		}
	};

	// DOM refs for position calculation
	let containerRef: HTMLDivElement;
	let blockRefs: HTMLDivElement[] = [];
	let payoutRef: HTMLDivElement;
	let depositRefs: HTMLDivElement[] = [];
	let svgRef: SVGSVGElement;

	// Connection paths
	let leftPaths: string[] = [];
	let rightPaths: string[] = [];

	const getBezierPath = (x1: number, y1: number, x2: number, y2: number) => {
		const dist = Math.abs(x2 - x1);
		const controlOffset = Math.min(dist * 0.4, 80);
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
		calculatePaths();
		// Recalculate on resize
		const resizeObserver = new ResizeObserver(() => calculatePaths());
		if (containerRef) resizeObserver.observe(containerRef);
		return () => resizeObserver.disconnect();
	});

	// Recalculate when data changes
	$: if (data && containerRef) {
		calculatePaths();
	}
</script>

{#if data && payoutInfo}
	<div class="bg-default-dotted b-r {$device.mobile ? 'p-3' : 'p-4'}">
		<!-- Summary Section -->
		<div class="summary-bar bg-blur b-r {$device.mobile ? 'mb-2 py-2' : 'mb-1 py-3'} flex items-center justify-between px-6">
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

		<div class="visualizer-header {$device.mobile ? 'mb-3' : 'mb-4'} flex items-center justify-between">
			<span class="{$device.mobile ? 'fs85' : 'fs90'} t-6">Payout Flow</span>
			<div class="flex items-center gap-2 p-2">
				<Link href={payoutInfo.txUrl} target="_blank" text="TX: {truncateHash(payoutInfo.txId, $device.mobile ? 8 : 12)}" kind="primary" className={$device.mobile ? 'fs80' : 'fs85'} />
			</div>
		</div>

		<!-- Desktop Flow View -->
		{#if !$device.mobile}
			<div class="flow-container" bind:this={containerRef}>
				<!-- SVG Connections Layer -->
				<svg bind:this={svgRef} class="connections-svg">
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
						<div class="nodes-list">
							{#each blocks as block, i}
								<div bind:this={blockRefs[i]} class="node-card b-1 b-r ss bg-frame">
									<div class="node-icon">
										<SvgIcon icon="cube" size={16} />
									</div>
									<div class="node-content">
										<span class="fs70 text-muted t-6">BLOCK</span>
										<a href={block.blockUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs90">
											{truncateHash(block.blockHash, 6)}
										</a>
										<span class="fs105 t-6 lh-1 mt-1">
											{FormatString.Number(block.totalAmount)}
											<span class="fs90 t-5">{block.coin}</span>
										</span>
										<span class="fs80 text-muted">≈ {FormatString.Currency(block.totalAmountFiat)}</span>
									</div>
								</div>
							{/each}
						</div>
					</div>
				{/if}

				<!-- Middle Column: Pool Payout Transaction -->
				<div class="flow-column payout-column">
					<span class="column-label">POOL PAYOUT</span>
					<div class="nodes-list center-list">
						<div bind:this={payoutRef} class="node-card b-1 b-r ss bg-frame">
							<div class="node-icon">
								<SvgIcon icon="exchange" size={14} />
							</div>
							<div class="node-content">
								<span class="fs70 text-muted t-6">TRANSACTION</span>
								<a href={payoutInfo.txUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs90">
									{truncateHash(payoutInfo.txId, 6)}
								</a>
								<span class="fs115 t-6 lh-1 mt-1">
									{FormatString.Number(payoutInfo.amount)}
									<span class="fs95 t-5">{payoutInfo.coin}</span>
								</span>
								<span class="fs85 text-muted">{new Date(payoutInfo.created).toLocaleDateString()}</span>
							</div>
						</div>
					</div>
				</div>

				<!-- Right Column: Deposit Destinations -->
				<div class="flow-column deposits-column">
					<span class="column-label">DEPOSITS</span>
					<div class="nodes-list">
						{#each payouts as payout, i}
							<div bind:this={depositRefs[i]} class="node-card b-1 b-r ss bg-frame max-w-[300px]!">
								<div class="b-r b-1 b-light p-2">
									<span class="fs85 t-6">{formatPercentBadge(payout.amount, totalForPercent)}</span>
								</div>
								<div class="node-content">
									<span class="fs70 text-muted t-6">{getMinerTypeLabel(payout.minerType).toUpperCase()}</span>
									<WalletAddress address={payout.address} coinCode={payout.coin} network="" shorten={true} className="fs90" iconSize={12} />
									<span class="fs105 t-6 lh-1 mt-1">
										{FormatString.Number(payout.amount)}
										<span class="fs90 t-5">{payout.coin}</span>
									</span>
									<span class="fs80 text-muted">≈ {FormatString.Currency(payout.amountFiat)}</span>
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
							<div class="mobile-card b-1 b-r ss bg-white">
								<div class="mobile-row">
									<SvgIcon icon="cube" size={14} />
									<div class="mobile-info">
										<span class="fs70 text-muted t-6">BLOCK</span>
										<a href={block.blockUrl} target="_blank" rel="noopener noreferrer" class="bbLink fs85">{truncateHash(block.blockHash, 8)}</a>
									</div>
									<div class="mobile-amount">
										<span class="t-6 fs95">{FormatString.Number(block.totalAmount)} {block.coin}</span>
										<span class="fs75 text-muted">≈ {FormatString.Currency(block.totalAmountFiat)}</span>
									</div>
								</div>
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
						<div class="mobile-card b-1 b-r ss bg-white">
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
		min-width: 200px;
		z-index: 1;
	}

	.payout-column {
		flex: 0 0 auto;
		min-width: 220px;
		padding: 0 40px;
	}

	.column-label {
		font-size: 11px;
		letter-spacing: 0.5px;
		color: var(--text-muted, #6b7280);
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
		flex-direction: row;
		align-items: flex-start;
		gap: 12px;
		padding: 14px 16px;
		width: 100%;
		max-width: 240px;
	}

	.node-icon {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 30px;
		height: 30px;
		background: rgba(0, 0, 0, 0.04);
		border-radius: 8px;
		flex-shrink: 0;
	}

	.pct-icon {
		font-size: 11px;
		font-weight: 600;
		color: var(--text, #111827);
		letter-spacing: -0.2px;
		line-height: 1;
	}

	.mobile-node-icon {
		width: 26px;
		height: 26px;
		border-radius: 7px;
	}

	.node-content {
		display: flex;
		flex-direction: column;
		gap: 3px;
		min-width: 0;
		flex: 1;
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
</style>
