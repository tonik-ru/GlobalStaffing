<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import {
		SvgIcon,
		Modal,
		Dropzone,
		Checkbox,
		CheckboxBasic,
		Input,
		ChartsMinimal,
		Charts,
		ToggleButton,
		Tags,
		Dropdown,
		MutliSelect,
		Label,
		Button,
		ImageGallery,
		Grid,
		Search,
		ColorSelector,
		TextArea,
		Link,
		Context,
		HoverMenu,
		Tabs,
		QuickEditInline
	} from '$lib/services/elements';
	import { Miners, MinersInterface, Assets } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { delegate, type DelegateInstance, type Props } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device, runA11yKeyup } from '$lib/services/utilities/general';
	import Data from '$lib/services/utilities/data';
	import { ActivityLoader } from '$lib/services/loaders';
	import { FormatString } from '$lib/services/utilities/format';
	import { afterNavigate } from '$app/navigation';
	import type Sortable from 'sortablejs';
	import Storage from '$lib/services/utilities/storage';
	// import VirtualList from 'svelte-tiny-virtual-list';
	import GridEditable from '$lib/components/elements/DataGrid/GridEditable.svelte';
	import { AssetsManagementInterface, AssetsManagement } from './services';

	let isMounted = false;
	let core = new AssetsManagement();

	onMount(async () => {
		await core.initialize();
		isMounted = true;
	});
</script>

