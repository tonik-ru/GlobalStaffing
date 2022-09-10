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
		Label,
		Button,
		ImageGallery,
		DataGrid,
		Search,
		ColorSelector,
		TextArea,
		Link,
		ToggleSwitch,
		Tabs,
		VirtualList,
		Boundary,
	} from '../../../services/elements';
	import { Miners, MinersInterface, Assets } from './services';
	import { menus } from '../../../services/utilities/stores';
	import { permissions } from '../../../services/utilities/permissions';
	import { delegate } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device } from '../../../services/utilities/general';
	import Data from '../../../services/utilities/data';
	import Storage from '../../../services/utilities/storage';
	import { ActivityLoader } from '../../../services/loaders';
	import { FormatString } from '../../../services/utilities/format';

	const core = new Miners();
	let data = new Data();
	let storage = new Storage();

	let editTags = false,
		filters = false,
		newEmoji = '',
		newTag = '',
		newColor = '',
		newDate = '',
		tippyIntance = [],
		mounted = false,
		exportAssetsModal = false,
		exportAssetstType = 3,
		tagUpdateTmr,
		compactView = true,
		lastClickedCheckbox = undefined,
		shiftIsHeld = false;

	$: checkedRows = $MinersInterface.ui.checkedRows.filter((i) => i.checked);
	$: checkedRowsCount = checkedRows.length;

	onMount(async () => {
		//temp move buttons until router. Use router layout when ready
		let btns = document.getElementById('w_pt_btns'),
			pageTitleSlot = document.getElementById('pt_btnSlot'),
			wd_tm = storage.get('wd_tm');

		if (btns && pageTitleSlot) {
			pageTitleSlot.appendChild(btns);
		}

		if (wd_tm) {
			$MinersInterface.ui.techMode = wd_tm === 'true' ? true : false;
		}

		await core.getURL();
		await core.loadAssets();

		tippyIntance = delegate('body', {
			target: '[data-t]',
			content: (reference) => {
				return reference.getAttribute('data-t');
			},
			theme: 'translucent',
			animation: false,
			interactive: false,
			allowHTML: true,
			appendTo: document.body,
		});

		mounted = true;
	});

	onDestroy(() => {
		if (tippyIntance.length > 0) {
			tippyIntance[0].destroy();
		}
	});

	const handleTagUpdate = async (tag) => {
		clearTimeout(tagUpdateTmr);
		tagUpdateTmr = setTimeout(() => {
			core.updateTag(tag);
		}, 300);
	};

	const handleDetailsClick = async (event, i, id) => {
		if (!event) return;
		let target = event.target;

		if (target.classList.contains('bbCB_b') || target.closest('.bbCB_b')) return;
		// let startTime = performance.now();
		await core.showDetails(i, id);
		// let endTime = performance.now();
		// console.log(`Call to doSomething took ${endTime - startTime} milliseconds`);
	};

	let start, end, _sortable, sortResults;

	const enableSortable = () => {
		if (editTags) {
			import('sortablejs').then((module) => {
				let Sortable = module.default;
				setTimeout(() => {
					var el = document.querySelector('#tags');
					if (el) {
						if (typeof _sortable !== 'undefined') {
							_sortable.destroy();
						}
						sortResults = undefined;
						_sortable = Sortable.create(el, {
							animation: 250,
							delay: 80,
							delayOnTouchOnly: true,
							dataIdAttr: 'data-id',
							scroll: document.body, // or HTMLElement
							forceFallback: true,
							dragoverBubble: true,
							fallbackTolerance: $device.desktop ? 30 : 0,
							scrollSensitivity: 150, // px, how near the mouse must be to an edge to start scrolling.
							scrollSpeed: 200, // px
							onEnd: async () => {
								let ids = [];
								let children = _sortable.el.querySelectorAll('div[data-id]');
								if (children.length > 0) {
									for (let c of children) {
										ids.push(c.getAttribute('data-id'));
									}
									if (ids.length > 0) {
										sortResults = await core.sortTags(ids);
									}
								}
							},
						});
					}
				}, 100);
			});
		} else {
			_sortable.option('disabled', true);
			if (sortResults) {
			}
			sortResults = undefined;
		}
	};

	const handleRowCheckboxClicks = (index, checked) => {
		if (shiftIsHeld && lastClickedCheckbox !== undefined) {
			let extractRanged = [];
			if (lastClickedCheckbox < index) {
				extractRanged = $MinersInterface.ui.checkedRows.slice(lastClickedCheckbox, index + 1);
			} else {
				extractRanged = $MinersInterface.ui.checkedRows.slice(index, lastClickedCheckbox + 1);
			}
			if (extractRanged.length) {
				for (let rA of extractRanged) {
					if (checked) {
						rA.checked = true;
					} else {
						rA.checked = false;
					}
				}
			}
			core.reinitCheckedRows();
		}
		lastClickedCheckbox = index;
	};

	const handleKeydown = (event) => {
		if (event.key === 'Shift') {
			shiftIsHeld = true;
		} else {
			shiftIsHeld = false;
		}
	};
	const handleKeyup = (event) => {
		if (event.key === 'Shift') {
			shiftIsHeld = false;
		}
	};

	const techModeSaveState = (state) => {
		storage.set('wd_tm', state);
	};
