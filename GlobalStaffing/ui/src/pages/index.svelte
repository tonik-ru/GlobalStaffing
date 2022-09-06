<!-- routify:meta wide=false -->
<script>
	import { url,goto } from '@roxi/routify'
	import Dashboard from '../components/Dashboard/Dashboard.svelte';
	import {accountInformation} from '../services/utilities/stores';

	if (!$accountInformation || $accountInformation.loginStatus != 200) {
        $goto("./login")
    }

</script>

{#if $accountInformation && $accountInformation.loginStatus === 200}
	<Dashboard />
{/if}