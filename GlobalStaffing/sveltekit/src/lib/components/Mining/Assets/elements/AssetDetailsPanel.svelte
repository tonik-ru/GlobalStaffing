<script lang="ts">
	import { onMount, onDestroy, tick } from 'svelte';

	import Tabs from '$lib/components/elements/Tabs.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import Label from '$lib/components/elements/Label.svelte';
	import Charts from '$lib/components/elements/Charts.svelte';
	import Input from '$lib/components/elements/Input.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Accordion from '$lib/components/elements/Accordion.svelte';

	import { permissions } from '$lib/services/utilities/permissions';
	import Storage from '$lib/services/utilities/storage';
	import { get } from 'svelte/store';
	import { AssetDetailInterface, AssetDetails, AssetsManagementInterface, AssetsManagement, AssetsManagementInterfaceMethods, CustomizeGrid } from '../services';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { createEventDispatcher } from 'svelte';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import WorkersGridCellItem from './WorkersGridCellItem.svelte';
	import ActiveStatus from './ActiveStatus.svelte';

	export let width = 500;
	export let floatingWindow: boolean = true;

	const core = new AssetDetails();
	const coreManagement = new AssetsManagement();
	const coreCustomize = new CustomizeGrid();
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
		await coreCustomize.clear();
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

	$: assetLocked = $AssetDetailInterface?.asset?.lock?.LockBy ? true : false;
	$: assetLockedByOtherUser = ($AssetDetailInterface.asset?.lock?.LockBy && $accountInformation?.uid !== Number($AssetDetailInterface.asset?.lock?.LockBy?.ID ?? 0)) || false;
	$: assetLockedByMe = ($AssetDetailInterface.asset?.lock?.LockBy && $accountInformation?.uid === Number($AssetDetailInterface.asset?.lock?.LockBy?.ID ?? 0)) || false;
	$: historyViewFilter = -1;
	$: overviewItemsByGroup = $AssetsManagementInterface.headerAllItems.reduce((acc, item) => {
		if (item.group) {
			acc[item.group] = acc[item.group] || [];
			acc[item.group].push(item);
		}
		return acc;
	}, {});
</script>

