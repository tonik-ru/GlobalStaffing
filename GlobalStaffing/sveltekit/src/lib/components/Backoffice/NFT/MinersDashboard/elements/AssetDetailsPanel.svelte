<script lang="ts">
	import { onMount, onDestroy, tick } from 'svelte';
	import Storage from '$lib/services/utilities/storage';
	import { get } from 'svelte/store';
	import { AssetDetailInterface, AssetDetails, AssetsManagementInterface, AssetsManagement, AssetsManagementInterfaceMethods } from '../services';
	import { Tabs, Button, Label, Charts, Input, Context, SvgIcon } from '$lib/services/elements';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { createEventDispatcher } from 'svelte';
	import { accountInformation } from '$lib/services/utilities/stores';

	export let width = 500;

	const core = new AssetDetails();
	const coreManagement = new AssetsManagement();
	let isMounted = false;
	let isResizing = false;
	let startX = 0;
	let startWidth = 0;
	const MIN_WIDTH = 500;
	const MAX_WIDTH = 1000;
	const dispatch = createEventDispatcher();

	const storage = new Storage();

	let editedAsset;
	let read_AssetsManagementInterface: AssetsManagementInterfaceMethods = structuredClone($AssetsManagementInterface);
	$: if ($AssetDetailInterface.id && (!editedAsset || editedAsset.id !== $AssetDetailInterface.id)) {
		editedAsset = structuredClone($AssetDetailInterface.asset);
		read_AssetsManagementInterface = structuredClone($AssetsManagementInterface);
	}
	$: widerPane = width > 700;

	$: if ($AssetDetailInterface.asset?.lock?.VersionStamp) {
		editedAsset.lock = $AssetDetailInterface.asset.lock;
	}

	let tabs: UI.tabs[] = [
		{ name: 'Overview', title: 'Overview' },
		{ name: 'Edit', title: 'Edit' },
		{ name: 'History', title: 'History' }
	];

	onMount(async () => {
		width = Number(storage.getCookie('assetDetailsPanelWidth')) || 500;
		editedAsset = structuredClone($AssetDetailInterface.asset);
		await tick();
		isMounted = true;
		document.addEventListener('mousemove', handleMouseMove);
		document.addEventListener('mouseup', handleMouseUp);
	});

	onDestroy(async () => {
		await tick();
		width = 0;
		console.log('destroys', width);
		isMounted = false;
		await core.clear();
		document.removeEventListener('mousemove', handleMouseMove);
		document.removeEventListener('mouseup', handleMouseUp);
		dispatch('close');
	});

	function handleMouseDown(e: MouseEvent) {
		const rect = (e.target as HTMLElement).getBoundingClientRect();
		const mouseX = e.clientX - rect.left;
		if (mouseX > 2) return;

		isResizing = true;
		startX = e.clientX;
		startWidth = width;
		document.body.style.cursor = 'ew-resize';
		document.body.style.userSelect = 'none';
	}

	let tmr: NodeJS.Timeout;
	function handleMouseMove(e: MouseEvent) {
		if (!isResizing) return;

		const deltaX = startX - e.clientX;
		const newWidth = Math.min(Math.max(startWidth + deltaX, MIN_WIDTH), MAX_WIDTH);
		width = newWidth;

		clearTimeout(tmr);
		tmr = setTimeout(() => {
			storage.setCookie('assetDetailsPanelWidth', String(newWidth), 60 * 60 * 24 * 365);
		}, 1000);
	}

	function handleMouseUp() {
		isResizing = false;
		document.body.style.cursor = '';
		document.body.style.userSelect = '';
	}
</script>

