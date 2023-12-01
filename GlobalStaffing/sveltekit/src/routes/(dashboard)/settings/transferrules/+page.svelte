<script lang="ts">
	import type { PageData } from '../$types';
	import TransferRules, { newTransferRule } from '$lib/components/Settings/TransferRules/TransferRules.svelte';
	import { Button } from '$lib/services/elements';

	import { page } from '$app/stores';

	export let data: PageData;
</script>

<div class="bg-white shadow-ticket msn">
	<div class="row p-4">
		<div class="d-flex jc-between ai-c mb-3">
			<h4 class="m0 p0">{$page.data.title}</h4>
			<div>
				<Button text="Add New" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => newTransferRule()} />
			</div>
		</div>
	</div>
	<div class="row px-4 pb-5">
		<div class="col-12">
			<TransferRules />
		</div>
	</div>
</div>