{#if isMounted}
	{#if $AssetsManagementInterface.assets.length > 0}
		<GridEditable items={$AssetsManagementInterface.assets} headerItems={$AssetsManagementInterface.headerItems}></GridEditable>

		<!-- <Grid
			id="workersGrid"
			kind="minimal"
			compact
			dynamicHeaders={[
				{ text: '', component: 'CheckboxBasic', class: 'w2 minW1' },
				{ text: '', class: 'w1 minW1' },
				{ text: 'Name', class: 'w15', id: '1' },
				{ text: '', class: 'w10 text-center' },
				{ text: 'Output', class: 'w5 nowrap text-center', id: '2', visible: userTableItemsVisibility.output },
				{ text: 'Address', class: '', id: '3', visible: userTableItemsVisibility.address },
				{ text: 'Internal', class: 'w15', id: '5', visible: userTableItemsVisibility.internal },
				{ text: 'Current', class: 'w5 nowrap text-center', id: '6', visible: userTableItemsVisibility.current },
				{ text: 'Average', class: 'w5 nowrap text-center', id: '7', visible: userTableItemsVisibility.average },
				{ text: 'Uptime', class: 'w5 nowrap text-center', id: '8', visible: userTableItemsVisibility.uptime },
				{ text: 'PSU', class: 'w5 nowrap text-center', id: '9', visible: userTableItemsVisibility.PSU },
				{ text: 'Power', class: 'w5 nowrap text-center', id: '10', visible: userTableItemsVisibility.power },
				{ text: 'Serial', class: 'w5 nowrap text-center', id: '11', visible: userTableItemsVisibility.serial },
				{ text: 'IP', class: 'w5 nowrap text-center', id: '12', visible: userTableItemsVisibility.IP },
				{ text: 'Mac', class: 'w5 nowrap text-center', id: '13', visible: userTableItemsVisibility.mac },
				{ text: 'Status', class: 'w3', visible: userTableItemsVisibility.status },
				{ text: '', class: 'w0', visible: userTableItemsVisibility.tasks }
			]}
			sortable
			bind:sortingID={$MinersInterface.search.apiParameters.sortColumn}
			bind:sortDecending={$MinersInterface.search.apiParameters.sortDecending}
			on:sorted={() => core.loadAssets()}
			on:check={() => {
				core.checkAllRows(true);
				lastClickedCheckbox = undefined;
			}}
			on:uncheck={() => {
				core.checkAllRows(false);
				lastClickedCheckbox = undefined;
			}}
		>
			<VirtualList
				itemClass="ffff"
				activeItemClass="ffff2"
				className="g-r c-p"
				topElementClass="g-r"
				bottomElementClass="g-r"
				items={assets}
				let:item
				let:index
				on:refresh={() => core.handleActiveRowWidth()}
			>
				<div
					role="button"
					tabindex="0"
					class="ffff g-r c-p"
					on:click={(event) => handleClick(event, index, item.id)}
					on:keyup={(event) => (event.key === 'Enter' ? handleClick(event, index, item.id) : null)}
					class:active={item.ui_active}
				>
					<div class="g-c wrkr_cb align-vm">
						<CheckboxBasic
							bind:checked={$MinersInterface.ui.checkedRows[index]['checked']}
							on:check={() => handleRowCheckboxClicks(index, true)}
							on:uncheck={() => handleRowCheckboxClicks(index, false)}
							size={18}
						/>
					</div>
					<div class="g-c align-vm" data-tip={item.lock.LockBy ? 'Locked by: ' + item.lock.LockBy.Value : undefined}>
						<SvgIcon className={item.lock.LockBy ? 'text-warning' : 'text-muted-light opacity-25'} icon={item.lock.LockBy ? 'lock' : 'unlock-alt'} size={14} />
					</div>
					<div class="g-c align-vm nowrap">
						<span class="db fs90">
							{item.brand ? item.brand + ' ' : ''}
							{item.name}
						</span>
						{#each item.tags as tag}
							<span class="dn-i">{tag.tag}</span>
						{/each}
					</div>
					<div class="g-c align-vm fs90 text-center nowrap">
						<div class="d-flex ai-c">
							{#each getFilteredTagsByDueDate(item) as tag, i}
								{#if i == 0}
									<div class="d-flex flex-row flex-wrap">
										<SvgIcon icon="time" size={14} data-tip={FormatString.Date(tag.dueDate)} />
									</div>
								{/if}
							{/each}
							<div class="d-flex flex-row flex-wrap me-1">
								{#each getFilteredTagsByIcon(item) as tag, i}
									{#if i < 3}
										<span>{tag.icon}</span>
									{/if}
								{/each}
							</div>

							<div class="d-flex flex-row flex-wrap gap-xxs" style="max-width:40px;">
								{#each getFilteredTagsByColor(item) as tag, i}
									<span class="db br-100" style="width:6px; height:6px; background:{tag.color}" />
								{/each}
							</div>
						</div>
					</div>
					{#if userTableItemsVisibility.output}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.OutputTH}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.address}
						<div class="g-c align-vm fs90">{item.address}</div>
					{/if}
					{#if userTableItemsVisibility.internal}
						<div class="g-c fs80 align-vm">{item.internalName}</div>
					{/if}
					{#if userTableItemsVisibility.current}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.currentHashrate}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.average}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.avgHashrate}
							<span class="fs70">{item._HashratePresentation}H</span>
						</div>
					{/if}
					{#if userTableItemsVisibility.uptime}
						<div class="g-c align-vm fs80 text-center nowrap {item.upTimeMinutes < 0 ? 'bg-danger-light' : ''}" style="letter-spacing: -0.15px;">{item.upTime}</div>
					{/if}

					{#if userTableItemsVisibility.PSU}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.psuSerialNumber}
						</div>
					{/if}

					{#if userTableItemsVisibility.power}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.power}
						</div>
					{/if}

					{#if userTableItemsVisibility.serial}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.serialNumber}
						</div>
					{/if}

					{#if userTableItemsVisibility.IP}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.ipAddress}
						</div>
					{/if}

					{#if userTableItemsVisibility.mac}
						<div class="g-c align-vm fs90 text-center nowrap">
							{item.macAddress}
						</div>
					{/if}

					{#if userTableItemsVisibility.status}
						<div class="g-c align-vm text-center">
							<div class="d-flex gap-1 flex-row ai-c jc-c">
								{#if item.activeStatus == 0}
									--
								{:else if item.activeStatus == 1}
									<SvgIcon size={16} icon="check-circle-green" data-tip="Machine is running" />
								{:else if item.activeStatus == 2}
									<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running partially" />
								{:else if item.activeStatus == 3}
									<SvgIcon size={16} icon="warning-black" className="text-warning" data-tip="Machine is running - interruption detected" />
								{:else}
									<SvgIcon size={16} icon="warning-red" data-tip="Machine is down" />
								{/if}
							</div>
						</div>
					{/if}
					{#if userTableItemsVisibility.tasks}
						<div class="g-c align-vm text-center">
							<div class="d-flex flex-row ai-c jc-c">
								{#if item.tasksCount != undefined && item.tasksCount > 0}
									<SvgIcon icon="screwdriver" size={14} data-tip="Asana Task Assigned" />
								{/if}
							</div>
						</div>
					{/if}
				</div>
				{#if item.ui_active}
					<div in:fly={{ y: -20, duration: 100, opacity: 0 }} class="ffff2 g-r p-r no-shadow g-r-active-temp" style="">
						<div class="" style="max-width:0px; overflow:visible;">
							<div class="g-r-active-temp-content px-4 py-2 bg-whitesmoke">
								<div class="d-flex flex-row mb-3">
									{#if $permissions.NFTEdit}
										<Button
											icon={!item.lock.LockBy ? 'lock' : 'unlock-alt'}
											size="xs"
											kind="transparent"
											className={!item.lock.LockBy ? 'text-danger' : 'text-success'}
											data-tip={!item.lock.LockBy ? 'Lock Worker' : 'Unlock Worker'}
											onClick={() => core.lockAsset(item.id)}
										/>
										<Button icon="edit-full" kind="transparent" data-tip="Edit Worker" size="xs" onClick={() => core.editMiner(item)} />
										<Button icon="tag" size="xs" kind="transparent" data-tip="Assign Tags" onClick={() => core.editMinerTags(item)} />
										<Button icon="payees" size="xs" kind="transparent" data-tip="Change Owner" onClick={() => core.changeOwner(item)} />
									{/if}
									<Button icon="nopack/asana" size="xs" kind="transparent" data-tip="Assign Asana Task" onClick={() => core.viewAsana(item)} />

									<div class="d-flex ms-auto">
										<Button icon="equalizer" size="xs" kind="transparent" data-tip="Stats" onClick={() => core.showStats(item)} />
										<Button icon="log" size="xs" kind="transparent" data-tip="History" onClick={() => core.showHistory(item)} />
										{#if item._poolURLsContext?.length}
											<Context size="xs" kind="transparent" items={item._poolURLsContext} />
										{/if}
									</div>
								</div>
								<div class="d-flex flex-row gap-4 fs90 mb-2 bg-white p-3 shadow-ticket b-r">
									{#if item.lock.LockBy}
										<div class="d-flex flex-column">
											<Label text="Locks" className="fs70 mb-2" />
											<span class="fs80">{item.lock.LockBy.Value}</span>
											<span class="fs80">{FormatString.Date(item.lock.LockDate)}</span>
										</div>
									{/if}
									<div class="d-flex flex-column minW10">
										<Label text="Ownership" className="fs70 mb-2" />
										{#each item.owners as owner}
											<span class="lh-1 mb-1 db">
												{owner.customerName} ({owner.ownershipPercent}%)
											</span>
											<span class="lh-1 mb-1 db fs80">
												<span class="text-muted-light">NFT:</span>
												{owner.nftName} - {FormatString.Date(owner.nftDate)}
											</span>
										{/each}
									</div>
									<div class="d-flex flex-column flex-1 fs90">
										<Label text="Details" className="fs70 mb-2" />
										<div class="d-flex flex-row gap-4">
											<div>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">Power:</span>
													{item.power}
												</span>
											</div>
											<div>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">PSU:</span>
													{item.psuSerialNumber}
												</span>
												<span class="db lh-1 mb-1 nowrap">
													<span class="text-muted">S/N:</span>
													{item.serialNumber}
												</span>
											</div>
											<div>
												{#if item.ipAddress}
													<span class="db lh-1 mb-1 nowrap">
														<span class="text-muted">IP:</span>
														{item.ipAddress}
													</span>
												{/if}
												{#if item.macAddress}
													<span class="db lh-1 nowrap">
														<span class="text-muted">MAC:</span>
														{item.macAddress}
													</span>
												{/if}
											</div>
											{#if item.description}
												<div>
													<span class="db lh-1 mb-1 d-flex flex-row gap-1">
														<span class="text-muted">Description:</span>
														{item.description}
													</span>
												</div>
											{/if}
										</div>
									</div>
								</div>
								<div class="d-flex flex-row gap-1 mt-2">
									{#if $Assets[index].tags && $Assets[index].tags.length}
										<span class="text-muted t-6 fs80 align-self-center">Tags:</span>
										<Tags
											bind:selectedTags={$Assets[index].tags}
											bind:availableTags={$MinersInterface.search.userTags[0].Tags}
											className="zoom-09"
											size="xs"
											tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
											search={false}
											remove={false}
											assign={false}
										/>
									{/if}
								</div>
							</div>
						</div>
					</div>
				{/if}
			</VirtualList>
		</Grid> -->
	{:else}
		<!-- <div class="d-flex flex-column gap-1 bg-white shadow_s b-r p-3 ai-c jc-c text-center fs90">
			<span class=" t-6">No workers found</span>
			<Link className="t-4" onClick={() => core.clearFilters()} class="ms-2">Clear Filters</Link>
		</div> -->
	{/if}
{:else}
	<ActivityLoader />
{/if}
