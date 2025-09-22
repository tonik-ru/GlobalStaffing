<script lang="ts">
	import { ActivityLoader, GasStationLoader } from '$lib/services/loaders';
</script>

<div class="px-3">
	<ActivityLoader height="160" contentR={25} />
	<ActivityLoader height="160" contentR={25} />
	<GasStationLoader />
</div>
