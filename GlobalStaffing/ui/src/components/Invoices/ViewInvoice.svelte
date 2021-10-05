<script lang="ts">
    import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch';
    import { onMount } from 'svelte';

    let url = window.location.search;
    let id="";
    if (url) {
        id = url.split("id=")[1];
        url = url.split("url=")[1].split("id=")[0];
    }

    console.log(url);
    console.log(id);
    
</script>

Invoice test