<script lang="ts">
	import Login from '../../../components/Login/Login.svelte';
	import { page } from '$app/stores';
	import { getAllParams } from '../../../services/utilities/urls';

	let state = {
		url: $page.url.href,
		params: getAllParams()
	};
</script>

<Login {state} />