</script>

<div id="w_pt_btns">
	{#if checkedRowsCount > 0}
		<Button text="Download" size="lg" className="btn-glow btn-w2" onClick={() => (exportAssetsModal = true)} />
	{/if}
	{#if $permissions.NFTEdit}
		<label id="" for="w_csvFile">
			<span class="btn btn-lg btn-primary btn-glow btn-w2 ">Upload CSV</span>
			<input
				id="w_csvFile"
				type="file"
				class="dn-i"
				on:change={() => core.uploadCSV()}
				bind:files={$MinersInterface.csv.files}
				accept=".csv, application/vnd.openxmlformats-officedocument.spreadsheetml.sheet, application/vnd.ms-excel" />
		</label>
	{/if}
</div>

<!-- <Boundary onError={console.error}> -->
	<div class="container">
		{#if mounted}
			<ToggleSwitch
				label="Tech Mode"
				size="sm"
				className="dt ms-auto mb-4 mt--4"
				bind:checked={$MinersInterface.ui.techMode}
				on:check={() => techModeSaveState(true)}
				on:uncheck={() => techModeSaveState(false)} />

			<div class="d-flex gap-1 mb-2">
				<Search
					className="w35"
					searchCategories={$MinersInterface.search.categories}
					bind:searchString={$MinersInterface.search.apiParameters.searchPhrase}
					bind:selectedCategory={$MinersInterface.search.apiParameters.searchType}
					api="getNFTAsset"
					apiPayload={$MinersInterface.search.apiParameters}
					on:apiReponse={(detail) => core.handleAPIResponse(detail)} />

				<div class="d-flex ms-auto gap-1">
					{#if checkedRowsCount}
						<div class="d-flex me-2">
							{#if $permissions.NFTEdit}
								<Button
									icon={checkedRows.length && checkedRows[0].lock.LockBy ? 'unlock-alt' : 'lock'}
									size="md"
									data-tip={checkedRows.length && checkedRows[0].lock.LockBy ? 'Unlock' : 'Lock'}
									kind="transparent"
									className={checkedRows.length && checkedRows[0].lock.LockBy ? 'text-success' : 'text-danger'}
									onClick={() => core.lockAsset()} />
								<Button icon="edit-full" size="md" kind="transparent" data-tip="Edit" onClick={() => core.editMinerBulk()} />
								<Button icon="tag" size="md" kind="transparent" data-tip="Assign/Unassign Tags" onClick={() => core.editMinerTagsBulk()} />
								<Button icon="payees" size="md" kind="transparent" data-tip="Change Owner" onClick={() => core.changeOwner()} />
							{/if}
							<Button icon="asana" size="md" kind="transparent" data-tip="Assign Asana Task" onClick={() => core.viewAsana()} />
							<Button icon="equalizer" size="md" kind="transparent" data-tip="Stats" onClick={() => core.showStats()} />
						</div>
					{/if}

					<Button text="Filters" kind={filters ? 'primary' : 'default'} icon="filter" iconSize="sm" size="sm" onClick={() => (filters = !filters)} />
					{#if $permissions.NFTEdit}
						<Button
							text="Tags"
							kind={editTags ? 'primary' : 'default'}
							icon="tag"
							iconSize="sm"
							size="sm"
							onClick={() => {
								editTags = !editTags;
								enableSortable();
							}} />
					{/if}
					<!-- <Dropdown
					className="wfc ms-2"
					items={[
						{ text: 50, value: 50 },
						{ text: 100, value: 100 },
						{ text: 300, value: 300 },
						{ text: 1000, value: 1000 },
						{ text: 10000, value: 10000 },
					]}
					bind:selectedValue={$MinersInterface.search.apiParameters.itemPerPage}
					on:select={() => core.loadAssets()} /> -->
					<!-- <Button icon="minimize" kind="default" iconSize={24} onClick={() => (compactView = !compactView)} /> -->
				</div>
			</div>

			{#if filters}
				<div class="d-flex gap-3 mt-4 mb-3 flex-column" in:fly={{ y: -50, duration: 150, opacity: 0 }}>
					{#if $MinersInterface.search.userTags[0].Tags.length}
						<div>
							<div class="d-flex flex-row justify-content-between align-items-center mb-2">
								<Label text="User Tags" className="m0 p0" />
								<div class="d-flex flex-row gap-2 align-items-center">
									<span class="fs80 t-6 text-muted">Tags Operator</span>
									<Dropdown
										size="xs"
										className="wa minW15"
										items={[
											{ text: 'AND', value: 1 },
											{ text: 'OR', value: 2 },
											{ text: 'NOT', value: 3 },
										]}
										bind:selectedValue={$MinersInterface.search.apiParameters.logicalOperator} />
								</div>
							</div>
							<div class="d-flex flex-row gap-1 flex-wrap bg-white b-r p-3 shadow-ticket msn">
								{#each $MinersInterface.search.userTags[0].Tags as tag}
									<Checkbox
										pill
										size="sm"
										name="userTags"
										bind:group={$MinersInterface.search.apiParameters.tagIDs}
										value={tag.id}
										bgColor={tag.color}
										on:checked={() => core.loadAssets()}>
										{tag.icon ? tag.icon + ' ' : ''}{tag.tag}
										{#if tag.dueDate && !tag.dueDate.startsWith('000')}
											<SvgIcon icon="time" size={14} className="ms-1 me-0" data-tip={FormatString.Date(tag.dueDate)} />
										{/if}
									</Checkbox>
								{/each}
							</div>
						</div>
					{/if}
					<div class="d-flex flex-row gap-2">
						<div class="flex-1">
							<Dropdown
								label="Brands"
								createSelectedValueArray
								bind:selectedValueArray={$MinersInterface.search.apiParameters.brands}
								forceDefault={[{ tag: 'Any', id: -1 }]}
								items={$MinersInterface.search.tags[0].Tags}
								search
								itemsConstructor="text:tag,value:id"
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Models"
								createSelectedValueArray
								bind:selectedValueArray={$MinersInterface.search.apiParameters.models}
								forceDefault={[{ tag: 'Any', id: -1 }]}
								items={$MinersInterface.search.tags[1].Tags}
								search
								itemsConstructor="text:tag,value:id"
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Locations"
								createSelectedValueArray
								bind:selectedValueArray={$MinersInterface.search.apiParameters.locations}
								forceDefault={[{ tag: 'Any', id: -1 }]}
								items={$MinersInterface.search.tags[2].Tags}
								search
								itemsConstructor="text:tag,value:id"
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Clients"
								createSelectedValueArray
								bind:selectedValueArray={$MinersInterface.search.apiParameters.clients}
								forceDefault={[{ tag: 'Any', id: -1 }]}
								items={$MinersInterface.search.tags[3].Tags}
								itemAddonSubText="tag2"
								search
								itemsConstructor="text:tag,value:id"
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Status"
								createSelectedValueArray
								bind:selectedValueArray={$MinersInterface.search.apiParameters.activeStatus}
								items={[
									{ text: 'Any', value: -1 },
									{ text: 'Running', value: 1 },
									{ text: 'Partially Running', value: 2 },
									{ text: 'Running with Interruptions', value: 3 },
									{ text: 'Not Running', value: 4 },
									{ text: 'Not Connected', value: 0 },
								]}
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Locks"
								createSelectedValueArray
								bind:selectedValue={$MinersInterface.search.apiParameters.lockState}
								items={[
									{ text: 'Any', value: 0 },
									{ text: 'Not Locked', value: 1 },
									{ text: 'Locked', value: 3 },
									{ text: 'Locked by me', value: 2 },
									{ text: 'Locked by others', value: 4 },
								]}
								on:select={() => core.loadAssets()} />
						</div>
						<div class="flex-1">
							<Dropdown
								label="Tasks"
								createSelectedValueArray
								bind:selectedValue={$MinersInterface.search.apiParameters.taskState}
								items={[
									{ text: 'Any', value: 0 },
									{ text: 'No Tasks', value: 1 },
									{ text: 'Open Tasks', value: 2 },
									{ text: 'Closed Tasks', value: 3 },
									{ text: 'Open Tickets', value: 4 },
									{ text: 'Closed Tickets', value: 5 },
								]}
								on:select={() => core.loadAssets()} />
						</div>
					</div>
				</div>
			{/if}

			<div class="d-flex flex-row">
				<span class="fs80 t-6 align-self-center mb-1">Found: {$Assets.length}</span>
				<span class="fs80 t-6 align-self-center mb-1 ms-1" class:invisible={!checkedRowsCount}>Selected: {checkedRowsCount}</span>

				<Link class="fs80 t-6 ms-auto" onClick={() => core.clearFilters()}>Clear Filters</Link>
				<!-- <Link class="fs80 t-6 ms-auto" onClick={() => core.expandAll()}>Expand All</Link> -->
			</div>

			<DataGrid
				stickyHeader={false}
				id="workersGrid"
				kind="minimal"
				componentClass="tlf"
				compact={compactView}
				dynamicHeaders={[
					{ text: '', component: 'CheckboxBasic', class: 'w2' },
					{ text: '', class: 'w2' },
					{ text: 'Name', class: 'w15', id: '1' },
					{ text: '', class: 'w10 text-center' },
					{ text: 'Output', class: 'w5 nowrap text-center', id: '2' },
					{ text: 'Address', class: '', id: '3' },
					!$MinersInterface.ui.techMode ? { text: 'Client', class: '' } : null,
					$MinersInterface.ui.techMode ? { text: 'Internal', class: 'wa', id: '5' } : { text: 'Location', class: 'wa' },
					{ text: 'Current', class: 'w5 nowrap text-center', id: '6' },
					{ text: 'Average', class: 'w5 nowrap text-center', id: '7' },
					{ text: 'Uptime', class: 'w5 nowrap text-center', id: '8' },
					!compactView ? { text: '', class: '' } : null,
					{ text: 'Status', class: 'w3' },
					{ text: '', class: 'w1' },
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
				}}>
				{#if $Assets.length > 0}
					<VirtualList
						itemClass="ffff"
						activeItemClass="ffff2"
						className="g-r c-p"
						topElementClass="g-r"
						bottomElementClass="g-r"
						items={$Assets}
						extraLoadOffset={300}
						let:item
						let:index
						bind:start
						bind:end
						on:refresh={() => core.handleActiveRowWidth(true)}>
						<div class="ffff g-r c-p" on:click={(event) => handleDetailsClick(event, index, item.id)} class:active={item.ui_active}>
							<div class="g-c wrkr_cb align-vm">
								<CheckboxBasic
									bind:checked={$MinersInterface.ui.checkedRows[index]['checked']}
									on:check={() => handleRowCheckboxClicks(index, true)}
									on:uncheck={() => handleRowCheckboxClicks(index, false)}
									size={18} />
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
								<div class="d-flex align-items-center">
									{#each item.tags.filter((i) => i.dueDate && !i.dueDate.startsWith('000')) as tag, i}
										{#if i == 0}
											<div class="d-flex flex-row flex-wrap">
												<SvgIcon icon="time" size={14} data-tip={FormatString.Date(tag.dueDate)} />
											</div>
										{/if}
									{/each}
									<div class="d-flex flex-row flex-wrap me-1">
										{#each item.tags.filter((i) => i.icon) as tag, i}
											{#if i < 3}
												<span>{tag.icon}</span>
											{/if}
										{/each}
									</div>

									<div class="d-flex flex-row flex-wrap gap-xxs" style="max-width:40px;">
										{#each item.tags.filter((i) => i.color) as tag, i}
											<span class="db br-100" style="width:6px; height:6px; background:{tag.color}" />
										{/each}
									</div>
								</div>
							</div>
							<div class="g-c align-vm fs90 text-center nowrap">{item.OutputTH} <span class="fs70">TH</span></div>
							<div class="g-c align-vm fs90">{item.address}</div>
							{#if !$MinersInterface.ui.techMode}
								<div class="g-c fs80 align-vm">
									{#if item._owners && item._owners.length == 1}
										{item._owners[0].userName}
									{:else if item._owners && item._owners.length > 1}
										Multiple owners
									{/if}
								</div>
							{/if}
							<div class="g-c fs80 align-vm">
								{#if $MinersInterface.ui.techMode}
									{item.internalName}
								{:else if item._location}
									{item._location.name}
								{/if}
							</div>
							<div class="g-c align-vm fs90 text-center nowrap">{item.currentHashrate} <span class="fs70">TH</span></div>
							<div class="g-c align-vm fs90 text-center nowrap">{item.avgHashrate} <span class="fs70">TH</span></div>
							<div class="g-c align-vm fs80 text-center nowrap {item.upTimeMinutes < 0 ? 'bg-danger-light' : ''}" style="letter-spacing: -0.15px;">{item.upTime}</div>
							{#if !compactView}
								<div class="g-c align-vm text-center">
									{#if item.hashrateValues}
										<ChartsMinimal chartPadding={0} height={40} width={60} lineSmooth={3} categories={item.hashrateLabels} series={item.hashrateValues} />
									{/if}
								</div>
							{/if}
							<div class="g-c align-vm text-center">
								<div class="d-flex gap-1 flex-row align-items-center justify-content-center">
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
							<div class="g-c align-vm text-center">
								<div class="d-flex flex-row align-items-center justify-content-center" on:click={() => core.showHistory(item)}>
									{#if item.ticketCount > 0}
										<SvgIcon icon="support" size={14} data-tip="Open Tickets" />
									{/if}
									{#if item.tasksCount > 0}
										<SvgIcon icon="user-mini" size={14} data-tip="Tasks Assigned" />
									{/if}
									<!-- {#if item.tasksCount != undefined && (item.tasksCount > 0 || item.ticketCount > 0)}
										<SvgIcon icon="support" size={14} data-tip="Open Tickets" />
									{/if} -->
								</div>
							</div>
						</div>
						{#if item.ui_active}
							<div in:fly={{ y: -20, duration: 100, opacity: 0 }} class="ffff2 g-r p-r msn g-r-active-temp" style="">
								<div class="" style="max-width:0px; overflow:visible;">
									<div class="g-r-active-temp-content px-4 py-2 bg-white">
										<div class="d-flex flex-row mb-3">
											{#if $permissions.NFTEdit}
												<Button
													icon={!item.lock.LockBy ? 'lock' : 'unlock-alt'}
													size="sm"
													kind="white"
													className={!item.lock.LockBy ? 'text-danger' : 'text-success'}
													data-tip={!item.lock.LockBy ? 'Lock Worker' : 'Unlock Worker'}
													onClick={() => core.lockAsset(item.id)} />
												<Button icon="edit-full" kind="white" data-tip="Edit Worker" size="sm" onClick={() => core.editMiner(item)} />
												<Button icon="tag" size="sm" kind="white" data-tip="Assign Tags" onClick={() => core.editMinerTags(item)} />
												<Button icon="payees" size="sm" kind="white" data-tip="Change Owner" onClick={() => core.changeOwner(item)} />
											{/if}
											<Button icon="asana" size="sm" kind="white" data-tip="Assign Asana Task" onClick={() => core.viewAsana(item)} />
											<div class="d-flex ms-auto">
												<Button icon="equalizer" size="sm" kind="white" data-tip="Stats" onClick={() => core.showStats(item)} />
												{#if item.historyCount || item.tasksCount}
													<Button icon="history" size="sm" kind="white" data-tip="History" onClick={() => core.showHistory(item)} />
												{/if}
												{#if item.poolURL}
													<Button icon="mining" size="sm" kind="white" data-tip="Pool" onClick={() => window.open(item.poolURL, '_blank')} />
												{/if}
											</div>
										</div>
										<div class="d-flex flex-row gap-4 fs90 mb-2 bg-white p-3 shadow-ticket msn b-r">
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
														<span class="text-muted-light ns">NFT: </span>
														{owner.nftName} - {FormatString.Date(owner.nftDate)}
													</span>
												{/each}
											</div>
											{#if item._location}
												<div class="d-flex flex-column minW10">
													<Label text="Location" className="fs70 mb-2" />
													<span class="lh-1 mb-1 db">
														{item._location.name}
													</span>
												</div>
											{/if}
											<div class="d-flex flex-column flex-1 fs90">
												<Label text="Details" className="fs80 mb-2" />
												<div class="d-flex flex-row gap-4">
													<div>
														<span class="db lh-1 mb-1 nowrap"><span class="text-muted">Power:</span> {item.power}</span>
													</div>
													<div>
														<span class="db lh-1 mb-1 nowrap"><span class="text-muted">PSU:</span> {item.psuSerialNumber}</span>
														<span class="db lh-1 mb-1 nowrap"><span class="text-muted">S/N:</span> {item.serialNumber}</span>
													</div>
													<div>
														{#if item.ipAddress}
															<span class="db lh-1 mb-1 nowrap"><span class="text-muted">IP:</span> {item.ipAddress}</span>
														{/if}
														{#if item.macAddress}
															<span class="db lh-1 nowrap"><span class="text-muted">MAC:</span> {item.macAddress}</span>
														{/if}
													</div>
													{#if item.description}
														<div>
															<span class="db lh-1 mb-1 d-flex flex-row gap-1"
																><span class="text-muted">Description:</span><span class="text-break">{item.description}</span></span>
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
													assign={false} />
											{/if}
										</div>
									</div>
								</div>
							</div>
						{/if}
					</VirtualList>
				{/if}
			</DataGrid>
		{:else}
			<ActivityLoader />
		{/if}
	</div>

	{#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.edit && ($MinersInterface.miners.edit.data || $MinersInterface.miners.edit.bulk)}
		<Modal
			bind:open={$MinersInterface.miners.edit.edit}
			title="Edit Worker{$MinersInterface.miners.edit.bulk && checkedRowsCount > 1 ? 's' : ''}"
			on:submit={() => core.saveMiner($MinersInterface.miners.edit.bulk)}
			differentiateCloseClick
			on:clickclose={() => core.considerUnlocking()}>
			<div id="w_dzone" class="row g-3">
				<div class="col-12">
					<Input label="Description:" bind:value={$MinersInterface.miners.edit.data.description} />
				</div>
				{#if !$MinersInterface.miners.edit.bulk}
					<div class="col-12">
						<Input label="Internal Name:" bind:value={$MinersInterface.miners.edit.data.internalName} />
					</div>
				{/if}
				<div class="col-12">
					<Input label="Address:" bind:value={$MinersInterface.miners.edit.data.address} />
				</div>
				{#if !$MinersInterface.miners.edit.bulk}
					<div class="col-12">
						<Input label="IP Address:" bind:value={$MinersInterface.miners.edit.data.ipAddress} />
					</div>
					<div class="col-12">
						<Input label="MAC Address:" bind:value={$MinersInterface.miners.edit.data.macAddress} />
					</div>
					<div class="col-12">
						<Input label="PSU Serial Number:" bind:value={$MinersInterface.miners.edit.data.psuSerialNumber} />
					</div>
					<div class="col-12">
						<Input type="date" label="Seller Warranty Date:" bind:value={$MinersInterface.miners.edit.data.sellerWarrantyDate} />
					</div>
					<div class="col-12">
						<Input type="date" label="Manufacturer Warranty Date:" bind:value={$MinersInterface.miners.edit.data.manufWarrantyDate} />
					</div>
					<div class="col-12">
						<Label text="Images:" />
						<ImageGallery
							images={$MinersInterface.miners.edit.data.images}
							pathPrefix="/asset/"
							itemsConstructor="image:filename"
							className="mb-3"
							allowRemove
							disallowFirstImageRemoval
							bind:removedImages={$MinersInterface.miners.edit.removedImages} />
						<Dropzone
							dropParent="w_dzone"
							maxSize="20000000"
							bind:acceptedFiles={$MinersInterface.miners.edit.newImages}
							bind:existingFiles={$MinersInterface.miners.edit.existingImages}
							imageFormat="jpeg" />
					</div>
				{/if}
			</div>
		</Modal>
	{/if}

	{#if $MinersInterface.miners.edit && $MinersInterface.miners.edit.editTags && $MinersInterface.miners.edit.data}
		<Modal
			bind:open={$MinersInterface.miners.edit.editTags}
			contentClass="p0"
			title="Assign/Unassign Tags"
			width={650}
			kind="crystal"
			on:submit={() => core.assignTags($MinersInterface.miners.edit.bulk ? true : false)}
			differentiateCloseClick
			on:clickclose={() => core.considerUnlocking()}>
			<div class="row g-3">
				<div class="col-12">
					{#if $MinersInterface.miners.edit.bulk}
						<Tabs
							bind:activeComponent={$MinersInterface.ui.bulkAssignTagTab}
							tabs={[
								{ name: 'assign', title: 'Assign Tags' },
								{ name: 'remove', title: 'Unassign Tags' },
							]} />

						<Tags
							className="p-4"
							assign={$MinersInterface.ui.bulkAssignTagTab == 'assign' ? true : false}
							showSelectedTags={$MinersInterface.ui.bulkAssignTagTab == 'assign' ? false : true}
							showLabels={false}
							bind:selectedTags={$MinersInterface.miners.edit.data}
							bind:availableTags={$MinersInterface.search.userTags[0].Tags}
							bind:assignedTags={$MinersInterface.miners.edit.bulkAssignedTags}
							tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
							search={false} />
					{:else}
						<Tags
							className="p-4"
							bind:selectedTags={$MinersInterface.miners.edit.data.tags}
							bind:availableTags={$MinersInterface.search.userTags[0].Tags}
							tagsConstructor="text:tag,value:id,color:color,icon:icon,date:dueDate"
							search={false} />
					{/if}
				</div>
			</div>
		</Modal>
	{/if}

	{#if editTags}
		<Modal bind:open={editTags} title="Edit Tags" keepOpen={false} message singleAction on:close={() => core.loadAssets()} kind="crystal" centerAlign={false} width={700}>
			<div class="d-flex flex-row gap-1 mb-3">
				<ColorSelector bind:selectedColor={newColor} className="align-self-center" />
				<div class="w15 p-r">
					<Input placeholder="Emoji..." className="w100" nativeAutocomplete={false} bind:value={newEmoji} />
					<span class="fs70 p-a" style="left:0; bottom:-20px;">
						{#if navigator.platform.toUpperCase().indexOf('MAC') >= 0}
							Ctrl + Cmd + Space
						{:else}
							WIN + .
						{/if}
					</span>
				</div>
				<Input placeholder="New tag..." className="flex-1" nativeAutocomplete={false} bind:value={newTag} />
				<Input placeholder="Expire date..." min={new Date().setDate(new Date().getDate())} type="date" className="w20" style="min-width:130px" bind:value={newDate} />
				<Button
					text="Add Tag"
					onClick={() => {
						core.addNewTag(newTag, newEmoji, newColor, newDate);
						newTag = '';
						newEmoji = '';
						newColor = '';
						newDate = '';
					}} />
			</div>
			<br />
			<div class="d-flex flex-column gap-1 ns" id="tags">
				{#each $MinersInterface.search.userTags[0].Tags as tag}
					<div data-id={tag.id} class="d-flex flex-row gap-1 align-items-center">
						<span class="c-p p-2">
							<SvgIcon icon="bars" size={18} />
						</span>
						<ColorSelector bind:selectedColor={tag.color} on:select={() => handleTagUpdate(tag)} />
						<Input bind:value={tag.icon} size="sm" placeholder="Emoji" nativeAutocomplete={false} className="w15" onInput={() => handleTagUpdate(tag)} />
						<Input bind:value={tag.tag} size="sm" placeholder="Tag" nativeAutocomplete={false} className="flex-2" onKeyUp={() => handleTagUpdate(tag)} />
						<Input
							bind:value={tag.dueDate}
							min={new Date().setDate(new Date().getDate())}
							size="sm"
							placeholder="Expire date..."
							type="date"
							className="w20"
							style="min-width:130px"
							onInput={() => handleTagUpdate(tag)} />
						<span class="c-p p-2" on:click={() => core.deleteTag(tag)}>
							<SvgIcon icon="trash-o" size={18} />
						</span>
						<!-- <span class="btn btn-default" on:click={() => core.deleteTag(tag)}><SvgIcon icon="trash-o" size={18} className="text-danger m0 p0" /></span> -->
					</div>
				{/each}
			</div>
		</Modal>
	{/if}

	{#if $MinersInterface.miners.history.open}
		<Modal bind:open={$MinersInterface.miners.history.open} title="Asset History" kind="crystal" message width={1000}>
			<div class="d-flex flex-row gap-1">
				<div class="d-flex flex-column gap-2 flex-wrap flex-1">
					{#if !$MinersInterface.miners.history.data.length}
						<h6>No history for this asset</h6>
					{/if}
					{#each $MinersInterface.miners.history.data as history, i}
						<div class="d-flex flex-column gap-1 flex-wrap mb-2">
							<div class="d-flex flex-row gap-2 lh-1">
								<span class="fs90 text-muted">{FormatString.Date(history.createDate)} by {history.createBy} -</span>
								<span class="fs90">
									{#if history.type === 0}
										Unknown operation
									{:else if history.type === 1}
										Worker unlocked
									{:else if history.type === 2}
										Worker locked
									{:else if history.type === 3}
										Tags removed
									{:else if history.type === 4}
										Tags changed
									{:else if history.type === 5}
										Asset changed
									{:else if history.type === 6}
										Custom note
									{:else if history.type === 7}
										Owner changed
									{:else if history.type === 8}
										Physical move
									{/if}
								</span>
							</div>
							{#if history.notes}
								<span class="fs85 lh-sm d-flex gap-1 flex-row flex-wrap"
									>{history.type === 6 ? 'Note: ' : ''}
									{#each history.notes.split(' / ') as note}
										<span class="bg-default px-2 py-1 br-100 d-flex gap-1 flex-row">
											{#if note.indexOf('->') > -1}
												<span>{note.split('->')[0]}</span>
												<span class="fs110 lh-1 px-1">→</span>
												<span>{note.split('->')[1]}</span>
											{:else}
												{note}
											{/if}
										</span>
									{/each}
									<!-- {history.notes.replace(/->/g, ' → ')} -->
								</span>
							{/if}
						</div>
					{/each}
				</div>

				{#if $MinersInterface.miners.history.tasks.length || $MinersInterface.miners.history.tickets.length}
					<div class="d-flex flex-column gap-2  minW30 maxW30 align-self-start">
						{#if $MinersInterface.miners.history.tasks.length}
							<div class="bg-default ms-auto b-r p-3 align-self-start">
								<Label text="Tasks" />
								<div class="d-flex flex-column gap-2">
									{#each $MinersInterface.miners.history.tasks as task}
										<div class="w100">
											<span class="fs70 dt w100 text-muted">
												{#if task.closeDate && !task.closeDate.startsWith('000')}
													<SvgIcon icon="check-circle-green" className="me-1" size={12} data-tip={`Task closed on ${FormatString.Date(task.closeDate)}`} />
												{/if}
												{FormatString.Date(task.createDate)} by {task.createBy}</span>
											<div class="d-flex flex-row gap-1">
												<span class="fs90 flex-1">{task.title}</span>
												<Button icon="network" size="sm" kind="default" className="align-self-center" onClick={() => window.open(task.url, '_blank')} iconSize={14} />
											</div>
										</div>
									{/each}
								</div>
							</div>
						{/if}

						{#if $MinersInterface.miners.history.tickets.length}
							<div class="bg-default ms-auto b-r p-3 align-self-start">
								<Label text="Tickets" />
								<div class="d-flex flex-column gap-2">
									{#each $MinersInterface.miners.history.tickets as ticket}
										<div class="w100">
											<span class="fs70 dt w100 text-muted">
												{#if ticket.closeDate && !ticket.closeDate.startsWith('000')}
													<SvgIcon icon="check-circle-green" className="me-1" size={12} data-tip={`Ticket closed on ${FormatString.Date(ticket.closeDate)}`} />
												{/if}
												{FormatString.Date(ticket.createDate)} by {ticket.createBy}</span>
											<div class="d-flex flex-row gap-1">
												<span class="fs90 flex-1">{ticket.title}</span>
												<Button icon="network" size="sm" kind="default" className="align-self-center" onClick={() => window.open(ticket.url, '_blank')} iconSize={14} />
											</div>
										</div>
									{/each}
								</div>
							</div>
						{/if}
					</div>
				{/if}
			</div>
		</Modal>
	{/if}

	{#if $MinersInterface.asana.open && $MinersInterface.asana.data && $MinersInterface.asana.data.length && $MinersInterface.asana.projects.length}
		<Modal bind:open={$MinersInterface.asana.open} title="Tasks" kind="crystal" actionText="Assign Task" width={600} icon="asana" validate on:submit={() => core.assignAsana()} iconSize={30}>
			<div class="d-flex flex-column gap-2 flex-wrap">
				<Dropdown
					required
					placeholder="Department"
					items={$MinersInterface.asana.projects}
					itemsConstructor="text:name,value:id"
					search
					allowInitialRun
					className={$MinersInterface.asana.fields && $MinersInterface.asana.fields.length ? 'mb-4' : ''}
					bind:selectedValue={$MinersInterface.asana.apiParameters.projectID}
					on:select={() => core.prepareAsanaProject($MinersInterface.asana.apiParameters.projectID)} />
				{#if $MinersInterface.asana.dataReady}
					<Dropdown
						required
						placeholder="Assignee"
						search
						items={$MinersInterface.asana.departmentUsers}
						itemsConstructor="text:name,value:id"
						bind:selectedValue={$MinersInterface.asana.apiParameters.userID} />
					<Input type="date" required placeholder="Due date" bind:value={$MinersInterface.asana.apiParameters.dueDate} />

					{#if $MinersInterface.asana.fields && $MinersInterface.asana.fields.length}
						{#each $MinersInterface.asana.fields as field}
							{#if field.choices}
								{#if Array.isArray(field.choices) && field.choices.length}
									<Dropdown
										required={field.required}
										search
										items={field.choices}
										placeholder={field.name}
										itemsConstructor="text:name,value:id"
										bind:selectedValue={field['_selectedValue']} />
								{/if}
							{:else}
								<Input required={field.required} placeholder={field.name} bind:value={field['_selectedValue']} />
							{/if}
						{/each}

						<Input required placeholder="Title" bind:value={$MinersInterface.asana.apiParameters.title} />
						<TextArea placeholder="Description" height={120} bind:value={$MinersInterface.asana.apiParameters.description} />
					{/if}
				{/if}
			</div>
		</Modal>
	{/if}

	{#if exportAssetsModal}
		<Modal bind:open={exportAssetsModal} title="Assets Export" kind="crystal" actionText="Download" width={400} on:submit={() => core.exportAssets(exportAssetstType)}>
			<div class="d-flex flex-column gap-2 flex-wrap">
				<Dropdown
					label="Export format"
					required
					items={[
						{ text: 'PDF', value: 2 },
						{ text: 'CSV', value: 3 },
						{ text: 'TAB', value: 4 },
						{ text: 'Excel', value: 5 },
					]}
					bind:selectedValue={exportAssetstType} />
			</div>
		</Modal>
	{/if}

	{#if $MinersInterface.miners.owner.edit}
		<Modal bind:open={$MinersInterface.miners.owner.edit} title="Change Owner" kind="crystal" actionText="Change" width={400} validate on:submit={() => core.saveOwner()}>
			<div class="d-flex flex-column gap-2 flex-wrap">
				<Dropdown
					label="New Owner"
					required
					search
					placeholder="Select new owner"
					items={$MinersInterface.miners.owner.listOfAllCustomers}
					itemsConstructor="text:tag,value:parent,value2:id"
					itemAddonSubText="tag2"
					bind:selectedValue={$MinersInterface.miners.owner.customerID}
					bind:selectedValue2={$MinersInterface.miners.owner.nftID} />
			</div>
		</Modal>
	{/if}

	{#if $MinersInterface.miners.stats.open}
		<Modal bind:open={$MinersInterface.miners.stats.open} title="Asset Stats" kind="crystal" message width={900}>
			<ToggleButton
				nav
				size="sm"
				iconPosition="left"
				iconSize={18}
				className="AlignCenter p-r"
				items={[
					{ text: 'Hourly', value: 1, icon: 'equalizer' },
					{ text: 'Daily', value: 2, icon: 'graph' },
				]}
				bind:selectedValue={$MinersInterface.miners.stats.type}
				on:select={() => core.showStats()} />

			{#key $MinersInterface.miners.stats.data.categories}
				<div class="row g-2 mt-3">
					<div class="col col-12 col-md-6">
						<Label text="Active Units" />
						<Charts categories={$MinersInterface.miners.stats.data.categories} series={$MinersInterface.miners.stats.data.activeMinerData} height={210} title="Active Units" />
					</div>
					<div class="col col-12 col-md-6">
						<Label text="Average Hash Rate" />
						<Charts categories={$MinersInterface.miners.stats.data.categories} series={$MinersInterface.miners.stats.data.hashrateData} height={210} title="Hash Rate" />
					</div>
				</div>
			{/key}
		</Modal>
	{/if}
<!-- </Boundary> -->
<svelte:window on:resize={() => core.handleActiveRowWidth(true)} on:keydown={handleKeydown} on:keyup={handleKeyup} />

<style>
</style>
