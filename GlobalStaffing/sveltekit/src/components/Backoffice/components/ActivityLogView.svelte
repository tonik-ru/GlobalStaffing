<script lang="ts">
	import { DataGrid, Button, Daterange, EachBlock } from '../../../services/elements';
	import { onMount } from 'svelte';
	import { FormatString } from '../../../services/utilities/format';
	import { Settings } from '../../Settings/services';
	import ActivityLoader from '../../loaders/ActivityLoader.svelte';
	import type { cUserDetails } from '../../../services/misc/types';

	export let UserDetailsStore: cUserDetails, user: iUserViewBackoffice;

	const coreSettings = new Settings();

	let isMounted = false,
		fromDt: any,
		selectedFromDt: any,
		toDt: any,
		selectedToDt: any;

	onMount(async () => {
		// if (!UserDetailsStore.activityLog) {
		// 	UserDetailsStore.activityLog = await coreSettings.getEventLog(user.id);
		// }
		getLog();
		isMounted = true;
	});

	const getLog = async () => {
		if (!UserDetailsStore.activityLog || fromDt != selectedFromDt || toDt != selectedToDt) {
			UserDetailsStore.activityLog = undefined;
			UserDetailsStore.activityLog = await coreSettings.getEventLog(user.id, fromDt, toDt);
		}
		selectedFromDt = fromDt;
		selectedToDt = toDt;
	};
</script>

{#if isMounted}
	<div class="row jc-s mt-4">
		<div class="col col-12 col-md-4">
			<Daterange bind:startDate={fromDt} bind:endDate={toDt} label="Date Range" preset="last 30 days" />
		</div>
		<div class="col col-12 col-md-4 mt-4 jc-s">
			<Button onClick={getLog} text="Show Activity" kind="primary" size="lg" className="btn-w2 mw100" />
		</div>
	</div>

	{#if UserDetailsStore.activityLog && UserDetailsStore.activityLog.length}
		<div class="mt-4">
			<DataGrid
				search={[]}
				stickyHeader
				dynamicHeaders={[{ text: 'Date' }, { text: 'Customer' }, { text: 'User' }, { text: 'Type' }, { text: 'Detail' }, { text: 'Score' }, { text: '', class: 'w1' }]}>
				<EachBlock scrollObservingElement="OBoxWrapper" items={UserDetailsStore.activityLog} let:item>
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
	{/if}
{:else}
	<ActivityLoader />
{/if}

<style>
</style>
