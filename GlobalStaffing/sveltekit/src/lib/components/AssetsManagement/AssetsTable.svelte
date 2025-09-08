<script lang="ts">
	import { onMount } from 'svelte';
	import VirtualList from 'svelte-tiny-virtual-list';
	import QuickEditInline from '$lib/components/elements/QuickEditInline.svelte';

	let items = [
		{
			serialNumber: 'SN12345678',
			internalName: 'Device Alpha',
			ipAddress: '192.168.1.10',
			macAddress: '00:1A:2B:3C:4D:5E',
			siteName: 'Main Office',
			countryState: 'USA/California',
			brand: 'BrandX',
			model: 'X1000',
			power: '500W',
			outputTH: '10 TH/s',
			algorithm: 'SHA-256',
			poNumber: 'PO12345',
			soNumber: 'SO98765',
			unitCost: 1000.0,
			unitCostFinal: 1050.0,
			purchaseDate: '2024-01-15'
		},
		{
			serialNumber: 'SN87654321',
			internalName: 'Device Beta',
			ipAddress: '192.168.1.11',
			macAddress: '00:1A:2B:3C:4D:5F',
			siteName: 'Remote Office',
			countryState: 'USA/Texas',
			brand: 'BrandY',
			model: 'Y2000',
			power: '750W',
			outputTH: '20 TH/s',
			algorithm: 'SHA-256',
			poNumber: 'PO54321',
			soNumber: 'SO12345',
			unitCost: 1500.0,
			unitCostFinal: 1575.0,
			purchaseDate: '2024-03-22'
		},
		{
			serialNumber: 'SN11223344',
			internalName: 'Device Gamma',
			ipAddress: '192.168.1.12',
			macAddress: '00:1A:2B:3C:4D:60',
			siteName: 'Data Center',
			countryState: 'Canada/Ontario',
			brand: 'BrandZ',
			model: 'Z3000',
			power: '1000W',
			outputTH: '30 TH/s',
			algorithm: 'Scrypt',
			poNumber: 'PO67890',
			soNumber: 'SO67890',
			unitCost: 2000.0,
			unitCostFinal: 2100.0,
			purchaseDate: '2024-06-10'
		}
	];
	items = items
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items)
		.concat(items);

	onMount(async () => {});

	let virtual_list;
	const handleVLItemClick = (index) => {
		virtual_list?.onClick(index);
	};

	const dataArray = Array(10)
		.fill(undefined)
		.map((_, index) => ({
			column1: `column:1 row:${index}`,
			column2: `column:2 row:${index}`,
			column3: `column:3 row:${index}`,
			column4: `column:4 row:${index}`,
			id: index
		}));
</script>

<VirtualList bind:this={virtual_list} width="100%" {items} itemCount={items.length} itemSize={50} expandItemSize={300} mode="div" height={500}>
	<div
		slot="item"
		let:index
		let:style
		{style}
		class="d-flex flex-row ai-c px-3 gap-2"
		on:click={() => handleVLItemClick(index)}
		on:keypress={(e) => e.key === 'Enter' && handleVLItemClick(index)}
		role="button"
		tabindex="0"
	>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].serialNumber}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].internalName}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].siteName}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].countryState}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].brand}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].model}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].power}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].outputTH}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].algorithm}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].poNumber}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].soNumber}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].unitCost}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].unitCostFinal}</QuickEditInline></div>
		<div class="flex-1 nowrap"><QuickEditInline>{items[index].purchaseDate}</QuickEditInline></div>
	</div>

	<div slot="expandItem" let:index let:style {style} class="p-3">
		<div class="d-flex flex-column gap-2">
			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Serial Number</span>
					<span>{items[index].serialNumber}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Internal Name</span>
					<span>{items[index].internalName}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">IP Address</span>
					<span>{items[index].ipAddress}</span>
				</div>
			</div>

			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Site</span>
					<span>{items[index].siteName}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Location</span>
					<span>{items[index].countryState}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Brand/Model</span>
					<span>{items[index].brand} {items[index].model}</span>
				</div>
			</div>

			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Power</span>
					<span>{items[index].power}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Output</span>
					<span>{items[index].outputTH}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Algorithm</span>
					<span>{items[index].algorithm}</span>
				</div>
			</div>
		</div>
	</div>
</VirtualList>

<VirtualList bind:this={virtual_list} width="100%" {items} itemCount={items.length} itemSize={50} expandItemSize={300} mode="table">
	<tr slot="header-row">
		<th>Serial Number</th>
		<th>Internal Name</th>
		<th>Site</th>
		<th>Location</th>
		<th>Brand/Model</th>
		<th>Power</th>
		<th>Output</th>
		<th>Algorithm</th>
		<th>PO Number</th>
		<th>SO Number</th>
		<th>Unit Cost</th>
		<th>Unit Cost Final</th>
		<th>Purchase Date</th>
	</tr>
	<tr slot="item" let:index let:style {style} class="" on:click={() => handleVLItemClick(index)} on:keypress={(e) => e.key === 'Enter' && handleVLItemClick(index)} role="button" tabindex="0">
		<td class=""><QuickEditInline>{items[index].serialNumber}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].internalName}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].siteName}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].countryState}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].brand}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].model}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].power}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].outputTH}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].algorithm}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].poNumber}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].soNumber}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].unitCost}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].unitCostFinal}</QuickEditInline></td>
		<td class=""><QuickEditInline>{items[index].purchaseDate}</QuickEditInline></td>
	</tr>

	<!-- <div slot="expandItem" let:index let:style {style} class="p-3">
		<div class="d-flex flex-column gap-2">
			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Serial Number</span>
					<span>{items[index].serialNumber}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Internal Name</span>
					<span>{items[index].internalName}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">IP Address</span>
					<span>{items[index].ipAddress}</span>
				</div>
			</div>

			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Site</span>
					<span>{items[index].siteName}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Location</span>
					<span>{items[index].countryState}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Brand/Model</span>
					<span>{items[index].brand} {items[index].model}</span>
				</div>
			</div>

			<div class="d-flex flex-row gap-3">
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Power</span>
					<span>{items[index].power}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Output</span>
					<span>{items[index].outputTH}</span>
				</div>
				<div class="d-flex flex-column gap-1">
					<span class="text-muted fs80">Algorithm</span>
					<span>{items[index].algorithm}</span>
				</div>
			</div>
		</div>
	</div> -->
</VirtualList>
