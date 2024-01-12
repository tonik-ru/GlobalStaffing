<script lang="ts">
	import Login from '$lib/components/Login/Login.svelte';
	import { page } from '$app/stores';
	import { getAllParams } from '$lib/services/utilities/urls';

	let URL = {
		url: $page.url.href,
		params: getAllParams(true) as Record<string, string>
	};
</script>

<Login {URL} />
