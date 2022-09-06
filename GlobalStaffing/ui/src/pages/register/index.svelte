<script>
	// import { page } from '@roxi/routify';
	import Login from '../../components/Login/Login.svelte';
	import {params,url} from '@roxi/routify'

	let state= {
		url: $url("."),
		params: $params
	};

	
</script>

<!-- <div>
	{$page.path}
</div> -->

<Login state={state} />