{#if $AssetDetailInterface.open}
	<div
		class="assetDetailsPanel flex flex-col justify-start gap-0"
		class:floatingWindow
		bind:offsetWidth={width}
		on:mousedown={handleMouseDown}
		style="width: {floatingWindow ? width + 'px' : '100%'};"
		role="cell"
		tabindex="0"
	>
		<div class="resize-handle"></div>

		{#if $AssetDetailInterface.asset}
			<!-- {$AssetDetailInterface.asset?.lock?.VersionStamp}
			{editedAsset.lock?.VersionStamp} -->

			<div class="relative flex grow-0 items-center justify-center p-1">
				<Tabs
					{tabs}
					full={false}
					className="bb-0"
					bind:activeComponent={$AssetDetailInterface.selectedTab}
					bind:_activeInternal={$AssetDetailInterface.selectedTab}
					on:select={() => {
						core.initTabs($AssetDetailInterface.selectedTab);
						editedAsset = structuredClone($AssetDetailInterface.asset);
					}}
				/>
				<div class="l-t50 absolute end-0 pe-3">
					<Button
						icon={assetLocked ? 'lock' : 'unlock-alt'}
						data-tip={assetLocked ? 'Unlock Asset' : 'Lock Asset'}
						kind="transparent"
						className={assetLocked ? 'text-warning' : 'text-muted'}
						size="sm"
						onClick={() => coreManagement.lockAsset([$AssetDetailInterface.asset.id], false, !assetLocked)}
					/>
					<Button icon="close" data-tip="Close Details" className="text-muted" kind="transparent" iconSize={14} size="sm" onClick={() => core.clear()} />
				</div>
			</div>
			<div id="scrollablePane" class="scrollbar-thin relative flex flex-col p-3">
				{#if assetLockedByOtherUser || assetLockedByMe}
					<div class="bg-default b-r mb-4 flex flex-row items-center gap-2 p-2">
						<SvgIcon size={20} icon="lock" class="text-warning" />
						<div class="flex flex-col gap-1">
							<span class="t-6 fs90 lh-1">
								{#if assetLockedByOtherUser}
									Asset Locked by {$AssetDetailInterface.asset.lock?.LockBy?.Value ?? 'System'}
								{:else if assetLockedByMe}
									Asset Locked by You
								{/if}
							</span>
							{#if assetLockedByMe}
								<span class="fs80 lh-1">Only you can edit this asset while it's locked.</span>
							{:else if $AssetDetailInterface.asset.lock?.LockDate && !$AssetDetailInterface.asset.lock?.LockDate.startsWith('000')}
								<span class="fs80 lh-1">{FormatString.DateWithTime($AssetDetailInterface.asset.lock?.LockDate)}</span>
							{/if}
						</div>
					</div>
				{/if}
				{#if $AssetDetailInterface.loading}
					<ActivityLoader />
				{:else if $AssetDetailInterface.selectedTab === 'Overview'}
					<div class="mb-2 flex flex-col gap-2">
						{#if $AssetDetailInterface.asset}
							<div class="mb-2 flex items-center justify-between">
								<div class="lh-1 flex flex-col gap-1">
									<span class="fs110 t-6">{$AssetDetailInterface.asset.name}</span>
									<span class="fs85 text-muted">Current Output: {$AssetDetailInterface.asset.currentHashrate} {$AssetDetailInterface.asset.hashratePresentation}</span>
								</div>
								<div class="ms-auto flex flex-row items-center gap-5">
									<div class="lh-1 flex flex-col gap-1">
										<span class="fs100 t-6 lh-md">{$AssetDetailInterface.asset.upTime}</span>
										<span class="fs85 text-muted">Uptime</span>
									</div>
									<div class="flex flex-col items-center">
										<ActiveStatus className="flex ms-auto p-2" item={$AssetDetailInterface.asset} header={{ bindName: 'activeStatus' }} isInGrid={false} />
										<span class="fs85 text-muted">Status</span>
									</div>
								</div>
							</div>
						{/if}
						{#each Object.keys(overviewItemsByGroup) as group}
							<Accordion id={`bbastmng-overview-${group}`} title={group}>
								<div class="two-column-grid fs90">
									{#each overviewItemsByGroup[group] as item}
										<div class="detail-item">
											<Label className="fs80 t-6 mb-0 p-0" text={item.displayName} />
											<WorkersGridCellItem renderTags={false} partOfGrid={false} item={$AssetDetailInterface.asset} header={item} />
											<!-- <span>{$AssetDetailInterface.asset[item.bindName] || '--'}</span> -->
										</div>
									{/each}
								</div>
							</Accordion>
						{/each}
					</div>
					{#if $AssetDetailInterface.asset.description}
						<div class="col-12 mt-2 flex flex-col gap-1">
							<Label text="Description" />
							<span>{$AssetDetailInterface.asset.description}</span>
						</div>
					{/if}

					<hr class="mb-4" />

					<div class="col-12 flex flex-col gap-1">
						<div class="mb-2 flex flex-row items-center justify-between">
							<Label className="fs80 t-6 p-0 mt-0" text="Tags" />
							{#if Array.isArray($AssetsManagementInterface.search?.userTags[0]?.Tags) && $AssetsManagementInterface.search.userTags[0].Tags.length}
								<Button
									icon="tag"
									text="Change Tags"
									disabled={assetLockedByOtherUser}
									data-tip={assetLockedByOtherUser ? 'Asset Locked' : 'Assign/Unassign Tags'}
									className="p-1 fs80 t-6 zoom-09"
									kind="default wire"
									size="xxs"
									iconSize={11}
									onClick={() => coreManagement.initAssignTags([$AssetDetailInterface.asset])}
								/>
							{/if}
						</div>

						{#if $AssetDetailInterface.asset.tags.length}
							<div class="fs90 flex-break flex flex-row flex-wrap items-center gap-1">
								{#each $AssetDetailInterface.asset.tags as tag}
									<span
										class="lh-1 br-100 t-6 flex flex-row items-center gap-1 truncate px-2 py-1"
										style="background-color: {tag.color || 'var(--bg-default)'}; height:25px; color: {tag.color ? 'white' : 'var(--text-color)'};"
									>
										<span class="fs90 lh-1">{tag.icon}</span>
										<span class="truncate">{tag.tag}</span>
									</span>
								{/each}
							</div>
						{:else}
							<span class="text-muted fs80">No Tags Assigned</span>
						{/if}
					</div>

					<hr class="mb-4" />

					<div class="mb-3">
						<div class="mb-2 flex flex-row items-center justify-between">
							<Label className="fs80 t-6 p-0" text="Ownerships" />
							<!-- <Button
								icon="payees"
								text="Change Owner"
								disabled={assetLockedByOtherUser || $AssetsManagementInterface.search.mode === 1}
								data-tip={assetLockedByOtherUser ? 'Asset Locked' : 'Change Owner'}
								className="p-1 fs80 t-6 zoom-09"
								kind="default wire"
								size="xxs"
								iconSize={11}
								onClick={() => coreManagement.changeOwner([$AssetDetailInterface.asset])}
							/> -->
						</div>
						{#if Array.isArray($AssetDetailInterface.nft?.owners)}
							<table class="table-basic fs80 w-full!">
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
						{/if}
					</div>
					<hr class="mb-4" />

					{#if $AssetDetailInterface.stats.loading}
						<ActivityLoader />
					{:else}
						{#key $AssetDetailInterface.stats.data}
							{#if Array.isArray($AssetDetailInterface.stats.data?.hashrateData) && $AssetDetailInterface.stats.data?.hashrateData.length}
								<div class="mb-4 flex w-full! flex-col gap-2">
									<Label text="Active (Daily)" />
									<div class="flex-1">
										<Charts
											id="assetdetailspanel-01"
											categories={$AssetDetailInterface.stats.data?.categories}
											series={$AssetDetailInterface.stats.data?.activeMinerData}
											height={170}
											title="Active (Daily)"
											showXScale={false}
										/>
									</div>
									<Label text="Average Hash Rate" />
									<div class="flex-1">
										<Charts
											id="assetdetailspanel-02"
											categories={$AssetDetailInterface.stats.data?.categories}
											series={$AssetDetailInterface.stats.data?.hashrateData}
											height={170}
											title="Hash Rate"
											seriesDisplayFormat="number"
											seriesDisplayFormatSuffix="{$AssetDetailInterface.stats.data?.hashratePresentation}H/s"
											showXScale={false}
										/>
									</div>
								</div>
							{:else}
								<span class="text-muted fs80">No chart data available</span>
							{/if}
						{/key}
					{/if}
				{:else if $AssetDetailInterface.selectedTab === 'Edit'}
					{#if $permissions.NFTEdit}
						<div class="row g-2 flex-1" style="padding-bottom:30px">
							{#each read_AssetsManagementInterface.headerAllItems.sort((a, b) => (a.allowEdit ? -1 : 1)).sort((a, b) => (a.allowEdit ? -1 : 1)) as item}
								<div class="" class:col-6={widerPane} class:col-12={!widerPane}>
									<Input
										label={item.displayName}
										disabled={!item.allowEdit}
										locked={item.bindName === 'serialNumber'}
										format={item.format === 'date' ? 'date' : item.format === 'currency' ? 'currency' : ''}
										size="sm"
										bind:valueUnmasked={editedAsset[item.bindName]}
									/>
								</div>
							{/each}
						</div>

						<div class="sticky bottom-0 flex items-center justify-center">
							<Button
								text="Save"
								kind="primary w-full!"
								size="xl"
								onClick={() => {
									core.saveAsset(editedAsset);
									// editedAsset = structuredClone($AssetDetailInterface.asset);
								}}
							/>
						</div>
					{:else}
						<div class="flex items-center justify-center">
							<span class="text-muted fs80">You are not allowed to edit this asset</span>
						</div>
					{/if}
				{:else if $AssetDetailInterface.selectedTab === 'History'}
					{#if Array.isArray($AssetDetailInterface.asset.history)}
						<div class="flex flex-col gap-2">
							<div>
								<Dropdown
									size="sm"
									elementClass="fs90"
									items={[
										{ text: 'All', value: -1 },
										{ text: 'Asset Data Changed', value: 5 },
										{ text: 'Unknown Operation', value: 0 },
										{ text: 'Asset Unlocked', value: 1 },
										{ text: 'Asset Locked', value: 2 },
										{ text: 'Tags Removed', value: 3 },
										{ text: 'Tags Changed', value: 4 },
										{ text: 'Custom Note', value: 6 },
										{ text: 'Owner Changed', value: 7 },
										{ text: 'Physical Move', value: 8 }
									]}
									bind:selectedValue={historyViewFilter}
								/>
							</div>
							{#each $AssetDetailInterface.asset.history.filter((item) => (item.type !== 1 && item.type !== 2 && historyViewFilter === -1) || (historyViewFilter !== -1 && item.type === historyViewFilter)) as item}
								<div class="bg-default b-r flex flex-col gap-1 p-2">
									<div class="flex flex-row items-center justify-between gap-2">
										<div class="lh-1 flex w-full! flex-row justify-between gap-2">
											<span class="fs90 t-6">
												{#if item.type === 0}
													Unknown operation
												{:else if item.type === 1}
													Asset unlocked
												{:else if item.type === 2}
													Asset locked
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

											<span class="fs80 text-muted">{FormatString.DateWithTime(item.createDate)} by {item.createBy}</span>
										</div>
										{#if item.type === 5}
											<Context
												className={assetLockedByOtherUser ? 'disabled' : ''}
												data-tip={assetLockedByOtherUser ? 'Asset Locked' : 'Revert History Options'}
												size="xxs"
												iconSize={14}
												kind="transparent"
												items={[
													{ text: 'Revert to Old Value', onClick: () => coreManagement.revertHistory(item, item.oldValue) },
													{ text: 'Revert to New Value', onClick: () => coreManagement.revertHistory(item, item.newValue) }
												]}
											/>
										{/if}
									</div>

									<table class="table-basic transparent tiny fs85 w-full!">
										<tr>
											<td class="w5 nowrap text-muted">Field:</td>
											<td>
												{#if item.notes}
													<span class="flex flex-row flex-wrap gap-1">
														{item.type === 6 ? 'Note: ' : ''}
														{#each item.notes.split(' / ') as note}
															<span class="text-capitalize flex flex-row gap-1">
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
		min-height: 250px;
	}
	.assetDetailsPanel.floatingWindow {
		position: absolute;
		top: 0;
		right: 0;
		width: 40%;
		min-width: 500px;
		max-width: 1000px;
		height: 100%;
		max-height: 100%;
		min-height: 250px;
		background-color: var(--bg-frame);
		z-index: 3;
		border-left: 3px solid var(--border-color);
	}
	.assetDetailsPanel:not(.floatingWindow) {
		position: relative;
		width: 100%;
		height: 100%;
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
