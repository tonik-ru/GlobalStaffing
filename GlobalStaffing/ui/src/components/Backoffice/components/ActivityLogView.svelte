<script lang="ts">
	import { DataGrid, Context, EachBlock } from '../../../services/elements';
	import { onMount } from 'svelte';
	import { FormatString } from '../../../services/utilities/format';
	import { Settings } from '../../Settings/services';

	const coreSettings = new Settings();

	let isMounted = false;
	let activites = [];

	onMount(async () => {
		activites = await coreSettings.getEventLog();
		isMounted = true;
	});
</script>

{#if isMounted && activites.length}
	<div class="mt-4">
		<DataGrid
			search={[]}
			stickyHeader
			dynamicHeaders={[{ text: 'Date' }, { text: 'Customer' }, { text: 'User' }, { text: 'Type' }, { text: 'Detail' }, { text: 'Score' }, { text: '', class: 'w1' }]}>
			<EachBlock scrollObservingElement="OBoxWrapper" items={activites} let:item>
				<div class="g-r">
					<div class="g-c">
						{FormatString.Date(item.dt, true)}
					</div>
					<div class="g-c">
						{item.name}
					</div>
					<div class="g-c">
						{item.createBy}
					</div>

					<div class="g-c">
						{item.type}
					</div>
					<div class="g-c">
						{item.detail}
					</div>
					<div class="g-c">
						{item.score}
					</div>
					<div class="g-c ac-e">
						<!-- Context menu here -->
					</div>
				</div>
			</EachBlock>
		</DataGrid>
	</div>
{:else}
	LOADING...
{/if}

<style>
</style>
