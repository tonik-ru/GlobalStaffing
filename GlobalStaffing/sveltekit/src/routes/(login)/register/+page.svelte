<script lang="ts">
	import Login from '$lib/components/Login/Login.svelte';
	import { page } from '$app/stores';
	import { getAllParams } from '$lib/services/utilities/urls';

	let state = {
		url: $page.url.href,
		params: getAllParams()
	};
</script>

<Login {state} />
