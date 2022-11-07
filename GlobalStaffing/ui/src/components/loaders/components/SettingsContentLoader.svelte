<script lang="ts">
	import { TabLoader, TabContentLoader, Lineloader } from '../../../services/loaders';
</script>

<div class="bg-white shadow-ticket">
	<div class="p-4" style="width: 200px;"><Lineloader width="130" height="24" contentR={4} /></div>

	<TabLoader />

    <div class="p-4" style="width: 170px;"><Lineloader width="130" height="20" contentR={4} /></div>

	<div class="px-2 px-md-4 pb-4">
		<div class="bg-white">
			<TabContentLoader />
		</div>
	</div>
</div>