{#if $AssetDetailInterface.open}
	<div class="assetDetailsPanel d-flex flex-column" bind:offsetWidth={width} on:mousedown={handleMouseDown} style="width: {width}px;" role="cell" tabindex="0">
		<div class="resize-handle"></div>
		{#if $AssetDetailInterface.asset}
			<!-- {$AssetDetailInterface.asset?.lock?.VersionStamp}
			{editedAsset.lock?.VersionStamp} -->

			<div class="d-flex flex-grow-0 p-1 ai-c jc-c position-relative">
				<Tabs
					{tabs}
					full={false}
					className="bb-0"
					bind:activeComponent={$AssetDetailInterface.selectedTab}
					bind:_activeInternal={$AssetDetailInterface.selectedTab}
					on:select={() => core.initTabs($AssetDetailInterface.selectedTab)}
				/>
				<div class="position-absolute l-t50 end-0 pe-3">
					<Button icon="close" kind="transparent" size="sm" onClick={() => core.clear()} />
				</div>
			</div>
			<div id="scrollablePane" class="d-flex p-3 flex-column position-relative">
				{#if $AssetDetailInterface.asset.lock.LockBy && $accountInformation.uid !== Number($AssetDetailInterface.asset.lock.LockBy.ID ?? 0)}
					<div class="d-flex flex-row gap-2 bg-default p-2 b-r mb-4 ai-c">
						<SvgIcon size={20} icon="lock" class="text-warning" />
						<div class="d-flex flex-column gap-1">
							<span class="t-6 fs90 lh-1">Asset Locked by {$AssetDetailInterface.asset.lock?.LockBy?.Value ?? 'System'}</span>
							<span class="fs80 lh-1">{FormatString.DateWithTime($AssetDetailInterface.asset.lock?.LockDate)}</span>
						</div>
					</div>
				{/if}
				{#if $AssetDetailInterface.loading}
					<ActivityLoader />
				{:else if $AssetDetailInterface.selectedTab === 'Overview'}
					<div class="row mb-3">
						<div class="two-column-grid">
							{#each $AssetsManagementInterface.headerAllItems as item}
								<div class="detail-item">
									<Label className="fs80 t-6 mb-0 p-0" text={item.displayName} />
									<span>{$AssetDetailInterface.asset[item.bindName] || '--'}</span>
								</div>
							{/each}
						</div>
						{#if $AssetDetailInterface.asset.description}
							<div class="col-12 d-flex flex-column gap-1 mt-2">
								<Label text="Description" />
								<span>{$AssetDetailInterface.asset.description}</span>
							</div>
						{/if}
					</div>

					<hr class="mb-4" />

					<div class="col-12 d-flex flex-column gap-1 mt-2">
						<div class="d-flex flex-row jc-between ai-c mb-2">
							<Label className="fs80 t-6 p-0" text="Tags" />
							<Button
								icon="tag"
								text="Assign Tags"
								className="p-1 fs80 t-6 zoom-09"
								kind="default "
								size="xxs"
								iconSize={11}
								onClick={() => coreManagement.initAssignTags($AssetDetailInterface.asset)}
							/>
						</div>
						{#if $AssetDetailInterface.asset.tags.length}
							<span>{$AssetDetailInterface.asset.tags.map((tag) => tag.tag).join(', ')}</span>
						{:else}
							<span>No tags assigned</span>
						{/if}
					</div>

					<hr class="mb-4" />

					{#if Array.isArray($AssetDetailInterface.nft?.owners)}
						<div class="mb-3">
							<div class="d-flex flex-row jc-between ai-c mb-2">
								<Label className="fs80 t-6 p-0" text="Ownerships" />
								<Button icon="payees" text="Change Owner" className="p-1 fs80 t-6 zoom-09" kind="default " size="xxs" iconSize={11} onClick={() => alert('edit')} />
							</div>
							<table class="table-basic fs80 w100">
								<thead>
									<tr>
										<th>Customer</th>
										<th class="w20">Name</th>
										<th class="w5">Date</th>
										<th class="w5">Share</th>
									</tr>
								</thead>
								<tbody>
									{#each $AssetDetailInterface.nft?.owners as owner}
										<tr>
											<td>{owner.customerName}</td>
											<td class="nowrap">{owner.nftName}</td>
											<td class="nowrap">{FormatString.DateWithTime(owner.nftDate)}</td>
											<td class="nowrap">{owner.ownershipPercent}%</td>
										</tr>
									{/each}
								</tbody>
							</table>
						</div>
						<hr class="mb-4" />
					{/if}

					{#key $AssetDetailInterface.stats.data}
						<div class="d-flex flex-column gap-2 w100">
							<Label text="Active Units" />
							<div class="flex-1">
								<Charts categories={$AssetDetailInterface.stats.data?.categories} canvas100WidthHeight series={$AssetDetailInterface.stats.data?.activeMinerData} height={150} title="Active Units" />
							</div>
							<Label text="Average Hash Rate" />
							<div class="flex-1">
								<Charts categories={$AssetDetailInterface.stats.data?.categories} canvas100WidthHeight series={$AssetDetailInterface.stats.data?.hashrateData} height={150} title="Hash Rate" />
							</div>
						</div>
					{/key}
				{:else if $AssetDetailInterface.selectedTab === 'Edit'}
					<div class="row g-2 flex-1" style="padding-bottom:30px">
						{#each read_AssetsManagementInterface.headerAllItems.sort((a, b) => (a.allowEdit ? -1 : 1)).sort((a, b) => (a.allowEdit ? -1 : 1)) as item}
							<div class="" class:col-6={widerPane} class:col-12={!widerPane}>
								<!-- <span class="fs80 t-6 text-muted">{item.displayName}</span> -->
								<Input label={item.displayName} disabled={!item.allowEdit} type="text" size="sm" bind:value={editedAsset[item.bindName]} />
							</div>
						{/each}
					</div>
					<div class="d-flex jc-c ai-c position-sticky bottom-0">
						<Button text="Save" kind="primary w100" size="xl" onClick={() => core.saveAsset(editedAsset)} />
					</div>
				{:else if $AssetDetailInterface.selectedTab === 'History'}
					{#if Array.isArray($AssetDetailInterface.asset.history)}
						<div class="d-flex flex-column gap-2">
							{#each $AssetDetailInterface.asset.history.filter((item) => item.type !== 1 && item.type !== 2) as item}
								<div class="d-flex flex-column gap-1 bg-default p-2 b-r">
									<div class="d-flex flex-row jc-between ai-c gap-2">
										<div class="d-flex flex-row gap-2 lh-1 jc-between w100">
											<span class="fs90 t-6">
												{#if item.type === 0}
													Unknown operation
												{:else if item.type === 1}
													Worker unlocked
												{:else if item.type === 2}
													Worker locked
												{:else if item.type === 3}
													Tags removed
												{:else if item.type === 4}
													Tags changed
												{:else if item.type === 5}
													Asset changed
												{:else if item.type === 6}
													Custom note
												{:else if item.type === 7}
													Owner changed
												{:else if item.type === 8}
													Physical move
												{/if}
											</span>

											<span class="fs90 text-muted">{FormatString.Date(item.createDate)} by {item.createBy}</span>
										</div>
										<Context
											size="xxs"
											iconSize={14}
											kind="transparent"
											items={[
												{ text: 'Revert to old value', onClick: () => alert('Revert') },
												{ text: 'Revert to new value', onClick: () => alert('Revert') }
											]}
										/>
									</div>

									<table class="table-basic transparent tiny fs90 w100">
										<tr>
											<td class="w5 nowrap text-muted">Field:</td>
											<td>
												{#if item.notes}
													<span class="d-flex gap-1 flex-row flex-wrap">
														{item.type === 6 ? 'Note: ' : ''}
														{#each item.notes.split(' / ') as note}
															<span class="d-flex gap-1 flex-row text-capitalize">
																{#if note.indexOf('->') > -1}
																	<span>{note.split('->')[0]}</span>
																	<span class="fs110 lh-1 px-1">→</span>
																	<span>{note.split('->')[1]}</span>
																{:else}
																	{note}
																{/if}
															</span>
														{/each}
													</span>
												{/if}
											</td>
										</tr>
										<tr>
											<td class="w5 nowrap text-muted">Old value:</td>
											<td>{item.oldValue}</td>
										</tr>
										<tr>
											<td class="w5 nowrap text-muted">New Value:</td>
											<td>{item.newValue}</td>
										</tr>
									</table>

									<!-- {#if item.oldValue || item.newValue}
										<div class="d-flex flex-column gap-1">
											{#if item.oldValue}
												<span class="text-capitalize fs90"><span class="text-muted fs85">Old Value:</span> {item.oldValue}</span>
											{/if}
											{#if item.newValue}
												<span class="text-capitalize fs90"><span class="text-muted fs85">New Value:</span> {item.newValue}</span>
											{/if}
										</div>
									{/if} -->
									{#if item.reason}
										<span class="text-capitalize fs90"><span class="text-muted fs85">Reason:</span> {item.reason}</span>
									{/if}
								</div>
							{/each}
						</div>
					{/if}
				{/if}
			</div>
		{/if}
	</div>
{/if}

<style>
	#scrollablePane {
		overflow-y: auto;
	}
	.assetDetailsPanel {
		position: absolute;
		top: 0;
		right: 0;
		width: 40%;
		min-width: 500px;
		max-width: 1000px;
		height: 100%;
		background-color: var(--bg-frame);
		z-index: 3;
		border-left: 2px solid var(--border-color);
	}

	.resize-handle {
		position: absolute;
		left: 0;
		top: 0;
		width: 3px;
		height: 100%;
		cursor: ew-resize;
		background: transparent;
		z-index: 3;
	}

	.resize-handle:hover {
		background-color: #2196f3;
	}

	.two-column-grid {
		display: grid;
		grid-template-columns: repeat(2, 1fr);
		gap: 0.4rem;
		width: 100%;
	}

	.detail-item {
		display: flex;
		flex-direction: column;
		align-items: flex-start;
		gap: 0.1rem;
		width: 100%; /* Take full width of grid cell */
	}

	.detail-item span {
		word-break: break-word; /* Breaks long words */
		overflow-wrap: break-word; /* Ensures words break to prevent overflow */
		width: 100%; /* Take full width of parent */
	}
</style>
