<script lang="ts">
	import { Dropdown, Input, Button, Daterange, ToggleSwitch, Label, DataGrid, SvgIcon, Context, Modal, Tabs, ImageGallery } from '../../../services/elements';
	import { onMount } from 'svelte';
	import { FormatString } from '../../../services/utilities/format';

	export let UserDetailsStore;
	export let user;

	let isMounted = false;
	let kyc = undefined;

	onMount(async () => {
		isMounted = true;
		kyc = UserDetailsStore.data?.kyc;
		console.log(UserDetailsStore);
		console.log(user);
	});
</script>

{#if isMounted && UserDetailsStore}
	<div class="mt-4">
		<DataGrid
			dynamicHeaders={[
				{ text: 'ID' },
				{ text: 'Master' },
				{ text: 'Name' },
				{ text: 'Created' },
				{ text: 'Tier' },
				{ text: 'Balance' },
				{ text: '30 Days Activity' },
				{ text: 'Lifetime Activity' },
				{ text: '' },
			]}>
			{#each user.customerList as account}
				<div class="g-r">
					<div class="g-c">
						{account.id}
					</div>
					<div class="g-c">
						{account.isMaster}
					</div>
					<div class="g-c">
						{account.name}
					</div>
					<div class="g-c">
						{FormatString.Date(account.createDate)}
					</div>
					<div class="g-c">
						{account.tierID}
					</div>
					<div class="g-c" />
					<div class="g-c" />
					<div class="g-c" />
					<div class="g-c" />
				</div>
			{/each}
		</DataGrid>
	</div>
{/if}

<style>
</style>
