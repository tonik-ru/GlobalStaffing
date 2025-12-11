<script lang="ts">
	import { goto } from '$app/navigation';
	import { Button } from '$lib/services/elements';
	import { assets } from '$lib/services/utilities/general';
</script>

<div class="container">
	<div class="mb-4 dt !w-full grid_regular">
		<div class="missingDataMessage mis_payee">
			<img src="{assets}/content/images/modules/missingDataGeneral@2x.png" width="72" alt="Missing Payees" />
			<span class="messageTitle">Add Your First Coinbase account.</span>
			<span class="messageText">Please add a Coinbase account in order to make a deposit.</span>
			<Button
				icon="add-plus"
				text="Add Account"
				className="round btn-lg AlignCenter"
				onClick={() => {
					goto('/settings');
				}}
			/>
		</div>
	</div>
</div>
